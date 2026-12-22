using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    static int FitButcherWalkIn(Transform area,Transform[] all)
    {
        RemoveLegacyColdStock(area, all, false);

        var steel=RetailSurface("humid walk-in 304 brushed rails",new(.51f,.56f,.55f),.72f,.47f);
        var mount=new GameObject("walk-in carcass rails and washable drip channels").transform;
        mount.SetParent(area,false);
        int count=0;
        foreach(var x in new[]{-46.65f,-37.42f})
        {
            Vector3 head=new(x,2.53f,41.54f);
            MerchBox("mounted chilled overhead hook telescope",head,new(.085f,.074f,3.00f),steel,mount);
            foreach(float end in new[]{-1f,1f})
            {
                Vector3 brace=head+Vector3.forward*1.39f*end;
                MerchBox("suspended rod and bracket",brace+new Vector3(0,.112f,0),new(.045f,.23f,.046f),steel,mount);
                MerchBox("butcher wall rail top saddle",brace+new Vector3(0,.219f,0),new(.22f,.034f,.142f),steel,mount);
            }
            MerchBox("washable floor drip channel beneath suspended cuts",head+new Vector3(0,-2.473f,0),
                new(.44f,.030f,3.27f),steel,mount);
            for(int index=0;index<3;index++)
            {
                var p=head+new Vector3(0,-.19f,(index-1)*.91f);
                AddRailHook(p,steel,mount);
                float scale=index==2?.83f:1;
                var cut=new GameObject("hanging split primal cut with fat cap").transform;
                cut.SetParent(mount,false);cut.position=p-Vector3.up*.122f;
                int form=index;
                HandmadeProp("cut side of beef with broken hanging silhouette",PrimalSide(form),
                    cut.position,Vector3.one*scale,FreshPrimalMeatMaterial(form),cut);
                cut.rotation=Quaternion.Euler((index-1)*3,(x<-40?90:-90)+(index-1)*13,0);
                count++;
            }
        }
        return count;
    }

    static Material FreshPrimalMeatMaterial(int form)
    {
        string name = $"WalkInPrimalFinishV4_{form}";
        string path = "Assets/OutOfService/Generated/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;

        var leanPhoto = ReadPrimalLean();
        try
        {
            material = Mat(name, Color.white, 0f, .80f);
            material.SetTexture("_BaseMap", FinishTexture(name + "_Albedo", (u, v) =>
            {
                float a = v * Mathf.PI * 2f;
                float grain = PrimalFibres(u, a, form);
                float tone = Mathf.PerlinNoise(u * 7.1f + form * 5.2f, 8 + 2.1f * Mathf.Sin(a) - 2.8f * Mathf.Cos(a));
                float fat = PrimalFat(u, a, form);
                float bone = PrimalRibEnds(u, a, form);

                var dark = new Color(.34f, .063f, .057f).linear;
                var red = new Color(.63f, .194f, .159f).linear;
                Color lean = Color.Lerp(dark, red, tone * .64f + grain * .32f + .05f);
                if (leanPhoto)
                {
                    float photoV = .5f + Mathf.Sin(a + .16f * Mathf.Sin(u * 9)) * .46f;
                    Color photographed = leanPhoto.GetPixelBilinear(Mathf.Repeat(u * .91f + form * .24f, 1), photoV);
                    lean = Color.Lerp(lean, photographed * new Color(.94f, .80f, .76f, 1), .45f);
                }
                Color rind = Color.Lerp(new Color(.59f, .419f, .303f).linear,
                    new Color(.87f, .772f, .609f).linear, .24f + tone * .6f);
                Color boneFace = Color.Lerp(new Color(.57f, .42f, .34f).linear,
                    new Color(.76f, .692f, .57f).linear, grain);
                Color surface = Color.Lerp(Color.Lerp(lean, rind, fat), boneFace, bone * .85f);
                surface.a = Mathf.Lerp(.34f + grain * .23f, .51f + tone * .13f, fat) - bone * .13f;
                return surface;
            }));
            material.SetFloat("_SmoothnessTextureChannel", 1);
            material.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            FineRelief(material, name + "_Normal", (u, v) =>
            {
                float a = v * Mathf.PI * 2f;
                float fat = PrimalFat(u, a, form);
                return Mathf.Lerp(PrimalFibres(u, a, form) * .19f, PrimalFibres(u * .43f, a, form) * .093f, fat)
                    + fat * .054f + PrimalRibEnds(u, a, form) * .091f;
            }, .82f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
        finally
        {
            if (leanPhoto) Object.DestroyImmediate(leanPhoto);
        }
    }

    static Texture2D ReadPrimalLean()
    {
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/OutOfService/Art/Textures/fresh_food_material_atlas_v1.png");
        if (!atlas) return null;
        // Bake the project's lean beef quadrant into the new UV finish without changing its importer.
        var previous = RenderTexture.active;
        var temp = RenderTexture.GetTemporary(512, 512, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        try
        {
            Graphics.Blit(atlas, temp, new Vector2(.469f, .469f), new Vector2(.016f, .515f));
            RenderTexture.active = temp;
            var pixels = new Texture2D(512, 512, TextureFormat.RGBA32, false, true);
            pixels.ReadPixels(new Rect(0, 0, 512, 512), 0, 0);
            pixels.Apply(false);
            return pixels;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(temp);
        }
    }

    static float PrimalFibres(float u, float a, int form)
    {
        float around = Mathf.Sin(a) * .66f + Mathf.Cos(a) * .34f;
        float flow = Mathf.PerlinNoise(u * 6.2f + form * 8.3f, 10f + around * 4f);
        float longGrain = Mathf.PerlinNoise(u * 33 + flow * 3.7f, 91 + around * 115 + flow * 9.7f);
        float fine = Mathf.PerlinNoise(u * 122 + form * 7.4f, 18 + around * 230);
        return .73f * longGrain + .27f * fine;
    }

    static float PrimalFat(float u, float a, int form)
    {
        float angleOffset = form == 1 ? -.99f : form == 2 ? 1.13f : -.62f;
        float folds = Mathf.PerlinNoise(u * 15 + form * 2.1f, 9 + Mathf.Sin(a) * 3 + Mathf.Cos(a) * 2);
        float edge = Mathf.Cos(a + angleOffset + .18f * Mathf.Sin(u * 9 + form)) +
            .31f * (folds - .5f) + .093f * Mathf.Sin(u * 32 + a);
        float cap = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.59f, .91f, edge));
        float crease = Mathf.Abs(Mathf.Sin(9.1f * u + 2.5f * Mathf.Sin(a) + .72f * folds - .31f * form));
        float fleck = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.51f, .74f, PrimalFibres(u, a, form)));
        float connective = Mathf.Exp(-crease * 19f) * (.2f + .31f * folds);
        return Mathf.Clamp01(cap + connective + .3f * fleck * folds);
    }

    static float PrimalRibEnds(float u, float a, int form)
    {
        if (form != 1) return 0f;
        float length = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.24f, .35f, u)) *
            (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.66f, .76f, u)));
        float exposedEdge = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.51f, .89f, Mathf.Cos(a - 1.17f)));
        float curve = Mathf.Sin(a) * 1.12f + .39f * Mathf.Sin(u * 13f);
        float rib = Mathf.Pow(.5f + .5f * Mathf.Cos(u * 85f + curve), 11);
        return length * exposedEdge * rib;
    }

    static void AddRailHook(Vector3 p,Material steel,Transform mount)
    {
        var path=new Vector3[14];
        path[0]=new(0,.174f,0);
        path[1]=new(0,.026f,0);
        for(int i=2;i<path.Length;i++)
        {
            float a=Mathf.PI*(i-2)/11;
            path[i]=new(Mathf.Sin(a)*.048f,-.046f+.073f*Mathf.Cos(a),0);
        }
        var hook=new GameObject("butcher overhead hook mount").transform;
        hook.SetParent(mount,false);
        StockPiping("bent stainless hook beneath chilled rail","cold_room_pivoting_hook_v1",path,.009f,steel,hook);
        hook.position=p;
    }

    static Mesh PrimalSide(int form)
    {
        return MallMesh($"butcher_hanging_primal_v4_{form}", (vertices, uv, triangles) =>
        {
            // x offset, half width and half depth, from shank end to trimmed cut.
            Vector3[] profile = form switch
            {
                0 => new Vector3[] { new(-.04f,.059f,.050f), new(-.071f,.115f,.082f), new(-.056f,.248f,.139f),
                    new(.004f,.284f,.147f), new(.059f,.217f,.112f), new(.076f,.177f,.086f), new(.038f,.129f,.072f),
                    new(-.015f,.093f,.059f), new(-.028f,.073f,.042f) },
                1 => new Vector3[] { new(-.127f,.074f,.061f), new(-.106f,.127f,.083f), new(-.063f,.203f,.098f),
                    new(-.012f,.253f,.093f), new(.033f,.269f,.079f), new(.056f,.237f,.068f), new(.081f,.195f,.061f),
                    new(.100f,.132f,.052f), new(.061f,.069f,.041f) },
                _ => new Vector3[] { new(-.045f,.082f,.060f), new(-.032f,.122f,.083f), new(-.049f,.164f,.114f),
                    new(-.033f,.199f,.129f), new(.008f,.228f,.129f), new(.035f,.230f,.114f), new(.067f,.193f,.105f),
                    new(.072f,.151f,.087f), new(.035f,.113f,.075f) }
            };
            float length = form == 0 ? 1.38f : form == 1 ? 1.31f : 1.22f;
            const int rings = 56, sides = 56, stride = sides + 1;
            for (int row = 0; row <= rings; row++)
            {
                float f = row / (float)rings;
                float progress = f * (profile.Length - 1);
                int i = Mathf.Min(Mathf.FloorToInt(progress), profile.Length - 2);
                Vector3 section = Vector3.Lerp(profile[i], profile[i + 1], Mathf.SmoothStep(0, 1, progress - i));
                float leanOffset = Mathf.Sin(f * 5 + form * .86f) * .021f;
                for (int side = 0; side <= sides; side++)
                {
                    float turn = side / (float)sides, a = turn * Mathf.PI * 2f;
                    float x = Mathf.Cos(a), z = Mathf.Sin(a);
                    float bevel = form == 2 ? .62f : .82f;
                    float xProfile = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), bevel);
                    float zProfile = Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), bevel);
                    float lobe = 1 + .079f * Mathf.Sin(a * 3 + f * 9 + form) + .044f * Mathf.Cos(a * 5 - f * 17);
                    float surface = Mathf.PerlinNoise(f * 23 + form, 6 + x * 4 + z * 4) - .5f;
                    float cut = Mathf.Pow(Mathf.Clamp01((f - .80f) / .20f), 2);
                    float endWedge = cut * (.046f * x + .032f * z + .015f * Mathf.Sin(a * 5 + form));
                    float bone = PrimalRibEnds(f, a, form) * .012f;
                    float rind = PrimalFat(f, a, form) * .010f;
                    vertices.Add(new Vector3(section.x + xProfile * (section.y * lobe + surface * .012f + rind),
                        -f * length + endWedge,
                        leanOffset + zProfile * (section.z * lobe + surface * .015f + rind + bone)));
                    uv.Add(new Vector2(f, turn));
                    if (row == rings || side == sides) continue;
                    int vi = row * stride + side;
                    triangles.AddRange(new[] { vi, vi + 1, vi + stride, vi + 1, vi + stride + 1, vi + stride });
                }
            }

            // Separate planar cut faces keep a crisp edge at the ends.
            foreach (int ring in new[] { 0, rings })
            {
                bool top = ring == 0;
                int edge = vertices.Count;
                Vector3 center = Vector3.zero;
                for (int side = 0; side <= sides; side++)
                {
                    Vector3 point = vertices[ring * stride + side];
                    vertices.Add(point);
                    uv.Add(new Vector2(top ? .12f : .87f, side / (float)sides));
                    if (side < sides) center += point / sides;
                }
                int cap = vertices.Count;
                vertices.Add(center);
                uv.Add(new Vector2(top ? .27f : .74f, .51f));
                for (int side = 0; side < sides; side++)
                    triangles.AddRange(top ? new[] { cap, edge + side + 1, edge + side } :
                        new[] { cap, edge + side, edge + side + 1 });
            }
        });
    }

    static void ConfigureWalkInAir(ParticleSystem system, float x, float opacity = 1f)
    {
        const string path = "Assets/OutOfService/Generated/ButcherWalkInColdAir.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            var shader = Shader.Find("OutOfService/Walk-in Cold Mist");
            if (!shader) throw new InvalidOperationException("Missing walk-in cold mist shader.");
            material = new Material(shader) { name = "ButcherWalkInColdAir" };
            AssetDatabase.CreateAsset(material, path);
        }

        system.transform.position = new Vector3(x, .36f, 39.85f);
        var main = system.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.8f, 5.2f);
        main.startSpeed = 0;
        main.startSize3D = true;
        main.startSizeX = new ParticleSystem.MinMaxCurve(.54f, 1.38f);
        main.startSizeY = new ParticleSystem.MinMaxCurve(.18f, .45f);
        main.startSizeZ = 1;
        main.startRotation = new ParticleSystem.MinMaxCurve(-.14f, .14f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(.92f, .98f, 1, .11f * opacity),
            new Color(.92f, .98f, 1, .30f * opacity));
        main.maxParticles = 48;

        var emission = system.emission;
        emission.rateOverTime = 8;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(2.04f, .105f, .58f);

        var flow = system.velocityOverLifetime;
        flow.enabled = true;
        flow.space = ParticleSystemSimulationSpace.World;
        flow.x = new ParticleSystem.MinMaxCurve(-.074f, .074f);
        flow.y = new ParticleSystem.MinMaxCurve(-.046f, -.019f);
        flow.z = new ParticleSystem.MinMaxCurve(-.37f, -.17f);

        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .56f, 1, 1.42f));

        var dissolve = system.colorOverLifetime;
        dissolve.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.93f, .26f),
                new GradientAlphaKey(.71f, .56f), new GradientAlphaKey(0, 1) });
        dissolve.color = new ParticleSystem.MinMaxGradient(fade);

        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.alignment = ParticleSystemRenderSpace.View;
        renderer.maxParticleSize = .24f;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
    }

    static void RemoveLegacyColdStock(Transform area,Transform[] all,bool keepRacks)
    {
        float x=keepRacks?-27f:-42f;
        bool StockFacings(Vector3 point)
        {
            float railDistance=Mathf.Abs(Mathf.Abs(point.x-x)-4.7f);
            bool caseRows=point.z>39.93f && point.z<43.30f && railDistance<.54f &&
                ((point.y>.695f && point.y<1.095f)||(point.y>1.645f && point.y<2.045f));
            bool rack=point.z>39.90f && point.z<43.37f && railDistance<1.31f &&
                point.y>.63f && point.y<2.16f;
            return keepRacks?caseRows:rack;
        }

        var batches=all.Where(n=>n && n.name.Contains(" sector ",StringComparison.Ordinal)).ToArray();
        ClipStoredTriangles(batches,keepRacks?"SeafoodColdRoomCrates":"ButcherWalkInCleared",StockFacings,_=>true);
        var old=area.GetComponentsInChildren<Transform>(true).Where(n=>
            n.position.z>39.92f && n.position.z<43.3f &&
            (n.name=="ventilated washable stock crate" ||
             n.name.StartsWith("cold stock ",StringComparison.Ordinal) ||
             (!keepRacks && (n.name.Contains("walk-in metal shelf",StringComparison.Ordinal) ||
                            n.name=="walk-in rack upright")))).ToArray();
        foreach(var node in old)if(node)Object.DestroyImmediate(node.gameObject);
    }

    static int FitSeafoodRoom(Transform area,Transform[] all)
    {
        RemoveLegacyColdStock(area, all, true);
        int count=0;
        var display=new GameObject("whole chilled fish in glass-free counter trays").transform;
        display.SetParent(area,false);
        var wells=area.GetComponentsInChildren<MeshFilter>(true)
            .Where(n=>n.name=="sculpted packed crushed ice surface" && n.sharedMesh).OrderBy(n=>n.transform.position.x).ToArray();
        foreach(var well in wells)
        {
            var old=well.GetComponent<MeshCollider>();
            var surface=old?old:well.gameObject.AddComponent<MeshCollider>();
            surface.sharedMesh=well.sharedMesh;
            Physics.SyncTransforms();
            for(int cluster=0;cluster<3;cluster++)
            {
                Vector3 start=well.transform.position+new Vector3((cluster-1)*1.38f,1.6f,.61f);
                if(!surface.Raycast(new Ray(start,Vector3.down),out var hit,2.0f))continue;
                for(int i=0;i<3;i++)
                {
                    var p=hit.point+new Vector3((i-1)*.15f,.022f,(i-1)*.103f);
                    RetailWholeCatch(p,(cluster%2==0?14:-32)+(i-1)*13, i%2==0?.31f:.25f, i%3,display);
                    count++;
                }
            }
            if(!old)Object.DestroyImmediate(surface);
        }

        MergeMapStock(display,"whole_fish_service_stock");
        return count + ApplySeafoodWalkInUpgrade(area);
    }

    static void RetailWholeCatch(Vector3 p,float yaw,float length,int type,Transform parent)
    {
        var group=new GameObject(type==1?"small coastal bream on ice":"whole silver-backed fish on ice").transform;
        group.SetParent(parent,false);group.position=p;
        var shell=FishSkin();
        var fin=RetailSurface("whole catch translucent blue-grey fin",new(.39f,.49f,.47f),.14f,.32f);
        var eye=RetailSurface("wet graphite fish pupil",new(.062f,.076f,.062f),.30f,.51f);
        float depth=length*(type==1?.30f:.201f);
        HandmadeProp("shaped slick skin on whole chilled fish",FreshMesh(true,type),p,
            new(length,length*(type==1?.84f:.55f),depth),shell,group);
        var tail=p+Vector3.right*(length*.45f);
        HandmadeProp("open forked tail and rolled fork ends",FishFin(true),tail,
            Vector3.one*(length*.235f),fin,group);
        var head=p+new Vector3(-length*.376f,.009f,depth*.256f);
        Decor("rounded reflective eye",PrimitiveType.Sphere,head,Vector3.one*(length*.034f),eye,group);
        group.rotation=Quaternion.Euler(0,yaw,0);
    }

    static int ClipStoredTriangles(IEnumerable<Transform> nodes,string stamp,Func<Vector3,bool> contains,Func<Material,bool> valid)
    {
        int result=0;
        foreach(var node in nodes)
        {
            if(!node.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.sharedMaterial ||
                !valid(renderer.sharedMaterial) || !node.TryGetComponent<MeshFilter>(out var filter))continue;
            var mesh=filter.sharedMesh;
            if(!mesh || !mesh.isReadable || mesh.subMeshCount!=1)continue;
            var mask=mesh.vertices.Select(v=>contains(node.TransformPoint(v))).ToArray();
            if(!mask.Any(x=>x))continue;
            var triangles=mesh.GetTriangles(0);
            var keep=new List<int>(triangles.Length);
            for(int i=0;i<triangles.Length;i+=3)
            {
                int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                if(mask[a]&&mask[b]&&mask[c])continue;
                keep.Add(a);keep.Add(b);keep.Add(c);
            }
            if(keep.Count==triangles.Length)continue;
            if(keep.Count==0)
            {
                Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(filter);
                result++;
                continue;
            }
            var next=Object.Instantiate(mesh);
            next.SetTriangles(keep,0,false);next.RecalculateBounds();
            filter.sharedMesh=SaveDepartmentMesh(stamp+"_"+mesh.name,next);
            result++;
        }
        return result;
    }
}
