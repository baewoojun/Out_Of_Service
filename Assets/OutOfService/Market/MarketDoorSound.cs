// MarketDoorSound.cs — 문을 여닫을 때 나는 소리 (녹음 파일 없이 코드로 합성).
//   여닫이문: 손잡이 "철컥" + 경첩 "끼이익".   미닫이문: 레일을 구르는 "드르륵" + 끝에서 "쿵".
// MarketSwingDoor · MarketSlidingDoor 의 Toggle() 이 부른다 (마트 문, 롯데월드 건물 문 공통). 롯데월드 건물 문은 녹음 클립(openClip/closeClip)을 쓴다.
using UnityEngine;

namespace OutOfService
{
    public static class MarketDoorSound
    {
        /// <summary>전체 크기 (0~1)</summary>
        public static float Volume = 0.9f;

        static AudioClip swing, slide;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { swing = null; slide = null; }

        public static void Play(Vector3 position, bool sliding)
        {
            if (Volume <= 0f) return;
            if (swing == null) { swing = MakeSwing(); slide = MakeSlide(); }
            Play(position, sliding ? slide : swing, Random.Range(0.92f, 1.08f));
        }

        /// <summary>녹음 파일 같은 지정 클립을 문 소리와 같은 거리감으로 튼다 (롯데월드 건물 문)</summary>
        public static void Play(Vector3 position, AudioClip clip) { if (Volume > 0f && clip) Play(position, clip, Random.Range(0.97f, 1.03f)); }

        static void Play(Vector3 position, AudioClip clip, float pitch)
        {
            var go = new GameObject("Door sound");
            go.transform.position = position + Vector3.up * 1.1f;
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = Volume;
            source.pitch = pitch;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 2.5f;
            source.maxDistance = 22f;
            source.dopplerLevel = 0f;
            source.Play();
            Object.Destroy(go, source.clip.length / 0.9f + 0.2f);
        }

        // 손잡이 걸쇠 "철컥"(0~0.08초) 뒤에 경첩이 "끼이익"(0.05~0.85초)
        static AudioClip MakeSwing()
        {
            const int rate = 44100;
            var data = new float[(int)(rate * 0.9f)];
            var rng = new System.Random(7);
            float low = 0f, phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)rate;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                low += (noise - low) * 0.5f;
                float latch = (low * 0.9f + Mathf.Sin(2f * Mathf.PI * 820f * x) * 0.5f) * Mathf.Exp(-x * 60f);

                // 경첩: 느리게 흔들리는 높이의 거친 톱니파 (마찰로 떨리는 소리)
                float t = Mathf.Clamp01((x - 0.05f) / 0.8f);
                float freq = Mathf.Lerp(310f, 520f, t) + 45f * Mathf.Sin(x * 37f) + 22f * Mathf.Sin(x * 113f);
                phase += freq / rate;
                phase -= Mathf.Floor(phase);
                float saw = phase * 2f - 1f;
                float stick = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 23f * x);        // 끊기듯 떨림
                float env = x < 0.05f ? 0f : Mathf.Sin(Mathf.PI * t) * stick;
                float creak = (saw * 0.6f + Mathf.Sin(2f * Mathf.PI * freq * 2.01f * x) * 0.25f + low * 0.15f) * env * 0.42f;

                data[i] = Mathf.Clamp(latch * 0.75f + creak, -1f, 1f);
            }
            return Make("DoorSwing", data, rate);
        }

        // 레일 위를 구르는 "드르륵"(0~0.75초) + 끝에 닿는 "쿵"
        static AudioClip MakeSlide()
        {
            const int rate = 44100;
            var data = new float[(int)(rate * 1.0f)];
            var rng = new System.Random(19);
            float low = 0f, lower = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)rate;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                low += (noise - low) * 0.18f;
                lower += (noise - lower) * 0.04f;
                float roll = 0f;
                if (x < 0.78f)
                {
                    float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(x / 0.78f));
                    float bumps = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 14f * x));   // 바퀴가 레일 이음매를 넘는 떨림
                    roll = (low * 1.3f + lower * 2.2f) * env * bumps * 0.8f;
                }
                float y = x - 0.78f;
                float thud = y > 0f ? (Mathf.Sin(2f * Mathf.PI * 92f * y) * 0.9f + lower * 2f) * Mathf.Exp(-y * 26f) : 0f;
                data[i] = Mathf.Clamp(roll + thud, -1f, 1f);
            }
            return Make("DoorSlide", data, rate);
        }

        static AudioClip Make(string name, float[] data, int rate)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
