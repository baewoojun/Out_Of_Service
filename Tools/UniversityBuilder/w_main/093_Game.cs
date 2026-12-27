using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using HN = Hanul;
using OOS = OutOfService;
using LWG = LotteWorld.Gameplay;

// 게임 부품: 플레이어, 퓨즈, 건전지, 메모, 숨는 곳, 정문 셔터, 안내도, 비상 전원, 소리
namespace HanulBuild
{
    public static partial class Uni
    {
        public static readonly string[] FuseRooms = { "B107", "103", "301", "601", "1201" };
        static void Mats_Map()
        {
            K2.Pic("evnum", "evnum", .3f, 2.2f).SetColor("_EmissionColor", new Color(1f, .62f, .16f) * 2.4f); var b = K2.Pic("evbtn", "evnum", .4f, 1f); b.SetColor("_EmissionColor", Color.black); b.SetColor("_BaseColor", new Color(.34f, .32f, .28f));
            K2.Mt("battB", null, 1, 217, 158, 31, .6f, 0, 1, C(.55f, .36f, .05f)); K2.Mt("battC", null, 1, 191, 191, 199, .6f, .6f, 1, C(.12f, .12f, .13f));
        }
        static K2 Loose() => k = new K2 { R = new System.Random(3) };
        static GameObject MakeBattery(Transform parent, Vector3 world, float yaw)
        {
            if (!K2.Lib.ContainsKey("battery")) { Loose(); k.Def("battery", () => { foreach (int s in new[] { -1, 1 }) { k.Cyl2("battB", V(s * .0375f, .036f, -.085f), Vector3.forward, .035f, .17f, 12); k.Cyl2("battC", V(s * .0375f, .036f, .085f), Vector3.forward, .015f, .012f, 8); } }); }
            var g = SpawnAt("battery", parent, world, Quaternion.Euler(0, yaw, 0), "Battery"); NoStatic(g); var b = g.AddComponent<BoxCollider>(); b.center = V(0, .09f, 0); b.size = V(.34f, .2f, .34f); g.AddComponent<OOS.MarketInteractable>().kind = OOS.MarketInteractable.Kind.Battery; return g;
        }

