using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    const string ArchitectureRefit = "Three-floor retail wall and fixture refit";

    enum WallFinish { Mall, Sales, Apparel, Service, Prep, Stair }

    internal static void RefitRetailArchitecture(Transform market)
    {
        if (market.Find(ArchitectureRefit)) return;
        var work = new GameObject(ArchitectureRefit).transform;
        work.SetParent(market,false);
        var nodes = market.GetComponentsInChildren<Transform>(true);
        int walls = SkinRetailWalls(nodes,work);
        int moved = ReplanRetailFixtures(market,nodes,work);
        Debug.Log($"Retail structure refit: {walls} finished walls, {moved} fixtures repositioned.");
    }

    static int SkinRetailWalls(Transform[] nodes,Transform group)
    {
        int count=0;
        foreach(var node in nodes)
        {
            if (!node || !node.TryGetComponent<BoxCollider>(out var collider) || collider.isTrigger ||
                !node.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled ||
                !node.TryGetComponent<MeshFilter>(out var mesh) || !mesh.sharedMesh || !mesh.sharedMesh.isReadable)
                continue;

            string name=node.name;
            bool wall=name.Contains("wall",StringComparison.OrdinalIgnoreCase) ||
                name.Contains("partition",StringComparison.OrdinalIgnoreCase) ||
                name.Contains("enclosure",StringComparison.OrdinalIgnoreCase) ||
                name.Contains("lintel",StringComparison.OrdinalIgnoreCase) ||
                name.Contains("divider",StringComparison.OrdinalIgnoreCase);
            var size=renderer.bounds.size;
            if (!wall || size.y<.97f || Mathf.Min(size.x,size.z)>.56f || Mathf.Max(size.x,size.z)<.36f)
                continue;

            WallFinish style=ChooseRetailWall(node);
            renderer.sharedMaterial=RetailWallMaterial(style);
            mesh.sharedMesh=RetailWallUv(mesh.sharedMesh,node);
            bool perimeter=name.EndsWith("exterior wall",StringComparison.Ordinal) ||
                name is "front wall left" or "front wall right" or "front doorway header" ||
                name.StartsWith("B1 ",StringComparison.Ordinal) && name.EndsWith("enclosure",StringComparison.Ordinal);
            if(perimeter) FacePerimeter(renderer.bounds,group);
            count++;
        }
        return count;
    }

    static WallFinish ChooseRetailWall(Transform node)
    {
        string area=node.parent ? node.parent.name : "";
        string key=node.name;
        if(area.Contains("emergency stairs",StringComparison.Ordinal) || key.Contains("stair",StringComparison.Ordinal))
            return WallFinish.Stair;
        if (area.Contains("cutting room",StringComparison.Ordinal) || key.Contains("kitchen",StringComparison.Ordinal) ||
            key.Contains("insulated",StringComparison.Ordinal) || area.Contains("화장실",StringComparison.Ordinal) ||
            area.Contains("washroom",StringComparison.OrdinalIgnoreCase))
            return WallFinish.Prep;
        if (area.StartsWith("B1 support room",StringComparison.Ordinal) ||
            key.StartsWith("service room",StringComparison.Ordinal) || key.Contains("stockroom",StringComparison.OrdinalIgnoreCase) ||
            key.Contains("break room",StringComparison.OrdinalIgnoreCase) || key.StartsWith("backroom",StringComparison.Ordinal))
            return WallFinish.Service;
        if (node.position.y<0) return WallFinish.Mall;
        return node.position.y>5 ? WallFinish.Apparel : WallFinish.Sales;
    }

    static Mesh RetailWallUv(Mesh original,Transform node)
    {
        var scale=node.lossyScale;
        scale=new Vector3(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z));
        string identity=AssetDatabase.GetAssetPath(original)+original.name+scale.ToString("F4");
        string key="RetailWallUV_"+Hash128.Compute(identity);
        string path="Assets/OutOfService/Generated/"+key+".asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing) return existing;
        var result=Object.Instantiate(original);
        var vertices=result.vertices;
        var normals=result.normals;
        var uv=new Vector2[vertices.Length];
        for(int i=0;i<vertices.Length;i++)
        {
            Vector3 pos=Vector3.Scale(vertices[i],scale), axis=normals[i];
            uv[i]=Mathf.Abs(axis.x)>.76f ? new Vector2(pos.z,pos.y) :
                Mathf.Abs(axis.z)>.76f ? new Vector2(pos.x,pos.y) : new Vector2(pos.x,pos.z);
            uv[i]/=1.8f;
        }
        result.name=key;
        result.uv=uv;
        result.RecalculateTangents();
        AssetDatabase.CreateAsset(result,path);
        return result;
    }

    static Material RetailWallMaterial(WallFinish style)
    {
        var tint = style switch {
            WallFinish.Mall=>new Color(.65f,.61f,.54f),
            WallFinish.Sales=>new Color(.65f,.68f,.62f),
            WallFinish.Apparel=>new Color(.51f,.46f,.39f),
            WallFinish.Service=>new Color(.37f,.45f,.42f),
            WallFinish.Prep=>new Color(.67f,.70f,.67f),
            _=>new Color(.51f,.52f,.48f)
        };
        string key="RetailWallFinish_"+style;
        var mat=RetailSurface(key,tint,0,style==WallFinish.Prep?.36f:.22f);
        if(mat.mainTexture) return mat;

        float Relief(float u,float v)
        {
            float x=Mathf.Repeat(u*(style==WallFinish.Prep?6:3),1);
            float y=Mathf.Repeat(v*(style==WallFinish.Prep?9:1),1);
            float seam=style==WallFinish.Prep ? Mathf.Min(Mathf.Min(x,1-x)*.3f,Mathf.Min(y,1-y)*.2f) :
                Mathf.Min(x,1-x)*.6f;
            float joints=style==WallFinish.Stair?.94f:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.0013f,.0045f,seam));
            float stipple=Mathf.PerlinNoise(u*163.8f+7,v*159.5f+2);
            return joints*(.91f+stipple*.095f);
        }

        mat.mainTexture=FinishTexture(key+"_Colour",(u,v)=>{
            float clouds=Mathf.PerlinNoise(u*12+4,v*15+7);
            float debris=Mathf.Pow(Mathf.PerlinNoise(u*67+12,v*38+5),4);
            float sample=(.66f+clouds*.23f-debris*.10f)*Mathf.Lerp(.39f,1f,Relief(u,v));
            return new Color(sample,sample,sample,1);
        });
        const float d=1f/512;
        mat.SetTexture("_BumpMap",FinishTexture(key+"_Normal",(u,v)=>{
            var n=new Vector3((Relief(u-d,v)-Relief(u+d,v))*.73f,
                (Relief(u,v-d)-Relief(u,v+d))*.73f,1);
            n.Normalize();
            return new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f,1);
        }));
        mat.SetFloat("_BumpScale",.67f);
        mat.EnableKeyword("_NORMALMAP");
        return mat;
    }

    static void FacePerimeter(Bounds bounds,Transform group)
    {
        bool xWall=bounds.size.x<bounds.size.z;
        var center=bounds.center;
        float cross=xWall?center.x:center.z;
        float facing=-Mathf.Sign(cross);
        float inner=cross+facing*(xWall?bounds.extents.x:bounds.extents.z);
        float length=xWall?bounds.size.z:bounds.size.x;
        float yaw=xWall?facing*90:facing==1?0:180;
        var toe=ProductFinish("chalk gray cart protection",new(.235f,.26f,.244f),.29f,"Polymer");
        foreach(int floor in new[]{-5,0,5})
        {
            float bottom=Mathf.Max(bounds.min.y+.018f,floor+.025f);
            float top=Mathf.Min(bounds.max.y-.02f,floor+4.67f);
            if(top-bottom < .45f) continue;

            WallFinish style=floor<0?WallFinish.Mall:floor==0?WallFinish.Sales:WallFinish.Apparel;
            Vector3 facePos=xWall?new Vector3(inner+facing*.018f,(bottom+top)*.5f,center.z) :
                new Vector3(center.x,(bottom+top)*.5f,inner+facing*.018f);
            float h=top-bottom;
            var panelMesh=MallMesh("shopwall_perimeter_"+length.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+"_"+
                h.ToString("F2",System.Globalization.CultureInfo.InvariantCulture),(v,u,t)=>{
                FinishQuad(v,u,t,new(-length*.5f,-h*.5f,0),new(length*.5f,-h*.5f,0),
                    new(length*.5f,h*.5f,0),new(-length*.5f,h*.5f,0));
                for(int i=0;i<u.Count;i++) u[i]/=1.8f;
            });
            var panel=HandmadeProp("modular painted internal cladding "+style,panelMesh,facePos,Vector3.one,
                RetailWallMaterial(style),group);
            panel.transform.rotation=Quaternion.Euler(0,yaw,0);
            if (bottom>floor+.15f) continue;
            var barrier=MerchBox("lower wall trolley protection cap",
                facePos+new Vector3(xWall?facing*.018f:0,bottom+.26f-facePos.y,xWall?0:facing*.018f),
                new(length-.054f,.071f,.04f),toe,group);
            barrier.transform.rotation=panel.transform.rotation;
        }
    }

    static int ReplanRetailFixtures(Transform market,Transform[] nodes,Transform work)
    {
        var batches=nodes.Where(n=>n && IsRetailStockSector(n)).ToArray();
        int moved=0;
        moved+=RelocateRetailFixture(market.Find("B1 concourse bakery kiosk"),new Vector3(-.81f,0,.24f),batches);
        moved+=RelocateRetailFixture(market.Find("B1 florist concourse pop up"),new Vector3(9.9f,0,-1.12f),batches,
            new Vector3(9.25f,0,-1.33f),new Vector3(-.76f,0,-1.22f));
        moved+=RelocateRetailFixture(market.Find("청과 매대 - 사과"),new Vector3(-1.08f,0,.61f),batches);
        moved+=RelocateRetailFixture(market.Find("청과 매대 - 배"),new Vector3(-1.08f,0,-1.46f),batches);
        moved+=RelocateRetailFixture(market.Find("청과 매대 - 감귤"),new Vector3(-1.08f,0,-.88f),batches);
        AttachOrchardPriceCards(market);
        var travel=nodes.FirstOrDefault(n=>n && n.name=="2F travel arrival display" && n.position.x<40);
        moved+=RelocateRetailFixture(travel,new Vector3(1.63f,0,-.31f),batches,new Vector3(.67f,0,-.35f));

        var edge=ProductFinish("concourse textured stone threshold",new(.36f,.39f,.37f),.32f,"Enamel");
        foreach(var tenant in nodes.Where(n=>n && n.name.StartsWith("B1 tenant - ",StringComparison.Ordinal) &&
            !n.name.EndsWith("threshold trim",StringComparison.Ordinal) && !n.name.EndsWith("화장실",StringComparison.Ordinal)))
        {
            var inlay=MerchBox("shopfront threshold set into mall floor",
                tenant.TransformPoint(new(0,.009f,.23f)),new(4.95f,.011f,.50f),edge,work);
            inlay.transform.rotation=tenant.rotation;
        }
        return moved;
    }

    internal static int AttachOrchardPriceCards(Transform market)
    {
        string[] fruits={"사과","배","감귤"};
        int fixedCards=0;
        for(int index=0;index<fruits.Length;index++)
        {
            Transform stand=market.Find("청과 매대 - "+fruits[index]);
            if(!stand)continue;
            Transform foot=stand.Find("produce tag support");
            if(!foot)continue;
            foreach(string prefix in new[]{"printed sign frame ","printed front "})
            {
                var card=market.Find(prefix+"produce_price_"+index);
                if(!card)continue;
                card.position=foot.position+new Vector3(0,.39f,prefix=="printed front "?-.034f:-.024f);
                card.SetParent(stand,true);
                fixedCards++;
            }
        }
        return fixedCards;
    }

    static int RelocateRetailFixture(Transform fixture,Vector3 desired,Transform[] batches,params Vector3[] alternatives)
    {
        if(!fixture) return 0;
        var bodies=fixture.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled && !c.isTrigger).ToArray();
        if(bodies.Length==0) return 0;
        var bound=bodies[0].bounds;
        foreach(var collider in bodies) bound.Encapsulate(collider.bounds);
        var footprints=bodies.Select(c=>c.bounds).ToArray();
        Physics.SyncTransforms();

        Vector3 selected=Vector3.zero;
        foreach(var delta in new[]{desired}.Concat(alternatives))
        {
            bool occupied=footprints.Any(b=>{
                var footprint=b.extents;
                footprint.y=Mathf.Max(.006f,footprint.y-.013f);
                footprint.x=Mathf.Max(.005f,footprint.x-.015f);
                footprint.z=Mathf.Max(.005f,footprint.z-.015f);
                return Physics.OverlapBox(b.center+delta+Vector3.up*.014f,footprint,Quaternion.identity,~0,
                    QueryTriggerInteraction.Ignore).Any(col=>col.enabled && !col.transform.IsChildOf(fixture));
            });
            if(!occupied){selected=delta;break;}
        }
        if(selected==Vector3.zero)
        {
            Debug.Log($"Kept the fitting with no clear move: {fixture.name}");
            return 0;
        }

        // Some small trim and products were previously merged in world-space sectors.
        // Shift only the vertices above the physical footprint of this fitting.
        bound.Expand(new Vector3(.31f,.62f,.31f));
        bound.min=new Vector3(bound.min.x,Mathf.Max(bound.min.y,fixture.position.y+.055f),bound.min.z);
        foreach(var batch in batches)
            if(batch) OffsetStockSector(batch,bound,selected,fixture.name);
        fixture.position+=selected;
        Physics.SyncTransforms();
        Debug.Log($"Repositioned fixture: {fixture.name} by {selected}");
        return 1;
    }

    static void OffsetStockSector(Transform node,Bounds bound,Vector3 delta,string label)
    {
        if(!node.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.bounds.Intersects(bound) ||
            !node.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh || !filter.sharedMesh.isReadable)
            return;
        var previous=filter.sharedMesh;
        var vertices=previous.vertices;
        var touched=new HashSet<int>();
        foreach(var part in Enumerable.Range(0,previous.subMeshCount))
        {
            var triangles=previous.GetTriangles(part);
            for(int i=0;i<triangles.Length;i+=3)
            {
                int a=triangles[i], b=triangles[i+1], c=triangles[i+2];
                if(bound.Contains(node.TransformPoint(vertices[a])) &&
                    bound.Contains(node.TransformPoint(vertices[b])) &&
                    bound.Contains(node.TransformPoint(vertices[c])))
                { touched.Add(a);touched.Add(b);touched.Add(c); }
            }
        }
        if(touched.Count==0)return;
        var copy=Object.Instantiate(previous);
        var offset=node.InverseTransformVector(delta);
        foreach(int i in touched) vertices[i]+=offset;
        copy.vertices=vertices;
        copy.RecalculateBounds();
        filter.sharedMesh=SaveDepartmentMesh("RetailFixtureStockMoved_"+Hash128.Compute(label)+"_"+previous.name,copy);
    }
}
