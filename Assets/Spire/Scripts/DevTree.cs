// Dev build only: abilities of all three trees to pick from, on the skills page itself. By Abel. In what players get this file is empty (the same switch as Dev.Allowed).
// A class takes part by one line: DevTree.Add("warlock", way => its skills of way 1 or 2, "abelskills", open, chosen). A class that has not handed in anything sees nothing new.
//   file: the list of switches in Resources/SpireData; open(true): let abilities through that are switched off, because somebody tries them; chosen(move, on): a switch was turned.
// The saved hero stays what he is. While somebody tries things out, the hero who stands in the game carries other numbers in own and slots; what the game writes of them
// is put right in the same picture, before the account can send it up, and a copy lies ready in case Unity stops in between.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

namespace SpireTest
{
    public static class DevTree
    {
        class Entry { public string cls, file; public Func<int, SkillD[]> skills; public Action<bool> open; public Action<string, bool> chosen; }
        static readonly Dictionary<string, Entry> lists = new Dictionary<string, Entry>();
        public static void Add(string cls, Func<int, SkillD[]> skills, string file, Action<bool> open, Action<string, bool> chosen) { lists[cls] = new Entry { cls = cls, skills = skills, file = file, open = open, chosen = chosen }; Hand.Begin(); }
        public static bool Has(string cls) { return cls != null && lists.ContainsKey(cls); }

        // ---- the choice: what lies on the ten keys, and which upgrades are on ----
        public static bool Mixing { get; private set; } public static int Whole { get; private set; } public static readonly string[] Keys = new string[10]; static readonly Dictionary<string, int> bits = new Dictionary<string, int>(); static string cls = ""; static Entry E; static ClassD plain, mine; static readonly Dictionary<string, SkillD> all = new Dictionary<string, SkillD>();
        static string Mem { get { return "spire.dev.tree." + cls; } }
        static void Load(string c)
        {
            if (E != null) E.open(false); cls = c; E = null; mine = null; Mixing = false; Whole = 0; bits.Clear(); all.Clear(); pics.Clear(); for (int i = 0; i < 10; i++) Keys[i] = ""; plain = Array.Find(DB.Classes, q => q.id == c); if (plain == null || !lists.TryGetValue(c, out E)) { E = null; return; }
            foreach (var s in plain.skills) all[s.move] = s; for (int w = 1; w < 3; w++) { var S = E.skills(w); if (S != null) foreach (var s in S) all[s.move] = s; }
            var q_ = PlayerPrefs.GetString(Mem, "").Split('|'); if (q_.Length != 4) return; var k = q_[2].Split(','); for (int i = 0; i < 10 && i < k.Length; i++) if (all.ContainsKey(k[i]) && Array.IndexOf(Keys, k[i]) < 0) Keys[i] = k[i]; foreach (var b in q_[3].Split(',')) { var p = b.Split(':'); int v; if (p.Length == 2 && all.ContainsKey(p[0]) && int.TryParse(p[1], out v)) bits[p[0]] = v & 7; } int w_; if (int.TryParse(q_[1], out w_)) Whole = Mathf.Clamp(w_, 0, 2); Mixing = q_[0] == "1" && Array.Exists(Keys, x => x != "");
        }
        static void Keep() { mine = null; if (cls == "") return; var b = new List<string>(); foreach (var q in bits) b.Add(q.Key + ":" + q.Value); PlayerPrefs.SetString(Mem, (Mixing ? "1" : "0") + "|" + Whole + "|" + string.Join(",", Keys) + "|" + string.Join(",", b.ToArray())); PlayerPrefs.Save(); }

