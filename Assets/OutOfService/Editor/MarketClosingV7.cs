using System;
using UnityEngine;
using UnityEditor;
using System.Linq;
using OutOfService;
using OutOfService.Editor;
using UnityEngine.Rendering;

public static partial class MarketPrototypeBuilderV7
{
    // Use the same imported model in the playable market, clean export and new V7 layouts.
    internal static Transform FitClosingShift(Transform market)
    {
        var fitted=market.Find(MarketClosingImporter.RootName);
        if(!fitted){
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(MarketClosingImporter.FileName);
            if(!asset)throw new InvalidOperationException("Reimport AfterHours.homeway before fitting the closing shift.");
            var go=(GameObject)PrefabUtility.InstantiatePrefab(asset,market);
            go.name=MarketClosingImporter.RootName;
            fitted=go.transform;
            fitted.localPosition=Vector3.zero;
            fitted.localRotation=Quaternion.identity;
            fitted.localScale=Vector3.one;
        }
        if(fitted.GetComponentsInChildren<Renderer>().Length<100)
            throw new InvalidOperationException("Incomplete closing shift import.");
        // Only these panes receive the anti-glare finish. The storefront material
        // can be shared by many tenants, so isolate each affected renderer first.
        bool replaceFish=fitted.Find("Catch - yellow croaker") && fitted.Find("Catch - blue mackerel");
        bool replaceBouquets=fitted.Find("Ipsae - counter");
        bool replacePharmacy=fitted.Find("Onyu - bay 1") && fitted.Find("Onyu - bay 6");
        bool replaceKnit=fitted.Find("Sooim - 여성 니트") && fitted.Find("Sooim - 아동 니트");
        var surfaces=market.GetComponentsInChildren<MeshRenderer>(true);
        // Keep the 12 original interaction colliders. Only change the rack garments.
        foreach(var r in surfaces){
            if(r.name!="quilted stand collar gilet" || !r.TryGetComponent<MeshFilter>(out var f) ||
                !f.sharedMesh || !r.sharedMaterial)continue;
            const string cut="MallDetailV3_quilted_retail_shell_v8_True_", tint="folding nylon taffeta ";
            var model=f.sharedMesh.name;
            var fabric=r.sharedMaterial.name;
            if(!model.StartsWith(cut,StringComparison.Ordinal) ||
                !fabric.StartsWith(tint,StringComparison.Ordinal))continue;
            const string dir="Assets/OutOfService/Art/Closing/";
            var quilt=AssetDatabase.LoadAssetAtPath<Mesh>(dir+"RidgeQuilt"+model.Substring(cut.Length)+".asset");
            var weave=AssetDatabase.LoadAssetAtPath<Material>(dir+"RidgeWeave"+fabric.Substring(tint.Length)+".mat");
            if(!quilt || !weave)throw new InvalidOperationException("Missing retail cut or lining: "+model+" "+fabric);
            f.sharedMesh=quilt;
            r.sharedMaterial=weave;
        }
        const string bagDir="Assets/OutOfService/Art/Closing/";
        var bagPrint=AssetDatabase.LoadAssetAtPath<Texture2D>(bagDir+"OrtTravel.png");
        foreach(var r in surfaces){
            if(r.name!="sewn load-bearing fabric panels" || !r.TryGetComponent<MeshFilter>(out var f) ||
                !f.sharedMesh || !r.sharedMaterial)continue;
            const string prefix="MallDetailV3_constructed_stock_";
            var pattern=f.sharedMesh.name;
            if(!pattern.StartsWith(prefix,StringComparison.Ordinal))continue;
            var item=AssetDatabase.LoadAssetAtPath<Mesh>(bagDir+"Ort_"+pattern.Substring(prefix.Length)+".asset");
            if(!bagPrint || !item)throw new InvalidOperationException("Missing luggage pattern "+pattern);
            f.sharedMesh=item;
            if(r.sharedMaterial.name.StartsWith("retail constructed ",StringComparison.Ordinal))
                r.sharedMaterial.SetTexture("_BaseMap",bagPrint);
        }
        var catalogue=AssetDatabase.LoadAssetAtPath<MarketClosingStock>(MarketClosingStockImporter.PathName);
        if(catalogue && market.TryGetComponent<MarketDetailVisibility>(out var visibility)){
            visibility.clothSamples=surfaces.Where(r=>r.name=="quilted stand collar gilet" ||
                r.name=="sewn load-bearing fabric panels" || r.name=="curved molded suitcase shell" ||
                r.name=="quilted field jacket" ||
                r.name.StartsWith("suspended retail garment ",StringComparison.Ordinal)).ToArray();
            // Paired fabric shells are only millimetres apart. Keep the shadows from the
            // rack and its uprights without casting a second skin onto the lining.
            foreach(var garment in visibility.clothSamples)
                if(garment.name.StartsWith("quilted ",StringComparison.Ordinal))
                    garment.shadowCastingMode=ShadowCastingMode.Off;
            var fixedMeshes=surfaces.Where(r=>r.name.StartsWith("Small props sector ",StringComparison.Ordinal) ||
                r.name.StartsWith("Stock silhouette sector ",StringComparison.Ordinal))
                .Select(r=>r.GetComponent<MeshFilter>()).Where(f=>f && f.sharedMesh &&
                    !f.GetComponentInParent<MarketProduct>() && !f.GetComponentInParent<Rigidbody>())
                .GroupBy(f=>f.sharedMesh).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.First());
            visibility.aisleStock=catalogue;
            visibility.shelfFilters=Array.ConvertAll(catalogue.levels,level=>
                fixedMeshes.TryGetValue(level.full,out var mesh)?mesh:null);
        }
        // These are literal child names containing a slash, not Transform.Find paths.
        bool replaceTailor=surfaces.Any(r=>r.transform.parent==fitted && r.name=="Baneul / lockstitch") &&
            surfaces.Any(r=>r.transform.parent==fitted && r.name=="Baneul / claim display");
        var storefront=surfaces.FirstOrDefault(r=>r.name=="B1 full height fixed glass" &&
            r.sharedMaterial && r.sharedMaterial.name=="sealed clear low iron mall glass");
        if(replaceTailor){
            var washer=market.Find("B1 tenant - 바늘 세탁·수선/large commercial washer 3");
            // The baked parts of 04 move with its whole collision and drum assembly.
            if(washer && Mathf.Abs(washer.position.x-19.9f)<.001f &&
               surfaces.Any(r=>r.name=="Stock silhouette sector 3401" &&
                   Mathf.Abs(r.bounds.center.x-MarketClosingImporter.WasherCentres[3])<.001f))
                washer.position+=Vector3.right*(MarketClosingImporter.WasherCentres[3]-washer.position.x);
        }
        if(replaceKnit){
            // The old island was higher and extended past the smaller oval table.
            // Keep the same battery and pickup component, relocate just this unsupported card.
            foreach(Transform child in market)
                if(child.name=="battery pickup - E" &&
                   (child.position-new Vector3(-32.22f,6.201f,-24.048f)).sqrMagnitude<.00001f)
                    child.position=MarketClosingImporter.KnitCellPosition;
        }
        foreach(var renderer in surfaces){
            if(renderer.sharedMaterial && renderer.sharedMaterial.name=="outerwear woven zip tape")
                renderer.shadowCastingMode=ShadowCastingMode.Off;
            if(renderer.sharedMaterial && renderer.sharedMaterial.name.StartsWith("retail paprika wax v2 ",StringComparison.Ordinal)){
                var skin=renderer.sharedMaterial;
                int v=skin.name[skin.name.Length-1]-'0';
                skin.SetFloat("_Smoothness",.662f+v*.039f);
                skin.SetFloat("_BumpScale",.79f+v*.07f);
            }
            if(replaceTailor && renderer.sharedMaterial &&
                renderer.sharedMaterial.name is ("clear laundry collection sleeve" or "laundry door smoked coating")){
                var film=renderer.sharedMaterial;
                film.SetFloat("_SrcBlend",(int)BlendMode.SrcAlpha);
                film.SetFloat("_BlendModePreserveSpecular",0);
                film.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            if(replaceTailor && OldTailorPart(renderer)){
                renderer.gameObject.SetActive(false);
                continue;
            }
            // A shadow from this 25 mm ticket holder was projected through its own insert.
            if(replaceTailor && renderer.name=="small changeable retail ticket housing" &&
                renderer.transform.parent.name=="B1 바늘 세탁·수선 purpose-built counter")
                renderer.shadowCastingMode=ShadowCastingMode.Off;
            if(storefront && renderer.name is ("B1 full height fixed glass" or "sliding glass collision leaf") &&
                renderer.sharedMaterial && renderer.sharedMaterial.name=="B1 full height shop glazing v1")
                renderer.sharedMaterial=storefront.sharedMaterial;
            if(renderer.sharedMaterial && renderer.sharedMaterial.name=="employee locker powder coat display finish"){
                var enamel=renderer.sharedMaterial;
                var color=new Color(.26f,.335f,.336f,1);
                enamel.SetColor("_BaseColor",color);
                enamel.SetColor("_Color",color);
                enamel.SetFloat("_Smoothness",.38f);
            }
            if(renderer.sharedMaterial && renderer.sharedMaterial.name=="staff kitchenette ivory melamine"){
                var laminate=renderer.sharedMaterial;
                var color=new Color(.54f,.515f,.45f,1);
                laminate.SetColor("_BaseColor",color);
                laminate.SetColor("_Color",color);
            }
            if(renderer.name.StartsWith("Small props sector ",StringComparison.Ordinal) &&
                (renderer.bounds.center-new Vector3(22.40f,5.902f,43.061f)).sqrMagnitude<.0001f &&
                (renderer.bounds.size-new Vector3(2.68f,.416f,.132f)).sqrMagnitude<.0001f)
                renderer.shadowCastingMode=ShadowCastingMode.Off;
            if(renderer.name is "department sign ceiling support" or "aisle sign suspension rod"){
                // The hardware department is reparented one floor down before this pass.
                // Preserve the fixing inside each panel, seat the top 10 mm into the local slab.
                var tr=renderer.transform;
                var bounds=renderer.bounds;
                float ceiling=bounds.center.y>7f?10.01f:4.61f;
                if(bounds.min.y>3.4f && bounds.min.y<ceiling &&
                   Mathf.Abs(bounds.max.y-ceiling)>.0001f && Mathf.Abs(tr.up.y)>.999f){
                    float bottom=bounds.min.y;
                    var scale=tr.localScale;
                    scale.y*=(ceiling-bottom)/bounds.size.y;
                    tr.localScale=scale;
                    tr.position+=Vector3.up*(bottom-renderer.bounds.min.y);
                }
            }
            if(replaceKnit && RetiredKnitwear(renderer)){
                renderer.gameObject.SetActive(false);
                continue;
            }
            if(replacePharmacy && OldOnyuStock(renderer)){
                renderer.gameObject.SetActive(false);
                continue;
            }
            if(replaceBouquets && IsOldFloristProp(renderer)){
                renderer.gameObject.SetActive(false);
                continue;
            }
            // Old V7 stock was baked into independent body, eye, fin and ice pad meshes.
            // Match only the isolated fish well. Keep its glass, ice, tickets, triggers and the walk-in.
            if(replaceFish && LegacyCounterFish(renderer)){
                renderer.gameObject.SetActive(false);
                continue;
            }
            if(renderer.name.StartsWith("installed lettering fish_species_",StringComparison.Ordinal)
               && renderer.sharedMaterial && renderer.sharedMaterial.name.StartsWith("shop ink fish_species_",StringComparison.Ordinal)){
                var ink=renderer.sharedMaterial;
                ink.SetFloat("_SpecularHighlights",0);
                ink.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                ink.SetFloat("_Smoothness",.22f);
                ink.SetColor("_BaseColor",new Color(.68f,.68f,.68f,1));
            }
            if(renderer.name=="low seafood clear guard" && renderer.sharedMaterial &&
                renderer.sharedMaterial.name=="thin fish counter splash guard"){
                // A light-coloured sheet washed out the whole display under a near beam.
                // This material is local to the V7 fish counter.
                var tint=new Color(.238f,.327f,.338f,.033f);
                renderer.sharedMaterial.SetColor("_BaseColor",tint);
                renderer.sharedMaterial.SetColor("_Color",tint);
            }
            bool ice=renderer.name=="sculpted packed crushed ice surface";
            bool pane=renderer.name is "curved meat counter glass front and lid" or
                "heated display glass front" or "heated display side";
            if(!ice && !pane) continue;
            var original=renderer.sharedMaterial;
            if(!original || original.name.StartsWith("HW case / ",StringComparison.Ordinal))continue;
            var mat=new Material(original){name="HW case / "+original.name};
            if(ice)mat.SetColor("_BaseColor",new Color(.62f,.695f,.72f,1f));
            else{
                mat.SetFloat("_SpecularHighlights",0);
                mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                mat.SetFloat("_Smoothness",.47f);
            }
            renderer.sharedMaterial=mat;
        }
        return fitted;
    }

