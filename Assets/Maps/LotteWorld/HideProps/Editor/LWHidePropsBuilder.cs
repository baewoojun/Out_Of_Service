// LWHidePropsBuilder.cs — 숨는 소품 2종(청소도구 캐비닛, 즉석사진 부스)을 코드로 만들어 프리팹으로 저장한다.
// 메뉴: Tools > LotteWorld > Gameplay > 숨는 소품 만들기 (캐비닛 · 사진 부스). 다시 눌러도 같은 파일에 덮어쓴다 (씬에 놓은 것은 그대로 갱신됨).
// 결과: Assets/Maps/LotteWorld/HideProps/ 아래 Textures · Materials · Meshes · Prefabs
//   - 재질: 맵 소품 텍스처(소품별로 구운 전용 그림)는 새 모델에 못 써서, 그 평균색으로 이어 붙는 낡은 재질(녹·얼룩·흘러내린 때)을 만든다.
//   - 프리팹: 충돌체 + 숨는 장소(HideSpot) + 문·커튼 동작(LWHideSpotVisual)까지 들어 있다. 씬에 놓기만 하면 된다.
// 원점 = 바닥 가운데, 앞 = -Z (프리팹의 파란 화살표 반대쪽이 앞).
#if UNITY_EDITOR
public static class LWHidePropsBuilder
{
    const string Dir = "Assets/Maps/LotteWorld/HideProps";

    [UnityEditor.MenuItem("Tools/LotteWorld/Gameplay/숨는 소품 만들기 (캐비닛 · 사진 부스)")]
    public static void Menu() { UnityEngine.Debug.Log(Build()); }

    static UnityEngine.Texture2D SaveTex(string name, UnityEngine.Color[] px, int size, bool normal)
    {
        string path = Dir + "/Textures/HideProp_" + name + ".png";
        var t = new UnityEngine.Texture2D(size, size, UnityEngine.TextureFormat.RGBA32, false, normal);
        t.SetPixels(px); t.Apply(false);
        System.IO.File.WriteAllBytes(path, UnityEngine.ImageConversion.EncodeToPNG(t));
        UnityEngine.Object.DestroyImmediate(t);
        UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
        var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
        imp.textureType = normal ? UnityEditor.TextureImporterType.NormalMap : UnityEditor.TextureImporterType.Default;
        imp.sRGBTexture = !normal; imp.wrapMode = UnityEngine.TextureWrapMode.Repeat; imp.anisoLevel = 8; imp.maxTextureSize = 512; imp.mipmapEnabled = true;
        imp.SaveAndReimport();
        return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(path);
    }

    static UnityEngine.Material LoadOrCreateMat(string name, UnityEngine.Shader shader)
    {
        string path = Dir + "/Materials/HideProp_" + name + ".mat";
        var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
        if (m == null) { m = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(m, path); }
        return m;
    }

