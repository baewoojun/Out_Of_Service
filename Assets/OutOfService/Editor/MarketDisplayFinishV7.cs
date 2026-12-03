using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

internal static class MarketDisplayFinishV7
{
    const string Generated = "Assets/OutOfService/Generated/";
    const string Prefix = "MarketDisplayFinishV1_";
    enum Surface { None, Knit, Denim, Canvas, Leather, Oak, Enamel, Steel, Polymer, Paper, Solid }

    internal static void Apply(Transform market)
    {
        var materials = new Dictionary<Material, Material>();
        var maps = new Dictionary<Surface, (Texture2D Albedo, Texture2D Normal, Texture2D Gloss)>();
        var meshes = new Dictionary<string, Mesh>();
        int coatedB1 = 0, coated2F = 0, seams = 0, edges = 0;
        foreach (var face in market.GetComponentsInChildren<MeshRenderer>())
        {
            if (face.sharedMaterials.Length != 1 || !face.TryGetComponent<MeshFilter>(out var filter))
                continue;
            var original = face.sharedMaterial;
            var geometry = filter.sharedMesh;
            float floor = face.bounds.center.y;
            if ((floor >= -.05f && floor < 5f) || !geometry || !original ||
                original.shader.name != "Universal Render Pipeline/Lit" ||
                original.IsKeywordEnabled("_EMISSION") || original.renderQueue >= 3000 ||
                original.name.EndsWith(" display finish", StringComparison.Ordinal))
                continue;

            var surface = Classify(original.name.ToLowerInvariant());
            if (surface == Surface.None) continue;
            if (!materials.TryGetValue(original, out var finish))
            {
                if (!maps.TryGetValue(surface, out var texture))
                {
                    texture = MakeMaps(surface);
                    maps.Add(surface, texture);
                }
                finish = WithFinish(original, surface, texture);
                materials.Add(original, finish);
            }
            face.sharedMaterial = finish;
            if (floor < 0) coatedB1++; else coated2F++;

            var dimensions = face.bounds.size;
            if (geometry.name == "Cube" && CanEaseEdges(surface) &&
                Mathf.Min(dimensions.x, dimensions.y, dimensions.z) > .025f)
            {
                var scale = face.transform.lossyScale;
                var bevel = new Vector3(CornerFraction(scale.x), CornerFraction(scale.y), CornerFraction(scale.z));
                var identity = "edge_" + bevel.ToString("F3", CultureInfo.InvariantCulture);
                filter.sharedMesh = LocalMesh(identity, meshes, () => RoundBox(bevel));
                edges++;
            }
            if ((surface is Surface.Knit or Surface.Canvas) && geometry.isReadable)
            {
                var altered = AddWornFoldShape(filter, meshes, out int folds);
                if (altered) filter.sharedMesh = altered;
                seams += folds;
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Market display finish: B1 {coatedB1}, 2F {coated2F} renderers, {materials.Count} materials, {edges} eased edges, {seams} textile shapes.");
    }

    static Surface Classify(string name)
    {
        if (name.Contains("denim") && !name.Contains("patch") && !name.Contains("stitch")) return Surface.Denim;
        if (name.Contains("hanging apparel cloth 1") || name.Contains("physical cotton v1 fabric_pattern"))
            return Surface.Canvas;
        if (name.Contains("hanging apparel cloth") || name.Contains("physical cotton") || name.Contains("fleece"))
            return Surface.Knit;
        if (name.Contains("canvas") || name.Contains("cotton duck") || name.Contains("herringbone") ||
            name.Contains("woven tablet") || name.Contains("oxford") || name.Contains("upholster")) return Surface.Canvas;
        if (name.Contains("leather") && !name.Contains("bronze") || name.Contains("pebbled")) return Surface.Leather;
        if (name.Contains("surveyed oak veneer") || name.Contains("timber") || name.Contains("wood laminate")) return Surface.Oak;
        if (name.Contains("brush") || name.Contains("anodized") || name.Contains("satin nickel") || name.Contains("galvanized"))
            return Surface.Steel;
        if (name.Contains("enamel") || name.Contains("powder coat") || name.Contains("washable") ||
            name.Contains("warm shop fixtures") || name.Contains("display laminate")) return Surface.Enamel;
        if (name.Contains("luggage shell") || name.Contains("abs shell") || name.Contains("polypropylene") ||
            name.Contains("molded display tray") || name.Contains("solid casing") || name.Contains("soft polymer"))
            return Surface.Polymer;
        if (name.Contains("kraft") || name.Contains("dyed paper") || name.Contains("folded tissue") ||
            name.Contains("bakery paper") || name.Contains("corrugated") || name.Contains("uncoated paper")) return Surface.Paper;
        if (name.Contains("quartz") || name.Contains("bench top") || name.Contains("ceramic glaze") ||
            name.Contains("stone travel") || name.Contains("finish v4 paint")) return Surface.Solid;
        return Surface.None;
    }

    static bool CanEaseEdges(Surface surface) =>
        surface is Surface.Oak or Surface.Enamel or Surface.Steel or Surface.Polymer or Surface.Solid;

    static Material WithFinish(Material original, Surface surface, (Texture2D Albedo, Texture2D Normal, Texture2D Gloss) maps)
    {
        var material = new Material(original) { name = original.name + " display finish" };
        material.SetTexture("_DetailAlbedoMap", maps.Albedo);
        material.SetTexture("_DetailNormalMap", maps.Normal);
        float tiles = surface is Surface.Oak or Surface.Paper ? 1.5f : 1f;
        material.SetTextureScale("_DetailAlbedoMap", Vector2.one * tiles);
        material.SetFloat("_DetailAlbedoMapScale", 1f);
        material.SetFloat("_DetailNormalMapScale", surface is Surface.Knit or Surface.Leather ? 1f : .63f);
        material.DisableKeyword("_DETAIL_SCALED");
        material.EnableKeyword("_DETAIL_MULX2");
        if (!original.IsKeywordEnabled("_METALLICSPECGLOSSMAP") && original.GetFloat("_Metallic") < .16f)
        {
            material.SetTexture("_MetallicGlossMap", maps.Gloss);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        if (!original.IsKeywordEnabled("_OCCLUSIONMAP"))
        {
            material.SetTexture("_OcclusionMap", maps.Gloss);
            material.SetFloat("_OcclusionStrength", .48f);
            material.EnableKeyword("_OCCLUSIONMAP");
        }
        if (surface is Surface.Knit or Surface.Canvas or Surface.Denim)
            material.SetFloat("_Smoothness", Mathf.Min(original.GetFloat("_Smoothness"), .18f));
        return material;
    }

    static (Texture2D, Texture2D, Texture2D) MakeMaps(Surface surface)
    {
        string key = Prefix + surface;
        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(Generated + key + "_Fiber.asset");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(Generated + key + "_Normal.asset");
        var gloss = AssetDatabase.LoadAssetAtPath<Texture2D>(Generated + key + "_Gloss.asset");
        if (albedo && normal && gloss) return (albedo, normal, gloss);
        const int size = 512;
        var heights = new float[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            heights[y * size + x] = Height(surface, x / (float)size, y / (float)size);

        var colors = new Color32[heights.Length];
        var normals = new Color32[heights.Length];
        var masks = new Color32[heights.Length];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int i = y * size + x;
            float h = heights[i];
            float faded = Grain(x / (float)size, y / (float)size, 5, 7, 77) - .5f;
            float strength = surface is Surface.Knit or Surface.Denim or Surface.Canvas ? .32f : .24f;
            byte mid = ToByte(.5f + h * strength + faded * .14f);
            colors[i] = new Color32(mid, mid, mid, 255);
            float dx = heights[y * size + (x + size - 1) % size] - heights[y * size + (x + 1) % size];
            float dy = heights[((y + size - 1) % size) * size + x] - heights[((y + 1) % size) * size + x];
            var n = new Vector3(1.8f * dx, 1.8f * dy, 1f).normalized;
            normals[i] = new Color32(255, ToByte(.5f + n.y * .5f), 255, ToByte(.5f + n.x * .5f));
            masks[i] = new Color32(0, ToByte(.94f + .21f * h), 0,
                ToByte(.86f - .21f * Mathf.Abs(faded) - .22f * Mathf.Abs(h)));
        }
        return (
            albedo ? albedo : SaveTexture(key + "_Fiber", size, colors),
            normal ? normal : SaveTexture(key + "_Normal", size, normals),
            gloss ? gloss : SaveTexture(key + "_Gloss", size, masks));
    }

    static float Height(Surface surface, float u, float v)
    {
        float broad = Grain(u, v, 7, 9, 11) - .5f;
        float fine = Grain(u, v, 167, 137, 47) - .5f;
        const float tau = 2f * Mathf.PI;
        return surface switch
        {
            Surface.Knit => .31f * Mathf.Sin(tau * (u * 57 + .16f * Mathf.Sin(tau * 36 * v))) *
                Mathf.Sin(tau * 36 * v) + .18f * fine + .29f * broad,
            Surface.Denim => .29f * Mathf.Sin(tau * (u * 54 - v * 40)) +
                .16f * Mathf.Sin(tau * (u * 89 + v * 62)) + .22f * broad + .17f * fine,
            Surface.Canvas => .34f * Mathf.Sin(tau * u * 44) * Mathf.Sin(tau * v * 51) + .25f * broad + .22f * fine,
            Surface.Leather => .46f * (Grain(u, v, 83, 69, 9) - .5f) +
                .35f * (Grain(u, v, 46, 51, 81) - .5f) + .24f * fine,
            Surface.Oak => .51f * (Grain(u, v, 121, 6, 43) - .5f) + .21f * broad + .13f * fine,
            Surface.Steel => .64f * (Grain(u, v, 3, 121, 21) - .5f) + .18f * broad + .13f * fine,
            Surface.Enamel => .27f * fine + .28f * broad -
                .51f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.69f, .85f, Grain(u, v, 27, 49, 312))),
            Surface.Polymer => .37f * fine + .24f * broad +
                .17f * (Grain(u, v, 113, 74, 311) - .5f),
            Surface.Paper => .29f * (Grain(u, v, 80, 152, 7) - .5f) + .32f * broad +
                .12f * Mathf.Sin(tau * (v * 15 + .8f * u)),
            _ => .38f * fine + .44f * broad,
        };
    }

    static float Grain(float u, float v, int width, int height, uint seed)
    {
        float x = u * width, y = v * height;
        int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
        float a = Mathf.SmoothStep(0, 1, x - i), b = Mathf.SmoothStep(0, 1, y - j);
        i %= width;
        j %= height;
        int ni = (i + 1) % width, nj = (j + 1) % height;
        return Mathf.Lerp(Mathf.Lerp(Hash(i, j, seed), Hash(ni, j, seed), a),
            Mathf.Lerp(Hash(i, nj, seed), Hash(ni, nj, seed), a), b);
    }

    static float Hash(int x, int y, uint seed)
    {
        unchecked
        {
            uint h = seed + 374761393u * (uint)x + 668265263u * (uint)y;
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 65535) / 65535f;
        }
    }

