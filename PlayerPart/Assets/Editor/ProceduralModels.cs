#if UNITY_EDITOR
using UnityEngine;
using K = OutOfService.EditorTools.ProceduralKit;

namespace OutOfService.EditorTools
{
    /// <summary>
    /// 임시 모델 세트 (실제 크기 기준, 단위 m).
    ///  - 손에 드는 아이템: 원점 = 손으로 쥐는 위치
    ///  - 1인칭 팔: CameraPivot/ArmsAnchor 기준, 손 안에 RightHandSocket / LeftHandSocket
    ///  - 전신: 발바닥 = 원점, +Z 가 앞
    /// 나중에 진짜 에셋이 생기면 ItemData.heldPrefab / OutfitData.armsPrefab·bodyPrefab 연결만 바꾸면 된다.
    /// </summary>
    public static class ProceduralModels
    {
        public class Set
        {
            public GameObject flashlight, bananaMilk, kimbap, cupRamen, bacchus, digestive, battery, radio, key;
            public GameObject armsCasual, armsUniform, bodyCasual, bodyUniform;
        }

        // 색
        private static readonly Color DefaultSkin = new Color(0.92f, 0.74f, 0.6f);
        /// <summary>Mixamo 캐릭터가 있으면 그 손 피부색 (1인칭 손과 몸 색이 같게)</summary>
        private static Color Skin { get { return PlayerCharacterSetup.SkinTone() ?? DefaultSkin; } }
        private static readonly Color Denim = new Color(0.25f, 0.38f, 0.58f);
        private static readonly Color Navy = new Color(0.1f, 0.13f, 0.25f);
        private static readonly Color HoodieGray = new Color(0.55f, 0.55f, 0.57f);

        public static Set BuildAll()
        {
            K.EnsureFolders();
            var s = new Set();
            s.flashlight = Flashlight();
            s.bananaMilk = BananaMilk();
            s.kimbap = Kimbap();
            s.cupRamen = CupRamen();
            s.bacchus = SmallBottle("Model_Bacchus", new Color(1f, 0.85f, 0.2f), new Color(0.1f, 0.3f, 0.75f));
            s.digestive = SmallBottle("Model_Digestive", new Color(0.97f, 0.97f, 0.95f), new Color(0.15f, 0.55f, 0.3f));
            s.battery = Battery();
            s.radio = Radio();
            s.key = Key();
            s.armsCasual = Arms("Model_Arms_Casual", false);
            s.armsUniform = Arms("Model_Arms_MartUniform", true);
            s.bodyCasual = Body("Model_Body_Casual", false);
            s.bodyUniform = Body("Model_Body_MartUniform", true);
            UnityEditor.AssetDatabase.SaveAssets();
            return s;
        }

        private static Vector2[] Shift(Vector2[] p, float dy)
        {
            var r = new Vector2[p.Length];
            for (int i = 0; i < p.Length; i++) r[i] = new Vector2(p[i].x, p[i].y + dy);
            return r;
        }

        private static Vector2 V(float r, float y) { return new Vector2(r, y); }

        // ───────────────────────── 아이템 ─────────────────────────

        private static GameObject Flashlight()
        {
            var tex = new K.Painter(128, 256, new Color(0.16f, 0.16f, 0.17f), 11)
                .Ribs(4, 0.35f, false)          // 손잡이 홈
                .Band(0.62f, 1f, new Color(0.2f, 0.2f, 0.22f)) // 헤드는 매끈하게
                .Noise(0.03f).Save("Tex_Flashlight");
            var body = K.Mat("Mat_Flashlight", Color.white, tex, 0.55f, 0.8f);
            var lens = K.Mat("Mat_FlashlightLens", new Color(1f, 0.97f, 0.85f), null, 0.95f, 0f, new Color(1.2f, 1.1f, 0.9f));
            var rubber = K.Mat("Mat_RubberBlack", new Color(0.05f, 0.05f, 0.05f), null, 0.15f);

            Vector2[] profile = Shift(new[]
            {
                V(0, 0), V(0.012f, 0), V(0.012f, 0), V(0.014f, 0.004f), V(0.014f, 0.09f), V(0.0145f, 0.095f),
                V(0.016f, 0.1f), V(0.021f, 0.125f), V(0.021f, 0.14f), V(0.021f, 0.14f), V(0.018f, 0.14f), V(0, 0.14f)
            }, -0.045f);
            var m = new K.Model("Model_Flashlight");
            m.Part("Body", K.Lathe("Mesh_Flashlight", profile), body, Vector3.zero, new Vector3(90, 0, 0));
            m.Part("Lens", K.Lathe("Mesh_FlashlightLens", new[] { V(0, 0), V(0.0185f, 0), V(0.0185f, 0), V(0.0185f, 0.002f), V(0, 0.002f) }), lens,
                new Vector3(0, 0, 0.0935f), new Vector3(90, 0, 0));
            m.Part("Button", K.RoundedBox("Mesh_FlashlightButton", new Vector3(0.008f, 0.004f, 0.012f), 0.5f, 0.5f), rubber,
                new Vector3(0, 0.0145f, 0.035f), Vector3.zero);
            m.Empty("LightPoint", new Vector3(0, 0, 0.1f), Vector3.zero);
            return m.Save();
        }

