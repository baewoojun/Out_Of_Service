// RenderMemoryTrim.cs — 실행 파일에서 마트 장면을 연 직후, 화면 그리기에만 쓰는 메시·텍스처의 CPU 사본을 버린다 (화면은 그대로).
//
// 왜: 마트의 생성 메시 7,852개와 생성 텍스처(RGBA32) 285장이 Read/Write 가 켜진 채 빌드에 들어가서,
//     GPU 에 올린 것과 같은 내용을 CPU 메모리에도 들고 있다 (메시 약 1.8 GB, 텍스처 약 0.4 GB. 12-22 재단장 전 마트에서 잰 값).
//     내장 그래픽은 GPU 메모리도 시스템 RAM 이라 같은 데이터가 RAM 에 두 벌 있는 셈이다.
//     에셋에서 Read/Write 를 끄는 게 정석이지만 그러면 깃에서 수 GB 의 YAML 파일이 바뀌므로, 장면을 연 뒤 사본만 버린다.
//   - 건드리지 않는 것: MeshCollider·스킨 메시·파티클이 쓰는 메시, 글자(TextMeshPro) 메시·재질,
//     스크립트가 메시를 읽는 롯데월드·매직아일랜드 장면 (FlumePath·WaterSurface·ParkPowerOn)
//   - 장면을 연 순간(sceneLoaded, 각 오브젝트의 Start 전)에 대상을 모으고, 프레임마다 64 MB 씩 나눠 버린다. 마트에는 실행 중에 메시·텍스처를 만들거나 고치는 코드가 없다 (12-22 확인)
//     한 번에 다 버리면 GPU 에 다시 올리는 동안 옛 버퍼와 새 버퍼가 같이 있어 그래픽 메모리가 잠깐 0.9 GB 늘었다 (12-22 측정). 나눠서 그 폭을 줄인다
//   - 에디터에서는 돌지 않는다 (에셋 원본이 바뀌지 않게). 나중에 에셋의 Read/Write 를 끄면 버릴 것이 없어 저절로 아무것도 하지 않는다
//   - 장면을 연 뒤 실행 중에 메시·텍스처 내용을 읽거나 바꾸는 코드를 마트에 넣으려면, 그 메시·텍스처는 여기서 빼야 한다
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.SceneManagement;

namespace OutOfService
{
    public static class RenderMemoryTrim
    {
        static readonly int[] TextureSlots =
        {
            Shader.PropertyToID("_BaseMap"), Shader.PropertyToID("_MainTex"), Shader.PropertyToID("_BumpMap"),
            Shader.PropertyToID("_MetallicGlossMap"), Shader.PropertyToID("_SpecGlossMap"), Shader.PropertyToID("_OcclusionMap"),
            Shader.PropertyToID("_EmissionMap"), Shader.PropertyToID("_ParallaxMap"), Shader.PropertyToID("_DetailAlbedoMap"),
            Shader.PropertyToID("_DetailNormalMap"), Shader.PropertyToID("_DetailMask"),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            if (Application.isEditor) return;   // 에디터 플레이에서는 돌지 않는다 (에셋 원본이 바뀌지 않게)
            SceneManager.sceneLoaded -= OnSceneLoaded; SceneManager.sceneLoaded += OnSceneLoaded;
            AddToPlayerLoop();
        }

        // 게임 루프의 Update 단계에 Step 을 한 번만 끼운다 (버릴 것이 없으면 Step 은 바로 돌아간다)
        static void AddToPlayerLoop()
        {
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            for (int i = 0; i < loop.subSystemList.Length; i++)
            {
                if (loop.subSystemList[i].type != typeof(UnityEngine.PlayerLoop.Update)) continue;
                var steps = new List<PlayerLoopSystem>(loop.subSystemList[i].subSystemList);
                if (steps.Exists(x => x.type == typeof(RenderMemoryTrim))) return;
                steps.Add(new PlayerLoopSystem { type = typeof(RenderMemoryTrim), updateDelegate = Step });
                loop.subSystemList[i].subSystemList = steps.ToArray();
                PlayerLoop.SetPlayerLoop(loop);
                return;
            }
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == GameFlow.FirstLevelScene) Begin(scene);
        }

        // 버릴 차례를 기다리는 것 (게임 루프의 Update 단계에서 프레임마다 Step 이 앞에서부터 BytesPerFrame 만큼 버린다)
        const long BytesPerFrame = 64L << 20;
        static readonly List<Mesh> pendingMeshes = new List<Mesh>();
        static readonly List<Texture2D> pendingTextures = new List<Texture2D>();
        static int nextMesh, nextTexture, meshCount, textureCount, frames, kept;
        static long meshBytes, textureBytes;
        static string sceneName;

