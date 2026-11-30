#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Playables;

namespace OutOfService.EditorTools
{
    /// <summary>
    /// 임시 모델 미리보기 이미지를 Logs 폴더에 PNG 로 저장 (모양 확인용).
    /// 메뉴: OutOfService > 모델 미리보기 이미지 저장
    /// 배치: Unity.exe -batchmode -quit -projectPath ... -executeMethod OutOfService.EditorTools.ModelPreview.BuildAndCapture
    /// </summary>
    public static class ModelPreview
    {
        private static string OutDir { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs")); } }

        public static void BuildAndCapture()
        {
            QATestSceneBuilder.BuildTestSceneBatch();
            CaptureAll();
            CaptureRoom();
        }

        /// <summary>QA 테스트 씬을 플레이어 눈높이에서 몇 장 찍음 (조명·재질·후처리 확인)</summary>
        public static void CaptureRoom()
        {
            const string scenePath = "Assets/QA_TestScene/QA_TestScene.unity";
            if (!File.Exists(scenePath)) return;
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var pivot = GameObject.Find("Player/CameraPivot");
            if (pivot == null) return;
            var cam = pivot.GetComponent<Camera>();
            Vector3 p0 = pivot.transform.position;
            Capture(cam, "Preview_Room_Start.png");                                        // 시작 지점 → 진열대
            cam.transform.SetPositionAndRotation(new Vector3(-3f, 1.6f, -2f), Quaternion.Euler(5f, -55f, 0f));
            Capture(cam, "Preview_Room_Showcase.png");                                     // 쇼케이스·터널 쪽
            cam.transform.SetPositionAndRotation(new Vector3(0f, 1.6f, 6f), Quaternion.Euler(-3f, 0f, 0f));
            Capture(cam, "Preview_Room_Exit.png");                                         // 출구 셔터·비상구 표시등
            CaptureMirror(cam);
            cam.transform.position = p0;
        }

        /// <summary>전신거울 앞에 몸(근무복)을 세우고 거울을 비스듬히 봄</summary>
        private static void CaptureMirror(Camera cam)
        {
            var mirror = Object.FindFirstObjectByType<Mirror>();
            PlayerCharacterSetup.Result r = PlayerCharacterSetup.Setup();
            if (mirror == null || r == null) return;
            Transform root = mirror.transform.parent;
            Vector3 n = root.forward, m = root.position;
            var body = (GameObject)PrefabUtility.InstantiatePrefab(r.bodyUniform);
            body.transform.SetPositionAndRotation(m + n * 1.2f, Quaternion.LookRotation(-n));
            Pose(body, "Breathing_Idle", 0.3f);
            Vector3 side = Vector3.Cross(Vector3.up, n).normalized;
            cam.transform.position = m + n * 2.6f + side * 0.7f + Vector3.up * 1.55f;
            cam.transform.LookAt(m + Vector3.up * 1.0f);
            cam.aspect = 1280f / 720f;
            mirror.RenderNow(cam);
            mirror.RenderNow(cam);
            Capture(cam, "Preview_Room_Mirror.png");
            FreeGraphs();
            Object.DestroyImmediate(body);
        }

        [MenuItem("OutOfService/모델 미리보기 이미지 저장", priority = 40)]
        public static void CaptureMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CaptureAll();
            EditorUtility.RevealInFinder(Path.Combine(OutDir, "Preview_Items.png"));
        }