        private static GameObject BananaMilk()
        {
            var tex = new K.Painter(128, 128, new Color(1f, 0.86f, 0.42f), 3).Noise(0.025f).Save("Tex_BananaMilk");
            var bottle = K.Mat("Mat_BananaMilk", Color.white, tex, 0.65f);
            var cap = K.Mat("Mat_BananaMilkCap", new Color(0.2f, 0.58f, 0.3f), null, 0.4f);
            Vector2[] p = Shift(new[]
            {
                V(0, 0), V(0.024f, 0), V(0.024f, 0), V(0.03f, 0.008f), V(0.036f, 0.028f), V(0.0365f, 0.042f),
                V(0.031f, 0.06f), V(0.021f, 0.074f), V(0.017f, 0.079f), V(0.017f, 0.079f), V(0, 0.079f)
            }, -0.042f);
            var m = new K.Model("Model_BananaMilk");
            m.Part("Bottle", K.Lathe("Mesh_BananaMilk", p), bottle, Vector3.zero, Vector3.zero);
            m.Part("Cap", K.Lathe("Mesh_BananaMilkCap", Shift(new[]
            {
                V(0, 0.077f), V(0.0195f, 0.077f), V(0.0195f, 0.077f), V(0.0195f, 0.093f), V(0.0195f, 0.093f), V(0.016f, 0.096f), V(0, 0.096f)
            }, -0.042f)), cap, Vector3.zero, Vector3.zero);
            return m.Save();
        }

        private static GameObject Kimbap()
        {
            // 둥근 삼각형
            var poly = new System.Collections.Generic.List<Vector2>();
            float R = 0.05f, r = 0.012f, Ri = R - 2f * r;
            for (int k = 0; k < 3; k++)
            {
                float th = Mathf.Deg2Rad * (90f + 120f * k);
                Vector2 c = new Vector2(Mathf.Cos(th), Mathf.Sin(th)) * Ri;
                for (int i = 0; i <= 5; i++)
                {
                    float a = th + Mathf.Deg2Rad * (-60f + 120f * i / 5f);
                    poly.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                }
            }
            var tex = new K.Painter(256, 256, new Color(0.96f, 0.95f, 0.9f), 5)
                .Dots(9, 2, new Color(1f, 1f, 1f, 0.6f))            // 밥알
                .Noise(0.04f)
                .Band(0f, 0.38f, new Color(0.08f, 0.12f, 0.08f))    // 김
                .Rect(0.3f, 0.5f, 0.7f, 0.62f, new Color(0.85f, 0.15f, 0.15f)) // 포장 스티커
                .Rect(0.34f, 0.53f, 0.66f, 0.59f, new Color(1f, 0.95f, 0.8f))
                .Save("Tex_Kimbap");
            var mat = K.Mat("Mat_Kimbap", Color.white, tex, 0.55f); // 비닐 포장이라 살짝 반짝임
            var m = new K.Model("Model_Kimbap");
            m.Part("Kimbap", K.Extrude("Mesh_Kimbap", poly.ToArray(), 0.032f), mat, new Vector3(0, 0.01f, 0), Vector3.zero);
            return m.Save();
        }

        private static GameObject CupRamen()
        {
            var tex = new K.Painter(256, 256, new Color(0.95f, 0.95f, 0.93f), 7)
                .Band(0.32f, 0.93f, new Color(0.78f, 0.1f, 0.08f))         // 빨간 컵
                .Wave(0.5f, 0.04f, 0.05f, 3, new Color(0.98f, 0.95f, 0.9f))  // 흰 물결
                .Rect(0.05f, 0.62f, 0.3f, 0.85f, new Color(1f, 0.8f, 0.1f))   // 노란 로고 자리 (앞뒤)
                .Rect(0.55f, 0.62f, 0.8f, 0.85f, new Color(1f, 0.8f, 0.1f))
                .Rect(0.08f, 0.68f, 0.27f, 0.79f, new Color(0.15f, 0.05f, 0.03f))
                .Rect(0.58f, 0.68f, 0.77f, 0.79f, new Color(0.15f, 0.05f, 0.03f))
                .Noise(0.02f).Save("Tex_CupRamen");
            var lidTex = new K.Painter(128, 128, new Color(0.78f, 0.78f, 0.8f), 8)
                .Band(0.7f, 1f, new Color(0.8f, 0.15f, 0.1f)).Noise(0.06f).Save("Tex_CupRamenLid");
            var cup = K.Mat("Mat_CupRamen", Color.white, tex, 0.35f);
            var lid = K.Mat("Mat_CupRamenLid", Color.white, lidTex, 0.6f, 0.7f);

            var m = new K.Model("Model_CupRamen");
            m.Part("Cup", K.Lathe("Mesh_CupRamen", Shift(new[]
            {
                V(0, 0), V(0.037f, 0), V(0.037f, 0), V(0.039f, 0.004f), V(0.05f, 0.084f), V(0.054f, 0.087f), V(0.054f, 0.091f), V(0.054f, 0.091f), V(0, 0.091f)
            }, -0.045f), 32), cup, Vector3.zero, Vector3.zero);
            m.Part("Lid", K.Lathe("Mesh_CupRamenLid", Shift(new[] { V(0, 0.0915f), V(0.055f, 0.0915f), V(0.055f, 0.0915f), V(0.055f, 0.093f), V(0, 0.093f) }, -0.045f), 32),
                lid, Vector3.zero, Vector3.zero);
            m.Part("LidTab", K.Quad("Mesh_CupRamenTab", 0.022f, 0.02f), lid, new Vector3(0, 0.0475f, -0.062f), new Vector3(-15, 0, 0));
            return m.Save();
        }

