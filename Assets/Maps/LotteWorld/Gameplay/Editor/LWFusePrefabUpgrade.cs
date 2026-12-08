// LWFusePrefabUpgrade.cs — 롯데월드 퓨즈 프리팹(LW_Fuse)을 마트와 같은 카트리지 퓨즈로 바꿈 (에디터 씬에서도 보이게)
//   황동 캡 2개 + 호박색 유리관 + 빛나는 필라멘트 + 흰 표시 띠, 바닥에 옆으로 눕힘. 유리관과 빛은 FuseGlow 가 숨 쉬듯 밝혔다 줄임.
//   예전 떠서 도는 원통(Visual)은 지우지 않고 꺼 둠 — 씬의 퓨즈 3개가 프리팹 안 물체를 가리키는 값(자리 등)이 깨지지 않게.
//   프리팹을 그 자리에서 고치므로 씬의 퓨즈 자리는 그대로. 퓨즈 3개 모두 한 번에 바뀜.
//   열 때 프리팹에 "Fuse Model" 이 없으면 자동으로 한 번 바꿈. 다시 만들려면 메뉴
//   Tools > LotteWorld > Gameplay > 퓨즈 프리팹을 카트리지 퓨즈로 바꾸기
#if UNITY_EDITOR
using OutOfService;
using UnityEditor;
using UnityEngine;

namespace LotteWorld.Gameplay.EditorTools
{
    [InitializeOnLoad]
    public static class LWFusePrefabUpgrade
    {
        const string FusePrefab = "Assets/Maps/LotteWorld/Gameplay/Prefabs/LW_Fuse.prefab";
        const string MatDir = "Assets/Maps/LotteWorld/Gameplay/Materials";
        const string ModelName = "Fuse Model";

        const float Length = 0.26f, Radius = 0.045f, CapLen = 0.05f;

        static LWFusePrefabUpgrade() { EditorApplication.delayCall += AutoUpgrade; }

        static void AutoUpgrade()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(FusePrefab);
            if (pf == null || pf.transform.Find(ModelName) != null) return;
            Upgrade();
        }

        [MenuItem("Tools/LotteWorld/Gameplay/퓨즈 프리팹을 카트리지 퓨즈로 바꾸기", false, 20)]
        public static void Upgrade()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FusePrefab) == null) { Debug.LogWarning("[LW Fuse] 프리팹 없음: " + FusePrefab); return; }
            System.IO.Directory.CreateDirectory(MatDir);
            var brass = Mat("LW_FuseCartBrass", new Color(0.78f, 0.62f, 0.32f), 1f, 0.72f, Color.black, false);
            var glass = Mat("LW_FuseCartGlass", new Color(1f, 0.5f, 0.12f, 0.8f), 0f, 0.95f, new Color(4f, 1.8f, 0.3f), true);
            var filament = Mat("LW_FuseCartFilament", new Color(1f, 0.8f, 0.5f), 0f, 0.5f, new Color(3.5f, 1.6f, 0.4f), false);
            var label = Mat("LW_FuseCartLabel", Color.white, 0f, 0.3f, Color.black, false);
            label.SetTexture("_BaseMap", LabelTexture());
            AssetDatabase.SaveAssets();

            var root = PrefabUtility.LoadPrefabContents(FusePrefab);
            try
            {
                var old = root.transform.Find(ModelName);
                if (old) Object.DestroyImmediate(old.gameObject);

                // 예전 떠서 도는 원통은 꺼 두기만 함
                var visual = root.transform.Find("Visual");
                if (visual) visual.gameObject.SetActive(false);
                var bob = root.GetComponent<LWFuseBob>();
                if (bob) Object.DestroyImmediate(bob);

                var holder = new GameObject(ModelName).transform;
                holder.SetParent(root.transform, false);
                var model = new GameObject("Model").transform;
                model.SetParent(holder, false);
                model.localPosition = new Vector3(0f, Radius + 0.002f, 0f);
                model.localRotation = Quaternion.Euler(0f, 20f, 90f);   // 옆으로 눕힘

                var glassR = Part(model, "Glass", Vector3.zero, new Vector3(Radius * 2f, (Length - CapLen * 2f) * 0.5f, Radius * 2f), glass);
                Part(model, "Filament", Vector3.zero, new Vector3(0.03f, (Length - CapLen * 2f) * 0.5f, 0.03f), filament);
                Part(model, "Label", Vector3.zero, new Vector3(Radius * 2.04f, 0.022f, Radius * 2.04f), label);
                float capY = (Length - CapLen) * 0.5f;
                Part(model, "Cap", new Vector3(0f, capY, 0f), new Vector3(Radius * 2.15f, CapLen * 0.5f, Radius * 2.15f), brass);
                Part(model, "Cap", new Vector3(0f, -capY, 0f), new Vector3(Radius * 2.15f, CapLen * 0.5f, Radius * 2.15f), brass);
                Part(model, "Tip", new Vector3(0f, Length * 0.5f + 0.006f, 0f), new Vector3(Radius * 0.9f, 0.006f, Radius * 0.9f), brass);
                Part(model, "Tip", new Vector3(0f, -Length * 0.5f - 0.006f, 0f), new Vector3(Radius * 0.9f, 0.006f, Radius * 0.9f), brass);

                var light = new GameObject("Glow").AddComponent<Light>();
                light.transform.SetParent(model, false);
                light.type = LightType.Point;
                light.color = new Color(1f, 0.55f, 0.15f);
                light.range = 3.5f;
                light.intensity = 5f;
                light.shadows = LightShadows.None;

                var pulse = holder.gameObject.AddComponent<FuseGlow>();
                pulse.glass = glassR;
                pulse.glow = light;

                // 바닥이 고르지 않아도 그 자리 바닥에 얹히게
                var rest = holder.gameObject.AddComponent<FuseRest>();
                rest.model = model; rest.box = root.transform; rest.radius = Radius;

                // E 로 집는 충돌체: 1 m 높이 → 바닥의 퓨즈 둘레
                var box = root.GetComponent<BoxCollider>();
                if (box) { box.center = new Vector3(0f, 0.15f, 0f); box.size = new Vector3(0.6f, 0.35f, 0.6f); }

                PrefabUtility.SaveAsPrefabAsset(root, FusePrefab);
                Debug.Log("[LW Fuse] 퓨즈 프리팹을 카트리지 퓨즈로 바꿈: " + FusePrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static Renderer Part(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return r;
        }

        static Material Mat(string name, Color color, float metal, float smooth, Color emission, bool transparent)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", smooth);
            if (emission.maxColorComponent > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        // 표시 띠: 흰 종이에 "30A" 비슷한 검은 줄무늬
        static Texture2D LabelTexture()
        {
            string path = MatDir + "/LW_FuseCartLabel_Tex.asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null) return tex;
            tex = new Texture2D(128, 16, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, name = "LW_FuseCartLabel_Tex" };
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 128; x++)
                {
                    int k = x % 32;
                    bool ink = (y > 4 && y < 12) && (k < 3 || (k > 8 && k < 11) || (k > 16 && k < 22 && y > 7));
                    bool edge = y < 1 || y > 14;
                    float c = ink || edge ? 0.12f : 0.92f;
                    tex.SetPixel(x, y, new Color(c, c, c * 0.97f, 1f));
                }
            tex.Apply();
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }
    }
}
#endif