        /// <summary>장면의 렌더러가 쓰는 읽기 가능 메시·텍스처를 모아, 다음 프레임부터 조금씩 CPU 사본을 버린다. 끝나면 로그에 버린 양을 남긴다</summary>
        public static void Begin(Scene scene)
        {
            // 에디터에서는 하지 않는다: 에셋의 사본이 읽기 불가로 바뀐 채 저장될 수 있다 (12-22 시험 복사본에서 텍스처 287장이 그렇게 저장됨)
            if (Application.isEditor) { Debug.LogWarning("[RenderMemoryTrim] 에디터에서는 하지 않는다"); return; }
            var meshes = new HashSet<Mesh>();
            var textures = new HashSet<Texture2D>();
            kept += Collect(scene, meshes, textures);
            sceneName = scene.name;
            pendingMeshes.AddRange(meshes); pendingTextures.AddRange(textures);
            AddToPlayerLoop();
        }

        static void Step()
        {
            if (nextMesh >= pendingMeshes.Count && nextTexture >= pendingTextures.Count) return;
            frames++;
            long budget = BytesPerFrame;
            while (budget > 0 && nextMesh < pendingMeshes.Count)
            {
                var m = pendingMeshes[nextMesh++];
                if (!m || !m.isReadable) continue;   // 장면이 닫혀 없어졌거나 이미 버린 것
                long bytes = MeshBytes(m);
                m.UploadMeshData(true);
                meshBytes += bytes; meshCount++; budget -= bytes;
            }
            while (budget > 0 && nextMesh >= pendingMeshes.Count && nextTexture < pendingTextures.Count)
            {
                var t = pendingTextures[nextTexture++];
                if (!t || !t.isReadable) continue;
                long bytes = t.GetRawTextureData<byte>().Length;
                t.Apply(false, true);
                textureBytes += bytes; textureCount++; budget -= bytes;
            }
            if (nextMesh < pendingMeshes.Count || nextTexture < pendingTextures.Count) return;
            Debug.Log($"[RenderMemoryTrim] {sceneName}: 메시 {meshCount}개(약 {meshBytes / 1048576} MB), 텍스처 {textureCount}장(약 {textureBytes / 1048576} MB)의 CPU 사본을 {frames}프레임에 나눠 버렸다 (남겨 둔 메시 {kept}개)");
            pendingMeshes.Clear(); pendingTextures.Clear();
            nextMesh = nextTexture = meshCount = textureCount = frames = kept = 0; meshBytes = textureBytes = 0;
        }

        /// <summary>버릴 메시·텍스처를 모으고, 남겨 둔 메시 개수를 돌려준다</summary>
        static int Collect(Scene scene, HashSet<Mesh> meshes, HashSet<Texture2D> textures)
        {
            var keep = new HashSet<Mesh>();
            var particleMeshes = new Mesh[8];
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var c in root.GetComponentsInChildren<MeshCollider>(true)) if (c.sharedMesh) keep.Add(c.sharedMesh);
                foreach (var s in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (s.sharedMesh) keep.Add(s.sharedMesh);
                foreach (var p in root.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var shape = p.shape;
                    if (shape.mesh) keep.Add(shape.mesh);
                    if (shape.meshRenderer && shape.meshRenderer.TryGetComponent(out MeshFilter shapeFilter) && shapeFilter.sharedMesh) keep.Add(shapeFilter.sharedMesh);
                    if (shape.skinnedMeshRenderer && shape.skinnedMeshRenderer.sharedMesh) keep.Add(shape.skinnedMeshRenderer.sharedMesh);
                    if (p.TryGetComponent(out ParticleSystemRenderer particleRenderer))
                        for (int i = 0, n = particleRenderer.GetMeshes(particleMeshes); i < n; i++) if (particleMeshes[i]) keep.Add(particleMeshes[i]);
                }
                foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    var m = f.sharedMesh;
                    if (m && m.isReadable && !f.GetComponent<TMPro.TMP_Text>()) meshes.Add(m);
                }
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (var mat in r.sharedMaterials)
                    {
                        if (!mat || !mat.shader || mat.shader.name.StartsWith("TextMeshPro")) continue;
                        foreach (int id in TextureSlots)
                            if (mat.HasTexture(id) && mat.GetTexture(id) is Texture2D t && t.isReadable) textures.Add(t);
                    }
            }

            meshes.ExceptWith(keep);
            return keep.Count;
        }

        static long MeshBytes(Mesh m)
        {
            long bytes = 0;
            for (int s = 0; s < m.vertexBufferCount; s++) bytes += (long)m.GetVertexBufferStride(s) * m.vertexCount;
            for (int s = 0; s < m.subMeshCount; s++) bytes += (long)m.GetIndexCount(s) * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt32 ? 4 : 2);
            return bytes;
        }
    }
}
