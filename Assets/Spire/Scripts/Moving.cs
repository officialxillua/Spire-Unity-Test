// Whose heroes these are, and how heroes come over from the browser game.
// The launcher starts the game with -account <id>; everything a hero owns is then kept under that name. Without it the game keeps one set, as it always did.
// A browser hero travels as text: "SPIRE1." and the packed save ("Move my heroes" in the browser game). It is read with care: whoever made the text, nothing but numbers within their bounds and known names gets in.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace SpireTest
{
    public static class Who
    {
        static string id; public static string Id { get { if (id == null) Read(); return id; } }
        /// goes in front of every key a hero is saved under
        public static string P { get { return (Id == "" ? "" : "a." + Id + ".") + Wield.Tail; } } // WEAPON
        static void Read() { id = ""; try { var a = Environment.GetCommandLineArgs(); for (int i = 0; i + 1 < a.Length; i++) if (a[i] == "-account" && Regex.IsMatch(a[i + 1], "^[a-z0-9]{8,40}$")) id = a[i + 1]; } catch (Exception) { } }
        public static void Test(string s) { id = s; }
        /// the account of the servers. Without one: what the launcher said
        public static bool Mine; /* another account comes in: nothing of the old heroes may be written now */ public static bool Between; public static void Cloud(string user) { if (user == "") { Mine = false; id = null; return; } Mine = true; id = "c" + Regex.Replace(user.ToLowerInvariant(), "[^a-z0-9]", ""); if (id.Length > 40) id = id.Substring(0, 40); }
        static string Folder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Spire", "accounts", Id); } }
        // the first account on this computer takes over the heroes that were played without one
        public static void Adopt()
        {
            using var old_ = Wield.Old(); if (Id == "" || PlayerPrefs.HasKey(P + "spire.unity.class") || !PlayerPrefs.HasKey("spire.unity.class") || PlayerPrefs.HasKey("spire.unity.claimed")) return; // WEAPON
            foreach (var c in DB.Classes) { string k = "spire.unity." + c.id + "."; foreach (var q in new[] { "level", "xp", "floor", "made", "fem", "last" }) if (PlayerPrefs.HasKey(k + q)) PlayerPrefs.SetInt(P + k + q, PlayerPrefs.GetInt(k + q)); foreach (var q in new[] { k + "own", k + "slots", k + "ways", k + "mastery" /* MASTERY */, k + "tree", k + "builds" /* TREE */, k + "bag", k + "quests", "spire.look." + c.id + "_f", "spire.look." + c.id + "_m", "spire.person." + c.id + "_f", "spire.person." + c.id + "_m" }) if (PlayerPrefs.HasKey(q)) PlayerPrefs.SetString(P + q, PlayerPrefs.GetString(q)); }
            if (PlayerPrefs.HasKey("spire.unity.home")) PlayerPrefs.SetString(P + "spire.unity.home", PlayerPrefs.GetString("spire.unity.home")); if (PlayerPrefs.HasKey("spire.unity.bank")) PlayerPrefs.SetString(P + "spire.unity.bank", PlayerPrefs.GetString("spire.unity.bank")); foreach (var q in new[] { "class", "female" }) PlayerPrefs.SetInt(P + "spire.unity." + q, PlayerPrefs.GetInt("spire.unity." + q, 0)); PlayerPrefs.SetString("spire.unity.claimed", Id); PlayerPrefs.Save();
        }
        /// a code the launcher has put down for this account is taken once
        public static string Waiting() { if (Id == "") return null; try { var f = Path.Combine(Folder, "heroes.txt"); if (!File.Exists(f) || new FileInfo(f).Length > 900000) return null; var s = File.ReadAllText(f); var o = Path.Combine(Folder, "heroes.taken.txt"); if (File.Exists(o)) File.Delete(o); File.Move(f, o); return s; } catch (Exception) { return null; } }
    }

    public static class Moving
    {
        // ---- the text ----
        public static Dictionary<string, object> Open(string text)
        {
            if (text == null || text.Length > 900000) return null; var m = Regex.Match(Regex.Replace(text, @"\s+", ""), "SPIRE1\\.([A-Za-z0-9_-]{20,600000})"); if (!m.Success) return null;
            try
            {
                var s = m.Groups[1].Value.Replace('-', '+').Replace('_', '/'); s += new string('=', (4 - s.Length % 4) % 4); var o = new MemoryStream(); using (var z = new DeflateStream(new MemoryStream(Convert.FromBase64String(s)), CompressionMode.Decompress)) { var b = new byte[8192]; int n; while ((n = z.Read(b, 0, b.Length)) > 0) { o.Write(b, 0, n); if (o.Length > 3000000) return null; } }
                return Js.Read(Encoding.UTF8.GetString(o.ToArray())) as Dictionary<string, object>;
            }
            catch (Exception) { return null; }
        }
        static object Get(object o, string k) { var d = o as Dictionary<string, object>; object v; return d != null && d.TryGetValue(k, out v) ? v : null; }
        static int Num(object o, int lo, int hi, int no = 0) { double v; if (o is double) v = (double)o; else if (o is bool) v = (bool)o ? 1 : 0; else return no; return double.IsNaN(v) ? no : (int)Math.Floor(Math.Max(lo, Math.Min(hi, v))); }
        static List<object> List(object o) { return o as List<object> ?? new List<object>(); } static object At(object o, int i) { var l = o as List<object>; return l != null && i < l.Count ? l[i] : null; }
        static string Word(object o, int most) { var b = new StringBuilder(); foreach (char c in o as string ?? "") if (b.Length < most && !char.IsControl(c) && c != '<' && c != '>' && c != '|') b.Append(c); return b.ToString().Trim(); }

        // ---- the heroes ----
        /// what is the matter with the text that was copied, in words that help
        public static string Why(string text)
        {
            string t = Regex.Replace(text ?? "", @"\s+", ""); if (t == "") return "Nothing is copied. In the browser game open Move my heroes, click into the code, press Ctrl+A and Ctrl+C, then paste it here";
            int at = t.IndexOf("SPIRE1.", StringComparison.Ordinal); return at < 0 ? "What you copied is no hero code: a code begins with SPIRE1. Click into the code in the browser game, press Ctrl+A and Ctrl+C" : "Only a part of the code was copied. Click into the code in the browser game, press Ctrl+A and Ctrl+C";
        }
        /// brings every hero who is stronger than the one of that class who is here. Says in one sentence how it went
        public static bool Take(string text, out string said) { return Take(Open(text), out said); }
        public static bool Take(Dictionary<string, object> d, out string said)
        {
            using var old_ = Wield.Old(); var L = List(Get(d, "s")); if (d == null || L.Count == 0) { said = "That is not a Spire code. Copy it again, all of it."; return false; } if (Num(Get(d, "r"), 0, 99) != 1) { said = "These heroes are from an earlier season."; return false; } // WEAPON
            MD.Load(); var best = new Dictionary<string, object>(); foreach (var s in L) { var c = Cls(Get(s, "c") as string); if (c == null) continue; object o; if (!best.TryGetValue(c, out o) || Weight(Get(s, "g")) > Weight(Get(o, "g"))) best[c] = s; }
            int n = 0, here = 0, twins = Mathf.Max(0, L.Count - best.Count); string top = null; double most = -1; foreach (var q in best) { var g = Get(q.Value, "g"); string k = Who.P + "spire.unity." + q.Key + "."; double mine = PlayerPrefs.GetInt(k + "level", 0) * 1e7 + PlayerPrefs.GetInt(k + "xp", 0); if (PlayerPrefs.HasKey(k + "level") && mine >= Weight(g)) { here++; continue; } Put(q.Key, q.Value, k); n++; if (Weight(g) > most) { most = Weight(g); top = q.Key; } }
            if (n > 0) { int i = Array.FindIndex(DB.Classes, c => c.id == top); if (i >= 0) { PlayerPrefs.SetInt(Who.P + "spire.unity.class", i); PlayerPrefs.SetInt(Who.P + "spire.unity.female", Num(Get(Get(best[top], "k"), "fem"), 0, 1)); } PlayerPrefs.Save(); Heroes.Touch(); }
            said = n == 0 ? "These heroes are here already." : (n == 1 ? "One hero has" : n + " heroes have") + " arrived." + (here > 0 ? " " + here + " here " + (here == 1 ? "was" : "were") + " stronger and stayed." : "") + (twins > 0 ? " Of two of one class the stronger came." : ""); return n > 0;
        }
        static string Cls(string c) { if (c == "pike") c = "dance"; if (c == "monk") c = "healer"; return Array.Exists(DB.Classes, q => q.id == c) ? c : null; }
        static double Weight(object g) { return Num(Get(g, "l"), 1, ZoneRules.Top, 1) * 1e7 + Num(Get(g, "x"), 0, 9999999); }
        static void Put(string id, object hero, string key)
        {
            var g = Get(hero, "g"); var look = Get(hero, "k"); var old = PlayerPrefs.GetString(key + "bag", ""); if (old != "") PlayerPrefs.SetString(key + "bag.before", old); int level = Num(Get(g, "l"), 1, ZoneRules.Top, 1); PlayerPrefs.SetInt(key + "level", level); PlayerPrefs.SetInt(key + "made", 1); PlayerPrefs.SetInt(key + "fem", Num(Get(look, "fem"), 0, 1)); PlayerPrefs.SetInt(key + "xp", level >= ZoneRules.Top ? 0 : Num(Get(g, "x"), 0, DB.XpFor(level) - 1));
            // the skills: what is learned with its three changes, and which key it sits on
            var t = Get(g, "t"); var own = new int[11]; for (int i = 0; i < 11; i++) own[i] = Num(At(Get(t, "u"), i), -1, 7, i < 3 ? 0 : -1); for (int i = 0; i < 3; i++) own[i] = Mathf.Max(0, own[i]); var slots = new int[10]; var seen = new HashSet<int>(); for (int i = 0; i < 10; i++) { int v = Num(At(Get(t, "e"), i), -1, 10, -1); slots[i] = v >= 0 && own[v] >= 0 && seen.Add(v) ? v : -1; }
            if (Array.TrueForAll(slots, v => v < 0)) for (int i = 0; i < 3; i++) slots[i] = i; PlayerPrefs.DeleteKey(key + "tree"); /* TREE: made anew from his skills */ PlayerPrefs.SetString(key + "own", string.Join(",", own)); PlayerPrefs.SetString(key + "slots", string.Join(",", slots));
            // the bag
            var b = new BagS { m = Num(Get(g, "m"), 0, 9999999, 40), z = Num(Get(g, "z"), 0, Gear.MoreBag.Length), lamp = Num(Get(g, "y"), 0, 1, 1), name = Word(Get(look, "name"), 18) }; var K = new List<string>(); var N = new List<int>(); var goods = Get(g, "b") as Dictionary<string, object>; if (goods != null) foreach (var i in MD.F.items) { object v; int n = goods.TryGetValue(i.k, out v) ? Num(v, 0, 9999) : 0; if (n > 0) { K.Add(i.k); N.Add(n); } } b.k = K.ToArray(); b.n = N.ToArray();
            var w = List(Get(g, "w")); if (w.Count == 0) b.w = Bag.Fresh(id).w; else for (int i = 0; i < 9; i++) { int c = Num(At(w, i), 0, 99999); b.w[i] = Good(id, c) && Gear.Place(c) == i ? c : 0; } b.e = Codes(id, Get(g, "e"), 64); b.c = Codes(id, Get(g, "c"), 400);
            var mh = new List<HorseS>(); foreach (var h in List(Get(g, "mh"))) if (mh.Count < 12 && h is List<object>) { int c = Num(At(h, 0), 0, 99); if (c < MD.F.horses.Length) mh.Add(new HorseS { coat = c, cloth = Num(At(h, 1), 0, MD.F.cloths.Length - 1), n = Word(At(h, 2), 14) }); } b.mh = mh.ToArray(); b.horse = Num(Get(g, "ms"), 0, Mathf.Max(0, mh.Count - 1));
            var pt = new List<PetS>(); foreach (var q in List(Get(g, "pt"))) { var k = Get(q, "k") as string; if (pt.Count < 12 && Array.Exists(MD.F.pets, x => x.k == k)) pt.Add(new PetS { k = k, n = Word(Get(q, "n"), 14), a = Num(Get(q, "a"), 0, 100), o = Num(Get(q, "o"), 0, 1) }); } b.pt = pt.ToArray();
            var f = Get(g, "f"); var fi = new List<FishS>(); foreach (var q in MD.F.fish) { int n = Num(Get(Get(f, "n"), q.k), 0, 1000000); if (n > 0) fi.Add(new FishS { k = q.k, n = n, cm = Num(Get(Get(f, "s"), q.k), 1, 2000, 1) }); } b.fi = fi.ToArray(); var po = new List<int> { 0 }; foreach (var v in List(Get(f, "po"))) { int n = Num(v, 0, MD.F.poles.Length - 1); if (!po.Contains(n)) po.Add(n); } b.poles = po.ToArray(); b.pole = Num(Get(f, "p"), 0, MD.F.poles.Length - 1); if (!po.Contains(b.pole)) b.pole = 0;
            var ls = Get(g, "k"); var lk = new List<string>(); var ln = new List<int>(); foreach (var q in MD.F.skills) { int n = Num(Get(ls, q.k), 0, 100000000); if (n > 0) { lk.Add(q.k); ln.Add(n); } } b.lk = lk.ToArray(); b.ln = ln.ToArray(); PlayerPrefs.SetString(key + "bag", JsonUtility.ToJson(b)); Commons.Out(id);
            // the looks: colours of skin, hair and eyes. Hair styles and faces are new here, so they start as the class has them
            bool fem = Num(Get(look, "fem"), 0, 1) == 1; var l = Looks.Fresh(id, fem); Tint(Get(look, "skin"), ref l.skin); Tint(Get(look, "hair"), ref l.hair); l.tip = l.hair; Tint(Get(look, "eye"), ref l.eye); Looks.Put(id, fem, l, true);
        }
        static void Tint(object o, ref Color c) { var s = o as string; Color q; if (s != null && Regex.IsMatch(s, "^#[0-9a-fA-F]{6}$") && ColorUtility.TryParseHtmlString(s, out q)) c = q; }
        static int[] Codes(string id, object o, int most) { var r = new List<int>(); foreach (var v in List(o)) { int c = Num(v, 0, 99999); if (r.Count < most && Good(id, c)) r.Add(c); } return r.ToArray(); }
        // only pieces this version knows
        static bool Good(string id, int c) { if (c < 8192 || c >= 10 * 8192 || Gear.Dye(c) > 10 && Gear.Dye(c) < 15) return false; int s = Gear.Place(c), n = Gear.Kind(c); if (!(s == 6 ? n > 0 && n < 6 : s > 6 ? n > 0 && n < 8 || s == 7 && n > 31 && n < 60 : n < 13 || n > 19 && n < 40) && Gear.Hidden(c) < 0) return false; try { Gear.Rank(id, c); return !string.IsNullOrEmpty(Gear.Name(id, c)); } catch (Exception) { return false; } }
    }
}
