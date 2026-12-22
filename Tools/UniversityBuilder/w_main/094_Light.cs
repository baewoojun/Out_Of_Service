using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using HN = Hanul;

// 빛 굽기, 메시 줄이기, 용량 재기
namespace HanulBuild
{
    public static partial class Uni
    {
        static Scene MapOpen() { var sc = SceneManager.GetActiveScene(); if (sc.path != MapScene) sc = EditorSceneManager.OpenScene(MapScene, OpenSceneMode.Single); return sc; }
        // 굽기를 시작만 하고 돌아온다 (오래 걸리므로). 끝났는지는 MapBakeState 로 본다
        public static string MapBakeStart(float res, int size, int direct, int indirect, int bounces)
        {
            if (EditorApplication.isPlaying) return "플레이 중에는 못 함"; if (Lightmapping.isRunning) return "이미 굽는 중"; var sc = MapOpen();
            if (!GameObject.Find("Moon (baked)")) { var mr = GameObject.Find("U_Map"); Shot.Moon(mr ? mr.transform : null); }
            Shot.Air(); var s = Shot.Bakery(res, size, direct, indirect, bounces, Shot.Mapper); Lightmapping.SetLightingSettingsForScene(sc, s); Lightmapping.Clear(); EditorSceneManager.SaveScene(sc);
            bakeT0 = EditorApplication.timeSinceStartup; bool ok = Lightmapping.BakeAsync(); return $"굽기 시작 {(ok ? "됨" : "실패")}: {res} 텍셀/m, 최대 {size}px, 직접 {direct} 간접 {indirect} 튕김 {bounces}, {s.lightmapper}";
        }
        static double bakeT0;
        public static string MapBakeState()
        {
            long b = 0; int n = LightmapSettings.lightmaps.Length; foreach (var m in LightmapSettings.lightmaps) if (m.lightmapColor) { var p = AssetDatabase.GetAssetPath(m.lightmapColor); if (File.Exists(p)) b += new FileInfo(p).Length; }
            string mem = $"{UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1e9:0.0}GB";
            if (Lightmapping.isRunning) return $"굽는 중 {Lightmapping.buildProgress * 100:0}% ({(EditorApplication.timeSinceStartup - bakeT0) / 60:0.0}분), 메모리 {mem}";
            return $"굽기 끝: 빛 지도 {n} 장 {(n > 0 && LightmapSettings.lightmaps[0].lightmapColor ? LightmapSettings.lightmaps[0].lightmapColor.width : 0)}px {b / 1e6:0.0}MB, 빛 탐지점 {(LightmapSettings.lightProbes ? LightmapSettings.lightProbes.count : 0)}, ({(EditorApplication.timeSinceStartup - bakeT0) / 60:0.0}분 전에 시작), 메모리 {mem}";
        }
        public static string MapSave() { var sc = SceneManager.GetActiveScene(); AssetDatabase.SaveAssets(); bool ok = EditorSceneManager.SaveScene(sc); return $"저장 {(ok ? "됨" : "실패")} {sc.path} {new FileInfo(sc.path).Length / 1e6:0.0}MB"; }