        public static SkillD Skill(string move) { SkillD s; return move != null && all.TryGetValue(move, out s) ? s : null; }
        public static int Bits(string move) { int v; if (bits.TryGetValue(move, out v)) return v; for (int i = 0; plain != null && i < plain.skills.Length && i < real.Length; i++) if (plain.skills[i].move == move) return Mathf.Max(0, real[i]); return 0; }
        /// what a key would do now: the ability tried out there, or the hero's own
        public static string On(int key) { if (Mixing) return Keys[key]; int k = slots[key]; return plain != null && k >= 0 && k < plain.skills.Length ? plain.skills[k].move : ""; }
        public static int KeyOf(string move) { for (int i = 0; i < 10; i++) if (On(i) == move) return i; return -1; }
        /// puts an ability on a key at once. From the hero's own keys on, when nothing is tried out yet. Was it on another key, the two change places
        public static void Put(int key, string move) { if (E == null || Skill(move) == null) return; if (!Mixing) { var o = new string[10]; for (int i = 0; i < 10; i++) o[i] = On(i); o.CopyTo(Keys, 0); Mixing = true; } int was = Array.IndexOf(Keys, move); if (was >= 0) Keys[was] = Keys[key]; Keys[key] = move; Whole = 0; Keep(); }
        public static void Turn(string move, int mod) { if (Skill(move) == null) return; bits[move] = Bits(move) ^ 1 << mod; Keep(); }
        /// a whole tree on the keys. Eleven do not fit on ten: the sixth stays away, and its name is said
        public static string Use(int way)
        {
            if (E == null) return ""; var S = E.skills(way); if (S == null) return ""; string left = ""; int k = 0; for (int i = 0; i < 10; i++) Keys[i] = ""; for (int i = 0; i < S.Length; i++) { if (S.Length > 10 && i == 5) { left = S[i].name; continue; } if (k < 10) Keys[k++] = S[i].move; } Mixing = true; Whole = way; Keep(); return left;
        }
        public static void Normal() { Mixing = false; Whole = 0; Keep(); }

        // ---- in the game for good: the switch in the list ----
        static string Path_(string f) { return Application.dataPath + "/Spire/Resources/SpireData/" + f + ".json"; } static string text; static float readAt = -9;
        static Regex Line(string move) { return new Regex("(\"on\"\\s*:\\s*)(true|false)(\\s*,\\s*\"move\"\\s*:\\s*\"" + Regex.Escape(move) + "\")"); }
        /// 1 on, 0 off, -1: it has no switch
        public static int InGame(string move) { if (E == null || E.file == null) return -1; if (text == null || Time.unscaledTime > readAt + 2) { readAt = Time.unscaledTime; try { string all_ = ""; foreach (var f in E.file.Split(',')) if (File.Exists(Path_(f))) all_ += File.ReadAllText(Path_(f)); text = all_; } catch (IOException) { text = text ?? ""; } } var m = Line(move).Match(text); return !m.Success ? -1 : m.Groups[2].Value == "true" ? 1 : 0; }
        public static bool Switch(string move, bool on)
        {
            if (E == null || E.file == null) return false; string file = null; try { var r = Line(move); foreach (var f in E.file.Split(',')) { if (!File.Exists(Path_(f))) continue; var s = File.ReadAllText(Path_(f)); if (!r.IsMatch(s)) continue; s = r.Replace(s, "${1}" + (on ? "true" : "false") + "${3}", 1); File.WriteAllText(Path_(f), s); file = f; text = null; break; } if (file == null) return false; } catch (Exception e) { Debug.LogWarning("Dev: the switch could not be written. " + e.Message); return false; }
            UnityEditor.AssetDatabase.ImportAsset("Assets/Spire/Resources/SpireData/" + file + ".json"); if (E.chosen != null) E.chosen(move, on); return true;
        }

