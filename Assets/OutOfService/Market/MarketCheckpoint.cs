using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OutOfService
{
    // This slot belongs to the single-player market level.
    [DefaultExecutionOrder(-90)]
    public sealed class MarketCheckpoint : MonoBehaviour
    {
        const int Format = 2;
        const string FileName = "market-checkpoint.json";
        static readonly string[] FuseIds = { "facilities", "freezer", "fitting" };

        [SerializeField] MarketInteractable[] fuses;
        MarketPlayer boundaryPlayer;
        PlayerController boundaryController;
        PlayerHiding boundaryHiding;
        Vector3 lastSafeFeet;
        Quaternion lastSafeFacing;
        bool hasSafeFeet;
        float nextSafeSample;
        static Record pending;
        internal static MarketCheckpoint Instance { get; private set; }

        [Serializable]
        sealed class Record
        {
            public int version;
            public Vector3 position;
            public float yaw;
            public float battery;
            public string[] collected;
            public MarketFusePuzzle.State puzzle;
        }

        internal static string SaveFile
        {
            get
            {
                string folder = Application.persistentDataPath;
                return Path.Combine(folder, FileName);
            }
        }

        public void Configure(MarketInteractable[] floorFuses) => fuses = floorFuses;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() { pending = null; Instance = null; }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            var data = HomewayRoom.Online ? null : pending;
            pending = null;
            var puzzle = MarketFusePuzzle.Instance;
            if (puzzle) puzzle.Begin(HomewayRoom.Online ? MarketFusePuzzle.SharedShift(HomewayRoom.Shift) : data?.puzzle);
            var player = MarketPlayer.Instance;
            if (!player) return;
            var controller = player.GetComponent<PlayerController>();
            boundaryPlayer = player;
            boundaryController = controller;
            boundaryHiding = player.GetComponent<PlayerHiding>();
            if (data == null) return;
            if (StandingSpot(player, data.position, out var feet))
                controller.Teleport(feet, Quaternion.Euler(0, data.yaw, 0));

            var flashlight = player.GetComponentInChildren<Flashlight>(true);
            if (flashlight) flashlight.Battery.SetCharge(data.battery);
            var game = MarketGame.Instance;
            foreach (var fuse in fuses)
                if (Array.IndexOf(data.collected, fuse.CheckpointId) >= 0)
                {
                    fuse.RestoreCollected();
                    game.fuses++;
                }
            game.Show($"저장된 마트 진행을 불러왔습니다. 퓨즈 {game.fuses}/{game.fusesNeeded}", 4f);
        }

        void LateUpdate()
        {
            var game = MarketGame.Instance;
            if (!boundaryController || !boundaryController.isActiveAndEnabled || !game || game.finished || game.failed ||
                !MarketRenderPreparation.IsReady || GameFlow.IsLoading || Time.deltaTime <= 0f ||
                boundaryPlayer.Seated || (boundaryHiding && boundaryHiding.IsHidden))
                return;

            var feet = boundaryPlayer.transform.position;
            if (MarketExterior.IsOutside(feet))
            {
                // Use a checked footing on the last visited floor. A moved door or
                // other obstruction must not trap the player at the recovery point.
                if (hasSafeFeet && StandingSpot(boundaryPlayer, lastSafeFeet, out var safe))
                    boundaryController.Teleport(safe, lastSafeFacing);
                else if (StandingSpot(boundaryPlayer, new Vector3(0, .06f, -38f), out var entrance) ||
                    StandingSpot(boundaryPlayer, new Vector3(3f, .06f, -37.5f), out entrance))
                    boundaryController.Teleport(entrance, Quaternion.identity);
                return;
            }

            if (Time.time < nextSafeSample || !boundaryController.IsGrounded ||
                (hasSafeFeet && (feet - lastSafeFeet).sqrMagnitude < .75f * .75f))
                return;
            nextSafeSample = Time.time + .35f;
            if (!StandingSpot(boundaryPlayer, feet, out var standing)) return;
            lastSafeFeet = standing;
            lastSafeFacing = boundaryPlayer.transform.rotation;
            hasSafeFeet = true;
        }

        internal bool TrySave(out string message) => TrySaveAt(SaveFile, out message);

        internal bool TrySaveAt(string path, out string message)
        {
            if (HomewayRoom.Online) { message = "온라인 진행은 싱글 저장과 분리됩니다."; return false; }
            var game = MarketGame.Instance;
            var player = MarketPlayer.Instance;
            if (!game || game.finished || game.failed || !player || !MarketRenderPreparation.IsReady ||
                player.GetComponent<PlayerHiding>() is { IsHidden: true } ||
                !StandingSpot(player, player.transform.position, out var position))
            {
                message = "숨는 곳이나 계단에서 벗어나 평평한 바닥에 선 뒤 저장하세요.";
                return false;
            }

            var ids = new List<string>(FuseIds.Length);
            foreach (var fuse in fuses)
                if (fuse && fuse.Collected) ids.Add(fuse.CheckpointId);

            var data = new Record
            {
                version = Format,
                position = position,
                yaw = player.transform.eulerAngles.y,
                battery = player.Battery,
                collected = ids.ToArray(),
                puzzle = MarketFusePuzzle.Instance.Snapshot
            };
            string temp = path + ".writing";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
                message = "마트 진행을 저장했습니다.";
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Market checkpoint save failed: {ex.GetType().Name}");
                message = "저장 파일을 쓸 수 없습니다. 다시 시도하세요.";
                return false;
            }
        }

        internal static bool CanContinue => Read(SaveFile) != null;

        internal static bool ContinueFrom(string path)
        {
            pending = Read(path);
            return pending != null;
        }

        static Record Read(string path)
        {
            try
            {
                var file = new FileInfo(path);
                if (!file.Exists || file.Length > 8192) return null;
                var data = JsonUtility.FromJson<Record>(File.ReadAllText(path));
                if (data == null || data.version != Format || !Finite(data.position.x) ||
                    !Finite(data.position.y) || !Finite(data.position.z) || !Finite(data.yaw) ||
                    !Finite(data.battery) || data.battery < 0 || data.battery > 1 ||
                    data.collected == null || data.collected.Length > FuseIds.Length ||
                    !MarketFusePuzzle.Valid(data.puzzle) || data.puzzle.installed && data.collected.Length != 3)
                    return null;

                var unique = new HashSet<string>();
                foreach (var id in data.collected)
                {
                    int floor = Array.IndexOf(FuseIds, id);
                    if (!unique.Add(id) || floor < 0 || (data.puzzle.opened & (1 << floor)) == 0) return null;
                }
                return data;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                return null;
            }
        }

        static bool Finite(float value) => !float.IsInfinity(value) && !float.IsNaN(value);

        internal static bool StandingSpot(MarketPlayer player, Vector3 p, out Vector3 feet)
        {
            feet = p;
            float floor = (MarketDirectory.Floor(p.y) - 1) * 5f;
            if (Mathf.Abs(p.x) > 49 || Mathf.Abs(p.z) > 44 || Mathf.Abs(p.y - floor) > .32f ||
                !Physics.Raycast(p + Vector3.up * .17f, Vector3.down, out var hit, .38f, ~0,
                    QueryTriggerInteraction.Ignore) || hit.normal.y < .88f || Mathf.Abs(hit.point.y - floor) > .18f)
                return false;
            feet.y = hit.point.y + .02f;
            var parts = Physics.OverlapCapsule(feet + Vector3.up * .32f, feet + Vector3.up * 1.42f,
                .27f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var part in parts)
                if (!part.transform.IsChildOf(player.transform)) return false;
            return true;
        }
    }
}