    static UnityEngine.Mesh MeshAsset(string id)
    {
        string path = Dir + "/Meshes/" + id + ".asset";
        var mesh = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path);
        if (mesh == null) { mesh = new UnityEngine.Mesh { name = id }; UnityEditor.AssetDatabase.CreateAsset(mesh, path); }
        return mesh;
    }

    public static string Build()
    {
        foreach (var sub in new[] { "Textures", "Materials", "Meshes", "Prefabs" }) System.IO.Directory.CreateDirectory(Dir + "/" + sub);
        UnityEditor.AssetDatabase.Refresh();
        var V3 = new System.Func<float, float, float, UnityEngine.Vector3>((x, y, z) => new UnityEngine.Vector3(x, y, z));
        var made = new System.Collections.Generic.List<UnityEngine.Object>();
        var matCache = new System.Collections.Generic.Dictionary<string, UnityEngine.Material>();
        // ---- 재질: 맵 소품 텍스처는 소품별로 구운 전용 그림이라 새 모델에 못 쓴다. 같은 색감으로 이어 붙는(tileable) 낡은 재질을 직접 만든다.
        System.Func<int, int, int, float> Hs = (ix, iy, sd) => { unchecked { int n = ix * 374761393 + iy * 668265263 + sd * 1442695041; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xffff) / 65535f; } };
        System.Func<float, float, int, int, int, float> Vn = (x, y, px, py, sd) => {
          int x0 = UnityEngine.Mathf.FloorToInt(x), y0 = UnityEngine.Mathf.FloorToInt(y); float fx = x - x0, fy = y - y0; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
          int xa = ((x0 % px) + px) % px, xb = (xa + 1) % px, ya = ((y0 % py) + py) % py, yb = (ya + 1) % py;
          return UnityEngine.Mathf.Lerp(UnityEngine.Mathf.Lerp(Hs(xa, ya, sd), Hs(xb, ya, sd), fx), UnityEngine.Mathf.Lerp(Hs(xa, yb, sd), Hs(xb, yb, sd), fx), fy); };
        System.Func<float, float, int, int, int, float> Fbm = (u, v, per, oct, sd) => { float s = 0, a = 0.5f, tot = 0; int p = per; for (int o = 0; o < oct; o++) { s += a * Vn(u * p, v * p, p, p, sd + o * 17); tot += a; a *= 0.5f; p *= 2; } return s / tot; };
        System.Func<float, float, float, float> Ss = (a, b, x) => { float t = UnityEngine.Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); };
        // 맵 소품 텍스처의 평균색 (색감을 맞추려고)
        System.Func<string, UnityEngine.Color, UnityEngine.Color> Avg = (n, fallback) => {
          string path = "Assets/Maps/LotteWorld/Rides/Props/Textures/LW_Prop_" + n + "_BaseColor.png"; if (!System.IO.File.Exists(path)) return fallback;
          var t = new UnityEngine.Texture2D(2, 2); UnityEngine.ImageConversion.LoadImage(t, System.IO.File.ReadAllBytes(path)); var px = t.GetPixels32(); double r = 0, g = 0, b = 0; int cnt = 0;
          for (int i = 0; i < px.Length; i += 37) { var c = px[i]; if (c.r + c.g + c.b < 40) continue; r += UnityEngine.Mathf.GammaToLinearSpace(c.r / 255f); g += UnityEngine.Mathf.GammaToLinearSpace(c.g / 255f); b += UnityEngine.Mathf.GammaToLinearSpace(c.b / 255f); cnt++; }
          UnityEngine.Object.DestroyImmediate(t); if (cnt == 0) return fallback;
          return new UnityEngine.Color(UnityEngine.Mathf.LinearToGammaSpace((float)(r / cnt)), UnityEngine.Mathf.LinearToGammaSpace((float)(g / cnt)), UnityEngine.Mathf.LinearToGammaSpace((float)(b / cnt))); };
        var litShader = UnityEngine.Shader.Find("Universal Render Pipeline/Lit");
        // kind: 0 페인트 칠한 철판, 1 맨 철(솔질 자국), 2 천, 3 나무, 4 고무·종이·무광 판
        System.Func<string, UnityEngine.Color, float, float, float, float, int, int, UnityEngine.Material> Tex = (name, baseC, rust, grime, smooth, metal, kind, seed) => {
          int S = 512; var col = new UnityEngine.Color[S * S]; var hgt = new float[S * S];
          var brown = new UnityEngine.Color(0.42f, 0.33f, 0.24f);
          for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float u = x / (float)S, v = y / (float)S;
            float big = Fbm(u, v, 3, 4, seed); var c = baseC * 0.74f * (0.84f + 0.32f * big); float h = 0;
            if (kind == 1) { float br = Vn(u * 6, v * 256, 6, 256, seed + 3); c *= 0.9f + 0.2f * br; h += br * 0.25f; }
            if (kind == 2) { float wv = 0.5f + 0.25f * UnityEngine.Mathf.Sin(u * 2 * UnityEngine.Mathf.PI * 96) + 0.25f * UnityEngine.Mathf.Sin(v * 2 * UnityEngine.Mathf.PI * 96); c *= 0.86f + 0.2f * wv; h += wv * 0.5f; }
            if (kind == 3) { float gr = Vn(u * 5, v * 90, 5, 90, seed + 5); float ring = Vn(u * 3 + gr * 0.6f, v * 14, 3, 14, seed + 9); c *= 0.78f + 0.34f * gr; c = UnityEngine.Color.Lerp(c, c * 0.7f, Ss(0.55f, 0.8f, ring) * 0.5f); h += gr * 0.6f; }
            float gN = Fbm(u, v, 5, 4, seed + 11); float g = Ss(0.5f, 0.78f, gN) * grime; c = UnityEngine.Color.Lerp(c, new UnityEngine.Color(c.r * brown.r * 1.6f, c.g * brown.g * 1.6f, c.b * brown.b * 1.6f), g);
            float st = Ss(0.62f, 1f, Vn(u * 40, v * 2, 40, 2, seed + 21)) * grime; c *= 1f - 0.28f * st;                                   // 세로 흘러내린 때
            if (rust > 0f) { float cN = Fbm(u, v, 13, 4, seed + 23) * 0.75f + Fbm(u, v, 4, 3, seed + 29) * 0.25f; float th = 0.70f - 0.16f * rust; float chip = Ss(th, th + 0.035f, cN); float edge = Ss(th - 0.035f, th, cN) * (1 - chip);
              var rc = UnityEngine.Color.Lerp(new UnityEngine.Color(0.24f, 0.11f, 0.05f), new UnityEngine.Color(0.52f, 0.28f, 0.12f), Fbm(u, v, 32, 2, seed + 31));
              c = UnityEngine.Color.Lerp(c, c * 1.18f, edge * 0.6f); c = UnityEngine.Color.Lerp(c, rc, chip); h -= chip * 0.8f; h += edge * 0.2f; }
            float sp = Vn(u * 128, v * 128, 128, 128, seed + 41); c *= 0.95f + 0.1f * sp; h += sp * 0.12f;
            c.a = 1f; col[y * S + x] = c; hgt[y * S + x] = h; }
          var albedo = SaveTex(name + "_BaseColor", col, S, false);
          var ncol = new UnityEngine.Color[S * S]; float str = kind == 2 ? 1.2f : 2.4f;
          for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float dx = hgt[y * S + (x + 1) % S] - hgt[y * S + (x + S - 1) % S], dy = hgt[((y + 1) % S) * S + x] - hgt[((y + S - 1) % S) * S + x];
            var nv = new UnityEngine.Vector3(-dx * str, -dy * str, 1f).normalized; ncol[y * S + x] = new UnityEngine.Color(nv.x * 0.5f + 0.5f, nv.y * 0.5f + 0.5f, nv.z * 0.5f + 0.5f, 1f); }
          var nrm = SaveTex(name + "_Normal", ncol, S, true);
          var m = LoadOrCreateMat(name, litShader); m.SetTexture("_BaseMap", albedo); m.SetColor("_BaseColor", UnityEngine.Color.white); m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f);
          m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); UnityEditor.EditorUtility.SetDirty(m); matCache[name] = m; return m; };
        Tex("Teal", Avg("Teal", new UnityEngine.Color(0.24f, 0.42f, 0.42f)), 0.30f, 1.0f, 0.30f, 0.1f, 0, 1);
        Tex("FadedRed", Avg("FadedRed", new UnityEngine.Color(0.55f, 0.2f, 0.17f)), 0.28f, 1.0f, 0.30f, 0.1f, 0, 2);
        Tex("Cream", Avg("Cream", new UnityEngine.Color(0.8f, 0.75f, 0.62f)), 0.08f, 1.0f, 0.28f, 0.05f, 0, 3);
        Tex("FadedYellow", Avg("FadedYellow", new UnityEngine.Color(0.78f, 0.62f, 0.25f)), 0.2f, 0.9f, 0.32f, 0.05f, 0, 4);
        Tex("Steel", new UnityEngine.Color(0.56f, 0.57f, 0.58f), 0.3f, 0.5f, 0.55f, 0.85f, 1, 5);
        Tex("IronBlack", new UnityEngine.Color(0.075f, 0.075f, 0.08f), 0.55f, 0.4f, 0.3f, 0.4f, 0, 6);
        Tex("Cloth", new UnityEngine.Color(0.15f, 0.2f, 0.3f), 0f, 0.9f, 0.05f, 0f, 2, 7);
        Tex("Mop", new UnityEngine.Color(0.62f, 0.58f, 0.5f), 0f, 1f, 0.05f, 0f, 2, 8);
        Tex("Wood", Avg("Wood", new UnityEngine.Color(0.4f, 0.27f, 0.16f)), 0f, 0.5f, 0.2f, 0f, 3, 9);
        Tex("Rubber", new UnityEngine.Color(0.09f, 0.09f, 0.09f), 0f, 0.9f, 0.15f, 0f, 4, 10);
        Tex("Paper", new UnityEngine.Color(0.82f, 0.8f, 0.72f), 0f, 1f, 0.1f, 0f, 4, 11);
        Tex("GlobeOff", new UnityEngine.Color(0.6f, 0.6f, 0.55f), 0f, 0.8f, 0.45f, 0f, 4, 12);
        System.Func<string, UnityEngine.Material> M = n => { if (!matCache.ContainsKey(n)) matCache[n] = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Maps/LotteWorld/Rides/PropsHQ/Materials/LW_PHQ_" + n + ".mat"); return matCache[n]; };
        
        var buf = new System.Collections.Generic.Dictionary<UnityEngine.GameObject, System.Collections.Generic.Dictionary<string, System.Tuple<System.Collections.Generic.List<UnityEngine.Vector3>, System.Collections.Generic.List<UnityEngine.Vector3>, System.Collections.Generic.List<UnityEngine.Vector2>, System.Collections.Generic.List<int>>>>();
        UnityEngine.GameObject cur = null;
        float uvs = 1.0f;
        
        System.Func<string, UnityEngine.Transform, UnityEngine.GameObject> Part = (name, parent) => {
          var go = new UnityEngine.GameObject(name); if (parent) go.transform.SetParent(parent, false);
          buf[go] = new System.Collections.Generic.Dictionary<string, System.Tuple<System.Collections.Generic.List<UnityEngine.Vector3>, System.Collections.Generic.List<UnityEngine.Vector3>, System.Collections.Generic.List<UnityEngine.Vector2>, System.Collections.Generic.List<int>>>();
          made.Add(go); cur = go; return go; };
        
        System.Action<string, UnityEngine.Vector3[], UnityEngine.Vector3[]> PolyN = (mat, p, nr) => {
          var d = buf[cur]; if (!d.ContainsKey(mat)) d[mat] = System.Tuple.Create(new System.Collections.Generic.List<UnityEngine.Vector3>(), new System.Collections.Generic.List<UnityEngine.Vector3>(), new System.Collections.Generic.List<UnityEngine.Vector2>(), new System.Collections.Generic.List<int>());
          var b = d[mat]; var avg = UnityEngine.Vector3.zero; foreach (var q in nr) avg += q; avg.Normalize();
          bool flip = UnityEngine.Vector3.Dot(UnityEngine.Vector3.Cross(p[1] - p[0], p[2] - p[0]), avg) < 0f;
          int i0 = b.Item1.Count; float ax = UnityEngine.Mathf.Abs(avg.x), ay = UnityEngine.Mathf.Abs(avg.y), az = UnityEngine.Mathf.Abs(avg.z);
          for (int i = 0; i < p.Length; i++) { b.Item1.Add(p[i]); b.Item2.Add(nr[i]);
            b.Item3.Add((ay >= ax && ay >= az ? new UnityEngine.Vector2(p[i].x, p[i].z) : ax >= az ? new UnityEngine.Vector2(p[i].z, p[i].y) : new UnityEngine.Vector2(p[i].x, p[i].y)) * uvs); }
          for (int i = 1; i < p.Length - 1; i++) { b.Item4.Add(i0); if (flip) { b.Item4.Add(i0 + i + 1); b.Item4.Add(i0 + i); } else { b.Item4.Add(i0 + i); b.Item4.Add(i0 + i + 1); } } };
        System.Action<string, UnityEngine.Vector3[], UnityEngine.Vector3> Poly = (mat, p, n) => { var nr = new UnityEngine.Vector3[p.Length]; for (int i = 0; i < nr.Length; i++) nr[i] = n; PolyN(mat, p, nr); };
        
        // 모서리를 깎은 상자 (c = 가운데, s = 크기, e = 회전(도), bv = 모서리 깎는 폭)
        System.Action<string, UnityEngine.Vector3, UnityEngine.Vector3, UnityEngine.Vector3, float> BoxR = (mat, c, s, e, bv) => {
          var rot = UnityEngine.Quaternion.Euler(e); var h = s * 0.5f; float b = UnityEngine.Mathf.Min(bv, UnityEngine.Mathf.Min(h.x, UnityEngine.Mathf.Min(h.y, h.z)) * 0.9f);
          System.Func<UnityEngine.Vector3, UnityEngine.Vector3> T = q => rot * q + c;
          for (int i = 0; i < 3; i++) { int u = (i + 1) % 3, v = (i + 2) % 3;
            for (int sg = -1; sg <= 1; sg += 2) { var pts = new UnityEngine.Vector3[4]; int k = 0;
              foreach (var uv in new[] { new[] { -1, -1 }, new[] { 1, -1 }, new[] { 1, 1 }, new[] { -1, 1 } }) { var q = UnityEngine.Vector3.zero; q[i] = sg * h[i]; q[u] = uv[0] * (h[u] - b); q[v] = uv[1] * (h[v] - b); pts[k++] = T(q); }
              var n = UnityEngine.Vector3.zero; n[i] = sg; Poly(mat, pts, rot * n); } }
          if (b > 0.0001f) {
            for (int t = 0; t < 3; t++) { int a = (t + 1) % 3, cc = (t + 2) % 3;
              for (int sa = -1; sa <= 1; sa += 2) for (int sc = -1; sc <= 1; sc += 2) {
                var p1 = UnityEngine.Vector3.zero; p1[a] = sa * h[a]; p1[cc] = sc * (h[cc] - b); p1[t] = -(h[t] - b); var p2 = p1; p2[t] = h[t] - b;
                var p4 = UnityEngine.Vector3.zero; p4[a] = sa * (h[a] - b); p4[cc] = sc * h[cc]; p4[t] = -(h[t] - b); var p3 = p4; p3[t] = h[t] - b;
                var n = UnityEngine.Vector3.zero; n[a] = sa; n[cc] = sc; Poly(mat, new[] { T(p1), T(p2), T(p3), T(p4) }, rot * n.normalized); } }
            for (int sx = -1; sx <= 1; sx += 2) for (int sy = -1; sy <= 1; sy += 2) for (int sz = -1; sz <= 1; sz += 2)
              Poly(mat, new[] { T(V3(sx * h.x, sy * (h.y - b), sz * (h.z - b))), T(V3(sx * (h.x - b), sy * h.y, sz * (h.z - b))), T(V3(sx * (h.x - b), sy * (h.y - b), sz * h.z)) }, rot * V3(sx, sy, sz).normalized); } };
        System.Action<string, UnityEngine.Vector3, UnityEngine.Vector3> Box = (mat, c, s) => BoxR(mat, c, s, UnityEngine.Vector3.zero, 0.004f);
        // 최소·최대 모서리로 주는 상자
        System.Action<string, float, float, float, float, float, float> Blk = (mat, x0, x1, y0, y1, z0, z1) => BoxR(mat, V3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V3(UnityEngine.Mathf.Abs(x1 - x0), UnityEngine.Mathf.Abs(y1 - y0), UnityEngine.Mathf.Abs(z1 - z0)), UnityEngine.Vector3.zero, 0.004f);
        
        // 원기둥 (축 = 로컬 Y, e 로 눕힘)
        System.Action<string, UnityEngine.Vector3, UnityEngine.Vector3, float, float, int> Cyl = (mat, c, e, r, hgt, segs) => {
          var rot = UnityEngine.Quaternion.Euler(e); System.Func<UnityEngine.Vector3, UnityEngine.Vector3> T = q => rot * q + c;
          var top = new UnityEngine.Vector3[segs]; var bot = new UnityEngine.Vector3[segs];
          for (int i = 0; i < segs; i++) { float a0 = i * UnityEngine.Mathf.PI * 2 / segs, a1 = (i + 1) * UnityEngine.Mathf.PI * 2 / segs;
            var n0 = V3(UnityEngine.Mathf.Cos(a0), 0, UnityEngine.Mathf.Sin(a0)); var n1 = V3(UnityEngine.Mathf.Cos(a1), 0, UnityEngine.Mathf.Sin(a1));
            PolyN(mat, new[] { T(n0 * r - UnityEngine.Vector3.up * hgt / 2), T(n0 * r + UnityEngine.Vector3.up * hgt / 2), T(n1 * r + UnityEngine.Vector3.up * hgt / 2), T(n1 * r - UnityEngine.Vector3.up * hgt / 2) }, new[] { rot * n0, rot * n0, rot * n1, rot * n1 });
            top[i] = T(n0 * r + UnityEngine.Vector3.up * hgt / 2); bot[i] = T(n0 * r - UnityEngine.Vector3.up * hgt / 2); }
          Poly(mat, top, rot * UnityEngine.Vector3.up); Poly(mat, bot, rot * UnityEngine.Vector3.down); };
        
        // 주름 잡힌 커튼 (x0~x1, y0~y1, z 위치). 양면.
        System.Action<string, float, float, float, float, float, float, float> Curtain = (mat, x0, x1, y0, y1, z, amp, wave) => {
          int nx = UnityEngine.Mathf.Max(8, (int)((x1 - x0) / 0.012f)); float kk = UnityEngine.Mathf.PI * 2 / wave;
          for (int i = 0; i < nx; i++) { float xa = UnityEngine.Mathf.Lerp(x0, x1, i / (float)nx), xb = UnityEngine.Mathf.Lerp(x0, x1, (i + 1) / (float)nx);
            System.Func<float, float> Z = x => z + amp * UnityEngine.Mathf.Sin(kk * x) + amp * 0.35f * UnityEngine.Mathf.Sin(kk * 0.37f * x + 1.3f);
            System.Func<float, UnityEngine.Vector3> N = x => V3(amp * kk * UnityEngine.Mathf.Cos(kk * x), 0, -1).normalized;
            // 아랫단은 주름이 조금 벌어지게
            var pa0 = V3(xa, y0, Z(xa) * 1f + (Z(xa) - z) * 0.5f); var pb0 = V3(xb, y0, Z(xb) + (Z(xb) - z) * 0.5f); var pa1 = V3(xa, y1, Z(xa)); var pb1 = V3(xb, y1, Z(xb));
            PolyN(mat, new[] { pa0, pa1, pb1, pb0 }, new[] { N(xa), N(xa), N(xb), N(xb) });
            PolyN(mat, new[] { pb0, pb1, pa1, pa0 }, new[] { -N(xb), -N(xb), -N(xa), -N(xa) }); } };
        
        System.Action<UnityEngine.GameObject> Finish = go => {
          foreach (var kv in buf[go]) { var child = new UnityEngine.GameObject(go.name + "__" + kv.Key); child.transform.SetParent(go.transform, false);
            var mesh = MeshAsset((go.transform.parent ? go.transform.root.name + "_" : "") + go.name + "__" + kv.Key); mesh.Clear(); mesh.SetVertices(kv.Value.Item1); mesh.SetNormals(kv.Value.Item2); mesh.SetUVs(0, kv.Value.Item3); mesh.SetTriangles(kv.Value.Item4, 0); mesh.RecalculateBounds(); mesh.RecalculateTangents(); UnityEditor.EditorUtility.SetDirty(mesh);
            child.AddComponent<UnityEngine.MeshFilter>().sharedMesh = mesh; child.AddComponent<UnityEngine.MeshRenderer>().sharedMaterial = M(kv.Key); } };
        int triCount = 0;
        System.Func<UnityEngine.GameObject, int> Tris = go => { int n = 0; foreach (var mf in go.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) n += mf.sharedMesh.triangles.Length / 3; return n; };
        
        // ================================================================== 청소도구 캐비닛
        // 원점 = 바닥 가운데, 앞 = -Z. 폭 0.92 x 깊이 0.62 x 높이 2.05 (안쪽 폭 0.88, 높이 1.9)
        System.Func<string, float, UnityEngine.GameObject> Cabinet = (name, openDeg) => {
          float W = 0.92f, D = 0.62f, H = 2.05f, t = 0.02f, base0 = 0.09f; string body = "Teal", trim = "Steel", dark = "IronBlack";
          var root = Part(name, null);
          Blk(dark, -W / 2 + 0.015f, W / 2 - 0.015f, 0, base0, -D / 2 + 0.03f, D / 2);                 // 받침
          Blk(body, -W / 2, -W / 2 + t, base0, H, -D / 2, D / 2); Blk(body, W / 2 - t, W / 2, base0, H, -D / 2, D / 2);   // 옆판
          Blk(body, -W / 2, W / 2, base0, H, D / 2 - t, D / 2);                                          // 뒤판
          Blk(body, -W / 2 - 0.008f, W / 2 + 0.008f, H, H + 0.03f, -D / 2 - 0.012f, D / 2 + 0.004f);     // 윗판 (살짝 내밈)
          Blk(body, -W / 2 + t, W / 2 - t, base0, base0 + 0.02f, -D / 2 + 0.01f, D / 2 - t);             // 바닥판
          Blk(body, -W / 2 + t, W / 2 - t, H - 0.07f, H, -D / 2, -D / 2 + t);                            // 문 위 가로대
          Blk(trim, -W / 2 + t, W / 2 - t, 1.86f, 1.875f, -D / 2 + 0.08f, D / 2 - t);                    // 안쪽 선반
          Cyl(trim, V3(0, 1.80f, 0.05f), V3(0, 0, 90), 0.011f, W - 2 * t, 10);                           // 걸이 봉
          for (int i = 0; i < 3; i++) Cyl(trim, V3(-0.25f + i * 0.25f, 1.76f, 0.05f), V3(0, 0, 0), 0.006f, 0.08f, 6);   // 고리
          // 안에 세워 둔 대걸레
          Cyl("Wood", V3(0.30f, 0.92f, 0.16f), V3(-6, 0, 5), 0.014f, 1.55f, 8);
          BoxR("Mop", V3(0.24f, 0.16f, 0.07f), V3(0.26f, 0.10f, 0.12f), V3(-6, 0, 5), 0.02f);
          Finish(root);
          float dw = (W - 0.008f) / 2 - 0.002f, dh = H - 0.07f - base0 - 0.006f, y0 = base0 + 0.003f, dt = 0.02f;
          for (int side = -1; side <= 1; side += 2) {
            var door = Part("Door_" + (side < 0 ? "L" : "R"), root.transform); door.transform.localPosition = V3(side * (W / 2 - 0.002f), y0, -D / 2);
            door.transform.localRotation = UnityEngine.Quaternion.Euler(0, (side > 0 ? -openDeg : 0), 0);
            // 문 로컬: 경첩 = x 0, 문은 중앙 쪽(-side 방향)으로 dw 만큼. 앞면 z = -dt
            System.Func<float, float> X = x => -side * x;
            float lv0 = 1.38f, lv1 = 1.72f, st = 0.055f;
            Blk(body, X(0), X(dw), 0, lv0, -dt, 0); Blk(body, X(0), X(dw), lv1, dh, -dt, 0);            // 아래판, 위 가로대
            Blk(body, X(0), X(st), lv0, lv1, -dt, 0); Blk(body, X(dw - st), X(dw), lv0, lv1, -dt, 0);   // 환기창 옆 세로대
            for (int i = 0; i < 9; i++) BoxR(body, V3(X(dw / 2), lv0 + 0.03f + i * 0.036f, -dt / 2), V3(dw - 2 * st + 0.006f, 0.008f, 0.042f), V3(side * 0 + 38, 0, 0), 0.0015f);   // 환기 살
            BoxR(body, V3(X(dw / 2), 0.70f, -dt - 0.002f), V3(dw - 0.10f, 1.16f, 0.008f), UnityEngine.Vector3.zero, 0.006f);   // 눌러 찍은 판
            BoxR(body, V3(X(dw / 2), dh - 0.085f, -dt - 0.002f), V3(dw - 0.10f, 0.09f, 0.008f), UnityEngine.Vector3.zero, 0.006f);
            // 손잡이 (가운데 맞닿는 쪽)
            Cyl(trim, V3(X(dw - 0.05f), 1.08f, -dt - 0.035f), V3(0, 0, 0), 0.008f, 0.20f, 10);
            Cyl(trim, V3(X(dw - 0.05f), 1.165f, -dt - 0.017f), V3(90, 0, 0), 0.006f, 0.036f, 8); Cyl(trim, V3(X(dw - 0.05f), 0.995f, -dt - 0.017f), V3(90, 0, 0), 0.006f, 0.036f, 8);
            foreach (float hy in new[] { 0.22f, 0.95f, 1.74f }) Cyl(dark, V3(X(0.004f), hy, -dt - 0.004f), V3(0, 0, 0), 0.011f, 0.085f, 8);   // 경첩
            if (side < 0) { BoxR("Paper", V3(X(dw / 2), 1.25f, -dt - 0.007f), V3(0.17f, 0.10f, 0.003f), UnityEngine.Vector3.zero, 0.001f);   // 빈 이름표
                            BoxR(trim, V3(X(dw / 2), 1.25f, -dt - 0.006f), V3(0.19f, 0.12f, 0.002f), UnityEngine.Vector3.zero, 0.001f); }
            else Cyl(dark, V3(X(dw - 0.05f), 0.90f, -dt - 0.003f), V3(90, 0, 0), 0.013f, 0.008f, 10);   // 열쇠 구멍
            Finish(door); }
          return root; };
        
        // ================================================================== 즉석사진 부스
        // 원점 = 바닥 가운데, 앞 = -Z. 폭 1.95 x 깊이 1.0 x 높이 2.12 (+ 위 간판 0.3). 왼쪽 = 앉는 칸(안쪽 폭 1.26), 오른쪽 = 기계
        System.Func<string, float, UnityEngine.GameObject> Booth = (name, closed) => {
          float W = 1.95f, D = 1.0f, H = 2.12f, t = 0.04f, b0 = 0.10f, mx = 0.35f; string body = "FadedRed", pale = "Cream", trim = "Steel", dark = "IronBlack";
          var root = Part(name, null);
          Blk(dark, -W / 2 + 0.02f, W / 2 - 0.02f, 0, b0, -D / 2 + 0.03f, D / 2 - 0.02f);                    // 받침
          Blk("Rubber", -W / 2 + t, mx, b0, b0 + 0.015f, -D / 2 + 0.01f, D / 2 - t);                         // 고무 바닥
          Blk(body, -W / 2, W / 2, b0, H, D / 2 - t, D / 2);                                                  // 뒤판
          Blk(body, -W / 2, -W / 2 + t, b0, H, -D / 2, D / 2); Blk(body, W / 2 - t, W / 2, b0, H, -D / 2, D / 2);   // 양 끝 판
          Blk(pale, -W / 2 + t, mx, b0 + 0.015f, H - 0.03f, D / 2 - t - 0.006f, D / 2 - t);                   // 안쪽 뒷벽 (밝은 판)
          Blk(pale, -W / 2 + t, -W / 2 + t + 0.006f, b0 + 0.015f, H - 0.03f, -D / 2 + 0.05f, D / 2 - t);      // 안쪽 왼벽
          Blk(body, -W / 2 - 0.015f, W / 2 + 0.015f, H, H + 0.045f, -D / 2 - 0.02f, D / 2 + 0.01f);           // 지붕
          Blk(trim, -W / 2 - 0.018f, W / 2 + 0.018f, H - 0.012f, H, -D / 2 - 0.024f, D / 2 + 0.012f);         // 지붕 띠
          // 바깥 옆면 장식 띠
          Blk(pale, -W / 2 - 0.004f, -W / 2, 0.95f, 1.45f, -D / 2 + 0.06f, D / 2 - 0.06f); Blk("FadedYellow", -W / 2 - 0.006f, -W / 2, 1.16f, 1.24f, -D / 2 + 0.06f, D / 2 - 0.06f);
          Blk(pale, W / 2, W / 2 + 0.004f, 0.95f, 1.45f, -D / 2 + 0.06f, D / 2 - 0.06f); Blk("FadedYellow", W / 2, W / 2 + 0.006f, 1.16f, 1.24f, -D / 2 + 0.06f, D / 2 - 0.06f);
          // ---- 기계 쪽 (x mx ~ W/2)
          Blk(body, mx, W / 2 - t, b0, H, -D / 2, -D / 2 + t);                                                // 기계 앞판
          Blk(pale, mx - 0.03f, mx, b0, H, -D / 2 + 0.0f, D / 2 - t);                                         // 칸막이 (앉는 칸 쪽 벽)
          float fz = -D / 2;                                                                                    // 앞면
          Blk(pale, mx + 0.05f, W / 2 - t - 0.05f, 0.62f, 1.95f, fz - 0.006f, fz);                            // 앞판 밝은 판
          Blk(trim, mx + 0.03f, W / 2 - t - 0.03f, b0, 0.34f, fz - 0.005f, fz);                               // 아래 발판 철판
          Blk(trim, mx + 0.11f, mx + 0.47f, 1.38f, 1.86f, fz - 0.016f, fz - 0.004f);                          // 거울 틀
          Blk("Glass", mx + 0.13f, mx + 0.45f, 1.40f, 1.84f, fz - 0.019f, fz - 0.015f);                       // 거울
          Blk(dark, mx + 0.13f, mx + 0.45f, 1.40f, 1.84f, fz - 0.015f, fz - 0.012f);
          Blk(trim, mx + 0.16f, mx + 0.42f, 1.02f, 1.30f, fz - 0.014f, fz - 0.004f);                          // 동전·버튼 판
          Blk(dark, mx + 0.27f, mx + 0.31f, 1.21f, 1.215f + 0.03f, fz - 0.016f, fz - 0.012f);                 // 동전 구멍
          Cyl("FadedYellow", V3(mx + 0.23f, 1.10f, fz - 0.018f), V3(90, 0, 0), 0.022f, 0.012f, 12); Cyl(body, V3(mx + 0.35f, 1.10f, fz - 0.018f), V3(90, 0, 0), 0.022f, 0.012f, 12);   // 버튼
          Blk(dark, mx + 0.15f, mx + 0.43f, 0.74f, 0.82f, fz - 0.012f, fz + 0.03f);                           // 사진 나오는 구멍
          Blk(trim, mx + 0.13f, mx + 0.45f, 0.72f, 0.74f, fz - 0.035f, fz);                                   // 받침 턱
          Blk("Paper", mx + 0.50f, mx + 0.57f, 1.02f, 1.86f, fz - 0.009f, fz - 0.006f);                       // 빈 견본 사진 띠
          // 앉는 칸에서 보이는 기계 면: 렌즈 창과 화면
          Blk(dark, mx - 0.036f, mx - 0.03f, 1.12f, 1.42f, -0.20f, 0.20f); Blk("Glass", mx - 0.04f, mx - 0.036f, 1.14f, 1.40f, -0.18f, 0.18f);
          Cyl(dark, V3(mx - 0.04f, 1.56f, 0), V3(0, 0, 90), 0.045f, 0.02f, 14); Cyl("Glass", V3(mx - 0.052f, 1.56f, 0), V3(0, 0, 90), 0.03f, 0.006f, 12);
          // ---- 앉는 칸 앞: 왼쪽 기둥, 위 가로대, 커튼 봉
          Blk(body, -W / 2 + t, -W / 2 + t + 0.07f, b0, H, -D / 2, -D / 2 + t);
          Blk(body, -W / 2 + t, mx, 1.96f, H, -D / 2, -D / 2 + t);
          Cyl(trim, V3((-W / 2 + mx) / 2, 1.93f, -D / 2 + 0.035f), V3(0, 0, 90), 0.012f, mx + W / 2 - 0.1f, 10);
          // 의자
          Cyl(dark, V3(-0.42f, b0 + 0.025f, 0.12f), V3(0, 0, 0), 0.15f, 0.02f, 16); Cyl(trim, V3(-0.42f, b0 + 0.24f, 0.12f), V3(0, 0, 0), 0.028f, 0.42f, 10);
          Cyl(dark, V3(-0.42f, b0 + 0.46f, 0.12f), V3(0, 0, 0), 0.165f, 0.02f, 18); Cyl(body, V3(-0.42f, b0 + 0.50f, 0.12f), V3(0, 0, 0), 0.17f, 0.06f, 18);
          // ---- 위 간판 (빈 판, 일부만 불 켜짐)
          float sy0 = H + 0.045f, sy1 = H + 0.345f, sz0 = -D / 2 - 0.02f, sz1 = -D / 2 + 0.20f;
          Blk(body, -W / 2 - 0.015f, W / 2 + 0.015f, sy0, sy1, sz0 + 0.012f, sz1);
          Blk(trim, -W / 2 - 0.018f, W / 2 + 0.018f, sy1 - 0.012f, sy1, sz0, sz1 + 0.003f);
          float seg = (W - 0.10f) / 3f; for (int i = 0; i < 3; i++) Blk(i == 1 ? "BulbOn" : "GlobeOff", -W / 2 + 0.05f + i * seg + 0.012f, -W / 2 + 0.05f + (i + 1) * seg - 0.012f, sy0 + 0.035f, sy1 - 0.04f, sz0, sz0 + 0.014f);
          Finish(root);
          // ---- 커튼 (따로 움직일 수 있게 별도)
          // ---- 커튼: 평소(반쯤 걷힘)와 숨었을 때(닫힘, 오른쪽에 내다볼 틈 7cm) 두 벌
          for (int ci = 0; ci < 2; ci++) { float ck = ci; var cu = Part(ci == 0 ? "Curtain_Open" : "Curtain_Closed", root.transform);
            float cx0 = -W / 2 + t + 0.075f, cx1 = UnityEngine.Mathf.Lerp(cx0 + 0.62f, mx - 0.07f, ck);
            Curtain("Cloth", cx0, cx1, b0 + 0.10f, 1.925f, -D / 2 + 0.035f, UnityEngine.Mathf.Lerp(0.034f, 0.02f, ck), UnityEngine.Mathf.Lerp(0.085f, 0.15f, ck));
            for (float rx = cx0 + 0.03f; rx < cx1; rx += UnityEngine.Mathf.Lerp(0.085f, 0.15f, ck)) Cyl(trim, V3(rx, 1.93f, -D / 2 + 0.035f), V3(0, 0, 90), 0.02f, 0.012f, 10);   // 커튼 고리
            Finish(cu); }
          return root; };
        
        // ================================================================== 프리팹으로 저장
        System.Func<UnityEngine.Transform, string, UnityEngine.Vector3, float, UnityEngine.Transform> Pt = (parent, nm, pos, yaw) => { var p = new UnityEngine.GameObject(nm).transform; p.SetParent(parent, false); p.localPosition = pos; p.localRotation = UnityEngine.Quaternion.Euler(0, yaw, 0); return p; };
        System.Action<UnityEngine.GameObject, UnityEngine.Vector3, UnityEngine.Vector3> Solid = (go, c, s) => { var b = go.AddComponent<UnityEngine.BoxCollider>(); b.center = c; b.size = s; };
        System.Func<UnityEngine.GameObject, string, UnityEngine.Vector3, UnityEngine.Vector3, bool, UnityEngine.Vector3, UnityEngine.Vector3, OutOfService.HideSpot> Spot = (root, spotName, boxC, boxS, lockLook, hidePos, exitPos) => {
          var hs = new UnityEngine.GameObject("HideSpot"); hs.transform.SetParent(root.transform, false); hs.transform.localPosition = boxC;
          var tb = hs.AddComponent<UnityEngine.BoxCollider>(); tb.isTrigger = true; tb.size = boxS;
          var spot = hs.AddComponent<OutOfService.HideSpot>(); spot.spotName = spotName; spot.lockLook = lockLook;
          spot.hidePoint = Pt(root.transform, "HidePoint", hidePos, 180f); spot.exitPoint = Pt(root.transform, "ExitPoint", exitPos, 180f); return spot; };
        
        // 청소도구 캐비닛: 몸통은 통짜 충돌, 앞에 얇은 트리거. 안에서는 환기 틈 높이에서 밖을 본다.
        var cab = Cabinet("HideProp_CleaningCabinet", 0f);
        Solid(cab, V3(0, 1.04f, 0), V3(0.94f, 2.08f, 0.64f));
        var cabSpot = Spot(cab, "청소도구함", V3(0, 1.05f, -0.46f), V3(0.92f, 2.0f, 0.28f), true, V3(0, 0.11f, 0.06f), V3(0, 0, -1.0f));
        var cabVis = cab.AddComponent<LotteWorld.Gameplay.LWHideSpotVisual>(); cabVis.spot = cabSpot;
        cabVis.doors = new[] { cab.transform.Find("Door_R") }; cabVis.idleYaw = new[] { -14f }; cabVis.hiddenYaw = new[] { 0f };
        cab.transform.Find("Door_R").localRotation = UnityEngine.Quaternion.Euler(0, -14f, 0);
        int cabTris = Tris(cab);
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(cab, Dir + "/Prefabs/HideProp_CleaningCabinet.prefab");
        
        // 즉석사진 부스: 앉는 칸은 걸어 들어갈 수 있게 벽만 충돌. 의자에 앉은 눈높이(약 1.25m)로 숨는다.
        var booth = Booth("HideProp_PhotoBooth", 0f);
        Solid(booth, V3(0, 0.05f, 0), V3(1.95f, 0.10f, 1.0f)); Solid(booth, V3(0, 1.1f, 0.48f), V3(1.95f, 2.0f, 0.04f)); Solid(booth, V3(-0.955f, 1.1f, 0), V3(0.04f, 2.0f, 1.0f));
        Solid(booth, V3(0.6475f, 1.1f, 0), V3(0.655f, 2.0f, 1.0f)); Solid(booth, V3(0, 2.29f, 0), V3(1.98f, 0.36f, 1.04f)); Solid(booth, V3(-0.42f, 0.38f, 0.12f), V3(0.3f, 0.56f, 0.3f));
        var boothSpot = Spot(booth, "즉석사진 부스", V3(-0.29f, 1.05f, -0.56f), V3(1.25f, 1.9f, 0.25f), false, V3(-0.42f, -0.33f, 0.14f), V3(-0.3f, 0, -1.4f));
        var boothVis = booth.AddComponent<LotteWorld.Gameplay.LWHideSpotVisual>(); boothVis.spot = boothSpot;
        boothVis.showWhenHidden = booth.transform.Find("Curtain_Closed").gameObject; boothVis.hideWhenHidden = booth.transform.Find("Curtain_Open").gameObject;
        boothVis.showWhenHidden.SetActive(false);
        int boothTris = Tris(booth);
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(booth, Dir + "/Prefabs/HideProp_PhotoBooth.prefab");
        
        foreach (var o in made) if (o) UnityEngine.Object.DestroyImmediate(o);
        UnityEditor.AssetDatabase.SaveAssets();
        return "숨는 소품 프리팹 저장: 캐비닛 삼각형 " + cabTris + ", 부스 삼각형 " + boothTris + " (커튼 두 벌 포함) → " + Dir + "/Prefabs";
        
    }
}
#endif