        private static GameObject SmallBottle(string name, Color label, Color stripe)
        {
            // v 축: 바닥(0~0.17) → 몸통 → 어깨 → 목
            var tex = new K.Painter(128, 256, new Color(0.32f, 0.16f, 0.05f), 9)
                .Band(0.28f, 0.62f, label)
                .Band(0.4f, 0.47f, stripe)
                .Rect(0.42f, 0.5f, 0.58f, 0.58f, stripe)
                .Save("Tex_" + name);
            var glass = K.Mat("Mat_" + name, Color.white, tex, 0.88f);
            var cap = K.Mat("Mat_GoldCap", new Color(0.85f, 0.68f, 0.25f), null, 0.75f, 1f);
            var m = new K.Model(name);
            m.Part("Bottle", K.Lathe("Mesh_SmallBottle", Shift(new[]
            {
                V(0, 0), V(0.017f, 0), V(0.019f, 0.003f), V(0.019f, 0.06f), V(0.016f, 0.07f), V(0.0105f, 0.079f), V(0.009f, 0.082f), V(0.009f, 0.083f), V(0.009f, 0.083f), V(0, 0.083f)
            }, -0.045f)), glass, Vector3.zero, Vector3.zero);
            m.Part("Cap", K.Lathe("Mesh_SmallBottleCap", Shift(new[]
            {
                V(0, 0.08f), V(0.0105f, 0.08f), V(0.0105f, 0.08f), V(0.0105f, 0.093f), V(0.0105f, 0.093f), V(0.009f, 0.095f), V(0, 0.095f)
            }, -0.045f)), cap, Vector3.zero, Vector3.zero);
            return m.Save();
        }

        private static GameObject Battery()
        {
            var tex = new K.Painter(64, 128, new Color(0.08f, 0.08f, 0.08f), 13)
                .Band(0.45f, 0.95f, new Color(0.8f, 0.45f, 0.15f))
                .Band(0.95f, 1f, new Color(0.75f, 0.75f, 0.78f))
                .Band(0f, 0.1f, new Color(0.75f, 0.75f, 0.78f))
                .Save("Tex_Battery");
            var mat = K.Mat("Mat_Battery", Color.white, tex, 0.7f, 0.6f);
            var m = new K.Model("Model_Battery");
            m.Part("Cell", K.Lathe("Mesh_Battery", Shift(new[]
            {
                V(0, 0), V(0.0068f, 0), V(0.0072f, 0.001f), V(0.0072f, 0.049f), V(0.0068f, 0.05f), V(0.0028f, 0.05f), V(0.0028f, 0.0515f), V(0, 0.0515f)
            }, -0.026f), 20), mat, Vector3.zero, Vector3.zero);
            return m.Save();
        }

        private static GameObject Radio()
        {
            var plastic = K.Mat("Mat_RadioBody", new Color(0.12f, 0.12f, 0.13f), new K.Painter(64, 64, Color.white, 15).Noise(0.05f).Save("Tex_PlasticNoise"), 0.35f);
            var grillTex = new K.Painter(128, 128, new Color(0.1f, 0.1f, 0.1f), 16).Dots(8, 2, new Color(0.02f, 0.02f, 0.02f)).Save("Tex_RadioGrill");
            var grill = K.Mat("Mat_RadioGrill", Color.white, grillTex, 0.2f);
            var lcdTex = new K.Painter(128, 64, new Color(0.55f, 0.75f, 0.45f), 17).SevenSeg("16", 0.25f, 0.2f, 0.75f, 0.8f, new Color(0.08f, 0.15f, 0.06f)).Save("Tex_RadioLCD");
            var lcd = K.Mat("Mat_RadioLCD", Color.white, lcdTex, 0.8f, 0f, new Color(0.18f, 0.28f, 0.12f));
            var rubber = K.Mat("Mat_RubberBlack", new Color(0.05f, 0.05f, 0.05f), null, 0.15f);
            var accent = K.Mat("Mat_RadioAccent", new Color(0.95f, 0.55f, 0.05f), null, 0.4f);

            var m = new K.Model("Model_Radio");
            m.Part("Body", K.RoundedBox("Mesh_RadioBody", new Vector3(0.058f, 0.105f, 0.034f), 0.2f, 0.2f), plastic, new Vector3(0, 0.03f, 0), Vector3.zero);
            m.Part("Grill", K.Quad("Mesh_RadioGrill", 0.042f, 0.035f), grill, new Vector3(0, 0.005f, -0.0172f), new Vector3(-90, 0, 0));
            m.Part("LCD", K.Quad("Mesh_RadioLCD", 0.034f, 0.017f), lcd, new Vector3(0, 0.05f, -0.0172f), new Vector3(-90, 0, 0));
            m.Part("PTT", K.RoundedBox("Mesh_RadioPTT", new Vector3(0.006f, 0.03f, 0.014f), 0.4f, 0.4f), accent, new Vector3(-0.03f, 0.035f, 0), Vector3.zero);
            m.Segment("Antenna", rubber, new Vector3(0.017f, 0.083f, 0.002f), new Vector3(0.017f, 0.15f, 0.002f), 0.0055f);
            m.Part("Knob", K.Lathe("Mesh_RadioKnob", new[] { V(0, 0), V(0.0065f, 0), V(0.0065f, 0), V(0.0065f, 0.012f), V(0.0065f, 0.012f), V(0, 0.012f) }, 14),
                rubber, new Vector3(-0.012f, 0.0825f, 0.002f), Vector3.zero);
            return m.Save();
        }

