// Old saves and the one hero (Wield.cs). The old keys are only read. Everything is made anew in a room of its own, and the last word written is "done": whoever is cut off in the middle begins again from the untouched old heroes.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace SpireTest
{
    public static class WieldSave
    {
        static readonly string[] Ints = { "level", "xp", "floor", "made", "fem", "last", "maps", "reach", "pvp", "combat" }, Texts = { "own", "slots", "ways", "mastery" /* MASTERY */, "tree", "tree.before", "builds" /* TREE */, "bag", "bag.before", "quests", "craft", "rest", "fog", "bar" };
        /// not of a hero, but of the account
        static readonly string[] Common = { "spire.unity.home", "spire.unity.home.before", "spire.unity.home.lost", "spire.unity.bank", "spire.unity.bank.last", "spire.unity.parts", "spire.unity.race.pay", "spire.warlock.pet" };
        public static readonly string[] Shared = { "spire.unity.friends", "spire.price.day" };
        /// put together when there was no hero yet (a new computer, the server did not answer). Should old ones come in later, it is done again, as long as no new one was made
        const int Nobody = 2;
        static string Un(string who) { return "spire.unity." + who + "."; }

        /// before the heroes are read: are the old ones together? Called by Game, at the start and when another account came in
        public static void Ready()
        {
            if (!Wield.Switch || In.Robot || Who.Between || (PlayerPrefs.GetInt(Who.P + Wield.Done, 0) == 1 || PlayerPrefs.GetInt(Who.P + Wield.Done, 0) == Nobody && PlayerPrefs.GetInt(Who.P + Un(Wield.Man) + "made", 0) == 1)) return;
            try { Make(); } catch (Exception e) { Debug.LogException(e); Wield.Failed = true; /* until the next start: with the old heroes */ Menus.Say("The one hero could not be made. Your heroes are as they were"); } finally { Wield.Making = false; Wield.As = null; Wield.Forget(); }
        }
        /// made anew from the heroes of now, at the next Ready. What the one hero was is kept under ".before"
        public static void Anew()
        {
            var was = new StringBuilder(); foreach (var k in Keys()) if (PlayerPrefs.HasKey(Who.P + k)) was.Append(k).Append('\t').Append(IsInt(k) ? PlayerPrefs.GetInt(Who.P + k).ToString(CultureInfo.InvariantCulture) : PlayerPrefs.GetString(Who.P + k)).Append('\n');
            PlayerPrefs.SetString(Who.P + "spire.unity.arms.before", was.ToString()); PlayerPrefs.DeleteKey(Who.P + Wield.Done); PlayerPrefs.Save();
        }

        static void Make()
        {
            string to = Who.P, from; using (Wield.Old()) from = Who.P; if (to == from) throw new Exception("no room of its own"); Wield.Making = true; Wield.Forget();
            // whatever an earlier try left behind
            foreach (var w in Whos()) { foreach (var k in Ints) PlayerPrefs.DeleteKey(to + Un(w) + k); foreach (var k in Texts) PlayerPrefs.DeleteKey(to + Un(w) + k); foreach (var k in Faces(w)) PlayerPrefs.DeleteKey(to + k); } foreach (var k in Common) PlayerPrefs.DeleteKey(to + k);
            foreach (var c in WieldCore.Ids) { foreach (var k in Ints) Num(from, to, Un(c) + k); foreach (var k in Texts) Text(from, to, Un(c) + k); foreach (var k in Faces(c)) Text(from, to, k); } foreach (var k in Common) Text(from, to, k); foreach (var k in Shared) Text(from, to, k); Num(from, to, "spire.unity.class"); Num(from, to, "spire.unity.female");

            // every hero comes on the stage once, in the copy: the game itself brings houses, animals, old chests and half written changes of the bank in order (Commons.Join, Bank.Join)
            Heroes.Touch(); var all = new List<Made>(Heroes.List); foreach (var h in all) { Bag.Forget(); Quests.Forget(); Wield.As = h.cls; var b = Bag.Me; if (b == null) throw new Exception("no bag of " + h.cls); Bag.Save(); } Wield.As = null; Bag.Forget(); Quests.Forget();
            MD.Load(); var L = new List<WieldOld>(); foreach (var h in all)
            {
                string k = to + Un(h.cls); var o = new WieldOld { cls = h.cls, b = Bag.Other(h.cls), craft = Json<CraftS>(k + "craft"), quests = Json<QuestS>(k + "quests"), floor = PlayerPrefs.GetInt(k + "floor", 1), maps = PlayerPrefs.GetInt(k + "maps", 0), reach = PlayerPrefs.GetInt(k + "reach", 1), pvp = PlayerPrefs.GetInt(k + "pvp", 0) == 1, pool = Rested.Read(PlayerPrefs.GetString(k + "rest", "")).pool };
                try { var f = PlayerPrefs.GetString(k + "fog", ""); if (f != "") o.fog = Convert.FromBase64String(f); } catch (FormatException) { } L.Add(o);
            }
            var bank = Json<BankS>(to + "spire.unity.bank") ?? new BankS(); bank.k = bank.k ?? new string[0]; bank.n = bank.n ?? new int[0]; bank.e = bank.e ?? new int[0]; bank.o = bank.o ?? new string[0];
            var R = WieldCore.Merge(L, bank, Gear.MoreBag, Array.ConvertAll(MD.F.poles, p => p.b), Crafts.Pile);
            PlayerPrefs.SetString(to + "spire.unity.bank", JsonUtility.ToJson(bank)); PlayerPrefs.DeleteKey(to + "spire.unity.bank.last");

            if (L.Count > 0)
            {
                string one = to + Un(Wield.Man); var ma = new List<string>(); foreach (var q in L) if (q.b != null && q.b.ma != null) ma.AddRange(q.b.ma); R.man.ma = ma.ToArray(); /* how well each one mastered his abilities (Mastery.cs): their names are not shared */ int[] w, e, c; Jewel.Apart(R.man, out w, out e, out c); Refine.Apart(R.man, w, e, c); PlayerPrefs.SetString(one + "bag", JsonUtility.ToJson(R.man)); if (R.craft != null) PlayerPrefs.SetString(one + "craft", JsonUtility.ToJson(R.craft)); if (R.quests != null) PlayerPrefs.SetString(one + "quests", JsonUtility.ToJson(R.quests));
                PlayerPrefs.SetInt(one + "made", 1); PlayerPrefs.SetInt(one + "fem", all[0].fem ? 1 : 0); PlayerPrefs.SetInt(one + "floor", R.floor); PlayerPrefs.SetInt(one + "maps", R.maps); PlayerPrefs.SetInt(one + "reach", R.reach); PlayerPrefs.SetInt(one + "pvp", R.pvp ? 1 : 0);
                if (R.fog != null) PlayerPrefs.SetString(one + "fog", Convert.ToBase64String(R.fog)); PlayerPrefs.SetString(one + "rest", Rested.Write(new Rested.State { pool = R.pool }));
                // one face: that of the hero played last. From before the looks belonged to an account it may lie without one
                foreach (var g in new[] { "_f", "_m" }) foreach (var k in new[] { "spire.look.", "spire.person." }) { string s = PlayerPrefs.GetString(to + k + all[0].cls + g, ""); if (s == "" && k == "spire.person.") s = PlayerPrefs.GetString(k + all[0].cls + g, ""); if (s != "") PlayerPrefs.SetString(to + k + Wield.Man + g, s); }
                PlayerPrefs.SetInt(to + "spire.unity.class", all[0].i); PlayerPrefs.SetInt(to + "spire.unity.female", all[0].fem ? 1 : 0);
                // his things are in the common houses already: nothing of them is brought in a second time
                var home = Json<Commons.CommonS>(to + "spire.unity.home"); if (home != null) { home.who = new[] { Wield.Man }; if (Array.IndexOf(home.ever ?? new string[0], Wield.Man) < 0) home.ever = Bag.Add(home.ever ?? new string[0], Wield.Man); PlayerPrefs.SetString(to + "spire.unity.home", JsonUtility.ToJson(home)); }
                // the bags of old are in his now; the keys under them stay level and skills of the weapons
                foreach (var h in all) foreach (var k in new[] { "bag", "bag.before", "craft", "rest", "fog" }) PlayerPrefs.DeleteKey(to + Un(h.cls) + k);
                if (L.Count > 1) Menus.Say(L.Count + " heroes are one now: " + all[0].name);
            }
            PlayerPrefs.Save(); PlayerPrefs.SetInt(to + Wield.Done, L.Count > 0 ? 1 : Nobody); PlayerPrefs.Save();
        }
        static T Json<T>(string k) where T : class { var s = PlayerPrefs.GetString(k, ""); if (s == "") return null; try { return JsonUtility.FromJson<T>(s); } catch (Exception) { return null; } }
        static void Num(string from, string to, string k) { if (PlayerPrefs.HasKey(from + k)) PlayerPrefs.SetInt(to + k, PlayerPrefs.GetInt(from + k)); } static void Text(string from, string to, string k) { if (PlayerPrefs.HasKey(from + k)) PlayerPrefs.SetString(to + k, PlayerPrefs.GetString(from + k)); }
        static IEnumerable<string> Whos() { foreach (var c in WieldCore.Ids) yield return c; yield return Wield.Man; }
        static IEnumerable<string> Faces(string who) { foreach (var g in new[] { "_f", "_m" }) { yield return "spire.look." + who + g; yield return "spire.person." + who + g; } }

        // ---- every name the one hero has, for the online save ----
        static List<string> keys; static readonly HashSet<string> ints = new HashSet<string>(); static bool IsInt(string k) { return ints.Contains(k); }
        static List<string> Keys()
        {
            if (keys != null) return keys; var o = new List<string>(); foreach (var w in Whos()) { foreach (var k in Ints) { o.Add(Un(w) + k); ints.Add(Un(w) + k); } foreach (var k in Texts) o.Add(Un(w) + k); }
            o.AddRange(Faces(Wield.Man)); o.AddRange(Common); foreach (var k in new[] { "spire.unity.class", "spire.unity.female", Wield.Done }) { o.Add(k); ints.Add(k); } return keys = o;
        }
        public static string Pack()
        {
            var i = new StringBuilder(); var s = new StringBuilder(); foreach (var k in Keys()) { if (!PlayerPrefs.HasKey(Who.P + k)) continue; if (IsInt(k)) i.Append(i.Length > 0 ? "," : "").Append(Js.Q(k)).Append(':').Append(PlayerPrefs.GetInt(Who.P + k).ToString(CultureInfo.InvariantCulture)); else s.Append(s.Length > 0 ? "," : "").Append(Js.Q(k)).Append(':').Append(Js.Q(PlayerPrefs.GetString(Who.P + k))); } return "\"i\":{" + i + "},\"s\":{" + s + "}";
        }
        /// false: that is no save of the one hero, and nothing was touched
        public static bool Unpack(object r)
        {
            var i = Js.Get(r, "i") as Dictionary<string, object>; var s = Js.Get(r, "s") as Dictionary<string, object>; if (i == null || s == null || !i.ContainsKey(Wield.Done)) return false; var mastered = Grades.Hold(); /* MASTERY */ var trees = TreeSave.Hold(); /* TREE */ foreach (var k in Keys())
            {
                object v; if (IsInt(k)) { if (i.TryGetValue(k, out v) && v is double) PlayerPrefs.SetInt(Who.P + k, (int)Math.Max(0, Math.Min(99999999, (double)v))); else PlayerPrefs.DeleteKey(Who.P + k); }
                else if (s.TryGetValue(k, out v) && v is string && ((string)v).Length < 400000) PlayerPrefs.SetString(Who.P + k, (string)v); else PlayerPrefs.DeleteKey(Who.P + k);
            }
            Grades.Back(mastered); /* MASTERY */ TreeSave.Back(trees); /* TREE */ PlayerPrefs.Save(); return true;
        }
    }

    /// The one hero in the account: a row of its own beside the old one ("unity-arms"; the old one is "unity" and stays as it is). Only with the switch on. Nothing goes up before it was seen what lies there
    public class WieldCloud : MonoBehaviour
    {
        const string Row = "unity-arms" /* the server takes no dot in a name */, Stamp = "spire.unity.arms.t"; Task<object> asked; Task keeping; string of = "", body = "", going = ""; bool known; float next; static bool said; /// what goes up lies there already
        public static bool Saved { get; private set; } /// the first question is answered, or nobody answers
        public static bool Answered { get; private set; }
        static void Trouble(Exception e) { Saved = false; if (said || e == null) return; said = true; Debug.LogWarning("Spire: the online save was refused. " + e.GetBaseException().Message); }
        void Update()
        {
            if (!Wield.On || !Cloud.On || Who.Between || Game.I == null || Game.Building) return; if (of != Who.P) { of = Who.P; known = Saved = Answered = false; asked = null; keeping = null; body = ""; next = 0; }
            if (asked != null) { if (!asked.IsCompleted) return; var a = asked; asked = null; Answered = true; if (a.IsFaulted || a.IsCanceled) { Trouble(a.Exception); next = Time.unscaledTime + 60; return; } Came(a.Result); return; }
            if (keeping != null) { if (!keeping.IsCompleted) return; bool bad = keeping.IsFaulted || keeping.IsCanceled; var e = keeping.Exception; keeping = null; if (bad) { Trouble(e); next = Time.unscaledTime + 60; } else { body = going; Saved = true; } return; }
            if (Time.unscaledTime < next) return; if (!known) { asked = Cloud.U.Load(Cloud.Row(Row)); return; } next = Time.unscaledTime + 30; var s = Words(); if (s != null) keeping = Cloud.U.Keep(Cloud.Row(Row), s);
        }
        // what goes up, or null when that lies there already
        string Words() { string s = WieldSave.Pack(); if (s == body) return null; going = s; long t = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); PlayerPrefs.SetString(Who.P + Stamp, t.ToString()); return "{\"v\":1,\"t\":" + t + "," + s + "}"; }
        void Came(object r)
        {
            long here; long.TryParse(PlayerPrefs.GetString(Who.P + Stamp, "0"), out here); long there = r == null ? 0 : (long)Js.Num(r, "t"); known = true; if (there <= here) return;
            // played on another computer since: that one counts. The one of here is kept
            WieldSave.Anew(); if (!WieldSave.Unpack(r)) { PlayerPrefs.SetInt(Who.P + Wield.Done, 1); return; } PlayerPrefs.SetString(Who.P + Stamp, there.ToString()); PlayerPrefs.Save(); Menus.Say("Your hero from the other computer"); Who.Between = true; /* nothing of the old one is written any more */ Game.Next = Wield.Again;
        }
        void OnApplicationQuit() { if (!Wield.On || !Cloud.On || !known || In.Robot || Who.Between) return; try { Game.I.Save(); Bag.Save(); Quests.Save(); var s = Words(); if (s != null) Task.Run(() => Cloud.U.Keep(Cloud.Row(Row), s)).Wait(2500); } catch (Exception) { } }
    }
}
