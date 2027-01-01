// The characters somebody has made: one for each class for now. Everything a hero has lies under the keys it always had (Who.P + "spire.unity." + class + "."), so old saves, hero codes and the server go on as before.
// A class somebody only looked at is no hero, and nothing is written for it.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class Made { public string cls = "", name = ""; public int i, level = 1, xp, marks, last; public bool fem; }

    public static class Heroes
    {
        public const int Short = 3, Long = 18;
        // for pictures and tests: these heroes instead of the saved ones. Never saved
        public static List<Made> Bench;
        // dev mode has put on a class without a hero: it may go everywhere, but nothing of it is kept
        public static bool Free;
        static List<Made> all; static string whose; static readonly List<Made> none = new List<Made>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { Bench = null; Free = false; all = null; }

        static string K(string cls, string k) { return Who.P + "spire.unity." + cls + "." + k; }
        /// the saved heroes may have changed: read them anew
        public static void Touch() { all = null; }
        /// all heroes, the one played last first
        public static List<Made> List
        {
            get
            {
                if (In.Robot) return Bench ?? none; if (all != null && whose == Who.P) return all; whose = Who.P; all = new List<Made>();
                if (Wield.On) { var one = Wield.Person(); if (one != null) all.Add(one); return all; } for (int i = 0; i < DB.Classes.Length; i++) { var h = Read(i); if (h != null) all.Add(h); } all.Sort((a, b) => a.last != b.last ? b.last - a.last : b.level != a.level ? b.level - a.level : a.i - b.i); return all; // WEAPON
            }
        }
        static Made Read(int i)
        {
            string c = DB.Classes[i].id; if (!PlayerPrefs.HasKey(K(c, "level"))) return null; BagS b = null; var s = PlayerPrefs.GetString(K(c, "bag"), ""); if (s != "") try { b = JsonUtility.FromJson<BagS>(s); if (b != null) Jewel.Together(b); } catch (Exception) { }
            var h = new Made { cls = c, i = i, level = Mathf.Clamp(PlayerPrefs.GetInt(K(c, "level"), 1), 1, ZoneRules.Top), xp = PlayerPrefs.GetInt(K(c, "xp"), 0), last = PlayerPrefs.GetInt(K(c, "last"), 0), marks = b == null ? 40 : b.m, name = b == null ? "" : b.name ?? "" };
            // from before there was a selector: a class counts only when something was done with it
            if (PlayerPrefs.GetInt(K(c, "made"), 0) != 1 && h.level <= 1 && h.xp <= 0 && PlayerPrefs.GetInt(K(c, "floor"), 1) <= 1 && !Used(c, b)) return null;
            bool now = PlayerPrefs.GetInt(Who.P + "spire.unity.class", -1) == i; h.fem = PlayerPrefs.HasKey(K(c, "fem")) ? PlayerPrefs.GetInt(K(c, "fem")) == 1 : now ? PlayerPrefs.GetInt(Who.P + "spire.unity.female", 0) == 1 : i % 2 == 1; if (h.last == 0 && now) h.last = 1; if (h.name.Trim() == "") h.name = DB.Classes[i].name; return h;
        }
        static bool Any_(Array a) { return a != null && a.Length > 0; }
        static bool Used(string c, BagS b)
        {
            if (b == null) return false; var f = Bag.Fresh(c); if (!string.IsNullOrEmpty(b.name) || b.m != f.m || b.z != 0 || b.home >= 0 || Any_(b.e) || Any_(b.c) || Any_(b.mh) || Any_(b.pt) || Any_(b.fi) || Any_(b.lk) || Any_(b.hs) || Any_(b.own) || Any_(b.furn)) return true;
            if (b.w != null && b.w.Length == f.w.Length) for (int i = 0; i < f.w.Length; i++) if (b.w[i] != f.w[i]) return true; if (b.k == null || b.k.Length != f.k.Length) return true; for (int i = 0; i < f.k.Length; i++) if (b.k[i] != f.k[i] || b.n == null || b.n.Length <= i || b.n[i] != f.n[i]) return true; return false;
        }
        /// is there a hero of this class? A test with a robot may be any of them
        public static bool Has(string cls) { if (In.Robot && Bench == null) return true; return Wield.On ? Wield.Has(cls) : Of(cls) != null; } // WEAPON
        public static Made Of(string cls) { foreach (var h in List) if (h.cls == cls) return h; return null; }
        public static bool Any { get { return In.Robot && Bench == null || List.Count > 0; } }
        public static Made Last { get { return List.Count > 0 ? List[0] : null; } }
        /// a man or a woman: for the pictures of heroes who do not stand here
        public static bool Fem(int i) { if (Wield.On && Last != null) return Last.fem; var h = Of(DB.Classes[i].id); return h != null ? h.fem : i % 2 == 1; } // WEAPON

        // the same letters the hero codes allow
        public static string Clean(string s) { var b = new System.Text.StringBuilder(); foreach (char c in s ?? "") if (b.Length < Long && !char.IsControl(c) && c != '<' && c != '>' && c != '|') b.Append(c); return b.ToString().Trim(); }
        /// null when the name is good, otherwise what is wrong with it
        public static string Wrong(string s) { s = Clean(s); if (s.Length < Short) return "A name has " + Short + " to " + Long + " letters"; int n = 0; foreach (char c in s) if (char.IsLetter(c)) n++; if (n < 2) return "A name needs a few letters"; foreach (var h in List) if (string.Equals(h.name, s, StringComparison.OrdinalIgnoreCase)) return "You have a hero of this name already"; return null; }

        static int Now_ { get { int t = (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 60); foreach (var h in List) if (h.last >= t) t = h.last + 1; return t; } }
        /// a new hero. false: there is one of this class, or the name is not good
        public static bool Make(string cls, string name, bool fem)
        {
            int i = Array.FindIndex(DB.Classes, c => c.id == cls); if (i < 0 || Of(cls) != null || Wield.On && Last != null || Wrong(name) != null) return false; name = Clean(name); // WEAPON
            if (In.Robot) { if (Bench != null) Bench.Insert(0, new Made { cls = cls, i = i, name = name, fem = fem, marks = 40 }); return true; }
            if (Wield.On) { foreach (var q in WieldCore.Ids) Strip(q, false); Strip(Wield.Man, false); PlayerPrefs.SetInt(K(Wield.Man, "made"), 1); PlayerPrefs.SetInt(K(Wield.Man, "fem"), fem ? 1 : 0); } else Strip(cls, false); var b = Bag.Fresh(cls); b.name = name; PlayerPrefs.SetString(K(Wield.One(cls), "bag"), JsonUtility.ToJson(b)); PlayerPrefs.SetInt(K(cls, "level"), 1); foreach (var k in new[] { "tree", "builds" }) PlayerPrefs.SetString(K(cls, k), ""); /* TREE: a new one, also for the other computers */ PlayerPrefs.SetInt(K(cls, "xp"), 0); PlayerPrefs.SetInt(K(cls, "made"), 1); PlayerPrefs.SetInt(K(cls, "fem"), fem ? 1 : 0); PlayerPrefs.SetInt(K(cls, "last"), Now_); // WEAPON
            PlayerPrefs.SetInt(Who.P + "spire.unity.class", i); PlayerPrefs.SetInt(Who.P + "spire.unity.female", fem ? 1 : 0); PlayerPrefs.Save(); Touch(); return true;
        }
        /// this one is played now
        public static void Enter(string cls) { if (In.Robot || Of(cls) == null) return; PlayerPrefs.SetInt(K(cls, "made"), 1); PlayerPrefs.SetInt(K(cls, "last"), Now_); PlayerPrefs.Save(); Touch(); }
        /// gone for good. Whoever stands on the stage as this hero must be made anew afterwards
        public static void Delete(string cls)
        {
            if (In.Robot) { if (Bench != null) Bench.RemoveAll(h => h.cls == cls); return; } if (Wield.On) { foreach (var q in WieldCore.Ids) Strip(q, true); Strip(Wield.Man, true); } else Strip(cls, true); PlayerPrefs.Save(); Touch(); if (Bag.Class == cls) { Bag.Forget(); Quests.Forget(); } // WEAPON
        }
        static void Strip(string cls, bool looks) { Crafts.Forget(); foreach (var k in new[] { "level", "xp", "floor", "made", "fem", "last", "own", "slots", "ways", "mastery" /* MASTERY */, "tree", "tree.before", "builds" /* TREE */, "bag", "bag.before", "quests", "craft", "rest", "fog", "maps", "reach", "spot", "body" }) PlayerPrefs.DeleteKey(K(cls, k)); MapView.ForgetFog(); if (looks) { foreach (var q in new[] { "_f", "_m" }) PlayerPrefs.DeleteKey(Who.P + "spire.look." + cls + q); PeopleStage.Forget(cls); Looks.Forget(cls); } }
        /// nobody goes into the world without a hero
        public static bool Barred { get { return !In.Robot && !Free && !Menus.Showing && Game.I != null && Of(DB.Classes[Game.I.classI].id) == null; } }
    }
}
