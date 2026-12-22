// UniPower.cs — 비상 전원. 퓨즈를 다 모으면 건물 등이 깜빡이며 일부 켜진다 (맵의 절정)
//   등마다 실제 조명을 다는 대신, 등 겉모습은 모두 켜고 빛은 카메라에서 가까운 등 몇 개에만 옮겨 다니며 붙인다 (그림자 없는 점 조명).
using System;
using System.Collections.Generic;
using OutOfService;
using UnityEngine;

namespace Hanul
{
    [DisallowMultipleComponent]
    public sealed class UniPower : MonoBehaviour
    {
        [Serializable]
        public struct Lamp
        {
            public Renderer renderer;
            [Tooltip("빛이 나올 자리 (월드)")] public Vector3 at;
            [Tooltip("UniWorld 칸 번호")] public int cell;
        }

        public Lamp[] lamps = Array.Empty<Lamp>();
        [Tooltip("꺼진 등 재질 → 켜진 등 재질 (짝을 맞춰서)")] public Material[] off, on;
        [Tooltip("동시에 켜 두는 실제 조명 수")] public int lights = 7;
        public float range = 9.5f, intensity = 5.5f;
        public Color color = new Color(0.86f, 0.94f, 1f);
        public AudioClip breaker, buzz;

        public bool IsOn { get; private set; }

        const float Flicker = 1.3f;   // 등 하나가 켜지면서 깜빡이는 시간 (초). Restore·Level·Update 가 같은 값을 본다

        sealed class Slot { public Light light; public int lamp = -1; public float level; }
        readonly List<Slot> slots = new List<Slot>();
        float[] start, phase;
        bool[] lit;
        float began, nextPick;
        bool settle;   // 이어하기로 이미 켜진 채 시작한 직후: 실제 조명을 서서히 옮기지 않고 바로 맞춘다 (Update 참고)
        AudioSource hum;
        readonly List<int> near = new List<int>();

        public void Restore(bool instant)
        {
            if (IsOn) return;
            IsOn = true;
            began = Time.time;
            settle = instant;
            start = new float[lamps.Length]; phase = new float[lamps.Length]; lit = new bool[lamps.Length];
            var rng = new System.Random(5);
            var cam = MarketPlayer.Instance ? MarketPlayer.Instance.transform.position : Vector3.zero;
            for (int i = 0; i < lamps.Length; i++)
            {
                // 가까운 등부터 차례로 번지며 켜진다
                // 이어하기(instant)는 깜빡임까지 이미 끝난 때로 맞춘다: 0 으로 두면 로딩 화면이 걷히자마자 건물의 등이 모두 Flicker 초 동안 깜빡인다
                start[i] = instant ? -Flicker : 0.9f + Mathf.Min(6f, Vector3.Distance(cam, lamps[i].at) * 0.07f) + (float)rng.NextDouble() * 1.3f;
                phase[i] = (float)rng.NextDouble() * 50f;
            }
            for (int i = 0; i < lights; i++)
            {
                var go = new GameObject("Power light " + i);
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point; l.color = color; l.range = range; l.intensity = 0f; l.shadows = LightShadows.None; l.enabled = false;
                slots.Add(new Slot { light = l });
            }
            if (!instant && MarketPlayer.Instance) UniSound.At(breaker, MarketPlayer.Instance.transform.position + Vector3.up * 2f, 1f, 0.8f, 40f);
            if (buzz)
            {
                hum = new GameObject("Power hum").AddComponent<AudioSource>();
                hum.transform.SetParent(transform, false);
                hum.clip = buzz; hum.loop = true; hum.spatialBlend = 1f; hum.rolloffMode = AudioRolloffMode.Linear; hum.minDistance = 1f; hum.maxDistance = 9f; hum.volume = 0.22f; hum.dopplerLevel = 0f;
                hum.Play();
            }
        }

