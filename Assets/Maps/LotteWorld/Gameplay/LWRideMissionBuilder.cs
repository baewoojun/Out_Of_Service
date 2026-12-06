// LWRideMissionBuilder.cs — 퀴즈 미션(LWRideMission)·스폰 게시판(LWFuseBoard)을 놓음 (조작반은 없음: 기구 앞에서 R)
//   씬에 미션이 없으면 LWGame 이 시작할 때 자동으로 부름 (메뉴를 안 눌러도 플레이하면 생김, 씬에는 저장 안 됨)
//   씬에 저장해 두고 손으로 옮기고 싶으면 Tools > LotteWorld > Gameplay > 2b 퀴즈 미션·게시판만 놓기
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LotteWorld.Gameplay
{
    public static class LWRideMissionBuilder
    {
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        static Material Mat(string name, Color baseColor, Color emission, float metal, float smooth)
        {
            Material m;
            if (mats.TryGetValue(name, out m) && m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            m.SetColor("_BaseColor", baseColor); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            mats[name] = m;
            return m;
        }

        static GameObject Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var g = GameObject.CreatePrimitive(type);
            var c = g.GetComponent<Collider>();
            if (Application.isPlaying) { c.enabled = false; Object.Destroy(c); } else Object.DestroyImmediate(c);
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale;
            g.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        // 바닥 높이 (위에서 아래로 쏴서 가장 가까운 위쪽 면)
        static Vector3 Ground(Vector3 p, float above)
        {
            foreach (var h in Physics.RaycastAll(new Vector3(p.x, p.y + above, p.z), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (h.normal.y > 0.7f) return h.point;
            return p;
        }

        // 미션에 쓰는 기구 (루트 이름). 문제는 LWRideMission.Bank()
        static readonly string[] MissionRides = { "PirateShip_A07", "Flume_A08", "Basket_A09", "Carousel_A13" };

        public static void Build(Transform root, GameObject gameGo, LWEscapeGate gate, Transform spawn, List<string> log)
        {
            Physics.SyncTransforms();
            // 씬에 있는 기구만 미션에 넣음
            var found = new List<KeyValuePair<string, Vector3>>();
            foreach (var key in MissionRides)
            {
                var go = FindRide(key);
                var rs = go ? go.GetComponentsInChildren<Renderer>() : new Renderer[0];
                if (rs.Length == 0) { log.Add("미션 기구를 못 찾음: " + key + " (미션에서 빠짐)"); continue; }
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                found.Add(new KeyValuePair<string, Vector3>(key, b.center));
            }
            // 켜는 순서: 스폰에서 가까운 기구부터 이어 감
            var keys = new List<string>(); Vector3 at = spawn.position;
            while (found.Count > 0)
            {
                int best = 0;
                for (int i = 1; i < found.Count; i++) if (Flat(found[i].Value - at) < Flat(found[best].Value - at)) best = i;
                keys.Add(found[best].Key); at = found[best].Value; found.RemoveAt(best);
            }
            var mission = gameGo.AddComponent<LWRideMission>();
            mission.SetOrder(keys.ToArray()); mission.escapeGate = gate;
            log.Add("퀴즈 미션 순서 (기구 앞에서 R): " + string.Join(" → ", mission.rideOrder));

            // 게시판 둘: 스폰에서 문 쪽을 보면 바로 보이는 자리 (3 m 앞). 오른쪽 = 퓨즈 안내도, 왼쪽 = 퀴즈. 벽이 가까우면 벽 앞에 붙임
            Vector3 boardPos = SideSpot(spawn, spawn.right, 1.9f, 3.0f), quizPos = SideSpot(spawn, -spawn.right, 1.9f, 3.0f);
            BuildBoard(root, "FuseBoard", boardPos, FaceFrom(boardPos, spawn.position), out Transform face).AddComponent<LWFuseBoard>().face = face;
            BuildBoard(root, "QuizBoard", quizPos, FaceFrom(quizPos, spawn.position), out face).AddComponent<LWQuizBoard>().face = face;
            log.Add("퓨즈 안내 게시판 " + boardPos.ToString("0.0") + ", 퀴즈 게시판 " + quizPos.ToString("0.0"));
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude; }

        // 보는 사람(viewer) 쪽으로 앞면(-Z)이 가는 회전
        static Quaternion FaceFrom(Vector3 pos, Vector3 viewer)
        {
            Vector3 d = pos - viewer; d.y = 0f;
            return d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d.normalized, Vector3.up) : Quaternion.identity;
        }

        internal static GameObject FindRide(string key)
        {
            GameObject loose = null;
            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                var sc = SceneManager.GetSceneAt(s); if (!sc.isLoaded) continue;
                foreach (var t in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(false)))
                {
                    if (t.name == key) return t.gameObject;
                    if (loose == null && t.name.Contains(key)) loose = t.gameObject;
                }
            }
            return loose;
        }

        // 스폰 옆 자리: 문 쪽으로 ahead m 앞에서 옆(dir)으로 want m. 벽이 먼저 나오면 벽에서 0.8 m 앞
        static Vector3 SideSpot(Transform spawn, Vector3 dir, float want, float ahead)
        {
            Vector3 o = spawn.position + Vector3.up * 1.2f + spawn.forward * ahead;
            float d = want;
            if (Physics.Raycast(o, dir, out RaycastHit hit, want + 0.8f, ~0, QueryTriggerInteraction.Ignore)) d = Mathf.Max(0.8f, hit.distance - 0.8f);
            Vector3 p = o + dir * d;
            return Ground(new Vector3(p.x, spawn.position.y + 0.3f, p.z), 1.5f);
        }

        // 게시판: 기둥 둘 + 판. 내용은 붙는 컴포넌트(LWFuseBoard·LWQuizBoard)가 실행할 때 Face 에 그림. 앞면은 -Z
        static GameObject BuildBoard(Transform root, string name, Vector3 pos, Quaternion rot, out Transform face)
        {
            var wood = Mat("LW_BoardWood", new Color(0.20f, 0.13f, 0.08f), Color.black, 0f, 0.3f);
            var go = new GameObject(name);
            go.transform.SetParent(root, false); go.transform.SetPositionAndRotation(pos, rot);
            Part(PrimitiveType.Cube, go.transform, new Vector3(-1.12f, 1.2f, 0), new Vector3(0.1f, 2.4f, 0.1f), wood);
            Part(PrimitiveType.Cube, go.transform, new Vector3(1.12f, 1.2f, 0), new Vector3(0.1f, 2.4f, 0.1f), wood);
            Part(PrimitiveType.Cube, go.transform, new Vector3(0, 1.55f, 0), new Vector3(2.2f, 1.5f, 0.08f), wood).name = "Panel";
            face = new GameObject("Face").transform; face.SetParent(go.transform, false); face.localPosition = new Vector3(0, 1.55f, -0.05f);
            var col = go.AddComponent<BoxCollider>(); col.center = new Vector3(0, 1.4f, 0); col.size = new Vector3(2.35f, 1.9f, 0.2f);
            return go;
        }
    }
}