        private static GameObject Key()
        {
            var metal = K.Mat("Mat_KeyMetal", new Color(0.82f, 0.7f, 0.38f), null, 0.8f, 1f);
            var tagMat = K.Mat("Mat_KeyTag", new Color(1f, 0.75f, 0.05f), new K.Painter(64, 64, Color.white, 18).Noise(0.04f).Save("Tex_KeyTag"), 0.5f);
            var m = new K.Model("Model_Key");
            m.Part("Ring", K.Torus("Mesh_KeyRing", 0.011f, 0.0016f, 24, 8), metal, new Vector3(0, 0.03f, 0), new Vector3(90, 0, 0));
            m.Part("Bow", K.Torus("Mesh_KeyBow", 0.009f, 0.003f, 24, 8), metal, new Vector3(0, 0.012f, 0), new Vector3(90, 0, 0));
            m.Part("Blade", K.RoundedBox("Mesh_KeyBlade", new Vector3(0.009f, 0.04f, 0.0025f), 0.3f, 0.2f), metal, new Vector3(0, -0.017f, 0), Vector3.zero);
            for (int i = 0; i < 3; i++)
                m.Part("Tooth" + i, K.RoundedBox("Mesh_KeyTooth", new Vector3(0.005f, 0.004f, 0.0025f), 0.3f, 0.2f), metal,
                    new Vector3(0.006f, -0.02f - i * 0.008f, 0), Vector3.zero);
            m.Part("Tag", K.RoundedBox("Mesh_KeyTag", new Vector3(0.028f, 0.045f, 0.004f), 0.3f, 0.3f), tagMat, new Vector3(0.02f, 0.055f, 0), new Vector3(0, 0, -20));
            return m.Save();
        }

        // ───────────────────────── 1인칭 팔 ─────────────────────────

        // 팔과 전신이 같이 쓰는 머티리얼 (같은 이름을 다른 값으로 덮어쓰지 않도록 한 곳에서 생성)
        private static Material SkinMat()
        {
            // 피부: 고른 색 위에 부드러운 붉은 얼룩·밝은 얼룩 + 아주 약한 모공 노이즈
            var tex = new K.Painter(256, 256, Skin, 25)
                .Blotch(3f, 0.35f, Skin * new Color(0.96f, 0.82f, 0.86f))
                .Blotch(6f, 0.25f, Skin * new Color(1.05f, 1.1f, 1.15f))
                .Noise(0.012f).Save("Tex_Skin");
            return K.Mat("Mat_Skin", Color.white, tex, 0.42f);
        }
        private static Material NailMat() { return K.Mat("Mat_Nail", new Color(0.95f, 0.78f, 0.74f), null, 0.75f); }
        private static Material KnuckleMat()
        {
            Color k = Skin * new Color(0.97f, 0.92f, 0.95f); // 관절은 피부보다 살짝 붉고 어둡게
            var tex = new K.Painter(64, 64, k, 26).Blotch(4f, 0.3f, k * new Color(0.94f, 0.85f, 0.86f)).Noise(0.012f).Save("Tex_Knuckle");
            return K.Mat("Mat_Knuckle", Color.white, tex, 0.42f);
        }
        // 실사 천 텍스처(Poly Haven)가 있으면 사용, 없으면 절차적 텍스처
        private static Material NavySleeveMat()
        {
            return RealisticMaterials.Get("RM_Fleece_Navy", "polar_fleece", new Color(0.2f, 0.25f, 0.45f), new Vector2(3f, 3f), true, 0.6f)
                ?? K.Mat("Mat_SleeveNavy", Color.white, new K.Painter(128, 256, Navy, 21).Noise(0.04f)
                    .Band(0.86f, 1f, new Color(0.08f, 0.1f, 0.2f)).Ribs(4, 0.25f).Save("Tex_SleeveNavy"), 0.15f);
        }
        private static Material GloveMat()
        {
            return RealisticMaterials.Get("RM_Jersey_Glove", "cotton_jersey", new Color(1.05f, 1.05f, 1.02f), new Vector2(2f, 2f), true, 0.5f, 0f, 1.5f)
                ?? K.Mat("Mat_CottonGlove", Color.white, new K.Painter(128, 128, new Color(0.93f, 0.93f, 0.9f), 22).Ribs(3, 0.12f).Noise(0.05f).Save("Tex_CottonGlove"), 0.05f);
        }
        private static Material HoodieMat()
        {
            return RealisticMaterials.Get("RM_Jersey_Hoodie", "cotton_jersey", new Color(0.7f, 0.7f, 0.72f), new Vector2(3f, 3f), true, 0.5f)
                ?? K.Mat("Mat_Hoodie", Color.white, new K.Painter(128, 128, HoodieGray, 42).Noise(0.05f).Save("Tex_Hoodie"), 0.1f);
        }
        private static Material DenimMat(string name, Color tint, float tiling)
        {
            return RealisticMaterials.Get(name, "denim_fabric", tint, new Vector2(tiling, tiling), false, 0.6f);
        }

