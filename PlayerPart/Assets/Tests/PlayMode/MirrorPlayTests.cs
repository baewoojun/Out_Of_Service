#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OutOfService.Tests
{
    /// <summary>
    /// QA 테스트 씬을 실제로 실행해서 확인 (Play 모드).
    /// 거울 앞에 서서 손전등·아이템을 든 채로 화면을 찍어 Logs/Play_*.png 로 저장.
    /// </summary>
    public class MirrorPlayTests
    {
        private const string ScenePath = "Assets/QA_TestScene/QA_TestScene.unity";
        private static string OutDir { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs")); } }

        [UnityTest]
        public IEnumerator MirrorShowsPlayerHoldingItems()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;

            var pc = Object.FindFirstObjectByType<PlayerController>();
            Assert.IsNotNull(pc, "플레이어 없음");
            var input = pc.GetComponent<PlayerInputReader>();
            if (input != null) input.InputEnabled = false;

            // 오른손에 들 아이템 지급 (들고 있는 모델이 있는 첫 아이템)
            var inv = pc.GetComponent<PlayerInventory>();
            var hud = Object.FindFirstObjectByType<OutOfService.QA.DebugHUD>();
            ItemData give = null;
            if (hud != null && hud.giveItems != null)
                foreach (var it in hud.giveItems) if (it != null && it.heldPrefab != null) { give = it; break; }
            Assert.IsNotNull(give, "들 수 있는 아이템 없음");
            inv.Add(give, 1);
            for (int i = 0; i < 9; i++) { inv.Select(i); if (inv.SelectedItem == give) break; }

            var fl = Object.FindFirstObjectByType<Flashlight>();
            if (fl != null && !fl.IsOn) fl.Toggle();

            // 거울 앞 1.5m, 거울을 바라봄
            var mirror = Object.FindFirstObjectByType<Mirror>();
            Assert.IsNotNull(mirror, "거울 없음");
            Transform root = mirror.transform.parent;
            pc.Teleport(root.position + root.forward * 1.5f, Quaternion.LookRotation(-root.forward));
            SetPitch(pc, 8f);
            for (int i = 0; i < 90; i++) yield return null; // 옷·몸 생성, 팔 IK, 거울 자세 맞춤

            Assert.IsTrue(Mirror.AnyActive, "거울이 반사를 그리지 않음");
            var held = pc.GetComponent<HeldItemView>();
            Assert.IsTrue(held.RightHolding, "오른손에 아이템이 안 보임");
            Assert.IsTrue(held.LeftHolding, "왼손에 손전등이 안 보임");
            int clones = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.parent == null && t.name.EndsWith("(Mirror)")) clones++;
            Assert.AreEqual(2, clones, "거울 속 손에 든 아이템 복제본 수");

            Capture(mirror, Camera.main, "Play_Mirror.png");

            // 거울 쪽으로 다가가서 손 부분 크게
            pc.Teleport(root.position + root.forward * 0.9f, Quaternion.LookRotation(-root.forward));
            SetPitch(pc, 18f);
            for (int i = 0; i < 30; i++) yield return null;
            Capture(mirror, Camera.main, "Play_Mirror_Close.png");

            // 빈손(오른손)으로 편하게 서 있기: 손전등만 들고 오른팔은 내림
            for (int i = 8; i >= 0; i--) { inv.Select(i); if (inv.SelectedItem == null) break; }
            pc.Teleport(root.position + root.forward * 1.6f, Quaternion.LookRotation(-root.forward));
            SetPitch(pc, 6f);
            yield return new WaitForSeconds(1.5f); // 오른팔이 천천히 내려오는 시간
            Assert.IsFalse(held.RightHolding, "빈 슬롯인데 오른손에 아이템");
            Capture(mirror, Camera.main, "Play_Mirror_Idle.png");

            // 고개 숙여 내 몸 보기 (거울 밖)
            pc.Teleport(root.position + root.forward * 4f, Quaternion.LookRotation(root.forward));
            SetPitch(pc, 70f);
            for (int i = 0; i < 30; i++) yield return null;
            Capture(null, Camera.main, "Play_LookDown.png");
        }

        /// <summary>체력 없음: 괴물(DummyMonster)에게 한 번 맞으면 즉사, 무적이면 무시, 부활 가능</summary>
        [UnityTest]
        public IEnumerator OneHitKillsPlayer()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var pc = Object.FindFirstObjectByType<PlayerController>();
            var death = pc.GetComponent<PlayerDeath>();
            Assert.IsNotNull(death, "PlayerDeath 없음");
            IDamageable target = pc.GetComponent<IDamageable>();
            Assert.IsNotNull(target, "괴물이 때릴 IDamageable 없음");
            var monster = Object.FindFirstObjectByType<OutOfService.QA.DummyMonster>();

            death.invulnerable = true;
            target.TakeDamage(1f, monster != null ? monster.gameObject : null);
            Assert.IsFalse(death.IsDead, "무적인데 죽음");

            death.invulnerable = false;
            bool fired = false;
            death.onDied.AddListener(() => fired = true);
            target.TakeDamage(1f, monster != null ? monster.gameObject : null); // 데미지 1 이어도 즉사
            yield return null;
            Assert.IsTrue(death.IsDead, "한 번 맞았는데 안 죽음");
            Assert.IsTrue(fired, "onDied 이벤트 없음");
            Assert.IsFalse(pc.enabled, "죽었는데 움직일 수 있음");
            if (monster != null) Assert.AreEqual(monster.gameObject, death.Killer);

            death.Respawn();
            yield return null;
            Assert.IsFalse(death.IsDead);
            Assert.IsTrue(pc.enabled, "부활 후 못 움직임");
        }

        /// <summary>무전기: 괴물이 가까우면 지지직 (가까울수록 크게), 멀면 조용, 무전기가 없으면 조용</summary>
        [UnityTest]
        public IEnumerator RadioCracklesNearMonster()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var pc = Object.FindFirstObjectByType<PlayerController>();
            var radio = pc.GetComponentInChildren<Radio>();
            var inv = pc.GetComponent<PlayerInventory>();
            var monster = Object.FindFirstObjectByType<OutOfService.QA.DummyMonster>();
            Assert.IsNotNull(radio, "무전기 컴포넌트 없음");
            Assert.IsNotNull(monster, "더미 괴물 없음");
            pc.GetComponent<PlayerDeath>().invulnerable = true; // 괴물 옆에 서도 안 죽게
            monster.enabled = false;                             // 괴물이 움직이지 않게
            Vector3 m = monster.transform.position;

            // 무전기 없음 → 조용
            pc.Teleport(m + new Vector3(0f, -1f, -3f), Quaternion.identity);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(0f, radio.NoiseLevel, 0.001f, "무전기가 없는데 잡음");

            inv.Add(radio.radioItem, 1);
            // 멀리 (감지 범위 밖)
            pc.Teleport(m + new Vector3(0f, -1f, -21.5f), Quaternion.identity);
            yield return new WaitForSeconds(0.6f);
            float far = radio.NoiseLevel;
            // 중간 (12m)
            pc.Teleport(m + new Vector3(0f, -1f, -12f), Quaternion.identity);
            yield return new WaitForSeconds(1.2f);
            float mid = radio.NoiseLevel;
            var src = radio.staticSource;
            Assert.IsNotNull(src.clip, "잡음 소리가 없음");
            Assert.IsTrue(src.isPlaying, "12m 인데 소리가 안 남");
            float midVol = src.volume;
            // 가까이 (3m)
            pc.Teleport(m + new Vector3(0f, -1f, -3f), Quaternion.identity);
            yield return new WaitForSeconds(1.2f);
            float near = radio.NoiseLevel;
            Debug.Log(string.Format("[RadioTest] far={0:0.00} mid={1:0.00} (vol {2:0.00}) near={3:0.00} (vol {4:0.00}) dist={5:0.0}",
                far, mid, midVol, near, src.volume, radio.NearestMonsterDistance));
            Assert.AreEqual(0f, far, 0.001f, "감지 범위 밖인데 잡음");
            Assert.Greater(mid, 0.2f);
            Assert.Greater(near, 0.95f, "괴물 바로 옆인데 최대가 아님");
            Assert.Greater(src.volume, midVol, "가까운데 중간 거리보다 소리가 작음");
            Assert.Greater(src.volume, radio.maxVolume * radio.loudness * 0.6f, "가까운데 소리가 작음");

            // 들어볼 수 있게 잡음 원본을 WAV 로 저장
            WriteWav(Path.Combine(OutDir, "Radio_Static.wav"), Radio.StaticSamples(44100), 44100);
        }

        private static void WriteWav(string path, float[] samples, int rate)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = samples.Length * 2;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (float f in samples) w.Write((short)Mathf.RoundToInt(Mathf.Clamp(f, -1f, 1f) * 32767f));
            }
        }

        private static void SetPitch(PlayerController pc, float pitch)
        {
            FieldInfo f = typeof(PlayerController).GetField("_pitch", BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null) f.SetValue(pc, pitch);
            if (pc.cameraPivot != null) pc.cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        /// <summary>배치 모드에선 카메라가 저절로 안 그려지므로 거울 → 메인 순서로 직접 그려서 저장</summary>
        private static void Capture(Mirror mirror, Camera cam, string file)
        {
            const int w = 1280, h = 720;
            cam.aspect = (float)w / h;
            if (mirror != null && mirror.ReflectionCamera != null)
            {
                mirror.UpdateCamera(cam);
                Render(mirror.ReflectionCamera, mirror.ReflectionCamera.targetTexture);
            }
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            for (int pass = 0; pass < 2; pass++) Render(cam, rt);

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            Directory.CreateDirectory(OutDir);
            File.WriteAllBytes(Path.Combine(OutDir, file), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
        }

        private static void Render(Camera cam, RenderTexture target)
        {
            var req = new RenderPipeline.StandardRequest();
            if (RenderPipeline.SupportsRenderRequest(cam, req))
            {
                req.destination = target;
                RenderPipeline.SubmitRenderRequest(cam, req);
            }
            else
            {
                var old = cam.targetTexture;
                cam.targetTexture = target;
                cam.Render();
                cam.targetTexture = old;
            }
        }
    }
}
#endif