        public static void CaptureAll()
        {
            var models = ProceduralModels.BuildAll();
            Directory.CreateDirectory(OutDir);

            // 1) 아이템 진열
            NewStage(new Color(0.18f, 0.18f, 0.2f));
            GameObject[] items = { models.flashlight, models.bacchus, models.battery, models.radio, models.key };
            for (int i = 0; i < items.Length; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(items[i]);
                go.transform.position = new Vector3(-0.36f + i * 0.09f, 0.06f, 0f);
                go.transform.rotation = Quaternion.Euler(0f, i == 0 ? -60f : 0f, 0f);
            }
            Render("Preview_Items.png", new Vector3(0f, 0.12f, -0.55f), new Vector3(8f, 0f, 0f), 50f);

            // Mixamo 진짜 팔이 있으면 그걸로
            var realChar = PlayerCharacterSetup.Setup(models);
            GameObject armsC = realChar != null && realChar.armsCasual != null ? realChar.armsCasual : models.armsCasual;
            GameObject armsU = realChar != null && realChar.armsUniform != null ? realChar.armsUniform : models.armsUniform;

            // 2) 1인칭 시점 (캐주얼 + 손전등/바나나우유, 근무복 + 손전등/컵라면)
            FirstPerson(armsC, models.flashlight, models.bacchus, "Preview_FP_Casual.png");
            FirstPerson(armsU, models.flashlight, models.radio, "Preview_FP_Uniform.png");
            // 걷기: 왼손(손전등)만 / 달리기: 양팔 흔드는 중 (한쪽 앞, 한쪽 뒤)
            FirstPerson(armsC, models.flashlight, models.bacchus, "Preview_FP_Walk.png", 0f, 1f, 0f, 0f);
            FirstPerson(armsC, models.flashlight, models.bacchus, "Preview_FP_Run.png", 1f, 1f, 1f, Mathf.PI * 0.5f);   // 오른팔 앞
            FirstPerson(armsC, models.flashlight, models.bacchus, "Preview_FP_Run2.png", 1f, 1f, 1f, Mathf.PI * 1.5f);  // 왼팔 앞

            // 2-1) 손가락 자세 비교 (편 손 / 자연스러운 손 / 쥔 손 / 주먹)
            HandPoses(models.armsCasual, "Preview_HandPoses.png");

            // 3) 전신 (반사·그림자용)
            NewStage(new Color(0.2f, 0.2f, 0.22f));
            var a = (GameObject)PrefabUtility.InstantiatePrefab(models.bodyCasual);
            a.transform.position = new Vector3(-0.45f, 0f, 0f);
            a.transform.rotation = Quaternion.Euler(0f, 160f, 0f);
            var b = (GameObject)PrefabUtility.InstantiatePrefab(models.bodyUniform);
            b.transform.position = new Vector3(0.45f, 0f, 0f);
            b.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
            Render("Preview_Body.png", new Vector3(0f, 1.1f, -3.2f), new Vector3(5f, 0f, 0f), 40f);

            // 4) Mixamo 진짜 몸 (있을 때만)
            MixamoPreviews();

            Debug.Log("[ModelPreview] saved to " + OutDir);
        }

        private static void FirstPerson(GameObject arms, GameObject left, GameObject right, string file,
            float rightRaise = 1f, float leftRaise = 1f, float run = 0f, float phase = 0f)
        {
            NewStage(new Color(0.05f, 0.05f, 0.06f));
            // 마트 진열대 느낌의 배경
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.position = new Vector3(0, -1.6f, 3f);
            var shelf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shelf.transform.position = new Vector3(0.9f, -0.6f, 2.5f);
            shelf.transform.localScale = new Vector3(0.6f, 2f, 4f);

            var cam = NewCamera(Vector3.zero, Vector3.zero, 55f);
            var armsGo = (GameObject)PrefabUtility.InstantiatePrefab(arms);
            armsGo.transform.SetParent(cam.transform, false);
            if (rightRaise < 1f || leftRaise < 1f || run > 0f)
            {
                var tmp = new GameObject("ArmMotionPreview").AddComponent<ArmMotion>();
                tmp.ApplyPreview(armsGo, rightRaise, leftRaise, run, phase);
                Object.DestroyImmediate(tmp.gameObject);
            }
            var rig = armsGo.GetComponent<FirstPersonArmsRig>();
            if (rig != null)
            {
                // 게임과 같은 순서: 손가락 기준은 T자 자세에서 먼저 잡고 → IK
                foreach (var ph in armsGo.GetComponentsInChildren<ProceduralHand>(true))
                    ph.SnapTo(ph.isLeft ? HandPose.TightGrip : HandPose.Grip);
                rig.Solve();
            }
            Attach(armsGo, "LeftHandSocket", left);
            Attach(armsGo, "RightHandSocket", right);

            var spot = new GameObject("Spot").AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 15f; spot.spotAngle = 60f; spot.intensity = 3f;
            spot.color = new Color(1f, 0.95f, 0.85f);
            spot.transform.position = new Vector3(-0.12f, -0.2f, 0.55f);
            var fill = new GameObject("Fill").AddComponent<Light>();
            fill.type = LightType.Point; fill.range = 2f; fill.intensity = 0.8f;
            fill.transform.position = new Vector3(0.2f, 0.3f, 0.1f);

            Capture(cam, file);

            // 손목시계 확대 (글자 방향 확인용)
            Transform watch = Find(armsGo.transform, "LCD");
            if (watch != null)
            {
                armsGo.transform.SetParent(null, true); // 팔이 카메라를 따라 돌지 않게
                cam.fieldOfView = 8f;
                cam.transform.LookAt(watch.position);
                Capture(cam, file.Replace(".png", "_Watch.png"));
            }
        }

