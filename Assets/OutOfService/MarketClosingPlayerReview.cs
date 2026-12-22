#if HOMEWAY_PROFILE
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using Unity.Profiling;

namespace OutOfService
{
    // Only compiled into ClosingPlayerBuild. Compare on the native backbuffer.
    public sealed partial class MarketClosingPlayerReview : MonoBehaviour
    {
        const int N=240;
        readonly FrameTiming[] timing=new FrameTiming[1];
        readonly WaitForEndOfFrame end=new();
        readonly double[] dt=new double[N];
        readonly FrameTiming[] sample=new FrameTiming[N];
        readonly long[] triangles=new long[N], calls=new long[N];
        string folder;
        Camera cam;
        MarketPlayer p;
        MarketDetailVisibility visibility;
        Flashlight lamp;
        Vector3 position;
        Quaternion rotation;
        bool failed;
        ProfilerRecorder tris,draws;
        static string[] Args=>Environment.GetCommandLineArgs();
        static bool Requested=>!Application.isEditor && Array.IndexOf(Args,"-homewayReview")>=0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Prepare(){if(Requested)Application.runInBackground=true;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn(){if(Requested)new GameObject("Retail stand-alone measurement").AddComponent<MarketClosingPlayerReview>();}
        void Awake(){
            DontDestroyOnLoad(gameObject);
            folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Logs/Closing",DateTime.Now.ToString("'player-'yyyyMMdd-HHmmss")));
            Directory.CreateDirectory(folder);
            Application.logMessageReceived+=Error;
            Application.runInBackground=true;
            Screen.SetResolution(1920,1080,FullScreenMode.Windowed);
            AudioListener.pause=true;
        }
        void Error(string msg,string trace,LogType type){
            if(failed || (type!=LogType.Error && type!=LogType.Exception))return;
            failed=true;Write("FAIL "+msg+" "+trace);Application.Quit(2);
        }
        void Write(string text){File.AppendAllText(Path.Combine(folder,"summary.txt"),text+"\n");}
        void OnDestroy(){
            Application.logMessageReceived-=Error;
            if(tris.Valid)tris.Dispose();
            if(draws.Valid)draws.Dispose();
        }
        void Place(Vector3 at,Vector3 aim){
            position=at;rotation=Quaternion.LookRotation(aim-at);
            p.transform.SetPositionAndRotation(at-Vector3.up*1.62f,Quaternion.Euler(0,rotation.eulerAngles.y,0));
            cam.transform.SetPositionAndRotation(at,rotation);Physics.SyncTransforms();visibility.Refresh();
        }
        void Aim(){cam.transform.SetPositionAndRotation(position,rotation);}
        IEnumerator Settle(float secs){
            double until=Time.realtimeSinceStartupAsDouble+secs;
            for(int i=0;i<30||Time.realtimeSinceStartupAsDouble<until;i++){Aim();FrameTimingManager.CaptureFrameTimings();yield return end;}
        }
        IEnumerator Record(string name,bool live=false,bool sweep=false){
            double last=Time.realtimeSinceStartupAsDouble;
            for(int i=0;i<N;i++){
                if(!live){
                    if(sweep) {
                        var at=new Vector3(-5.5f,1.62f,-19+i*(9f/N));
                        p.transform.position=at-Vector3.up*1.62f;position=at;
                    }
                    Aim();
                }
                FrameTimingManager.CaptureFrameTimings();
                yield return end;
                double now=Time.realtimeSinceStartupAsDouble;
                dt[i]=1000*(now-last);last=now;
                sample[i]=FrameTimingManager.GetLatestTimings(1,timing)>0?timing[0]:default;
                triangles[i]=tris.Valid?tris.LastValue:0;
                calls[i]=draws.Valid?draws.LastValue:0;
            }
            if(name=="1F-aisle" && triangles.Max()==0 && calls.Max()==0 && sample.All(f=>f.gpuFrameTime<=0))
                throw new InvalidOperationException("No rendered frames. Keep the player window visible.");
            using(var file=new StreamWriter(Path.Combine(folder,name+".csv"))){
                file.WriteLine("ms,gpu,main,mainWait,render,cpu,triangles,calls,frame");
                for(int i=0;i<N;i++){
                    var f=sample[i];
                    file.WriteLine(FormattableString.Invariant($"{dt[i]:F4},{f.gpuFrameTime:F4},{f.cpuMainThreadFrameTime:F4},{f.cpuMainThreadPresentWaitTime:F4},{f.cpuRenderThreadFrameTime:F4},{f.cpuFrameTime:F4},{triangles[i]},{calls[i]},{f.frameStartTimestamp}"));
                }
            }
            var sorted=dt.OrderBy(x=>x).ToArray();
            Write(FormattableString.Invariant($"{name} cap={Application.targetFrameRate} vsync={QualitySettings.vSyncCount} mean={dt.Average():F3} p95={sorted[227]:F3} max={sorted[N-1]:F3} GPU={sample.Average(x=>x.gpuFrameTime):F3} main={sample.Average(x=>x.cpuMainThreadFrameTime):F3} wait={sample.Average(x=>x.cpuMainThreadPresentWaitTime):F3} render={sample.Average(x=>x.cpuRenderThreadFrameTime):F3} tris={triangles[N/2]} draws={calls[N/2]}"));
        }
        void Shot(string n){
            var img=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder,n+".jpg"),img.EncodeToJPG(95));Destroy(img);
        }
        // Test a fixed camera and a sideways sweep on the same shop floor.
        // Keep file writes, per-frame profiling calls and screenshots outside each run.
        IEnumerator FitReview(Vector3 start,Vector3 aim,bool compareQueue=true){
            int original=QualitySettings.maxQueuedFrames;
            Write($"Default queue={original}");
            tris.Dispose();draws.Dispose();tris=default;draws=default;
            Place(start,aim);
            Application.targetFrameRate=-1;yield return Settle(1.5f);
            var planes=GeometryUtility.CalculateFrustumPlanes(cam);
            using(var f=new StreamWriter(Path.Combine(folder,"clothing.tsv"))){
                foreach(var r in FindObjectsByType<MeshRenderer>()){
                    if(!r.enabled || r.forceRenderingOff || !GeometryUtility.TestPlanesAABB(planes,r.bounds)
                        || !r.TryGetComponent<MeshFilter>(out var mf) || !mf.sharedMesh)continue;
                    var m=mf.sharedMesh;
                    long tr=0;for(int s=0;s<m.subMeshCount;s++)tr+= (long)m.GetIndexCount(s)/3;
                    f.WriteLine($"{r.name}\t{r.transform.parent?.name}\t{r.bounds.center}\t{r.bounds.size}\t{Mathf.Sqrt(r.bounds.SqrDistance(start)):F2}\t{tr}\t{r.sharedMaterial?.name}\t{r.isPartOfStaticBatch}");
                }
            }
            var samples=new double[900];
            IEnumerator Take(string label,int q,int cap,bool walk){
                QualitySettings.maxQueuedFrames=q;
                Application.targetFrameRate=cap;
                Place(start,aim);
                for(int i=0;i<160;i++){Aim();yield return end;}
                double last=Time.realtimeSinceStartupAsDouble;
                for(int j=0;j<samples.Length;j++){
                    if(walk){
                        position=start+Vector3.right*(3.5f*Mathf.Sin(2*Mathf.PI*j/samples.Length));
                        p.transform.position=position-Vector3.up*1.62f;
                    }
                    Aim();yield return end;
                    double now=Time.realtimeSinceStartupAsDouble;
                    samples[j]=(now-last)*1000;last=now;
                }
                File.WriteAllLines(Path.Combine(folder,label+".txt"),samples.Select(x=>x.ToString("F5",System.Globalization.CultureInfo.InvariantCulture)));
                Array.Sort(samples);
                Write($"Fit {label} q={QualitySettings.maxQueuedFrames} cap={cap} mean={samples.Average():F3} p95={samples[854]:F3} p99={samples[890]:F3} max={samples[899]:F3} slow={samples.Count(x=>x>10)}");
            }
            yield return Take("still-a",original,-1,false);
            if(compareQueue){
                yield return Take("still-b",1,-1,false);
                yield return Take("still-c",1,-1,false);
            }
            yield return Take("still-d",original,-1,false);
            yield return Take("walk-a",original,-1,true);
            if(compareQueue)yield return Take("walk-b",1,-1,true);
            yield return Take("limit-a",original,120,true);
            if(compareQueue)yield return Take("limit-b",1,120,true);
            QualitySettings.maxQueuedFrames=original;
            Write("FINISHED");Application.Quit(0);
        }
        IEnumerator Start(){
            var shots=new (string name, Vector3 pos,Vector3 aim)[]{
            ("1F-aisle",new(-5.5f,1.62f,-19),new(-6.5f,1.42f,-4)),
            ("detail-BottleLane",new(8.12f,1.6f,-20.07f),new(9.59f,1.51f,-5.26f)),
            ("1F-produce",new(-31,1.62f,-13),new(-31,1.33f,-4)),
            ("1F-cold",new(1.2f,1.62f,35.5f),new(-3,1.33f,31)),
            ("1F-home",new(26,1.62f,-13),new(40,1.3f,-16)),
            ("B1-mall",new(0,-3.38f,-26),new(-6,-3.62f,-11)),
            ("B1-cafe",new(-11,-3.38f,-17),new(-18,-3.91f,-16)),
            ("2F-cloth",new(-32,6.62f,-30),new(-35,6.35f,-17)),
            ("2F-shoes",new(-9.1f,6.6f,13.41f),new(-10,5.92f,15)),
            ("2F-desk",new(15,6.62f,-28),new(18,6.3f,-23)),
            ("B1-bakery",new(-5.62f,-3.42f,-19.25f),new(-5.8f,-3.72f,-17.8f)),
            ("B1-care",new(13.68f,-3.41f,-11.7f),new(14,-3.74f,-9.5f)),
            ("B1-optical",new(-14.1f,-3.4f,-28.4f),new(-14.8f,-3.99f,-29.57f)),
            ("B1-deli",new(-4.9f,-3.42f,-22f),new(-5.6f,-3.45f,-17.77f)),
            ("B1-dine",new(-11,-3.38f,4),new(-16,-4f,1.55f)),
            ("B1-storage",new(-33,-3.38f,-16),new(-45,-3.6f,-16)),
            ("1F-crossing",new(-2.8f,1.62f,-23),new(-7.2f,1.75f,-16)),
            ("1F-checkout",new(6.2f,1.62f,-29),new(8,1.10f,-30.3f)),
            ("1F-butcher",new(-39.32f,1.6f,25.58f),new(-39.8f,1.02f,27.8f)),
            ("1F-sea",new(-24.88f,1.61f,26.29f),new(-24.26f,.75f,28.15f)),
            ("1F-showroom",new(35.22f,1.62f,22.27f),new(36.22f,1.29f,25)),
            ("1F-snack",new(-5.63f,1.62f,-12.6f),new(-7.5f,1.62f,-12.25f)),
            ("2F-wall",new(-46,6.62f,19),new(-49,6.3f,20)),
            ("2F-accessories",new(-8,6.62f,12),new(-12,6.2f,23)),
            ("2F-trunks",new(46.2f,6.57f,20.9f),new(48.8f,6.31f,21)),
            ("2F-leather",new(46.55f,6.57f,28.8f),new(48.8f,6.34f,29.7f)),
            ("Belt",new(6.8f,1.61f,-30.02f),new(8,1.11f,-29.77f)),
            ("B1-vanity",new(-20,-3.38f,26),new(-20.2f,-3.8f,24)),
            ("1F-fish",new(-27,1.62f,25),new(-28,1.3f,29)),
            ("1F-meat",new(-39,1.62f,25),new(-40,1.25f,30)),
            ("1F-entry",new(0,1.62f,-38),new(5,1.45f,-28)),
            ("2F-void",new(2,6.62f,-13),new(-4,4.8f,5)),
            ("2F-fitting",new(-33,6.62f,29.6f),new(-31.6f,6.05f,32.9f)),
            ("1F-pack",new(-19.28f,1.62f,23.64f),new(-19.08f,.94f,24.84f)),
            ("1F-ice",new(-29.68f,1.63f,26.24f),new(-29.4f,.9f,28.09f)),
            ("B1-cafeTable",new(-14.8f,-3.38f,-17.1f),new(-16.5f,-4.16f,-18.2f)),
            ("2F-staff",new(15.13f,6.6f,34.93f),new(15.65f,5.78f,36.5f)),
            ("1F-pet",new(7.92f,1.38f,-13.48f),new(9.16f,1.19f,-13.60f)),
            ("1F-petRange",new(7.56f,1.51f,-16.3f),new(9.07f,1.38f,-9.5f)),
            ("1F-wash",new(23.6f,1.66f,7.8f),new(25.33f,1.29f,6.4f)),
            ("1F-tins",new(-6.36f,1.55f,23.94f),new(-7.61f,1.12f,24.48f)),
            ("1F-petFood",new(23.38f,1.55f,21.2f),new(25.1f,1.11f,22.6f)),
            ("2F-shoesClose",new(-9.55f,6.47f,14.05f),new(-9.63f,6.21f,15.03f)),
            ("2F-shoesBoot",new(.69f,6.45f,24.07f),new(.42f,6.27f,25.02f)),
            ("2F-returns",new(19.75f,6.59f,-24.59f),new(20,6.29f,-23.24f)),
            ("B1-bread",new(-4.89f,-3.40f,-18.99f),new(-5,-3.81f,-17.89f)),
            ("B1-frames",new(-14.54f,-3.49f,-28.64f),new(-14.51f,-3.74f,-29.56f)),
            ("B1-care2",new(13.24f,-3.38f,-11.34f),new(13.01f,-3.51f,-9.53f)),
            ("B1-care3",new(16.82f,-3.38f,-11.68f),new(16.13f,-3.72f,-9.5f)),
            ("1F-reel",new(30.02f,1.45f,-7.36f),new(31.41f,.75f,-7.68f)),
            ("1F-power",new(30.03f,1.42f,-11.9f),new(31.4f,1.45f,-10.7f)),
            ("2F-junior",new(-47f,6.35f,17.57f),new(-48.8f,5.7f,17.89f)),
            ("1F-portion",new(-6.2f,1.32f,-13.16f),new(-7.15f,.88f,-13.04f)),
            ("1F-portion2",new(2.85f,1.44f,-14.67f),new(1.77f,1.1f,-15.78f)),
            ("1F-portion3",new(20.79f,1.38f,-12.71f),new(19.76f,.85f,-12.84f)),
            ("1F-shellfish",new(-25.6f,1.45f,27.03f),new(-25.76f,.78f,28.27f)),
            ("1F-mussels",new(-22.37f,1.38f,27.22f),new(-22.48f,.77f,28.3f)),
            ("1F-collar",new(-1.53f,1.66f,-34.45f),new(0,1.91f,-29.4f)),
            ("B1-collar",new(2.37f,-3.35f,-26.5f),new(.2f,-3.27f,-30.1f)),
            ("2F-collar",new(-2.32f,6.62f,-12.3f),new(.3f,7,-9.3f)),
            ("2F-juniorFit",new(-47.37f,6.48f,18.28f),new(-48.68f,6.43f,18.3f)),
            ("2F-longCoat",new(-46.88f,6.54f,-25.51f),new(-48.72f,6.56f,-25.15f)),
            ("2F-varsity",new(-16.1f,6.62f,-42.13f),new(-16.1f,6.59f,-44.15f)),
            ("1F-lid",new(-6.32f,1.52f,-13.43f),new(-7.38f,1.29f,-13.43f)),
            ("1F-spout",new(24.01f,1.61f,7.5f),new(25.41f,1.38f,7.52f)),
            ("1F-preserves",new(-6.22f,1.64f,24.41f),new(-7.38f,1.42f,24.44f)),
            ("B1-counterCare",new(16.03f,-3.48f,-10.95f),new(16.14f,-3.69f,-9.54f)),
            ("B1-utensils",new(-15.22f,-3.44f,-1.61f),new(-15.51f,-3.99f,-2.56f)),
            ("B1-window",new(-18.78f,-3.4f,-.64f),new(-19.46f,-4.07f,-2.53f)),
            ("2F-straps",new(47.72f,6.38f,22.35f),new(48.8f,5.95f,22.19f)),
            ("2F-reader",new(24.83f,6.59f,33.74f),new(25.09f,6.27f,34.65f)),
            ("1F-berries",new(6.39f,1.54f,33.55f),new(6.11f,1.31f,31.83f)),
            ("1F-dumplings",new(-12.38f,1.63f,33.54f),new(-12.58f,1.22f,31.84f)),
            ("1F-chicken",new(15.41f,1.44f,33.52f),new(15.34f,1.28f,31.91f)),
            ("Cold",new(-2,1.6f,33.62f),new(-2.75f,1.52f,32.08f)),
            };
            double limit=Time.realtimeSinceStartupAsDouble+155;
            if(SceneManager.GetActiveScene().name==GameFlow.TitleScene){
                yield return new WaitForSecondsRealtime(1.2f);
                Write("Start Title"); Screen.SetResolution(1920,1080,FullScreenMode.Windowed);
                yield return end;
                Shot("Title");
                GameFlow.StartGame();
            }
            while(SceneManager.GetActiveScene().name!=GameFlow.FirstLevelScene || GameFlow.IsLoading || !MarketRenderPreparation.IsReady || !MarketPlayer.Instance){
                if(Time.realtimeSinceStartupAsDouble>limit)throw new Exception("Preparation timeout");
                yield return null;
            }
            p=MarketPlayer.Instance;cam=p.viewCamera;
            visibility=FindAnyObjectByType<MarketDetailVisibility>();
            lamp=p.GetComponentInChildren<Flashlight>(true);
            var urp=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            Write($"Windows {SystemInfo.graphicsDeviceName} / {SystemInfo.graphicsDeviceType} / {SystemInfo.processorType} {Screen.width}x{Screen.height} render={cam.pixelWidth}x{cam.pixelHeight} scale={urp.renderScale} cap={Application.targetFrameRate} stats={FrameTimingManager.IsFeatureEnabled()} FOV={cam.fieldOfView} near={cam.nearClipPlane} far={cam.farClipPlane} ready={MarketRenderPreparation.ElapsedMilliseconds:F0}ms");
            if(!cam.enabled || cam.targetTexture || cam.pixelWidth!=1920 || cam.pixelHeight!=1080 || urp.renderScale!=1f)
                throw new Exception("Unexpected presentation size");
            tris=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
            draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            yield return Record("arrival",true);
            if(Array.IndexOf(Args,"-journey")>=0){yield return Journey(); yield break;}
            foreach(var ai in FindObjectsByType<MonoBehaviour>())
                if(ai is MarketThreat or MannequinMonster || ai.GetType().Name is "AjummaSampler" or "BunnyMonster")ai.enabled=false;
            if(Array.IndexOf(Args,"-shelters")>=0){yield return AllShelters(); yield break;}
            p.GetComponent<PlayerController>().enabled=false;p.GetComponent<CharacterController>().enabled=false;
            if(!lamp.IsOn)lamp.Toggle();
            QualitySettings.vSyncCount=0;
            if(Array.IndexOf(Args,"-fitReview")>=0){
                yield return FitReview(shots[7].pos,shots[7].aim);yield break;
            }
            for(int i=0;i<10;i++){
                var s=shots[i];Place(s.pos,s.aim);
                if(i<3 || i==7){
                    Application.targetFrameRate=120;yield return Settle(.65f);yield return Record(s.name+"-cap");
                    Application.targetFrameRate=-1;
                    visibility.measureFullShelves=true;visibility.Refresh();
                    yield return Settle(.47f);yield return Record(s.name+"-full");
                    visibility.measureFullShelves=false;visibility.Refresh();
                }
                yield return Settle(.55f);yield return Record(s.name);
                if(i==0){
                    yield return Settle(.21f);yield return Record("moving",false,true);
                    Place(s.pos,s.aim);yield return Settle(.28f);
                }
                if(i<2 && Array.IndexOf(Args,"-diagnose")>=0){
                    var shadows=lamp.spotLight.shadows;
                    lamp.spotLight.shadows=LightShadows.None;
                    yield return Settle(.40f);yield return Record(s.name+"-noShadow");
                    lamp.spotLight.shadows=shadows;
                    urp.renderScale=.70f;
                    yield return Settle(.5f);yield return Record(s.name+"-scale70");
                    urp.renderScale=1f;
                    float far=cam.farClipPlane;cam.farClipPlane=19;
                    yield return Settle(.5f);yield return Record(s.name+"-far19");
                    cam.farClipPlane=far;
                }
            }
            if(Array.IndexOf(Args,"-plusFit")>=0){
                yield return FitReview(shots[7].pos,shots[7].aim,false);yield break;
            }
            IEnumerator Lighting(bool on){
                foreach(var s in shots.Where(x=>x.name is "B1-dine" or "1F-cold" or "2F-desk" or "1F-entry" or "2F-void")){
                    Place(s.pos,s.aim);
                    foreach(bool hand in new[]{false,true}){
                        if(lamp.IsOn!=hand)lamp.Toggle();
                        yield return Settle(.72f);
                        if(lamp.IsOn!=hand)throw new Exception("Lamp state "+s.name);
                        Shot(s.name+"-"+(on?"mains":"dark")+"-"+(hand?"beam":"ambient"));
                    }
                }
            }
            if(Array.IndexOf(Args,"-pictures")>=0){
                yield return Lighting(false);
                var targets=FindObjectsByType<MarketInteractable>();
                foreach(var f in targets.Where(t=>t.kind==MarketInteractable.Kind.Fuse))f.Use();
                targets.Single(t=>t.kind==MarketInteractable.Kind.Install).Use();
                Write($"Power={MarketFusePuzzle.Instance.Installed}");yield return Settle(2.4f);
                yield return Lighting(true);
                foreach(var s in shots){
                    Place(s.pos,s.aim);yield return Settle(.52f);Shot(s.name);
                }
            }
            if (Array.IndexOf(Args,"-diagnose")>=0 && Array.IndexOf(Args,"-pictures")>=0){
                var s=shots.Single(t=>t.name=="B1-care");Place(s.pos,s.aim);yield return Settle(.54f);
                var cameraData=cam.GetUniversalAdditionalCameraData();
                bool post=cameraData.renderPostProcessing;
                cameraData.renderPostProcessing=false;yield return Settle(.34f);Shot("test-noPost");
                cameraData.renderPostProcessing=post;
                if(lamp.IsOn)lamp.Toggle();yield return Settle(.36f);Shot("test-noLamp");
            }
            if(Array.IndexOf(Args,"-pacing")>=0){
                // Log wall-clock frame intervals without invoking the GPU timing API
                // or accessing the draw counter each frame, with identical cameras.
                tris.Dispose();draws.Dispose();tris=default;draws=default;
                foreach(int index in new[]{0,3,7,9}){
                    var s=shots[index];Place(s.pos,s.aim);
                    foreach(int cap in new[]{-1,120}){
                        Application.targetFrameRate=cap;
                        for(int j=0;j<120;j++){Aim();yield return end;}
                        double last=Time.realtimeSinceStartupAsDouble;
                        var result=new double[720];
                        for(int j=0;j<result.Length;j++){
                            Aim();yield return end;
                            double now=Time.realtimeSinceStartupAsDouble;
                            result[j]=(now-last)*1000;last=now;
                        }
                        Array.Sort(result);
                        Write($"Clean {s.name} cap={cap} mean={result.Average():F3} p95={result[683]:F3} p99={result[712]:F3} max={result[719]:F3}");
                    }
                }
            }
            Write("FINISHED");Application.Quit(0);
        }
    }
}
#endif
