using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    internal static int ApplySeafoodWalkInUpgrade(Transform area)
    {
        var vapour = area.root.GetComponentsInChildren<ParticleSystem>(true)
            .SingleOrDefault(p => p.name == "수산 walk-in cold vapour");
        if (vapour) ConfigureWalkInAir(vapour, -27f, 1.35f);
        if (area.Find("Walk-in catch on ice and sorted shellfish")) return 0;
        var oldDisplay = area.Find("whole chilled fish in glass-free counter trays");
        if (oldDisplay)
        {
            var oldProps = oldDisplay.GetComponentsInChildren<MeshFilter>(true);
            bool InWalkIn(Vector3 p) => p.z > 40f && p.z < 43.4f && Mathf.Abs(p.x + 27f) > 3.4f;
            foreach (var prop in oldProps.Where(p => InWalkIn(p.transform.position)).ToArray())
                Object.DestroyImmediate(prop.gameObject);
            ClipStoredTriangles(oldProps.Where(p => p).Select(p => p.transform), "SeafoodRetailCounterOnlyV4",
                InWalkIn, _ => true);
        }

        var stock = new GameObject("Walk-in catch on ice and sorted shellfish").transform;
        stock.SetParent(area, false);
        var pale = ProductFinish("seafood icy blue washable landing bin", new(.65f,.76f,.80f), .38f, "Polymer");
        var enamel = ProductFinish("seafood navy drainage tray", new(.12f,.23f,.29f), .34f, "Polymer");
        var ice = RetailSurface("wet crushed seafood ice with a blue-grey core", new(.48f,.62f,.65f), .03f,.51f);
        var shell = RetailSurface("seafood closed cockle ridged grey shell", new(.36f,.29f,.23f), .05f,.49f);
        var darkShell = RetailSurface("seafood blue-black mussel shell", new(.09f,.12f,.16f), .10f,.65f);
        var shrimp = RetailSurface("seafood cold shrimp pink shell", new(.66f,.34f,.28f), .04f,.58f);
        var fin = RetailSurface("seafood soft grey translucent fins",new(.29f,.40f,.43f),.03f,.48f);
        var iris = RetailSurface("seafood silver iris",new(.62f,.61f,.49f),.13f,.58f);
        var pupil = RetailSurface("seafood wet pupils",new(.043f,.047f,.050f),.03f,.82f);
        var catchMeshes = Enumerable.Range(0, 3).Select(ChilledFishBody).ToArray();
        var catchSkins = Enumerable.Range(0, 3).Select(ChilledFishFinish).ToArray();
        var eyePrototype = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        var eyeMesh = eyePrototype.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(eyePrototype);
        var beds = new List<(Vector3 position, int variety)>();
        for (int side = -1; side <= 1; side += 2)
        {
            float x = -27f + side * 4.68f;
            beds.Add((new(x,.75f,40.56f),side < 0 ? 0 : 1));
            beds.Add((new(x,.75f,41.69f),side < 0 ? 3 : 4));
            beds.Add((new(x,.75f,42.74f),side < 0 ? 2 : 0));
            beds.Add((new(x,1.70f,40.64f),side < 0 ? 4 : 3));
            beds.Add((new(x,1.70f,41.76f),side < 0 ? 1 : 2));
            beds.Add((new(x,1.70f,42.74f),side < 0 ? 2 : 0));
        }

        int pieces = 0;
        for (int bin = 0; bin < beds.Count; bin++)
        {
            var (p, kind) = beds[bin];
            var tray = new GameObject(kind < 3 ? "Whole fish in iced landing tray" :
                kind == 3 ? "Chilled head-on shrimp" : "Sorted cockles and mussels").transform;
            tray.SetParent(stock, false);
            tray.position = p;
            tray.rotation = Quaternion.Euler(0, (bin % 3 - 1) * 3f, 0);
            var trayShell = HandmadeProp("Rounded food-safe tray with rolled rim", ProduceShell(false,false),
                p,new(.76f,.152f,.86f),bin % 3 == 0 ? enamel : pale,tray);
            trayShell.transform.rotation = tray.rotation;
            var bed = HandmadeProp("Broken crushed ice chips", ChilledIceBed(bin % 3),p + Vector3.up * .066f,
                Vector3.one, ice, tray);
            bed.transform.rotation = tray.rotation;
            int count = kind < 3 ? 5 : kind == 3 ? 11 : 15;
            for (int i = 0; i < count; i++)
            {
                float scatter = Mathf.Sin((bin * 23 + i * 9) * 1.73f);
                if (kind < 3)
                {
                    Vector3 local = new(scatter * .074f, .145f + (i % 2) * .014f, (i - 2) * .127f);
                    float length = (kind == 1 ? .45f : .54f) + scatter * .054f;
                    float flip = (i + bin) % 3 == 0 ? 180f : 0;
                    var fish = new GameObject("Iced whole fish with gill, fins and eye").transform;
                    fish.SetParent(tray, false);
                    fish.localPosition = local;
                    fish.localRotation = Quaternion.Euler(0, flip + scatter * 12f, 0);
                    void Part(string name, Mesh mesh, Vector3 offset, Vector3 size, Material material, float yaw = 0f)
                    {
                        var part = HandmadeProp(name, mesh, fish.TransformPoint(offset * length), size * length, material,fish);
                        part.transform.rotation = fish.rotation * Quaternion.Euler(0,yaw,0);
                        part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                    }
                    Part("Wet overlap scale and gill surface", catchMeshes[kind], Vector3.zero,Vector3.one,catchSkins[kind]);
                    Part("Forked tail", FishFin(true), new(.452f,0,0),new(.225f,.19f,kind == 1 ? .255f : .21f),fin);
                    Part("Pectoral fin", FishFin(false), new(-.22f,.061f,.018f),new(.22f,.20f,.18f),fin,-16);
                    Part("Iris", eyeMesh, new(-.405f,.039f,.035f), new(.055f,.028f,.052f), iris);
                    Part("Pupil", eyeMesh, new(-.407f,.053f,.035f), new(.028f,.013f,.028f), pupil);
                }
                else
                {
                    float x = (i % 3 - 1) * .182f + scatter*.033f;
                    float z = (i / 3 - 1.7f) * .145f + scatter*.041f;
                    bool mussel = kind == 4 && i % 3 == 0;
                    var model = kind == 3 ? ChilledShrimp() : ShellfishClosed(mussel);
                    float scale = (kind == 3 ? .12f : .097f) + scatter * .021f;
                    var prop = HandmadeProp(kind == 3 ? "Jointed curled shrimp" : mussel ? "Closed mussel" : "Ribbed cockle",
                        model, tray.TransformPoint(new(x,.103f + (i%3)*.015f,z)), Vector3.one*scale,
                        kind == 3 ? shrimp : mussel ? darkShell : shell,tray);
                    prop.transform.rotation = tray.rotation * Quaternion.Euler(5 + scatter*17f, i * 87 + bin*17, scatter*15f);
                    prop.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
                pieces++;
            }
        }
        // Batch by rack so the opposite wall can still be culled.
        var trays = stock.Cast<Transform>().ToArray();
        for (int rack=0; rack<2; rack++)
        {
            var batch = new GameObject(rack == 0 ? "West rack seafood stock" : "East rack seafood stock").transform;
            batch.SetParent(stock, false);
            foreach (var item in trays.Where(t => (t.position.x < -27f) == (rack == 0)))
                item.SetParent(batch, true);
            MergeMapStock(batch,"walk_in_catch_v4_" + rack);
        }
        return pieces;
    }

    static Mesh ChilledFishBody(int species)
    {
        return MallMesh("walk_in_whole_fish_v4_" + species, (v,u,t) =>
        {
            float[] breadth = species == 1
                ? new[] {.008f,.091f,.171f,.215f,.208f,.147f,.075f,.025f,.013f}
                : species == 2
                    ? new[] {.006f,.061f,.112f,.144f,.138f,.103f,.055f,.021f,.009f}
                    : new[] {.007f,.067f,.112f,.132f,.116f,.096f,.055f,.023f,.012f};
            float[] part = { -.50f,-.41f,-.30f,-.15f,.02f,.18f,.32f,.423f,.49f };
            const int rings = 32, around = 20;
            for (int i = 0; i <= rings; i++)
            {
                float f = i / (float)rings;
                float sample = f * (breadth.Length - 1);
                int index = Mathf.Min((int)sample,breadth.Length - 2);
                float width = Mathf.Lerp(breadth[index],breadth[index+1],sample-index);
                float x = Mathf.Lerp(part[index],part[index+1],sample-index);
                for (int j = 0; j <= around; j++)
                {
                    float turn = j / (float)around;
                    float angle = turn * Mathf.PI * 2f;
                    float side = Mathf.Sin(angle), flank = Mathf.Cos(angle);
                    float operculum = Mathf.Exp(-Mathf.Pow((f-.23f-side*.026f)*42f,2))*.012f;
                    v.Add(new(x,flank * (width*(species==1?.48f:.62f)+operculum),
                        width * side + .023f*Mathf.Sin(f * (4.3f+species))));
                    u.Add(new(f,turn));
                    if(i < rings && j < around)
                    {
                        int k = i*(around+1)+j;
                        t.AddRange(new[] { k,k+1,k+around+1,k+1,k+around+2,k+around+1 });
                    }
                }
            }
            for(int j=1;j<around-1;j++)
            {
                int end=rings*(around+1);
                t.AddRange(new[] {0,j+1,j,end,end+j,end+j+1});
            }
        });
    }

    static Material ChilledFishFinish(int species)
    {
        var finish = RetailSurface("WalkInFishSkinV4_" + species,Color.white,.14f,.68f);
        if (finish.mainTexture) return finish;
        float Gill(float u,float v) => Mathf.Exp(-Mathf.Pow((u-.231f-.026f*Mathf.Sin(v*2*Mathf.PI))*95,2));
        float Scale(float u,float v)
        {
            float row = v * (species == 1 ? 22f : 28f);
            float shifted = u * (species == 1 ? 34f : 48f) + (Mathf.FloorToInt(row) & 1)*.5f;
            float lateral = Mathf.Repeat(row,1)-.5f;
            float edge = Mathf.Repeat(shifted + .70f*lateral*lateral,1);
            return Mathf.SmoothStep(0,.45f,edge) * (1-Mathf.SmoothStep(.84f,1,edge)) *
                Mathf.SmoothStep(.19f,.30f,u) * (1-Mathf.SmoothStep(.89f,.99f,u));
        }
        finish.mainTexture = FinishTexture("WalkInFishSkinV4_Albedo_" + species, (u,v) =>
        {
            float cross = Mathf.Sin(v*2*Mathf.PI);
            float back = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,.90f,cross));
            Color light = species == 1 ? new(.67f,.59f,.56f) : new(.62f,.70f,.69f);
            Color dark = species == 1 ? new(.41f,.23f,.21f) : species == 2
                ? new(.11f,.19f,.22f) : new(.085f,.245f,.26f);
            float wave = Mathf.Sin(u*123 + Mathf.Sin(v*19)*2.4f);
            float mackerel = species == 0 ? Mathf.SmoothStep(.12f,.91f,wave)*back*.44f : 0;
            float mottled = Mathf.PerlinNoise(u*62+species*8,v*46)*.13f;
            float mouth = Mathf.Exp(-Mathf.Pow((u-.04f-.026f*Mathf.Cos(v*6.28f))*82,2))*.26f;
            float sheen = Mathf.Exp(-Mathf.Pow((cross+.06f)*4.1f,2))*.09f;
            var c = Color.Lerp(light,dark,back).linear * (.84f + Scale(u,v)*.19f + mottled - mackerel);
            return Color.Lerp(c,new Color(.29f,.19f,.18f).linear, Mathf.Clamp01(Gill(u,v)*.52f+mouth)) +
                new Color(sheen,sheen,sheen,0);
        });
        FineRelief(finish,"WalkInFishSkinV4_Normal_" + species,
            (u,v) => Scale(u,v)*.33f - Gill(u,v)*.21f + Mathf.PerlinNoise(u*90,v*79)*.041f,.87f);
        return finish;
    }

    static Mesh ChilledIceBed(int variant)
    {
        return MallMesh("walk_in_crushed_seafood_ice_v5_" + variant, (v,u,t) =>
        {
            for (int i = 0; i < 90; i++)
            {
                float jitter = Mathf.Sin((i+variant*93)*13.719f);
                Vector3 center = new((i%9-4)*.063f + jitter*.025f,.018f,(i/9-4.5f)*.074f + Mathf.Cos(i*7f)*.028f);
                float radius = .022f + (jitter+1)*.011f;
                Vector3 apex = center + new Vector3(jitter*.022f,radius*.78f,0);
                for (int side=0;side<5;side++)
                {
                    Vector3 Edge(int s)
                    {
                        float a = s*(2*Mathf.PI/5) + jitter;
                        return center + new Vector3(Mathf.Cos(a)*radius, -.013f + Mathf.Sin(s*4+i)*.011f, Mathf.Sin(a)*radius);
                    }
                    int k=v.Count;
                    v.AddRange(new[] {apex,Edge(side+1),Edge(side)});
                    u.AddRange(new[] {Vector2.up,Vector2.right,Vector2.zero});
                    t.AddRange(new[] {k,k+1,k+2});
                }
            }
        });
    }

    static Mesh ChilledShrimp()
    {
        return MallMesh("walk_in_curled_shrimp_v4",(v,u,t) =>
        {
            const int segments = 21, sides = 11;
            for (int j=0;j<=segments;j++)
            {
                float f=j/(float)segments, arc=f*3.88f-.73f;
                float radius=Mathf.Lerp(.27f,.080f,f) * (.93f+.07f*Mathf.Cos(f*45));
                for (int i=0;i<=sides;i++)
                {
                    float a=i/(float)sides*Mathf.PI*2;
                    float outside=(.46f + Mathf.Cos(a)*radius);
                    v.Add(new(Mathf.Cos(arc)*outside,Mathf.Sin(a)*radius*.63f,Mathf.Sin(arc)*outside));
                    u.Add(new(f,i/(float)sides));
                    if(j<segments && i<sides)
                    {
                        int k=j*(sides+1)+i;
                        t.AddRange(new[]{k,k+1,k+sides+1,k+1,k+sides+2,k+sides+1});
                    }
                }
            }
            for(int i=1;i<sides-1;i++)t.AddRange(new[]{0,i,i+1, segments*(sides+1),segments*(sides+1)+i+1,segments*(sides+1)+i});
            var end = new Vector3(Mathf.Cos(3.15f)*.46f,0,Mathf.Sin(3.15f)*.46f);
            FinishQuad(v,u,t,end+new Vector3(.07f,0,.02f),end+new Vector3(-.06f,.02f,-.10f),
                end+new Vector3(-.21f,.02f,.18f),end+new Vector3(-.02f,.04f,.15f));
        });
    }

    static Mesh ShellfishClosed(bool mussel)
    {
        return MallMesh("walk_in_closed_bivalve_v4_" + mussel,(v,u,t) =>
        {
            const int rows=16, sides=30;
            for(int j=0;j<=rows;j++)
            {
                float f=j/(float)rows, phi=(f-.5f)*Mathf.PI;
                for(int i=0;i<=sides;i++)
                {
                    float turn=i/(float)sides, a=turn*2*Mathf.PI;
                    float ridge=1+(mussel?.039f:.107f)*Mathf.Cos(a*15);
                    float shellRadius=(.5f + .047f*Mathf.Cos(a))*Mathf.Cos(phi);
                    v.Add(new(Mathf.Cos(a)*shellRadius*ridge*(mussel?1.17f:1f),Mathf.Sin(phi)*.24f,
                        Mathf.Sin(a)*shellRadius*ridge*(mussel?.57f:.88f)));
                    u.Add(new(turn,f));
                    if(j<rows && i<sides)
                    {
                        int k=j*(sides+1)+i;
                        t.AddRange(new[]{k,k+sides+1,k+1,k+1,k+sides+1,k+sides+2});
                    }
                }
            }
        });
    }
}
