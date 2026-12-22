using System;
using System.Linq;
using OutOfService;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static partial class MarketPrototypeBuilderV7
{
    const string OpenAtriumTrim = "Ceiling beam ending at atrium rim";
    const string GitPauseMenuPrefab = "Assets/OutOfService/UI/Resources/OutOfServiceUI/PauseMenu.prefab";
    const float AtriumServiceEdge = -7.08f;
    const string AtriumPractical = "1F dry grocery cross aisle linear aisle practical";
    const string AtriumDuct = "1F food aisles exposed return";

    [MenuItem("Out Of Service/Market/Repair Central Openings")]
    public static void SaveMarketOpeningRepairs()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        var scene=EditorSceneManager.OpenScene(MarketMapOnlyV7.Source);
        var market=scene.GetRootGameObjects().Single(node=>node.GetComponent<MarketDetailVisibility>()).transform;
        ClearMarketOpenings(market);
        VerifyAtrium(market);
        if(!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the repaired market openings.");
        AssetDatabase.SaveAssets();
    }

    internal static void ClearMarketOpenings(Transform market)
    {
        const float xEdge=7f, zEdge=10f;
        var sources=market.Cast<Transform>().Where(node=>node.name is "exposed ceiling beam" or
            "exposed ceiling crossbar" or "ceiling crossbar before escalator" or "ceiling crossbar past escalator").ToArray();
        foreach(var beam in sources)
        {
            if(!beam.TryGetComponent<MeshRenderer>(out var renderer)) continue;
            Bounds b=renderer.bounds;
            if(b.center.y<4.2f || b.center.y>10.01f) continue;
            float l=Mathf.Max(-xEdge,b.min.x),r=Mathf.Min(xEdge,b.max.x);
            float a=Mathf.Max(-zEdge,b.min.z),c=Mathf.Min(zEdge,b.max.z);
            if(r-l<=.004f || c-a<=.004f) continue;
            Cap(b.min.x,l,b.min.z,b.max.z);
            Cap(r,b.max.x,b.min.z,b.max.z);
            Cap(l,r,b.min.z,a);
            Cap(l,r,c,b.max.z);
            Object.DestroyImmediate(beam.gameObject);

            void Cap(float x0,float x1,float z0,float z1)
            {
                if(x1-x0<=.004f || z1-z0<=.004f) return;
                Decor(OpenAtriumTrim,PrimitiveType.Cube,new((x0+x1)*.5f,b.center.y,(z0+z1)*.5f),
                    new(x1-x0,b.size.y,z1-z0),renderer.sharedMaterial,market);
            }
        }

        var portal=market.Find("1F retail ceiling and entry portal");
        if(portal)
        {
            var crossing = portal.Find("framed department soffit centre crossing");
            if (crossing && crossing.TryGetComponent<MeshRenderer>(out var soffit))
            {
                Bounds b = soffit.bounds;
                const float rim = xEdge + .12f;
                if (b.min.x < rim && b.max.x > rim)
                {
                    var scale = crossing.localScale;
                    scale.x *= (b.max.x - rim) / b.size.x;
                    crossing.localScale = scale;
                    crossing.position += Vector3.right * (rim - soffit.bounds.min.x);
                    var finish = RetailSurface("atrium soffit galvanised drop rods", new(.24f, .25f, .24f), .47f, .33f);
                    foreach (float z in new[] { b.min.z + .23f, b.max.z - .23f })
                        MerchBox("soffit to slab hanger", new(rim + .44f, (b.max.y + 4.61f) * .5f, z),
                            new(.038f, 4.61f - b.max.y, .038f), finish, portal);
                }
            }
            foreach(var item in portal.Cast<Transform>().ToArray())
            {
                var p=item.position;
                if(Mathf.Abs(p.z)>=zEdge) continue;
                if(item.name=="soffit to slab hanger" && Mathf.Abs(p.x)<xEdge)
                    Object.DestroyImmediate(item.gameObject);
                else if(item.name.StartsWith("reflected soffit edge centre crossing",StringComparison.Ordinal) && p.x<7.5f)
                    item.position=p+Vector3.right*2.1f;
                else if(item.name.StartsWith("recessed public aisle linear centre crossing",StringComparison.Ordinal) && p.x<7.55f)
                    item.position=p+Vector3.right*.82f;
            }
        }

        var fittings = market.Find("After-hours shop fittings");
        if (fittings)
            foreach (var part in fittings.Cast<Transform>().Where(part => part.position.y > 6f &&
                Mathf.Abs(part.position.x) < 2.5f && Mathf.Abs(part.position.z) < 2.5f &&
                (part.name is "atrium cable" or "turnbuckle" or "rolled atrium pendant frame" or
                    "frosted outer clerestory band" or "anodised radial blades" or "warm downlight annulus" or
                    "atrium floor pool" or "atrium reflected clerestory")).ToArray())
                Object.DestroyImmediate(part.gameObject);

        foreach(var item in market.Cast<Transform>())
        {
            var p=item.position;
            if(item.name.StartsWith("escalator landing lamp",StringComparison.Ordinal) &&
                p.z> -5.1f && p.z< -4.7f && Mathf.Abs(p.x-EscalatorBankCenter)<.3f)
                item.position=p+Vector3.back*1.24f;
            else if(item.name is "fluorescent metal housing" or "fluorescent glowing tube" or "fluorescent light" or "twin fluorescent glass tubes")
                if(Mathf.Abs(p.y-4.40f)<.24f && Mathf.Abs(p.z)<.25f && Mathf.Abs(p.x-40f)<.14f)
                    item.position=p+Vector3.right*.36f;
        }
        FitAtriumMechanicalServices(market);
    }

    static void FitAtriumMechanicalServices(Transform market)
    {
        var lightRig=market.Find(HallFinish+"/"+AtriumPractical);
        if(lightRig && lightRig.position.x>AtriumServiceEdge)
        {
            lightRig.position=new(-8.55f,4.27f,-5.65f);
            var emitter=lightRig.Find("shielded working lamp");
            if(emitter)
                emitter.LookAt(new Vector3(-7.6f,.83f,-3.2f));
        }

        var duct=market.Find("Three storey architectural finish/"+AtriumDuct);
        var trunk=duct ? duct.Find("folded rectangular duct with roll joints") : null;
        if(!trunk || !trunk.TryGetComponent<MeshRenderer>(out var trunkRenderer))
            return;
        var bounds=trunkRenderer.bounds;
        if(bounds.max.x<=AtriumServiceEdge+.005f)
            return;

        // This duct is aligned along world X and starts beneath the west slab.
        // End the closed sections before the cutout while retaining hardware at its original spacing.
        float westEnd=trunk.position.x;
        var scale=trunk.localScale;
        scale.z*=(AtriumServiceEdge-westEnd)/(bounds.max.x-westEnd);
        trunk.localScale=scale;
        var hangers=duct.Find("bracket and hanger assemblies");
        if(hangers)
            ClipStoredTriangles(new[]{hangers},"AtriumWestDuctHangers",world=>world.x>AtriumServiceEdge,_=>true);
        foreach(var fitting in duct.Cast<Transform>().Where(t=>t.name is "duct downward branch boot" or
            "dark inset of rectangular diffuser" or "satin diffuser face and directional vanes").ToArray())
            if(fitting.position.x>AtriumServiceEdge)
                Object.DestroyImmediate(fitting.gameObject);
    }

    internal static void EnsurePlayablePausePrefab(Scene scene)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(GitPauseMenuPrefab);
        if(!prefab || !prefab.GetComponent<PauseMenu>())
            throw new InvalidOperationException("The tracked playable pause menu prefab is missing.");

        var existing=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PauseMenu>(true)).ToArray();
        if(existing.Length>1)
            throw new InvalidOperationException("The playable market scene has more than one pause menu.");
        if(existing.Length==0)
        {
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            instance.name=prefab.name;
        }
        else if(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(existing[0])!=GitPauseMenuPrefab)
            throw new InvalidOperationException("The playable market's pause menu differs from the tracked prefab.");
        Debug.Log("Playable market Esc menu uses the tracked PauseMenu prefab; graphics and controls remain behind Settings.");
    }

    internal static void VerifyAtrium(Transform market)
    {
        var opening=new Bounds(new(0,4.20f,0),new(13.85f,1.40f,19.85f));
        var soffit = market.Find("1F retail ceiling and entry portal/framed department soffit centre crossing");
        if (soffit && soffit.TryGetComponent<MeshRenderer>(out var ceiling) && ceiling.bounds.Intersects(opening))
            throw new InvalidOperationException("The centre crossing soffit projects over the atrium.");
        foreach(var piece in market.Cast<Transform>().Where(t=>t.name is "exposed ceiling beam" or
            "exposed ceiling crossbar" or "ceiling crossbar before escalator" or "ceiling crossbar past escalator" or OpenAtriumTrim))
            if(piece.TryGetComponent<Renderer>(out var renderer) && renderer.bounds.Intersects(opening))
                throw new InvalidOperationException($"Ceiling trim still obstructs the central atrium: {piece.name}.");
        var unsupported=market.GetComponentsInChildren<Light>(true).Any(light =>
            light.name.StartsWith("escalator landing lamp",StringComparison.Ordinal) &&
            Mathf.Abs(light.transform.position.x-EscalatorBankCenter)<EscalatorOpeningHalfWidth &&
            Mathf.Abs(light.transform.position.z)<5f);
        if(unsupported)
            throw new InvalidOperationException("An escalator landing luminaire still hangs within the stairwell opening.");
        foreach(string path in new[]{HallFinish+"/"+AtriumPractical,"Three storey architectural finish/"+AtriumDuct})
        {
            var service=market.Find(path);
            if(!service) continue;
            foreach(var fixture in service.GetComponentsInChildren<MeshFilter>())
            {
                var mesh=fixture.sharedMesh;
                if(!mesh || !mesh.isReadable)
                    continue;
                var triangles=mesh.triangles;
                var positions=mesh.vertices;
                if(triangles.Any(i=>opening.Contains(fixture.transform.TransformPoint(positions[i]))))
                    throw new InvalidOperationException($"An HVAC or light fixture still crosses the atrium: {fixture.name}.");
            }
            if(service.GetComponentsInChildren<Light>().Any(light=>opening.Contains(light.transform.position)))
                throw new InvalidOperationException("A lamp emitter still hangs within the central atrium.");
        }
        Debug.Log("Central atrium verified without crossing trim, hanging lights or HVAC; escalator luminaires are outside the stairwell void.");
    }
}
