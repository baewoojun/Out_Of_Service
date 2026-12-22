using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    const string SupplyName = "매장 비품실";
    const string FacilityName = "시설 관리실";
    const string ServiceCabinet = "surface mounted fire hydrant with rolled jamb and service seals";

    internal static void FinishBasementFeedback(Transform market)
    {
        FitServiceRoomNameplate(market, SupplyName);
        FitServiceRoomNameplate(market, FacilityName);
        FitFacilityDoor(market);
        FitBasementFireCabinets(market);
    }

    static void FitServiceRoomNameplate(Transform market, string room)
    {
        var bay = market.Find("B1 support room - " + room);
        if (!bay || bay.Find("fixed service room nameplate")) return;

        foreach (var element in bay.Cast<Transform>().Where(t => t.name == "map finish plaque - " + room ||
            (t.TryGetComponent<TextMesh>(out var text) && (text.text == room || text.text == "직원 전용"))).ToArray())
            Object.DestroyImmediate(element.gameObject);

        var header = NewDressingGroup("fixed service room nameplate", bay);
        var backing = ProductFinish("basement service plaque graphite enamel", new(.11f,.16f,.155f),.16f,"Enamel");
        var accent = ProductFinish("basement service plaque anodised accent", new(.48f,.39f,.27f),.29f,"Steel");
        BasementWallPart(header, bay, "shallow folded service plaque", new(0,3.15f,-.111f), new(1.95f,.46f,.048f), backing, false);
        BasementWallPart(header, bay, "service plaque end stripe", new(-.88f,3.15f,-.138f), new(.044f,.35f,.007f), accent, false);
        ServiceLetter(header, bay, market, room, new(.02f,3.205f,-.142f),.175f,1.60f,.205f,new(.93f,.925f,.88f));
        ServiceLetter(header, bay, market, "직원 전용", new(.02f,3.007f,-.142f),.082f,1.25f,.092f,new(.70f,.75f,.69f));

        var slider = bay.Find("B1 storage sliding door - " + room);
        if (!slider) return;

        foreach (var old in slider.Cast<Transform>().Where(node => node.name.StartsWith("map finish plaque - ",StringComparison.Ordinal) ||
            (node.TryGetComponent<TextMesh>(out var text) &&
                (text.text.Contains("← 밀어서 열기",StringComparison.Ordinal) || text.text.Contains("비품실",StringComparison.Ordinal)))).ToArray())
            Object.DestroyImmediate(old.gameObject);

        var instructions = NewDressingGroup("sliding door operating labels", slider);
        foreach (float face in new[] {-1f,1f})
        {
            const float x = .86f;
            const float y = 1.55f;
            BasementWallPart(instructions, slider, "door pull direction plate", new(x,y,face*.073f),
                new(.53f,.192f,.022f), backing, false);
            float yaw = slider.eulerAngles.y + (face > 0 ? 180f : 0f);
            var text = MarketLocalLetter(instructions,market,face < 0 ? "← 밀기" : "밀기 →",
                slider.TransformPoint(new(x,y,face*.086f)),yaw,.092f,new(.91f,.91f,.85f));
            LimitServicePrint(text,.44f,.117f);
        }
    }

    static void ServiceLetter(Transform parent, Transform basis, Transform market, string label, Vector3 localPosition,
        float characterSize, float width, float height, Color colour)
    {
        var letter = MarketLocalLetter(parent,market,label,basis.TransformPoint(localPosition),basis.eulerAngles.y,characterSize,colour);
        LimitServicePrint(letter,width,height);
    }

    static void LimitServicePrint(Transform label, float width, float height)
    {
        var renderer = label.GetComponent<MeshRenderer>();
        renderer.sharedMaterial.SetFloat("_MaximumIllumination",.80f);
        var bounds = renderer.localBounds.size;
        if (bounds.x > .001f && bounds.y > .001f)
            label.localScale *= Mathf.Min(1f,width / bounds.x,height / bounds.y);
    }

    static void FitBasementFireCabinets(Transform market)
    {
        var equipment = market.Find("Basement glazed fitout and stock handling");
        if (!equipment) return;
        var cabinets = equipment.Cast<Transform>().Where(t => t.name == ServiceCabinet).ToArray();
        foreach (var cabinet in cabinets)
        {
            // Use the service-passage face of the shop's rear wall, where the
            // cabinet stays clear of pharmacy shelving and laundry equipment.
            float side = Mathf.Sign(cabinet.position.x);
            cabinet.SetPositionAndRotation(new(side*26.10f,cabinet.position.y,cabinet.position.z),
                Quaternion.Euler(0f,-side*90f,0f));
        }

        // The older cases are only used to locate their replacements. Leaving
        // hidden inserts behind can make them reappear during visibility refresh.
        var previous = market.Find("B1 concourse furniture and storefront returns");
        if (!previous) return;
        foreach (var part in previous.Cast<Transform>().Where(t =>
            (t.name is "B1 recessed fire equipment case" or "fire case dark vision inset" or "Sign - 소화전") &&
            cabinets.Any(c => Mathf.Sign(c.position.x) == Mathf.Sign(t.position.x) &&
                Mathf.Abs(c.position.z - t.position.z) < .02f)).ToArray())
            Object.DestroyImmediate(part.gameObject);
    }

    static void FitFacilityDoor(Transform market)
    {
        var bay = market.Find("B1 support room - " + FacilityName);
        if (!bay) return;
        var leaf = bay.Find("B1 support doorway - " + FacilityName);
        if (!leaf || leaf.Find("asymmetric steel facility door trim")) return;

        var original = leaf.Find(leaf.name + " steel leaf");
        if (!original || !original.TryGetComponent<MeshRenderer>(out var originalSurface)) return;
        originalSurface.enabled = false;
        foreach (var part in leaf.Cast<Transform>().Where(t =>
            t.name.EndsWith(" inset safety glass",StringComparison.Ordinal) || t.name.EndsWith(" kick plate",StringComparison.Ordinal) ||
            t.name.EndsWith(" push bar",StringComparison.Ordinal) || t.name.EndsWith(" push bar return",StringComparison.Ordinal) ||
            t.name.EndsWith(" vision frame side",StringComparison.Ordinal) || t.name.EndsWith(" vision frame crosspiece",StringComparison.Ordinal)).ToArray())
            Object.DestroyImmediate(part.gameObject);

        var set = NewDressingGroup("asymmetric steel facility door trim", leaf);
        var paint = ProductFinish("sage grey facility door powder coat",new(.27f,.33f,.30f),.25f,"Enamel");
        var metal = ProductFinish("satin stainless facility door hardware",new(.32f,.35f,.35f),.42f,"Steel");
        var gasket = ProductFinish("dark grey facility door seal",new(.08f,.097f,.091f),.14f,"Polymer");
        var safetyGlass = WorkableFullHeightGlass();
        safetyGlass.name = "tinted low glare facility vision glass";
        safetyGlass.color = new(.28f,.36f,.37f,.55f);
        safetyGlass.SetFloat("_Smoothness",.16f);

        // The existing moving collider keeps the original clear opening and hinge.
        const float left = .020f, right = 2.700f, top = 2.44f;
        const float vx = 2.085f, vy = 1.705f, vw = .232f, vh = .51f;
        float x0 = vx-vw*.5f, x1 = vx+vw*.5f, y0 = vy-vh*.5f, y1 = vy+vh*.5f;
        var mesh = MallMesh("facility_door_shell_with_offset_lite_v1",(v,u,t) =>
        {
            void Panel(float xMin,float yMin,float xMax,float yMax) =>
                FinishCuboid(v,u,t,new((xMin+xMax)*.5f,(yMin+yMax)*.5f,0f),new(xMax-xMin,yMax-yMin,.085f));
            Panel(left,0f,x0,top);
            Panel(x1,0f,right,top);
            Panel(x0,0f,x1,y0);
            Panel(x0,y1,x1,top);
        });
        var door = HandmadeProp("formed steel leaf with offset safety lite",mesh,leaf.position,Vector3.one,paint,set);
        door.transform.rotation = leaf.rotation;
        Transform Part(string name, Vector3 at, Vector3 size, Material material) =>
            BasementWallPart(set,leaf,name,at,size,material,false);
        Part("tempered tinted lite",new(vx,vy,0f),new(vw-.014f,vh-.014f,.019f),safetyGlass)
            .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

        foreach (float face in new[] {-1f,1f})
        {
            float frameDepth = .049f*face;
            foreach (float side in new[] {-1f,1f})
            {
                Part("vision lite folded gasket jamb",new(vx+side*vw*.5f,vy,frameDepth),new(.033f,vh+.019f,.020f),gasket);
                Part("vision lite rolled header",new(vx,vy+side*vh*.5f,frameDepth),new(vw-.026f,.033f,.020f),gasket);
            }
            Part("off-centre latch-side kick plate",new(1.54f,.20f,face*.046f),new(1.97f,.197f,.012f),metal);
            Part("latch rose",new(2.425f,1.05f,face*.056f),new(.075f,.125f,.023f),gasket);
            RailSegment("latch spindle",leaf.TransformPoint(new(2.425f,1.065f,face*.064f)),
                leaf.TransformPoint(new(2.425f,1.065f,face*.108f)),.023f,metal,set);
            RailSegment("latch-side lever",leaf.TransformPoint(new(2.425f,1.065f,face*.108f)),
                leaf.TransformPoint(new(2.283f,1.065f,face*.13f)),.021f,metal,set);
        }
    }
}
