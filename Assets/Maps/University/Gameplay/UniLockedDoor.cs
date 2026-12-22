// UniLockedDoor.cs — 대학교의 잠긴 문. E 를 누르면 손잡이만 덜컥거린다.
using OutOfService;
using UnityEngine;

namespace Hanul
{
    [DisallowMultipleComponent]
    public sealed class UniLockedDoor : MonoBehaviour, IInteractable
    {
        public string message = "잠겨 있다.";
        static AudioClip rattle;
        float next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { rattle = null; }

        // 덜컥 소리는 씬이 열릴 때 미리 만들어 둔다 (처음 누를 때 만들면 그 순간 수십 ms 끊긴다).
        // 잠긴 문이 수십 곳이지만 맨 먼저 깨어난 문 하나만 만들고, 나머지는 그 소리를 함께 쓴다
        void Awake() { if (rattle == null) rattle = MakeRattle(); }

        public string GetPrompt(PlayerInteractor interactor) { return "[E] 문 열기"; }

        public bool CanInteract(PlayerInteractor interactor)
        {
            var g = MarketGame.Instance;
            return isActiveAndEnabled && (g == null || (!g.failed && !g.finished));
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (Time.time < next) return;
            next = Time.time + 0.5f;
            HudMessage.Show(message, 2f);
            if (rattle == null) rattle = MakeRattle();   // 보통은 Awake 에서 이미 만들었다. 소리가 지워진 경우에만 다시 만든다
            Vector3 p = interactor ? Vector3.Lerp(transform.position + Vector3.up * 1.0f, interactor.transform.position, 0.4f) : transform.position;
            UniSound.At(rattle, p, 0.8f, Random.Range(0.94f, 1.06f), 14f);
            NoiseEvents.Emit(p, 5f, gameObject);
        }

        // 손잡이를 두 번 돌려 보는 "덜컥 덜컥" (소리 파일 없이 만든다)
        static AudioClip MakeRattle()
        {
            const int rate = 44100;
            var data = new float[(int)(rate * 0.62f)];
            var rng = new System.Random(31);
            float[] hits = { 0f, 0.075f, 0.30f, 0.365f, 0.43f };
            float[] loud = { 0.9f, 0.6f, 0.8f, 0.5f, 0.35f };
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate, v = 0f;
                low += ((float)rng.NextDouble() * 2f - 1f - low) * 0.42f;
                for (int h = 0; h < hits.Length; h++)
                {
                    float x = t - hits[h];
                    if (x < 0f) continue;
                    float env = Mathf.Exp(-x * 85f);
                    v += loud[h] * (low * 0.9f * env + Mathf.Sin(2f * Mathf.PI * 1180f * x) * 0.16f * Mathf.Exp(-x * 48f) + Mathf.Sin(2f * Mathf.PI * 168f * x) * 0.5f * Mathf.Exp(-x * 36f));
                }
                data[i] = Mathf.Clamp(v, -1f, 1f);
            }
            var clip = AudioClip.Create("DoorRattle", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