        // ── 메모 ── at: "mark" = 로비 창구 위, "door:방" = 그 방 문짝, "locked:방" = 잠긴 방 문
        public class NoteDef { public string at, title, body, sign; }
        public static readonly NoteDef[] Notes =
        {
            new() { at = "mark", title = "본관 폐쇄 안내", body = "2026년 11월 30일부로 본관 사용을 종료합니다.\n\n· 야간(18시~07시)에는 건물 전원을 차단합니다.\n· 이사 작업으로 일부 계단이 막혀 있습니다. 로비 층별 안내도를 확인하십시오.\n· 비상 전원 퓨즈 5개는 도난 방지를 위해 여러 층에 나누어 보관합니다.\n\n전원이 꺼지면 정문 셔터가 자동으로 내려갑니다.\n퓨즈 5개가 모두 있어야 비상 전원이 들어오고 셔터가 열립니다.", sign = "한울대학교 시설관리팀 · 2026. 11. 27." },
            new() { at = "door:B107", title = "전기실 · 관계자 외 출입 금지", body = "비상 전원반 점검 중.\n\n1번 퓨즈는 전원반 옆 작업대에 꺼내 둠.\n나머지 넷은 103호, 301호, 601호, 1201호에 맡겨 둠.\n\n※ 지하 1층은 중앙 계단으로만 오르내릴 수 있음.", sign = "시설관리팀 김 주임" },
            new() { at = "door:103", title = "항공서비스 실습실", body = "기내 실습 모형은 12월 둘째 주에 반출합니다.\n그때까지 좌석과 카트에 손대지 마세요.\n\n시설팀에서 맡긴 물건은 기내 모형 안에 있습니다.", sign = "항공서비스학과 조교실" },
            new() { at = "door:301", title = "이큐브 스튜디오", body = "촬영 장비 반출 완료.\n조명 스탠드와 방음 패널은 그대로 둡니다.\n\n시설팀 보관품: 스튜디오 안 탁자 위.", sign = "교육혁신원" },
            new() { at = "door:601", title = "국제회의실", body = "회의실 집기는 12월 말까지 그대로 둡니다.\n\n사회자석 스탠드 옆에 있는 물건은 시설팀 것입니다.\n치우지 마십시오.", sign = "총무처" },
            new() { at = "door:1201", title = "예배실", body = "마지막 예배 · 11월 29일 주일\n\n제단 위에 올려 둔 물건은 시설팀에서 찾아갈 예정입니다.\n그대로 두어 주세요.", sign = "교목실" },
            new() { at = "locked:302", title = "계단 통행 안내", body = "서쪽 계단 3층 ↔ 4층\n이삿짐을 쌓아 두어 지나갈 수 없습니다.\n\n4층과 5층은 동쪽 계단으로 올라가십시오.", sign = "시설관리팀" },
            new() { at = "locked:516", title = "계단 통행 안내", body = "동쪽 계단 5층 ↔ 6층 폐쇄.\n\n6층 국제회의실과 강당은 서쪽 계단으로 올라가십시오.", sign = "시설관리팀" },
            new() { at = "locked:604", title = "7층 이상 가는 길", body = "7층 ~ 9층: 중앙 계단 (하늘 로비 북쪽)\n10층 ~ 12층: 9층에서 비상 계단으로 갈아타십시오.\n\n엘리베이터는 전원 차단으로 운행하지 않습니다.", sign = "시설관리팀" },
            new() { at = "locked:905", title = "비상 계단", body = "10층 이상은 비상 계단으로만 갈 수 있습니다.\n\n비상 계단 입구는 중앙 계단 바로 옆, 서쪽 철문입니다.", sign = "시설관리팀" },
            new() { at = "locked:204", title = "조교님께", body = "중간고사 답안지는 201호 교탁 위에 두고 갑니다.\n\n본관에서 보는 마지막 시험이라니 기분이 이상하네요.\n새 건물에서 뵙겠습니다.", sign = "21학번 일동" },
            new() { at = "locked:112", title = "야간 순찰 일지", body = "12/1 02:10  6층 유리 복도 창문 열려 있음 → 닫음\n12/3 03:40  엘리베이터 전원 차단 확인\n12/5 01:20  지하 1층 편의점 자동문 열려 있음 → 손으로 닫음\n12/8 04:05  12층 예배실 문 열려 있음 → 닫음\n\n특이 사항 없음.", sign = "경비실" },
        };
        static GameObject MakeNote(Transform parent, Vector3 world, Quaternion rot, NoteDef d, int pic)
        {
            string key = "note_paper" + pic % 4; if (!K2.Lib.ContainsKey(key)) { Loose(); float u = (pic % 2) * .5f, v = (pic / 2 % 2) * .5f; k.Def(key, () => k.Img("papers", Vector3.zero, Vector3.right, Vector3.up, .21f, .297f, u, v, u + .5f, v + .5f)); }
            var g = SpawnAt(key, parent, world, rot, "Note " + d.title); NoStatic(g); var b = g.AddComponent<BoxCollider>(); b.size = V(.25f, .33f, .05f); b.isTrigger = true; var n = g.AddComponent<HN.UniNote>(); n.title = d.title; n.body = d.body; n.sign = d.sign; return g;
        }
        static Room RoomOf(string id) => Rooms.FirstOrDefault(r => r.id == id);
        static void MapNotes()
        {
            int i = 0; foreach (var d in Notes)
            {
                i++; GameObject made = null;
                if (d.at == "mark") { var m = marks.FirstOrDefault(q => q.type == "note"); if (m != null) { var s = sps.First(x => x.root == m.root); made = MakeNote(s.Game, m.root.TransformPoint(m.p) + Vector3.up * .003f, Quaternion.Euler(90, m.root.eulerAngles.y + m.yaw + 12, 0), d, i); } }
                else if (d.at.StartsWith("door:"))
                {
                    var s = SpOf(d.at[5..]); var way = s == null ? null : ways.FirstOrDefault(w => w.root == s.root && w.leaves.Count > 0);
                    if (way != null) { var leaf = way.leaves[0]; bool steel = way.style.StartsWith("steel"), glass = way.style.StartsWith("glass"); made = MakeNote(leaf, Vector3.zero, Quaternion.identity, d, i); made.transform.localPosition = V(steel ? .30f : glass ? .40f : .30f, steel ? 1.08f : glass ? 1.32f : 1.46f, -.0235f); made.transform.localRotation = Quaternion.Euler(0, 0, (i % 3 - 1) * 2.5f); }
                }
                else if (d.at.StartsWith("locked:"))
                {
                    var r = RoomOf(d.at[7..]); if (r != null && r.doors.Count > 0)
                    {
                        var op = r.doors[0]; var wp = V(op.at, FY[r.fl], op.wall == 'N' ? r.z1 : r.z0); var m = marks.FirstOrDefault(q => q.type == "locked" && q.go && FlatV(q.go.transform.position - wp).magnitude < .4f && Mathf.Abs(q.go.transform.position.y - wp.y) < .3f);
                        if (m != null) { made = MakeNote(m.go.transform, Vector3.zero, Quaternion.identity, d, i); made.transform.localPosition = V(-op.w / 2 + (op.dbl == 1 ? .28f : .30f), 1.46f, -.0235f); made.transform.localRotation = Quaternion.Euler(0, 0, (i % 3 - 1) * 2.5f); }
                    }
                }
                if (!made) mlog.Add("메모를 못 놓음: " + d.at + " " + d.title);
            }
        }

