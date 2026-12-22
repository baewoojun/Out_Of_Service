// UniCheckpoint.cs — 대학교 진행 자동 저장 (주운 퓨즈)
//   - 대학교에 들어오면 빈 기록을 저장한다 → 타이틀에 "한울대학교 이어하기"가 생긴다
//   - 퓨즈를 주울 때마다 저장한다
//   - 죽고 다시 시작하거나 이어하기를 누르면 주운 퓨즈가 되살아나고, 마지막으로 주운 퓨즈 방 앞에서 시작한다 (12층을 다시 걸어 오르지 않게)
//   - 탈출하면 기록을 지운다
// UniGame 이 시작할 때 붙인다. 롯데월드의 LWCheckpoint 와 같은 방식이다.
using System;
using System.Collections.Generic;
using System.IO;
using LotteWorld.Gameplay;
using OutOfService;
using UnityEngine;

namespace Hanul
{
    [DisallowMultipleComponent]
    public sealed class UniCheckpoint : MonoBehaviour
    {
        const int Format = 1;
        const string FileName = "university-checkpoint.json";

        [Serializable]
        sealed class Record
        {
            public int version;
            public string[] collected;   // 주운 순서대로
        }

        static bool restoreNext;   // 다음에 대학교가 열릴 때 기록을 되살릴지
        readonly List<string> collected = new List<string>();
        UniFuseSpot[] spots = Array.Empty<UniFuseSpot>();

        /// <summary>기록을 되살리는 중인지 (전원이 이미 들어온 상태로 시작할 때 연출을 건너뛴다)</summary>
        public static bool Restoring { get; private set; }
        public static string SaveFile => Path.Combine(Application.persistentDataPath, FileName);
        public static bool CanContinue => Read() != null;

        /// <summary>다음에 열리는 대학교에서 저장한 퓨즈를 되살린다 (이어하기·사망 후 다시 시작).</summary>
        public static void PrepareContinue() { restoreNext = true; }

        /// <summary>새 게임: 예전 대학교 기록을 지운다.</summary>
        public static void Clear()
        {
            restoreNext = false;
            try { if (File.Exists(SaveFile)) File.Delete(SaveFile); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Debug.LogWarning("[UniCheckpoint] 기록을 지우지 못함: " + ex.GetType().Name); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() { restoreNext = false; Restoring = false; }

        void OnEnable() { MarketGame.FuseCollected += OnFuse; MarketGame.Finished += OnFinished; }
        void OnDisable() { MarketGame.FuseCollected -= OnFuse; MarketGame.Finished -= OnFinished; }

        void Start()
        {
            spots = FindObjectsByType<UniFuseSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            bool restore = restoreNext;
            restoreNext = false;
            var data = restore ? Read() : null;
            if (data != null) Restore(data);
            else
            {
                Write();   // 처음 들어옴: 빈 기록 (이어하기를 누르면 여기서부터)
                if (CanContinue) LWCheckpoint.Clear();   // 롯데월드는 끝났으니 타이틀에 남지 않게
            }
        }

        void Restore(Record data)
        {
            var game = MarketGame.Instance;
            if (game == null) return;
            UniFuseSpot last = null;
            Restoring = true;
            try
            {
                foreach (string id in data.collected)
                {
                    var spot = Array.Find(spots, s => s && s.id == id);
                    if (!spot || !spot.Fuse || spot.Fuse.Collected || game.fuses >= game.fusesNeeded) continue;
                    spot.Fuse.RestoreCollected();
                    collected.Add(id);
                    last = spot;
                    game.CollectFuse();   // 다 모이면 UniGame 이 전원·엘리베이터·정문을 연다
                }
            }
            finally { Restoring = false; }
            var board = FindAnyObjectByType<UniBoard>();
            if (board && collected.Count > 0) board.MarkRead();
            var player = MarketPlayer.Instance;
            if (last && last.respawn && player)
            {
                var body = player.GetComponent<PlayerController>();
                if (body) body.Teleport(last.respawn.position, last.respawn.rotation);
            }
            if (collected.Count > 0) game.Show($"저장된 {GameNames.University} 진행을 불러왔습니다. 퓨즈 {game.fuses}/{game.fusesNeeded}", 5f);
        }

        void OnFuse(int have, int need)
        {
            if (Restoring) return;
            foreach (var s in spots)
                if (s && s.Fuse && s.Fuse.Collected && !collected.Contains(s.id)) collected.Add(s.id);
            Write();
        }

        void OnFinished() { Clear(); }

        void Write()
        {
            var data = new Record { version = Format, collected = collected.ToArray() };
            string path = SaveFile, temp = path + ".writing";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Debug.LogWarning("[UniCheckpoint] 저장 실패: " + ex.GetType().Name);
            }
        }

        static Record Read()
        {
            try
            {
                var file = new FileInfo(SaveFile);
                if (!file.Exists || file.Length > 16384) return null;
                var data = JsonUtility.FromJson<Record>(File.ReadAllText(file.FullName));
                if (data == null || data.version != Format || data.collected == null || data.collected.Length > 16) return null;
                return data;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                return null;
            }
        }
    }
}