        // 켜지는 순간 몇 번 깜빡이고, 그 뒤로는 거의 일정하다. 스무 개에 하나쯤은 계속 깜빡인다
        float Level(int i, float now)
        {
            float t = now - began - start[i];
            if (t < 0f) return 0f;
            float n = Mathf.PerlinNoise(phase[i] + now * 11f, 0.37f);
            if (t < Flicker) return n > 0.52f ? 0.35f + 0.65f * t / Flicker : 0.04f;
            if (i % 19 == 7) return n > 0.36f ? 0.95f : 0.12f;
            return 0.94f + 0.06f * n;
        }

        void Update()
        {
            if (!IsOn) return;
            float now = Time.time;
            var world = UniWorld.Instance; bool hasWorld = world;
            for (int i = 0; i < lamps.Length; i++)
            {
                // 깜빡임이 끝난 등은 안 보이는 칸에 있는 동안 켜진 채로 둔다: "계속 깜빡이는 등"이 아무도 못 보는 층에서 재질을 초당 여러 번 바꾸지 않게 (칸이 다시 보이면 이어서 깜빡인다)
                bool want = (hasWorld && now - began - start[i] >= Flicker && !world.IsShown(lamps[i].cell)) || Level(i, now) > 0.2f;
                if (want == lit[i]) continue;
                lit[i] = want;
                var r = lamps[i].renderer;
                if (!r) continue;
                for (int k = 0; k < off.Length; k++) UniElevator.Swap(r, want ? off[k] : on[k], want ? on[k] : off[k]);
            }
            var player = MarketPlayer.Instance;
            Vector3 eye = player && player.viewCamera ? player.viewCamera.transform.position : transform.position;
            // 이어하기로 이미 켜진 채 시작했으면(settle) 처음에는 실제 조명을 매 프레임 다시 골라 바로 그 밝기로 둔다.
            // 로딩 화면이 걷히는 동안은 게임 시간이 멈춰 있어(GameFlow 가 timeScale 을 0 으로 둔다) 평소처럼 서서히 켜면 꺼진 채 드러났다가 뒤늦게 켜지고, 가려진 칸이 정해지기 전에 고른 자리에서 옮겨 가는 것까지 보인다
            bool snap = settle;
            if (snap)
            {
                settle = now - began < 0.2f;   // 게임 시간이 흐르기 시작하면 곧 평소 방식으로 돌아간다
                foreach (var s in slots) { s.lamp = -1; s.level = 0f; }
            }
            if (snap || now >= nextPick) { nextPick = now + 0.15f; Pick(eye); }
            float dt = Time.deltaTime;
            foreach (var s in slots)
            {
                float goal = s.lamp >= 0 && near.Contains(s.lamp) ? Level(s.lamp, now) : 0f;
                bool fade = s.lamp >= 0 && !near.Contains(s.lamp);
                s.level = snap ? goal : fade ? Mathf.MoveTowards(s.level, 0f, dt * 3f) : Mathf.MoveTowards(s.level, goal, dt * (goal < s.level ? 30f : 9f));
                if (fade && s.level <= 0f) s.lamp = -1;
                s.light.enabled = s.level > 0.01f;
                s.light.intensity = intensity * s.level;
            }
            if (hum && near.Count > 0) hum.transform.position = lamps[near[0]].at;
        }

        // 보이는 칸의 등 가운데 가까운 것부터 고른다
        void Pick(Vector3 eye)
        {
            near.Clear();
            var world = UniWorld.Instance;
            for (int n = 0; n < lights; n++)
            {
                int best = -1; float bd = 26f * 26f;
                for (int i = 0; i < lamps.Length; i++)
                {
                    if (near.Contains(i) || now0(i) || (world && !world.IsShown(lamps[i].cell))) continue;
                    float d = (lamps[i].at - eye).sqrMagnitude;
                    if (d < bd) { bd = d; best = i; }
                }
                if (best < 0) break;
                near.Add(best);
            }
            foreach (int i in near)
            {
                bool has = false;
                foreach (var s in slots) if (s.lamp == i) has = true;
                if (has) continue;
                foreach (var s in slots)
                    if (s.lamp < 0) { s.lamp = i; s.level = 0f; s.light.transform.position = lamps[i].at; break; }
            }
        }

        bool now0(int i) { return Time.time - began < start[i]; }   // 아직 안 켜진 등
    }
}