        // ── 숨는 곳 ── 표시 자리의 가구를 감싸는 상자를 만들어 E 로 들어가게 한다
        static int MapHides()
        {
            int n = 0; foreach (var m in marks.Where(q => q.type == "hide"))
            {
                var s = sps.FirstOrDefault(x => x.root == m.root); if (s == null) continue; Vector3 p = m.root.TransformPoint(m.p), ex = m.root.TransformPoint(m.exit); float yaw = m.root.eulerAngles.y + m.yaw, h = Mathf.Clamp(m.h, 1.0f, 2.2f);
                var bb = new Bounds(p + Vector3.up * h / 2, V(.66f, h, .66f));
                // 벽·바닥(Shell)의 부딪힘 상자는 감싸지 않는다: 문 옆의 짧은 벽 조각까지 삼키면 상자가 벽 너머 복도로 튀어나와, 복도에서 벽을 보고도 숨기가 된다
                var shell = s.root.Find("Shell");
                foreach (var c in Physics.OverlapSphere(p + Vector3.up * Mathf.Min(.7f, h * .5f), .55f, ~0, QueryTriggerInteraction.Ignore)) { var cb = c.bounds; if (cb.size.x > 3 || cb.size.z > 3 || cb.size.y > 3.3f || !c.transform.IsChildOf(s.root) || (shell && c.transform.IsChildOf(shell))) continue; bb.Encapsulate(cb); }
                Vector3 mn = Vector3.Max(bb.min, p - V(1.3f, 0, 1.3f)) - V(.03f, 0, .03f), mx = Vector3.Min(bb.max, p + V(1.3f, 9, 1.3f)) + V(.03f, 0, .03f); mn.y = p.y + .02f; mx.y = p.y + h + .06f;
                if (s.room != null && s.boxes.Count > 0) { var cell = s.boxes[0]; mn.x = Mathf.Max(mn.x, cell.min.x + .01f); mn.z = Mathf.Max(mn.z, cell.min.z + .01f); mx.x = Mathf.Min(mx.x, cell.max.x - .01f); mx.z = Mathf.Min(mx.z, cell.max.z - .01f); }   /* 여유(.03)를 준 뒤에 방 안쪽 벽면으로 자른다 */
                var g = Node("Hide " + m.text, s.Game, Vector3.zero, 0); g.SetPositionAndRotation((mn + mx) / 2, Quaternion.identity); var box = g.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = mx - mn;
                var hp = Node("HidePoint", g, Vector3.zero, 0); hp.SetPositionAndRotation(V(p.x, p.y + (h >= 1.75f ? 0 : h - .15f - 1.62f), p.z), Quaternion.Euler(0, yaw, 0)); var xp = Node("ExitPoint", g, Vector3.zero, 0); xp.SetPositionAndRotation(ex, Quaternion.Euler(0, yaw, 0));
                var hs = g.gameObject.AddComponent<OOS.HideSpot>(); hs.spotName = m.text; hs.hidePoint = hp; hs.exitPoint = xp; n++;
            }
            return n;
        }