    internal static bool OldTailorPart(MeshRenderer r)
    {
        if(!r.transform.parent || r.transform.childCount!=0 || r.GetComponent<Collider>() ||
            r.GetComponent<MonoBehaviour>())return false;
        return r.name switch {
            "sewing model badge"=>r.transform.parent.name=="B1 tenant - 바늘 세탁·수선",
            "세탁물 수령"=>r.transform.parent.name=="B1 바늘 세탁·수선 purpose-built counter",
            "Stock silhouette sector 3445"=>(r.bounds.center-new Vector3(11.6f,-3.93f,27.286f)).sqrMagnitude<.00001f &&
                (r.bounds.size-new Vector3(.23f,.41f,.599f)).sqrMagnitude<.00001f,
            _=>false
        };
    }

    internal static bool RetiredKnitwear(MeshRenderer r)
    {
        if(!r || !r.transform.parent || r.transform.childCount!=0 ||
           r.GetComponent<Collider>() || r.GetComponent<MonoBehaviour>())return false;
        var display=r.transform.parent;
        if(!display.name.EndsWith(" independent display",StringComparison.Ordinal))return false;
        var names=MarketClosingImporter.ApparelNames;
        for(int i=0;i<names.Length;i++){
            if(display.name!="2F "+names[i]+" independent display" ||
               (display.position-MarketClosingImporter.ApparelPositions[i]).sqrMagnitude>.0001f)continue;
            if(r.name==names[i] && r.GetComponent<TextMesh>())return true;
            if(i%5==1 || i%5==3 || !r.sharedMaterial)return false;
            var mat=r.sharedMaterial.name;
            return mat.StartsWith("physical cotton v1 ",StringComparison.Ordinal) ||
                mat.StartsWith("fine woven shirt v5 ",StringComparison.Ordinal) ||
                mat is "retail constructed deep washed denim twill" or "retail constructed warm thermal store ticket";
        }
        return false;
    }

