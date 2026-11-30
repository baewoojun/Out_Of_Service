#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OutOfService.EditorTools
{
    /// <summary>
    /// 절차적 모델 제작 도구: 메시 생성(회전체, 둥근 상자, 캡슐, 쿼드), 텍스처 그리기, 머티리얼, 에셋 저장.
    /// 진짜 3D 에셋이 들어오기 전까지 쓰는 "그럴듯한 로우폴리" 임시 모델용.
    /// </summary>
    public static class ProceduralKit
    {
        public const string Dir = "Assets/QA_TestScene/Models";
        public const string MeshDir = Dir + "/Meshes";
        public const string TexDir = Dir + "/Textures";
        public const string MatDir = Dir + "/Materials";
        public const string PrefabDir = Dir + "/Prefabs";

        public static void EnsureFolders()
        {
            Ensure("Assets", "QA_TestScene");
            Ensure("Assets/QA_TestScene", "Models");
            Ensure(Dir, "Meshes");
            Ensure(Dir, "Textures");
            Ensure(Dir, "Materials");
            Ensure(Dir, "Prefabs");
        }

        private static void Ensure(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        // ═════════════════════════ 메시 ═════════════════════════

        /// <summary>
        /// 회전체(선반 가공). profile 은 (반지름, 높이) 를 아래→위 순서로. Y 축 기준 회전.
        /// 같은 점을 두 번 넣으면 그 지점에서 각진 모서리가 된다.
        /// </summary>
        public static Mesh Lathe(string name, Vector2[] profile, int segments = 28)
        {
            int rows = profile.Length;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float[] cum = new float[rows];
            for (int i = 1; i < rows; i++) cum[i] = cum[i - 1] + Vector2.Distance(profile[i], profile[i - 1]);
            float total = Mathf.Max(cum[rows - 1], 0.0001f);

            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j <= segments; j++)
                {
                    float a = (float)j / segments * Mathf.PI * 2f;
                    float r = profile[i].x;
                    verts.Add(new Vector3(Mathf.Cos(a) * r, profile[i].y, Mathf.Sin(a) * r));
                    uvs.Add(new Vector2((float)j / segments, cum[i] / total));
                }
            }
            int w = segments + 1;
            for (int i = 0; i < rows - 1; i++)
            {
                for (int j = 0; j < segments; j++)
                {
                    int a = i * w + j, b = a + w;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                }
            }
            return Finish(name, verts, uvs, tris);
        }

        /// <summary>둥근 상자 / 타원체 (초타원체). e 가 작을수록 각진 상자, 1 이면 타원체.</summary>
        public static Mesh RoundedBox(string name, Vector3 size, float eVertical = 0.25f, float eHorizontal = 0.25f, int segments = 24, int rings = 16)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= rings; i++)
            {
                float v = -Mathf.PI / 2f + Mathf.PI * i / rings;
                for (int j = 0; j <= segments; j++)
                {
                    float u = -Mathf.PI + 2f * Mathf.PI * j / segments;
                    float cv = SPow(Mathf.Cos(v), eVertical);
                    float x = size.x * 0.5f * cv * SPow(Mathf.Cos(u), eHorizontal);
                    float y = size.y * 0.5f * SPow(Mathf.Sin(v), eVertical);
                    float z = size.z * 0.5f * cv * SPow(Mathf.Sin(u), eHorizontal);
                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2((float)j / segments, (float)i / rings));
                }
            }
            int w = segments + 1;
            for (int i = 0; i < rings; i++)
            {
                for (int j = 0; j < segments; j++)
                {
                    int a = i * w + j, b = a + w;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                }
            }
            return Finish(name, verts, uvs, tris);
        }

        private static float SPow(float x, float e)
        {
            return Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), e);
        }

        /// <summary>Y 축 방향 캡슐 (전체 높이 height, 반지름 radius). 아래 끝이 y=0.</summary>
        public static Mesh Capsule(string name, float radius, float height, int segments = 16)
        {
            var pts = new List<Vector2>();
            int cap = 6;
            float body = Mathf.Max(0f, height - 2f * radius);
            for (int i = 0; i <= cap; i++)
            {
                float a = -Mathf.PI / 2f + (Mathf.PI / 2f) * i / cap;
                pts.Add(new Vector2(Mathf.Cos(a) * radius, radius + Mathf.Sin(a) * radius));
            }
            for (int i = 0; i <= cap; i++)
            {
                float a = (Mathf.PI / 2f) * i / cap;
                pts.Add(new Vector2(Mathf.Cos(a) * radius, radius + body + Mathf.Sin(a) * radius));
            }
            return Lathe(name, pts.ToArray(), segments);
        }

        /// <summary>끝으로 갈수록 가늘어지는 캡슐 (손가락 마디). 아래 구 반지름 r0, 위 구 반지름 r1, 두 구 중심 거리 len.</summary>
        public static Mesh TaperCapsule(string name, float r0, float r1, float len, int segments = 14)
        {
            var pts = new List<Vector2>();
            int cap = 6;
            for (int i = 0; i <= cap; i++)
            {
                float a = -Mathf.PI / 2f + (Mathf.PI / 2f) * i / cap;
                pts.Add(new Vector2(Mathf.Cos(a) * r0, r0 + Mathf.Sin(a) * r0));
            }
            for (int i = 0; i <= cap; i++)
            {
                float a = (Mathf.PI / 2f) * i / cap;
                pts.Add(new Vector2(Mathf.Cos(a) * r1, r0 + len + Mathf.Sin(a) * r1));
            }
            return Lathe(name, pts.ToArray(), segments);
        }

        /// <summary>도넛 (R = 중심 반지름, r = 관 반지름). XZ 평면에 누움.</summary>
        public static Mesh Torus(string name, float R, float r, int segments = 28, int sides = 12)
        {
            var pts = new Vector2[sides + 1];
            for (int i = 0; i <= sides; i++)
            {
                float b = -Mathf.PI + 2f * Mathf.PI * i / sides;
                pts[i] = new Vector2(R + r * Mathf.Cos(b), r * Mathf.Sin(b));
            }
            return Lathe(name, pts, segments);
        }

        /// <summary>
        /// 상자 (중심 원점). UV 를 미터 단위로 줘서 크기가 달라도 텍스처가 늘어나지 않는다.
        /// 세로 면은 v = 높이(Y) 방향이라 벽 텍스처가 똑바로 선다.
        /// </summary>
        public static Mesh BoxMeters(Vector3 size)
        {
            string name = "Box_" + Mathf.RoundToInt(size.x * 1000f) + "x" + Mathf.RoundToInt(size.y * 1000f) + "x" + Mathf.RoundToInt(size.z * 1000f);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            Vector3 h = size * 0.5f;
            // (법선, u축, v축) — Cross(u, v) = -법선 이면 (0,1,2)(0,2,3) 순서가 바깥을 향함
            Vector3[,] faces =
            {
                { Vector3.right, Vector3.forward, Vector3.up },
                { Vector3.left, Vector3.up, Vector3.forward },
                { Vector3.up, Vector3.right, Vector3.forward },
                { Vector3.down, Vector3.forward, Vector3.right },
                { Vector3.forward, Vector3.up, Vector3.right },
                { Vector3.back, Vector3.right, Vector3.up },
            };
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = faces[f, 0], u = faces[f, 1], v = faces[f, 2];
                Vector3 c = Vector3.Scale(n, h);
                Vector3 du = Vector3.Scale(u, h), dv = Vector3.Scale(v, h);
                int s = verts.Count;
                verts.Add(c - du - dv); verts.Add(c - du + dv); verts.Add(c + du + dv); verts.Add(c + du - dv);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = verts[s + i] + h; // 0 ~ size
                    Vector2 uv;
                    if (n.x != 0f) uv = new Vector2(p.z, p.y);
                    else if (n.z != 0f) uv = new Vector2(p.x, p.y);
                    else uv = new Vector2(p.x, p.z);
                    uvs.Add(uv);
                }
                tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
                tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
            }
            // 면마다 정점이 따로라 각진 모서리 그대로
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/" + name + ".asset");
            if (existing != null) return existing;
            return Finish(name, verts, uvs, tris);
        }

        /// <summary>+Y 를 향하는 평면 사각형 (XZ 크기). UV: u = +X, v = +Z.</summary>
        public static Mesh Quad(string name, float sizeX, float sizeZ)
        {
            float hx = sizeX * 0.5f, hz = sizeZ * 0.5f;
            var verts = new List<Vector3> { new Vector3(-hx, 0, -hz), new Vector3(-hx, 0, hz), new Vector3(hx, 0, hz), new Vector3(hx, 0, -hz) };
            var uvs = new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            var tris = new List<int> { 0, 1, 2, 0, 2, 3 };
            return Finish(name, verts, uvs, tris);
        }

        /// <summary>볼록 다각형을 Z 방향으로 두께를 줘서 세운 판 (삼각김밥, 열쇠 몸통 등). poly 는 XY 반시계.</summary>
        public static Mesh Extrude(string name, Vector2[] poly, float depth)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float d = depth * 0.5f;
            Vector2 min = poly[0], max = poly[0];
            foreach (var p in poly) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            Vector2 span = max - min;

            // 앞면 (z = -d, -Z 를 향함)
            int f0 = verts.Count;
            foreach (var p in poly) { verts.Add(new Vector3(p.x, p.y, -d)); uvs.Add(new Vector2((p.x - min.x) / span.x, (p.y - min.y) / span.y)); }
            for (int i = 1; i < poly.Length - 1; i++) { tris.Add(f0); tris.Add(f0 + i + 1); tris.Add(f0 + i); }
            // 뒷면 (z = +d)
            int b0 = verts.Count;
            foreach (var p in poly) { verts.Add(new Vector3(p.x, p.y, d)); uvs.Add(new Vector2(1f - (p.x - min.x) / span.x, (p.y - min.y) / span.y)); }
            for (int i = 1; i < poly.Length - 1; i++) { tris.Add(b0); tris.Add(b0 + i); tris.Add(b0 + i + 1); }
            // 옆면
            float per = 0f;
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 p = poly[i], q = poly[(i + 1) % poly.Length];
                float len = Vector2.Distance(p, q);
                int s = verts.Count;
                verts.Add(new Vector3(p.x, p.y, -d)); verts.Add(new Vector3(q.x, q.y, -d));
                verts.Add(new Vector3(p.x, p.y, d)); verts.Add(new Vector3(q.x, q.y, d));
                // 옆면도 높이(y) 기준 v → 앞면 텍스처의 가로 띠(김 띠 등)가 옆까지 이어짐
                float vp = (p.y - min.y) / span.y, vq = (q.y - min.y) / span.y;
                uvs.Add(new Vector2(per, vp)); uvs.Add(new Vector2(per + len, vq)); uvs.Add(new Vector2(per, vp)); uvs.Add(new Vector2(per + len, vq));
                tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
                tris.Add(s + 1); tris.Add(s + 3); tris.Add(s + 2);
                per += len;
            }
            return Finish(name, verts, uvs, tris);
        }

        private static Mesh Finish(string name, List<Vector3> verts, List<Vector2> uvs, List<int> tris)
        {
            var m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return SaveMesh(m);
        }

        /// <summary>메시를 에셋으로 저장. 이미 있으면 내용만 교체해서 참조(GUID)를 유지.</summary>
        private static Mesh SaveMesh(Mesh m)
        {
            string path = MeshDir + "/" + m.name + ".asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(m, existing);
                Object.DestroyImmediate(m);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // ═════════════════════════ 텍스처 ═════════════════════════

        public class Painter
        {
            public readonly int W, H;
            public readonly Color[] Px;
            private readonly System.Random _rng;

            public Painter(int w, int h, Color fill, int seed = 1)
            {
                W = w; H = h; Px = new Color[w * h];
                for (int i = 0; i < Px.Length; i++) Px[i] = fill;
                _rng = new System.Random(seed);
            }

            public void Set(int x, int y, Color c)
            {
                if (x < 0 || y < 0 || x >= W || y >= H) return;
                Px[y * W + x] = c.a >= 0.999f ? c : Color.Lerp(Px[y * W + x], new Color(c.r, c.g, c.b, 1f), c.a);
            }

            /// <summary>0~1 정규화 좌표로 사각형</summary>
            public Painter Rect(float x0, float y0, float x1, float y1, Color c)
            {
                for (int y = Mathf.FloorToInt(y0 * H); y < Mathf.CeilToInt(y1 * H); y++)
                    for (int x = Mathf.FloorToInt(x0 * W); x < Mathf.CeilToInt(x1 * W); x++) Set(x, y, c);
                return this;
            }

            /// <summary>가로 띠 (v 범위)</summary>
            public Painter Band(float v0, float v1, Color c) { return Rect(0f, v0, 1f, v1, c); }

            public Painter Ellipse(float cx, float cy, float rx, float ry, Color c)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dx = ((float)x / W - cx) / rx, dy = ((float)y / H - cy) / ry;
                        if (dx * dx + dy * dy <= 1f) Set(x, y, c);
                    }
                return this;
            }

            /// <summary>밝기 노이즈 (천·종이 질감)</summary>
            public Painter Noise(float amount)
            {
                for (int i = 0; i < Px.Length; i++)
                {
                    float n = ((float)_rng.NextDouble() - 0.5f) * 2f * amount;
                    Color c = Px[i];
                    Px[i] = new Color(Mathf.Clamp01(c.r + n), Mathf.Clamp01(c.g + n), Mathf.Clamp01(c.b + n), 1f);
                }
                return this;
            }

            /// <summary>부드러운 얼룩 (피부 톤 변화). Perlin 노이즈 두 겹.</summary>
            public Painter Blotch(float scale, float amount, Color tint)
            {
                float ox = (float)_rng.NextDouble() * 100f, oy = (float)_rng.NextDouble() * 100f;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float u = (float)x / W * scale, v = (float)y / H * scale;
                        float n = Mathf.PerlinNoise(ox + u, oy + v) * 0.7f + Mathf.PerlinNoise(ox + u * 3.1f, oy + v * 3.1f) * 0.3f;
                        Color c = Px[y * W + x];
                        Px[y * W + x] = Color.Lerp(c, tint, Mathf.Clamp01((n - 0.35f) * amount * 2f));
                    }
                return this;
            }

            /// <summary>사선 무늬 (데님 능직)</summary>
            public Painter Twill(int period, float amount)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                        if (((x + y) % period) < period / 2) Darken(x, y, amount);
                return this;
            }

            /// <summary>세로 줄 (손전등 손잡이 홈, 니트 골)</summary>
            public Painter Ribs(int period, float amount, bool vertical = true)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                        if (((vertical ? x : y) % period) < Mathf.Max(1, period / 3)) Darken(x, y, amount);
                return this;
            }

            /// <summary>물결 띠 (컵라면 디자인)</summary>
            public Painter Wave(float v, float amp, float thickness, int waves, Color c)
            {
                for (int x = 0; x < W; x++)
                {
                    float cy = v + amp * Mathf.Sin((float)x / W * Mathf.PI * 2f * waves);
                    for (int y = 0; y < H; y++)
                        if (Mathf.Abs((float)y / H - cy) < thickness * 0.5f) Set(x, y, c);
                }
                return this;
            }

            /// <summary>점 패턴 (스피커 그릴, 목장갑 미끄럼 방지)</summary>
            public Painter Dots(int spacing, int radius, Color c, float x0 = 0f, float y0 = 0f, float x1 = 1f, float y1 = 1f)
            {
                for (int y = Mathf.FloorToInt(y0 * H); y < y1 * H; y++)
                    for (int x = Mathf.FloorToInt(x0 * W); x < x1 * W; x++)
                    {
                        int dx = x % spacing - spacing / 2, dy = y % spacing - spacing / 2;
                        if (dx * dx + dy * dy <= radius * radius) Set(x, y, c);
                    }
                return this;
            }

            public void Darken(int x, int y, float amount)
            {
                Color c = Px[y * W + x];
                Px[y * W + x] = new Color(c.r * (1f - amount), c.g * (1f - amount), c.b * (1f - amount), 1f);
            }

            /// <summary>7세그먼트 숫자 문자열 (시계 "23:00"). 영역은 0~1 좌표.</summary>
            public Painter SevenSeg(string text, float x0, float y0, float x1, float y1, Color on)
            {
                int n = text.Length;
                float cw = (x1 - x0) / n;
                for (int i = 0; i < n; i++)
                {
                    float cx0 = x0 + cw * i + cw * 0.15f, cx1 = x0 + cw * (i + 1) - cw * 0.15f;
                    char ch = text[i];
                    if (ch == ':')
                    {
                        float mx = (cx0 + cx1) * 0.5f, t = cw * 0.12f;
                        Rect(mx - t, y0 + (y1 - y0) * 0.25f, mx + t, y0 + (y1 - y0) * 0.35f, on);
                        Rect(mx - t, y0 + (y1 - y0) * 0.65f, mx + t, y0 + (y1 - y0) * 0.75f, on);
                        continue;
                    }
                    int idx = ch - '0';
                    if (idx < 0 || idx > 9) continue;
                    // a b c d e f g
                    int[] map = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };
                    int bits = map[idx];
                    float th = (y1 - y0) * 0.1f, tw = (cx1 - cx0) * 0.18f;
                    float ym = (y0 + y1) * 0.5f;
                    if ((bits & 1) != 0) Rect(cx0, y1 - th, cx1, y1, on);          // a (위)
                    if ((bits & 2) != 0) Rect(cx1 - tw, ym, cx1, y1, on);          // b
                    if ((bits & 4) != 0) Rect(cx1 - tw, y0, cx1, ym, on);          // c
                    if ((bits & 8) != 0) Rect(cx0, y0, cx1, y0 + th, on);          // d (아래)
                    if ((bits & 16) != 0) Rect(cx0, y0, cx0 + tw, ym, on);         // e
                    if ((bits & 32) != 0) Rect(cx0, ym, cx0 + tw, y1, on);         // f
                    if ((bits & 64) != 0) Rect(cx0, ym - th * 0.5f, cx1, ym + th * 0.5f, on); // g
                }
                return this;
            }

            public Texture2D Save(string name)
            {
                string path = TexDir + "/" + name + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (existing != null)
                {
                    // 같은 에셋에 픽셀만 다시 써서 참조(GUID)와 GPU 데이터를 함께 갱신
                    existing.Reinitialize(W, H, TextureFormat.RGBA32, true);
                    existing.wrapMode = TextureWrapMode.Repeat;
                    existing.filterMode = FilterMode.Bilinear;
                    existing.SetPixels(Px);
                    existing.Apply(true);
                    EditorUtility.SetDirty(existing);
                    return existing;
                }
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
                tex.SetPixels(Px);
                tex.Apply(true);
                AssetDatabase.CreateAsset(tex, path);
                return tex;
            }
        }

        // ═════════════════════════ 머티리얼 ═════════════════════════

        /// <summary>URP Lit(없으면 Standard) 머티리얼. 매번 값을 갱신하므로 다시 만들면 색이 반영된다.</summary>
        public static Material Mat(string name, Color color, Texture2D tex = null, float smoothness = 0.3f, float metallic = 0f, Color? emission = null)
        {
            string path = MatDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader urp = Shader.Find("Universal Render Pipeline/Lit");
            Shader shader = (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null && urp != null) ? urp : Shader.Find("Standard");
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader) m.shader = shader;

            m.color = color;
            m.mainTexture = tex;
            SetF(m, "_Smoothness", smoothness);
            SetF(m, "_Glossiness", smoothness);
            SetF(m, "_Metallic", metallic);
            SetF(m, "_Cull", 0f); // 양면 렌더링 (얇은 부품·뒤집힌 면 대비)
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void SetF(Material m, string prop, float v)
        {
            if (m.HasProperty(prop)) m.SetFloat(prop, v);
        }

        // ═════════════════════════ 프리팹 조립 ═════════════════════════

        private static readonly Dictionary<string, Mesh> CapsuleCache = new Dictionary<string, Mesh>();

        public class Model
        {
            public readonly GameObject Root;
            public Model(string name) { Root = new GameObject(name); }

            public GameObject Part(string name, Mesh mesh, Material mat, Vector3 pos, Vector3 euler, Vector3? scale = null, Transform parent = null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent != null ? parent : Root.transform, false);
                go.transform.localPosition = pos;
                go.transform.localRotation = Quaternion.Euler(euler);
                go.transform.localScale = scale ?? Vector3.one;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                return go;
            }

            /// <summary>두 점 사이에 캡슐(손가락 마디, 팔다리 등). 크기별 메시를 따로 만들어 끝이 찌그러지지 않게.</summary>
            public GameObject Segment(string name, Material mat, Vector3 a, Vector3 b, float radius, Transform parent = null)
            {
                Vector3 dir = b - a;
                float len = dir.magnitude;
                float h = len + radius * 2f;
                string meshName = "Capsule_" + Mathf.RoundToInt(radius * 1000f) + "_" + Mathf.RoundToInt(h * 1000f);
                Mesh mesh;
                if (!CapsuleCache.TryGetValue(meshName, out mesh) || mesh == null)
                {
                    mesh = Capsule(meshName, radius, h, 14);
                    CapsuleCache[meshName] = mesh;
                }
                var go = Part(name, mesh, mat, a, Vector3.zero, null, parent);
                Vector3 n = len > 0.0001f ? dir / len : Vector3.up;
                go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, n);
                go.transform.localPosition = a - n * radius;
                return go;
            }

            /// <summary>두 점 사이 가늘어지는 마디 (a 쪽 반지름 r0, b 쪽 r1)</summary>
            public GameObject TaperSegment(string name, Material mat, Vector3 a, Vector3 b, float r0, float r1, Transform parent = null)
            {
                Vector3 dir = b - a;
                float len = dir.magnitude;
                string meshName = "Taper_" + Mathf.RoundToInt(r0 * 10000f) + "_" + Mathf.RoundToInt(r1 * 10000f) + "_" + Mathf.RoundToInt(len * 10000f);
                Mesh mesh;
                if (!CapsuleCache.TryGetValue(meshName, out mesh) || mesh == null)
                {
                    mesh = TaperCapsule(meshName, r0, r1, len, 16);
                    CapsuleCache[meshName] = mesh;
                }
                var go = Part(name, mesh, mat, a, Vector3.zero, null, parent);
                Vector3 n = len > 0.0001f ? dir / len : Vector3.up;
                go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, n);
                go.transform.localPosition = a - n * r0;
                return go;
            }

            public Transform Empty(string name, Vector3 pos, Vector3 euler, Transform parent = null)
            {
                var t = new GameObject(name).transform;
                t.SetParent(parent != null ? parent : Root.transform, false);
                t.localPosition = pos;
                t.localRotation = Quaternion.Euler(euler);
                return t;
            }

            public GameObject Save()
            {
                string path = PrefabDir + "/" + Root.name + ".prefab";
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(Root, path);
                Object.DestroyImmediate(Root);
                return prefab;
            }
        }
    }
}
#endif
