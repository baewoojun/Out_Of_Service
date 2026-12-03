using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class MarketPrototypeBuilderV7
{
    const string RetailNightStamp="Market service alcoves";

    internal static void ApplyMarketNightScenery(Transform market)
    {
        if(market.Find(RetailNightStamp))return;
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogDensity=.044f;
        RenderSettings.fogColor=new(.020f,.028f,.036f);
        RenderSettings.ambientSkyColor=new(.091f,.111f,.136f);
        RenderSettings.ambientEquatorColor=new(.054f,.065f,.076f);
        RenderSettings.ambientGroundColor=new(.019f,.020f,.024f);
        RenderSettings.reflectionIntensity*=.82f;
        foreach(var light in market.GetComponentsInChildren<Light>())
        {
            if(!light.enabled || light.type==LightType.Directional)continue;
            string name=light.name.ToLowerInvariant();
            if(name.Contains("stair") || name.Contains("exit") || name.Contains("escalator") ||
                name.Contains("freezer") || name.Contains("chilled") || GetPlayerLight(light))continue;
            if(name.Contains("aisle") || name.Contains("main concourse") || name.Contains("crossing"))
            { light.intensity*=.76f; light.range*=.84f; }
        }
        var group=new GameObject(RetailNightStamp).transform;
        group.SetParent(market,false);
        var trails=new (Vector3 Point,float Yaw)[]
        {
            (new(-12.85f,-4.992f,-18.1f),18),
            (new(28.25f,.008f,-13.6f),-19),
            (new(31.93f,5.008f,-20.8f),27)
        };
        foreach(var trail in trails) BuildClosingTrace(group,trail.Point,trail.Yaw);
    }

    static bool GetPlayerLight(Light light) => light.GetComponentInParent<OutOfService.MarketPlayer>();

    static void BuildClosingTrace(Transform group,Vector3 position,float yaw)
    {
        var props=new GameObject("abandoned closing shift supplies").transform;
        props.SetParent(group,false);
        var dust=RetailSurface("wheeled stock scrape rubbed dirt",Color.white,0,.17f);
        dust.SetTexture("_BaseMap",FinishTexture("RetailClosingScrapesV1",(u,v)=>{
            float mark=0;
            for(int i=0;i<5;i++){
                float x=.28f+i*.082f+.04f*Mathf.Sin(v*3.8f+i*.74f);
                float edge=Mathf.Exp(-Mathf.Pow((u-x)*(45+i*7),2));
                mark+=edge*Mathf.PerlinNoise(u*31+i,v*16)*.18f;
            }
            float fade=Mathf.SmoothStep(0,1,Mathf.Min(v,1-v)*5);
            return new Color(.065f,.048f,.038f,Mathf.Min(.61f,mark*4.5f)*fade);
        }));
        dust.SetFloat("_Surface",1);dust.SetFloat("_Blend",0);
        dust.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        dust.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        dust.SetInt("_ZWrite",0);dust.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        dust.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent-10;
        var smear=Decor("broken trolley track dragged across tile",PrimitiveType.Quad,Vector3.zero,
            new(.82f,3.45f,1),dust,props);
        smear.transform.rotation=Quaternion.Euler(90,0,0);
        smear.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var paper=ProductFinish("used parcel packing paper",new(.44f,.325f,.209f),.18f);
        var ink=ProductFinish("stock liner packing tape",new(.67f,.555f,.373f),.28f);
        var torn=MallMesh("market_torn_carton_faces_v1",(v,uv,t)=>{
            FinishQuad(v,uv,t,new(-.166f,.004f,-.114f),new(-.166f,.006f,.115f),new(.159f,.014f,.106f),new(.164f,.004f,-.115f));
            FinishQuad(v,uv,t,new(-.166f,.004f,-.114f),new(.164f,.004f,-.115f),new(.145f,.085f,-.102f),new(-.160f,.111f,-.115f));
            FinishQuad(v,uv,t,new(.159f,.014f,.106f),new(-.166f,.006f,.115f),new(-.157f,.134f,.134f),new(.139f,.099f,.111f));
            FinishQuad(v,uv,t,new(-.166f,.004f,-.114f),new(-.160f,.111f,-.115f),new(-.144f,.094f,.110f),new(-.166f,.006f,.115f));
            FinishQuad(v,uv,t,new(.164f,.004f,-.115f),new(.159f,.014f,.106f),new(.191f,.047f,.097f),new(.205f,.027f,-.084f));
            FinishQuad(v,uv,t,new(-.160f,.111f,-.115f),new(.145f,.085f,-.102f),new(.114f,.057f,-.204f),new(-.182f,.041f,-.236f));
            FinishQuad(v,uv,t,new(.139f,.099f,.111f),new(-.157f,.134f,.134f),new(-.175f,.111f,.243f),new(.158f,.131f,.217f));
            MallTwoSides(v,uv,t);
        });
        var box=HandmadeProp("crushed carton with uneven torn side and bent flaps",torn,
            new(.33f,0,.90f),Vector3.one,paper,props);
        box.transform.rotation=Quaternion.Euler(0,23,0);
        foreach(int index in new[]{0,1,2})
        {
            var scrap=HandmadeProp("folded fallen stock label paper",SoftShopEdge(new(.090f,.002f,.057f)),
                new(-.16f+index*.19f,.007f,.32f-index*.32f),Vector3.one,index==1?ink:paper,props);
            scrap.transform.rotation=Quaternion.Euler(0,21+index*19,0);
        }
        props.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
    }
}