        // ---- the hero: his own numbers, and those he only carries ----
        static readonly int[] real = new int[11], slots = new int[10]; static string home = ""; static Hero seen; static bool held; const string Copy = "spire.dev.tree.copy";
        static string Say(int[] a) { return string.Join(",", Array.ConvertAll(a, v => v.ToString())); }
        static bool Same(int[] a, int[] b) { for (int i = 0; i < b.Length; i++) if (a[i] != b[i]) return false; return true; }
        static void Learn(Hero h) { Array.Copy(h.own, real, 11); Array.Copy(h.slots, slots, 10); }
        static void Give(Hero h) { if (h.c != plain && plain != null && h.c.id == plain.id) h.c = plain; if (!Same(h.own, real)) Array.Copy(real, h.own, 11); if (!Same(h.slots, slots)) Array.Copy(slots, h.slots, 10); }
        // what was written of the numbers he only carries is written over again
        static void Mend() { if (home == "") return; string o = Say(real), s = Say(slots); bool bad = false; if (PlayerPrefs.HasKey(home + "own") && PlayerPrefs.GetString(home + "own") != o) { PlayerPrefs.SetString(home + "own", o); bad = true; } if (PlayerPrefs.HasKey(home + "slots") && PlayerPrefs.GetString(home + "slots") != s) { PlayerPrefs.SetString(home + "slots", s); bad = true; } if (bad) PlayerPrefs.Save(); }
        static void Note() { string v = home + "|" + Say(real) + "|" + Say(slots); if (PlayerPrefs.GetString(Copy, "") != v) { PlayerPrefs.SetString(Copy, v); PlayerPrefs.Save(); } }
        // Unity stopped while somebody tried things out: before any hero is read, his own numbers are put back
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Begin()
        {
            lists.Clear(); all.Clear(); bits.Clear(); pics.Clear(); old.Clear(); cls = home = ""; E = null; plain = mine = null; seen = null; held = Mixing = leaving = false; Whole = 0; text = null; shown = false; readAt = -9;
            var q = PlayerPrefs.GetString(Copy, "").Split('|'); if (q.Length == 3 && q[0] != "") { if (PlayerPrefs.HasKey(q[0] + "own")) PlayerPrefs.SetString(q[0] + "own", q[1]); if (PlayerPrefs.HasKey(q[0] + "slots")) PlayerPrefs.SetString(q[0] + "slots", q[2]); PlayerPrefs.DeleteKey(Copy); PlayerPrefs.Save(); }
        }
        static void Carry(Hero h)
        {
            if (mine == null) { mine = (ClassD)typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(plain, null); mine.skills = (SkillD[])plain.skills.Clone(); for (int i = 0; i < 10; i++) { var s = Skill(Keys[i]); if (s == null) continue; if (h.c.skills != null && i < h.c.skills.Length && h.c.skills[i].move != s.move) h.ready[i] = 0; mine.skills[i] = s; } mine.way = Whole > 0 ? Ways.Of(cls, Whole).n : "A mix"; if (shown) Paint(true); }
            h.c = mine; for (int i = 0; i < 10; i++) { bool on = Keys[i] != ""; h.slots[i] = on ? i : -1; h.own[i] = on ? Bits(Keys[i]) : -1; } h.own[10] = -1;
        }
        /// once after everything else that happens in a picture
        public static void Step()
        {
            var h = Game.I != null ? Game.I.hero : null; if (h == null || In.Robot && !Test) { return; } string at = Who.P + "spire.unity." + h.c.id + ".";
            if (h != seen || at != home) { if (!(held && at == home)) { if (held && h == seen) Give(h); if (held) Mend(); held = false; Free(); if (h.c.id != cls) Load(h.c.id); home = at; if (plain != null) h.c = plain; Learn(h); } seen = h; }
            if (E == null) return; bool rest = leaving || Who.Between || Game.Now == Mode.Pick || Menus.Showing || Menus.FirstTree;
            if (Mixing && !rest) { if (!held) { Note(); held = true; } E.open(true); Carry(h); Mend(); if (!shown) { shown = true; Paint(true); } return; }
            if (shown) { shown = false; Paint(false); } if (held || Menus.OtherTree) { Give(h); Mend(); held = false; Free(); } else if (!leaving) Learn(h); E.open(Mixing);
        }
        static void Free() { if (PlayerPrefs.HasKey(Copy)) PlayerPrefs.DeleteKey(Copy); }
        /// for tests, like In.Robot
        public static bool Test; static bool leaving; public static void Leave() { leaving = true; Step(); }

