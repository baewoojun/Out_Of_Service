// 테스터용 트레이너: 게임 중 F9 로 열고 닫는다. 어느 씬이든 자동으로 붙는다(마트·롯데월드).
//  - 퓨즈 다 모으기 / 남은 퓨즈·탈출구로 순간이동
//  - 스태미나 무한, 손전등 배터리 무한, 무적, 괴물 멈추기
// 창이 열려 있는 동안 게임 시간은 멈추고 마우스 커서가 풀린다. 닫으면 원래대로.
// 출시 빌드에서 빼려면 Player Settings > Scripting Define Symbols 에 OOS_NO_TRAINER 를 넣는다.
using System.Collections.Generic;
using BunnyMonsterKit;
using LotteWorld.Gameplay;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace OutOfService
{
    public class TesterTrainer : MonoBehaviour
    {
        public static TesterTrainer Instance { get; private set; }
        public static bool IsOpen => Instance && Instance.open;
        const Key ToggleKey = Key.F9;

        bool open;
        bool infiniteStamina, infiniteBattery, godMode, freezeMonsters;
        float previousTimeScale = 1f;
        CursorLockMode previousLock;
        bool previousCursorVisible;
        string status = "";
        Vector2 scroll;

        // 켜기 전 값을 기억했다가 끌 때 되돌린다
        PlayerStamina stamina; float staminaDrain = -1f;
        Flashlight flashlight; float batteryDrain = -1f;
        PlayerDeath death;
        readonly List<Behaviour> frozen = new List<Behaviour>();
        readonly List<NavMeshAgent> frozenAgents = new List<NavMeshAgent>();

        GUIStyle titleStyle, labelStyle, buttonStyle, toggleStyle;

#if !OOS_NO_TRAINER
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance) return;
            var go = new GameObject("[Tester Trainer]");
            DontDestroyOnLoad(go);
            go.AddComponent<TesterTrainer>();
            Debug.Log("[TesterTrainer] 준비됨: F9 로 열기");
        }
