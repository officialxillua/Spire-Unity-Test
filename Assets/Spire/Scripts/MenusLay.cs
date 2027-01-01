// Arranging the screen (U): every part that stays on the screen while one plays can be moved, sized and faded with the mouse, as in the browser game.
// A part is drawn where it always was; Put() shifts and scales the brushes under it. What is kept is the edge or middle a part hangs on and its distance from there, so it survives another window.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        class PartH { public string id, n; public bool bar; public int k, cat = -1; /* HUD-LAY: its number in HudPlan, and its category */ public Func<Rect> at; public PartH(string i, string t, bool b, Func<Rect> r) { id = i; n = t; bar = b; at = r; k = Array.IndexOf(HudPlan.Ids, i); } }
        class HudAt { public float ax, ay, x, y, s = 1, a = 1; }
        const float BarW = 394; static float BarX { get { return Cx - 399.5f; } }
        static readonly PartH[] HudBase = {
            new PartH("face", "Face, level and purse", false, () => new Rect(20, 14, 390, 126)), new PartH("compass", "Compass", false, () => new Rect(Cx - 320, 8, 640, 88)), new PartH("quest", "Quests", false, () => new Rect(W - 426, 270, 410, 196)), new PartH("round", "Small round map", false, () => new Rect(W - 236, 10, 222, 236)),
            new PartH("health", "Health", true, () => new Rect(BarX, H - 160, 388, 30)), new PartH("pet", "Your pet", true, PetPlace), new PartH("energy", "Energy, mana or drink", true, () => new Rect(Cx + 12, H - 160, 388, 30)), new PartH("breath", "Stamina", true, () => new Rect(Cx - 190, H - 129, 380, 16)),
            new PartH("one", "First five abilities", true, () => new Rect(BarX, H - 104, BarW, 72)), new PartH("two", "Second five abilities", true, () => new Rect(BarX + 405, H - 104, BarW, 72)), new PartH("move", "Weapon move", true, () => new Rect(BarX - 114, H - 110, 80, 80)), new PartH("parry", "Parry", true, () => new Rect(Cx + 433.5f, H - 110, 80, 80)), new PartH("food", "Food and drink", true, () => new Rect(Cx + 529.5f, H - 110, 80, 80)),
            new PartH("combo", "Hit counter", false, () => new Rect(W - 430, H * .60f - 62, 390, 130)), new PartH("boss", "Boss bars", false, () => { float q = Mathf.Min(900, W - 960); return new Rect(Cx - q / 2 - 66, 8, q + 80, 122); }), new PartH("news", "What you picked up", false, () => new Rect(W - 460, H * .40f, 420, 116)), new PartH("fish", "Fishing", false, () => new Rect(Cx - 310, H - 208, 620, 118)), new PartH("keys", "Key hints", false, () => new Rect(Cx - 447, H - 46, 894, 42)) }; // HUD-LAY: the key hints are 894 wide
        // the ten and what belongs to them, and behind them the boxes somebody added
        static PartH[] hudAll; static PartH[] HudParts { get { if (hudAll == null || hudAll.Length != HudBase.Length + Boxes.N) { var l = new List<PartH>(HudBase); for (int i = 0; i < Boxes.N; i++) { int j = i; l.Add(new PartH("box" + j, "Added box " + (j + 1), true, () => BoxAt(j))); } hudAll = l.ToArray(); } return hudAll; } }
        static Rect BoxAt(int i) { return new Rect(BarX + 1 + 81 * (9 - i), H - 292, 74, 74); }
        static readonly string[] Standards = { "Standard", "Two rows", "Small", "Large", "Corners" }, Looks_ = { "Glass", "Slim", "Blocks" };
        static Dictionary<string, HudAt> lay; static int look; static bool together; static string hudHeld = "", mark = ""; static Vector2 hudGrab; static readonly Stack<string> undo = new Stack<string>(); static float guideX = -1, guideY = -1;
        static bool Arranging { get { return win == SpireTest.Win.Arrange; } }

        // ---- kept as one line of text ----
        // HUD-LAY: the places as before, then what is wished besides (HudWish.cs), then the five switches of the settings. Kept are the first two, each under its own name, so that an older game still reads its part
        static string LayText() { return LayPlaces() + "#" + HudWish.Write(wish, k => partAt[k] == null ? null : partAt[k].id, catsOff) + "#" + Flags; }
        static int PartNo(string id) { var p = PartOf(id); return p == null ? -1 : p.k; }
        static string LayPlaces() { PartOf("face"); var b = new System.Text.StringBuilder(look + "|"); foreach (var q in lay) b.Append(string.Format(CultureInfo.InvariantCulture, "{0}:{1},{2},{3:0.#},{4:0.#},{5:0.##},{6:0.##};", q.Key, q.Value.ax, q.Value.ay, q.Value.x, q.Value.y, q.Value.s, q.Value.a)); return b.ToString(); }
        static void LayTake(string t)
        {
            lay = new Dictionary<string, HudAt>(); look = 0; { var all = t.Split('#'); t = all[0]; HudWish.Read(all.Length > 1 ? all[1] : "", wish, PartNo, Cats.Length, out catsOff); int f; if (all.Length > 2 && int.TryParse(all[2], out f)) Flags = f; } /* HUD-LAY */ try
            {
                var h = t.Split('|'); if (h.Length < 2) return; int.TryParse(h[0], out look); look = Mathf.Clamp(look, 0, Looks_.Length - 1); foreach (var r in h[1].Split(';'))
                {
                    int c = r.IndexOf(':'); if (c < 1 || PartOf(r.Substring(0, c)) == null) continue; var v = Array.ConvertAll(r.Substring(c + 1).Split(','), q => float.Parse(q, CultureInfo.InvariantCulture)); if (v.Length < 6 || Array.Exists(v, q => float.IsNaN(q) || float.IsInfinity(q))) continue;
                    lay[r.Substring(0, c)] = new HudAt { ax = Mathf.Clamp01(v[0]), ay = Mathf.Clamp01(v[1]), x = Mathf.Clamp(v[2], -4000, 4000), y = Mathf.Clamp(v[3], -4000, 4000), s = Mathf.Clamp(v[4], .5f, 2), a = Mathf.Clamp01(v[5]) };
                }
            }
            catch (Exception) { lay = new Dictionary<string, HudAt>(); }
        }
        // HUD-LAY: a class may have an arrangement of its own. Then that one is read and kept, and the common one stays as it is
        static string layFor = "", ownKey = ""; static string ClassNow { get { return Game.I != null && Game.I.hero != null ? Game.I.hero.c.id : ""; } }
        static void LayRead()
        {
            var c = ClassNow; if (lay != null && (ReferenceEquals(c, layFor) || c == layFor || c == "" || In.Robot || Showing)) return; if (lay != null) { undo.Clear(); redo.Clear(); } layFor = c; ownKey = c == "" ? "" : "spire.hud.for." + c; string own = In.Robot || c == "" ? "" : PlayerPrefs.GetString(ownKey, "");
            LayTake(In.Robot ? "" : own != "" ? own : PlayerPrefs.GetString("spire.hud", "") + "#" + PlayerPrefs.GetString("spire.hud.more", "")); planAt = -1; // HUD-LAY
        }
        static bool ClassOwn { get { return ownKey != "" && PlayerPrefs.GetString(ownKey, "") != ""; } set { if (ownKey == "" || In.Robot || Showing || value == ClassOwn) return; if (value) { PlayerPrefs.SetString(ownKey, LayBoth()); PlayerPrefs.Save(); } else { PlayerPrefs.DeleteKey(ownKey); PlayerPrefs.Save(); lay = null; undo.Clear(); redo.Clear(); LayRead(); } } }
        static string LayBoth() { var q = LayText().Split('#'); return q[0] + "#" + q[1]; }
        static void LayKeep() { if (!In.Robot && !Showing) { if (ClassOwn) PlayerPrefs.SetString(ownKey, LayBoth()); else { var q = LayText().Split('#'); PlayerPrefs.SetString("spire.hud", q[0]); PlayerPrefs.SetString("spire.hud.more", q[1]); } PlayerPrefs.Save(); } }
        // HUD-LAY: PartOf is in HudPlaces.cs

        // ---- where a part lies now ----
        static Vector2 Mid(PartH p, out float s, out float a) { LayRead(); HudAt o; if (!lay.TryGetValue(p.id, out o)) return Std(p, out s, out a); /* HUD-LAY */ s = o.s; a = o.a; var r = p.at(); float w = r.width * s / 2, h = r.height * s / 2; return new Vector2(Mathf.Clamp(o.ax * W + o.x, Mathf.Min(w, 40), Mathf.Max(W - w, W - 40)), Mathf.Clamp(o.ay * H + o.y, Mathf.Min(h, 24), H - Mathf.Min(h, 24))); }
        // HUD-LAY: where a part stands that nobody has moved: HudPlan says it, so that nothing lies over another thing. at() is still the measure of what is kept, old arrangements stay as they are
        static Vector2 Std(PartH p, out float s, out float a) { s = a = 1; var m = p.at().center; Reckon(); int k = p.k; if (wish[k] != null) a = wish[k].Clear; if (!HudPlan.On[k] || HudPlan.Kept[k]) return m; s = HudPlan.K[k]; return new Vector2(HudPlan.X[k] + (m.x - HudPlan.DX[k]) * s, HudPlan.Y[k] + (m.y - HudPlan.DY[k]) * s); } // HUD-LAY
        static Rect Now(PartH p) { float s, a; var c = Mid(p, out s, out a); var r = p.at(); return new Rect(c.x - r.width * s / 2, c.y - r.height * s / 2, r.width * s, r.height * s); }
        static void Lay(PartH p, Vector2 c, float s, float a)
        {
            var r = p.at(); s = Mathf.Clamp(s, .5f, 2); a = Mathf.Clamp01(a); c.x = Mathf.Clamp(c.x, 20, W - 20); c.y = Mathf.Clamp(c.y, 12, H - 12); float s0, a0; if ((c - Std(p, out s0, out a0)).sqrMagnitude < 1 && Mathf.Abs(s - s0) < .01f && Mathf.Abs(a - a0) < .01f) /* HUD-LAY */ { lay.Remove(p.id); return; }
            float ax = c.x < W * .34f ? 0 : c.x > W * .66f ? 1 : .5f, ay = c.y < H * .34f ? 0 : c.y > H * .66f ? 1 : .5f; lay[p.id] = new HudAt { ax = ax, ay = ay, x = c.x - ax * W, y = c.y - ay * H, s = s, a = a };
        }
        // the brushes for a part; false when it is faded away altogether
        public static string Mute; /* for measuring: this part is left out */ static bool Put(string id) { if (Mute != null && Mute == id) return false; var p = PartOf(id); Reckon(); if (Arranging ? !HudPlan.On[p.k] : p.k != HudPlan.Chat && Gone(p)) return false; /* HUD-LAY: switched off, or not in the part of the game one arranges */ float s, a; var c = Mid(p, out s, out a); if (p.k == HudPlan.Chat && ChatShut) a = 1; else if (!Arranging) a *= Fresh(p.k); if (a < .02f && !Arranging) return false; var m = p.at().center; Mx.Shift(c - m * s, s, Arranging ? Mathf.Max(a, .12f) : a); Dress(p.k); HudCost.In(id); /* Otto 6/01 */ return true; }
        static void Off() { HudCost.Out(); /* Otto 6/01 */ Undress(); Mx.Unshift(); } // HUD-LAY: Dress, Undress: words and background of the part (HudStyle.cs)

        // ---- ready made ----
        static void Standard(int k)
        {
            lay.Clear(); if (k == 0) { Array.Clear(wish, 0, wish.Length); catsOff = 0; Flags = 31; } else foreach (var w in wish) if (w != null) { w.Size = w.Clear = w.Wide = w.Tall = 1; w.Up = false; w.Row = 0; } planAt = -1; Reckon(); /* HUD-LAY: the standard shows everything again */ if (k == 0) return; Action<string, float, float, float> to = (id, x, y, s) => Lay(PartOf(id), new Vector2(x, y), s, 1);
            if (k == 1) { to("one", Cx, H - 154, 1); to("two", Cx, H - 66, 1); to("move", Cx - 250, H - 108, 1); to("parry", Cx + 250, H - 108, 1); to("food", Cx + 342, H - 108, 1); to("health", Cx - 200, H - 218, 1); to("pet", Cx - 200, H - 262, 1); to("energy", Cx + 200, H - 218, 1); to("breath", Cx, H - 196, 1); }
            else if (k == 4) { to("one", 226, H - 68, 1); to("two", W - 226, H - 68, 1); /* HUD-LAY */ to("health", 224, H - 128, 1); to("pet", 224, H - 172, 1); to("energy", W - 224, H - 128, 1); to("move", 482, H - 70, 1); to("parry", W - 482, H - 70, 1); to("food", W - 576, H - 70, 1); to("breath", Cx, H - 128, 1); /* HUD-LAY: was H - 30, on the discs of a narrow screen */ }
            else { float s = k == 2 ? .78f : 1.2f; foreach (var p in HudParts) { if (p.id == "boss" || p.id == "combo" || p.id == "news") continue; /* HUD-LAY: these step aside by themselves */ float s0, a0; var c = Std(p, out s0, out a0); Vector2 o = p.bar || p.id == "keys" || p.id == "fish" ? new Vector2(Cx, H - 28 /* HUD-LAY: the line at the foot stays free */) : new Vector2(c.x < W * .3f ? 0 : c.x > W * .7f ? W : Cx, c.y < H * .3f || p.id == "quest" ? 0 : c.y); if (k == 3) s = p.bar ? Mathf.Min(1.2f, (W - 80) / 1240) : Mathf.Clamp(W / 1600, 1, 1.2f); Lay(p, o + (c - o) * s, s0 * s, 1); if (k == 3) s = 1.2f; } }
        }

        // ---- the window ----
        static void Remember() { redo.Clear(); /* HUD-LAY */ undo.Push(LayText()); if (undo.Count > 60) { var a = undo.ToArray(); undo.Clear(); for (int i = 39; i >= 0; i--) undo.Push(a[i]); } }
        // HUD-LAY: Chosen, Resize, Nudge and the window are in MenusArrange.cs
        // ---- another key: click a box, press a key ----
        static bool keying; static int keyOf = -1; static string keySaid = "";
        // called before the keys of the window are looked at. True: it was for this
        static bool Keying()
        {
            if (!keying) return false; int c = In.Chat ? 0 : In.AnyKey(); if (MKeys.Down(MKey.Back)) { if (keyOf >= 0) { keyOf = -1; keySaid = ""; } else keying = false; return true; }
            if (keyOf >= 0 && c != 0) { string was = Boxes.Name(keyOf); keySaid = Boxes.Give(keyOf, c); if (Boxes.Name(keyOf) != was) { keyOf = -1; Sfx.Play("tick"); } } return true;
        }
        // the boxes that have a key, where they lie now
        static IEnumerable<KeyValuePair<int, Rect>> KeyBoxes()
        {
            for (int i = 0; i < 10; i++) { var r = SlotRect(i); r.width = r.height = 76; r.x -= 3; r.y -= 3; yield return new KeyValuePair<int, Rect>(i, Lies(PartOf(i < 5 ? "one" : "two"), r)); } // HUD-LAY: the rows may be several
            yield return new KeyValuePair<int, Rect>(Boxes.Move, Now(PartOf("move"))); yield return new KeyValuePair<int, Rect>(Boxes.Parry, Now(PartOf("parry"))); yield return new KeyValuePair<int, Rect>(Boxes.Food, Now(PartOf("food"))); for (int i = 0; i < Boxes.N; i++) yield return new KeyValuePair<int, Rect>(Boxes.First + i, Now(PartOf("box" + i)));
        }
        static void KeyWindow(float tx, float ty, float tw, float th)
        {
            Mx.Plate(tx, ty, tw, th, .96f); float x = tx + 34, y = ty + 24, ww = tw - 68; Mx.Head(x, y, 400, "Change keys", 27, Mx.Cream); if (Mx.Btn(tx + tw - 174, y - 2, 140, 42, "Done", true)) { keying = false; keyOf = -1; return; } if (Mx.Btn(tx + tw - 364, y - 2, 180, 42, "Standard keys", false)) { Boxes.Standard(); keyOf = -1; keySaid = "All keys as they were"; }
            bool on = Mx.Over(tx, ty, tw, th); foreach (var q in KeyBoxes()) { var r = q.Value; bool o = !on && Mx.Over(r.x, r.y, r.width, r.height), me = keyOf == q.Key; Mx.Box(r.x, r.y, r.width, r.height, me ? new Color(1, .84f, .50f, .30f) : new Color(.35f, .65f, .95f, o ? .30f : .08f), 8); Mx.Edge(r.x, r.y, r.width, r.height, me ? Mx.Gold : new Color(.75f, .88f, 1, o ? .95f : .45f), me ? 3 : 1.5f, 8); float w = Mx.CapW(Boxes.Name(q.Key)) + 8; Mx.KeyCap(r.center.x - w / 2, r.center.y - 15, me ? "?" : Boxes.Name(q.Key), 30); if (o && Mx.Click) { Mx.TakeClick(); keyOf = q.Key; keySaid = ""; Sfx.Play("tick", .5f); } }
            Mx.Text(x, y + 76, ww, 40, keyOf >= 0 ? Boxes.Called(keyOf) + ": press a key now" : "Click a box, then press the key you want for it", 23, keyOf >= 0 ? Mx.Gold : Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); Mx.Text(x, y + 124, ww, 56, keySaid != "" ? keySaid : "If another box has that key, the two change places. The side buttons of a mouse work too.", 18, keySaid != "" ? Mx.Mint : Mx.Soft, TextAnchor.MiddleCenter, null, true);
            Mx.Box(Cx - 200, ty + th + 14, 400, 38, new Color(.05f, .11f, .19f, .85f), 10); Mx.Hints(Cx, ty + th + 19, "Click", "choose a box", "Esc", keyOf >= 0 ? "not this one" : "back");
        }
        public static string LayTest() { var s = Now(PartOf("face")); Standard(4); var t = LayText(); LayTake(t); bool same = LayText() == t; Lay(PartOf("face"), new Vector2(W - 210, H - 300), 1.5f, .5f); var r = Now(PartOf("face")); return "kept the same " + same + ", face from " + s + " to " + r; }
        public static void LayPreview(string n) { LayRead(); undo.Clear(); mark = "one"; together = n == "arrange2"; Standard(n == "arrange2" ? 1 : n == "arrange3" ? 4 : 0); look = n == "arrange2" ? 2 : n == "arrange3" ? 1 : 0; if (n == "arrange") { Lay(PartOf("quest"), new Vector2(240, H * .45f), 1.1f, 1); mark = "quest"; } win = n == "arrange" || n == "arrange2" ? SpireTest.Win.Arrange : SpireTest.Win.None; }
        public static void LayClear() { lay = null; look = 0; Array.Clear(wish, 0, wish.Length); catsOff = 0; markCat = -1; /* HUD-LAY */ mark = hudHeld = ""; together = false; }
    }
}