        // ---- pictures. The key bar asks for the picture of a place, not of an ability: while somebody tries things out, other pictures lie in those places ----
        static readonly Dictionary<string, Texture2D> pics = new Dictionary<string, Texture2D>(); static readonly Dictionary<int, Texture2D> old = new Dictionary<int, Texture2D>(); static bool shown; static Texture2D sheet;
        static int Row { get { return Array.FindIndex(DB.Classes, c => c.id == cls); } }
        static Texture2D Own(int i) { Texture2D t; int k = Row * 14 + i; if (old.TryGetValue(k, out t) && t) return t; return Mx.Skill(Row, i); }
        public static Texture2D Pic(string move)
        {
            Texture2D t; if (pics.TryGetValue(move, out t) && t) return t; for (int i = 0; i < plain.skills.Length; i++) if (plain.skills[i].move == move) return Own(i);
            for (int w = 1; w < 3; w++) { var W = Ways.Of(cls, w); if (W == null) continue; foreach (var s in W.skills) if (s.move == move) { if (!sheet) { var a = Resources.Load<TextAsset>("SpireMenus/wayicons"); if (!a) return Texture2D.whiteTexture; sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false, Mx.Linear); sheet.LoadImage(a.bytes, false); } int x = s.pic % 16 * 96, y = sheet.height - (s.pic / 16 + 1) * 96; if (y < 0 || x + 96 > sheet.width) return Texture2D.whiteTexture; t = new Texture2D(96, 96, TextureFormat.RGBA32, true, Mx.Linear) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; t.SetPixels(sheet.GetPixels(x, y, 96, 96)); t.Apply(true, true); return pics[move] = t; } }
            return Texture2D.whiteTexture;
        }
        static void Paint(bool on)
        {
            var f = typeof(Mx).GetField("cut", BindingFlags.Static | BindingFlags.NonPublic); var cut = f != null ? f.GetValue(null) as Dictionary<int, Texture2D> : null; if (cut == null || plain == null) return; int r = Row * 14;
            if (!on) { foreach (var q in old) cut[q.Key] = q.Value; old.Clear(); return; } if (!Looks.Icons) { shown = false; return; }
            for (int i = 0; i < 10; i++) { if (!old.ContainsKey(r + i)) old[r + i] = Mx.Skill(Row, i); } for (int i = 0; i < 10; i++) cut[r + i] = Keys[i] != "" ? Pic(Keys[i]) : old[r + i];
        }

