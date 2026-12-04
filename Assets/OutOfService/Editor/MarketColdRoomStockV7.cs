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
                int form=index%2;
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
        var mat=RetailSurface("chilled beef with exposed cut grain and fat cap "+form,Color.white,0,.38f);
        if(mat.mainTexture)return mat;
        mat.mainTexture=FinishTexture("walkin_beef_wrapped_diffuse_v3_"+form,(u,v)=>{
            float a=v*Mathf.PI*2;
            float flank=a+.27f*Mathf.Sin(u*12+form)+.13f*Mathf.Sin(u*29+form*.71f);
            float patch=Mathf.PerlinNoise(u*10.6f+form,v*7.2f+7);
            float grain=Mathf.PerlinNoise(u*30+patch*4,v*137);
            float longFibre=Mathf.PerlinNoise(u*78+form, v*13+4);
            float boundary=Mathf.Cos(flank+.74f)+.29f*(patch-.5f);
            float fat=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.61f,.84f,boundary));
            float paleVein=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.029f,.17f,
                Mathf.Abs(Mathf.Sin(v*31+u*13+patch*5)))))*
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(.51f,.81f,longFibre));
            var lean=Color.Lerp(new(.25f,.051f,.041f),new(.57f,.164f,.142f),patch*.73f+grain*.23f);
            var fascia=Color.Lerp(new(.64f,.46f,.37f),new(.81f,.69f,.55f),patch*.61f+longFibre*.32f);
            return Color.Lerp(lean,fascia,Mathf.Clamp01(fat+paleVein*.57f)).linear;
        });
        FineRelief(mat,"walkin_beef_side_fine_fibres_v3",(u,v)=>
            Mathf.PerlinNoise(u*28,v*122)*.116f+Mathf.PerlinNoise(u*17,v*18)*.07f,.55f);
        return mat;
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
        return MallMesh($"butcher_raw_side_v3_{form}",(v,u,t)=>{
            const int sides=80,rings=47;
            for(int row=0;row<=rings;row++)
            {
                float f=row/(float)rings;
                float thigh=Mathf.Exp(-Mathf.Pow((f-.25f)*5.6f,2));
                float ribs=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.43f,.78f,f));
                float taper=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.82f,1,f));
                float neck=Mathf.Lerp(.34f,1,Mathf.InverseLerp(0,.21f,f));
                float w=(.088f+.16f*thigh+.098f*ribs)*(1-.83f*taper)*neck;
                float d=(.039f+.082f*thigh+.043f*ribs)*(1-.73f*taper)*neck;
                float offset=Mathf.Sin(f*3.3f+form*.87f)*.087f+.049f*f;
                for(int spoke=0;spoke<=sides;spoke++)
                {
                    float a=spoke/(float)sides*Mathf.PI*2;
                    float surface=1+.112f*Mathf.Sin(a*3+f*10)+.049f*Mathf.Cos(a*5-f*15);
                    float grain=.035f*Mathf.PerlinNoise(f*24+form,Mathf.Sin(a)*9+9);
                    float px=offset+Mathf.Cos(a)*w*(surface+grain);
                    float pz=Mathf.Sin(a)*d*(surface+grain);
                    v.Add(new(px,-1.36f*f+.016f*Mathf.Sin(a*2+f*13),pz));
                    u.Add(new(f,spoke/(float)sides));
                    if(row==rings||spoke==sides)continue;
                    int i=row*(sides+1)+spoke;
                    t.AddRange(new[]{i,i+1,i+sides+1,i+1,i+sides+2,i+sides+1});
                }
            }
        });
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
        var steel=RetailSurface("machine brushed fish tray lip",new(.43f,.50f,.51f),.64f,.42f);
        var cold=ProductFinish("washed white food-safe fish landing bin",new(.70f,.75f,.73f),.32f,"Polymer");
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

        var coldRacks=new[]{new Vector3(-22.32f,.735f,40.82f),new Vector3(-22.32f,.735f,42.14f),
            new Vector3(-22.32f,1.685f,41.68f),new Vector3(-31.68f,.735f,40.97f),
            new Vector3(-31.68f,.735f,42.21f),new Vector3(-31.68f,1.685f,41.57f)};
        foreach(var p in coldRacks)
        {
            var tray=HandmadeProp("whole-fish cold room handling insert",ProduceShell(false,false),p,
                new(.73f,.175f,.62f),cold,display);
            var rail=MallMesh("cold_room_fish_insert_lips_v1",(v,u,t)=>{
                foreach(int side in new[]{-1,1})
                    FinishCuboid(v,u,t,new(side*.35f,.173f,0),new(.025f,.025f,.59f));
            });
            HandmadeProp("handling pan folded perimeter grips",rail,p,Vector3.one,steel,display);
            for(int i=0;i<4;i++)
            {
                RetailWholeCatch(p+new Vector3((i%2-.5f)*.19f,.101f,(i/2-.5f)*.257f),57+(i-1)*9,.30f+i*.021f,i%3,display);
                count++;
            }
        }
        MergeMapStock(display,"whole_fish_service_stock");
        return count;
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
