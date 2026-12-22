using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

// 방 표. 좌표(m): x 동쪽, z 북쪽, 원점 = 본관 앞 가운데. 층 0 = 지하 1층
// id | 층 | x0 | x1 | z0 | z1 | 번호 | 이름 | 종류 | o 들어감 · l 잠김 · h 홀(따로 지음) | 문(벽:자리[:모양]) | 창 있는 벽
//   문 자리는 벽을 따라 잰 세계 좌표(N·S 벽이면 x, E·W 벽이면 z). 비우면 규칙대로(복도 쪽 벽, x0+2.2, 14m 넘으면 x1-2.2 도)
namespace HanulBuild
{
    public class Opening { public float at, w = 1.0f, h = 2.12f; public char wall; public string style = "wood"; public bool locked; public string plateText; public int plate = -1; public int dbl; }
    public class Room
    {
        public string id, num, name, kind; public int fl; public float x0, x1, z0, z1; public char state; public List<Opening> doors = new(); public string win = "";
        public bool Open => state == 'o'; public float W => (Back ? x1 - x0 : x1 - x0); public float D => z1 - z0; public int plate;
        // 방 좌표: 문 있는 벽이 z=0, 들어가서 오른쪽이 +x, 창 쪽이 z=D. 문이 북쪽 벽이면 180도 돌린다
        public bool Back => doors.Count > 0 ? doors[0].wall == 'N' : z1 <= 8.6f;
        public Vector3 Origin => Back ? new Vector3(x1, Uni.FY[fl], z1) : new Vector3(x0, Uni.FY[fl], z0); public float Yaw => Back ? 180 : 0;
        public Vector3 ToLocal(float x, float y, float z) => Back ? new Vector3(x1 - x, y, z1 - z) : new Vector3(x - x0, y, z - z0);
        public Vector3 ToWorld(Vector3 l) => Back ? new Vector3(x1 - l.x, Uni.FY[fl] + l.y, z1 - l.z) : new Vector3(x0 + l.x, Uni.FY[fl] + l.y, z0 + l.z);
        // 방 좌표에서 본 벽 이름: F 앞(문) B 뒤(창) L 왼쪽 R 오른쪽
        public char Side(char w) => w switch { 'N' => Back ? 'F' : 'B', 'S' => Back ? 'B' : 'F', 'E' => Back ? 'L' : 'R', _ => Back ? 'R' : 'L' };
        public int Seed => K2.Hash(id);
    }
    public static partial class Uni
    {
        public static readonly float[] FY = { -3.9f, 0, 5.2f, 9.1f, 13.0f, 16.9f, 20.8f, 24.7f, 28.6f, 32.5f, 36.4f, 40.3f, 44.2f, 48.1f };
        public static string FN(int f) => f == 0 ? "B1" : f + "F";
        const string RoomTable = @"
B1P|0|-46.5|-38.5|3.5|20.5||지하 통로 입구|passage|h||
B101|0|-38.5|-26|3.5|8.5|B101|학생매점|cvs|o|N:-35.4:auto|
B102|0|-26|-13.5|3.5|8.5|B102|창고|store|o||
B103|0|-38.5|-26|11.5|20.5|B103|한울버거|burger|o|S:-32.2:none|
B104|0|-26|-13.5|11.5|20.5|B104|임대 문의|shop|l|S:-19.8:shutter|
B105|0|-13.5|-4.5|0|8.5|B105|기계실|mech|o|N:-11.3:steel2|
B106|0|-4.5|4.5|0|8.5|B106|창고|store|l|N:-2.3:steel|
B107|0|4.5|13.5|0|8.5|B107|전기실|elec|o|N:6.7:steel2|
B108|0|-13.5|-4.7|11.5|18|B108|비품실|supply|o||
B109|0|4.7|13.5|11.5|18|B109|창고|store|l||
B1WC|0|4.7|13.5|24.3|28||화장실|wc|o|S:5.8:wc|
1LOB|1|-13.5|13.5|0|17.5||로비|lobby|h||S
109|1|4.7|13.5|24.3|28|109|3D 프린팅 실습실|print3d|o|S:5.9:glass|N
101|1|-67.5|-57.5|-4.5|8.5|101|글로벌 라운지|lounge|o|N:-62.5:glass2|SW
102|1|-57.5|-46.5|-4.5|8.5|102|계단강의실|step|o|N:-55.9:wood2|S
105|1|-59.5|-46.5|11.5|22.5|105|G-Room|groom|o|S:-53:glass2|N
106|1|-46.5|-33.5|3.5|8.5|106|학생성공센터|success|o|N:-43.6:glass|S
107|1|-33.5|-23.5|3.5|8.5|107|공부방|study|o||S
108|1|-23.5|-13.5|3.5|8.5|108|카페|cafe|o|N:-18.5:none|S
103|1|-46.5|-28.9|11.5|20.5|103|항공서비스 실습실|cabin|o|S:-44.3:wood,S:-31.1:wood|N
104|1|-28.9|-20.2|11.5|20.5|104|강의실|lecture|l||N
1WC|1|-20.2|-13.5|11.5|20.5||화장실|wc|o|S:-18.6:wc|N
110|1|13.5|30|3.5|8.5|110|행정 사무실|admin|o||S
111|1|30|46.5|3.5|8.5|111|우편물 보관실|mail|o||S
112|1|13.5|30|11.5|20.5|112|행정 사무실|admin|l||N
113|1|30|46.5|11.5|20.5|113|강의실|lecture|l||N
117|1|46.5|57.5|-4.5|8.5|117|시설관리본부|facility|o|N:48.7:steel|S
118|1|57.5|67.5|-4.5|8.5|118|창고|store|l|N:59.7:steel|SE
119|1|46.5|59.5|11.5|22.5|119|강의실|lecture|l||N
2MEZ|2|-13.5|13.5|11.5|17.5||중2층|mezz|h||
2WC|2|4.7|13.5|24.3|28||화장실|wc|o|S:5.8:wc|N
203|2|-46.5|-30|3.5|8.5|203|강의실|lecture|o||S
204|2|-30|-13.5|3.5|8.5|204|강의실|lecture|l||S
205|2|-46.5|-30|11.5|20.5|205|강의실|lecture|o||N
207|2|-30|-13.5|11.5|20.5|207|강의실|lecture|l||N
201|2|-67.5|-46.5|-4.5|8.5|201|대형 강의실|biglect|o|N:-64.4:wood2,N:-49.6:wood2|SW
202|2|-59.5|-46.5|11.5|22.5|202|강의실|lecture|l||N
206B|2|13.5|30|3.5|8.5|206B|예비군 사무실|army|o|N:15.7:wood|S
208|2|30|46.5|3.5|8.5|208|학생상담센터|counsel|o|N:32.2:wood|S
209|2|13.5|30|11.5|20.5|209|강의실|lecture|l||N
210|2|30|46.5|11.5|20.5|210|강의실|lecture|o||N
211|2|46.5|67.5|-4.5|8.5|211|창의·융합공간|creative|o|N:57:glass2|SE
212|2|46.5|59.5|11.5|22.5|212|동아리실|club|o||N
307|3|-13.5|-4.5|0|8.5|307|강의실|lecture|l||S
308|3|-4.5|4.5|0|8.5|308|강의실|lecture|o||S
309|3|4.5|13.5|0|8.5|309|강의실|lecture|l||S
310|3|-13.5|-4.7|11.5|18|310|비품실|supply|o||
311|3|4.7|13.5|11.5|18|311|휴게실|rest|o||
3WC|3|4.7|13.5|24.3|28||화장실|wc|o|S:5.8:wc|N
303|3|-46.5|-30|3.5|8.5|303|학과 사무실|dept|o||S
304|3|-30|-13.5|3.5|8.5|304|학과 사무실|dept|l||S
305|3|-46.5|-30|11.5|20.5|305|강의실|lecture|o||N
306|3|-30|-13.5|11.5|20.5|306|강의실|lecture|l||N
301|3|-67.5|-46.5|-4.5|8.5|301|이큐브 스튜디오|ecube|o|N:-57:steel2|SW
302|3|-59.5|-46.5|11.5|22.5|302|강의실|lecture|l||N
312|3|13.5|30|3.5|8.5|312|학과 사무실|dept|o||S
313|3|30|46.5|3.5|8.5|313|강의실|lecture|l||S
314|3|13.5|30|11.5|20.5|314|강의실|lecture|l||N
315|3|30|46.5|11.5|20.5|315|강의실|lecture|o||N
316|3|46.5|67.5|-4.5|8.5|316|과학 실습실|sci|o|N:48.7:wood,N:65.3:wood|SE
317|3|46.5|59.5|11.5|22.5|317|강의실|lecture|o||N
408|4|-13.5|-4.5|0|8.5|408|강의실|lecture|o||S
409|4|-4.5|4.5|0|8.5|409|강의실|lecture|l||S
410|4|4.5|13.5|0|8.5|410|강의실|lecture|l||S
411|4|-13.5|-4.7|11.5|18|411|비품실|supply|l||
412|4|4.7|13.5|11.5|18|412|휴게실|rest|o||
4WC|4|4.7|13.5|24.3|28||화장실|wc|o|S:5.8:wc|N
403|4|-46.5|-35.5|3.5|8.5|403|교수 연구실|prof|o||S
404|4|-35.5|-24.5|3.5|8.5|404|교수 연구실|prof|l||S
405|4|-24.5|-13.5|3.5|8.5|405|교수 연구실|prof|o||S
406|4|-46.5|-30|11.5|20.5|406|컴퓨터실|computer|o||N
407|4|-30|-13.5|11.5|20.5|407|강의실|lecture|l||N
401|4|-67.5|-46.5|-4.5|8.5|401|건축 실습실|arch|o|N:-65.3:wood,N:-48.7:wood|SW
402|4|-59.5|-46.5|11.5|22.5|402|강의실|lecture|l||N
413|4|13.5|24.5|3.5|8.5|413|교수 연구실|prof|o||S
414|4|24.5|35.5|3.5|8.5|414|교수 연구실|prof|l||S
415|4|35.5|46.5|3.5|8.5|415|교수 연구실|prof|l||S
416|4|13.5|30|11.5|20.5|416|강의실|lecture|o||N
417|4|30|46.5|11.5|20.5|417|컴퓨터실|computer|l||N
418|4|46.5|67.5|-4.5|8.5|418|대형 강의실|biglect|o|N:49.6:wood2,N:64.4:wood2|SE
419|4|46.5|59.5|11.5|22.5|419|강의실|lecture|l||N
508|5|-13.5|-4.5|0|8.5|508|강의실|lecture|l||S
509|5|-4.5|4.5|0|8.5|509|강의실|lecture|o||S
510|5|4.5|13.5|0|8.5|510|강의실|lecture|l||S
511|5|-13.5|-4.7|11.5|18|511|비품실|supply|o||
512|5|4.7|13.5|11.5|18|512|휴게실|rest|l||
5WC|5|4.7|13.5|24.3|28||화장실|wc|o|S:5.8:wc|N
503|5|-46.5|-35.5|3.5|8.5|503|교수 연구실|prof|o||S
504|5|-35.5|-24.5|3.5|8.5|504|교수 연구실|prof|l||S
505|5|-24.5|-13.5|3.5|8.5|505|교수 연구실|prof|l||S
506|5|-46.5|-30|11.5|20.5|506|강의실|lecture|o||N
507|5|-30|-13.5|11.5|20.5|507|강의실|lecture|l||N
501|5|-67.5|-46.5|-4.5|8.5|501|간호 실습실|nurse|o|N:-65.3:wood,N:-48.7:wood|SW
502|5|-59.5|-46.5|11.5|22.5|502|강의실|lecture|l||N
513|5|13.5|24.5|3.5|8.5|513|교수 연구실|prof|o||S
514|5|24.5|35.5|3.5|8.5|514|교수 연구실|prof|l||S
515|5|35.5|46.5|3.5|8.5|515|교수 연구실|prof|o||S
516|5|13.5|30|11.5|20.5|516|강의실|lecture|l||N
517|5|30|46.5|11.5|20.5|517|강의실|lecture|o||N
518|5|46.5|67.5|-4.5|8.5|518|교직원 식당|canteen|o|N:57:glass2|SE
519|5|46.5|59.5|11.5|22.5|519|주방|kitchen|o|S:48.7:steel|N
603|6|-13.5|-4.5|0|8.5|603|회의실|meeting|o||S
604|6|-4.5|4.5|0|8.5|604|사무실|office|l||S
605|6|4.5|13.5|0|8.5|605|교목실|chaplain|o||S
6WC|6|4.7|13.5|24.3|28||화장실|wc|o|S:5.8:wc|N
601|6|-67.5|-46.5|-4.5|11.5|601|국제회의실|conf|o|N:-58.2:wood2,N:-48.6:wood2|SW
602|6|-59.5|-50|16.5|22.5|602|대기실|waiting|o||N
606|6|46.5|67.5|-4.5|11.5|606|대강당|audit|o|N:48.6:wood2,N:58.2:wood2|SE
607|6|50|59.5|16.5|22.5|607|대기실|waiting|o||N
701|7|-13.5|-4.5|0|8.5|701|교수 연구실|prof|o||S
702|7|-4.5|4.5|0|8.5|702|교수 연구실|prof|l||S
703|7|4.5|13.5|0|8.5|703|대학원 연구실|grad|o||S
704|7|-13.5|-4.7|11.5|18|704|교수 연구실|prof|l||
705|7|4.7|13.5|11.5|18|705|회의실|meeting|o||
7WC|7|4.7|13.5|24.3|28||화장실|wc|o|S:5.8:wc|N
801|8|-13.5|-4.5|0|8.5|801|연구처|office|l||S
802|8|-4.5|4.5|0|8.5|802|산학협력단|office|o||S
803|8|4.5|13.5|0|8.5|803|교수 연구실|prof|l||S
804|8|-13.5|-4.7|11.5|18|804|자료실|archive|o||
805|8|4.7|13.5|11.5|18|805|교수 연구실|prof|l||
8WC|8|4.7|13.5|24.3|28||화장실|wc|o|S:5.8:wc|N
901|9|-13.5|-6|0|8.5|901|감사실|office|l||S
902|9|-6|6|0|8.5|902|기획처|office|o||S
903|9|6|13.5|0|8.5|903|교수 연구실|prof|o||S
904|9|-13.5|-4.7|11.5|18|904|자료실|archive|o||
905|9|4.7|13.5|11.5|18|905|회의실|meeting|l||
9WC|9|4.7|13.5|24.3|28||화장실|wc|o|S:5.8:wc|N
1001|10|-13.5|2.7|0|8.5|1001|총장실|president|o|N:.5:wood2|S
1002|10|2.7|13.5|0|8.5|1002|부총장실|vp|o|N:4.9:wood2|S
1003|10|-13.5|-4.7|11.5|18|1003|회의실|meeting|o||
1004|10|4.7|13.5|11.5|18|1004|비서실|secretary|o||
10WC|10|4.7|13.5|24.3|28||화장실|wc|o|S:5.8:wc|N
1101|11|-13.5|-4.5|0|8.5|1101|재무처|office|o||S
1102|11|-4.5|4.5|0|8.5|1102|회의실|meeting|l||S
1103|11|4.5|13.5|0|8.5|1103|사무실|office|l||S
1104|11|-13.5|-4.7|11.5|18|1104|문서고|archive|o||
1105|11|4.7|13.5|11.5|18|1105|총무처|office|o||
11WC|11|4.7|13.5|24.3|28||화장실|wc|o|S:5.8:wc|N
1201|12|-12.1|12.1|1.4|16|1201|예배실|chapel|o|N:0:wood2|S
1202|12|-3.4|7|20.4|26.6|1202|신학과|theology|o|S:-1.2:wood|N
";
        static List<Room> rooms; public static List<Room> Rooms => rooms ??= Parse();
        public static Room R(string id) => Rooms.First(r => r.id == id);
        static List<Room> Parse()
        {
            float N(string s) => float.Parse(s, CultureInfo.InvariantCulture); var o = new List<Room>(); int plate = 0;
            foreach (var line in RoomTable.Split('\n').Select(q => q.Trim()).Where(q => q.Length > 0))
            {
                var c = line.Split('|'); var r = new Room { id = c[0], fl = int.Parse(c[1]), x0 = N(c[2]), x1 = N(c[3]), z0 = N(c[4]), z1 = N(c[5]), num = c[6], name = c[7], kind = c[8], state = c[9][0], win = c.Length > 11 ? c[11] : "" }; r.plate = r.num != "" ? plate++ : -1;
                if (r.state != 'h')
                {
                    var ds = new List<string>(); if (c[10].Length > 0) ds.AddRange(c[10].Split(',')); else { char w = r.z1 <= 8.6f ? 'N' : 'S'; ds.Add($"{w}:{(r.x0 + 2.2f).ToString(CultureInfo.InvariantCulture)}"); if (r.x1 - r.x0 > 14) ds.Add($"{w}:{(r.x1 - 2.2f).ToString(CultureInfo.InvariantCulture)}"); }
                    foreach (var d in ds)
                    {
                        var q = d.Split(':'); var op = new Opening { wall = q[0][0], at = N(q[1]), style = q.Length > 2 ? q[2] : "wood", locked = r.state == 'l', plate = r.plate };
                        switch (op.style) { case "wood": case "steel": case "wc": op.w = .96f; op.h = 2.10f; break; case "glass": op.w = 1.0f; op.h = 2.15f; break; case "wood2": case "steel2": case "glass2": op.w = 1.72f; op.h = 2.15f; op.dbl = 1; break; case "auto": op.w = 2.4f; op.h = 2.3f; break; case "none": op.w = r.kind == "burger" ? 9.6f : 5.6f; op.h = 2.5f; break; case "shutter": op.w = 8.0f; op.h = 2.5f; break; }
                        r.doors.Add(op);
                    }
                }
                o.Add(r);
            }
            return o;
        }
    }
}
