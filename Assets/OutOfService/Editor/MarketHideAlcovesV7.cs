using System;
using System.Collections.Generic;
using OutOfService;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    const string AlcoveRoot="Market additional hiding places";

    internal static void ApplyMarketHideAlcoves(Transform market)
    {
        if(market.Find(AlcoveRoot))return;
        const string path="Assets/Maps/LotteWorld/HideProps/Prefabs/HideProp_CleaningCabinet.prefab";
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(!prefab)throw new InvalidOperationException("The shared cleaning cabinet prefab is unavailable");

        // Fixed cabinet dimensions and player clearances. Try the documented
        // wall pockets in order, since same-floor shelf layouts can be revised.
        var pockets=new (string Name,Vector3[] Positions,float Yaw)[]
        {
            ("B1 식당 뒤 청소도구함",new[]{new Vector3(-48.80f,-5,15),new(-48.80f,-5,22),new(-48.80f,-5,10),new(-47.65f,-5,-2)},-90),
            ("B1 몰 편의구역 청소도구함",new[]{new Vector3(48.76f,-5,17),new(48.76f,-5,22),new(48.76f,-5,13),new(48.76f,-5,34)},90),
            ("1F 가전 통로 청소도구함",new[]{new Vector3(48.76f,0,8),new(48.76f,0,17),new(48.76f,0,23),new(48.76f,0,-12)},90),
            ("2F 의류 통로 청소도구함",new[]{new Vector3(-48.76f,5,17.4f),new(-48.76f,5,10),new(-48.76f,5,23),new(-48.76f,5,29)},-90),
        };
        Physics.SyncTransforms();
        var picked=new List<(string Name,Vector3 Position,Quaternion Rotation)>();
        foreach(var pocket in pockets)
        {
            var rotation=Quaternion.Euler(0,pocket.Yaw,0);
            foreach(var p in pocket.Positions)
            {
                if(Physics.CheckBox(p+rotation*new Vector3(0,1.06f,-.48f),new(.475f,.95f,.79f),rotation,
                    ~0,QueryTriggerInteraction.Ignore))continue;
                var ext=p+rotation*new Vector3(0,.17f,-1.28f);
                if(!Physics.Raycast(ext,Vector3.down,.35f,~0,QueryTriggerInteraction.Ignore))continue;
                picked.Add((pocket.Name,p,rotation));break;
            }
        }
        if(picked.Count!=pockets.Length)
            throw new InvalidOperationException($"Only {picked.Count} of {pockets.Length} cabinet pockets have clear approaches");
        var group=new GameObject(AlcoveRoot).transform;
        group.SetParent(market,false);
        foreach(var pick in picked)
        {
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,group);
            obj.name=pick.Name;
            obj.transform.SetPositionAndRotation(pick.Position,pick.Rotation);
            var spot=obj.GetComponentInChildren<HideSpot>();
            spot.spotName="청소도구함";
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(spot);
            Debug.Log($"Market hiding place {pick.Name}, {pick.Position:F2}, clear standing approach.");
        }
    }
}