#endif

        void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (_, __) => FixMarketExit();
            FixMarketExit();
        }

        // 예전에 구운 마트 씬은 정문 판정 상자가 유리 자동문 뒤(z -44.7)에 있어 E 가 문에 막힌다.
        // 씬을 다시 굽지 않은 빌드에서도 되도록 문 앞쪽으로 옮긴다. 이미 고친 씬에서는 아무것도 하지 않는다.
        static void FixMarketExit()
        {
            var exit = GameObject.Find("LOCKED FRONT EXIT - E");
            if (!exit || exit.transform.position.z > -43.6f) return;
            var t = exit.transform;
            t.position = new Vector3(0f, 1.5f, -43.45f);
            Vector3 p = t.parent ? t.parent.lossyScale : Vector3.one;
            t.localScale = new Vector3(11.6f / p.x, 3f / p.y, 0.2f / p.z);
            var r = exit.GetComponent<Renderer>();
            if (r) r.enabled = false;
            Physics.SyncTransforms();
            Debug.Log("[TesterTrainer] 마트 정문 판정을 유리문 앞으로 옮김");
        }

        void Update()
        {
            if (HomewayRoom.Active) return;
            var kb = Keyboard.current;
            if (kb != null && kb[ToggleKey].wasPressedThisFrame && !PauseMenu.IsOpen) SetOpen(!open);
            if (open && kb != null && kb.escapeKey.wasPressedThisFrame) SetOpen(false);
            ApplyCheats();
        }

        void SetOpen(bool value)
        {
            if (open == value) return;
            open = value;
            var reader = FindAnyObjectByType<PlayerInputReader>();
            if (open)
            {
                previousTimeScale = Time.timeScale; Time.timeScale = 0f;
                previousLock = Cursor.lockState; previousCursorVisible = Cursor.visible;
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
                if (reader) reader.InputEnabled = false;   // 창을 클릭해도 커서를 다시 잠그지 않게
                status = "";
            }
            else
            {
                Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;
                Cursor.lockState = previousLock == CursorLockMode.None ? CursorLockMode.Locked : previousLock;
                Cursor.visible = previousLock == CursorLockMode.None ? false : previousCursorVisible;
                if (reader) reader.InputEnabled = true;
            }
        }

        // ===== 매 프레임 적용 =====
        void ApplyCheats()
        {
            if (!stamina) { stamina = FindAnyObjectByType<PlayerStamina>(); staminaDrain = -1f; }
            if (stamina && stamina.Model != null)
            {
                if (infiniteStamina)
                {
                    if (staminaDrain < 0f) staminaDrain = stamina.Model.DrainPerSecond;
                    stamina.Model.DrainPerSecond = 0f;
                    if (stamina.Current < stamina.maxStamina) stamina.Restore(stamina.maxStamina);
                }
                else if (staminaDrain >= 0f) { stamina.Model.DrainPerSecond = staminaDrain; staminaDrain = -1f; }
            }

            if (!flashlight) { flashlight = FindAnyObjectByType<Flashlight>(); batteryDrain = -1f; }
            if (flashlight && flashlight.Battery != null)
            {
                if (infiniteBattery)
                {
                    if (batteryDrain < 0f) batteryDrain = flashlight.Battery.DrainPerSecond;
                    flashlight.Battery.DrainPerSecond = 0f;
                    if (flashlight.Battery.Charge < 1f) flashlight.Battery.SetCharge(1f);
                }
                else if (batteryDrain >= 0f) { flashlight.Battery.DrainPerSecond = batteryDrain; batteryDrain = -1f; }
            }

            if (!death) death = FindAnyObjectByType<PlayerDeath>();
            if (death && godMode) death.invulnerable = true;

            if (freezeMonsters) FreezeNewMonsters();
        }

        void SetGod(bool on)
        {
            godMode = on;
            if (!death) death = FindAnyObjectByType<PlayerDeath>();
            if (death) death.invulnerable = on;
        }

        void SetFreeze(bool on)
        {
            freezeMonsters = on;
            if (on) { FreezeNewMonsters(); return; }
            foreach (var b in frozen) if (b) b.enabled = true;
            foreach (var a in frozenAgents) if (a && a.isActiveAndEnabled && a.isOnNavMesh) a.isStopped = false;
            frozen.Clear(); frozenAgents.Clear();
        }

        void FreezeNewMonsters()
        {
            foreach (var m in FindObjectsByType<LWMonster>(FindObjectsInactive.Exclude)) Freeze(m);
            foreach (var m in FindObjectsByType<BunnyMonster>(FindObjectsInactive.Exclude)) Freeze(m);
            foreach (var m in FindObjectsByType<MarketThreat>(FindObjectsInactive.Exclude)) Freeze(m);
        }

        void Freeze(Behaviour b)
        {
            if (!b.enabled) return;
            b.enabled = false; frozen.Add(b);
            var agent = b.GetComponent<NavMeshAgent>();
            if (agent && agent.isActiveAndEnabled && agent.isOnNavMesh) { agent.isStopped = true; agent.velocity = Vector3.zero; frozenAgents.Add(agent); }
        }

        // ===== 버튼 동작 =====
        void CollectAllFuses()
        {
            var game = MarketGame.Instance;
            if (!game) { status = "이 씬에는 퓨즈 게임이 없습니다."; return; }
            int before = game.fuses;
            foreach (var f in Fuses()) { if (game.HasAllFuses) break; f.Use(); }
            while (!game.HasAllFuses) game.CollectFuse();
            status = $"퓨즈 {before} → {game.fuses}/{game.fusesNeeded}";
        }

        static List<MarketInteractable> Fuses()
        {
            var list = new List<MarketInteractable>();
            foreach (var i in FindObjectsByType<MarketInteractable>(FindObjectsInactive.Exclude))
                if (i.kind == MarketInteractable.Kind.Fuse) list.Add(i);
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list;
        }

        static MarketInteractable Exit()
        {
            foreach (var i in FindObjectsByType<MarketInteractable>(FindObjectsInactive.Exclude))
                if (i.kind == MarketInteractable.Kind.Exit) return i;
            return null;
        }

        // 대상 앞 바닥으로 플레이어를 옮긴다 (탈출구는 매장 안쪽 1.5 m)
        void TeleportTo(Transform target, Vector3 offset)
        {
            var player = PlayerRoot();
            if (!player) { status = "플레이어를 찾지 못했습니다."; return; }
            Vector3 p = target.position + offset;
            float best = float.MaxValue; Vector3 ground = p;
            foreach (var hit in Physics.RaycastAll(p + Vector3.up * 1.5f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(player) && hit.distance < best) { best = hit.distance; ground = hit.point; }
            p = ground;
            var cc = player.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            player.position = p + Vector3.up * 0.05f;
            Vector3 look = target.position - player.position; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) player.rotation = Quaternion.LookRotation(look);
            if (cc) cc.enabled = true;
            Physics.SyncTransforms();
            status = target.name + " 앞으로 이동";
        }

        static Transform PlayerRoot()
        {
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc) return pc.transform;
            if (MarketPlayer.Instance) return MarketPlayer.Instance.transform;
            var tagged = GameObject.FindGameObjectWithTag("Player");
            return tagged ? tagged.transform : null;
        }

        // ===== 화면 =====
        void OnGUI()
        {
            if (!open) return;
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
                labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true, normal = { textColor = new Color(0.85f, 0.85f, 0.85f) } };
                buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 15, fixedHeight = 32 };
                toggleStyle = new GUIStyle(GUI.skin.toggle) { fontSize = 15, fixedHeight = 28, normal = { textColor = Color.white }, onNormal = { textColor = new Color(1f, 0.85f, 0.3f) } };
            }
            float w = 380f, h = Mathf.Min(560f, Screen.height - 40f);
            var area = new Rect(20f, 20f, w, h);
            GUI.color = new Color(0f, 0f, 0f, 0.82f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(area.x + 14f, area.y + 12f, w - 28f, h - 24f));
            GUILayout.Label("테스터 트레이너", titleStyle);
            GUILayout.Label("F9 / Esc 닫기 · 열려 있는 동안 게임 멈춤", labelStyle);
            GUILayout.Space(8f);
            scroll = GUILayout.BeginScrollView(scroll);

            var game = MarketGame.Instance;
            GUILayout.Label(game ? $"퓨즈 {game.fuses}/{game.fusesNeeded}" : "퓨즈 게임 없음", labelStyle);
            if (GUILayout.Button("퓨즈 다 모으기", buttonStyle)) CollectAllFuses();
            GUILayout.Space(6f);

            bool s = GUILayout.Toggle(infiniteStamina, "  스태미나 무한", toggleStyle);
            if (s != infiniteStamina) infiniteStamina = s;
            bool b = GUILayout.Toggle(infiniteBattery, "  손전등 배터리 무한", toggleStyle);
            if (b != infiniteBattery) infiniteBattery = b;
            bool g = GUILayout.Toggle(godMode, "  무적 (괴물·추락·물에 안 죽음)", toggleStyle);
            if (g != godMode) SetGod(g);
            bool f = GUILayout.Toggle(freezeMonsters, "  괴물 멈추기", toggleStyle);
            if (f != freezeMonsters) SetFreeze(f);

            GUILayout.Space(10f);
            GUILayout.Label("순간이동", labelStyle);
            var exit = Exit();
            if (exit && GUILayout.Button("탈출구 앞", buttonStyle))
                TeleportTo(exit.transform, ExitInside(exit.transform));
            foreach (var fuse in Fuses())
                if (GUILayout.Button(fuse.name, buttonStyle)) TeleportTo(fuse.transform, AwayFromWall(fuse.transform));

            GUILayout.EndScrollView();
            if (status.Length > 0) GUILayout.Label(status, labelStyle);
            GUILayout.EndArea();
        }

        // 탈출구 상자의 얇은 축 방향으로, 매장 쪽(바닥이 있는 쪽)에 1.5 m 떨어진 자리
        static Vector3 ExitInside(Transform exit)
        {
            var n = exit.lossyScale.z <= exit.lossyScale.x ? exit.forward : exit.right; n.y = 0f; n.Normalize();
            foreach (var sign in new[] { 1f, -1f })
            {
                var o = exit.position + n * sign * 1.5f;
                if (Physics.Raycast(o + Vector3.up, Vector3.down, out RaycastHit hit, 4f, ~0, QueryTriggerInteraction.Ignore)
                    && !Physics.Linecast(exit.position + n * sign * 0.2f, o, ~0, QueryTriggerInteraction.Ignore))
                    return n * sign * 1.5f;
            }
            return n * 1.5f;
        }

        // 퓨즈가 벽에 붙어 있으면 벽 반대쪽(열린 쪽)으로 1 m 떨어진 자리
        static Vector3 AwayFromWall(Transform fuse)
        {
            Vector3 best = Vector3.zero; float bestFree = -1f;
            for (int i = 0; i < 8; i++)
            {
                var d = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                float free = Physics.Raycast(fuse.position, d, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : 3f;
                if (free > bestFree) { bestFree = free; best = d; }
            }
            return best * Mathf.Min(1.0f, Mathf.Max(0f, bestFree - 0.6f));
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                if (open) SetOpen(false);
                Instance = null;
            }
        }
    }
}