        static HN.UniBoard.Stair BSt(string n, float x, int lo, int hi, bool bl) => new() { name = n, x = x, low = lo, high = hi, blocked = bl };
        static void MapGame(HN.UniElevator ev)
        {
            var scene = SceneManager.GetActiveScene();
            // 플레이어: 1층 로비, 내려온 정문 셔터를 등지고 선다
            var spawn = Node("Spawn_Lobby", gameRoot, V(-2.2f, FY[1], 2.6f), 0); var playerPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Maps/LotteWorld/Gameplay/Prefabs/LW_Player.prefab");
            if (playerPf) { var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPf, scene); player.transform.SetParent(gameRoot, false); var pcc = player.GetComponent<CharacterController>(); float lift = pcc ? pcc.height * .5f - pcc.center.y + .05f : .05f; player.transform.SetPositionAndRotation(spawn.position + Vector3.up * lift, spawn.rotation); var mp = player.GetComponent<OOS.MarketPlayer>(); if (mp) mp.interactDistance = 2.0f; /* 기본 3m 면 2.2~3m 에서 E 를 누를 때 양문의 한 짝만 열린다. 이 맵에는 3m 로 집어야 할 상품이 없다 */ } else mlog.Add("!! 플레이어 프리팹 없음");
            var gameGo = Node("Game", gameRoot, Vector3.zero, 0).gameObject; var game = gameGo.AddComponent<OOS.MarketGame>(); var ug = gameGo.AddComponent<HN.UniGame>();

            // 퓨즈
            var fusePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Maps/LotteWorld/Gameplay/Prefabs/LW_Fuse.prefab"); var resp = Node("Respawns", gameRoot, Vector3.zero, 0); var places = new List<HN.UniBoard.FusePlace>(); int nf = 0;
            foreach (var m in marks.Where(q => q.type == "fuse"))
            {
                var s = sps.FirstOrDefault(x => x.root == m.root); if (s == null || !fusePf) continue; if (!FuseRooms.Contains(s.id)) { mlog.Add("퓨즈 방이 아닌 곳의 퓨즈 표시를 버림: " + s.id); continue; }
                var hold = Node("Fuse " + s.id, s.root, Vector3.zero, 0); hold.SetPositionAndRotation(m.root.TransformPoint(m.p) + Vector3.up * .02f, Quaternion.Euler(0, m.root.eulerAngles.y + m.yaw, 0)); var f = (GameObject)PrefabUtility.InstantiatePrefab(fusePf, hold); f.transform.localPosition = Vector3.zero; f.transform.localRotation = Quaternion.identity; f.name = "Fuse";
                var spot = hold.gameObject.AddComponent<HN.UniFuseSpot>(); spot.id = s.id; var way = ways.FirstOrDefault(w => w.root == s.root); var rp = Node("Respawn " + s.id, resp, Vector3.zero, 0);
                if (way != null) { var o = way.a == s ? way.frame.forward : -way.frame.forward; rp.SetPositionAndRotation(way.frame.position + o * 1.1f, Quaternion.LookRotation(-o)); } else rp.SetPositionAndRotation(hold.position, hold.rotation);
                spot.respawn = rp; s.items.Add(hold.gameObject); places.Add(new HN.UniBoard.FusePlace { fuse = hold, room = s.room.num + "호 " + s.room.name }); nf++;
            }
            game.fusesNeeded = Mathf.Max(1, nf); foreach (var id in FuseRooms) if (SpOf(id) != null && !places.Any(p => p.fuse.name == "Fuse " + id)) mlog.Add("!! 퓨즈 표시가 없는 퓨즈 방: " + id);

            // 건전지, 메모, 숨는 곳
            int nb = 0; foreach (var m in marks.Where(q => q.type == "battery")) { var s = sps.FirstOrDefault(x => x.root == m.root); if (s == null) continue; MakeBattery(s.Game, m.root.TransformPoint(m.p) + Vector3.up * .004f, m.root.eulerAngles.y + m.yaw + K2.Hash(s.id) % 70); nb++; }
            MapNotes(); int nh = MapHides();

