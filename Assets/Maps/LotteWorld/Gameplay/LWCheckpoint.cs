// LWCheckpoint.cs — 롯데월드 진행 자동 저장 (주운 퓨즈).
//   - 롯데월드에 들어오면 빈 기록을 저장한다 → 타이틀에 "롯데월드 이어하기"가 생김
//   - 퓨즈를 주울 때마다 저장한다
//   - 롯데월드에서 죽고 R(다시 시작)을 누르거나, 타이틀에서 이어하기를 누르면 주운 퓨즈를 되살린다 (위치는 서쪽 성문 스폰부터)
//   - 롯데월드를 탈출하면 기록을 지운다
// LWGame 이 시작할 때 자동으로 붙인다 (씬에 놓을 필요 없음).
using System;
using System.Collections.Generic;
using System.IO;
using OutOfService;
using UnityEngine;

namespace LotteWorld.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class LWCheckpoint : MonoBehaviour
    {
        const int Format = 1;
        const string FileName = "lotteworld-checkpoint.json";

        [Serializable]
        sealed class Record
        {
            public int version;
            public string[] collected;
        }

        static bool restoreNext;   // 다음에 롯데월드가 열릴 때 기록을 되살릴지
        readonly List<string> collected = new List<string>();
        MarketInteractable[] fuses = Array.Empty<MarketInteractable>();

        public static string SaveFile => Path.Combine(Application.persistentDataPath, FileName);
        public static bool CanContinue => Read() != null;

        /// <summary>다음에 열리는 롯데월드에서 저장한 퓨즈를 되살린다 (이어하기·사망 후 다시 시작).</summary>
        public static void PrepareContinue() { restoreNext = true; }

        /// <summary>새 게임: 예전 롯데월드 기록을 지운다.</summary>
        public static void Clear()
        {
            restoreNext = false;
            try { if (File.Exists(SaveFile)) File.Delete(SaveFile); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Debug.LogWarning("[LWCheckpoint] 기록을 지우지 못함: " + ex.GetType().Name); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() { restoreNext = false; }

        void OnEnable() { MarketGame.FuseCollected += OnFuse; MarketGame.Finished += OnFinished; }
        void OnDisable() { MarketGame.FuseCollected -= OnFuse; MarketGame.Finished -= OnFinished; }

        void Start()
        {
            var all = FindObjectsByType<MarketInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var list = new List<MarketInteractable>();
            foreach (var i in all) if (i.kind == MarketInteractable.Kind.Fuse) list.Add(i);
            fuses = list.ToArray();

            bool restore = restoreNext;
            restoreNext = false;
            var data = restore ? Read() : null;
            if (data != null) Restore(data);
            else
            {
                Write();   // 롯데월드에 처음 들어옴: 빈 기록 (이어하기를 누르면 여기서부터)
                if (CanContinue) MarketCheckpoint.Clear();   // 마트는 끝났으니 타이틀에 '마트 이어하기'가 남지 않게
            }
        }

        void Restore(Record data)
        {
            var game = MarketGame.Instance;
            if (game == null) return;
            ignoreEvents = true;
            try
            {
                foreach (var fuse in fuses)
                {
                    if (fuse == null || Array.IndexOf(data.collected, Key(fuse)) < 0) continue;
                    if (game.fuses >= game.fusesNeeded) break;
                    fuse.RestoreCollected();
                    collected.Add(Key(fuse));
                    game.CollectFuse();   // 다 모이면 LWGame 이 놀이기구·탈출로를 연다
                }
            }
            finally { ignoreEvents = false; }
            if (collected.Count > 0) game.Show($"저장된 {OutOfService.GameNames.Park} 진행을 불러왔습니다. 퓨즈 {game.fuses}/{game.fusesNeeded}", 5f);
        }

        bool ignoreEvents;

        void OnFuse(int have, int need)
        {
            if (ignoreEvents) return;
            foreach (var fuse in fuses)
                if (fuse != null && fuse.Collected && !collected.Contains(Key(fuse))) collected.Add(Key(fuse));
            Write();
        }

        // 다음 맵(대학교)이 있으면 여기서 지우지 않는다: 대학교에 도착하면 UniCheckpoint 가 지운다 (탈출 화면에서 나가도 이어할 저장이 남게)
        void OnFinished() { if (!GameFlow.HasNextLevel) Clear(); }

        // 퓨즈 이름 + 놓인 자리 (같은 이름이 여럿이어도 구분되고, 씬을 다시 열어도 같음)
        static string Key(MarketInteractable fuse)
        {
            Vector3 p = fuse.transform.position;
            return fuse.name + "@" + Mathf.RoundToInt(p.x * 10f) + "," + Mathf.RoundToInt(p.y * 10f) + "," + Mathf.RoundToInt(p.z * 10f);
        }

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
                Debug.LogWarning("[LWCheckpoint] 저장 실패: " + ex.GetType().Name);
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
