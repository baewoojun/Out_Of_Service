using System.Collections.Generic;
using UnityEngine;

namespace OutOfService.UI
{
    /// <summary>
    /// 아이템 아이콘을 3D 모델(ItemData.heldPrefab)로 직접 그려서 만든다 (이미지 파일이 없어도 됨).
    /// ItemData.icon 이 있으면 그걸 그대로 쓰고, 없으면 처음 한 번만 그려서 기억해 둠.
    ///
    /// 그리는 방법: 장면에서 아주 먼 곳(아래 5000m)에 모델을 잠깐 놓고, 전용 카메라·조명으로 비스듬히(3/4 각도)
    /// 찍어 투명 배경 이미지로 저장한 뒤 바로 지움. 게임 화면·거울에는 안 보임.
    /// </summary>
    public static class ItemIconRenderer
    {
        public const int Size = 160;
        private const int IconLayer = 31;
        private static readonly Dictionary<ItemData, Sprite> Cache = new Dictionary<ItemData, Sprite>();
        private static readonly Vector3 Stage = new Vector3(0f, -5000f, 0f);

        /// <summary>아이템 아이콘 (없으면 null)</summary>
        public static Sprite Get(ItemData item)
        {
            if (item == null) return null;
            if (item.icon != null) return item.icon;
            Sprite s;
            if (Cache.TryGetValue(item, out s) && s != null) return s;
            s = item.heldPrefab != null ? Render(item.heldPrefab, item.displayName) : null;
            Cache[item] = s;
            return s;
        }

        private static Bounds WorldBounds(Renderer[] rends)
        {
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }

        private static Sprite Render(GameObject prefab, string label)
        {
            GameObject root = null, camGo = null, keyGo = null, fillGo = null, frontGo = null;
            RenderTexture rt = null;
            RenderTexture prevActive = RenderTexture.active;
            try
            {
                root = new GameObject("ItemIconStage");
                root.hideFlags = HideFlags.HideAndDontSave;
                root.SetActive(false); // 복제 중에 스크립트(Awake)가 돌지 않게
                root.transform.position = Stage;
                GameObject inst = Object.Instantiate(prefab, root.transform);
                inst.transform.localPosition = Vector3.zero;

                // 모양만 남김: 스크립트·조명·콜라이더 제거, 전용 레이어로
                foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
                foreach (var l in inst.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
                foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = IconLayer;
                root.SetActive(true);

                Renderer[] rends = inst.GetComponentsInChildren<Renderer>();
                if (rends.Length == 0) return null;

                // 모든 아이템을 같은 모습으로: 가장 긴 쪽을 위로 세운 뒤 → 3/4 각도로 살짝 돌리고 → 왼쪽 아래~오른쪽 위 대각선으로 기울임
                inst.transform.rotation = Quaternion.identity;
                Bounds raw = WorldBounds(rends);
                Vector3 e = raw.extents;
                Vector3 longAxis = e.x >= e.y && e.x >= e.z ? Vector3.right : (e.y >= e.z ? Vector3.up : Vector3.forward);
                Quaternion upright = Quaternion.FromToRotation(longAxis, Vector3.up);
                inst.transform.rotation = Quaternion.Euler(0f, 0f, -38f) * Quaternion.Euler(-14f, 0f, 0f) * Quaternion.Euler(0f, 32f, 0f) * upright;

                // 가운데로 옮기고 화면 가로·세로 크기에 맞춰 꽉 차게 (정사영)
                Bounds b = WorldBounds(rends);
                inst.transform.position += Stage - b.center;
                float half = Mathf.Max(0.005f, Mathf.Max(b.extents.x, b.extents.y)) * 1.28f;
                float radius = Mathf.Max(0.01f, b.extents.magnitude);

                // 카메라 (투명 배경, 원근 약하게)
                camGo = new GameObject("ItemIconCamera");
                camGo.hideFlags = HideFlags.HideAndDontSave;
                var cam = camGo.AddComponent<Camera>();
                cam.enabled = false;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.cullingMask = 1 << IconLayer;
                cam.orthographic = true;
                cam.orthographicSize = half;
                cam.allowHDR = false;
                cam.allowMSAA = true;
                float dist = radius * 4f + 0.1f;
                cam.nearClipPlane = Mathf.Max(0.01f, dist - radius * 2f);
                cam.farClipPlane = dist + radius * 2f;
                camGo.transform.position = Stage + new Vector3(0f, 0f, -dist);
                camGo.transform.rotation = Quaternion.identity;

                // 조명: 위·왼쪽 앞에서 주광, 오른쪽 뒤에서 테두리광 (어두운 장면 조명과 상관없이 잘 보이게)
                keyGo = new GameObject("ItemIconKeyLight");
                keyGo.hideFlags = HideFlags.HideAndDontSave;
                var key = keyGo.AddComponent<Light>();
                key.type = LightType.Point; key.range = dist * 4f; key.intensity = 2.0f; key.color = new Color(1f, 0.97f, 0.92f);
                keyGo.transform.position = Stage + new Vector3(-radius * 2.5f, radius * 3f, -dist * 0.8f);
                fillGo = new GameObject("ItemIconRimLight");
                fillGo.hideFlags = HideFlags.HideAndDontSave;
                var fill = fillGo.AddComponent<Light>();
                fill.type = LightType.Point; fill.range = dist * 4f; fill.intensity = 1.2f; fill.color = new Color(0.8f, 0.88f, 1f);
                fillGo.transform.position = Stage + new Vector3(radius * 3f, radius * 1.5f, radius * 2.5f);
                frontGo = new GameObject("ItemIconFrontLight");
                frontGo.hideFlags = HideFlags.HideAndDontSave;
                var front = frontGo.AddComponent<Light>();
                front.type = LightType.Point; front.range = dist * 4f; front.intensity = 0.75f; front.color = Color.white;
                frontGo.transform.position = Stage + new Vector3(0f, radius * 0.5f, -dist * 0.6f);

                rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
                cam.targetTexture = rt;
                cam.Render();

                RenderTexture.active = rt;
                var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                tex.Apply();
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.name = "Icon_" + label;
                return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[ItemIconRenderer] " + label + " 아이콘을 만들지 못해 이름으로 표시합니다: " + e.Message);
                return null;
            }
            finally
            {
                RenderTexture.active = prevActive;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                if (camGo != null) Object.Destroy(camGo);
                if (keyGo != null) Object.Destroy(keyGo);
                if (fillGo != null) Object.Destroy(fillGo);
                if (frontGo != null) Object.Destroy(frontGo);
                if (root != null) Object.Destroy(root);
            }
        }
    }
}
