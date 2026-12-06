// LW_ParkDLook.cs — "The Park" 느낌 후처리 D안(탈색 악몽). Editor 폴더에 넣으면 됨.
// 메뉴: Tools > LotteWorld > Look > Park D 켜기 / Park D 끄기
// 기존 LW_NightVolume·LW_NightProfile은 건드리지 않음. 씬 저장도 하지 않음(Ctrl+Z로 되돌릴 수 있음).
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

namespace LotteWorld.Look
{
    public static class LW_ParkDLook
    {
        const string Dir = "Assets/Maps/LotteWorld/Look";
        const string ProfilePath = Dir + "/LW_ParkD.asset";
        const string VolumeName = "LW_ParkD_Volume";
        const string K = "LW_ParkD_";                       // 켜기 전 값 보관(에디터 세션 동안)

        static readonly Color FogColor = new Color(0.05f, 0.055f, 0.06f);
        const float FogDensity = 0.03f;

        [MenuItem("Tools/LotteWorld/Look/Park D 켜기")]
        public static void TurnOn()
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp))
            {
                Debug.LogError("[ParkD] URP가 활성 렌더 파이프라인이 아닙니다. 아무것도 바꾸지 않았습니다.");
                return;
            }
            if (!urp.supportsHDR) Debug.LogWarning("[ParkD] URP Asset의 HDR이 꺼져 있습니다. ACES 톤매핑·Bloom이 제대로 안 보일 수 있습니다.");

            VolumeProfile profile = GetOrCreateProfile();
            Camera cam = FindCamera();
            int layer = 0;
            UniversalAdditionalCameraData camData = null;
            if (cam != null && cam.TryGetComponent(out camData))
            {
                int mask = camData.volumeLayerMask;
                if ((mask & 1) == 0)
                    for (int i = 0; i < 32; i++)
                        if ((mask & (1 << i)) != 0) { layer = i; break; }
            }

            // 다른 Volume보다 우선하도록 priority를 하나 높게
            float top = 0f;
            foreach (Volume v in All<Volume>())
                if (v.name != VolumeName && v.priority > top) top = v.priority;

            GameObject go = FindVolumeObject();
            if (go == null)
            {
                go = new GameObject(VolumeName);
                Undo.RegisterCreatedObjectUndo(go, "Park D 켜기");
                go.AddComponent<Volume>();
            }
            else Undo.RecordObject(go, "Park D 켜기");
            Volume vol = go.GetComponent<Volume>();
            Undo.RecordObject(vol, "Park D 켜기");
            go.layer = layer;
            vol.isGlobal = true;
            vol.priority = top + 1f;
            vol.weight = 1f;
            vol.sharedProfile = profile;
            go.SetActive(true);

            // 켜기 전 값 보관(이미 켜져 있으면 덮어쓰지 않음)
            if (!SessionState.GetBool(K + "saved", false))
            {
                SessionState.SetBool(K + "saved", true);
                SessionState.SetBool(K + "fog", RenderSettings.fog);
                SessionState.SetInt(K + "mode", (int)RenderSettings.fogMode);
                SessionState.SetFloat(K + "dens", RenderSettings.fogDensity);
                SessionState.SetString(K + "col", ColorUtility.ToHtmlStringRGBA(RenderSettings.fogColor));
                SessionState.SetBool(K + "pp", camData != null && camData.renderPostProcessing);
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogDensity = FogDensity;
            if (camData != null)
            {
                Undo.RecordObject(camData, "Park D 켜기");
                camData.renderPostProcessing = true;
            }
            else Debug.LogWarning("[ParkD] 카메라를 못 찾았습니다. 플레이어 카메라의 Post Processing을 직접 켜 주세요.");

            Debug.Log($"[ParkD] 켬 — Volume '{VolumeName}' (layer {layer}, priority {vol.priority}), 프로필 {ProfilePath}, 카메라 {(cam != null ? cam.name : "없음")}. Game 뷰에서 확인하세요. 씬은 저장하지 않았습니다.");
        }

        [MenuItem("Tools/LotteWorld/Look/Park D 끄기")]
        public static void TurnOff()
        {
            GameObject go = FindVolumeObject();
            if (go != null)
            {
                Undo.RecordObject(go, "Park D 끄기");
                go.SetActive(false);
            }
            if (SessionState.GetBool(K + "saved", false))
            {
                RenderSettings.fog = SessionState.GetBool(K + "fog", false);
                RenderSettings.fogMode = (FogMode)SessionState.GetInt(K + "mode", (int)FogMode.ExponentialSquared);
                RenderSettings.fogDensity = SessionState.GetFloat(K + "dens", 0.01f);
                if (ColorUtility.TryParseHtmlString("#" + SessionState.GetString(K + "col", "808080FF"), out Color c)) RenderSettings.fogColor = c;
                Camera cam = FindCamera();
                if (cam != null && cam.TryGetComponent(out UniversalAdditionalCameraData camData))
                {
                    Undo.RecordObject(camData, "Park D 끄기");
                    camData.renderPostProcessing = SessionState.GetBool(K + "pp", false);
                }
                SessionState.SetBool(K + "saved", false);
                Debug.Log("[ParkD] 끔 — 안개·카메라 후처리를 켜기 전 값으로 되돌렸습니다.");
            }
            else Debug.Log("[ParkD] 끔 — Volume만 껐습니다(이번 에디터 실행에서 켠 기록이 없어 안개·카메라는 그대로).");
        }

        // 열려 있는 모든 씬에서 컴포넌트 찾기(꺼진 오브젝트 포함)
        static List<T> All<T>() where T : Component
        {
            var list = new List<T>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene sc = SceneManager.GetSceneAt(i);
                if (!sc.isLoaded) continue;
                foreach (GameObject root in sc.GetRootGameObjects()) list.AddRange(root.GetComponentsInChildren<T>(true));
            }
            return list;
        }

        static Camera FindCamera()
        {
            if (Camera.main != null) return Camera.main;
            foreach (Camera c in All<Camera>())
                if (c.gameObject.activeInHierarchy && c.cameraType == CameraType.Game) return c;
            return null;
        }

        static GameObject FindVolumeObject()
        {
            foreach (Volume v in All<Volume>())
                if (v.name == VolumeName) return v.gameObject;
            return null;
        }

        static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T c = profile.Add<T>(false);
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, profile);     // 프로필 에셋 안에 같이 저장
            return c;
        }

        static VolumeProfile GetOrCreateProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile != null) return profile;
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Maps/LotteWorld", "Look");
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);

            Tonemapping tm = Add<Tonemapping>(profile);
            tm.mode.Override(TonemappingMode.ACES);

            ColorAdjustments ca = Add<ColorAdjustments>(profile);
            ca.postExposure.Override(1.4f);   // 12/6: -1 → -0.1 → 0.4 → 1.4 (화면이 너무 어두워 세 번 올림. 처음보다 약 5.3배 밝음)
            ca.contrast.Override(35f);
            ca.saturation.Override(-70f);

            SplitToning st = Add<SplitToning>(profile);
            st.shadows.Override(new Color(0.47f, 0.50f, 0.55f));
            st.highlights.Override(new Color(0.54f, 0.51f, 0.47f));
            st.balance.Override(0f);

            Bloom bl = Add<Bloom>(profile);
            bl.threshold.Override(0.9f);
            bl.intensity.Override(0.5f);
            bl.scatter.Override(0.7f);

            Vignette vg = Add<Vignette>(profile);
            vg.color.Override(Color.black);
            vg.intensity.Override(0.5f);
            vg.smoothness.Override(0.4f);

            FilmGrain fg = Add<FilmGrain>(profile);
            fg.type.Override(FilmGrainLookup.Medium1);
            fg.intensity.Override(0.45f);
            fg.response.Override(0.8f);

            ChromaticAberration chr = Add<ChromaticAberration>(profile);
            chr.intensity.Override(0.5f);

            LensDistortion ld = Add<LensDistortion>(profile);
            ld.intensity.Override(-0.2f);
            ld.scale.Override(1f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }
    }
}
#endif
