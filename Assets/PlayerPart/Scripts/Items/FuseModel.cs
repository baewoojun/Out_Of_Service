using UnityEngine;
using UnityEngine.SceneManagement;

namespace OutOfService
{
    /// <summary>
    /// 마트 전원 퓨즈가 노란 네모 상자로 보이던 것을 진짜 퓨즈 모양으로 바꿔 보이게 한다 (게임 실행 때).
    /// 원통형 카트리지 퓨즈: 황동 캡 2개 + 호박색 유리관 + 안쪽에 빛나는 필라멘트 + 흰 표시 띠("30A").
    /// 줍기(MarketInteractable)·충돌체·빛은 원래 상자 것을 그대로 쓰고, 상자 겉모습만 숨긴다.
    /// 롯데월드 퓨즈(LW_Fuse 프리팹: 떠서 도는 주황 원통)도 같은 모양으로 바꿔 바닥에 눕힌다.
    /// 원래 원통 겉모습은 숨기고, 1m 높이에 있던 줍기 충돌체를 바닥으로 내린다. 떠서 돌기(LWFuseBob)는 스스로 꺼진다.
    /// </summary>
    public static class FuseModel
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            ReplaceAll();
        }

        private static void OnSceneLoaded(Scene s, LoadSceneMode m) { ReplaceAll(); }

        private static Material _brass, _glass, _filament, _label;
        private static Texture2D _labelTex;

        private static void ReplaceAll()
        {
            foreach (var mi in Object.FindObjectsByType<MarketInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                try { Convert(mi); }
                catch (System.Exception e) { Debug.LogException(e, mi); }
            }
        }

        /// <summary>퓨즈 하나를 카트리지 퓨즈 모양으로 바꿈 (이미 바뀌었거나 퓨즈가 아니면 그대로). 롯데월드 퓨즈는 LWFuseBob 이 시작할 때도 부름.</summary>
        public static void Convert(MarketInteractable mi)
        {
            if (mi == null || mi.kind != MarketInteractable.Kind.Fuse) return;
            if (mi.transform.Find("Fuse Model") != null) return;
            var mf = mi.GetComponent<MeshFilter>();
            var mr = mi.GetComponent<MeshRenderer>();
            if (mr == null)
            {
                // 롯데월드 퓨즈: 자기 메시 없이 자식(Visual)에 원통 모양이 있음
                var shown = mi.GetComponentsInChildren<Renderer>(true);
                if (shown.Length == 0) return;
                Build(mi.transform, shown);
                LowerPickupCollider(mi.transform);
                Debug.Log("[FuseModel] 롯데월드 퓨즈를 카트리지 모양으로 바꿈: " + mi.name, mi);
                return;
            }
            if (mf == null || !mr.enabled) return;
            if (mf.sharedMesh == null || !mf.sharedMesh.name.StartsWith("Cube")) return; // 네모 상자만
            Build(mi.transform, new Renderer[] { mr });
        }

        /// <summary>떠 있는 모양에 맞춰 1m 높이에 있던 줍기 충돌체를 바닥에 눕힌 퓨즈 쪽으로 내림</summary>
        private static void LowerPickupCollider(Transform root)
        {
            var box = root.GetComponent<BoxCollider>();
            if (box == null || box.center.y < 0.3f) return;
            Vector3 s = root.lossyScale;
            box.center = new Vector3(0f, 0.15f / Mathf.Max(0.0001f, s.y), 0f);
            box.size = new Vector3(0.6f / Mathf.Max(0.0001f, s.x), 0.35f / Mathf.Max(0.0001f, s.y), 0.6f / Mathf.Max(0.0001f, s.z));
        }

        private static void Build(Transform box, Renderer[] hide)
        {
            MakeMaterials(hide.Length > 0 && hide[0].sharedMaterial != null ? hide[0].sharedMaterial.shader : null);
            foreach (var r in hide) r.enabled = false; // 겉모습만 숨김 (충돌체는 그대로 → E 로 줍기 가능)

            // 상자 크기와 상관없이 실제 크기(m)로 만들기 위해, 상자 스케일을 되돌리는 빈 부모를 둠
            var holder = new GameObject("Fuse Model").transform;
            holder.SetParent(box, false);
            Vector3 s = box.lossyScale;
            holder.localScale = new Vector3(1f / Mathf.Max(0.0001f, s.x), 1f / Mathf.Max(0.0001f, s.y), 1f / Mathf.Max(0.0001f, s.z));

            const float length = 0.26f, radius = 0.045f, capLen = 0.05f;
            var model = new GameObject("Model").transform;
            model.SetParent(holder, false);
            model.position = box.position;
            model.rotation = Quaternion.Euler(0f, box.eulerAngles.y + 20f, 90f); // 옆으로 눕힘
            // 받침면(보관함 위)에 얹기 — 퓨즈가 나중에 다른 자리로 옮겨져도 따라가며 다시 맞춤
            var rest = holder.gameObject.AddComponent<FuseRest>();
            rest.model = model; rest.box = box; rest.radius = radius;

            // 몸통 (호박색 유리)
            Renderer glassRenderer = Part(PrimitiveType.Cylinder, model, Vector3.zero, new Vector3(radius * 2f, (length - capLen * 2f) * 0.5f, radius * 2f), _glass);
            // 안쪽 필라멘트 (빛남) — 가는 선이면 멀리서 안 보여서 굵게
            Part(PrimitiveType.Cylinder, model, Vector3.zero, new Vector3(0.03f, (length - capLen * 2f) * 0.5f, 0.03f), _filament);
            // 표시 띠
            Part(PrimitiveType.Cylinder, model, Vector3.zero, new Vector3(radius * 2.04f, 0.022f, radius * 2.04f), _label);
            // 황동 캡 + 끝 단자
            float capY = (length - capLen) * 0.5f;
            Part(PrimitiveType.Cylinder, model, new Vector3(0f, capY, 0f), new Vector3(radius * 2.15f, capLen * 0.5f, radius * 2.15f), _brass);
            Part(PrimitiveType.Cylinder, model, new Vector3(0f, -capY, 0f), new Vector3(radius * 2.15f, capLen * 0.5f, radius * 2.15f), _brass);
            Part(PrimitiveType.Cylinder, model, new Vector3(0f, length * 0.5f + 0.006f, 0f), new Vector3(radius * 0.9f, 0.006f, radius * 0.9f), _brass);
            Part(PrimitiveType.Cylinder, model, new Vector3(0f, -length * 0.5f - 0.006f, 0f), new Vector3(radius * 0.9f, 0.006f, radius * 0.9f), _brass);

            // 원래 빛(fuse glow)이 있으면 퓨즈 쪽으로 옮기고 약하게 (상자 전체를 비추던 빛 → 필라멘트 빛)
            // 빛이 없는 퓨즈에는 새로 달아 줌
            var glow = box.GetComponentInChildren<Light>(true);
            if (glow == null)
            {
                glow = new GameObject("fuse glow").AddComponent<Light>();
                glow.type = LightType.Point;
                glow.shadows = LightShadows.None;
            }
            glow.transform.SetParent(model, true);
            glow.transform.localPosition = Vector3.zero;
            glow.color = new Color(1f, 0.55f, 0.15f);
            glow.range = 3.5f;
            glow.enabled = true;

            // 유리관과 빛이 숨 쉬듯 밝아졌다 어두워짐
            var pulse = holder.gameObject.AddComponent<FuseGlow>();
            pulse.glass = glassRenderer;
            pulse.glow = glow;
        }

        private static Renderer Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var g = GameObject.CreatePrimitive(type);
            Object.Destroy(g.GetComponent<Collider>());
            g.name = type.ToString();
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return r;
        }

        private static void MakeMaterials(Shader fallback)
        {
            if (_brass != null) return;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = fallback;
            if (lit == null) lit = Shader.Find("Standard");

            _brass = Mat(lit, new Color(0.78f, 0.62f, 0.32f), 1f, 0.72f, Color.black);
            // 유리가 너무 투명하면 발광이 묻혀서 불투명도를 올림 (발광 세기는 FuseGlow 가 매 프레임 정함)
            _glass = Mat(lit, new Color(1f, 0.5f, 0.12f, 0.8f), 0f, 0.95f, new Color(4f, 1.8f, 0.3f));
            MakeTransparent(_glass); // 안쪽 필라멘트가 비쳐 보이게
            _filament = Mat(lit, new Color(1f, 0.8f, 0.5f), 0f, 0.5f, new Color(3.5f, 1.6f, 0.4f));

            // 표시 띠: 흰 종이에 "30A" 비슷한 검은 줄무늬 (텍스처를 코드로 그림)
            _labelTex = new Texture2D(128, 16, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 128; x++)
                {
                    bool ink = (y > 4 && y < 12) && ((x % 32) < 3 || ((x % 32) > 8 && (x % 32) < 11) || ((x % 32) > 16 && (x % 32) < 22 && y > 7));
                    bool edge = y < 1 || y > 14;
                    float c = ink || edge ? 0.12f : 0.92f;
                    _labelTex.SetPixel(x, y, new Color(c, c, c * 0.97f, 1f));
                }
            _labelTex.Apply();
            _label = Mat(lit, Color.white, 0f, 0.3f, Color.black);
            if (_label.HasProperty("_BaseMap")) _label.SetTexture("_BaseMap", _labelTex);
            else _label.mainTexture = _labelTex;
        }

        private static void MakeTransparent(Material m)
        {
            if (!m.HasProperty("_Surface")) return;
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        private static Material Mat(Shader shader, Color color, float metal, float smooth, Color emission)
        {
            var m = new Material(shader);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color); else m.color = color;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (emission.maxColorComponent > 0f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
            }
            return m;
        }
    }
}