    internal static bool OldOnyuStock(MeshRenderer r)
    {
        if(!r || !r.sharedMaterial || r.transform.childCount!=0 ||
           r.GetComponent<Collider>() || r.GetComponent<MonoBehaviour>())return false;
        string m=r.sharedMaterial.name;
        // This one mesh contains only 18 legacy hooks and 20 price rails. The new four
        // bays have full-length rails and drilled pegs aligned to the hanging stock.
        if(r.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh &&
           filter.sharedMesh.name=="retail_29f7235ba8ac297d45bf7acd107428ba")return true;
        if(!m.StartsWith("shop ink pharmacy_",StringComparison.Ordinal) &&
           m is not ("pharmacy clean natural HDPE" or "pharmacy teal tamper caps" or
            "small pharmacy folded sets warm carton" or "muted pearl pharmacy foil" or
            "tinted oral rinse blue PET" or "dark amber vitamin package"))return false;
        // Includes prices baked separately at the lip. Do not change the consultation island.
        var b=r.bounds;
        return b.min.x>12.35f && b.max.x<19.91f && b.min.z> -9.84f && b.max.z< -9.27f &&
            b.min.y> -4.86f && b.max.y< -2.70f;
    }

    internal static bool IsOldFloristProp(Renderer r)
    {
        if(!r || !r.transform.parent || r.transform.parent.name!=BouquetStation ||
           r.GetComponent<Collider>() || r.transform.childCount>0)return false;
        // The cabinet uses another batch under the same name. Never touch it or the worktop.
        if(r.name=="material-batched fitted stock")
            return r.transform.parent.InverseTransformPoint(r.bounds.center).y>.87f;
        return r.name is "floral kraft or tissue roll" or "bagged order pickup bin" or
            "small changeable retail ticket housing" or "꽃 포장" or "corner of folded wrapping paper" or
            "cardboard core end of florist roll" or "upright unfinished bouquet order wrapper";
    }

    internal static bool LegacyCounterFish(MeshRenderer item)
    {
        if(!item || !item.sharedMaterial || item.transform.childCount!=0)return false;
        if(item.sharedMaterial.name is not ("fish pigmented fin False" or "fish pigmented fin True" or
            "gold grey fish iris" or "wet obsidian fish pupil" or "compacted shaved ice at fish body" or
            "wet scaled specimen False" or "wet scaled specimen True"))return false;
        var b=item.bounds;
        return b.min.x>-32.72f && b.max.x< -28.95f && b.min.y>.73f && b.max.y<1.02f &&
               b.min.z>27.19f && b.max.z<29.43f && !item.GetComponent<Collider>() &&
               !item.GetComponent<MonoBehaviour>();
    }
}