        /// <summary>오른손을 옆에서 본 모습 4개를 나란히: Open, Relaxed, Grip, Fist</summary>
        private static void HandPoses(GameObject arms, string file)
        {
            NewStage(new Color(0.16f, 0.16f, 0.18f));
            HandPose[] poses = { HandPose.Open, HandPose.Relaxed, HandPose.Grip, HandPose.Fist };
            for (int i = 0; i < poses.Length; i++)
            {
                var go = Object.Instantiate(arms); // 프리팹 연결 없는 복사본 (자식을 꺼내 옮기기 위해)
                Transform left = Find(go.transform, "LeftArm");
                if (left != null) left.gameObject.SetActive(false);
                Transform right = Find(go.transform, "RightArm");
                Transform sleeve = Find(right, "Sleeve");
                if (sleeve != null) sleeve.gameObject.SetActive(false); // 손만 보이게
                var hand = right.GetComponent<ProceduralHand>();
                hand.SnapTo(poses[i]);
                // 팔이 오른쪽(+X)을 향하고 손가락이 위(+Y)로 굽도록 옆모습으로 배치 → 굽은 정도가 한눈에 보임
                right.SetParent(null, true);
                right.localScale = Vector3.one;
                right.rotation = Quaternion.LookRotation(Vector3.right, Vector3.back);
                Vector3 handCenter = new Vector3(-0.26f + i * 0.2f, -0.03f, 0f);
                right.position = handCenter - right.rotation * new Vector3(0f, 0f, 0.43f);
                Object.DestroyImmediate(go);
            }
            var cam = NewCamera(new Vector3(0f, 0.02f, -0.6f), new Vector3(0f, 0f, 0f), 45f);
            var fill = new GameObject("Fill").AddComponent<Light>();
            fill.type = LightType.Point; fill.range = 3f; fill.intensity = 1.2f;
            fill.transform.position = new Vector3(0f, 0.3f, -0.4f);
            Capture(cam, file);

            // 손등 클로즈업 (손톱·너클·피부 확인)
            NewStage(new Color(0.16f, 0.16f, 0.18f));
            var g2 = Object.Instantiate(arms);
            Transform l2 = Find(g2.transform, "LeftArm");
            if (l2 != null) l2.gameObject.SetActive(false);
            Transform r2 = Find(g2.transform, "RightArm");
            r2.GetComponent<ProceduralHand>().SnapTo(HandPose.Relaxed);
            r2.SetParent(null, true);
            r2.localScale = Vector3.one;
            r2.rotation = Quaternion.LookRotation(Vector3.right, Vector3.up); // 손등(+X)이 카메라 쪽
            r2.position = new Vector3(0f, 0f, 0f) - r2.rotation * new Vector3(0f, 0f, 0.42f);
            Object.DestroyImmediate(g2);
            var cam2 = NewCamera(new Vector3(0f, 0.03f, -0.28f), new Vector3(5f, 0f, 0f), 35f);
            var f2 = new GameObject("Fill").AddComponent<Light>();
            f2.type = LightType.Point; f2.range = 2f; f2.intensity = 0.5f;
            f2.transform.position = new Vector3(-0.1f, 0.15f, -0.2f);
            Capture(cam2, file.Replace(".png", "_Closeup.png"));
        }

        private static void Attach(GameObject arms, string socketName, GameObject prefab)
        {
            Transform socket = Find(arms.transform, socketName);
            if (socket == null || prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetPositionAndRotation(socket.position, socket.rotation);
        }

        private static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var f = Find(t.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }

        private static readonly System.Collections.Generic.List<UnityEngine.Playables.PlayableGraph> _graphs = new System.Collections.Generic.List<UnityEngine.Playables.PlayableGraph>();

        /// <summary>몸 모델을 해당 클립의 t(0~1) 지점 자세로 (렌더가 끝날 때까지 그래프 유지)</summary>
        private static void Pose(GameObject body, string clipName, float t)
        {
            var anim = body.GetComponentInChildren<Animator>();
            var path = PlayerCharacterSetup.AnimDir + "/" + clipName + ".fbx";
            AnimationClip clip = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is AnimationClip && !o.name.StartsWith("__preview__")) clip = (AnimationClip)o;
            if (anim == null || clip == null) return;
            var g = UnityEngine.Playables.PlayableGraph.Create();
            var output = UnityEngine.Animations.AnimationPlayableOutput.Create(g, "o", anim);
            var cp = UnityEngine.Animations.AnimationClipPlayable.Create(g, clip);
            output.SetSourcePlayable(cp);
            cp.SetTime(clip.length * t);
            g.Evaluate();
            _graphs.Add(g);
        }

