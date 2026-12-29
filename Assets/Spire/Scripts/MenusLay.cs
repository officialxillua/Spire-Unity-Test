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
        class PartH { public string id, n; public bool bar; public Func<Rect> at; public PartH(string i, string t, bool b, Func<Rect> r) { id = i; n = t; bar = b; at = r; } }
        class HudAt { public float ax, ay, x, y, s = 1, a = 1; }
        const float BarW = 394; static float BarX { get { return Cx - 399.5f; } }
        static readonly PartH[] HudBase = {
            new PartH("face", "Face, level and purse", false, () => new Rect(20, 14, 390, 126)), new PartH("compass", "Compass", false, () => new Rect(Cx - 320, 8, 640, 88)), new PartH("quest", "Quests", false, () => new Rect(W - 426, 270, 410, 196)), new PartH("round", "Small round map", false, () => new Rect(W - 236, 10, 222, 236)),
            new PartH("health", "Health", true, () => new Rect(BarX, H - 160, 388, 30)), new PartH("pet", "Your pet", true, PetPlace), new PartH("energy", "Energy, mana or drink", true, () => new Rect(Cx + 12, H - 160, 388, 30)), new PartH("breath", "Stamina", true, () => new Rect(Cx - 190, H - 129, 380, 16)),
            new PartH("one", "First five abilities", true, () => new Rect(BarX, H - 104, BarW, 72)), new PartH("two", "Second five abilities", true, () => new Rect(BarX + 405, H - 104, BarW, 72)), new PartH("move", "Class move", true, () => new Rect(BarX - 114, H - 110, 80, 80)), new PartH("parry", "Parry", true, () => new Rect(Cx + 433.5f, H - 110, 80, 80)), new PartH("food", "Food and drink", true, () => new Rect(Cx + 529.5f, H - 110, 80, 80)),
            new PartH("combo", "Hit counter", false, () => new Rect(W - 430, H * .60f - 62, 390, 130)), new PartH("boss", "Boss bars", false, () => { float q = Mathf.Min(900, W - 960); return new Rect(Cx - q / 2 - 66, 8, q + 80, 122); }), new PartH("news", "What you picked up", false, () => new Rect(W - 460, H * .40f, 420, 116)), new PartH("fish", "Fishing", false, () => new Rect(Cx - 310, H - 208, 620, 118)), new PartH("keys", "Key hints", false, () => new Rect(Cx - 380, H - 46, 760, 42)) };
        // the ten and what belongs to them, and behind them the boxes somebody added
        static PartH[] hudAll; static PartH[] HudParts { get { if (hudAll == null || hudAll.Length != HudBase.Length + Boxes.N) { var l = new List<PartH>(HudBase); for (int i = 0; i < Boxes.N; i++) { int j = i; l.Add(new PartH("box" + j, "Added box " + (j + 1), true, () => BoxAt(j))); } hudAll = l.ToArray(); } return hudAll; } }
        static Rect BoxAt(int i) { return new Rect(BarX + 1 + 81 * (9 - i), H - 292, 74, 74); }
        static readonly string[] Standards = { "Standard", "Two rows", "Small", "Large", "Corners" }, Looks_ = { "Glass", "Slim", "Blocks" };
        static Dictionary<string, HudAt> lay; static int look; static bool together; static string hudHeld = "", mark = ""; static Vector2 hudGrab; static readonly Stack<string> undo = new Stack<string>(); static float guideX = -1, guideY = -1;
        static bool Arranging { get { return win == SpireTest.Win.Arrange; } }

        // ---- kept as one line of text ----
        static string LayText() { var b = new System.Text.StringBuilder(look + "|"); foreach (var q in lay) b.Append(string.Format(CultureInfo.InvariantCulture, "{0}:{1},{2},{3:0.#},{4:0.#},{5:0.##},{6:0.##};", q.Key, q.Value.ax, q.Value.ay, q.Value.x, q.Value.y, q.Value.s, q.Value.a)); return b.ToString(); }
        static void LayTake(string t)
        {
            lay = new Dictionary<string, HudAt>(); look = 0; try
            {
                var h = t.Split('|'); if (h.Length < 2) return; int.TryParse(h[0], out look); look = Mathf.Clamp(look, 0, Looks_.Length - 1); foreach (var r in h[1].Split(';'))
                {
                    int c = r.IndexOf(':'); if (c < 1 || PartOf(r.Substring(0, c)) == null) continue; var v = Array.ConvertAll(r.Substring(c + 1).Split(','), q => float.Parse(q, CultureInfo.InvariantCulture)); if (v.Length < 6 || Array.Exists(v, q => float.IsNaN(q) || float.IsInfinity(q))) continue;
                    lay[r.Substring(0, c)] = new HudAt { ax = Mathf.Clamp01(v[0]), ay = Mathf.Clamp01(v[1]), x = Mathf.Clamp(v[2], -4000, 4000), y = Mathf.Clamp(v[3], -4000, 4000), s = Mathf.Clamp(v[4], .5f, 2), a = Mathf.Clamp01(v[5]) };
                }
            }
            catch (Exception) { lay = new Dictionary<string, HudAt>(); }
        }
        static void LayRead() { if (lay == null) LayTake(In.Robot ? "" : PlayerPrefs.GetString("spire.hud", "")); }
        static void LayKeep() { if (!In.Robot && !Showing) { PlayerPrefs.SetString("spire.hud", LayText()); PlayerPrefs.Save(); } }
        static PartH PartOf(string id) { return Array.Find(HudParts, q => q.id == id); }

        // ---- where a part lies now ----
        static Vector2 Mid(PartH p, out float s, out float a) { LayRead(); HudAt o; if (!lay.TryGetValue(p.id, out o)) { s = a = 1; return p.at().center; } s = o.s; a = o.a; var r = p.at(); float w = r.width * s / 2, h = r.height * s / 2; return new Vector2(Mathf.Clamp(o.ax * W + o.x, Mathf.Min(w, 40), Mathf.Max(W - w, W - 40)), Mathf.Clamp(o.ay * H + o.y, Mathf.Min(h, 24), H - Mathf.Min(h, 24))); }
        static Rect Now(PartH p) { float s, a; var c = Mid(p, out s, out a); var r = p.at(); return new Rect(c.x - r.width * s / 2, c.y - r.height * s / 2, r.width * s, r.height * s); }
        static void Lay(PartH p, Vector2 c, float s, float a)
        {
            var r = p.at(); s = Mathf.Clamp(s, .5f, 2); a = Mathf.Clamp01(a); c.x = Mathf.Clamp(c.x, 20, W - 20); c.y = Mathf.Clamp(c.y, 12, H - 12); if ((c - r.center).sqrMagnitude < 1 && Mathf.Abs(s - 1) < .01f && a > .99f) { lay.Remove(p.id); return; }
            float ax = c.x < W * .34f ? 0 : c.x > W * .66f ? 1 : .5f, ay = c.y < H * .34f ? 0 : c.y > H * .66f ? 1 : .5f; lay[p.id] = new HudAt { ax = ax, ay = ay, x = c.x - ax * W, y = c.y - ay * H, s = s, a = a };
        }
        // the brushes for a part; false when it is faded away altogether
        public static string Mute; /* for measuring: this part is left out */ static bool Put(string id) { if (Mute != null && Mute == id) return false; var p = PartOf(id); float s, a; var c = Mid(p, out s, out a); if (a < .02f && !Arranging) return false; var m = p.at().center; Mx.Shift(c - m * s, s, Arranging ? Mathf.Max(a, .12f) : a); return true; }
        static void Off() { Mx.Unshift(); }

        // ---- ready made ----
        static void Standard(int k)
        {
            lay.Clear(); if (k == 0) return; Action<string, float, float, float> to = (id, x, y, s) => Lay(PartOf(id), new Vector2(x, y), s, 1);
            if (k == 1) { to("one", Cx, H - 154, 1); to("two", Cx, H - 66, 1); to("move", Cx - 250, H - 108, 1); to("parry", Cx + 250, H - 108, 1); to("food", Cx + 342, H - 108, 1); to("health", Cx - 200, H - 218, 1); to("pet", Cx - 200, H - 262, 1); to("energy", Cx + 200, H - 218, 1); to("breath", Cx, H - 196, 1); }
            else if (k == 4) { to("one", 226, H - 66, 1); to("two", W - 226, H - 66, 1); to("health", 224, H - 128, 1); to("pet", 224, H - 172, 1); to("energy", W - 224, H - 128, 1); to("move", 482, H - 70, 1); to("parry", W - 482, H - 70, 1); to("food", W - 576, H - 70, 1); to("breath", Cx, H - 30, 1); }
            else { float s = k == 2 ? .78f : 1.2f; foreach (var p in HudParts) { var r = p.at(); var c = r.center; Vector2 o = p.bar || p.id == "keys" || p.id == "fish" ? new Vector2(Cx, H) : new Vector2(c.x < W * .3f ? 0 : c.x > W * .7f ? W : Cx, c.y < H * .3f ? 0 : c.y); if (k == 3 && p.bar) s = Mathf.Min(1.2f, (W - 80) / 1240); Lay(p, o + (c - o) * s, s, 1); if (k == 3) s = 1.2f; } }
        }

        // ---- the window ----
        static void Remember() { undo.Push(LayText()); if (undo.Count > 60) { var a = undo.ToArray(); undo.Clear(); for (int i = 39; i >= 0; i--) undo.Push(a[i]); } }
        static List<PartH> Chosen() { var l = new List<PartH>(); var p = PartOf(mark); if (p == null) return l; if (together && p.bar) foreach (var q in HudParts) { if (q.bar) l.Add(q); } else l.Add(p); return l; }
        static void Resize(float s, float a) { var l = Chosen(); if (l.Count == 0) return; float s0, a0; Mid(PartOf(mark), out s0, out a0); var o = Vector2.zero; foreach (var p in l) o += Now(p).center; o /= l.Count; float k = s / s0; foreach (var p in l) { float ps, pa; var c = Mid(p, out ps, out pa); Lay(p, o + (c - o) * k, ps * k, a); } }
        static void Nudge(Vector2 d) { if (Chosen().Count == 0) return; Remember(); foreach (var p in Chosen()) { float s, a; var c = Mid(p, out s, out a); Lay(p, c + d, s, a); } LayKeep(); }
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
            for (int i = 0; i < 10; i++) { var r = Now(PartOf(i < 5 ? "one" : "two")); float w = r.width / 5; yield return new KeyValuePair<int, Rect>(i, new Rect(r.x + i % 5 * w, r.y, w, r.height)); }
            yield return new KeyValuePair<int, Rect>(Boxes.Move, Now(PartOf("move"))); yield return new KeyValuePair<int, Rect>(Boxes.Parry, Now(PartOf("parry"))); yield return new KeyValuePair<int, Rect>(Boxes.Food, Now(PartOf("food"))); for (int i = 0; i < Boxes.N; i++) yield return new KeyValuePair<int, Rect>(Boxes.First + i, Now(PartOf("box" + i)));
        }
        static void KeyWindow(float tx, float ty, float tw, float th)
        {
            Mx.Plate(tx, ty, tw, th, .96f); float x = tx + 34, y = ty + 24, ww = tw - 68; Mx.Head(x, y, 400, "Change keys", 27, Mx.Cream); if (Mx.Btn(tx + tw - 174, y - 2, 140, 42, "Done", true)) { keying = false; keyOf = -1; return; } if (Mx.Btn(tx + tw - 364, y - 2, 180, 42, "Standard keys", false)) { Boxes.Standard(); keyOf = -1; keySaid = "All keys as they were"; }
            bool on = Mx.Over(tx, ty, tw, th); foreach (var q in KeyBoxes()) { var r = q.Value; bool o = !on && Mx.Over(r.x, r.y, r.width, r.height), me = keyOf == q.Key; Mx.Box(r.x, r.y, r.width, r.height, me ? new Color(1, .84f, .50f, .30f) : new Color(.35f, .65f, .95f, o ? .30f : .08f), 8); Mx.Edge(r.x, r.y, r.width, r.height, me ? Mx.Gold : new Color(.75f, .88f, 1, o ? .95f : .45f), me ? 3 : 1.5f, 8); float w = Mx.CapW(Boxes.Name(q.Key)) + 8; Mx.KeyCap(r.center.x - w / 2, r.center.y - 15, me ? "?" : Boxes.Name(q.Key), 30); if (o && Mx.Click) { Mx.TakeClick(); keyOf = q.Key; keySaid = ""; Sfx.Play("tick", .5f); } }
            Mx.Text(x, y + 76, ww, 40, keyOf >= 0 ? Boxes.Called(keyOf) + ": press a key now" : "Click a box, then press the key you want for it", 23, keyOf >= 0 ? Mx.Gold : Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); Mx.Text(x, y + 124, ww, 56, keySaid != "" ? keySaid : "If another box has that key, the two change places. The side buttons of a mouse work too.", 18, keySaid != "" ? Mx.Mint : Mx.Soft, TextAnchor.MiddleCenter, null, true);
            Mx.Box(Cx - 200, ty + th + 14, 400, 38, new Color(.05f, .11f, .19f, .85f), 10); Mx.Hints(Cx, ty + th + 19, "Click", "choose a box", "Esc", keyOf >= 0 ? "not this one" : "back");
        }
        static float sizeV, solidV; static bool sliding;
        static void Arrange_()
        {
            Playing_(); Mx.A = 1; float k = Set.Hud / 100; if (k != 1) Mx.Size(k); Mx.Box(0, 0, W, H, new Color(.03f, .07f, .13f, .28f)); Mx.Box(Cx - .5f, 0, 1, H, new Color(1, 1, 1, .10f)); Mx.Box(0, H / 2 - .5f, W, 1, new Color(1, 1, 1, .10f)); if (guideX >= 0) Mx.Box(guideX - 1, 0, 2, H, Mx.Of(Mx.Gold, .8f)); if (guideY >= 0) Mx.Box(0, guideY - 1, W, 2, Mx.Of(Mx.Gold, .8f));
            var ch = Chosen(); PartH over = null; float small = 1e9f; float tw = 700, th = 358, tx = Cx - tw / 2, ty = H * .5f - th / 2 - 40; bool onTool = Mx.Over(tx, ty, tw, th); if (keying) { hudHeld = ""; KeyWindow(tx, ty, tw, th); if (k != 1) Mx.Size(1 / k); return; }
            if (hudHeld == "" && !onTool) foreach (var p in HudParts) { var r = Now(p); if (Mx.Over(r.x, r.y, r.width, r.height) && r.width * r.height < small) { small = r.width * r.height; over = p; } }
            foreach (var p in HudParts) { var r = Now(p); bool on = ch.Contains(p), o = over == p; float s, a; Mid(p, out s, out a); Mx.Box(r.x, r.y, r.width, r.height, on ? new Color(1, .84f, .50f, .14f) : new Color(.35f, .65f, .95f, o ? .20f : .08f), 8); Mx.Edge(r.x, r.y, r.width, r.height, on ? Mx.Gold : new Color(.75f, .88f, 1, o ? .95f : .45f), on ? 3 : 1.5f, 8); if (o || on || !Seen(p.id)) { float w = Mathf.Min(Mx.Wide(p.n, 17, Mx.Bold) + 20, 300), Y = r.height > 60 ? r.center.y - 14 : r.y - 30; if (Y < 2) Y = r.yMax + 2; Mx.Box(r.center.x - w / 2, Y, w, 28, new Color(.05f, .11f, .19f, .92f), 7); Mx.Text(r.center.x - w / 2 + 6, Y - 1, w - 12, 28, p.n + (a < .02f ? " (hidden)" : ""), 17, on ? Mx.Gold : Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); } }
            // the tools, in the middle where nothing of the screen lies
            Mx.Plate(tx, ty, tw, th, .96f); float x = tx + 34, y = ty + 24, ww = tw - 68; Mx.Head(x, y, 400, "Arrange the screen", 27, Mx.Cream); if (Mx.Btn(tx + tw - 174, y - 2, 140, 42, "Done", true)) { Close(); return; } if (Mx.Btn(tx + tw - 324, y - 2, 140, 42, "Undo", false, undo.Count > 0)) { LayTake(undo.Pop()); LayKeep(); }
            y += 58; int c = Mx.Chips(x, y, ww, Standards, -1, 40); if (c >= 0) { Remember(); Standard(c); LayKeep(); } y += 56; Mx.Text(x, y, 110, 38, "Bars", 19, Mx.Soft, TextAnchor.MiddleLeft, Mx.Bold); c = Mx.Chips(x + 70, y, 270, Looks_, look, 38); if (c >= 0) { Remember(); look = c; LayKeep(); } Mx.Text(x + 350, y, 196, 38, "Move the bar as one", 18, Mx.Soft, TextAnchor.MiddleRight); if (Mx.Switch(x + ww - 78, y, together)) together = !together; y += 56;
            { float bw = (ww - 14) / 2; if (Mx.Btn(x, y, bw, 42, Boxes.N < Boxes.Most ? "Add an ability box" : "No room for more boxes", false, Boxes.N < Boxes.Most, 19)) { if (Boxes.Add()) { mark = "box" + (Boxes.N - 1); lay.Remove(mark); together = false; Say("Drag it where you want it. Put an ability in it under Skills"); } } if (Mx.Btn(x + bw + 14, y, bw, 42, "Change keys", false, true, 19)) { keying = true; keyOf = -1; keySaid = ""; } y += 58; }
            var m = PartOf(mark); if (m == null) Mx.Text(x, y + 6, ww, 60, "Drag any part to move it. Roll the wheel over it to make it larger or smaller.", 20, Mx.Cream, TextAnchor.MiddleCenter, null, true);
            else
            {
                float s, a; Mid(m, out s, out a); if (!sliding) { sizeV = s * 100; solidV = a * 100; } Mx.Text(x, y, 230, 34, together && m.bar ? "The whole bar" : m.n, 20, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); if (Mx.Btn(x, y + 40, 150, 38, "Put back", false, lay.ContainsKey(m.id), 18)) { Remember(); foreach (var p in ch) lay.Remove(p.id); LayKeep(); } if (m.id.StartsWith("box") && Mx.Btn(x + 160, y + 40, 66, 38, "Delete", false, true, 16)) { int gone = int.Parse(m.id.Substring(3)); for (int i = gone; i < Boxes.N; i++) { HudAt at; if (lay.TryGetValue("box" + (i + 1), out at)) lay["box" + i] = at; else lay.Remove("box" + i); } Boxes.Remove(gone); undo.Clear(); mark = ""; LayKeep(); return; }
                bool was_ = sliding; string before = LayText(); Mx.Text(x + 236, y, 80, 36, "Size", 18, Mx.Soft, TextAnchor.MiddleLeft); bool b1 = Mx.Slide(901, x + 316, y, 230, ref sizeV, 50, 200, 5); Mx.Text(x + ww - 70, y, 70, 36, Mathf.RoundToInt(sizeV) + "%", 18, Mx.Cream, TextAnchor.MiddleRight, Mx.Bold); Mx.Text(x + 236, y + 42, 80, 36, "Solid", 18, Mx.Soft, TextAnchor.MiddleLeft); bool b2 = Mx.Slide(902, x + 316, y + 42, 230, ref solidV, 0, 100, 5); Mx.Text(x + ww - 70, y + 42, 70, 36, solidV < 1 ? "hidden" : Mathf.RoundToInt(solidV) + "%", 18, Mx.Cream, TextAnchor.MiddleRight, Mx.Bold); sliding = Mx.Dragging; if (sliding && !was_) undo.Push(before); if (b1 || b2) Resize(sizeV / 100, solidV / 100); if (was_ && !sliding) LayKeep();
            }
            // the hand
            if (over != null) { float q = Mx.Wheel(0, 0, W, H); if (q != 0) { Remember(); mark = over.id; float s, a; Mid(over, out s, out a); Resize(Mathf.Clamp(s + .05f * Mathf.Sign(q), .5f, 2), a); LayKeep(); } }
            if (hudHeld == "" && !onTool && Mx.Click) { Mx.TakeClick(); if (over != null) { mark = hudHeld = over.id; hudGrab = Mx.Mouse - Now(over).center; Remember(); Sfx.Play("tick", .5f); } else mark = ""; }
            guideX = guideY = -1; if (hudHeld != "")
            {
                var p = PartOf(hudHeld); var r = Now(p); var to = Mx.Mouse - hudGrab; float hw = r.width / 2, hh = r.height / 2; if (!MKeys.Fine)
                {
                    var X = new List<float> { Cx }; var Y = new List<float> { H / 2 }; if (Mathf.Abs(to.x - hw - 16) < 9) { to.x = hw + 16; guideX = 16; } else if (Mathf.Abs(to.x + hw - W + 16) < 9) { to.x = W - 16 - hw; guideX = W - 16; } if (Mathf.Abs(to.y - hh - 12) < 9) { to.y = hh + 12; guideY = 12; } else if (Mathf.Abs(to.y + hh - H + 12) < 9) { to.y = H - 12 - hh; guideY = H - 12; }
                    foreach (var q in HudParts) if (!ch.Contains(q) && q != p) { var z = Now(q).center; X.Add(z.x); Y.Add(z.y); } if (guideX < 0) foreach (var v in X) if (Mathf.Abs(to.x - v) < 7) { to.x = v; guideX = v; break; } if (guideY < 0) foreach (var v in Y) if (Mathf.Abs(to.y - v) < 7) { to.y = v; guideY = v; break; }
                }
                var d = to - r.center; if (d.sqrMagnitude > .01f) foreach (var q in Chosen()) { float s, a; var z = Mid(q, out s, out a); Lay(q, z + d, s, a); } if (!Mx.Held) { hudHeld = ""; guideX = guideY = -1; LayKeep(); }
            }
            Mx.Box(Cx - 330, ty + th + 14, 660, 38, new Color(.05f, .11f, .19f, .85f), 10); Mx.Hints(Cx, ty + th + 19, "Drag", "move", "Wheel", "size", "Arrows", "a little", "Alt", "no snapping", "U", "done"); if (k != 1) Mx.Size(1 / k);
        }
        // is there something to see of this part just now, or does only its box stand for it
        static bool Seen(string id) { switch (id) { case "combo": return P.comboN > 2; case "boss": return Fight.Boss != null; case "news": return Bag.News.Count > 0; case "fish": return true; case "quest": return Quests.Followed != null; case "keys": return Set.Hints; case "round": return Set.Round; case "food": return Bag.Quick != null; case "pet": return P.c.id == WarlockWays.Cls; } return true; }
        public static string LayTest() { var s = Now(PartOf("face")); Standard(4); var t = LayText(); LayTake(t); bool same = LayText() == t; Lay(PartOf("face"), new Vector2(W - 210, H - 300), 1.5f, .5f); var r = Now(PartOf("face")); return "kept the same " + same + ", face from " + s + " to " + r; }
        public static void LayPreview(string n) { LayRead(); undo.Clear(); mark = "one"; together = n == "arrange2"; Standard(n == "arrange2" ? 1 : n == "arrange3" ? 4 : 0); look = n == "arrange2" ? 2 : n == "arrange3" ? 1 : 0; if (n == "arrange") { Lay(PartOf("quest"), new Vector2(240, H * .45f), 1.1f, 1); mark = "quest"; } win = n == "arrange" || n == "arrange2" ? SpireTest.Win.Arrange : SpireTest.Win.None; }
        public static void LayClear() { lay = null; look = 0; mark = hudHeld = ""; together = false; }
    }
}
