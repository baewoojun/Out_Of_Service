// DebugTeleport.cs — 테스트용 순간이동 (에디터 · Development Build 에서만 동작, 정식 빌드에는 들어가지 않음).
//   F8         : 시식 아줌마 앞으로 순간이동. 여러 명이면 누를 때마다 다음 아줌마.
//   Shift + F8 : 괴물(토끼·거북이·마네킹 등) 앞으로 순간이동. 누를 때마다 다음 괴물.
// 대상 정면 쪽 standOff 만큼 떨어진 바닥에 서서, 대상을 바라보게 놓는다.
// 씬에 따로 붙일 필요 없음: 플레이를 시작하면 스스로 생긴다.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OutOfService
{
    public sealed class DebugTeleport : MonoBehaviour
    {
        [Tooltip("대상에서 떨어져 설 거리(m)")] public float standOff = 2.2f;

        int ajummaIndex = -1, monsterIndex = -1;
        string toast;
        float toastUntil;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindAnyObjectByType<DebugTeleport>() != null) return;
            var go = new GameObject("[Debug Teleport]");
            DontDestroyOnLoad(go);
            go.AddComponent<DebugTeleport>();
        }
#endif

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.f8Key.wasPressedThisFrame) return;
            bool monsters = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            var targets = monsters ? FindMonsters() : FindAjummas();
            if (targets.Count == 0)
            {
                Show(monsters ? "이 씬에 괴물이 없습니다" : "이 씬에 시식 아줌마가 없습니다");
                return;
            }
            int i = monsters ? (monsterIndex = (monsterIndex + 1) % targets.Count)
                             : (ajummaIndex = (ajummaIndex + 1) % targets.Count);
            if (TeleportTo(targets[i]))
                Show((monsters ? "괴물" : "아줌마") + " 앞으로 이동 (" + (i + 1) + "/" + targets.Count + "): " + targets[i].name);
        }

        static List<Transform> FindAjummas()
        {
            var list = new List<Transform>();
            foreach (var a in FindObjectsByType<BunnyMonsterKit.AjummaSampler>(FindObjectsSortMode.InstanceID)) list.Add(a.transform);
            foreach (var v in FindObjectsByType<MarketAjummaVisual>(FindObjectsSortMode.InstanceID)) list.Add(v.transform);
            return list;
        }

        static List<Transform> FindMonsters()
        {
            var list = new List<Transform>();
            foreach (var b in FindObjectsByType<BunnyMonsterKit.BunnyMonster>(FindObjectsSortMode.InstanceID))
                if (b.isActiveAndEnabled) list.Add(b.transform);
            foreach (var t in FindObjectsByType<MarketThreat>(FindObjectsSortMode.InstanceID))
                if (t.isActiveAndEnabled) list.Add(t.transform);
            return list;
        }

        bool TeleportTo(Transform target)
        {
            var player = FindAnyObjectByType<PlayerController>();
            if (player == null) { Show("플레이어(PlayerController)를 찾지 못했습니다"); return false; }

            Vector3 forward = Vector3.ProjectOnPlane(target.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 spot = target.position + forward * standOff;

            // 바닥 높이 맞추기 (대상 높이 위쪽에서 아래로 쏜다; 플레이어·대상 자신은 무시)
            var hits = Physics.RaycastAll(spot + Vector3.up * 2f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            foreach (var h in hits)
            {
                if (h.transform.IsChildOf(player.transform) || h.transform.IsChildOf(target)) continue;
                if (h.distance < best) { best = h.distance; spot = h.point + Vector3.up * 0.05f; }
            }

            player.Teleport(spot, Quaternion.LookRotation(-forward, Vector3.up));
            return true;
        }

        void Show(string message)
        {
            toast = message;
            toastUntil = Time.unscaledTime + 2.5f;
            Debug.Log("[DebugTeleport] " + message);
        }

        void OnGUI()
        {
            if (string.IsNullOrEmpty(toast) || Time.unscaledTime > toastUntil) return;
            var style = new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            GUI.Box(new Rect(Screen.width * 0.5f - 260f, 24f, 520f, 36f), toast, style);
        }
    }
}