    static byte ToByte(float value) => (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);

    static Texture2D SaveTexture(string name, int size, Color32[] pixels)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
        {
            name = name,
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Repeat,
            anisoLevel = 4
        };
        texture.SetPixels32(pixels);
        texture.Apply();
        EditorUtility.CompressTexture(texture, TextureFormat.DXT5, TextureCompressionQuality.Best);
        texture.Apply(false, true);
        AssetDatabase.CreateAsset(texture, Generated + name + ".asset");
        return texture;
    }

    static float CornerFraction(float size)
    {
        size = Mathf.Abs(size);
        if (size < .065f) return .080f;
        if (size < .18f) return .041f;
        if (size < .60f) return .017f;
        if (size < 1.3f) return .008f;
        return .004f;
    }

    static Mesh RoundBox(Vector3 bevel)
    {
        var vertices = new List<Vector3>(216);
        var normals = new List<Vector3>(216);
        var uv = new List<Vector2>(216);
        var indices = new List<int>(900);
        var core = Vector3.one * .5f - bevel;
        foreach (var side in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
        {
            var tangent = Vector3.Cross(Mathf.Abs(side.y) > .9f ? Vector3.forward : Vector3.up, side);
            var up = Vector3.Cross(side, tangent);
            float rx = Vector3.Scale(tangent, bevel).magnitude;
            float ry = Vector3.Scale(up, bevel).magnitude;
            static float[] Cuts(float r) => new[] { -.5f, -.5f + r * .30f, -.5f + r, .5f - r, .5f - r * .30f, .5f };
            var xs = Cuts(rx);
            var ys = Cuts(ry);
            int start = vertices.Count;
            for (int y = 0; y < ys.Length; y++)
            for (int x = 0; x < xs.Length; x++)
            {
                var p = side * .5f + tangent * xs[x] + up * ys[y];
                var basePoint = new Vector3(Mathf.Clamp(p.x, -core.x, core.x), Mathf.Clamp(p.y, -core.y, core.y),
                    Mathf.Clamp(p.z, -core.z, core.z));
                var round = new Vector3((p.x - basePoint.x) / bevel.x, (p.y - basePoint.y) / bevel.y,
                    (p.z - basePoint.z) / bevel.z).normalized;
                vertices.Add(basePoint + Vector3.Scale(round, bevel));
                normals.Add(new Vector3(round.x / bevel.x, round.y / bevel.y, round.z / bevel.z).normalized);
                uv.Add(new Vector2(xs[x] + .5f, ys[y] + .5f));
                if (x == xs.Length - 1 || y == ys.Length - 1) continue;
                int i = start + y * xs.Length + x;
                indices.AddRange(new[] { i, i + 1, i + xs.Length, i + 1, i + xs.Length + 1, i + xs.Length });
            }
        }
        var shape = new Mesh();
        shape.SetVertices(vertices);
        shape.SetNormals(normals);
        shape.SetUVs(0, uv);
        shape.SetTriangles(indices, 0);
        shape.RecalculateTangents();
        shape.RecalculateBounds();
        return shape;
    }

    static Mesh AddWornFoldShape(MeshFilter target, Dictionary<string, Mesh> meshes, out int count)
    {
        count = 0;
        var old = target.sharedMesh;
        if (old.subMeshCount != 1 || old.vertexCount < 282) return null;
        var indices = old.GetIndices(0);
        var vertices = old.vertices;
        var changed = new bool[vertices.Length];
        for (int i = 0; i + 1680 <= indices.Length; i += 3)
        {
            // The folded-knit source has seven 40-point rings and two cap centers.
            // Check both ends of its index pattern before editing a merged instance.
            int first = indices[i];
            if (first + 282 > vertices.Length || indices[i + 1] != first + 40 || indices[i + 2] != first + 1 ||
                indices[i + 1440] != first + 280 || indices[i + 1677] != first + 281 ||
                indices[i + 1678] != first + 39 || indices[i + 1679] != first) continue;

            var basePoint = vertices[first + 281];
            var up = (vertices[first + 280] - basePoint).normalized;
            var right = Vector3.ProjectOnPlane(vertices[first] - basePoint, up).normalized;
            var forward = Vector3.Cross(right, up);
            if (Mathf.Abs(Vector3.Dot(up, Vector3.up)) < .95f ||
                Mathf.Abs((vertices[first + 280] - basePoint).magnitude - .045f) > .003f) continue;

            var world = target.transform.TransformPoint(basePoint);
            float phase = Hash(Mathf.RoundToInt(world.x * 100), Mathf.RoundToInt(world.z * 100), 193) * Mathf.PI * 2;
            for (int row = 1; row < 7; row++)
            for (int j = 0; j < 40; j++)
            {
                int index = first + row * 40 + j;
                var p = vertices[index] - basePoint;
                float px = Vector3.Dot(p, right), pz = Vector3.Dot(p, forward);
                float edge = Mathf.Clamp01((Mathf.Abs(px) + Mathf.Abs(pz) - .09f) * 9f);
                float collar = Mathf.Clamp01((.10f - Mathf.Abs(pz - .11f)) * 13f) *
                    Mathf.Clamp01((.077f - Mathf.Abs(px)) * 12f);
                float turnback = Mathf.Sin(j * .15708f * 3 + phase);
                float crease = Mathf.Exp(-Mathf.Pow((pz + .036f - px * .58f) * 52f, 2));
                float loft = row >= 4 ? (-.0064f * crease + .0042f * turnback * edge) * (1f - collar) : 0f;
                float roll = .0056f * edge * turnback * Mathf.Sin(row * .55f);
                vertices[index] += up * loft + Vector3.ProjectOnPlane(p, up).normalized * roll;
                changed[index] = true;
            }
            count++;
            i += 1677;
        }
        if (count == 0) return null;
        var key = "textile_" + Hash128.Compute(old.name + "|" + target.transform.position.ToString("F3", CultureInfo.InvariantCulture));
        return LocalMesh(key, meshes, () =>
        {
            var reshaped = Object.Instantiate(old);
            reshaped.vertices = vertices;
            var originalNormals = old.normals;
            reshaped.RecalculateNormals();
            var normal = reshaped.normals;
            if (originalNormals.Length == normal.Length)
            {
                for (int i = 0; i < normal.Length; i++)
                    if (!changed[i]) normal[i] = originalNormals[i];
                reshaped.normals = normal;
            }
            reshaped.RecalculateTangents();
            reshaped.RecalculateBounds();
            return reshaped;
        });
    }

    static Mesh LocalMesh(string key, Dictionary<string, Mesh> cache, Func<Mesh> create)
    {
        if (cache.TryGetValue(key, out var mesh)) return mesh;
        var path = Generated + Prefix + key + ".asset";
        mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh)
        {
            mesh = create();
            mesh.name = Prefix + key;
            AssetDatabase.CreateAsset(mesh, path);
        }
        cache.Add(key, mesh);
        return mesh;
    }
}
