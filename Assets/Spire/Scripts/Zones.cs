// What the game asks about levels (the numbers are in ZoneRules.cs): makes the enemies of Floor One as strong as the place they live in, lets armour and weapons fall, and says where one is.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Zones
    {
        static readonly Dictionary<string, WildK> made = new Dictionary<string, WildK>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Again() { made.Clear(); was = null; asked = false; }
        /// the same one, at another level
        public static WildK Fit(WildK k, int level)
        {
            if (k == null || level == k.lv && k.pw > 0) return k; WildK o; string key = k.n + "|" + k.lv + "|" + level; if (made.TryGetValue(key, out o)) return o; o = k.Copy(); float f = ZoneRules.Force(k.lv, level), m = ZoneRules.Purse(k.lv, level);
            o.lv = level; o.pw = (k.pw > 0 ? k.pw : 1) * f; o.was = k.was > 0 ? k.was : k.hp; o.hp = Mathf.Max(8, Mathf.RoundToInt(k.hp * f)); o.po = k.po * f; o.xp = Mathf.Max(2, Mathf.RoundToInt(k.xp * ZoneRules.Learned(k.lv, level))); o.m0 = Mathf.RoundToInt(k.m0 * m); o.m1 = Mathf.RoundToInt(k.m1 * m); made[key] = o; return o;
        }
        /// the levels of the camps come from the one list of them (Resources/SpireCamps/zones.txt)
        static bool asked; static void Ask() { if (asked) return; asked = true; foreach (var q in ZoneRules.One) { var z = CampZones.Get(q.id); if (z == null || z.foes.Count == 0) continue; q.name = z.name; q.x = z.x; q.z = z.z; q.lo = z.lo; q.hi = z.hi; } }
        /// for whoever lives out on the land
        public static WildK Land(WildK k, Vector3 at) { if (k == null) return null; Ask(); int l = ZoneRules.Land(at.x, at.z); if (k.m == "q13") l = Mathf.Min(ZoneRules.FloorTop, l + 3); /* Grandfather Moss */ else if (k.po > 0) l++; return Fit(k, Mathf.Min(l, ZoneRules.FloorTop)); }
        /// how hard a blow of his is for this hero
        public static float Blow(WildK k) { return Wild.Gap(k.lv) * (k.pw > 0 ? k.pw : 1); }

        // ---- what falls ----
        public static void Drop(WildK k, bool chief, Vector3 at)
        {
            bool folk = k.Gob || k.m == "camp" || k.m == "ogre"; if (!folk && (k.was > 0 ? k.was : k.hp) < 300) return; double t = chief || k.m == "q13" || k.m == "ogre" ? ZoneRules.Chief : (folk ? 1 : ZoneRules.Animal) * (k.po > 0 ? ZoneRules.Strong : 1);
            int r = ZoneRules.Fall(k.lv, t, UnityEngine.Random.value); if (r < 0) return; int c = Piece(r); if (c != 0) Loot.One(at, c);
        }
        static readonly int[][] Kinds = { new[] { 22, 23 }, new[] { 24, 25, 26, 29 }, new[] { 27, 28, 30 }, new[] { 32, 33, 34, 35 }, new[] { 31, 36, 37, 38, 39 } };
        /// a piece of this colour: armour for anybody, or a weapon for the hands of this hero
        public static int Piece(int rare)
        {
            string id = Bag.Class; if (UnityEngine.Random.value < .3f) { int w = rare == 0 ? Gear.Code(7, UnityEngine.Random.Range(1, 3)) : rare == 1 ? Gear.Code(7, UnityEngine.Random.Range(3, 6)) : rare == 2 ? Gear.Code(7, UnityEngine.Random.Range(6, 8)) : rare == 4 ? Gear.Spire(id, 2) : 0; if (w != 0 && Gear.Rarity(id, w) == rare && Gear.Fits(id, w)) return w; }
            var q = Kinds[Mathf.Clamp(rare, 0, 4)]; return Gear.Code(UnityEngine.Random.Range(0, 6), q[UnityEngine.Random.Range(0, q.Length)]);
        }

        // ---- where one is ----
        static ZoneRules.Zone was; static float look;
        public static void Tick(float dt, Vector3 me) { if ((look -= dt) > 0) return; look = .5f; Ask(); var q = ZoneRules.At(me.x, me.z); if (q != null && q != was) Hud.Note(q.name + ", level " + q.lo + " to " + q.hi, 3); if (q != null || was != null && (new Vector2(me.x - was.x, me.z - was.z)).magnitude > was.r + 40) was = q; }
        /// gold: far above you, soft: far below
        public static Color Tint(int lv) { int d = lv - Fight.P.level; return d > 4 ? new Color(1, .42f, .36f) : d > 1 ? new Color(1, .80f, .42f) : d < -4 ? new Color(.68f, .70f, .74f) : new Color(.97f, .95f, .88f); }
    }
}
