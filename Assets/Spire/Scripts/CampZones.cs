// The monster zones of Floor One: reads Resources/SpireCamps/zones.txt, the one list to change when the floor is scaled (levels, health, xp, coins, damage, loot), gives the numbers to the enemies of the camps and shows every zone with its levels on the map.
//   CampZones.All   the seven zones: id, name, place, reach, lowest and highest level, their enemies. For whoever scales, drops gear or writes quests.
//   CampZones.Near  the zone at a place, or null
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public class ZoneFoe { public string zone, id, name, rank, loot; public int lv, hp, xp, m0, m1, back; public float[] dmg; }
    public class MonsterZone { public string id, name; public float x, z, reach; public int lo = 999, hi, count; public readonly List<ZoneFoe> foes = new List<ZoneFoe>(); public string Levels { get { return lo >= hi ? "Level " + hi : "Level " + lo + " to " + hi; } } }

    public static class CampZones
    {
        static List<MonsterZone> all;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Anew() { all = null; }
        public static List<MonsterZone> All
        {
            get
            {
                if (all != null) return all; all = new List<MonsterZone>(); var t = Resources.Load<TextAsset>("SpireCamps/zones"); if (!t) { Debug.LogWarning("Spire: SpireCamps/zones is missing, the camps keep the numbers of CampFoes.cs"); return all; }
                int line = 0; foreach (var l in t.text.Split('\n'))
                {
                    line++; if (l.Trim().Length == 0 || l[0] == '#') continue; var w = l.Split('|'); for (int i = 0; i < w.Length; i++) w[i] = w[i].Trim();
                    try
                    {
                        if (w[0] == "zone") all.Add(new MonsterZone { id = w[1], name = w[2], x = F(w[3]), z = F(w[4]), reach = F(w[5]), count = (int)F(w[6]) });
                        else if (w[0] == "enemy") { var q = all.Find(a => a.id == w[1]); var d = w[10].Split(','); var f = new ZoneFoe { zone = w[1], id = w[2], name = w[3], rank = w[4], lv = (int)F(w[5]), hp = (int)F(w[6]), xp = (int)F(w[7]), m0 = (int)F(w[8]), m1 = (int)F(w[9]), dmg = Array.ConvertAll(d, F), back = (int)F(w[11]), loot = w[12] }; q.foes.Add(f); q.lo = Mathf.Min(q.lo, f.lv); q.hi = Mathf.Max(q.hi, f.lv); }
                    }
                    catch (Exception e) { Debug.LogWarning("Spire: line " + line + " of SpireCamps/zones.txt cannot be read (" + e.Message + "): " + l); }
                }
                return all;
            }
        }
        static float F(string s) { return float.Parse(s.Trim(), CultureInfo.InvariantCulture); }
        public static MonsterZone Get(string id) { return All.Find(z => z.id == id); }
        public static MonsterZone Near(float x, float z) { return All.Find(q => (q.x - x) * (q.x - x) + (q.z - z) * (q.z - z) < q.reach * q.reach); }
        public static string Words(string id, string text) { var z = Get(id); return z == null || z.foes.Count == 0 ? text : z.Levels + ". " + text; }
        /// the numbers of the list go to the enemies
        public static void Scale(Dictionary<string, CampKind> kinds)
        {
            foreach (var z in All) foreach (var f in z.foes)
            {
                CampKind K; if (!kinds.TryGetValue(f.id, out K)) { Debug.LogWarning("Spire: SpireCamps/zones.txt names an enemy nobody knows: " + f.id); continue; }
                var k = K.k; k.n = f.name; k.lv = f.lv; k.hp = f.hp; k.xp = f.xp; k.m0 = f.m0; k.m1 = f.m1; k.res = f.back; k.ld = f.loot.Split(','); for (int i = 0; i < K.blows.Length && i < f.dmg.Length; i++) K.blows[i].dmg = f.dmg[i];
            }
        }
    }

    // ---- on the map ----
    public static partial class MapView
    {
        static readonly Color CampRed = new Color(.66f, .16f, .12f);
        static void CampsDraw(Vector2 o, float w, float h, float u)
        {
            if (!Camps.On) return; foreach (var z in CampZones.All)
            {
                if (!Known(new Vector2(z.x, z.z))) continue; var s = Sheet(z.x, z.z); var q = o + new Vector2(s.x * w, s.y * h); if (q.x < -200 || q.y < -100 || q.x > Screen.width + 200 || q.y > Screen.height + 100) continue;
                float r = 15 * u; Disc(q + new Vector2(0, 2 * u), r * 1.18f, new Color(.2f, .1f, .03f, .4f)); Disc(q, r * 1.14f, Ink_); Disc(q, r, CampRed); float a = Mx.A; Mx.A = 1; Mx.Sign("swords", q.x - r * .66f, q.y - r * .66f, r * 1.32f, Pale); Mx.A = a;
                Words(q + new Vector2(0, 28 * u), z.name, Mathf.RoundToInt(17 * u), new Color(.25f, .13f, .06f), head, .9f); Words(q + new Vector2(0, 47 * u), z.Levels, Mathf.RoundToInt(15 * u), CampRed, body, .9f);
            }
        }
    }
}