        // ── 메시 줄이기: 똑같은 꼭짓점을 합치고, 작은 자료형으로 바꾼다 (빛을 구운 뒤에만) ──
        public static string MapTight()
        {
            if (Lightmapping.isRunning) return "굽는 중에는 못 함"; string dir = MapDir + "/Meshes"; int n = 0; long a = 0, b = 0, v0 = 0, v1 = 0;
            foreach (var f in Directory.GetFiles(dir, "*.asset")) { var p = f.Replace('\\', '/'); a += new FileInfo(f).Length; foreach (var m in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>()) { if (m.GetVertexAttributeFormat(VertexAttribute.Normal) == VertexAttributeFormat.SNorm8) continue; v0 += m.vertexCount; Tight(m); v1 += m.vertexCount; EditorUtility.SetDirty(m); n++; } }
            AssetDatabase.SaveAssets(); foreach (var f in Directory.GetFiles(dir, "*.asset")) b += new FileInfo(f).Length; return $"메시 {n} 개 줄임: 꼭짓점 {v0:N0} → {v1:N0}, {a / 1e6:0.0}MB → {b / 1e6:0.0}MB";
        }
        static sbyte S8(float f) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(f, -1, 1) * 127); static ushort U16(float f) => (ushort)Mathf.RoundToInt(Mathf.Clamp01(f) * 65535);
        static void Tight(Mesh m)
        {
            var v = m.vertices; var nr = m.normals; var tg = m.tangents; var u = m.uv; var w = m.uv2; int N = v.Length; if (N == 0) return; bool lm = w != null && w.Length == N; bool hasT = tg != null && tg.Length == N, hasU = u != null && u.Length == N;
            var bd = m.bounds; int subs = m.subMeshCount; var tris = new int[subs][]; for (int i = 0; i < subs; i++) tris[i] = m.GetTriangles(i);
            // 꼭짓점 합치기: 자리·겉무늬 자리는 비트까지 같고, 법선·접선은 저장할 값(8비트)이 같을 때
            var map = new Dictionary<(Vector3, int, int, Vector2, int), int>(N); var re = new int[N]; var keep = new List<int>(N);
            for (int i = 0; i < N; i++)
            {
                int nk = (byte)S8(nr[i].x) | (byte)S8(nr[i].y) << 8 | (byte)S8(nr[i].z) << 16; int tk = hasT ? (byte)S8(tg[i].x) | (byte)S8(tg[i].y) << 8 | (byte)S8(tg[i].z) << 16 | (tg[i].w < 0 ? 1 << 24 : 0) : 0; int wk = lm ? U16(w[i].x) | U16(w[i].y) << 16 : 0;
                var key = (v[i], nk, tk, hasU ? u[i] : default, wk); if (!map.TryGetValue(key, out int j)) { j = keep.Count; keep.Add(i); map[key] = j; } re[i] = j;
            }
            int K = keep.Count; float umax = 0; if (hasU) foreach (int i in keep) umax = Mathf.Max(umax, Mathf.Abs(u[i].x), Mathf.Abs(u[i].y)); bool halfUv = umax <= 2f;
            var at = new List<VertexAttributeDescriptor> { new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4), new(VertexAttribute.TexCoord0, halfUv ? VertexAttributeFormat.Float16 : VertexAttributeFormat.Float32, 2) }; if (lm) at.Add(new(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm16, 2));
            int stride = 12 + 4 + 4 + (halfUv ? 4 : 8) + (lm ? 4 : 0); var buf = new NativeArray<byte>(K * stride, Allocator.Temp);
            for (int k2 = 0; k2 < K; k2++)
            {
                int i = keep[k2], o = k2 * stride; buf.ReinterpretStore(o, v[i]); o += 12;
                buf[o] = (byte)S8(nr[i].x); buf[o + 1] = (byte)S8(nr[i].y); buf[o + 2] = (byte)S8(nr[i].z); buf[o + 3] = 0; o += 4;
                if (hasT) { buf[o] = (byte)S8(tg[i].x); buf[o + 1] = (byte)S8(tg[i].y); buf[o + 2] = (byte)S8(tg[i].z); buf[o + 3] = (byte)(sbyte)(tg[i].w < 0 ? -127 : 127); } else { buf[o] = 127; buf[o + 1] = 0; buf[o + 2] = 0; buf[o + 3] = 127; } o += 4;
                var uv = hasU ? u[i] : default; if (halfUv) { buf.ReinterpretStore(o, Mathf.FloatToHalf(uv.x)); buf.ReinterpretStore(o + 2, Mathf.FloatToHalf(uv.y)); o += 4; } else { buf.ReinterpretStore(o, uv); o += 8; }
                if (lm) { buf.ReinterpretStore(o, U16(w[i].x)); buf.ReinterpretStore(o + 2, U16(w[i].y)); }
            }
            m.Clear(false); m.SetVertexBufferParams(K, at.ToArray()); m.SetVertexBufferData(buf, 0, 0, K * stride); buf.Dispose();
            m.indexFormat = K > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16; m.subMeshCount = subs; for (int s = 0; s < subs; s++) { var t = tris[s]; for (int i = 0; i < t.Length; i++) t[i] = re[t[i]]; m.SetTriangles(t, s, false); }
            m.bounds = bd; m.UploadMeshData(false);
        }

        // ── 폴더 용량 ──
        public static string MapStats()
        {
            var o = new List<string>(); long all = 0; foreach (var d in Directory.GetDirectories(MapDir).Concat(new[] { MapDir }))
            {
                long s = 0; int n = 0; foreach (var f in Directory.GetFiles(d, "*", d == MapDir ? SearchOption.TopDirectoryOnly : SearchOption.AllDirectories)) { if (f.EndsWith(".meta")) continue; s += new FileInfo(f).Length; n++; }
                all += s; o.Add($"{(d == MapDir ? "(맨 위: 장면 등)" : Path.GetFileName(d))}: {n} 개 {s / 1e6:0.0}MB");
            }
            o.Add($"모두 {all / 1e6:0.0}MB"); return string.Join("\n", o);
        }

        // ── 길찾기 바닥 (괴물용): 부딪힘 상자로 만든다. 문짝은 뺀다 ──
        public static string MapNav() { MapOpen(); return Hanul.EditorTools.UniTools.BakeNav(); }
    }
}
