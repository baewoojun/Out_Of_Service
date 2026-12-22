using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using HN = Hanul;
using OOS = OutOfService;

// 플레이 모드에서 쓰는 시험 도우미: 순간 이동, 손전등, E 누르기, 상태 읽기
namespace HanulBuild
{
    public static partial class Uni
    {
        static OOS.PlayerController Pc() => UnityEngine.Object.FindAnyObjectByType<OOS.PlayerController>();
        public static string Go(float x, float y, float z, float yaw, float pitch)
        {
            if (!EditorApplication.isPlaying) return "플레이 중이 아님"; var p = Pc(); if (!p) return "플레이어 없음";
            p.Teleport(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0)); typeof(OOS.PlayerController).GetField("_pitch", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(p, pitch); return "ok";
        }
        public static string Torch(bool on) { var f = UnityEngine.Object.FindAnyObjectByType<OOS.Flashlight>(); if (!f) return "손전등 없음"; f.Battery.SetCharge(1); f.Battery.DrainPerSecond = 0; if (f.IsOn != on) f.Toggle(); return "손전등 " + (f.IsOn ? "켬" : "끔") + $" {f.Charge:0.00}"; }
        // 지금 보는 것에 E 를 누른다
        public static string Use()
        {
            var it = UnityEngine.Object.FindAnyObjectByType<OOS.PlayerInteractor>(); if (!it) return "상호작용 부품 없음"; OOS.IInteractable t = it.Hiding != null && it.Hiding.IsHidden ? it.Hiding.CurrentSpot : it.FindTarget(); if (t == null) return "대상 없음";
            string pr = t.GetPrompt(it); bool can = t.CanInteract(it); if (can) t.Interact(it); return $"{(t as Component)?.name} | {pr} | {(can ? "눌렀다" : "못 누름")}";
        }
        // 실제 게임에서 E 를 누른 한 프레임을 흉내 낸다. 게임에서는 MarketPlayer.Update 와 PlayerInteractor.Update 가 같은 프레임에 E 를 본다.
        //   order "mp" = MarketPlayer 가 먼저(지난 프레임의 Current 를 본다), "pm" = PlayerInteractor 가 먼저. stale "none" 이면 지난 프레임에 조준 대상이 없었다고 본다
        public static string UseE(string order, string stale)
        {
            var it = UnityEngine.Object.FindAnyObjectByType<OOS.PlayerInteractor>(); var mp = OOS.MarketPlayer.Instance; if (!it || !mp) return "플레이어 없음"; var o = new List<string>();
            OOS.IInteractable prev = stale == "none" ? null : it.Hiding != null && it.Hiding.IsHidden ? it.Hiding.CurrentSpot : it.FindTarget();
            void M(OOS.IInteractable cur)
            {
                if (cur != null && cur.CanInteract(it)) { o.Add("MP: 넘김(조준 대상 있음)"); return; }
                var cam = mp.viewCamera; if (!cam || !Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, mp.interactDistance, ~0, QueryTriggerInteraction.Ignore) || hit.collider.transform.IsChildOf(mp.transform)) { o.Add("MP: 맞은 것 없음"); return; }
                var door = hit.collider.GetComponentInParent<OOS.MarketSwingDoor>(); if (door) { door.Toggle(); o.Add($"MP: 문짝 {door.name} 뒤집음 → {(door.isOpen ? "열림" : "닫힘")}"); return; }
                var target = hit.collider.GetComponentInParent<OOS.MarketInteractable>(); if (target) { target.Use(); o.Add($"MP: {target.kind} 씀"); return; }
                o.Add($"MP: {hit.collider.name} (쓸 수 없음)");
            }
            OOS.IInteractable P()
            {
                OOS.IInteractable t = it.Hiding != null && it.Hiding.IsHidden ? it.Hiding.CurrentSpot : it.FindTarget();
                if (t == null) { o.Add("PI: 대상 없음"); return null; }
                bool can = t.CanInteract(it); string pr = t.GetPrompt(it); if (can) t.Interact(it); o.Add($"PI: {(t as Component)?.name} '{pr}' {(can ? "눌렀다" : "못 누름")}"); return t;
            }
            if (order == "mp") { M(prev); P(); } else { var cur = P(); M(cur); }
            return string.Join(" / ", o);
        }
        // 문 상태 읽기: 가장 가까운 UniDoor 의 문짝이 열렸는지
        public static string DoorState(float x, float y, float z)
        {
            var at = new Vector3(x, y, z); var d = UnityEngine.Object.FindObjectsByType<HN.UniDoor>(FindObjectsInactive.Include).OrderBy(q => (q.transform.position - at).sqrMagnitude).FirstOrDefault(); if (!d) return "문 없음";
            return $"{Top(d.transform)} {P3(d.transform.position)} 열림 {d.IsOpen} 문짝 " + string.Join(",", d.leaves.Select(l => l ? (l.isOpen ? "O" : "X") + $"({l.transform.localEulerAngles.y:0})" : "-"));
        }
        // 가장 가까운 UniDoor 를 원하는 상태로 (열려 있으면 Toggle 로 닫는 식)
        public static string DoorTo(float x, float y, float z, bool open)
        {
            var at = new Vector3(x, y, z); var d = UnityEngine.Object.FindObjectsByType<HN.UniDoor>(FindObjectsInactive.Include).OrderBy(q => (q.transform.position - at).sqrMagnitude).FirstOrDefault(); if (!d) return "문 없음";
            if (d.IsOpen != open) d.Toggle(); return DoorState(x, y, z);
        }
        // 몸통(반지름 .35, 키 1.8)을 한 줄로 밀어 보아 처음 막히는 것을 적는다. 플레이어 자신과 트리거는 뺀다
        public static string Sweep(float x0, float y, float z0, float x1, float z1)
        {
            var a = new Vector3(x0, y, z0); var b = new Vector3(x1, y, z1); var d = b - a; float len = d.magnitude; if (len < .01f) return "거리 0"; var pl = OOS.MarketPlayer.Instance ? OOS.MarketPlayer.Instance.transform : null;
            var hits = Physics.CapsuleCastAll(a + Vector3.up * .42f, a + Vector3.up * 1.45f, .34f, d / len, len, ~0, QueryTriggerInteraction.Ignore).Where(h => !(pl && h.collider.transform.IsChildOf(pl))).OrderBy(h => h.distance).ToArray();
            if (hits.Length == 0) return $"{x0:0.0},{z0:0.0} → {x1:0.0},{z1:0.0}: 막힘 없음 ({len:0.0}m)";
            var h0 = hits[0]; string path = h0.collider.name; var t = h0.collider.transform.parent; for (int i = 0; i < 3 && t; i++, t = t.parent) path += " < " + t.name;
            return $"{x0:0.0},{z0:0.0} → {x1:0.0},{z1:0.0}: {h0.distance:0.00}m 에서 막힘 @{P3(h0.point)} {path} 크기 {P3(h0.collider.bounds.size)} 가운데 {P3(h0.collider.bounds.center)}";
        }
        // 전원 상태: 그 칸의 등이 몇 개 켜졌는지, 실제 조명(slot)이 어디에 붙었는지
        public static string PowerInfo(string cellPrefix)
        {
            var pw = UnityEngine.Object.FindAnyObjectByType<HN.UniPower>(); var w = HN.UniWorld.Instance; if (!pw || !w) return "전원·칸 없음"; var o = new List<string>(); var fl = BindingFlags.NonPublic | BindingFlags.Instance;
            int cell = -1; for (int i = 0; i < w.cells.Length; i++) if (w.cells[i].name.StartsWith(cellPrefix)) { cell = i; break; }
            var lit = (bool[])typeof(HN.UniPower).GetField("lit", fl)?.GetValue(pw); int n = 0, on = 0, matOn = 0;
            for (int i = 0; i < pw.lamps.Length; i++) { if (pw.lamps[i].cell != cell) continue; n++; if (lit != null && lit[i]) on++; var r = pw.lamps[i].renderer; if (r && r.sharedMaterials.Any(m => pw.on.Contains(m))) matOn++; }
            o.Add($"전원 {pw.IsOn}, 칸 {cellPrefix}(#{cell}) 등 {n}, lit {on}, 켜진 재질 {matOn}");
            var slots = typeof(HN.UniPower).GetField("slots", fl)?.GetValue(pw) as System.Collections.IList;
            if (slots != null) foreach (var s in slots) { var st = s.GetType(); var li = (Light)st.GetField("light").GetValue(s); int lamp = (int)st.GetField("lamp").GetValue(s); float lv = (float)st.GetField("level").GetValue(s); o.Add($"  slot lamp {lamp} cell {(lamp >= 0 ? pw.lamps[lamp].cell : -1)} level {lv:0.00} light {(li ? $"{li.enabled} {li.intensity:0.0} r{li.range:0.0} @{P3(li.transform.position)} {li.type} {li.lightmapBakeType} cull {li.cullingMask}" : "없음")}"); }
            return string.Join("\n", o);
        }
        // 영어 시험: lang 1 = 영어로 바꾸고 맵의 안내·메시지·화면 글자를 번역해 한글이 남는 것을 적는다
        public static string LocCheck(int lang, string what)
        {
            var ms = OOS.MarketSettings.Instance; if (ms == null || ms.Current == null) return "설정 없음"; ms.Current.language = lang; OOS.Loc.Refresh(); if (lang != 1) return "언어 " + lang;
            var bad = new SortedSet<string>(); int n = 0; var seenS = new HashSet<string>();
            void Check(string s, string where)
            {
                if (string.IsNullOrEmpty(s) || !OOS.Loc.HasKorean(s)) return; var list = new List<string> { s }; if (s.Contains("{0}")) { try { list.Add(string.Format(s, 2, 5, 3)); } catch { } }
                foreach (var q in list) { if (!seenS.Add(where + "|" + q)) continue; n++; var e = OOS.Loc.T(q); if (OOS.Loc.HasKorean(e)) bad.Add($"{where}: {q.Replace("\n", " / ")} → {e.Replace("\n", " / ")}"); }
            }
            void Scan(object o, string where, int depth)
            {
                if (o == null || depth > 3) return; var ty = o.GetType();
                foreach (var f in ty.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    if (f.IsDefined(typeof(NonSerializedAttribute), false)) continue; var v = f.GetValue(o);
                    if (v is string s) Check(s, where + "." + f.Name);
                    else if (v is string[] sa) foreach (var x in sa) Check(x, where + "." + f.Name);
                    else if (v is Array arr && arr.Length > 0 && !(arr.GetValue(0) is UnityEngine.Object) && arr.GetType().GetElementType() is Type et && !et.IsPrimitive && et != typeof(Vector3) && et != typeof(Bounds)) foreach (var x in arr) Scan(x, where + "." + f.Name, depth + 1);
                }
            }
            var it = UnityEngine.Object.FindAnyObjectByType<OOS.PlayerInteractor>();
            if (what.Contains("p")) foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include)) if (mb is OOS.IInteractable ia) { try { Check(ia.GetPrompt(it), "안내 " + mb.GetType().Name); } catch (Exception ex) { bad.Add("안내 오류 " + mb.GetType().Name + " " + ex.GetType().Name); } }
            if (what.Contains("f")) foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include)) { var ty = mb.GetType(); if (ty.Namespace == "Hanul" || ty.Name is "LWEscapeGate" or "MarketGame" or "HideSpot" or "MarketInteractable") Scan(mb, ty.Name, 0); }
            if (what.Contains("t")) foreach (var c in UnityEngine.Object.FindObjectsByType<Component>(FindObjectsInactive.Exclude)) { if (!(c is UnityEngine.UI.Text) && !c.GetType().Name.StartsWith("TextMeshPro")) continue; if (c is Behaviour be && !be.isActiveAndEnabled) continue; var pr = c.GetType().GetProperty("text"); var s = pr?.GetValue(c) as string; if (!string.IsNullOrEmpty(s) && OOS.Loc.HasKorean(s)) bad.Add($"화면 {c.gameObject.name} < {c.transform.parent?.name}: {s.Replace("\n", " / ")}"); }
            return $"영어 시험: 한글 문구 {n}개 번역해 봄, 남은 것 {bad.Count}\n" + string.Join("\n", bad.Take(80));
        }
        // 죽은 뒤 [R] 다시 시작과 같은 길 (GameFlow.Restart)
        public static string Restart() { OOS.GameFlow.Restart(); return "다시 시작 요청"; }
        // 저장된 대학교 기록 읽기
        public static string SaveInfo() { var f = HN.UniCheckpoint.SaveFile; return System.IO.File.Exists(f) ? f + " | " + System.IO.File.ReadAllText(f).Replace("\n", " ").Replace("  ", "") : "기록 없음 " + f; }
        // 안 보이는 칸이 정말 안 그려지는지: (x,y,z) 에 시험 카메라와 빛을 두고 따로 찍어 밝은 화소 비율을 잰다. 플레이어 카메라는 그대로라 UniWorld 판단은 바뀌지 않는다
        public static string CullTest(float x, float y, float z, float yaw, float pitch, string name)
        {
            var w = HN.UniWorld.Instance; if (!w) return "UniWorld 없음"; var at = new Vector3(x, y, z); int cell = w.CellAt(at);
            var go = new GameObject("CullTestCam"); var cam = go.AddComponent<Camera>(); go.transform.SetPositionAndRotation(at, Quaternion.Euler(pitch, yaw, 0)); cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.fieldOfView = 70; cam.nearClipPlane = .05f; cam.farClipPlane = 40;
            var lg = new GameObject("CullTestLight"); var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 14; l.intensity = 8; l.color = Color.white; l.shadows = LightShadows.None; lg.transform.position = at;
            var rt = new RenderTexture(320, 200, 24, RenderTextureFormat.ARGB32); string how;
            try
            {
                var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
                if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, req)) { UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req); how = "요청"; }
                else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; how = "Render"; }
                var prev = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(320, 200, TextureFormat.RGBA32, false); tex.ReadPixels(new Rect(0, 0, 320, 200), 0, 0); tex.Apply(); RenderTexture.active = prev;
                var px = tex.GetPixels32(); int bright = 0; double sum = 0; foreach (var q in px) { float lum = (q.r * .3f + q.g * .59f + q.b * .11f) / 255f; sum += lum; if (lum > .06f) bright++; }
                var dir = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Temp", "UniversityBuilder", "shots"); System.IO.Directory.CreateDirectory(dir); if (System.IO.Directory.Exists(dir)) System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".png"), tex.EncodeToPNG()); UnityEngine.Object.Destroy(tex);
                return $"{name}: 칸 {(cell >= 0 ? w.cells[cell].name : "없음")} 보임 {w.IsShown(cell)}, 보이는 칸 {w.VisibleCells}, 밝은 화소 {bright * 100f / px.Length:0.0}%, 평균 밝기 {sum / px.Length:0.000} ({how})";
            }
            finally { UnityEngine.Object.Destroy(go); UnityEngine.Object.Destroy(lg); rt.Release(); UnityEngine.Object.Destroy(rt); }
        }
        // 칸 하나의 렌더러를 손으로 바꾼다 (GRD 시험용). show/hide = forceRenderingOff, off = enabled 끄기, restore = 원래대로
        public static string CellMode(string prefix, string mode)
        {
            var w = HN.UniWorld.Instance; if (!w) return "UniWorld 없음";
            var c = w.cells.FirstOrDefault(q => q.name.StartsWith(prefix)); if (c == null) return "칸 없음 " + prefix; int n = 0;
            foreach (var r in c.renderers)
            {
                if (!r) continue; n++;
                if (mode == "show") r.forceRenderingOff = false; else if (mode == "hide") r.forceRenderingOff = true; else if (mode == "off") { r.forceRenderingOff = false; r.enabled = false; } else if (mode == "restore") { r.enabled = true; r.forceRenderingOff = !c.shown; }
            }
            var t = AppDomain.CurrentDomain.GetAssemblies().Select(q => q.GetType("UnityEngine.Rendering.GPUResidentDrawer", false)).FirstOrDefault(q => q != null); bool init = t != null && (bool)t.GetMethod("IsInitialized", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).Invoke(null, null);
            return $"{c.name}: {mode} {n}개, 보임 {c.shown}, GRD {(init ? "켜짐" : "꺼짐")}, 품질 {QualitySettings.names[QualitySettings.GetQualityLevel()]}";
        }
        public static string CullAt(string prefix, string name)
        {
            var w = HN.UniWorld.Instance; if (!w) return "UniWorld 없음"; var c = w.cells.FirstOrDefault(q => q.name.StartsWith(prefix)); if (c == null) return "칸 없음 " + prefix;
            var b = c.boxes[0]; float yaw = b.size.x >= b.size.z ? 90 : 0;
            return CullTest(b.center.x, b.min.y + 1.6f, b.center.z, yaw, 10, name);
        }
        // 게임 흐름 시험: finish(이 맵 탈출) / next / contuni / title / 없음 → 지금 씬, 다음 맵, 화면 글
        public static string Flow(string act)
        {
            var o = new List<string>(); var g = OOS.MarketGame.Instance;
            if (act == "finish") { if (g) { g.Finish(); o.Add("Finish 부름"); } else o.Add("MarketGame 없음"); }
            else if (act == "next") { OOS.GameFlow.NextLevel(); o.Add("NextLevel"); }
            else if (act == "contuni") { OOS.GameFlow.ContinueUniversity(); o.Add("ContinueUniversity"); }
            else if (act == "title") { OOS.GameFlow.ToTitle(); o.Add("ToTitle"); }
            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); var all = Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount).Select(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).name);
            o.Add($"씬 {sc.name} [{string.Join(",", all)}] 다음 {OOS.GameFlow.NextLevelName ?? "-"} 가능 {OOS.GameFlow.HasNextLevel} 마지막 {OOS.GameFlow.IsFinalLevel}");
            if (g) o.Add($"게임 끝 {g.finished} 실패 {g.failed}"); var p = OOS.MarketPlayer.Instance; if (p) o.Add($"플레이어 {p.transform.position.x:0.0},{p.transform.position.y:0.0},{p.transform.position.z:0.0}");
            var tx = UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None).Where(q => q.isActiveAndEnabled && q.text != null && q.text.Trim().Length > 1).Select(q => q.text);
            var tm = UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None).Where(q => q.isActiveAndEnabled && q.text != null && q.text.Trim().Length > 1 && q.alpha > .05f).Select(q => q.text);
            o.Add("글: " + string.Join(" | ", tx.Concat(tm).Select(s => s.Replace("\n", " ")).Select(s => s.Length > 70 ? s.Substring(0, 70) : s).Distinct().Take(16)));
            return string.Join("\n", o);
        }
        // 이름에 text 가 든 UI 버튼을 누른다 (onClick)
        public static string Click(string text)
        {
            var b = UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None).FirstOrDefault(q => q.isActiveAndEnabled && q.name.Contains(text)); if (!b) return "버튼 없음: " + text + " / 있는 것: " + string.Join(", ", UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None).Select(q => q.name));
            b.onClick.Invoke(); return "누름 " + b.name;
        }
        public static string Look()
        {
            var it = UnityEngine.Object.FindAnyObjectByType<OOS.PlayerInteractor>(); if (!it) return "없음"; var s = it.CurrentPrompt ?? "(안내 없음)";
            if (Physics.Raycast(it.transform.position, it.transform.forward, out var hit, 30, ~0, QueryTriggerInteraction.Collide)) s += $" | 앞 {hit.distance:0.00}m {hit.collider.name} < {hit.collider.transform.parent?.name} < {hit.collider.transform.parent?.parent?.name}"; return s;
        }
        public static string Info()
        {
            if (!EditorApplication.isPlaying) return "플레이 중이 아님"; var o = new List<string>(); var p = Pc(); var cam = Camera.main; var w = HN.UniWorld.Instance; var g = OOS.MarketGame.Instance;
            o.Add($"발 {p?.transform.position} 눈 {cam?.transform.position} 방향 {cam?.transform.eulerAngles}");
            if (w) { int shown = 0; for (int i = 0; i < w.cells.Length; i++) if (w.IsShown(i)) shown++; o.Add($"칸 {w.cells.Length}, 지금 칸 {(w.CameraCell >= 0 ? w.cells[w.CameraCell].name : "없음")}, 보이는 칸 {shown}: " + string.Join(", ", Enumerable.Range(0, w.cells.Length).Where(i => w.IsShown(i)).Select(i => w.cells[i].name.Split(' ')[0]))); }
            if (g) o.Add($"퓨즈 {g.fuses}/{g.fusesNeeded} 실패 {g.failed} 끝 {g.finished}");
            var ev = UnityEngine.Object.FindAnyObjectByType<HN.UniElevator>(); if (ev) o.Add($"엘리베이터 전원 {ev.Powered} 층 {ev.Floor} 칸 y {ev.car.position.y:0.00}");
            o.Add($"그리기 {UnityStats.drawCalls} 삼각형 {UnityStats.triangles / 1000}k 패스 {UnityStats.setPassCalls} 그림자 {UnityStats.shadowCasters} 프레임 {UnityStats.frameTime * 1000:0.0}ms 렌더 {UnityStats.renderTime * 1000:0.0}ms, dt {Time.smoothDeltaTime * 1000:0.0}ms, 품질 {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
            int on = 0, all = 0; foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) { all++; if (l.enabled) on++; } o.Add($"켜진 빛 {on}/{all}");
            return string.Join("\n", o);
        }
        static string Top(Transform t) { while (t.parent && t.parent.parent && t.parent.parent.parent) t = t.parent; return t.name.Split(' ')[0]; }
        static string P3(Vector3 v) => $"{v.x:0.00},{v.y:0.00},{v.z:0.00}";
        // 장면에 놓인 것들의 자리 (시험할 때 어디로 갈지 고르는 데 쓴다)
        public static string Things(string what)
        {
            var o = new List<string>();
            if (what.Contains("door")) foreach (var d in UnityEngine.Object.FindObjectsByType<HN.UniDoor>(FindObjectsInactive.Include)) o.Add($"door {Top(d.transform)} {P3(d.transform.position)} f {d.transform.forward.x:0},{d.transform.forward.z:0} leaves {d.leaves.Length} {d.transform.GetChild(0).GetComponent<MeshFilter>()?.sharedMesh.name}");
            if (what.Contains("locked")) foreach (var d in UnityEngine.Object.FindObjectsByType<HN.UniLockedDoor>(FindObjectsInactive.Include)) o.Add($"locked {Top(d.transform)} {P3(d.transform.position)} f {d.transform.forward.x:0},{d.transform.forward.z:0}");
            if (what.Contains("hide")) foreach (var d in UnityEngine.Object.FindObjectsByType<OOS.HideSpot>(FindObjectsInactive.Include)) { var b = d.GetComponent<BoxCollider>(); o.Add($"hide {Top(d.transform)} '{d.spotName}' box {P3(d.transform.position)} size {P3(b.size)} point {P3(d.hidePoint.position)} yaw {d.hidePoint.eulerAngles.y:0} exit {P3(d.exitPoint.position)}"); }
            if (what.Contains("item")) foreach (var d in UnityEngine.Object.FindObjectsByType<OOS.MarketInteractable>(FindObjectsInactive.Include)) o.Add($"{d.kind} {Top(d.transform)} {P3(d.transform.position)} active {d.gameObject.activeInHierarchy}");
            if (what.Contains("note")) foreach (var d in UnityEngine.Object.FindObjectsByType<HN.UniNote>(FindObjectsInactive.Include)) o.Add($"note {Top(d.transform)} {P3(d.transform.position)} f {d.transform.forward.x:0.0},{d.transform.forward.y:0.0},{d.transform.forward.z:0.0} '{d.title}'");
            if (what.Contains("elev")) foreach (var d in UnityEngine.Object.FindObjectsByType<HN.UniElevatorButton>(FindObjectsInactive.Include)) o.Add($"button {Top(d.transform)} {P3(d.transform.position)} floor {d.floor} car {d.inCar}");
            return string.Join("\n", o.OrderBy(q => q));
        }
        public static string CloseUi()
        {
            int n = 0; var fl = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
            foreach (var b in UnityEngine.Object.FindObjectsByType<HN.UniBoard>(FindObjectsInactive.Exclude)) if (b.IsOpen) { b.StartCoroutine((System.Collections.IEnumerator)typeof(HN.UniBoard).GetMethod("Close", fl).Invoke(b, null)); n++; }
            foreach (var b in UnityEngine.Object.FindObjectsByType<HN.UniNote>(FindObjectsInactive.Exclude)) if (HN.UniNote.AnyOpen && (HN.UniNote)typeof(HN.UniNote).GetField("open", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) == b) { b.StartCoroutine((System.Collections.IEnumerator)typeof(HN.UniNote).GetMethod("Close", fl).Invoke(b, null)); n++; }
            return "닫음 " + n;
        }
        public static string Quality(string name) { int i = Array.IndexOf(QualitySettings.names, name); if (i < 0) return "없음: " + string.Join(",", QualitySettings.names); QualitySettings.SetQualityLevel(i, true); return "품질 " + name; }
        // 퓨즈를 모두 모은 것처럼 만든다 (끝 장면 시험용)
        public static string GiveFuses(int max) { var g = OOS.MarketGame.Instance; if (!g) return "게임 없음"; int n = 0; foreach (var s in UnityEngine.Object.FindObjectsByType<HN.UniFuseSpot>(FindObjectsInactive.Include)) { var f = s.Fuse; if (!f || f.Collected || n >= max) continue; s.gameObject.SetActive(true); f.Use(); n++; } return $"퓨즈 {g.fuses}/{g.fusesNeeded}"; }
    }
}