        private static GameObject Arms(string name, bool uniform)
        {
            Material sleeve, hand, cuff, rubber = null;
            if (uniform)
            {
                sleeve = NavySleeveMat();
                hand = GloveMat();
                cuff = K.Mat("Mat_GloveCuff", new Color(0.85f, 0.15f, 0.12f), null, 0.1f);
                // 반코팅 목장갑: 손바닥·손끝에 빨간 고무 코팅
                var rubberTex = new K.Painter(64, 64, new Color(0.78f, 0.12f, 0.1f), 23).Noise(0.04f).Save("Tex_GloveGrip");
                rubber = K.Mat("Mat_GloveGrip", Color.white, rubberTex, 0.45f);
            }
            else
            {
                var denim = new K.Painter(128, 256, Denim, 24).Twill(4, 0.18f).Noise(0.05f)
                    .Rect(0.48f, 0f, 0.5f, 0.86f, new Color(0.85f, 0.6f, 0.25f))   // 박음질
                    .Band(0.86f, 1f, HoodieGray).Save("Tex_SleeveDenim");                // 안에 입은 후드 소매
                // 캐주얼 = Mixamo 캐릭터의 반팔 폴로셔츠 → 1인칭에서는 맨 팔뚝이 보임
                sleeve = PlayerCharacterSetup.HasCharacter ? SkinMat()
                    : (DenimMat("RM_Denim_Sleeve", Color.white, 3f) ?? K.Mat("Mat_SleeveDenim", Color.white, denim, 0.15f));
                hand = SkinMat();
                cuff = null;
            }

            var m = new K.Model(name);
            var right = m.Empty("RightArm", new Vector3(0.2f, -0.2f, -0.02f), new Vector3(-10f, -10f, 0f));
            var left = m.Empty("LeftArm", new Vector3(-0.2f, -0.2f, -0.02f), new Vector3(-10f, 10f, 0f));
            left.localScale = new Vector3(-1f, 1f, 1f); // 오른팔을 좌우 반전

            ArmContents(m, right, "RightHandSocket", sleeve, hand, cuff, rubber);
            // 왼손: 손전등 쥐는 자세 — 손목을 50° 꺾고 손전등을 주먹 속에 45° 비스듬히 → 빛이 앞을 향함
            ArmContents(m, left, "LeftHandSocket", sleeve, hand, cuff, rubber, new Vector3(50f, 0f, 0f), true, 45f);

            if (uniform) Watch(m, left);
            return m.Save();
        }

