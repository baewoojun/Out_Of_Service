// UniSound.cs — 대학교 맵에서 쓰는 한 번짜리 소리
using UnityEngine;

namespace Hanul
{
    /// <summary>대학교 맵에서 쓰는 한 번짜리 소리</summary>
    public static class UniSound
    {
        public static void At(AudioClip clip, Vector3 p, float volume, float pitch = 1f, float far = 22f)
        {
            if (!clip) return;
            var go = new GameObject("Sound " + clip.name);
            go.transform.position = p;
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.volume = volume; s.pitch = pitch; s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 1.5f; s.maxDistance = far; s.dopplerLevel = 0f;
            s.Play();
            Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.2f);
        }
    }
}
