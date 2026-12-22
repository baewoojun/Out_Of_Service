using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// 조립: 메시를 작게 담아 저장하고, 방을 층 밑에 놓는다
namespace HanulBuild
{
    // 메시 보관함. 내용이 같은 메시는 한 번만 저장한다
    public static class Packs
    {
        public static string Dir = null; static readonly Dictionary<string, Hanul.UniMeshPack> packs = new(); static readonly Dictionary<string, Mesh> byHash = new(); public static int saved, reused; public static long bytes; public static string Cur = "Misc";
        [StructLayout(LayoutKind.Sequential)] struct Va { public Vector3 p; public short nx, ny, nz, nw; public sbyte tx, ty, tz, tw; public Vector2 u; }
        [StructLayout(LayoutKind.Sequential)] struct Vb { public Vector3 p; public short nx, ny, nz, nw; public sbyte tx, ty, tz, tw; public Vector2 u; public ushort lx, ly; }
        static short S16(float f) => (short)Mathf.RoundToInt(Mathf.Clamp(f, -1, 1) * 32767); static sbyte S8(float f) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(f, -1, 1) * 127); static ushort U16(float f) => (ushort)Mathf.RoundToInt(Mathf.Clamp01(f) * 65535);
        public static void Open(string dir, bool clean)
        {
            Dir = dir; packs.Clear(); byHash.Clear(); saved = reused = 0; bytes = 0; Directory.CreateDirectory(dir); if (clean) foreach (var f in Directory.GetFiles(dir, "*.asset")) AssetDatabase.DeleteAsset(f.Replace('\\', '/'));
            else foreach (var f in Directory.GetFiles(dir, "*.asset")) { var p = f.Replace('\\', '/'); var pk = AssetDatabase.LoadAssetAtPath<Hanul.UniMeshPack>(p); if (!pk) continue; packs[Path.GetFileNameWithoutExtension(p)] = pk; foreach (var m in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>()) { int i = m.name.LastIndexOf('#'); if (i > 0) byHash[m.name[(i + 1)..]] = m; } }
        }
        public static Mesh Save(Mesh src, string name)
        {
            bool prop = name[0] == '@'; if (prop) name = name[1..]; var m = Compact(src, out var h, out int size, Float); if (Lod && prop && Tris(m) > 700 && Enumerable.Range(0, m.subMeshCount).All(i => m.GetIndexCount(i) > 0)) { try { MeshLodUtility.GenerateMeshLods(m, 4); } catch (Exception e) { Debug.LogWarning("LOD " + name + " " + e.Message); } } UnityEngine.Object.DestroyImmediate(src); string hs = h.ToString()[..12]; if (byHash.TryGetValue(hs, out var old) && old) { reused++; UnityEngine.Object.DestroyImmediate(m); return old; }
            m.name = name + "#" + hs; byHash[hs] = m; saved++; bytes += size; if (Dir == null) return m; string pk = prop ? "Props" + (Convert.ToInt32(hs.Substring(0, 1), 16) / 4) : Cur; /* 소품 묶음은 넷으로 나눈다: 한 파일이 깃허브 한도 100MB 에 가까워지지 않게 */ if (!packs.TryGetValue(pk, out var a) || !a) { a = ScriptableObject.CreateInstance<Hanul.UniMeshPack>(); a.name = pk; AssetDatabase.CreateAsset(a, Dir + "/" + pk + ".asset"); packs[pk] = a; }
            AssetDatabase.AddObjectToAsset(m, a); EditorUtility.SetDirty(a); return m;
        }
        public static bool Lod = false;   // 방 시험 때는 끈다. LOD 는 마지막 조립 때 검사한 메시에만 만든다(이상한 메시에서 에디터가 죽는다)
        public static bool Float = true;   // 빛을 구울 때는 일반(32비트) 형식이어야 한다. 굽고 나서 Shrink 로 줄인다
        // 저장된 메시를 같은 파일 안에서 작은 형식으로 바꾼다 (참조는 그대로)
        public static string Shrink(string dir)
        {
            int n = 0; long a = 0, b = 0; foreach (var f in Directory.GetFiles(dir, "*.asset")) { var p = f.Replace('\\', '/'); a += new FileInfo(f).Length; foreach (var m in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>()) { if (m.GetVertexAttributeFormat(VertexAttribute.Normal) != VertexAttributeFormat.Float32) continue; Repack(m); EditorUtility.SetDirty(m); n++; } }
            AssetDatabase.SaveAssets(); foreach (var f in Directory.GetFiles(dir, "*.asset")) b += new FileInfo(f).Length; return $"메시 {n} 개 줄임: {a / 1e6:0.0}MB → {b / 1e6:0.0}MB";
        }
        static void Repack(Mesh m)
        {
            var v = m.vertices; var n = m.normals; var t = m.tangents; var u = m.uv; var w = m.uv2; bool lm = w != null && w.Length == v.Length && v.Length > 0; var sub = Enumerable.Range(0, m.subMeshCount).Select(i => m.GetSubMesh(i)).ToArray(); var bd = m.bounds; Fill(m, v, n, t, u, w, lm, out _); m.subMeshCount = sub.Length; for (int i = 0; i < sub.Length; i++) m.SetSubMesh(i, sub[i], MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontResetBoneBounds); m.bounds = bd;
        }
        public static long Tris(Mesh m) { long n = 0; for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i) / 3; return n; }
        static List<VertexAttributeDescriptor> Layout(bool lm) { var at = new List<VertexAttributeDescriptor> { new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4), new(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2) }; if (lm) at.Add(new(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm16, 2)); return at; }
        // 꼭짓점 하나를 56바이트에서 32(빛 지도용은 36)바이트로 줄인다
        static void Fill(Mesh o, Vector3[] v, Vector3[] n, Vector4[] t, Vector2[] u, Vector2[] w, bool lm, out Hash128 h)
        {
            h = new Hash128(); o.SetVertexBufferParams(v.Length, Layout(lm).ToArray());
            if (lm) { var a = new NativeArray<Vb>(v.Length, Allocator.Temp); for (int i = 0; i < v.Length; i++) a[i] = new Vb { p = v[i], nx = S16(n[i].x), ny = S16(n[i].y), nz = S16(n[i].z), tx = S8(t[i].x), ty = S8(t[i].y), tz = S8(t[i].z), tw = (sbyte)(t[i].w < 0 ? -127 : 127), u = u[i], lx = U16(w[i].x), ly = U16(w[i].y) }; o.SetVertexBufferData(a, 0, 0, v.Length); h.Append(a); a.Dispose(); }
            else { var a = new NativeArray<Va>(v.Length, Allocator.Temp); for (int i = 0; i < v.Length; i++) a[i] = new Va { p = v[i], nx = S16(n[i].x), ny = S16(n[i].y), nz = S16(n[i].z), tx = S8(t[i].x), ty = S8(t[i].y), tz = S8(t[i].z), tw = (sbyte)(t[i].w < 0 ? -127 : 127), u = u[i] }; o.SetVertexBufferData(a, 0, 0, v.Length); h.Append(a); a.Dispose(); }
        }
        static Mesh Compact(Mesh s, out Hash128 h, out int size, bool flt)
        {
            var v = s.vertices; var n = s.normals; var t = s.tangents; var u = s.uv; var w = s.uv2; bool lm = w != null && w.Length == v.Length; var o = new Mesh { name = s.name }; Fill(o, v, n, t, u, w, lm, out h); if (flt) { o.Clear(false); o.vertices = v; o.normals = n; o.tangents = t; o.uv = u; if (lm) o.uv2 = w; }
            o.indexFormat = v.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16; o.subMeshCount = s.subMeshCount; int idx = 0; for (int i = 0; i < s.subMeshCount; i++) { var tr = s.GetTriangles(i); idx += tr.Length; h.Append(tr); o.SetTriangles(tr, i, false); } o.RecalculateBounds(); size = v.Length * (lm ? 36 : 32) + idx * (v.Length > 65000 ? 4 : 2); return o;
        }
    }
    public static partial class Uni
    {
        // ── 방마다 내용 ── Kind_종류(Room) 와 Style_종류(Room) 이라는 이름의 함수를 찾아 쓴다
        static MethodInfo Find(string n) => typeof(Uni).GetMethod(n, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        static Style StyleOf(Room r) => Find("Style_" + r.kind)?.Invoke(null, new object[] { r }) as Style ?? DefaultStyle(r);
        static Style DefaultStyle(Room r) => new() { win = NightOf(r), winB = r.fl > 0 };
        // 달은 남쪽에 있다. 남쪽 창이 밝고 북쪽 창은 어둡다
        static string NightOf(Room r) => r.Back ? "night" : "nightN";
        public class Mark { public string type, text; public Vector3 p, exit; public float yaw, h; public GameObject go; public Transform root; }
        public static List<Mark> marks = new(); static Transform curRoot; static Room cur;
        public static long sumTris; public static int sumInst;

        // ── 게임 자리 표시 (방 좌표). 실제 부품은 마지막에 붙인다
        // 숨는 곳: p = 발 자리, yaw = 보는 쪽, exit = 나올 자리. h = 안 높이(1.2 면 웅크림, 2 면 서서)
        static void Hide(string name, Vector3 p, float yaw, Vector3 exit, float h = 1.2f) => AddMark("hide", name, p, yaw, exit, h);
        static void Battery(Vector3 p, float yaw = 0) => AddMark("battery", "", p, yaw, p, 0);
        static void Note(Vector3 p, string text, float yaw = 0) => AddMark("note", text, p, yaw, p, 0);
        static void Fuse(Vector3 p, float yaw = 0) => AddMark("fuse", "", p, yaw, p, 0);
        static void AddMark(string type, string text, Vector3 p, float yaw, Vector3 exit, float h) { var f = k.M.rotation * (Quaternion.Euler(0, yaw, 0) * Vector3.forward); marks.Add(new Mark { type = type, text = text, p = k.M.MultiplyPoint3x4(p), yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, exit = k.M.MultiplyPoint3x4(exit), h = h, root = curRoot }); }
        static void TagDoor(GameObject g) => marks.Add(new Mark { type = "door", go = g, root = curRoot });
        static void TagFrame(GameObject g) => marks.Add(new Mark { type = "frame", go = g, root = curRoot });
        static void TagLocked(GameObject g) => marks.Add(new Mark { type = "locked", go = g, root = curRoot });

        // ── 공간 하나 짓기 ── body 안의 좌표는 root 기준. shared 가 있으면 같은 key 끼리 메시가 같아지도록 씨앗을 맞춘다
        static Transform Node(string name, Transform parent, Vector3 p, float yaw) { var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = p; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); return g.transform; }
        static void Part(string name, Transform root, int seed, bool merge, float lm, Action body)
        {
            k = new K2 { R = new System.Random(seed), Merge = merge }; lights.Clear(); curRoot = root; body(); var i = k.Build(name, root, Packs.Save, lm); sumTris += i.tris; sumInst += i.insts; if (i.go.transform.childCount == 0 && lights.Count == 0) { UnityEngine.Object.DestroyImmediate(i.go); return; }
            int q = 0; foreach (var l in MergeAreas(lights)) { var g = new GameObject("Lamp" + q++); g.transform.SetParent(i.go.transform, false); g.transform.localPosition = l.p; g.transform.localRotation = l.q; var c = g.AddComponent<Light>(); c.type = l.w > 0 ? LightType.Rectangle : l.spot > 0 ? LightType.Spot : LightType.Point; if (l.w > 0) c.areaSize = new Vector2(l.w, l.h); if (l.spot > 0) { c.spotAngle = l.spot; c.innerSpotAngle = l.spot * .5f; } c.color = l.c; c.intensity = l.i; c.range = l.range; c.shadows = LightShadows.Soft; if (l.w <= 0) c.shapeRadius = .06f; c.lightmapBakeType = LightmapBakeType.Baked; c.bounceIntensity = 1.2f; g.AddComponent<UniversalAdditionalLightData>(); }
        }
        // 같은 벽면에 나란한 창 빛은 하나로 합친다. 굽는 시간이 등의 수에 비례해서(거리로 걸러 주지 않는다) 창마다 하나씩 두면 건물 전체에서 400개가 넘는다.
        // 합친 등은 창들을 모두 덮는 네모이고, 밝기는 창 넓이의 합만큼만 나오게 낮춘다.
        public static bool MergeWin = true;
        static List<LightRec> MergeAreas(List<LightRec> src)
        {
            if (!MergeWin) return src; var o = new List<LightRec>(); var rects = new List<LightRec>(); foreach (var l in src) { if (l.w > 0) rects.Add(l); else o.Add(l); }
            var used = new bool[rects.Count];
            for (int a = 0; a < rects.Count; a++)
            {
                if (used[a]) continue; used[a] = true; var A = rects[a]; Vector3 f = A.q * Vector3.forward, r = A.q * Vector3.right, u = A.q * Vector3.up; float x0 = -A.w / 2, x1 = A.w / 2, y0 = -A.h / 2, y1 = A.h / 2, area = A.w * A.h; bool grew = true;
                while (grew)
                {
                    grew = false;
                    for (int b = 0; b < rects.Count; b++)
                    {
                        if (used[b]) continue; var B = rects[b]; if (Quaternion.Angle(A.q, B.q) > 1f || B.c != A.c || Mathf.Abs(B.i - A.i) > .001f) continue; var d = B.p - A.p; if (Mathf.Abs(Vector3.Dot(d, f)) > .08f) continue;
                        float bx = Vector3.Dot(d, r), by = Vector3.Dot(d, u); if (Mathf.Max(bx - B.w / 2 - x1, x0 - (bx + B.w / 2)) > 2.6f) continue; if (by - B.h / 2 > y1 + .6f || by + B.h / 2 < y0 - .6f) continue;
                        x0 = Mathf.Min(x0, bx - B.w / 2); x1 = Mathf.Max(x1, bx + B.w / 2); y0 = Mathf.Min(y0, by - B.h / 2); y1 = Mathf.Max(y1, by + B.h / 2); area += B.w * B.h; used[b] = true; grew = true;
                    }
                }
                float W = x1 - x0, H = y1 - y0; o.Add(new LightRec { p = A.p + r * ((x0 + x1) / 2) + u * ((y0 + y1) / 2), q = A.q, c = A.c, i = A.i * area / (W * H), range = A.range, w = W, h = H, tag = A.tag });
            }
            return o;
        }
        public static Transform BuildRoom(Room r, Transform floor)
        {
            cur = r; Packs.Cur = "F" + r.fl.ToString("00"); var root = Node(r.id + " " + r.name, floor, floor ? r.Origin - Vector3.up * FY[r.fl] : r.Origin, r.Yaw); var st = StyleOf(r); string key = ShellKey(r, st); Part("Shell", root, K2.Hash(key), true, st.lm, () => RoomShell(r, st));
            var f = Find("Kind_" + r.kind); Part("Inside", root, r.Seed, false, 1, () => { f?.Invoke(null, new object[] { r }); }); Part("Doors", root, r.Seed, false, 1, () => { foreach (var d in r.doors) { var q = V(r.ToLocal(d.at, 0, 0).x, 0, 0); FrameI(q, 0, d); Leaves(q, 0, d, TagDoor); } }); return root;
        }
        public static string KindList() => string.Join(" ", Rooms.Where(r => r.Open).Select(r => r.kind).Distinct().Select(q => q + (Find("Kind_" + q) == null ? "(없음)" : "")));
    }
}