        /// <summary>팔 하나: +Z 가 손 방향, 손바닥이 안쪽(-X)을 보고 물건을 세로로 쥔 자세</summary>
        /// <param name="handEuler">손목 꺾임 (손 전체 회전)</param>
        /// <param name="flashlightGrip">손전등처럼 가는 막대를 주먹 속에 앞쪽으로 쥐는 자세</param>
        /// <param name="gripTilt">손전등이 엄지 쪽에서 앞으로 기운 정도(도)</param>
        private static void ArmContents(K.Model m, Transform arm, string socketName, Material sleeve, Material hand, Material cuff, Material rubber,
            Vector3 handEuler = default(Vector3), bool flashlightGrip = false, float gripTilt = 0f)
        {
            if (sleeve.name == "Mat_Skin") // 반팔: 소매 대신 맨 팔뚝 (팔꿈치 쪽 굵고 손목 쪽 가늘게)
                m.Part("Sleeve", K.Lathe("Mesh_Forearm", new[]
                {
                    V(0f, 0f), V(0.04f, 0f), V(0.044f, 0.06f), V(0.042f, 0.13f), V(0.036f, 0.21f), V(0.03f, 0.27f), V(0.027f, 0.3f), V(0, 0.3f)
                }, 24), sleeve, Vector3.zero, new Vector3(90, 0, 0), null, arm);
            else
            m.Part("Sleeve", K.Lathe("Mesh_Sleeve", new[]
            {
                V(0.052f, 0), V(0.053f, 0.12f), V(0.048f, 0.24f), V(0.047f, 0.268f), V(0.047f, 0.268f),
                V(0.05f, 0.272f), V(0.05f, 0.3f), V(0.05f, 0.3f), V(0.03f, 0.3f), V(0, 0.3f)
            }, 24), sleeve, Vector3.zero, new Vector3(90, 0, 0), null, arm);

            bool bare = rubber == null; // 맨손이면 손톱·관절 디테일
            // 손목: 팔뚝 쪽이 굵고 손 쪽이 가늘게
            if (cuff == null && rubber == null && sleeve.name.Contains("Denim")) // 캐주얼: 청재킷 소매 밖으로 나온 후드 소매
                m.Part("HoodieCuff", K.Torus("Mesh_HoodieCuff", 0.04f, 0.012f, 24, 10), HoodieMat(), new Vector3(0, 0, 0.3f), new Vector3(90, 0, 0), null, arm);
            m.TaperSegment("Wrist", hand, new Vector3(0, 0, 0.285f), new Vector3(0, 0, 0.352f), 0.027f, 0.022f, arm);
            if (cuff != null)
                m.Part("GloveCuff", K.Torus("Mesh_GloveCuff", 0.026f, 0.006f, 20, 8), cuff, new Vector3(0, 0, 0.305f), new Vector3(90, 0, 0), null, arm);

            // 손 전체 회전 중심(손목). 손바닥·손가락·소켓이 모두 이 아래 → 손목을 꺾어 쥐는 자세를 만들 수 있음
            const float wristZ = 0.35f;
            Transform hp = m.Empty("Hand", new Vector3(0f, 0f, wristZ), handEuler, arm);
            System.Func<float, float, float, Vector3> H = (x, y, z) => new Vector3(x, y, z - wristZ); // 팔 기준 좌표 → 손 기준

            // 손바닥: 손목 쪽이 좁고 손가락 쪽이 넓은 형태를 두 덩어리로
            m.Part("Palm", K.RoundedBox("Mesh_Palm", new Vector3(0.026f, 0.076f, 0.07f), 0.62f, 0.7f), hand, H(0.001f, -0.001f, 0.405f), Vector3.zero, null, hp);
            m.Part("PalmHeel", K.RoundedBox("Mesh_PalmHeel", new Vector3(0.027f, 0.06f, 0.04f), 0.7f, 0.7f), hand, H(-0.001f, -0.006f, 0.37f), Vector3.zero, null, hp);
            // 엄지 두덩 (엄지 아래 볼록한 근육)
            m.Part("Thenar", K.RoundedBox("Mesh_Thenar", new Vector3(0.024f, 0.032f, 0.05f), 1f, 1f), hand, H(-0.009f, 0.02f, 0.378f), new Vector3(0, 0, -15), null, hp);
            if (rubber != null)
                m.Part("PalmGrip", K.RoundedBox("Mesh_PalmGrip", new Vector3(0.004f, 0.07f, 0.075f), 0.3f, 0.3f), rubber, H(-0.0135f, 0, 0.4f), Vector3.zero, null, hp);

            // 손가락 4개 (F0 검지 ~ F3 새끼): 관절 3개짜리 사슬. 관절의 로컬 Y 회전으로 안쪽(-X)으로 굽음 → ProceduralHand 가 움직임
            Material tip = rubber != null ? rubber : hand;
            float[] lengths = { 1f, 1.1f, 1.02f, 0.8f };          // 중지가 가장 길고 새끼가 짧음
            float[] thick = { 1f, 1.04f, 0.97f, 0.85f };          // 굵기
            float[] zBase = { 0.437f, 0.44f, 0.437f, 0.43f };      // 손가락 뿌리 위치 (새끼는 조금 뒤)
            float[] ySpace = { 0.026f, 0.009f, -0.0075f, -0.0225f };
            for (int k = 0; k < 4; k++)
            {
                float f = lengths[k], t = thick[k];
                var root = m.Empty("F" + k + "_Base", H(-0.004f, ySpace[k], zBase[k]), Vector3.zero, hp);
                FingerChain(m, root, "F" + k, new[] { 0.025f * f, 0.0235f * f, 0.019f * f },
                    new[] { 0.0090f * t, 0.0081f * t, 0.0074f * t, 0.0064f * t }, hand, tip, tip, bare);
                if (bare) // 손등 쪽 손가락 마디 뼈 (너클)
                    m.Part("Knuckle" + k, K.RoundedBox("Mesh_Knuckle", new Vector3(0.012f, 0.014f, 0.014f), 1f, 1f), KnuckleMat(),
                        H(0.0085f, ySpace[k], zBase[k] - 0.002f), Vector3.zero, null, hp);
            }
            // 엄지: 뿌리 방향을 손바닥 앞쪽·위로 향하게 둔 뒤 같은 방식으로 굽힘
            var thumbRoot = m.Empty("T_Base", H(-0.008f, 0.03f, 0.36f), Quaternion.LookRotation(new Vector3(-0.014f, 0.014f, 0.03f), Vector3.up).eulerAngles, hp);
            FingerChain(m, thumbRoot, "T", new[] { 0.036f, 0.0285f, 0.017f }, new[] { 0.0115f, 0.0102f, 0.0093f, 0.0082f }, hand, hand, tip, bare);

            // 쥔 물건 위치: 손가락이 감싸는 통로(손 기준 Y 축 방향)의 가운데
            var socket = m.Empty(socketName, H(-0.034f, 0f, 0.425f), Vector3.zero, hp);
            if (flashlightGrip)
            {
                // 손전등은 주먹 속을 통과해 엄지 쪽(위)으로 뻗고, 손목을 꺾어 앞을 비추게 → 몸통 축(Y)을 앞쪽으로 눕힘
                socket.localRotation = Quaternion.Euler(-90f + gripTilt, 0f, 0f);
                socket.localPosition = H(-0.026f, 0.004f, 0.418f); // 가는 손잡이라 손바닥 쪽으로 붙임
            }

            var ph = arm.gameObject.AddComponent<ProceduralHand>();
            ph.isLeft = socketName.StartsWith("Left");
            ph.Pose = flashlightGrip ? HandPose.TightGrip : HandPose.Grip;
            ph.SnapTo(ph.Pose); // 프리팹 기본 모양 = 쥔 손
        }

