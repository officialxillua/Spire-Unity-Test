// Logged in: the same account as in the browser game. What a hero owns goes up now and then under the name "unity"; the heroes of the browser game are only read.
// One logs in in the launcher, never here. What keeps one logged in lies in a file both know (Spire/session.bin), sealed by Windows for this user of this computer; the game writes the newest one back.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace SpireTest
{
    [DefaultExecutionOrder(-50)]
    public class Cloud : MonoBehaviour
    {
        [Serializable] class Where { public string url, key; }
        public static CloudUser U; public static string Said = ""; public static bool Busy { get { return job != null; } } public static bool On { get { return U != null && U.On && ready; } } public static bool Saved { get { return On && sent == packed && (!Wield.On || WieldCloud.Saved); /* WEAPON */ } } static bool ready; static Task job; static Action<Exception> then; static string sent = "", packed = ""; static float next; static Task keeping; static string going;
        /// nobody plays without an account: closed until somebody is logged in. In the editor everything stays open
        public static bool Closed { get { return !Application.isEditor && U != null && !On && !Alone; } }
        /// the account is known, but the server does not answer: one plays with what is on this computer
        public static bool Alone { get; private set; }
        // ---- the start: nobody sees how the heroes change when the account comes in (Owen, 1 January: "flickering when you first open the game") WEAPON ----
        static bool settled, asked_; static float settleBy;
        /// it is not known yet whose heroes stand there: the loading picture stays up so long, at most 8 seconds
        public static bool Settling
        {
            get
            {
                if (settled) return false; if (U == null || In.Robot) { settled = true; return false; } if (Game.Building) return true; float now = Time.realtimeSinceStartup; if (settleBy == 0) settleBy = now + 8;
                bool wait = !asked_ || job != null || Game.Next != null || Who.Between || On && Wield.On && !WieldCloud.Answered; if (wait && now < settleBy) return true; settled = true; return false;
            }
        }
        /// the heroes of the editor are others than those of the game players have: each keeps its own on the server (Owen, 1 January, 16:20) WEAPON
        public static string Row(string k) { return Application.isEditor ? k + "-dev" : k; }
        static string Book { get { return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Spire", "session.bin"); } }
        static object Kept() { try { if (!System.IO.File.Exists(Book) || new System.IO.FileInfo(Book).Length > 65536) return null; var b = Turn(System.IO.File.ReadAllBytes(Book), false); return b == null ? null : Js.Read(Encoding.UTF8.GetString(b)); } catch (Exception) { return null; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            settled = asked_ = false; settleBy = 0; U = null; job = null; ready = Alone = false; lastSeal = ""; Said = sent = packed = ""; keeping = null; var t = Resources.Load<TextAsset>("SpireData/server"); if (!t || Application.isBatchMode || Array.IndexOf(Environment.GetCommandLineArgs(), "-spire-trial") >= 0 /* only a look whether it starts (SpireTryBuild.cs): it never touches an account */) return; var w = JsonUtility.FromJson<Where>(t.text); if (w == null || w.url == null || !w.url.StartsWith("https://")) return; U = new CloudUser(w.url, w.key); var g = new GameObject("Account"); DontDestroyOnLoad(g); g.AddComponent<Cloud>();
        }
        bool tried; float born; void Start() { born = Time.realtimeSinceStartup; }
        // a moment later: by then it is known whether somebody plays or a test runs
        void Again()
        {
            tried = asked_ = true; if (In.Robot) return; PlayerPrefs.DeleteKey("spire.cloud.kept"); var o = Kept(); string k = Js.Str(o, "refresh"), who = Js.Str(o, "id"); if (k == "") { Said = "Open Spire with the launcher and log in there."; return; }
            Said = "Logging in"; Task<bool> a = U.Again(k); Do(a, e => { if (e != null) { if (who == "") Said = e.Message; else Lone(who); return; } if (a.Result) Arrive(); else { Said = "Your login has run out. Log in again in the launcher."; try { System.IO.File.Delete(Book); } catch (Exception) { } } });
        }
        static void Lone(string who) { Said = "The server does not answer. You play with what is on this computer."; Game.I.Save(); Bag.Save(); Quests.Save(); Who.Between = true; Who.Cloud(who); Alone = true; Brought(); Menus.Say("Playing without the server"); Game.Next = Game.I.Reload; }
        // a hero code the launcher has put down for this account
        static void Brought() { var c = Who.Waiting(); if (c == null) return; string said; Moving.Take(c, out said); Menus.Say(said); }
        static void Do(Task t, Action<Exception> f) { job = t; then = f; }

        // whose heroes are the newer ones: those on the server or those on this computer
        static void Arrive()
        {
            Seal(); Said = "Fetching your heroes"; Game.I.Save(); Bag.Save(); Quests.Save(); Who.Between = true; Who.Cloud(U.Id); var a = U.Load(Row("unity")); Do(a, e =>
            {
                if (e != null) { Lone(U.Id); return; } using var old_ = Wield.Old(); var r = a.Result; if (r != null) { long there = (long)Js.Num(r, "t"), here; long.TryParse(PlayerPrefs.GetString(Who.P + "spire.unity.t", "0"), out here); if (there > here) Unpack(r); Ready("Welcome back"); return; } // WEAPON
                if (PlayerPrefs.HasKey(Who.P + "spire.unity.class")) { Ready("Welcome back"); return; } var b = U.Load("slots"); Do(b, x => { using var old2_ = Wield.Old(); string said = ""; if (x == null && b.Result != null) Moving.Take(b.Result as Dictionary<string, object>, out said); if (!PlayerPrefs.HasKey(Who.P + "spire.unity.class")) Who.Adopt(); Ready(said == "" ? "Logged in" : "From the browser game: " + char.ToLowerInvariant(said[0]) + said.Substring(1)); }); // WEAPON
            });
        }
        static void Ready(string s) { ready = true; Alone = false; Brought(); Said = s; Menus.Say(s); sent = ""; next = Time.unscaledTime + 5; Game.Next = Game.I.Reload; NetPlay.Join(); }

        // ---- what goes up ----
        static readonly string[] Ints = { "level", "xp", "floor", "made", "fem", "last" }, Words = { "own", "slots", "ways", "bag", "quests", "mastery", "tree", "builds" }; // MASTERY, TREE
        static void Pack()
        {
            using var old_ = Wield.Old(); var b = new StringBuilder("\"i\":{"); bool one = true; Action<string> num = k => { if (!PlayerPrefs.HasKey(Who.P + k)) return; b.Append(one ? "" : ",").Append(Js.Q(k)).Append(':').Append(PlayerPrefs.GetInt(Who.P + k).ToString(CultureInfo.InvariantCulture)); one = false; }; num("spire.unity.class"); num("spire.unity.female"); foreach (var c in DB.Classes) foreach (var q in Ints) num("spire.unity." + c.id + "." + q); // WEAPON
            b.Append("},\"s\":{"); one = true; Action<string> word = k => { if (!PlayerPrefs.HasKey(Who.P + k)) return; b.Append(one ? "" : ",").Append(Js.Q(k)).Append(':').Append(Js.Q(PlayerPrefs.GetString(Who.P + k))); one = false; }; foreach (var c in DB.Classes) { foreach (var q in Words) word("spire.unity." + c.id + "." + q); word("spire.look." + c.id + "_f"); word("spire.look." + c.id + "_m"); word("spire.person." + c.id + "_f"); word("spire.person." + c.id + "_m"); } word("spire.unity.home"); word("spire.unity.bank"); b.Append('}'); string s = b.ToString(); if (s == body) return; body = s; long t = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); PlayerPrefs.SetString(Who.P + "spire.unity.t", t.ToString()); packed = "{\"v\":1,\"t\":" + t + "," + s + "}";
        }
        static string body = "";
        // only names this version writes itself
        static void Unpack(object r)
        {
            using var old_ = Wield.Old(); var ok = new HashSet<string> { "spire.unity.class", "spire.unity.female" }; var okS = new HashSet<string>(); foreach (var c in DB.Classes) { foreach (var q in Ints) ok.Add("spire.unity." + c.id + "." + q); foreach (var q in Words) okS.Add("spire.unity." + c.id + "." + q); okS.Add("spire.look." + c.id + "_f"); okS.Add("spire.look." + c.id + "_m"); okS.Add("spire.person." + c.id + "_f"); okS.Add("spire.person." + c.id + "_m"); } /* an older version sends none: then the one here stays */ var hers = Js.Get(r, "s") as Dictionary<string, object>; if (hers != null && hers.ContainsKey("spire.unity.home")) okS.Add("spire.unity.home"); if (hers != null && hers.ContainsKey("spire.unity.bank")) { okS.Add("spire.unity.bank"); PlayerPrefs.DeleteKey(Who.P + "spire.unity.bank.last"); } // WEAPON
            if (!(Js.Get(r, "i") is Dictionary<string, object>)) return; var mastered = Grades.Hold(); /* MASTERY */ var trees = TreeSave.Hold(); /* TREE */ foreach (var k in ok) PlayerPrefs.DeleteKey(Who.P + k); foreach (var k in okS) PlayerPrefs.DeleteKey(Who.P + k); // who was deleted elsewhere stays deleted
            var i = Js.Get(r, "i") as Dictionary<string, object>; if (i != null) foreach (var q in i) if (ok.Contains(q.Key) && q.Value is double) PlayerPrefs.SetInt(Who.P + q.Key, (int)Math.Max(0, Math.Min(99999999, (double)q.Value))); var s = Js.Get(r, "s") as Dictionary<string, object>; if (s != null) foreach (var q in s) if (okS.Contains(q.Key) && q.Value is string && ((string)q.Value).Length < 200000) PlayerPrefs.SetString(Who.P + q.Key, (string)q.Value); Grades.Back(mastered); /* MASTERY */ TreeSave.Back(trees); /* TREE */ PlayerPrefs.SetString(Who.P + "spire.unity.t", ((long)Js.Num(r, "t")).ToString()); PlayerPrefs.Save();
        }
        static string lastSeal = ""; static void Seal() { if (U == null || U.Refresh == lastSeal) return; lastSeal = U.Refresh; /* only while the launcher keeps one: it takes the file away when one does not want to stay logged in */ try { if (!System.IO.File.Exists(Book)) return; var b = Turn(Encoding.UTF8.GetBytes("{\"refresh\":" + Js.Q(U.Refresh) + ",\"id\":" + Js.Q(U.Id) + ",\"mail\":" + Js.Q(U.Mail) + "}"), true); if (b == null) return; string t = Book + ".new"; System.IO.File.WriteAllBytes(t, b); if (System.IO.File.Exists(Book)) System.IO.File.Replace(t, Book, null); } catch (Exception) { } }
        void Update()
        {
            if (!tried && !Game.Building /* Juno: nobody is logged in under a world that is still being made */ && Time.realtimeSinceStartup - born > 1) Again();
            if (job != null && job.IsCompleted) { var j = job; var f = then; job = null; then = null; Exception e = j.IsFaulted ? j.Exception.GetBaseException() : null; f?.Invoke(e); return; } if (!On || In.Robot) return; Seal(); if (keeping != null) { if (!keeping.IsCompleted) return; if (keeping.IsFaulted) next = Time.unscaledTime + 60; else sent = going; keeping = null; }
            if (Time.unscaledTime < next || Busy) return; next = Time.unscaledTime + 20; Pack(); if (packed != "" && packed != sent) { going = packed; keeping = U.Keep(Row("unity"), going); }
        }
        void OnApplicationQuit() { if (!On || In.Robot) return; try { Game.I.Save(); Bag.Save(); Quests.Save(); Pack(); if (packed != "" && packed != sent) Task.Run(() => U.Keep(Row("unity"), packed)).Wait(2500); } catch (Exception) { } }

        // ---- a seal only this user of this computer can open (Windows) ----
        [StructLayout(LayoutKind.Sequential)] struct Blob { public int n; public IntPtr p; }
        [DllImport("crypt32.dll", SetLastError = true)] static extern bool CryptProtectData(ref Blob a, IntPtr d, IntPtr e, IntPtr r, IntPtr q, int f, ref Blob o); [DllImport("crypt32.dll", SetLastError = true)] static extern bool CryptUnprotectData(ref Blob a, IntPtr d, IntPtr e, IntPtr r, IntPtr q, int f, ref Blob o); [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);
        static byte[] Turn(byte[] b, bool shut) { var a = new Blob { n = b.Length, p = Marshal.AllocHGlobal(b.Length) }; var o = new Blob(); try { Marshal.Copy(b, 0, a.p, b.Length); if (!(shut ? CryptProtectData(ref a, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, ref o) : CryptUnprotectData(ref a, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, ref o))) return null; var r = new byte[o.n]; Marshal.Copy(o.p, r, 0, o.n); LocalFree(o.p); return r; } finally { Marshal.FreeHGlobal(a.p); } }
        static string Sealed(string s) { try { var b = Turn(Encoding.UTF8.GetBytes(s), true); return b == null ? "" : Convert.ToBase64String(b); } catch (Exception) { return ""; } }
        static string Unseal(string s) { if (s == "") return ""; try { var b = Turn(Convert.FromBase64String(s), false); return b == null ? "" : Encoding.UTF8.GetString(b); } catch (Exception) { return ""; } }
        public static bool SealTest() { return Unseal(Sealed("a word")) == "a word"; }
        /// what would go up, taken in again under another name: for the tests
        public static string PackTest() { body = ""; Pack(); var o = Js.Read(packed); return o == null ? "not readable" : "readable, " + packed.Length + " letters, " + ((Dictionary<string, object>)Js.Get(o, "s")).Count + " words"; }
    }
}
