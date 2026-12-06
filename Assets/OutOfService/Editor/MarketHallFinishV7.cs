using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static partial class MarketPrototypeBuilderV7
{
    const string HallFinish = "Three-floor retail surface and circulation finish";

    internal static void FinishMarketHall(Transform market)
    {
        if (market.Find(HallFinish)) return;
        var nodes = market.GetComponentsInChildren<Transform>(true);
        var work = new GameObject(HallFinish).transform;
        work.SetParent(market, false);
        int floorSections = FinishCirculationSurfaces(nodes);
        var frame = ProductFinish("mall dark powdercoat fittings", new(.19f,.21f,.19f), .34f, "Enamel");
        var satin = ProductFinish("aged satin stainless public fittings", new(.50f,.52f,.50f), .46f, "Steel");
        var oak = OakVeneer(new(.44f,.32f,.21f));
        int seats = PlaceMallColumnSeats(nodes, work, satin, frame, oak);
        int cabinets = FitStorefrontThresholds(nodes, work, satin);

        // Isolated pools over architectural features give the eye a destination
        // from each aisle. Their housings remain visible exactly at the source.
        AddAislePractical(work, "B1 north tenant junction", new(-2.8f,-1.24f,12.7f), new(1.2f,-4.71f,13.9f),
            2.06f, new(.98f,.84f,.67f), 16.5f, 8.3f, 84f, frame, satin);
        AddAislePractical(work, "B1 stock passage grille", new(-27.1f,-1.25f,2.4f), new(-31.2f,-3.58f,4.1f),
            1.36f, new(.80f,.89f,.86f), 12f, 7.9f, 73f, frame, satin);
        AddAislePractical(work, "1F dry grocery cross aisle", new(-8.55f,4.27f,-5.65f), new(-7.6f,.83f,-3.2f),
            2.38f, new(.94f,.94f,.86f), 18f, 8.3f, 86f, frame, satin);
        AddAislePractical(work, "1F bakery queue", new(-32.2f,3.86f,-17.55f), new(-35.1f,.95f,-19.18f),
            1.94f, new(1f,.82f,.62f), 18f, 8.2f, 80f, frame, satin);
        AddAislePractical(work, "2F rear apparel table", new(-40.8f,8.94f,20.1f), new(-42.6f,5.85f,21.1f),
            1.88f, new(1f,.87f,.70f), 17f, 7.2f, 77f, frame, satin);
        AddAislePractical(work, "2F fitting frontage", new(-31.4f,8.95f,28.3f), new(-33.7f,7.32f,30.5f),
            1.56f, new(.96f,.84f,.71f), 11f, 6.4f, 71f, frame, satin);
        Debug.Log($"Aisle fit: {floorSections} architectural floor sections, {seats} column waiting seats, {cabinets} tenant thresholds.");
    }

    static int FinishCirculationSurfaces(Transform[] nodes)
    {
        int count = 0;
        foreach (var node in nodes)
        {
            int kind = CircuitFloorKind(node.name);
            if (kind < 0 || !node.TryGetComponent<MeshRenderer>(out var renderer)) continue;
            var size = renderer.bounds.size;
            if (size.x < .3f || size.z < .3f || size.y > .08f) continue;

            var material = new Material(CircuitFloorMaterial(kind));
            material.name = "continuous public floor - " + node.name;
            float repeat = kind == 0 ? 2.4f : kind == 1 ? 2.4f : 1.8f;
            var dimensions = new Vector2(size.x/repeat,size.z/repeat);
            var minimum = renderer.bounds.min;
            var offset = new Vector2(Mathf.Repeat(minimum.x/repeat,1),Mathf.Repeat(minimum.z/repeat,1));
            foreach (var property in new[]{ "_BaseMap", "_BumpMap", "_MetallicGlossMap" })
            {
                material.SetTextureScale(property,dimensions);
                material.SetTextureOffset(property,offset);
            }
            renderer.sharedMaterial = material;
            count++;
        }
        return count;
    }

    static int CircuitFloorKind(string name)
    {
        if (name == "B1 central mall concourse") return 0;
        if (name is "1F east main loop" or "1F west main loop" or "1F rear main loop"
            or "1F centre cross aisle" or "1F front customer concourse") return 1;
        if (name is "2F front fashion concourse" or "2F west fashion promenade" or "2F east fashion promenade"
            or "2F rear fashion cross aisle" or "2F front atrium connection") return 2;
        return -1;
    }

    static Material CircuitFloorMaterial(int kind)
    {
        string key = "MapWideFloorV1_" + kind;
        var tint = kind == 0 ? new Color(.71f,.65f,.56f) : kind == 1 ? new Color(.75f,.73f,.68f) : new Color(.67f,.63f,.58f);
        var mat = RetailSurface(key,tint,0,.52f);
        if (mat.mainTexture) return mat;

        float Joint(float u, float v)
        {
            int rows=kind==2?6:4;
            float row=Mathf.Floor(v*rows);
            float x=Mathf.Repeat(u*4+(kind==2 && (int)row%2==1 ? .5f : 0),1);
            float y=Mathf.Repeat(v*rows,1);
            float dx=Mathf.Min(x,1-x)*.15f;
            float dy=Mathf.Min(y,1-y)*.15f;
            return Mathf.SmoothStep(0,1,Mathf.InverseLerp(.0006f,.0019f,Mathf.Min(dx,dy)));
        }

        mat.mainTexture=FinishTexture(key+"_Base",(u,v)=>{
            float size=kind==2?140:180;
            float grit=Mathf.PerlinNoise(u*size+3,v*size+13);
            float cloud=Mathf.PerlinNoise(u*15+7,v*14+11);
            float vein=Mathf.PerlinNoise(u*16+47,v*52+4);
            float tone=.71f+cloud*.14f+grit*.055f;
            if(kind==0)tone-=.24f*Mathf.Pow(grit,7);
            if(kind==2)tone-=.09f*Mathf.Pow(vein,3);
            float tile=.95f+.09f*Mathf.PerlinNoise(Mathf.Floor(u*4)*3.33f,Mathf.Floor(v*(kind==2?6:4))*2.6f);
            return Color.Lerp(new(.265f,.248f,.217f,1),new(tone*tile,tone*tile,tone*tile,1),Joint(u,v));
        });
        mat.SetTexture("_BumpMap",FinishTexture(key+"_GroutNormal",(u,v)=>{
            const float d=1f/512;
            Vector3 normal=new(Joint(u-d,v)-Joint(u+d,v),Joint(u,v-d)-Joint(u,v+d),1.9f);
            normal.Normalize();
            return new(normal.x*.5f+.5f,normal.y*.5f+.5f,normal.z*.5f+.5f,1);
        }));
        mat.SetFloat("_BumpScale",.73f);
        mat.EnableKeyword("_NORMALMAP");
        mat.SetTexture("_MetallicGlossMap",FinishTexture(key+"_Polish",(u,v)=>{
            float scuff=Mathf.PerlinNoise(u*8+19,v*89+29);
            return new(0,0,0,Mathf.Lerp(.17f,.66f-scuff*.15f,Joint(u,v)));
        }));
        mat.SetFloat("_Smoothness",.93f);
        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        return mat;
    }

    static int PlaceMallColumnSeats(Transform[] nodes, Transform work, Material satin, Material frame, Material oak)
    {
        int seats=0;
        foreach(var column in nodes.Where(node=>node.name=="B1 column" &&
            Mathf.Abs(node.position.x)<.05f && (Mathf.Abs(node.position.z-10)<.05f || Mathf.Abs(node.position.z-30)<.05f)))
        {
            float sign=column.position.z<20?-1:1;
            Vector3 foot=new(sign*1.015f,-5,column.position.z+.22f);
            // A real obstruction must fit wholly outside the two clear aisle lines.
            Physics.SyncTransforms();
            if (Physics.CheckBox(foot+new Vector3(0,.34f,0),new(.38f,.30f,.95f),Quaternion.identity,
                ~0,QueryTriggerInteraction.Ignore)) continue;
            var group=new GameObject("column waiting seat with concealed anchors").transform;
            group.SetParent(work,false);
            group.SetPositionAndRotation(foot,Quaternion.Euler(0,sign*90,0));
            Vector3 At(float x,float y,float z) => group.TransformPoint(new(x,y,z));

            var seat=HandmadeProp("rounded solid bench slats",MallMesh("mall_waiting_seat_oak_v1",(v,u,t)=>{
                for(int slat=0;slat<5;slat++)
                    FinishCuboid(v,u,t,new(0,.439f,(slat-2)*.098f),new(1.85f,.043f,.086f));
                for(int slat=0;slat<3;slat++)
                    FinishCuboid(v,u,t,new(0,.632f+slat*.119f,.239f+slat*.011f),new(1.85f,.105f,.035f));
            }),foot,Vector3.one,oak,group);
            seat.transform.rotation=group.rotation;
            var collision=seat.AddComponent<BoxCollider>();
            collision.center=new(0,.385f,0);
            collision.size=new(1.87f,.77f,.59f);
            var legs=HandmadeProp("cast folded bench legs and underside flange",MallMesh("mall_waiting_seat_leg_v1",(v,u,t)=>{
                foreach(float x in new[]{-.66f,.66f})
                {
                    FinishCuboid(v,u,t,new(x,.214f,-.02f),new(.047f,.428f,.40f));
                    FinishCuboid(v,u,t,new(x,.018f,-.02f),new(.20f,.036f,.44f));
                    FinishCuboid(v,u,t,new(x,.59f,.262f),new(.047f,.45f,.042f));
                }
                FinishCuboid(v,u,t,new(0,.365f,.13f),new(1.57f,.051f,.035f));
            }),foot,Vector3.one,frame,group);
            legs.transform.rotation=group.rotation;
            foreach(float x in new[]{-.72f,.72f})
                foreach(float z in new[]{-.17f,.17f})
                {
                    var stud=Decor("seat floor anchor bolt",PrimitiveType.Cylinder,At(x,.038f,z),new(.016f,.007f,.016f),satin,group);
                    stud.transform.rotation=group.rotation;
                }
            seats++;
        }
        return seats;
    }

    static int FitStorefrontThresholds(Transform[] nodes, Transform work, Material metal)
    {
        int count=0;
        foreach(var tenant in nodes.Where(node=>node.name.StartsWith("B1 tenant - ",StringComparison.Ordinal)))
        {
            var guide=new GameObject(tenant.name+" threshold trim").transform;
            guide.SetParent(work,false);
            guide.SetPositionAndRotation(tenant.position,tenant.rotation);
            var trim=HandmadeProp("extruded storefront sill channels and drainage ribs",
                MallMesh("B1_shopfront_sill_and_drain_v1",(v,u,t)=>{
                    for(int face=-1;face<=1;face+=2)
                    {
                        float z=.039f*face;
                        FinishCuboid(v,u,t,new(0,.0083f,z),new(2.63f,.0046f,.015f));
                    }
                    FinishCuboid(v,u,t,new(0,.0084f,.004f),new(2.70f,.0048f,.065f));
                    for(int groove=-24;groove<=24;groove++)
                        FinishCuboid(v,u,t,new(groove*.052f,.0112f,.006f),new(.005f,.0008f,.052f));
                }),guide.position,Vector3.one,metal,guide);
            trim.transform.rotation=guide.rotation;
            trim.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            count++;
        }
        return count;
    }
}