        /// <summary>
        /// 관절 3개 사슬: Base → J1 → J2 → J3, 각 관절에 끝이 가늘어지는 마디 (+Z 방향).
        /// radius 는 관절 4곳(뿌리, 2관절, 3관절, 손끝)의 반지름. nail 이면 끝마디 손등 쪽(+X)에 손톱.
        /// </summary>
        private static void FingerChain(K.Model m, Transform root, string prefix, float[] len, float[] radius, Material m1, Material m2, Material m3, bool nail)
        {
            Material[] mats = { m1, m2, m3 };
            Transform parent = root;
            Vector3 offset = Vector3.zero;
            for (int j = 0; j < 3; j++)
            {
                var joint = m.Empty(prefix + "_J" + (j + 1), offset, Vector3.zero, parent);
                m.TaperSegment(prefix + "_Seg" + (j + 1), mats[j], Vector3.zero, new Vector3(0f, 0f, len[j]), radius[j], radius[j + 1], joint);
                if (nail && j == 2)
                {
                    float r = radius[3];
                    m.Part(prefix + "_Nail", K.RoundedBox("Mesh_Nail", new Vector3(0.0022f, 0.0115f, 0.011f), 0.6f, 0.4f), NailMat(),
                        new Vector3(r * 0.86f, 0f, len[j] * 0.78f), new Vector3(0f, -6f, 0f), new Vector3(1f, r / 0.0068f, 1f), joint);
                }
                parent = joint;
                offset = new Vector3(0f, 0f, len[j]);
            }
        }

        /// <summary>왼손목 전자시계 — 23:00 에 멈춰 있음</summary>
        private static void Watch(K.Model m, Transform leftArm)
        {
            var band = K.Mat("Mat_WatchBand", new Color(0.06f, 0.06f, 0.06f), null, 0.25f);
            var face = K.Mat("Mat_WatchCase", new Color(0.12f, 0.12f, 0.13f), null, 0.6f, 0.3f);
            var lcdTex = new K.Painter(128, 96, new Color(0.62f, 0.68f, 0.55f), 31)
                .SevenSeg("23:00", 0.06f, 0.22f, 0.94f, 0.78f, new Color(0.08f, 0.1f, 0.07f)).Save("Tex_WatchLCD");
            var lcd = K.Mat("Mat_WatchLCD", Color.white, lcdTex, 0.85f, 0f, new Color(0.12f, 0.16f, 0.1f));

            // 좌우 반전된 왼팔 안에서 다시 반전해 글자가 거꾸로 보이지 않게
            var g = m.Empty("Watch", new Vector3(0, 0, 0.325f), Vector3.zero, leftArm);
            g.localScale = new Vector3(-1f, 1f, 1f);
            m.Part("Band", K.Torus("Mesh_WatchBand", 0.0265f, 0.0045f, 24, 8), band, Vector3.zero, new Vector3(90, 0, 0), null, g);
            m.Part("Case", K.RoundedBox("Mesh_WatchCase", new Vector3(0.034f, 0.009f, 0.036f), 0.3f, 0.3f), face, new Vector3(0, 0.029f, 0), Vector3.zero, null, g);
            m.Part("LCD", K.Quad("Mesh_WatchLCD", 0.026f, 0.02f), lcd, new Vector3(0, 0.0337f, 0), Vector3.zero, null, g);
        }

        // ───────────────────────── 전신 (그림자·반사용) ─────────────────────────

