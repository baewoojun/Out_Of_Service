// UniAmbience.cs — 빈 건물 소리: 낮게 깔리는 바람과, 가끔 멀리서 들리는 소리
//   괴물 소리가 아니라 건물 소리다. 괴물이 듣는 소음(NoiseEvents)은 내지 않는다.
using OutOfService;
using UnityEngine;

namespace Hanul
{
    [DisallowMultipleComponent]
    public sealed class UniAmbience : MonoBehaviour
    {
        public AudioClip wind;
        [Range(0f, 1f)] public float windVolume = 0.16f;
        [Tooltip("멀리서 가끔 나는 소리")] public AudioClip[] distant = new AudioClip[0];
        public Vector2 gap = new Vector2(28f, 75f);

        AudioSource bed;
        float next;

        void Start()
        {
            if (wind)
            {
                bed = gameObject.AddComponent<AudioSource>();
                bed.clip = wind; bed.loop = true; bed.spatialBlend = 0f; bed.volume = 0f; bed.pitch = 0.72f; bed.priority = 200;
                bed.Play();
            }
            next = Time.time + Random.Range(gap.x, gap.y);
        }

        void Update()
        {
            if (bed) bed.volume = Mathf.MoveTowards(bed.volume, windVolume * (0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 0.07f, 0.5f)), Time.deltaTime * 0.08f);
            if (Time.time < next || distant.Length == 0) return;
            next = Time.time + Random.Range(gap.x, gap.y);
            var p = MarketPlayer.Instance;
            var g = MarketGame.Instance;
            if (!p || (g && (g.failed || g.finished))) return;
            Vector2 d = Random.insideUnitCircle.normalized * Random.Range(16f, 26f);
            UniSound.At(distant[Random.Range(0, distant.Length)], p.transform.position + new Vector3(d.x, Random.Range(-4f, 5f), d.y), 0.5f, Random.Range(0.6f, 0.82f), 46f);
        }
    }
}
