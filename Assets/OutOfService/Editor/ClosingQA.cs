using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using OutOfService;
using OutOfService.Editor;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System;
using Object=UnityEngine.Object;
[InitializeOnLoad]
public static class ClosingQA {
    const string Tag="closing.qa";
    static string Dir=>"Logs/Closing/"+SessionState.GetString(Tag,"");
    static IEnumerator runner;
    static ClosingQA(){
        EditorApplication.playModeStateChanged+=s=>{
            if(!SessionState.GetBool(Tag+"run",false))return;
            if(s==PlayModeStateChange.EnteredPlayMode){
                frame=-1;started=0;runner=Pass(); EditorApplication.update+=Tick;
            }
            if(s==PlayModeStateChange.EnteredEditMode) {
                EditorApplication.update-=Tick;runner=null;
                Application.runInBackground=SessionState.GetBool(Tag+"background",true);
                SessionState.SetBool(Tag+"run",false);
                int result=SessionState.GetInt(Tag+"result",3);
                Debug.Log("Homeway review "+Dir+" (result "+result+")");
                if(SessionState.GetBool(Tag+"command",false)){
                    string next=SessionState.GetString(Tag,"").Split('-')[0] switch {
                        "stock"=>"views", "views"=>"close", "close"=>"check", _=>null
                    };
                    void ContinueAfterEditMode(){
                        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)return;
                        EditorApplication.update-=ContinueAfterEditMode;
                        Debug.Log("Homeway review stage end. Next stage "+next);
                        if(result==0 && SessionState.GetBool(Tag+"suite",false) && next!=null)RunCommandPass(next);
                        else {
                            SessionState.SetBool(Tag+"command",false);
                            ExitAfterRepaints(result);
                        }
                    }
                    EditorApplication.update+=ContinueAfterEditMode;
                }
            }
        };
    }
    [MenuItem("Out Of Service/Market/Review/1 - Capture the store")]
    static void Survey()=>RunPass("views");
    [MenuItem("Out Of Service/Market/Review/2 - Capture close views")]
    static void Details()=>RunPass("close");
    [MenuItem("Out Of Service/Market/Review/3 - Review merchandise")]
    static void Stock()=>RunPass("stock");
    [MenuItem("Out Of Service/Market/Review/4 - Test interactions and checkpoint")]
    static void Interactions()=>RunPass("check");
    // The returned editor layout and the final Console line both queue native
    // TextLib jobs. Let the edit-mode player loop drain before a CLI shutdown.
    static void ExitAfterRepaints(int result){
        int cycles=0;
        double earliest=EditorApplication.timeSinceStartup+.8;
        void Drain(){
            if(EditorApplication.isPlayingOrWillChangePlaymode ||
               Enumerable.Range(0,EditorSceneManager.sceneCount).Any(i=>EditorSceneManager.GetSceneAt(i).isDirty)){
                EditorApplication.update-=Drain;
                Debug.LogWarning("Play requested or scene edited. Leaving the editor open.");
                return;
            }
            if(EditorApplication.isCompiling || EditorApplication.isUpdating)return;
            if(++cycles<=10 || EditorApplication.timeSinceStartup<earliest){
                EditorApplication.QueuePlayerLoopUpdate();
                return;
            }
            EditorApplication.update-=Drain;
            EditorApplication.Exit(result);
        }
        EditorApplication.update+=Drain;
    }
    public static void Run(){
        // MarketRenderPreparation yields WaitForEndOfFrame, which needs a Game view.
        if(Application.isBatchMode) throw new InvalidOperationException("Run the editor with graphics and without -batchmode.");
        var args=Environment.GetCommandLineArgs();
        int i=Array.IndexOf(args,"-closingPass");
        if(i<0 || i+1>=args.Length || args[i+1] is not ("stock" or "check" or "close" or "views" or "all"))
            throw new ArgumentException("Choose stock, views, close, check or all.");
        SessionState.SetBool(Tag+"command",true);
        bool suite=args[i+1]=="all";
        SessionState.SetBool(Tag+"suite",suite);
        RunCommandPass(suite?"stock":args[i+1]);
    }
    static void RunCommandPass(string phase)
    {
        try{RunPass(phase);}
        catch(Exception ex){
            Debug.LogException(ex);
            SessionState.SetBool(Tag+"command",false);
            if(!EditorApplication.isPlayingOrWillChangePlaymode &&
               !Enumerable.Range(0,EditorSceneManager.sceneCount).Any(i=>EditorSceneManager.GetSceneAt(i).isDirty))
                EditorApplication.Exit(2);
        }
    }
    static void RunPass(string phase){
        var active=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(SessionState.GetBool(Tag+"run",false) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
           (!SessionState.GetBool(Tag+"command",false) && (UnityEngine.SceneManagement.SceneManager.sceneCount!=1 || active.path!=MarketMapOnlyV7.Source || active.isDirty)))
        {
            if(SessionState.GetBool(Tag+"command",false))throw new InvalidOperationException("Review already running or compiling");
            Debug.LogWarning("저장한 MarketPrototype_v7 씬 하나만 편집 모드에서 열어 주세요.");
            return;
        }
        if(Enumerable.Range(0,EditorSceneManager.sceneCount).Any(i=>EditorSceneManager.GetSceneAt(i).isDirty)) {
            SessionState.SetBool(Tag+"command",false);
            throw new InvalidOperationException("Pending scene edits");
        }
        phase+="-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");
        SessionState.SetString(Tag,phase); Directory.CreateDirectory(Dir);
        if(phase.StartsWith("check")){
            var catalog=AssetDatabase.LoadAssetAtPath<MarketClosingStock>(OutOfService.Editor.MarketClosingStockImporter.PathName);
            Require(catalog && catalog.levels.Length==229,"Grocery catalogue import failed");
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(catalog,out string guid,out long fileId);
            Log("Grocery catalog "+guid+" "+fileId+" entries="+catalog.levels.Length);
            var clean=EditorSceneManager.OpenScene(MarketMapOnlyV7.Map);
            var map=clean.GetRootGameObjects().Single(o=>o.GetComponent<MarketDetailVisibility>()).transform;
            CheckShelfLevels(map);
            MarketMapOnlyV7.Validate(clean);MarketPrototypeBuilderV7.VerifyAtrium(map);
            CheckCatch(map);
            CheckFlorist(map);
            CheckPharmacy(map);
            CheckApparel(map);
            CheckBaneul(map);
            var model=map.Find("Homeway closing shift");
            Log("MapOnly validated "+model.childCount+" idempotent="+(model==MarketPrototypeBuilderV7.FitClosingShift(map)));
        }
        var scene=EditorSceneManager.OpenScene(MarketMapOnlyV7.Source);
        var root=scene.GetRootGameObjects().Single(o=>o.GetComponent<MarketDetailVisibility>());
        MarketPrototypeBuilderV7.VerifyAtrium(root.transform);
        if(phase.StartsWith("check")){
            CheckShelfLevels(root.transform);
            CheckCatch(root.transform);
            CheckFlorist(root.transform);
            CheckPharmacy(root.transform);
            CheckApparel(root.transform);
            CheckBaneul(root.transform);
        }
        SessionState.SetBool(Tag+"background",Application.runInBackground);
        SessionState.SetInt(Tag+"result",3);
        SessionState.SetBool(Tag+"run",true);
        EditorApplication.EnterPlaymode();
    }
    static double started; static int frame=-1;
    static void Tick(){
        if(started==0)started=EditorApplication.timeSinceStartup;
        try{
            if(EditorApplication.timeSinceStartup-started>360)throw new Exception("240s timeout");
            if(Time.frameCount==frame)return;
            frame=Time.frameCount;
            if(runner.MoveNext())return;
            SessionState.SetInt(Tag+"result",0);
        }catch(Exception ex){Debug.LogException(ex);SessionState.SetInt(Tag+"result",2);}
        EditorApplication.update-=Tick;
        EditorApplication.ExitPlaymode();
    }
    static void CheckShelfLevels(Transform market){
        var geometry=market.GetComponentsInChildren<MeshRenderer>();
        var jackets=geometry.Where(r=>r.name=="quilted stand collar gilet").ToArray();
        var fitted=jackets.Select(r=>r.GetComponent<MeshFilter>().sharedMesh).Distinct().ToArray();
        var lining=jackets.Select(r=>r.sharedMaterial).Distinct().ToArray();
        Require(jackets.Length==42 && fitted.Length==3 && lining.Length==3 &&
            fitted.All(m=>m && m.name.StartsWith("RidgeQuilt",StringComparison.Ordinal)) &&
            lining.All(m=>m && m.mainTexture && m.mainTexture.name=="RidgeQuilt"),"Check jacket cuts and printed cloth");
        var hits=jackets.Select(r=>r.GetComponent<MeshCollider>()).Where(m=>m).ToArray();
        Require(hits.Length==12 && hits.All(m=>m.sharedMesh && !fitted.Contains(m.sharedMesh)),"Changed rack colliders");
        Log("Quilts 42 cuts=3 colours=3 original colliders=12");
        var farm=geometry.Where(r=>r.name.StartsWith("Field / ",StringComparison.Ordinal)).ToArray();
        Require(farm.Length==20 && farm.All(r=>!r.GetComponent<Collider>() && r.sharedMaterial &&
            r.sharedMaterial.mainTexture && r.GetComponent<MeshFilter>().sharedMesh.vertexCount<65535),"Missing farm assemblies");
        for(int i=0;i<MarketClosingImporter.FarmCentres.Length;i++){
            string name=MarketClosingImporter.CropNames[i];
            var stand=geometry.Single(r=>r.name=="recessed produce island plinth" && r.transform.parent.name=="청과 매대 - "+name);
            var c=stand.bounds.center;
            var fixture=farm.Single(r=>r.name=="Field / fittings "+name);
            var sign=farm.Single(r=>r.name=="Field / print "+name);
            Require((fixture.transform.position-new Vector3(c.x,0,c.z)).sqrMagnitude<.00001f &&
                sign.transform.position==fixture.transform.position,"Misaligned farm bay "+name);
            var b=fixture.bounds;b.Expand(.006f);
            Require(b.Contains(sign.bounds.min) && b.Contains(sign.bounds.max) && b.size.x<4.27f &&
                b.size.z<4.27f && b.min.y>=0,"Unseated farm tags or crossed walkway "+name+" "+b+" "+sign.bounds);
        }
        var peppers=farm.Single(r=>r.name=="Field / paprika chassis").bounds;
        var fascia=farm.Single(r=>r.name=="Field / paprika print").bounds;
        var baseBox=geometry.Single(r=>r.name=="promotion red plinth").bounds;
        peppers.Expand(.005f);
        Require(peppers.Contains(fascia.min) && peppers.Contains(fascia.max) && peppers.size.x<baseBox.size.x+.11f &&
            peppers.size.z<baseBox.size.z+.132f && peppers.min.y>=-.003f,"Check pepper display "+peppers);
        Require(geometry.Where(r=>r.sharedMaterial && r.sharedMaterial.name.StartsWith("retail paprika wax v2 ",StringComparison.Ordinal))
            .Select(r=>r.sharedMaterial).Distinct().Count(m=>m.GetFloat("_Smoothness")<.75f)==6,"Pepper skin gloss");
        Log("Farm displays 10 fittings="+farm.Length+" triangles="+farm.Sum(r=>(int)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3));
        var v=market.GetComponent<MarketDetailVisibility>();
        Require(v.clothSamples.Length==431 && v.clothSamples.All(r=>r) && v.clothSamples.Distinct().Count()==431 &&
            jackets.All(r=>v.clothSamples.Contains(r) &&
                r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off),"Cloth meter bindings");
        var bags=v.clothSamples.Where(r=>r.name=="sewn load-bearing fabric panels").ToArray();
        Require(bags.Length==56 && bags.All(r=>r.sharedMaterial.mainTexture &&
            r.sharedMaterial.mainTexture.name=="OrtTravel" && r.GetComponent<MeshFilter>().sharedMesh.vertexCount==530) &&
            bags.Select(r=>r.sharedMaterial).Distinct().Count()==12,"Check travel patterns");
        Log("Travel bags 56 materials=12 cased=13");
        var zipTape=geometry.Where(r=>r.sharedMaterial && r.sharedMaterial.name=="outerwear woven zip tape").ToArray();
        Require(zipTape.Length==25 && zipTape.All(r=>r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off),
            "Tape shadows on jacket shell");
        var overhead=market.GetComponentsInChildren<Light>(true).Single(l=>l.name=="Emitter PendantLeather");
        Require(overhead.transform.parent.name=="Lens PendantLeather" && overhead.shadows==LightShadows.None &&
            overhead.transform.forward.y<-.8f && overhead.transform.position.y>-2,"Check leather counter pendant");
        Log("Travel pendant coupled, zip batches 25");
        Require(v.aisleStock && v.shelfFilters!=null && v.shelfFilters.Length==229 &&
            v.shelfFilters.Distinct().Count()==229,"Unlinked fixed stock");
        long original=0,far=0;
        for(int i=0;i<v.shelfFilters.Length;i++){
            var mf=v.shelfFilters[i];
            var pair=v.aisleStock.levels[i];
            Require(mf && mf.sharedMesh==pair.full && pair.distant &&
                !mf.GetComponentInParent<Rigidbody>() && !mf.GetComponentInParent<MarketProduct>() &&
                !mf.GetComponent<Collider>() && mf.transform.IsChildOf(market),"Invalid fixed shelf "+i);
            Require(pair.full.bounds.Equals(pair.distant.bounds) && pair.full.GetIndexCount(0)>pair.distant.GetIndexCount(0),
                "Different proxy bounds or no savings "+i);
            original+=pair.full.GetIndexCount(0)/3;
            far+=pair.distant.GetIndexCount(0)/3;
        }
        Require(far<original*.28f,"Insufficient static-stock reduction");
        Log("Aisle stock "+v.shelfFilters.Length+" triangles="+original+" distant="+far);
    }
    static void CheckBaneul(Transform market){
        var all=market.GetComponentsInChildren<MeshRenderer>();
        var parts=all.Where(r=>r.name.StartsWith("Baneul / ",StringComparison.Ordinal)).ToArray();
        Require(parts.Length>=30 && parts.All(r=>r.sharedMaterial && r.sharedMaterial.mainTexture &&
            r.gameObject.activeInHierarchy && !r.GetComponent<Collider>() &&
            r.GetComponent<MeshFilter>().sharedMesh.vertexCount<65535),"Missing Baneul assemblies");
        Require(!all.Any(MarketPrototypeBuilderV7.OldTailorPart),"Double castings on repair bench");
        var leaves=all.Where(r=>r.name is "B1 full height fixed glass" or "sliding glass collision leaf").ToArray();
        Require(leaves.Length==65 && leaves.Count(r=>r.name=="sliding glass collision leaf")==18 &&
            leaves.All(r=>r.sharedMaterial.name=="sealed clear low iron mall glass" &&
            r.sharedMaterial.GetFloat("_SrcBlend")==5),"Incorrect storefront blend");
        var washer=market.GetComponentsInChildren<BoxCollider>().Single(c=>c.name=="large commercial washer 3");
        float x=MarketClosingImporter.WasherCentres[3];
        Require(Mathf.Abs(washer.bounds.center.x-x)<.001f &&
            Mathf.Abs(all.Single(r=>r.name=="Stock silhouette sector 3401").bounds.center.x-x)<.001f &&
            Mathf.Abs(washer.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="rounded smoked glass")
                .bounds.center.x-x)<.001f,"Washer 04 controls, lens and body are out of sync");
        var film=all.Where(r=>r.sharedMaterial &&
            r.sharedMaterial.name is ("clear laundry collection sleeve" or "laundry door smoked coating")).ToArray();
        Require(film.Length==17 && film.All(r=>r.sharedMaterial.GetFloat("_SrcBlend")==5 &&
            !r.sharedMaterial.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON")),"Laundry film glare");
        var ranges=parts.Select(r=>r.GetComponent<LODGroup>()).Where(g=>g!=null).ToArray();
        var covered=ranges.SelectMany(g=>g.GetLODs()[0].renderers).ToArray();
        Require(ranges.Count(g=>g.lodCount==2)==2 && covered.Length==parts.Length &&
            parts.All(p=>covered.Count(r=>r==p)==1),"Detached laundry LOD");
        var pier=parts.Single(r=>r.name=="Baneul / pier inserts");
        var ticket=all.Single(r=>r.name=="small changeable retail ticket housing" &&
            r.transform.parent.name=="B1 바늘 세탁·수선 purpose-built counter");
        Require(ticket.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off,"Claim slip shadow");
        var island=all.Single(r=>r.name=="laundry central folding island rounded worktop").bounds;
        var inset=all.Single(r=>r.name=="laundry central folding island inset stock shelf").bounds;
        var supplies=parts.Single(r=>r.name=="Baneul / order bands").bounds;
        Require(Mathf.Abs(supplies.min.y-inset.max.y)<.002f && supplies.min.x>island.min.x &&
            supplies.max.x<island.max.x && supplies.min.z>island.min.z && supplies.max.z<island.max.z,
            "Packing supplies must rest inside the folding island");
        var base04=washer.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="commercial machine vibration plinth");
        float gap=pier.bounds.min.x-base04.bounds.max.x;
        Require(gap>.08f && base04.bounds.min.x>18.36f,"Column or adjacent machine obstructed");
        var deck=all.Single(r=>r.name=="laundry alterations desk rounded worktop").bounds;
        var head=parts.Single(r=>r.name=="Baneul / lockstitch").bounds;
        Require(Mathf.Abs(head.min.y-deck.max.y)<.001f && head.min.x>deck.min.x && head.max.x<deck.max.x &&
            head.min.z>deck.min.z && head.max.z<deck.max.z,"Unseated sewing machine "+head);
        var lower=all.Single(r=>r.name=="laundry alterations desk inset stock shelf").bounds;
        Require(Mathf.Abs(parts.Single(r=>r.name=="Baneul / bolt shelf").bounds.min.y-lower.max.y)<.001f,
            "Unseated cloth bolts");
        Log("Baneul panes="+leaves.Length+" batches="+parts.Length+" gap="+gap.ToString("F3")+
            " triangles="+parts.Sum(r=>(int)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3));
    }

    static void CheckApparel(Transform market)
    {
        var shift=market.Find("Homeway closing shift");
        var all=market.GetComponentsInChildren<MeshRenderer>();
        var rods=all.Where(r=>r.name is "department sign ceiling support" or "aisle sign suspension rod").ToArray();
        Require(rods.Length==36 && rods.Count(r=>r.bounds.center.y<5)==24,"Sign suspension count");
        foreach(var rod in rods){
            var limits=rod.bounds;
            float top=limits.center.y<5?4.61f:10.01f;
            Require(Mathf.Abs(limits.max.y-top)<.001f && limits.size.y>.58f,
                "Detached or protruding support "+rod.name+" "+limits);
        }
        var staff=shift.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("Break / ",StringComparison.Ordinal)).ToArray();
        Require(staff.Length>=12 && staff.All(r=>r.sharedMaterial.mainTexture &&
            !r.GetComponent<Collider>() && r.bounds.min.y>5.49f && r.bounds.max.y<7.83f),"Staff fitout");
        var kitchenette=staff.Single(r=>r.name=="Break / kitchenette").bounds;
        var counter=all.Single(r=>r.name=="staff kitchenette worktop").bounds;
        var lunch=staff.Single(r=>r.name=="Break / late meal").bounds;
        var right=all.Single(r=>r.name=="staff laminate tabletop" && r.bounds.center.x>16).bounds;
        bool OnTop(Bounds a,Bounds support)=>Mathf.Abs(a.min.y-support.max.y)<.001f &&
            a.min.x>support.min.x && a.max.x<support.max.x && a.min.z>support.min.z && a.max.z<support.max.z;
        Require(OnTop(kitchenette,counter) && OnTop(lunch,right),
            $"Counter limits {kitchenette.min:F5}..{kitchenette.max:F5} on {counter.max:F5}, lunch {lunch.min:F5}..{lunch.max:F5} on {right.max:F5}");
        Require(all.Count(r=>r.name=="locker recessed steel door" &&
            r.sharedMaterial.GetFloat("_Smoothness")<.4f)==16,"Bright locker enamel");
        Require(all.Any(r=>r.name.StartsWith("Small props sector ",StringComparison.Ordinal) &&
            (r.bounds.center-new Vector3(22.4f,5.902f,43.061f)).sqrMagnitude<.0001f &&
            r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off),"Kitchen pull shadow");
        Log("Sign supports "+rods.Length+" staff batches "+staff.Length+" triangles="+staff.Sum(r=>
            (int)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3));
        Require(!all.Any(MarketPrototypeBuilderV7.RetiredKnitwear),"Legacy clothing overlaps the new stock");
        var desk=all.Single(r=>r.name=="oval ash display top" &&
            r.transform.parent.name=="2F 여성 니트 independent display");
        var cell=market.Cast<Transform>().Single(t=>t.name=="battery pickup - E" &&
            (t.position-MarketClosingImporter.KnitCellPosition).sqrMagnitude<.00001f);
        var card=cell.Find("paired cell backing card").GetComponent<MeshRenderer>();
        var b=card.bounds;
        Require(cell.gameObject.activeInHierarchy && card.enabled &&
            Mathf.Abs(b.min.y-desk.bounds.max.y)<.003f,"Unsupported 2F battery "+b);
        foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1}){
            var d=b.center+Vector3.Scale(new Vector3(x,0,z),b.extents)-desk.bounds.center;
            Require(Mathf.Pow(d.x/1.07f,2)+Mathf.Pow(d.z/.56f,2)<.98f,"Battery overhang");
        }
        int near=0,proxy=0;
        for(int i=0;i<10;i++){
            string label="Sooim - "+MarketClosingImporter.ApparelNames[i];
            var node=shift.Find(label);
            Require(node && node.gameObject.activeInHierarchy,"No "+label);
            var lod=node.GetComponent<LODGroup>();
            Require(lod && lod.lodCount==2,"No distance model for "+label);
            var primary=lod.GetLODs()[0].renderers.Single();
            var other=lod.GetLODs()[1].renderers.Single();
            Require(primary.sharedMaterial.GetTexture("_BumpMap") && primary.sharedMaterial.mainTexture,
                "No fabric weave for "+label);
            var g=primary.GetComponent<MeshFilter>().sharedMesh;
            var w=g.bounds;
            Require(w.min.x> -1.408f && w.max.x<1.408f && w.min.z> -.79f && w.max.z<.69f &&
                w.min.y>0 && w.max.y<1.945f && g.vertexCount<65535,label+" bounds "+w);
            near+=(int)g.GetIndexCount(0)/3;
            proxy+=(int)other.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3;
        }
        Require(proxy>0 && proxy<near*.42f,"Cloth distance mesh ratio");
        Log("Sooim islands 10 triangles="+near+" far="+proxy+" battery gap="+
            (b.min.y-desk.bounds.max.y).ToString("F4"));
    }

    static void CheckPharmacy(Transform market)
    {
        var shift=market.Find("Homeway closing shift");
        Require(!market.GetComponentsInChildren<MeshRenderer>().Any(MarketPrototypeBuilderV7.OldOnyuStock),
            "Old stock or shelf cards still visible at the public pharmacy");
        int full=0,proxy=0;
        for(int j=0;j<6;j++){
            var part=shift.Find("Onyu - bay "+(j+1));
            Require(part && part.gameObject.activeInHierarchy,"Missing care bay "+j);
            var lod=part.GetComponent<LODGroup>();
            Require(lod && lod.lodCount==2,"No care distance mesh");
            var near=lod.GetLODs()[0].renderers.Single();
            var far=lod.GetLODs()[1].renderers.Single();
            var b=near.bounds;
            float x=13+j*1.25f;
            Require(b.min.x>=x-.61f && b.max.x<=x+.61f && b.min.z> -9.802f && b.max.z< -9.365f &&
                b.min.y> -4.81f && b.max.y< -2.70f && near.sharedMaterial.mainTexture &&
                (b.center-far.bounds.center).magnitude<.03f,"Care bay outside shelf "+j+
                " from "+b.min.ToString("F4")+" to "+b.max.ToString("F4"));
            full+=(int)near.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3;
            proxy+=(int)far.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3;
        }
        Require(proxy>0 && proxy<full*.36f,"Pharmacy LOD ratio");
        Log("Onyu 6 bays triangles="+full+" far="+proxy);
    }
    static void CheckFlorist(Transform market)
    {
        var shift=market.Find("Homeway closing shift");
        var desk=market.Find("B1 and 1F frontage refinement/B1 화원 주문 포장대");
        Require(shift && desk && desk.Find("lipped commercial counter surface").gameObject.activeInHierarchy,
            "Florist anchor missing");
        Require(!desk.GetComponentsInChildren<Renderer>().Any(MarketPrototypeBuilderV7.IsOldFloristProp),
            "Old wrapping stock in the flower arrangement");
        foreach(string label in new[]{"Ipsae - counter","Ipsae - daisies","Ipsae - seasonal"}){
            Transform part=shift.Find(label);
            Require(part && part.gameObject.activeInHierarchy,label+" not installed");
            var lod=part.GetComponent<LODGroup>();
            Require(lod && lod.lodCount==2,label+" missing distance mesh");
            var near=lod.GetLODs()[0].renderers.Single();
            var far=lod.GetLODs()[1].renderers.Single();
            Require(near.sharedMaterial.mainTexture && far.sharedMaterial==near.sharedMaterial,label+" missing print");
            var b=near.bounds;
            bool counter=label.EndsWith("counter",StringComparison.Ordinal);
            float z=counter?12.28f:label.EndsWith("daisies",StringComparison.Ordinal)?-.65f:8.65f;
            float extent=counter?.705f:.90f;
            Require(b.min.z>=z-extent && b.max.z<=z+extent && b.min.x>=(counter?8.02f:8.74f) &&
                b.max.x<=(counter?8.65f:9.96f) && b.max.y< -3.36f &&
                (b.center-far.bounds.center).magnitude<.09f,label+" overhang "+b);
            int full=(int)near.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3;
            int proxy=(int)far.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3;
            Require(proxy>0 && proxy<full*.35f,label+" LOD ratio");
            Log(label+" bounds="+b+" triangles="+full+" far="+proxy);
        }
    }

    static void CheckCatch(Transform market)
    {
        var shift=market.Find("Homeway closing shift");
        Require(shift,"Closing model import failed");
        Require(!market.GetComponentsInChildren<MeshRenderer>().Any(MarketPrototypeBuilderV7.LegacyCounterFish),
            "Old counter fish overlap the new shipment");
        foreach(string label in new[]{"Catch - yellow croaker","Catch - blue mackerel"}){
            var at=shift.Find(label);
            Require(at && at.gameObject.activeInHierarchy,"No "+label);
            var render=at.GetComponent<MeshRenderer>();
            var b=render.bounds;
            var mat=render.sharedMaterial;
            var mesh=at.GetComponent<MeshFilter>().sharedMesh;
            bool gold=label.EndsWith("croaker",StringComparison.Ordinal);
            Require(b.min.x>(gold?-30.92f:-32.715f) && b.max.x<(gold?-28.956f:-30.92f)
                && b.min.z>27.21f && b.max.z<29.41f && b.min.y>.78f && b.max.y<.99f,
                label+" outside ice well "+b);
            Require(mesh && mesh.vertexCount>7000 && mesh.vertexCount<=65534 && mat && mat.mainTexture &&
                mat.GetTexture("_BumpMap") && mat.GetTexture("_MetallicGlossMap"),"Missing fish material or mesh");
            var lod=at.GetComponent<LODGroup>();
            Require(lod && lod.lodCount==2,"Missing catch LOD");
            var proxy=lod.GetLODs()[1].renderers.Single();
            int full=(int)mesh.GetIndexCount(0)/3,far=(int)proxy.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3;
            Require(far>0 && far<full*.15f && (proxy.bounds.center-b.center).magnitude<.05f,"Catch LOD mismatch");
            Log(label+" vertices="+mesh.vertexCount+" bounds="+b+" triangles="+full+" far="+far);
        }
    }
    static void Log(string s){Debug.Log("CLOSING "+s);File.AppendAllText(Dir+"/audit.txt",s+"\n");}
    static void Require(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
    static IEnumerator CheckPlay(MarketPlayer p,Transform set)
    {
        var pc=p.GetComponent<PlayerController>();
        var cc=p.GetComponent<CharacterController>();
        var v=p.viewCamera;
        var h=p.GetComponent<PlayerHiding>();
        var ambient=Object.FindAnyObjectByType<MarketClosingShift>();
        const System.Reflection.BindingFlags binding=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        var type=ambient.GetType();
        var method=type.GetMethod("TryCue",binding);
        var cueType=method.GetParameters().First().ParameterType;
        bool Cue(string id)=>(bool)method.Invoke(ambient,new[]{Enum.Parse(cueType,id)});
        string Playing()=>type.GetField("cue",binding).GetValue(ambient).ToString();
        void End()=>type.GetMethod("FinishCue",binding).Invoke(ambient,null);
        void Warp(Vector3 feet,float yaw=0){pc.Teleport(feet,Quaternion.Euler(0,yaw,0));Physics.SyncTransforms();}
        var mannequins=Object.FindObjectsByType<MannequinMonster>().Where(m=>m.alive).ToArray();
        Log($"CC r={cc.radius} height={cc.height} step={cc.stepOffset} game={MarketGame.Instance.failed} AI={mannequins.Length} hiding={h} sounds={Resources.LoadAll<AudioClip>("ClosingAudio").Length}");
        bool suppressed=false;
        foreach(var m in mannequins){
            var pos=m.transform.position;
            bool started=Cue("Above");
            Warp(pos-Vector3.forward*4.5f+Vector3.up*.1f);
            yield return null;

            for(int i=0;i<45 && !m.IsChasing;i++)yield return null;
            for(int i=0;i<4;i++)yield return null;
            bool canInterrupt=Cue("Scan")||Cue("Above");
            Log($"AI {m.name} state={m.CurrentState} observed={m.IsObserved} before={started} during={Playing()} allowNew={canInterrupt}");
            if(m.IsChasing){suppressed=started && !canInterrupt && Playing()=="None";break;}
        }
        End();
        foreach(var ai in Object.FindObjectsByType<MonoBehaviour>())if(ai is MarketThreat or MannequinMonster || ai.GetType().Name is "AjummaSampler" or "BunnyMonster")ai.enabled=false;
        Warp(new(0,.11f,-38));
        for(int i=0;i<3;i++)yield return null;
        var visibility=set.parent.GetComponent<MarketDetailVisibility>();
        {
            var floors=set.parent.GetComponent<MarketWestSlabVisibility>().slabs;
            var joined=MarketWestSlabVisibility.ContiguousCoverage(floors);
            // Split each generated strip at every original edge, then test every cell.
            foreach(var span in joined.Skip(floors.Length)){
                var cuts=floors.SelectMany(b=>new[]{b.min,b.max}).Append(span.min).Append(span.max);
                float[] Cut(int axis)=>cuts.Select(p=>p[axis]).Where(u=>u>=span.min[axis]&&u<=span.max[axis]).Distinct().OrderBy(u=>u).ToArray();
                var xs=Cut(0);var zs=Cut(2);
                for(int x=1;x<xs.Length;x++)
                for(int z=1;z<zs.Length;z++){
                    if(xs[x]-xs[x-1]<.0001f||zs[z]-zs[z-1]<.0001f)continue;
                    var point=new Vector3((xs[x]+xs[x-1])*.5f,span.center.y,(zs[z]+zs[z-1])*.5f);
                    Require(floors.Any(b=>b.Contains(point)),"Occlusion crosses an opening "+point);
                }
            }
            Require(joined.Length>floors.Length && joined.Length<=32,"Invalid slab coverage");
            Require(set.Cast<Transform>().Count(t=>t.name.StartsWith("Rail ")&&t.name.EndsWith(" / department"))==23,"Incomplete fixture print");
            Require(set.Cast<Transform>().Count(t=>t.name.StartsWith("Display / Rail refills "))==23,"Incomplete impulse trays");
            Require(set.Cast<Transform>().Count(t=>t.name.StartsWith("Footwear ")&&t.name.EndsWith(" / rail frames"))==6,"Missing shoe display");
            Log($"Closed floor masks {floors.Length} -> {joined.Length} openings clear, 23 racks + 6 footwear islands");
        }
        {
            var eye=v.transform.position;
            var filters=visibility.shelfFilters;
            var pairs=visibility.aisleStock.levels;
            visibility.Configure(true);
            v.transform.position=new Vector3(38,6.6f,-36);
            visibility.Refresh();
            int distant=Enumerable.Range(0,filters.Length).Count(i=>filters[i].sharedMesh==pairs[i].distant);
            Require(distant==filters.Length,"Missing distant shelf variants "+distant);
            int restored=0;
            for(int i=0;i<filters.Length;i++){
                var b=filters[i].GetComponent<MeshRenderer>().bounds;
                v.transform.position=b.center;visibility.Refresh();
                Require(filters[i].sharedMesh==pairs[i].full,"No near shelf "+i);
                v.transform.position=b.center+Vector3.right*(b.extents.x+pairs[i].range+.65f);visibility.Refresh();
                Require(filters[i].sharedMesh==pairs[i].full,"Unstable near shelf "+i);
                v.transform.position+=Vector3.right;visibility.Refresh();
                Require(filters[i].sharedMesh==pairs[i].distant,"No far shelf "+i);
                v.transform.position-=Vector3.right;visibility.Refresh();
                Require(filters[i].sharedMesh==pairs[i].distant,"Unstable far shelf "+i);
                restored++;
            }
            visibility.Configure(false);
            Require(Enumerable.Range(0,filters.Length).All(i=>filters[i].sharedMesh==pairs[i].full),"Shelf reset failed");
            var renderersForTrim=set.parent.GetComponentsInChildren<MeshRenderer>();
            var inspected=renderersForTrim.Where(piece=>piece.enabled &&
                !piece.forceRenderingOff && piece.name is ("stitched strap fold and attachment" or
                "die cast zipper carriage" or "maker tab two woven threads" or
                "handle fixing rosette" or "upper hinge pin" or "door rubber gasket bottom")).ToArray();
            v.transform.position=new Vector3(100,7,100);
            visibility.Configure(true);
            var hiddenTrim=inspected.Where(piece=>piece.forceRenderingOff).ToArray();
            int bagParts=hiddenTrim.Count(piece=>piece.name=="stitched strap fold and attachment");
            int doorParts=hiddenTrim.Count(piece=>piece.name is "upper hinge pin" or "handle fixing rosette");
            Require(bagParts>0 && doorParts>0,"Missing trim culling. Bags "+bagParts+" doors "+doorParts);
            foreach(var part in hiddenTrim){
                v.transform.position=part.bounds.center;
                visibility.Refresh();
                Require(!part.forceRenderingOff,"Trim did not return "+part.name);
            }
            v.transform.position=new Vector3(100,7,100);visibility.Refresh();
            visibility.Configure(false);
            Require(inspected.All(piece=>!piece.forceRenderingOff),"Trim reset failed");
            Log($"Fitting trim sample {hiddenTrim.Length} near/far/reset OK, strap={bagParts} door={doorParts}");
            var choices=visibility.aisleStock.apparel;
            Require(choices!=null && choices.Length==35 && choices.All(piece=>piece.full && piece.distant &&
                piece.distant.GetIndexCount(0)<piece.full.GetIndexCount(0)), "Missing clothing distance patterns");
            var cuts=choices.ToDictionary(piece=>piece.full,piece=>piece.distant);
            var profiles=visibility.clothSamples.Where(r=>r.enabled && r.gameObject.activeInHierarchy &&
                !r.isPartOfStaticBatch && !r.GetComponentInParent<MarketProduct>() &&
                !r.GetComponentInParent<Rigidbody>() && !r.GetComponentInParent<MarketInteractable>())
                .Select(r=>r.GetComponent<MeshFilter>()).Where(f=>f && f.sharedMesh && cuts.ContainsKey(f.sharedMesh))
                .Select(f=>(filter:f,volume:f.GetComponent<MeshRenderer>().bounds,full:f.sharedMesh)).ToArray();
            Require(profiles.Length>=100,"No 2F rail transitions "+profiles.Length);
            visibility.Configure(true);
            foreach(var piece in profiles){
                v.transform.position=piece.volume.center;visibility.Refresh();
                Require(piece.filter.sharedMesh==piece.full,"Rail close detail "+piece.filter.name);
                v.transform.position+=Vector3.forward*12;visibility.Refresh();
                Require(piece.filter.sharedMesh==cuts[piece.full],"Rail distant shape "+piece.filter.name);
                v.transform.position=piece.volume.center+Vector3.forward*(piece.volume.extents.z+9.25f);visibility.Refresh();
                Require(piece.filter.sharedMesh==cuts[piece.full],"Rail distance chatter");
            }
            visibility.Configure(false);
            Require(profiles.All(piece=>piece.filter.sharedMesh==piece.full),"Rail reset");
            var ranges=set.GetComponentsInChildren<MeshRenderer>().Where(piece=>piece.sharedMaterial &&
                piece.sharedMaterial.name=="Homeway | short runs").ToArray();
            Require(ranges.Count(piece=>piece.name.StartsWith("Short run - "))==4 &&
                ranges.Count(piece=>piece.name.StartsWith("Capsule rail "))==8,"Missing range fittings");
            Log($"Rail transitions {profiles.Length} near={profiles.Sum(piece=>(long)piece.full.GetIndexCount(0)/3)} far={profiles.Sum(piece=>(long)cuts[piece.full].GetIndexCount(0)/3)} return=OK, displays={ranges.Length}");
            v.transform.position=eye;visibility.Configure(true);
            Log("Shelf distance transitions "+restored+"/"+filters.Length+" hysteresis=OK reset=OK");
        }
        if (LayerMask.NameToLayer("Market Small Props") < 0)
        {
            var allFilms=set.parent.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name=="thin clear PET with formed base").ToArray();
            var fixedFilms=set.parent.GetComponent<MarketWestSlabVisibility>().staticStock
                .Where(r=>r && r.name=="thin clear PET with formed base" && !r.GetComponentInParent<Rigidbody>() && !r.GetComponentInParent<MarketProduct>()).ToHashSet();
            var eye=v.transform.position;
            var exact=fixedFilms.First().bounds.center;
            int distant=fixedFilms.Count(r=>!r.enabled);
            int moving=allFilms.Count(r=>!fixedFilms.Contains(r) && r.enabled);
            Require(distant>0 && moving==allFilms.Length-fixedFilms.Count,"PET pickup visibility");
            v.transform.position=exact;visibility.Refresh();
            const float distance=MarketDetailVisibility.FilmDistance;
            int near=fixedFilms.Count(r=>(r.bounds.center-exact).sqrMagnitude<distance*distance);
            Require(distance>=5 && near>0 && !fixedFilms.Any(r=>!r.enabled && (r.bounds.center-exact).sqrMagnitude<distance*distance),"Missing PET close detail");
            Require(!fixedFilms.Any(r=>r.enabled && (r.bounds.center-exact).sqrMagnitude>=(distance+1.5f)*(distance+1.5f)),"PET distance leak");
            var sample=fixedFilms.First();
            v.transform.position=exact+Vector3.right*(distance+.75f);visibility.Refresh();
            Require(sample.enabled,"PET unloaded before leaving transition band");
            v.transform.position+=Vector3.right*2;visibility.Refresh();
            Require(!sample.enabled,"PET was not released at distance");
            v.transform.position-=Vector3.right*2;visibility.Refresh();
            Require(!sample.enabled,"Unstable PET transition");
            v.transform.position=exact;visibility.Refresh();
            Require(sample.enabled,"PET did not return");
            v.transform.position=eye;
            visibility.Configure(false);
            Require(allFilms.All(r=>r.enabled),"Disabled culling did not restore PET");
            visibility.Configure(true);
            Log($"PET fixed={fixedFilms.Count} farHidden={distant} nearRestored={near} portable={moving} reset=OK");
        }
        int hidden=0,blocked=0;
        var spots=Object.FindObjectsByType<HideSpot>();
        foreach(var spot in spots){
            if(!spot.hidePoint || !spot.exitPoint){Log("No Exit: "+spot.name);continue;}
            Warp(spot.exitPoint.position);
            if(h.Enter(spot) && h.IsHidden){hidden++;h.Exit();}
            cc.Move(Vector3.down*.1f);
            if(Vector3.Distance(p.transform.position,spot.exitPoint.position)>.45f || !cc.enabled || h.IsHidden || pc.IsMovementLocked)blocked++;
        }
        Log($"Hide transition {hidden}/{spots.Length} locked/displaced {blocked}");
        Require(spots.Length>0 && hidden==spots.Length && blocked==0,"Hide transitions");
        var fire=Object.FindObjectsByType<MarketSwingDoor>().Where(d=>d.name.Contains("fire door")).ToArray();
        Warp(new(0,.12f,-38));
        foreach(var d in fire)if(!d.isOpen)d.Toggle();
        float t=Time.time+.96f;while(Time.time<t)yield return null;
        pc.enabled=false;
        Physics.SyncTransforms();
        Log($"Fire doors {fire.Count(d=>d.isOpen && Quaternion.Angle(d.transform.localRotation,Quaternion.identity)>80)}/{fire.Length}");
        Require(fire.Length==6 && fire.All(d=>d.isOpen && Quaternion.Angle(d.transform.localRotation,Quaternion.identity)>80),"Fire doors");
        int routes=0,good=0;
        bool Walk(Vector3 target)
        {
            routes++;
            for(int i=0;i<400;i++){
                var delta=target-p.transform.position;delta.y=0;
                if(delta.magnitude<.065f)break;
                cc.Move(Vector3.ClampMagnitude(delta,.079f)+Vector3.down*.06f);
            }
            cc.Move(Vector3.down*.08f);
            bool ok=Vector3.Distance(p.transform.position,target)<.37f;
            if(ok)good++;else Log("blocked "+target+" reached "+p.transform.position);
            return ok;
        }
        foreach(var lane in Object.FindObjectsByType<MarketEscalator>()){
            var x=lane.transform.position.x;var y=lane.transform.position.y;
            Warp(new(x,y+.12f,-7));Walk(new(x,y+5,7));
            Warp(new(x,y+5.12f,7));Walk(new(x,y,-7));
        }
        foreach(float x in new[]{-46,46})foreach(float y in new[]{-5,0}){
            Vector3[] path={new(x,y,-31.8f),new(x,y,-34),new(x-1.5f,y,-34),new(x-1.5f,y+2.5f,-40.8f),new(x+1.5f,y+2.5f,-40.8f),new(x+1.5f,y+5,-34),new(x,y+5,-34),new(x,y+5,-31.8f)};
            Warp(path[0]+Vector3.up*.12f);
            for(int i=1;i<path.Length;i++)if(!Walk(path[i]))break;
            Warp(path[7]+Vector3.up*.12f);
            for(int i=6;i>=0;i--)if(!Walk(path[i]))break;
        }
        foreach(var path in new (Vector3 a,Vector3 b)[]{
            (new(0,0,-39),new(0,0,-33)),(new(2.6f,0,-38),new(2.6f,0,-32.9f)),
            (new(4.6f,0,-38),new(4.6f,0,-32.9f)),(new(-5.5f,0,-19),new(-5.5f,0,-1)),
            (new(0,-5,-27),new(0,-5,-11.4f)),(new(-1.18f,-5,-11.4f),new(-1.18f,-5,-8.5f)),(new(1.18f,-5,-11.4f),new(1.18f,-5,-8.5f)),(new(-3,5,-13),new(4,5,-13))}){
            Warp(path.a+Vector3.up*.12f);Walk(path.b);
        }
        Log($"Paths {good}/{routes}");
        Require(routes>=72 && good==routes,"Traversal");
        foreach(var (a,point) in new (string,Vector3)[]{
            ("Scan",new(0,.1f,-38)),("Cart",new(9,.1f,-38)),("Dark",new(0,.1f,-29)),("Fall",new(-5.6f,.1f,-19)),
            ("Checkout",new(36,.1f,-29)),("Call",new(15,5.1f,-28)),("Door",new(-3,.1f,36.5f)),
            ("Wheel",new(-27,-4.9f,-5)),("Page",new(0,-4.9f,-26)),("Silence",new(0,.1f,-24)),
            ("Above",new(-20,5.1f,15)),("Pipe",new(-12,-4.9f,-18))}){
            if(a=="Dark"){
                Warp(new Vector3(2.7f,.11f,-33.1f));yield return null;yield return null;
            }
            Warp(point);
            for(int j=0;j<4;j++)yield return null;
            bool trigger=Cue(a), overlap=trigger&&Cue("Above");
            if(trigger){
                t=Time.time+(a=="Door"?3.8f:a=="Fall"?1.0f:a=="Cart"?4.2f:.33f);
                while(Time.time<t)yield return null;
            }
            Log($"Event {a} trigger={trigger} overlap={overlap} active={Playing()} sources={ambient.GetComponentsInChildren<AudioSource>().Count(s=>s.isPlaying)}");
            Require(trigger&&!overlap,a+" cue");
            End();
        }
        Log("Cart final "+set.Find("Rolling cart").position+" doors open "+Object.FindObjectsByType<MarketSwingDoor>().Count(d=>d.isOpen && d.name.Contains("고 문")));
        pc.enabled=true;
        Warp(new(0,.12f,-38));
        for(int j=0;j<8;j++)yield return null;
        var targets=Object.FindObjectsByType<MarketInteractable>();
        var panel=targets.Single(b=>b.kind==MarketInteractable.Kind.Install);
        panel.Use();
        Require(!MarketFusePuzzle.Instance.Installed,"Early mount");
        Log("Early install "+MarketFusePuzzle.Instance.Installed);
        foreach(var f in targets.Where(b=>b.kind==MarketInteractable.Kind.Fuse)){f.Use();f.Use();}
        Require(!MarketFusePuzzle.Instance.Installed && MarketGame.Instance.fuses==3,"Pickup count");
        Log("Before panel "+MarketFusePuzzle.Instance.Installed+" fuses "+MarketGame.Instance.fuses);
        panel.Use();
        t=Time.time+1.74f;while(Time.time<t)yield return null;
        string pathSave=Dir+"/sample.json";
        bool saved=MarketCheckpoint.Instance.TrySaveAt(pathSave,out string note);
        Log($"Lights after {set.GetComponentsInChildren<Light>().Count(q=>q.isActiveAndEnabled && q.intensity>.01f)}");
        bool valid=saved && MarketCheckpoint.ContinueFrom(pathSave);
        Require(valid && MarketFusePuzzle.Instance.Installed,"Power and checkpoint");
        Log($"Power {MarketFusePuzzle.Instance.Installed} ambient {RenderSettings.ambientSkyColor} saveSample {saved} validated {valid} {note}");
        if(saved){
            UnityEngine.SceneManagement.SceneManager.LoadScene("MarketPrototype_v7");
            yield return null;yield return null;
            while(!MarketRenderPreparation.IsReady)yield return null;
            t=Time.time+1.9f;while(Time.time<t)yield return null;
            Require(MarketGame.Instance.fuses==3 && MarketFusePuzzle.Instance.Installed &&
                !Object.FindObjectsByType<MarketInteractable>().Any(q=>q.kind==MarketInteractable.Kind.Fuse) &&
                Object.FindObjectsByType<MarketClosingShift>().Length==1,"Checkpoint restore");
            Log($"Restored fuses={MarketGame.Instance.fuses} installed={MarketFusePuzzle.Instance.Installed} power={RenderSettings.ambientSkyColor} pickupCount={Object.FindObjectsByType<MarketInteractable>().Count(q=>q.kind==MarketInteractable.Kind.Fuse)} directors={Object.FindObjectsByType<MarketClosingShift>().Length}");
        }
        Require(suppressed,"Chase suppression not verified");
        Log("FINISHED");
    }

    // Collect a conservative estimate outside the timed samples, in editor only.
    // Includes occluded geometry in the frustum and excludes the shadow pass.
    // Pick even batched non-colliding props, from the same camera that produced the JPEG.
    static void InspectPixel(Camera camera,string name,int x,int y){
        var ray=camera.ViewportPointToRay(new Vector3((x+.5f)/1920,1-(y+.5f)/1080,0));
        var hits=new List<(float distance,string description)>();
        foreach(var r in Object.FindObjectsByType<MeshRenderer>()){
            if(!r.enabled || !r.bounds.IntersectRay(ray,out float t) || t>14 ||
                !r.TryGetComponent<MeshFilter>(out var mf) || !mf.sharedMesh)continue;
            var mesh=mf.sharedMesh;
            if(!mesh.isReadable){
                if(r.bounds.size.sqrMagnitude<1)hits.Add((t,r.name+" bounds only"));
                continue;
            }
            var tr=r.transform;
            var o=tr.InverseTransformPoint(ray.origin);
            var d=tr.InverseTransformVector(ray.direction);
            var vertices=mesh.vertices;var ix=mesh.triangles;
            float near=14;int index=-1;
            for(int i=0;i<ix.Length;i+=3){
                var a=vertices[ix[i]];var e=vertices[ix[i+1]]-a;var f=vertices[ix[i+2]]-a;
                var h=Vector3.Cross(d,f);float det=Vector3.Dot(e,h);
                if(Mathf.Abs(det)<1e-12f)continue;
                var s=o-a;float u=Vector3.Dot(s,h)/det;
                if(u<0||u>1)continue;
                var q=Vector3.Cross(s,e);float w=Vector3.Dot(d,q)/det;
                if(w<0||w+u>1)continue;
                float distance=Vector3.Dot(f,q)/det;
                if(distance<=0 || distance>=near)continue;
                near=distance;index=i;
            }
            if(index>=0)hits.Add((near,$"{r.name} {r.sharedMaterial?.name} v={ix[index]} tri={index/3} at {ray.GetPoint(near):F4}"));
        }
        Log($"Inspect {name} {x} {y} "+string.Join(" | ",hits.OrderBy(h=>h.distance).Take(3).Select(h=>h.description)));
    }
    static void StockCost(Camera v,string name){
        var planes=GeometryUtility.CalculateFrustumPlanes(v);
        var distances=v.layerCullDistances;
        var visible=new List<(string bucket,int tris)>();
        foreach(var r in Object.FindObjectsByType<MeshRenderer>()){
            if(!r.enabled || r.forceRenderingOff || (v.cullingMask&(1<<r.gameObject.layer))==0)continue;
            float far=distances[r.gameObject.layer];
            if(far>0 && r.bounds.SqrDistance(v.transform.position)>far*far)continue;
            if(!GeometryUtility.TestPlanesAABB(planes,r.bounds))continue;
            if(!r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh)continue;
            Mesh mesh=f.sharedMesh;
            int tris=0;
            for(int i=0;i<mesh.subMeshCount;i++)tris+=(int)mesh.GetIndexCount(i)/3;
            string key=r.name.StartsWith("Display /")?"Closing display":
                r.name.StartsWith("Stock silhouette")?"Shelf sector":
                r.name.StartsWith("Small props")?"Prop sector":
                r.sharedMaterial?r.sharedMaterial.name:"no material";
            visible.Add((key,tris));
        }
        var buckets=visible.GroupBy(a=>a.bucket).Select(g=>(bucket:g.Key,count:g.Count(),tris:g.Sum(a=>a.tris)))
            .OrderByDescending(g=>g.tris).Take(32);
        File.WriteAllLines(Dir+"/"+name+"-geometry.tsv",buckets.Select(g=>$"{g.bucket}\t{g.count}\t{g.tris}"));
    }

    static IEnumerator Pass(){
        Application.runInBackground=true;
        Log("Play "+SystemInfo.graphicsDeviceName+" "+Screen.width+"x"+Screen.height);
        for(int i=0;i<8 || !MarketRenderPreparation.IsReady;i++)yield return null;
        var p=MarketPlayer.Instance;var v=p.viewCamera;var torch=p.GetComponentInChildren<Flashlight>(true);
        Log($"ready {MarketRenderPreparation.ElapsedMilliseconds:F0}ms {p.transform.position} {v.transform.position} fov={v.fieldOfView} torch={torch.HasFlashlight}");
        if(SessionState.GetString(Tag,"").StartsWith("check")){
            var probe=CheckPlay(p,Object.FindAnyObjectByType<MarketDetailVisibility>().transform.Find("Homeway closing shift"));
            while(probe.MoveNext())yield return null;
            yield break;
        }
        foreach(var ai in Object.FindObjectsByType<MonoBehaviour>()) if(ai is MarketThreat or MannequinMonster || ai.GetType().Name is "AjummaSampler" or "BunnyMonster") {Log(ai.GetType().Name+" "+ai.name+" "+ai.transform.position);ai.enabled=false;}
        var set=Object.FindAnyObjectByType<MarketDetailVisibility>().transform.Find("Homeway closing shift");
        var back=set.Find("One till still open").GetComponent<Renderer>().sharedMaterial;
        Log($"Set {set.childCount} {set.GetComponentsInChildren<Light>().Length} {set.GetComponentsInChildren<LODGroup>().Length} film {Object.FindObjectsByType<MarketSwingDoor>().Count(d=>d.transform.Find("Cold edge on glass"))} Keywords {string.Join(",",back.shaderKeywords)} emission {back.GetColor("_EmissionColor")} sky {RenderSettings.ambientSkyColor} controllers {Object.FindObjectsByType<MarketClosingShift>().Length}");
        var pc=p.GetComponent<PlayerController>();pc.enabled=false;p.GetComponent<CharacterController>().enabled=false;
        var rt=new RenderTexture(1920,1080,24);v.targetTexture=rt; v.aspect=16f/9;v.enabled=true;
        var pix=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        var shots=new (string name,Vector3 pos,Vector3 aim)[]{
            ("B1-mall",new(0,-3.38f,-26),new(-6,-3.62f,-11)),
            ("B1-cafe",new(-11,-3.38f,-17),new(-18,-3.91f,-16)),
            ("B1-service",new(33,-3.38f,-16),new(44,-3.62f,-16)),
            ("B1-dine",new(-11,-3.38f,4),new(-16,-4f,1.55f)),
            ("B1-vanity",new(-20,-3.38f,26),new(-20.2f,-3.8f,24)),
            ("B1-storage",new(-33,-3.38f,-16),new(-45,-3.6f,-16)),
            ("1F-sampling",new(-26.1f,1.62f,1.2f),new(-26.2f,1.38f,7.5f)),
            ("1F-entrance",new(-3,1.62f,-39),new(-1,1.3f,-44)),
            ("1F-crossing",new(-2.8f,1.62f,-23),new(-7.2f,1.75f,-16)),
            ("1F-home",new(26,1.62f,-13),new(40,1.3f,-16)),
            ("1F-checkout",new(6.2f,1.62f,-29),new(8,1.10f,-30.3f)),
            ("B1-florist",new(6,-3.38f,-1),new(15,-3.61f,4)),
            ("B1-cafeTable",new(-14.8f,-3.38f,-17.1f),new(-16.5f,-4.16f,-18.2f)),
            ("2F-void",new(2,6.62f,-13),new(-4,4.8f,5)),
            ("2F-wall",new(-46,6.62f,19),new(-49,6.3f,20)),
            ("2F-accessories",new(-8,6.62f,12),new(-12,6.2f,23)),
            ("1F-entry",new(0,1.62f,-38),new(5,1.45f,-28)),
            ("1F-belt",new(5.7f,1.62f,-32.6f),new(8,1.03f,-29.9f)),
            ("1F-produce",new(-31,1.62f,-13),new(-31,1.33f,-4)),
            ("1F-aisle",new(-5.5f,1.62f,-19),new(-6.5f,1.42f,-4)),
            ("1F-cold",new(1.2f,1.62f,35.5f),new(-3,1.33f,31)),
            ("1F-fish",new(-27,1.62f,25),new(-28,1.3f,29)),
            ("1F-meat",new(-39,1.62f,25),new(-40,1.25f,30)),
            ("1F-lift",new(37,1.62f,-10),new(37,4,1)),
            ("2F-fitting",new(-33,6.62f,29.6f),new(-31.6f,6.05f,32.9f)),
            ("2F-cloth",new(-32,6.62f,-30),new(-35,6.35f,-17)),
            ("2F-desk",new(15,6.62f,-28),new(18,6.3f,-23)),
            ("2F-travel",new(39,6.62f,-25),new(46,6.25f,-18)),
        };
        if(SessionState.GetString(Tag,"").StartsWith("close"))shots=new (string name,Vector3 pos,Vector3 aim)[]{
            ("Fish",new(-29.62f,1.55f,26.64f),new(-29.91f,.87f,27.8f)),
            ("Cold",new(-2,1.6f,33.62f),new(-2.75f,1.52f,32.08f)),
            ("Ticket",new(17.75f,6.62f,-24.1f),new(18.3f,6.52f,-23.1f)),
            ("Belt",new(6.8f,1.61f,-30.02f),new(8,1.11f,-29.77f)),
            ("Cafe",new(-15.55f,-3.4f,-18.24f),new(-16.5f,-4.16f,-18.2f)),
            ("Fitting",new(-31.55f,6.48f,31.25f),new(-31.71f,5.18f,32.28f)),
            ("Firedoor",new(46,1.61f,-29.35f),new(46,1.64f,-33)),
            ("Plant",new(44.5f,-3.38f,-17),new(47.9f,-3.3f,-16)),
            ("Counter",new(-25.45f,1.57f,6.54f),new(-26,1.15f,8)),
            ("Upper",new(4.6f,6.62f,-11.2f),new(-4,3.8f,5)),
            ("Mid",new(-3.4f,1.62f,1.7f),new(2,4,0)),
            ("Entry",new(-4f,1.61f,-41.4f),new(-5,1.6f,-43.6f)),
        };
        if(SessionState.GetString(Tag,"").StartsWith("stock"))shots=new (string name,Vector3 pos,Vector3 aim)[]{
            ("B1-bakery",new(-5.62f,-3.42f,-19.25f),new(-5.8f,-3.72f,-17.8f)),
            ("B1-care",new(13.68f,-3.41f,-11.7f),new(14,-3.74f,-9.5f)),
            ("B1-laundry",new(9.85f,-3.42f,26.7f),new(11.6f,-4.02f,27.3f)),
            ("B1-flower",new(6.91f,-3.42f,11.8f),new(8.4f,-3.89f,12.31f)),
            ("B1-optical",new(-14.1f,-3.4f,-28.4f),new(-14.8f,-3.99f,-29.57f)),
            ("B1-deli",new(-4.9f,-3.42f,-22f),new(-5.6f,-3.45f,-17.77f)),
            ("1F-butcher",new(-39.32f,1.6f,25.58f),new(-39.8f,1.02f,27.8f)),
            ("1F-sea",new(-24.88f,1.61f,26.29f),new(-24.26f,.75f,28.15f)),
            ("1F-ice",new(-29.68f,1.63f,26.24f),new(-29.4f,.9f,28.09f)),
            ("1F-pack",new(-19.28f,1.62f,23.64f),new(-19.08f,.94f,24.84f)),
            ("1F-showroom",new(35.22f,1.62f,22.27f),new(36.22f,1.29f,25)),
            ("1F-snack",new(-5.63f,1.62f,-12.6f),new(-7.5f,1.62f,-12.25f)),
            ("2F-trunks",new(46.2f,6.57f,20.9f),new(48.8f,6.31f,21)),
            ("2F-leather",new(46.55f,6.57f,28.8f),new(48.8f,6.34f,29.7f)),
            ("2F-shoes",new(-9.1f,6.6f,13.41f),new(-10,5.92f,15)),
            ("2F-womens",new(-35.63f,6.62f,-29.71f),new(-37.5f,5.94f,-29.5f)),
            ("2F-knit",new(-32.8f,6.58f,-25.04f),new(-32.6f,6.01f,-23.6f)),
            ("2F-staff",new(15.13f,6.6f,34.93f),new(15.65f,5.78f,36.5f)),
        };
        // Supplemental views look down behind the display lip and directly at each sign.
        // Keep these apart from the matched positions used in the before/after gallery.
        if(SessionState.GetString(Tag,"").StartsWith("views"))
            shots=shots.Concat(new (string name,Vector3 pos,Vector3 aim)[]{
                ("detail-Kids",new(-47.56f,6.53f,19.81f),new(-48.82f,5.48f,20)),
                ("detail-Cafe",new(-17.94f,-3.38f,-18.89f),new(-18.1f,-2.63f,-22.60f)),
                ("detail-Rinse",new(-20.45f,-3.38f,-17.66f),new(-21.91f,-3.89f,-18.13f)),
                ("detail-Meal",new(-13.48f,-3.38f,-.91f),new(-13.42f,-4.08f,-2.45f)),
                ("detail-Wall",new(-46.17f,6.62f,-16.22f),new(-48.67f,7.05f,-15.81f)),
                ("detail-Mackerel",new(-31.82f,1.58f,26.73f),new(-31.69f,.87f,27.97f)),
                ("detail-Ipsae",new(7.39f,-3.52f,12.64f),new(8.35f,-3.89f,12.41f)),
                ("detail-Bench",new(7.77f,-3.48f,-.45f),new(9.35f,-4.125f,-.65f)),
                ("detail-Pots",new(8.24f,-3.48f,7.22f),new(9.35f,-4.35f,8.65f)),
                ("detail-Onyu",new(16.16f,-3.48f,-10.98f),new(16.03f,-3.69f,-9.54f)),
                ("detail-Hooks",new(15.28f,-3.42f,-10.53f),new(15.77f,-3.53f,-9.59f)),
                ("detail-Weave",new(-33.15f,6.46f,-24.12f),new(-33.05f,5.97f,-23.4f)),
                ("detail-Battery",new(-31.53f,6.43f,-24.3f),new(-32.14f,5.87f,-23.49f)),
                ("detail-Casual",new(-22.54f,6.54f,-21.32f),new(-22.5f,5.98f,-23.5f)),
                ("detail-Denim",new(-12.32f,6.57f,-25.3f),new(-12.42f,5.78f,-23.6f)),
                ("detail-Tees",new(-32.72f,6.57f,-3.39f),new(-32.5f,5.93f,-1.58f)),
                ("detail-Cardigan",new(-22.37f,6.55f,.34f),new(-22.5f,5.82f,-1.47f)),
                ("detail-Junior",new(-32.33f,6.57f,7.75f),new(-32.6f,5.84f,9.55f)),
                ("detail-Outer",new(-22.39f,6.54f,7.26f),new(-22.59f,5.98f,9.5f)),
                ("detail-Basics",new(-12.88f,6.57f,11.4f),new(-12.62f,5.71f,9.68f)),
                ("detail-Lounge",new(-32.88f,6.56f,18.42f),new(-32.52f,5.9f,20.36f)),
                ("detail-Knit",new(-22.31f,6.57f,18.7f),new(-22.57f,5.72f,20.35f)),
                ("detail-Kitchen",new(22.25f,6.60f,41.38f),new(22.39f,6.14f,43.46f)),
                ("detail-Roster",new(22.39f,6.64f,42.44f),new(22.4f,7.18f,44.54f)),
                ("detail-Supper",new(16.57f,6.5f,35.78f),new(16.69f,5.8f,36.43f)),
                ("detail-Lockers",new(12.75f,6.63f,39.91f),new(13.33f,6.02f,42.26f)),
                ("detail-Signs",new(-2.11f,1.61f,-20.65f),new(-1.74f,3.95f,-18f)),
                ("detail-Slabs",new(-.82f,6.57f,-19.51f),new(-.77f,5.05f,-18f)),
                ("detail-Tailor",new(10.63f,-3.54f,27.13f),new(11.61f,-3.965f,27.35f)),
                ("detail-Sewing",new(12.82f,-3.43f,26.57f),new(11.68f,-3.97f,27.31f)),
                ("detail-Wash",new(15.21f,-3.4f,25.87f),new(16.8f,-3.92f,29.79f)),
                ("detail-Pepper",new(-30.31f,1.58f,-10.12f),new(-30.1f,.91f,-8.41f)),
                ("detail-Quilt",new(-36.94f,6.65f,-29.85f),new(-38.04f,6.54f,-30.2f)),
                ("detail-Zip",new(-27.66f,6.59f,-31.95f),new(-27.5f,6.47f,-30.85f)),
                ("detail-Welt",new(-39.12f,6.61f,-30.56f),new(-38.04f,6.54f,-30.2f)),
                ("detail-Daypack",new(39.66f,6.44f,-25.3f),new(39.72f,6.09f,-24.1f)),
                ("detail-Tote",new(40.62f,6.42f,-25.28f),new(40.42f,6.05f,-24.1f)),
                ("detail-Satchel",new(-6.21f,-3.53f,3.68f),new(-4.92f,-4.09f,3.6f)),
                ("detail-Backpack",new(-6.09f,-3.63f,3.07f),new(-4.92f,-4.05f,3.11f)),
                ("detail-Handbag",new(-3.02f,-3.69f,5.41f),new(-4.28f,-4.08f,5.32f)),
                ("detail-Binding",new(-36.86f,6.46f,3.19f),new(-38.04f,6.17f,2.79f)),
                ("detail-Scarlet",new(-31.62f,1.57f,-8.73f),new(-30.72f,1.19f,-8.08f)),
                ("detail-ProduceRear",new(-28.71f,1.51f,-5.75f),new(-30.15f,.94f,-8.04f)),
                ("detail-Pear",new(-35.39f,1.54f,-3.76f),new(-39.42f,.9f,-1.44f)),
                ("detail-Apple",new(-38.8f,1.6f,-18.42f),new(-39.36f,1.08f,-14.9f)),
                ("detail-Citrus",new(-37.36f,1.57f,10.27f),new(-39.11f,.97f,14.12f)),
                ("detail-Potato",new(-32.67f,1.59f,-4.03f),new(-30.2f,1.1f,0)),
                ("detail-Onion",new(-31.7f,1.55f,-18.93f),new(-29.6f,.85f,-14.52f)),
                ("detail-Spring",new(-26.39f,1.51f,12.53f),new(-29.95f,1.08f,15.26f)),
                ("detail-Tomato",new(-21.48f,1.58f,-18.93f),new(-22f,1.03f,-15)),
                ("detail-Cucumber",new(-24.8f,1.56f,-3.55f),new(-22f,.88f,0)),
                ("detail-Yam",new(-20.8f,1.56f,11.15f),new(-22.1f,.94f,14.59f)),
                ("detail-Caps",new(8.56f,1.6f,-15.16f),new(10,1.34f,-15.61f)),
                ("detail-Rims",new(11.61f,1.58f,-6.38f),new(10.2f,1.36f,-6.93f)),
                ("detail-BottleLane",new(8.12f,1.6f,-20.07f),new(9.59f,1.51f,-5.26f)),
                ("detail-LongView",new(-31.57f,1.6f,-20.14f),new(-28.26f,1.04f,-7.84f)),
                ("detail-Pillar",new(19.5f,-3.4f,27.19f),new(19.8f,-3.84f,29.72f)),
                ("detail-Dry",new(22.32f,-3.41f,26.95f),new(24.85f,-3.66f,26.49f)),
                ("detail-Collection",new(14.86f,-3.45f,27.72f),new(16.69f,-3.98f,27.42f)),
                ("detail-Iron",new(18.76f,-3.46f,25.24f),new(20.76f,-3.94f,27.62f)),
                ("detail-LaundryHall",new(7.22f,-3.38f,23.7f),new(12.97f,-3.59f,23.55f)),
                ("detail-Pickup",new(9.04f,-3.4f,20.53f),new(11.28f,-3.69f,19.68f)),
                ("detail-Sorting",new(15.52f,-3.45f,21.69f),new(16.37f,-4f,19.66f)),
                ("detail-Cooling",new(18.56f,-3.48f,-10.97f),new(18.73f,-3.73f,-9.54f)),
                ("detail-Menu",new(-20.7f,-3.38f,1.68f),new(-23.4f,-2.92f,1.83f)),
            }).ToArray();
        var targets=Object.FindObjectsByType<MarketInteractable>();
        Log("Items "+string.Join(",",targets.GroupBy(x=>x.kind).Select(g=>g.Key+" "+g.Count())));
        for(int state=0;state<4;state++){
            if(state==2){
                var panel=targets.Single(t=>t.kind==MarketInteractable.Kind.Install);
                panel.Use();
                foreach(var fuse in targets.Where(t=>t.kind==MarketInteractable.Kind.Fuse)){Log("Pickup "+fuse.transform.position);fuse.Use();fuse.Use();}
                panel.Use();Log($"Installed {MarketFusePuzzle.Instance.Installed} fuses {MarketGame.Instance.fuses} "+string.Join(",",panel.GetComponentsInChildren<Light>().Select(l=>l.enabled.ToString())));
                double now=Time.timeAsDouble;while(Time.timeAsDouble-now<2.3)yield return null;
            }
            bool on=(state&1)!=0;
            if(torch.IsOn!=on)torch.Toggle();
            foreach(var (name,pos,aim) in shots) {
                var q=Quaternion.LookRotation(aim-pos);
                p.transform.SetPositionAndRotation(pos-Vector3.up*1.62f,Quaternion.Euler(0,q.eulerAngles.y,0));
                Physics.SyncTransforms();
                // Let normal proximity lighting and culling settle after each viewpoint change.
                float settleUntil=Time.time+(on?.46f:.18f);
                for(int j=0;j<14 || Time.time<settleUntil;j++){v.transform.SetPositionAndRotation(pos,q);yield return null;}
                if(state==0 && (name=="B1-mall"||name=="1F-entry"||name=="1F-aisle"||name=="2F-cloth"||
                    name=="B1-care"||name=="B1-florist"||name=="B1-flower"||name=="2F-knit"||name=="2F-staff"||
                    name=="B1-laundry"||name=="detail-LaundryHall"||name=="detail-Dry"||
                    name=="1F-produce"||name=="detail-LongView"||name=="detail-BottleLane"||
                    name=="detail-Caps"||name=="detail-Rims"||name=="detail-Pepper")){
                    var times=new List<double>();
                    for(int j=0;j<90;j++){double start=Time.realtimeSinceStartupAsDouble; yield return null;times.Add(1000*(Time.realtimeSinceStartupAsDouble-start));}
                    times.Sort();Log($"Timing {name} p50={times[45]:F2} p95={times[85]:F2} avg={times.Average():F2} drawCalls={UnityStats.drawCalls} tris={UnityStats.triangles}");
                    StockCost(v,name);
                }
                if(name=="1F-entry") Log($"Entry lights on {set.GetComponentsInChildren<Light>().Count(l=>l.isActiveAndEnabled && l.intensity>.1f)} shadowed={set.GetComponentsInChildren<Light>().Count(l=>l.shadows!=LightShadows.None)} ambient={RenderSettings.ambientSkyColor}");
                var previous=RenderTexture.active; RenderTexture.active=rt;pix.ReadPixels(new Rect(0,0,1920,1080),0,0,false);RenderTexture.active=previous;
                File.WriteAllBytes(Dir+"/"+name+"-"+state+".jpg",pix.EncodeToJPG(94));
                if(state==3 && name=="2F-staff")InspectPixel(v,name,187,794);
                if(state==3 && name=="2F-knit")InspectPixel(v,name,851,487);
                if(state==3 && name=="B1-laundry"){
                    InspectPixel(v,name,964,206);
                    InspectPixel(v,name,951,456);
                    InspectPixel(v,name,979,552);
                }
                string shotKind=name.StartsWith("detail-",StringComparison.Ordinal)?"inspection":"shot";
                Log($"{shotKind} {name} {state} {v.transform.position} torch={torch.spotLight.enabled} {torch.spotLight.intensity:F1} gain={Flashlight.SceneDim:F3}");
                if(on && (name=="detail-Quilt" || name=="detail-Binding"))
                    Require(torch.spotLight.intensity>0 && torch.spotLight.intensity<2.5f,"Cloth overexposure "+name);
            }
        }
        v.targetTexture=null;rt.Release();Object.Destroy(rt);Object.Destroy(pix);
        Log("FINISHED");
    }
}
