using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 검사용: 방을 저장 없이 만들어 물건마다 망가진 삼각형이 있는지 본다
namespace HanulBuild
{
    public static partial class Uni
    {
        public static string F_Chk(string ids)
        {
            var o = new List<string>(); Mats(); foreach (var id in ids.Split(','))
            {
                var r = R(id); marks.Clear(); lights.Clear(); k = new K2 { R = new System.Random(r.Seed) }; K2.Lib.Clear(); cur = r; Find("Kind_" + r.kind).Invoke(null, new object[] { r }); long tot = k.BufTris() + k.insts.Sum(i => (long)K2.Lib[i.key].tris); o.Add($"{id}: 삼각형 {tot} (직접 {k.BufTris()}) 물건 {k.insts.Count} 종류 {K2.Lib.Count}"); var by = k.insts.GroupBy(i => i.key).ToDictionary(g => g.Key, g => g.Count());
                foreach (var pm in K2.Lib.Values.OrderByDescending(q => (by.TryGetValue(q.key, out int c) ? c : 0) * q.tris).Take(400))
                {
                    var v = pm.mesh.vertices; int nan = v.Count(q => float.IsNaN(q.x + q.y + q.z)), deg = 0; var bad = new List<string>(); var n = pm.mesh.normals; int nn = n.Count(q => float.IsNaN(q.x + q.y + q.z)); for (int s = 0; s < pm.mesh.subMeshCount; s++) { var t = pm.mesh.GetTriangles(s); int d = 0; for (int i = 0; i < t.Length; i += 3) if (Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).magnitude < 1e-10f) d++; deg += d; if (d * 3 == t.Length) bad.Add(pm.mats[s].name + ":" + d); }
                    int cnt = by.TryGetValue(pm.key, out int cc) ? cc : 0; if (nan + nn > 0 || bad.Count > 0 || cnt * pm.tris > 700) o.Add($"{pm.key} x{cnt} t{pm.tris} sub{pm.mesh.subMeshCount}{(nan + nn > 0 ? " NaN" + nan + "/" + nn : "")}{(deg > 0 ? " deg" + deg : "")}{(bad.Count > 0 ? " EMPTY " + string.Join(",", bad) : "")}");
                }
            }
            K2.Lib.Clear(); return string.Join("\n", o);
        }
    }
}