            // 정문 셔터: 퓨즈를 다 모은 뒤 그 앞에 다가서면 말려 올라가며 탈출한다 (UniGame). exitBox 는 셔터가 다른 방법으로 열렸을 때를 위한 것
            var gm = marks.FirstOrDefault(q => q.type == "gate" && q.go);
            if (gm != null)
            {
                var gp = gm.go.transform.position; var gt = Node("ExitGate", gameRoot, V(gp.x, FY[1], gp.z), 0); var eg = gt.gameObject.AddComponent<LWG.LWEscapeGate>(); eg.shutter = gm.go.transform; eg.blocker = gm.go.GetComponent<Collider>(); eg.rollUp = true; eg.openSeconds = 4;
                var au = gt.gameObject.AddComponent<AudioSource>(); au.playOnAwake = false; au.spatialBlend = 1; au.rolloffMode = AudioRolloffMode.Linear; au.minDistance = 2; au.maxDistance = 40; au.clip = Clip("ride_winch_loop"); eg.openSound = au;
                eg.promptBox = new Bounds(V(0, 1.2f, 1.3f), V(4.6f, 3, 2.6f)); eg.exitBox = new Bounds(V(-gp.x, 1.2f, -1.75f), V(8.8f, 3, 2.3f)); eg.pressMessage = "셔터가 내려와 있다. 비상 전원이 돌아와야 열린다."; eg.openMessage = "정문 셔터가 열렸다. 밖으로 나가라."; ug.gate = eg;
                GameObjectUtility.SetStaticEditorFlags(gm.go, GameObjectUtility.GetStaticEditorFlags(gm.go) & StaticEditorFlags.ContributeGI); if (!eg.blocker) mlog.Add("!! 정문 셔터에 부딪힘 상자가 없음");
            }
            else mlog.Add("정문 셔터 표시 없음 (로비를 안 지었으면 정상)");

            // 층별 안내도 (로비 뒷벽)
            if (SpOf("L") != null)
            {
                var bd = Node("Board", gameRoot, V(-6.4f, FY[1] + 2.25f, LbZ - .14f), 0); bd.gameObject.AddComponent<BoxCollider>().size = V(2.0f, 2.8f, .1f); var ub = bd.gameObject.AddComponent<HN.UniBoard>(); ub.floorY = FY.Take(13).ToArray(); ub.fuses = places.ToArray(); ub.elevator = ev;
                ub.stairs = new[] { BSt("서쪽 계단", -63.5f, 1, 3, false), BSt("서쪽 계단", -63.5f, 3, 4, true), BSt("서쪽 계단", -63.5f, 4, 6, false), BSt("동쪽 계단", 63.5f, 1, 2, true), BSt("동쪽 계단", 63.5f, 2, 5, false), BSt("동쪽 계단", 63.5f, 5, 6, true), BSt("중앙 계단", -7f, 0, 1, false), BSt("중앙 계단", -7f, 6, 9, false), BSt("비상 계단", -11.3f, 9, 12, false) };
            }
            // 비상 전원, 소리, 화면 효과
            var pw = Node("Power", gameRoot, Vector3.zero, 0).gameObject.AddComponent<HN.UniPower>(); pw.off = new[] { K2.Mats["lens"], K2.Mats["lamp"] }; pw.on = new[] { K2.Mats["tubeOn"], K2.Mats["lampOn"] }; pw.breaker = Clip("ride_start_clunk"); pw.buzz = Clip("light_buzz_loop"); ug.power = pw; ug.elevator = ev;
            var am = Node("Ambience", gameRoot, Vector3.zero, 0).gameObject.AddComponent<HN.UniAmbience>(); am.wind = Clip("ride_wind_loop"); am.distant = new[] { Clip("lw_bldg_door_close"), Clip("light_click_1"), Clip("ride_lapbar_lock"), Clip("light_click_3") }.Where(c => c).ToArray();
            var vol = Node("PostFX", gameRoot, Vector3.zero, 0).gameObject.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 0; vol.sharedProfile = Shot.Profile();
            mlog.Insert(0, $"게임: 퓨즈 {nf}, 건전지 {nb}, 숨는 곳 {nh}, 메모 {Notes.Length - mlog.Count(l => l.StartsWith("메모를 못"))}");
        }
        // 퓨즈 방에 있는 등: 복도·계단의 fluor/down 과 이름이 다르다. 이름으로 고른다("lens" 재질은 컵·뚜껑 같은 투명 플라스틱에도 쓰여서 재질만으로는 못 고른다)
        static readonly string[] RoomLampNames = { "b_hangfl", "C_down", "C_lantern", "d_fres", "d_ledpan", "A_psu" };
        static void MapLamps(HN.UniPower pw)
        {
            var l = new List<HN.UniPower.Lamp>(); Material a = K2.Mats["lens"], b = K2.Mats["lamp"]; int seen = 0, inRooms = 0; var per = new List<string>();
            foreach (var s in sps.Where(s => s.type is "hall" or "stair" or "lobby" || FuseRooms.Contains(s.id)))
            {
                bool fr = FuseRooms.Contains(s.id); var shell = s.root.Find("Shell"); int before = l.Count;
                foreach (var r in s.root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    string n = r.gameObject.name; bool hallLamp = n is "fluor" or "down";
                    /* 퓨즈 방: 이름이 등인 것과, 방 껍데기(Shell/Shell)에 합쳐 넣은 천장 형광등. Inside 밑에 합친 것에는 투명 소품이 섞여 있어 뺀다 */
                    bool shellLamp = fr && n == "Shell" && shell && r.transform.parent == shell; bool roomLamp = fr && (shellLamp || RoomLampNames.Any(q => n.StartsWith(q)));
                    if (!hallLamp && !roomLamp) continue; var ms = r.sharedMaterials; if (!ms.Contains(a) && !ms.Contains(b)) continue;
                    if (!fr) { if (K2.Hash(s.id + seen++) % 5 >= 3) continue; }   // 비상 전원이라 복도·계단·로비 등은 다섯에 셋만 켜진다
                    else inRooms++;   // 퓨즈 방 등은 다 켠다: 마지막 퓨즈를 주운 방 안에서 등이 켜지는 것이 보여야 한다
                    var at = r.bounds.center + Vector3.down * .15f; if (shellLamp && s.boxes.Count > 0) { var c = s.boxes[0]; at = new Vector3(c.center.x, c.max.y - .35f, c.center.z); } if ((fr || s.type == "lobby") && s.boxes.Count > 0) at.y = Mathf.Min(at.y, s.boxes[0].min.y + 4.0f);   /* 천장이 높은 방(601 5.4m, 로비 8.7m)은 실제 조명을 바닥 위 4m 아래로 내린다: 그림자 없는 점광이라 자리는 바닥 밝기만 바꾼다 */
                    l.Add(new HN.UniPower.Lamp { renderer = r, at = at, cell = s.cell });
                }
                if (fr) per.Add($"{s.id} {l.Count - before}");
            }
            pw.lamps = l.ToArray(); mlog.Add($"비상 전원 등 {l.Count}/{seen + inRooms} (퓨즈 방 {inRooms}: {string.Join(", ", per)})");
        }