        // ---- the hand that does it ----
        [DefaultExecutionOrder(-1000)]
        class Hand : MonoBehaviour
        {
            static Hand I; public static void Begin() { if (I || Application.isBatchMode) return; var g = new GameObject("Dev tree"); DontDestroyOnLoad(g); I = g.AddComponent<Hand>(); UnityEditor.EditorApplication.playModeStateChanged -= End; UnityEditor.EditorApplication.playModeStateChanged += End; }
            // before the game and the account write for the last time
            static void End(UnityEditor.PlayModeStateChange s) { if (s != UnityEditor.PlayModeStateChange.ExitingPlayMode) return; UnityEditor.EditorApplication.playModeStateChanged -= End; Leave(); }
            void OnApplicationQuit() { Leave(); }
            void Update() { if (held) Mend(); }
            void LateUpdate() { if (F8() && !In.Chat && !In.Robot && E != null) { if (!Mixing) Use(1); else if (Whole == 1) Use(2); else Normal(); Hud.Note(Mixing ? "Trying out: " + Ways.Of(cls, Whole).n : "Back to normal", 2); } Step(); Menus.DevClaim(); }
            void OnGUI() { GUI.depth = -5; if (Event.current.type == EventType.Repaint) Menus.DevDraw(); }
            static bool F8()
            {
#if ENABLE_INPUT_SYSTEM
                var k = UnityEngine.InputSystem.Keyboard.current; return k != null && k.f8Key.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.F8);
#endif
            }
        }
    }

    // ---- the page: drawn over the one of OtherWays.cs, in the same measures ----
    public static partial class Menus
    {
        static bool TreePage { get { return Mine && !Showing && win == Win.Book && page == Pg.Skills && askHead == null && prize == null && !MapView.Open && Game.I != null && P != null && DevTree.Has(P.c.id) && wayOf == P.c.id; } }
        /// the first tree is open: there the hero is what he is, and what is changed there counts
        public static bool FirstTree { get { return TreePage && wayTab == 0; } } public static bool OtherTree { get { return TreePage && wayTab > 0; } }
        static bool devClick; static string devSaid = ""; static float devSaidT;
        static Rect DevRight { get { return new Rect(R - 560, T, 560, B - T); } } static Rect DevFoot { get { return new Rect(L + 40, B - 94, R - L - 668, 70); } } static Rect DevStrip { get { return new Rect(L + 40, B - 232, R - L - 668, 58); } }
        static Rect DevPets { get { return new Rect(L + 40, B - 176, R - L - 668, 74); } }
        static bool In_(Rect r) { var m = MKeys.Mouse; float x = m.x / Mx.Scale, y = (Screen.height - m.y) / Mx.Scale; return x >= r.x && x <= r.xMax && y >= r.y && y <= r.yMax; }
        // a click on what is drawn here must not reach the page that lies under it. The ability keys on the page put the chosen one there
        public static void DevClaim()
        {
            devClick = false; if (!TreePage) return; if (Mx.Click && MKeys.Click && !Mx.Keys && (wayTab > 0 ? In_(DevRight) || In_(DevFoot) || P.c.id == WarlockWays.Cls && In_(DevPets) : In_(DevStrip))) { Mx.Click = false; devClick = true; }
            if (wayTab == 0) return; if (sel < 0) sel = 0; var W = Ways.Of(P.c.id, wayTab); if (W == null || waySel < 0 || waySel >= W.skills.Length || In.Chat) return; for (int i = 0; i < 10; i++) if (In.Down(Act.S1 + i)) DevTree.Put(i, W.skills[waySel].move);
        }
        static void DevSay(string s) { devSaid = s; devSaidT = Time.unscaledTime + 4; }
        static void DevMark(float x, float y, float w, float h, string s) { Mx.Card(x, y, w, h, new Color(.60f, .22f, .12f, 1)); Mx.CardRim(x, y, w, h, Mx.Gold); Mx.Text(x + 8, y - 1, w - 16, h, s, 17, Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); }
        // ten small places; says which one was pressed
        static int DevKeys(float x, float y, float s, float gap, string move, out int over) { int hit = -1; over = -1; for (int i = 0; i < 10; i++) { float X = x + i * (s + gap); string k = DevTree.On(i); if (Mx.Slot(X, y, s, -1, k == move)) hit = i; if (Mx.Over(X, y, s, s)) over = i; if (k != "") Mx.Pic(DevTree.Pic(k), X + 4, y + 4, s - 8, s - 8, Color.white, 6); Mx.KeyCap(X + s / 2 - 10, y + s - 6, In.SlotKey[i], 20); } return hit; }
        public static void DevDraw()
        {
            if (!TreePage || Cam.Watch != null || Game.NoHud || tabAge < .05f) return; Mx.Begin(); Mx.TextSize = Set.Text; Mx.A = Mathf.Clamp01(age * 6) * Mathf.Clamp01(tabAge * 5); Mx.Click = devClick; devClick = false; try { if (wayTab == 0) DevFirst(); else DevOther(); } finally { Mx.Click = false; Mx.A = 1; GUI.color = Color.white; GUI.matrix = Matrix4x4.identity; }
        }
        // on the page of the first tree: a strip, so that its abilities can be mixed in
        static void DevFirst()
        {
            var S = P.c.skills; if (sel < 0 || sel >= S.Length) return; var m = S[sel].move; var r = DevStrip; Mx.Card(r.x, r.y, r.width, r.height, new Color(.09f, .17f, .26f, 1)); Mx.CardRim(r.x, r.y, r.width, r.height, Mx.Of(Mx.Gold, .6f)); DevMark(r.x + 8, r.y + 12, 56, 34, "Dev"); bool wide = r.width > 940; float s = 38, g = 8, all = 10 * s + 9 * g, ux = r.xMax - 122, x = ux - 16 - all;
            if (wide) { Mx.Text(r.x + 76, r.y + 4, x - r.x - 88, 26, "Try " + S[sel].name, 18, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(r.x + 76, r.y + 28, x - r.x - 88, 24, DevTree.Mixing ? "among those you try out" : "your saved hero stays as he is", 15, Mx.Soft, TextAnchor.MiddleLeft); }
            int o, hit = DevKeys(x, r.y + 3, s, g, m, out o); if (hit >= 0) DevTree.Put(hit, m); Mx.Text(ux, r.y + 2, 116, 22, "Upgrades", 15, Mx.Soft, TextAnchor.MiddleCenter); int b = DevTree.Bits(m); for (int i = 0; i < 3; i++) { float X = ux + 8 + i * 36; bool on = (b >> i & 1) == 1; if (Mx.Hit(X, r.y + 24, 28, 28)) DevTree.Turn(m, i); Mx.Img("pip", X, r.y + 24, 28, 28, on ? Mx.Gold : new Color(.10f, .19f, .29f)); Mx.Img("piprim", X, r.y + 24, 28, 28, on ? Mx.Cream : new Color(1, 1, 1, .35f)); }
        }
        // an ability that is called something else by now than in otherways.json: its new name under its picture
        static void DevNames(Ways.WayW W, float X, float ww)
        {
            var S = W.skills; int n = S.Length; var ord = new int[n]; for (int i = 0; i < n; i++) ord[i] = i; Array.Sort(ord, (p, q) => S[p].lv != S[q].lv ? S[p].lv - S[q].lv : p - q); int cols = (n + 1) / 2; float step = ww / cols, d = Mathf.Min(160, step * .74f), y1 = T + 262, y2 = y1 + Mathf.Clamp(B - T - 640, 196, 262);
            for (int i = 0; i < n; i++) { var s = S[ord[i]]; var k = DevTree.Skill(s.move); if (k == null || k.name == s.name) continue; float cx = X + step * (i / 2 + (i % 2 == 0 ? .30f : .70f)), cy = i % 2 == 0 ? y1 : y2, q = d * .5f; bool on = waySel == ord[i]; if (on) q *= 1.06f; Mx.Box(cx - 66, cy + q + 3, 132, 24, new Color(.075f, .16f, .245f, 1), 10); Mx.Text(cx - 64, cy + q + 2, 128, 26, k.name, 19, on ? Mx.Gold : Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); }
        }
        // the three pets: call one, and its switch
        static void DevPets_()
        {
            var r = DevPets; Mx.Card(r.x, r.y, r.width, r.height, new Color(.09f, .17f, .26f, 1)); Mx.CardRim(r.x, r.y, r.width, r.height, Mx.Of(Mx.Gold, .6f)); float w = (r.width - 40) / 3; for (int k = 0; k < 3; k++)
            {
                var K = WarlockWays.Pets[k]; float x = r.x + 14 + k * (w + 6), bw = Mathf.Min(84, w * .28f), tw = w - bw - 96; bool here = WarlockWays.PetOut == k; int inn = DevTree.InGame(K.id); Mx.Text(x, r.y + 8, tw, 28, 7 + k + "  " + K.name, 19, here ? Mx.Mint : Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x, r.y + 36, tw, 24, K.role, 15, Mx.Soft, TextAnchor.MiddleLeft); if (Mx.Btn(x + tw + 4, r.y + 14, bw, 40, here ? "Away" : "Call", here, true, 16)) WarlockWays.Call(here ? -1 : k); if (inn >= 0 && Mx.Switch(x + tw + bw + 10, r.y + 6, inn > 0)) DevTree.Switch(K.id, inn == 0); if (inn >= 0) Mx.Text(x + tw + bw + 4, r.y + 45, 90, 22, inn > 0 ? "In the game" : "Not in yet", 13, inn > 0 ? Mx.Mint : Mx.Soft, TextAnchor.MiddleCenter);
            }
        }
        static void DevOther()
        {
            var W = Ways.Of(P.c.id, wayTab); if (W == null || waySel < 0 || waySel >= W.skills.Length) return; var D = W.skills[waySel]; string m = D.move; var K = DevTree.Skill(m); if (K == null) return; float ww = R - L - 668, X = L + 40;
            DevMark(X + ww - 268, T + 20, 270, 42, "Dev page, for trying out");
            // the foot of the tree
            var r = DevFoot; Mx.Card(r.x, r.y, r.width, r.height, new Color(.09f, .17f, .26f, 1)); Mx.CardRim(r.x, r.y, r.width, r.height, Mx.Of(Mx.Gold, .6f)); float bw = Mathf.Min(230, r.width * .27f); string st = Time.unscaledTime < devSaidT ? devSaid : !DevTree.Mixing ? "You play your own hero as he is" : DevTree.Whole > 0 ? "Trying out all of " + Ways.Of(P.c.id, DevTree.Whole).n : "Trying out your own mix of all three trees"; Mx.Text(r.x + 18, r.y, r.width - 2 * bw - 52, r.height, st, 19, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold);
            if (Mx.Btn(r.xMax - 2 * bw - 22, r.y + 12, bw, 46, "Use this whole tree", true, true, 18)) { string left = DevTree.Use(wayTab); DevSay(left == "" ? "All ten are on your keys" : "On your keys, all but " + left + ": ten keys, eleven abilities"); } if (Mx.Btn(r.xMax - bw - 12, r.y + 12, bw, 46, "Back to normal", false, DevTree.Mixing, 18)) { DevTree.Normal(); DevSay("Your own hero again, as he was"); }
            if (P.c.id == WarlockWays.Cls) DevPets_(); DevNames(W, X, ww);
            // the page of the chosen one
            float px = R - 560, x = px + 36, w = 488, Y = T + 30; Mx.Nine("plate", px, T, 560, B - T, 56, 28, new Color(.955f, .90f, .79f)); Mx.Pic(Mx.T("paper"), px + 13, T + 1.5f, 534, B - T - 3, Color.white); Mx.Nine("frameink", px + 5, T + 5, 550, B - T - 10, 56, 28, new Color(.66f, .48f, .27f, .85f));
            Mx.Pic(DevTree.Pic(m), x, Y, 112, 112, Color.white, 14); Mx.CardRim(x - 2, Y - 2, 116, 116, Mx.InkGold); Mx.Head(x + 132, Y - 4, w - 132, K.name, 32, Mx.Ink); string res = P.c.res == "mana" ? "mana" : P.c.res == "drunk" ? "drink" : "energy"; Mx.Sign("bolt", x + 132, Y + 48, 24, Mx.InkGold); Mx.Text(x + 162, Y + 46, 200, 28, D.cost + " " + res, 18, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Sign("clock", x + 132, Y + 80, 24, Mx.InkGold); Mx.Text(x + 162, Y + 78, 320, 28, "Ready again after " + D.cd.ToString("0.#") + " s", 18, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Y += 124; float th = Mathf.Min(170, Mx.Tall(K.desc, 20, w)); Mx.Text(x, Y, w, th, K.desc, 20, Mx.Ink, TextAnchor.UpperLeft, null, true); Y += th + 10;
            Mx.Section(x, Y, w, "Put it on a key", true, 19); Y += 36; int o, hit = DevKeys(x, Y, 42, (w - 420) / 9f, m, out o); if (hit >= 0) DevTree.Put(hit, m); Y += 62; int at = DevTree.KeyOf(m); string there = o >= 0 ? DevTree.On(o) : ""; Mx.Text(x, Y, w, 24, o >= 0 ? In.SlotKey[o] + ": " + (there == "" ? "nothing on it" : DevTree.Skill(there).name) : at >= 0 ? "It is on key " + In.SlotKey[at] : "On no key yet. Click a place, or press the key", 16, at >= 0 && o < 0 ? Mx.InkGood : Mx.InkSoft, TextAnchor.MiddleLeft); Y += 28;
            Mx.Section(x, Y, w, "Upgrades: click to turn on or off", true, 19); Y += 36; float end = B - 28, low = end - 96, mh = Mathf.Clamp((low - 8 - Y) / 3 - 6, 44, 78); int b = DevTree.Bits(m); for (int i = 0; i < K.mods.Length && i < 3; i++) { bool on = (b >> i & 1) == 1, ov = Mx.Point(x, Y, w, mh); Mx.Card(x, Y, w, mh, on ? new Color(.93f, .74f, .38f, .60f) : new Color(.78f, .66f, .46f, ov ? .50f : .30f)); if (on) Mx.CardRim(x, Y, w, mh, Mx.InkGold); Mx.Text(x + 18, Y + 3, w - 76, 26, K.mods[i].n, 19, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 18, Y + 28, w - 76, mh - 30, K.mods[i].t, 16, Mx.InkSoft, TextAnchor.UpperLeft, null, true); if (on) Mx.Img("check", x + w - 46, Y + mh / 2 - 15, 30, 30, Mx.InkGood); if (Mx.Hit(x, Y, w, mh)) DevTree.Turn(m, i); Y += mh + 6; }
            // for everybody
            int inn = DevTree.InGame(m); Mx.Line(x, low, w, Mx.Of(Mx.InkGold, .75f)); Mx.Text(x, low + 6, w - 92, 38, inn < 0 ? "It has no switch yet" : inn > 0 ? "In the game: on" : "In the game: off", 21, inn > 0 ? Mx.InkGood : Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); if (inn >= 0 && Mx.Switch(x + w - 80, low + 6, inn > 0)) DevTree.Switch(m, inn == 0); Mx.Text(x, low + 48, w, 46, "On: players get it with the next version, once trees can be chosen. Off: only for trying out here.", 16, Mx.InkSoft, TextAnchor.UpperLeft, null, true);
        }
    }
}
#endif
