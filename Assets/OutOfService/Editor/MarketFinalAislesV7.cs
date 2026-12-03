using UnityEngine;

public static partial class MarketPrototypeBuilderV7
{
    internal static void FinishMapAisles(Transform market)
    {
        if (market.Find("Fitted market aisle lanterns")) return;
        var group = new GameObject("Fitted market aisle lanterns").transform;
        group.SetParent(market, false);
        var enclosure = ProductFinish("folded aisle fixture powdercoat", new(.16f, .177f, .166f), .39f, "Enamel");
        var trim = ProductFinish("brushed aisle lamp channel", new(.29f, .32f, .31f), .42f, "Steel");

        AddAislePractical(group, "B1 mall crossing", new(-2.0f,-1.50f,-4.2f), new(-5.3f,-4.62f,-1.8f),
            2.24f, new(.98f,.84f,.66f), 14f, 8.6f, 82f, enclosure, trim);
        AddAislePractical(group, "1F fresh island", new(-32.0f,3.76f,11.0f), new(-36.7f,.88f,13.4f),
            2.55f, new(1f,.90f,.72f), 23f, 9.0f, 76f, enclosure, trim);
        AddAislePractical(group, "2F travel approach", new(37.2f,8.82f,-24.1f), new(38.8f,5.83f,-22.0f),
            1.58f, new(.94f,.84f,.71f), 12f, 6.3f, 76f, enclosure, trim);
    }

    static void AddAislePractical(Transform parent, string name, Vector3 origin, Vector3 aim,
        float width, Color colour, float output, float range, float cone, Material enclosure, Material trim)
    {
        var rig = new GameObject(name + " linear aisle practical").transform;
        rig.SetParent(parent, false);
        rig.position = origin;
        var lens = RetailSurface(name + " warm opal diffuser", colour * .60f, 0, .27f);
        lens.EnableKeyword("_EMISSION");
        lens.SetColor("_EmissionColor", colour * .92f);
        HandmadeProp("folded steel driver housing", SoftShopEdge(new(width,.12f,.26f)),
            origin, Vector3.one, enclosure, rig);
        HandmadeProp("removable aluminium lens frame", SoftShopEdge(new(width-.10f,.042f,.19f)),
            origin + Vector3.down*.059f, Vector3.one, trim, rig);
        HandmadeProp("continuous opal underside", SoftShopEdge(new(width-.16f,.020f,.15f)),
            origin + Vector3.down*.083f, Vector3.one, lens, rig);
        foreach (var end in new[] { -.39f, .39f })
            MerchBox("fixture suspension stem", origin + new Vector3(end*width,.17f,0),
                new(.023f,.31f,.023f), trim, rig);

        var emitter = new GameObject("shielded working lamp").transform;
        emitter.SetParent(rig, false);
        emitter.position = origin + Vector3.down*.102f;
        emitter.rotation = Quaternion.LookRotation(aim-emitter.position);
        var lamp = emitter.gameObject.AddComponent<Light>();
        lamp.type = LightType.Spot;
        lamp.color = colour;
        lamp.intensity = output;
        lamp.range = range;
        lamp.spotAngle = cone;
        lamp.innerSpotAngle = cone*.63f;
        lamp.shadows = LightShadows.None;
    }
}