        // ── 빛 탐지점과 반사 상자 ──
        static void LightProbesAt(Transform root, Bounds b, float step, params float[] ys)
        {
            var g = new GameObject("LightProbes"); g.transform.SetParent(root, true); var l = new List<Vector3>(); int nx = Mathf.Max(1, Mathf.RoundToInt(b.size.x / step)), nz = Mathf.Max(1, Mathf.RoundToInt(b.size.z / step));
            for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++) foreach (var y in ys) l.Add(g.transform.InverseTransformPoint(V(Mathf.Lerp(b.min.x + .3f, b.max.x - .3f, i / (float)nx), y < 0 ? b.max.y + y : b.min.y + y, Mathf.Lerp(b.min.z + .3f, b.max.z - .3f, j / (float)nz))));
            g.AddComponent<LightProbeGroup>().probePositions = l.ToArray();
        }
        static void MapProbes()
        {
            int np = 0, nr = 0; foreach (var s in sps)
            {
                if (s.type == "car") continue; var host = s.root.Find("Inside") ?? s.root.Find("Shell") ?? s.root;
                if (s.type == "hall") { foreach (var b in Boxes(s.hall.poly, FY[s.f], s.hall.st.H)) { LightProbesAt(s.root, b, 3.6f, .45f, -.4f); Shot.Probe(host, b, 64); nr++; } }
                else if (s.type == "lobby") { LightProbesAt(s.root, s.boxes[0], 3.4f, .45f, 3.0f, -1.2f); Shot.Probe(host, s.boxes[0], 256); LightProbesAt(s.root, s.boxes[1], 2.6f, .45f, -.5f); nr++; }
                else { var b = s.boxes[0]; LightProbesAt(s.root, b, 3.2f, .45f, -.4f); Shot.Probe(host, b, 32); nr++; }
            }
            // 반사 상자는 굽기 과정에 맡기지 않는다(건물 전체를 254번 그리다 그래픽 장치가 멈춘다). Custom 으로 두고 MapCubes 로 하나씩 굽는다
            foreach (var p in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include)) { p.mode = UnityEngine.Rendering.ReflectionProbeMode.Custom; p.farClipPlane = Mathf.Clamp(Mathf.Max(p.size.x, p.size.z) * .75f + 3f, 8f, 45f); }
            foreach (var g in UnityEngine.Object.FindObjectsByType<LightProbeGroup>(FindObjectsInactive.Include)) np += g.probePositions.Length; mlog.Add($"빛 탐지점 {np}, 반사 상자 {nr}");
        }
    }
}