        private static void FreeGraphs()
        {
            foreach (var g in _graphs) if (g.IsValid()) g.Destroy();
            _graphs.Clear();
        }

        private static void MixamoPreviews()
        {
            PlayerCharacterSetup.Result r = PlayerCharacterSetup.Setup();
            if (r == null) return;

            // 전신: 캐주얼 / 근무복 / 걷기 / 앉기
            NewStage(new Color(0.2f, 0.2f, 0.22f));
            GameObject[] bodies = { r.bodyCasual, r.bodyUniform, r.bodyCasual, r.bodyUniform, r.bodyCasual };
            string[] clips = { "Breathing_Idle", "Breathing_Idle", "Walking", "Crouch_Idle", "Jump" };
            float[] times = { 0.3f, 0.3f, 0.3f, 0.3f, 0.45f };
            for (int i = 0; i < bodies.Length; i++)
            {
                var b = (GameObject)PrefabUtility.InstantiatePrefab(bodies[i]);
                b.transform.position = new Vector3(-2f + i, 0f, 0f);
                b.transform.rotation = Quaternion.Euler(0f, 180f + (i - 2f) * 12f, 0f);
                Pose(b, clips[i], times[i]);
            }
            Render("Preview_Body_Mixamo.png", new Vector3(0f, 1.0f, -5.6f), new Vector3(4f, 0f, 0f), 40f);
            FreeGraphs();

            // 1인칭으로 고개 숙였을 때 (서서 걷기 / 앉기) — 머리·팔은 숨김, 1인칭 팔 모델은 따로
            LookDown(r.bodyCasual, "Walking", 1.6f, "Preview_FP_LookDown.png");
            LookDown(r.bodyUniform, "Crouch_Idle", 0.95f, "Preview_FP_CrouchDown.png");
        }

        private static void LookDown(GameObject prefab, string clip, float eyeY, string file)
        {
            NewStage(new Color(0.12f, 0.12f, 0.14f));
            var anchor = new GameObject("BodyAnchor").transform;
            var body = (GameObject)PrefabUtility.InstantiatePrefab(prefab, anchor);
            Pose(body, clip, 0.3f);
            var cam = NewCamera(new Vector3(0f, eyeY, 0f), new Vector3(75f, 0f, 0f), 60f);
            var fp = body.GetComponent<FirstPersonBody>();
            if (fp != null)
            {
                fp.eye = cam.transform;
                var unused = fp.Animators; // 초기화 → 머리·팔 숨김
                for (int i = 0; i < 4; i++) fp.Align(0f);
            }
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.GetComponent<Renderer>().sharedMaterial = ProceduralKit.Mat("Mat_PreviewGround", new Color(0.45f, 0.45f, 0.47f), null, 0.2f);
            cam.nearClipPlane = 0.05f;
            Capture(cam, file);
            FreeGraphs();
        }

        private static void NewStage(Color background)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.35f, 0.35f, 0.38f);
            RenderSettings.skybox = null;
            var key = new GameObject("Key").AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.1f;
            key.shadows = LightShadows.Soft;
            key.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            _bg = background;
        }

        private static Color _bg;

        private static Camera NewCamera(Vector3 pos, Vector3 euler, float fov)
        {
            var cam = new GameObject("PreviewCam").AddComponent<Camera>();
            cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.01f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = _bg;
            return cam;
        }

        private static void Render(string file, Vector3 pos, Vector3 euler, float fov)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = Vector3.one * 0.5f;
            ground.GetComponent<Renderer>().sharedMaterial = ProceduralKit.Mat("Mat_PreviewGround", new Color(0.45f, 0.45f, 0.47f), null, 0.2f);
            Capture(NewCamera(pos, euler, fov), file);
        }

        private static void Capture(Camera cam, string file)
        {
            const int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;

            // 첫 렌더는 방금 갱신한 텍스처가 아직 GPU 에 안 올라가 회색으로 나올 수 있어 두 번 그림
            for (int pass = 0; pass < 2; pass++)
            {
                var req = new RenderPipeline.StandardRequest();
                if (RenderPipeline.SupportsRenderRequest(cam, req))
                {
                    req.destination = rt;
                    RenderPipeline.SubmitRenderRequest(cam, req);
                }
                else
                {
                    cam.Render();
                }
            }

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(OutDir, file), tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }
}
#endif