        private static GameObject Body(string name, bool uniform)
        {
            var skin = SkinMat();
            var jeans = DenimMat("RM_Denim_Jeans", new Color(0.45f, 0.5f, 0.7f), 2f) ?? K.Mat("Mat_Jeans", Color.white, new K.Painter(128, 128, new Color(0.14f, 0.18f, 0.3f), 41).Twill(4, 0.2f).Noise(0.05f).Save("Tex_Jeans"), 0.15f);
            var shoes = K.Mat("Mat_Shoes", new Color(0.85f, 0.85f, 0.82f), null, 0.3f);
            var hair = K.Mat("Mat_Hair", new Color(0.06f, 0.05f, 0.05f), null, 0.4f);
            var eye = K.Mat("Mat_Eye", new Color(0.02f, 0.02f, 0.02f), null, 0.9f);
            Material hoodie = HoodieMat();
            Material top = uniform
                ? hoodie
                : DenimMat("RM_Denim_Jacket", Color.white, 2f) ?? K.Mat("Mat_DenimJacket", Color.white, new K.Painter(128, 128, Denim, 43).Twill(4, 0.18f).Noise(0.05f).Save("Tex_DenimJacket"), 0.15f);
            Material sleeves = uniform ? NavySleeveMat() : top;
            Material handMat = uniform ? GloveMat() : skin;

            var m = new K.Model(name);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Part("Shoe", K.RoundedBox("Mesh_Shoe", new Vector3(0.1f, 0.08f, 0.27f), 0.4f, 0.4f), shoes, new Vector3(0.1f * s, 0.04f, 0.03f), Vector3.zero);
                m.Segment("Leg", jeans, new Vector3(0.1f * s, 0.14f, 0), new Vector3(0.1f * s, 0.82f, 0), 0.068f);
                m.Segment("Arm", sleeves, new Vector3(0.235f * s, 1.4f, 0), new Vector3(0.26f * s, 0.98f, 0.03f), 0.052f);
                m.Part("Hand", K.RoundedBox("Mesh_BodyHand", new Vector3(0.06f, 0.11f, 0.05f), 0.8f, 0.8f), handMat,
                    new Vector3(0.265f * s, 0.89f, 0.035f), Vector3.zero);
                m.Part("Eye", K.RoundedBox("Mesh_Eye", new Vector3(0.022f, 0.012f, 0.01f), 1f, 1f), eye, new Vector3(0.04f * s, 1.675f, 0.1f), Vector3.zero);
            }
            m.Part("Hips", K.RoundedBox("Mesh_Hips", new Vector3(0.34f, 0.2f, 0.21f), 0.5f, 0.5f), jeans, new Vector3(0, 0.9f, 0), Vector3.zero);
            m.Part("Torso", K.RoundedBox("Mesh_Torso", new Vector3(0.42f, 0.56f, 0.25f), 0.5f, 0.6f), top, new Vector3(0, 1.22f, 0), Vector3.zero);
            m.Part("Hood", K.RoundedBox("Mesh_Hood", new Vector3(0.3f, 0.12f, 0.12f), 0.7f, 0.7f), hoodie,
                new Vector3(0, 1.47f, -0.1f), Vector3.zero);
            m.Segment("Neck", skin, new Vector3(0, 1.46f, 0), new Vector3(0, 1.54f, 0), 0.05f);
            m.Part("Head", K.RoundedBox("Mesh_Head", new Vector3(0.18f, 0.23f, 0.21f), 0.9f, 0.9f), skin, new Vector3(0, 1.66f, 0), Vector3.zero);
            m.Part("Hair", K.RoundedBox("Mesh_Hair", new Vector3(0.19f, 0.15f, 0.22f), 0.7f, 0.8f), hair, new Vector3(0, 1.725f, -0.012f), Vector3.zero);

            if (uniform)
            {
                var vestTex = new K.Painter(128, 128, Navy, 44).Noise(0.04f).Save("Tex_Vest");
                var vest = RealisticMaterials.Get("RM_Fleece_Vest", "polar_fleece", new Color(0.16f, 0.2f, 0.38f), new Vector2(2f, 2f), true, 0.6f) ?? K.Mat("Mat_Vest", Color.white, vestTex, 0.2f);
                var tagTex = new K.Painter(128, 64, new Color(0.97f, 0.97f, 0.95f), 45)
                    .Band(0.75f, 1f, new Color(0.15f, 0.3f, 0.6f))
                    .Rect(0.15f, 0.25f, 0.85f, 0.45f, new Color(0.2f, 0.2f, 0.2f)).Save("Tex_NameTag");
                var tag = K.Mat("Mat_NameTag", Color.white, tagTex, 0.6f);
                m.Part("Vest", K.RoundedBox("Mesh_Vest", new Vector3(0.44f, 0.5f, 0.27f), 0.45f, 0.55f), vest, new Vector3(0, 1.21f, 0), Vector3.zero);
                m.Part("NameTag", K.Quad("Mesh_NameTag", 0.07f, 0.035f), tag, new Vector3(0.1f, 1.33f, 0.137f), new Vector3(-90, 180, 0));
            }
            return m.Save();
        }
    }
}
#endif
