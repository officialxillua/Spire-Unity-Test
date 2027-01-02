// The window for arranging the screen (U). On its left a list of everything that is on the screen, in categories that open and close, each with a switch; on its right what can be set for the one that is chosen.
// A click in the list lights the part up on the screen, a click on the screen finds it in the list. Where a part goes and what is kept of it: MenusLay.cs, HudPlaces.cs, HudWish.cs. By Iris.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        // ---- the categories ----
        class HudCat { public string n, sign; public string[] ids; public HudCat(string a, string s, params string[] q) { n = a; sign = s; ids = q; } }
        static readonly HudCat[] Cats = {
            new HudCat("You", "hero", "face", "buffs", "health", "energy", "breath"), new HudCat("Abilities", "skills", "one", "two", "move", "parry", "food"), new HudCat("Pets", "paw", "pet", "petsign", "petpick", "wpets"),
            new HudCat("Fight", "swords", "combo", "boss", "floor", "wpops", "wbars", "wlock", "waim", "wred"), new HudCat("Quests and finds", "quest", "quest", "news", "reward"), new HudCat("Map and compass", "map", "round", "compass"),
            new HudCat("Other players", "people", "chat", "server", "wnames", "wwords"), new HudCat("Hints and messages", "chat", "prompt", "note", "say", "keys", "craft", "fish", "house"), new HudCat("Info", "gear", "frame", "wcrew", "tests") };
        static readonly Func<Rect> Nowhere = () => new Rect(0, 0, 0, 0);
        // drawn over figures in the world, or round the whole screen: size, strength and a switch, but no place
        static readonly PartH[] HudWorld = { new PartH("wnames", "Names of players", false, Nowhere), new PartH("wwords", "Speech bubbles", false, Nowhere), new PartH("wcrew", "Names of the agents", false, Nowhere), new PartH("wpops", "Damage numbers", false, Nowhere), new PartH("wbars", "Bars over enemies", false, Nowhere), new PartH("wpets", "Bars over pets", false, Nowhere), new PartH("wlock", "Mark on your target", false, Nowhere), new PartH("waim", "Cross for aiming", false, Nowhere), new PartH("wred", "Red edge when you are hit", false, Nowhere) };
        static readonly PartH[] partAt = new PartH[HudPlan.All]; static Dictionary<string, PartH> partBy; static PartH[] partOf;
        static PartH PartOf(string id)
        {
            var all = HudParts; if (partBy == null || partOf != all) { partOf = all; partBy = new Dictionary<string, PartH>(); Array.Clear(partAt, 0, partAt.Length); foreach (var l in new[] { all, HudMore, HudWorld }) foreach (var p in l) { partBy[p.id] = p; if (p.k >= 0) partAt[p.k] = p; p.cat = p.id.StartsWith("box") ? 1 : Array.FindIndex(Cats, c => Array.IndexOf(c.ids, p.id) >= 0); } }
            PartH q; return id != null && partBy.TryGetValue(id, out q) ? q : null;
        }

        // ---- shown or not ----
        static readonly HudWish[] wish = new HudWish[HudPlan.All]; static int catsOff;
        static HudWish Wish(int k) { return wish[k] ?? (wish[k] = new HudWish()); }
        // five parts have a switch in the settings as well. It is the same switch
        static bool Own(PartH p) { switch (p.k) { case HudPlan.Round: return SpireTest.Set.Round; case HudPlan.Keys: return SpireTest.Set.Hints; case HudPlan.Frame: return SpireTest.Set.Fps; case HudPlan.WPops: return SpireTest.Set.Numbers; case HudPlan.WNames: return SpireTest.Set.Names; } var w = wish[p.k]; return w == null || w.When != HudWish.Never; }
        static void Own(PartH p, bool on) { switch (p.k) { case HudPlan.Round: SpireTest.Set.Round = on; break; case HudPlan.Keys: SpireTest.Set.Hints = on; break; case HudPlan.Frame: SpireTest.Set.Fps = on; break; case HudPlan.WPops: SpireTest.Set.Numbers = on; break; case HudPlan.WNames: SpireTest.Set.Names = on; break; default: Wish(p.k).When = on ? HudWish.Always : HudWish.Never; return; } SpireTest.Set.Apply(); }
        static bool Hidden(PartH p) { return p.cat >= 0 && (catsOff >> p.cat & 1) == 1 || !Own(p); }
        static int Flags { get { return (SpireTest.Set.Round ? 1 : 0) | (SpireTest.Set.Hints ? 2 : 0) | (SpireTest.Set.Fps ? 4 : 0) | (SpireTest.Set.Numbers ? 8 : 0) | (SpireTest.Set.Names ? 16 : 0); } set { if (value == Flags || Showing) return; SpireTest.Set.Round = (value & 1) != 0; SpireTest.Set.Hints = (value & 2) != 0; SpireTest.Set.Fps = (value & 4) != 0; SpireTest.Set.Numbers = (value & 8) != 0; SpireTest.Set.Names = (value & 16) != 0; SpireTest.Set.Apply(); } }
        // nobody should lose these by accident
        static string Dear(PartH p) { return p.k == HudPlan.Health ? "Without your health bar you do not see how badly you are hurt." : p.k == HudPlan.Prompt ? "Without this sign you do not see where E does something: doors, people, things to take." : null; }

        // ---- over figures: asked by whoever draws them ----
        /// is this shown at all, how large, how clear. k: one of the W numbers of HudPlan
        public static bool WOn(int k) { LayRead(); var p = partAt[k]; if (p == null) { PartOf("wnames"); p = partAt[k]; } return !Hidden(p) && (Game.I == null || Game.I.hero == null || Fresh(k) > 0) && (wish[k] == null || wish[k].Clear > .02f); }
        public static float WSize(int k) { return wish[k] == null ? 1 : wish[k].Size; } public static float WClear(int k) { return wish[k] == null ? 1 : wish[k].Clear; }
        /// the brushes larger or smaller round a point; gives back the matrix to put on again afterwards
        public static Matrix4x4 WAt(int k, float x, float y) { var m = GUI.matrix; float s = WSize(k); if (s != 1) GUI.matrix = m * Matrix4x4.TRS(new Vector3(x * (1 - s), y * (1 - s), 0), Quaternion.identity, new Vector3(s, s, 1)); return m; }

        // ---- the chosen ----
        static int markCat = -1, scene; static readonly bool[] openCat = new bool[9]; static string hot = "", hideAsk = ""; static bool findIt; static Vector2 toolAt = new Vector2(-1, -1), toolGrab; static bool toolHeld; static int listTop; static bool sliding; static readonly Stack<string> redo = new Stack<string>(); static int tab_, snap = -1, codeZ, codeY, keepTop; static string layName = "", askGone = ""; static readonly bool[] clash = new bool[HudPlan.N];
        const float ToolW = 800, ToolH = 668; static readonly string[] Scenes = { "In the city", "Fight outside", "In the Spire" }; static readonly int[] SceneBit = { 1, 4, 2 };
        static bool Chosen(PartH p) { return markCat >= 0 ? p.cat == markCat : p.id == mark || together && p.bar && Bar(mark); }
        static bool Bar(string id) { var p = PartOf(id); return p != null && p.bar; }
        static bool World(PartH p) { return p.k >= HudPlan.N; }
        // is it one of those that can be seen in the part of the game one arranges just now
        static bool Here(PartH p) { return !World(p) && (HudPlan.When(p.k) & SceneBit[scene]) != 0; }
        static bool Fits(PartH p) { return p.k != HudPlan.Pet && p.k != HudPlan.PetSign && p.k != HudPlan.PetPick || P.c.id == WarlockWays.Cls || p.k == HudPlan.PetSign && LittleFox.Out; }
        static List<PartH> Of(int cat) { PartOf("face"); var l = new List<PartH>(); foreach (var id in Cats[cat].ids) { if (id == "tests" && !BeboWalk.Out || id == "wcrew" && !Dev.Allowed) continue; l.Add(PartOf(id)); } if (cat == 1) for (int i = 0; i < Boxes.N; i++) { var p = PartOf("box" + i); if (p != null) l.Add(p); } return l; }
        static List<PartH> Chosen() { var l = new List<PartH>(); if (markCat >= 0) return Of(markCat); var m = PartOf(mark); if (m == null) return l; if (together && m.bar) foreach (var q in HudParts) { if (q.bar && HudPlan.On[q.k]) l.Add(q); } if (!l.Contains(m)) l.Add(m); return l; }
        static float SizeOf(PartH p) { HudAt o; return lay.TryGetValue(p.id, out o) ? o.s : wish[p.k] == null ? 1 : wish[p.k].Size; }
        static float ClearOf(PartH p) { HudAt o; return lay.TryGetValue(p.id, out o) ? o.a : wish[p.k] == null ? 1 : wish[p.k].Clear; }
        static float Least(PartH p) { return Dear(p) != null ? .15f : 0; }
        // size and strength. The bar grows as one thing round its middle, everything else where it stands
        static void Resize(float s, float a)
        {
            var l = Chosen(); if (l.Count == 0) return; s = Mathf.Clamp(s, .5f, 2); var bars = l.Count > 1 ? l.FindAll(q => q.bar && HudPlan.On[q.k]) : new List<PartH>(); if (bars.Count > 1)
            {
                float s0 = SizeOf(bars[0]), a0; var o = Vector2.zero; foreach (var p in bars) o += Mid(p, out a0, out a0); o /= bars.Count; float k = s / s0; if (Mathf.Abs(k - 1) > .001f) { var at = new List<KeyValuePair<Vector2, float>>(); foreach (var p in bars) { float ps, pa; var c = Mid(p, out ps, out pa); at.Add(new KeyValuePair<Vector2, float>(c, ps)); } for (int i = 0; i < bars.Count; i++) Lay(bars[i], o + (at[i].Key - o) * k, at[i].Value * k, Mathf.Max(a, Least(bars[i]))); }
            }
            foreach (var p in l) { HudAt q; float b = Mathf.Max(a, Least(p)); bool grown = bars.Count > 1 && bars.Contains(p); if (lay.TryGetValue(p.id, out q)) { q.a = b; if (!grown) q.s = s; } else { var w = Wish(p.k); w.Clear = b; if (!grown) w.Size = s; } }
        }
        static void Shift(Vector2 d) { foreach (var p in Chosen()) { if (!HudPlan.On[p.k < HudPlan.N ? p.k : 0] || World(p)) continue; float s, a; var c = Mid(p, out s, out a); Lay(p, c + d, s, a); } }
        static void Nudge(Vector2 d) { if (Chosen().Count == 0) return; Remember(); Shift(d); LayKeep(); }
        static void PutBack() { Remember(); foreach (var p in Chosen()) { lay.Remove(p.id); int w = wish[p.k] == null ? 0 : wish[p.k].When; wish[p.k] = null; if (w == HudWish.Never) Wish(p.k).When = w; } LayKeep(); }
        static void Choose(string id) { tab_ = 0; mark = id; markCat = -1; hideAsk = ""; var p = PartOf(id); if (p == null) return; if (p.cat >= 0) openCat[p.cat] = true; findIt = true; if (!World(p) && !Here(p)) for (int i = 0; i < 3; i++) { int j = i; if ((HudPlan.When(p.k) & SceneBit[j]) != 0) { scene = j; break; } } }
        static void Switch(PartH p, bool on) { if (!on && Dear(p) != null && hideAsk != p.id) { Choose(p.id); hideAsk = p.id; return; } hideAsk = ""; Remember(); Own(p, on); if (on && p.cat >= 0) catsOff &= ~(1 << p.cat); LayKeep(); }
        static void Switch(int cat, bool on)
        {
            if (!on && hideAsk != "cat" + cat) foreach (var p in Of(cat)) if (Dear(p) != null && Own(p)) { tab_ = 0; markCat = cat; mark = ""; hideAsk = "cat" + cat; return; }
            hideAsk = ""; Remember(); if (on) catsOff &= ~(1 << cat); else catsOff |= 1 << cat; LayKeep();
        }
        /// called when the window opens: the part of the game one is in
        static void ArrangeOpen() { tab_ = 0; askGone = ""; scene = P.peace ? 0 : Game.Now == Mode.City ? 1 : 2; hideAsk = ""; hot = ""; }

        // ---- the keys of the window (from Menus.Tick) ----
        static void ArrangeKeys()
        {
            if (Keying()) return; if (MKeys.Down(MKey.Back) && hideAsk != "") { hideAsk = ""; return; } if (MKeys.Down(MKey.Back) || MKeys.Down(MKey.Arrange) || MKeys.Down(MKey.Menu)) { hudHeld = ""; Close(); return; }
            if (MKeys.Down(MKey.Up)) Nudge(new Vector2(0, -3)); if (MKeys.Down(MKey.Down)) Nudge(new Vector2(0, 3)); if (MKeys.Down(MKey.Left)) Nudge(new Vector2(-3, 0)); if (MKeys.Down(MKey.Right)) Nudge(new Vector2(3, 0));
            int by = MKeys.Down(MKey.Next) ? 1 : MKeys.Down(MKey.Prev) ? -1 : 0; if (by != 0) { var l = new List<string>(); for (int c = 0; c < Cats.Length; c++) foreach (var p in Of(c)) l.Add(p.id); int i = markCat >= 0 ? l.IndexOf(Of(markCat)[0].id) - (by > 0 ? 1 : 0) : l.IndexOf(mark); Choose(l[((i < 0 && by < 0 ? 0 : i) + by + l.Count) % l.Count]); Sfx.Play("tick", .4f); }
            if (codeZ == 0) { codeZ = In.KeyOf("Z"); codeY = In.KeyOf("Y"); } if (In.Code(codeZ)) Undo_(); else if (In.Code(codeY)) Redo_();
            if (MKeys.Down(MKey.Ok)) { if (markCat >= 0) Switch(markCat, (catsOff >> markCat & 1) == 1); else { var p = PartOf(mark); if (p != null) Switch(p, Hidden(p)); } }
            float z = MKeys.Down(MKey.Walk) ? .05f : MKeys.Down(MKey.Mute) ? -.05f : 0; if (z != 0) { var l = Chosen(); if (l.Count > 0) { Remember(); Resize(SizeOf(l[0]) + z, ClearOf(l[0])); LayKeep(); } }
        }

        // ---- the picture ----
        static Rect Real(PartH p) { int k = p.k; return new Rect(HudPlan.X[k], HudPlan.Y[k], HudPlan.DW[k] * HudPlan.K[k], HudPlan.DH[k] * HudPlan.K[k]); }
        static void Arrange_()
        {
            Playing_(); Mx.A = 1; float k = HudS; if (toolAt.x < 0) toolAt = new Vector2((W - ToolW) / 2, (H - ToolH) / 2 - 20); toolAt.x = Mathf.Clamp(toolAt.x, 0, W - ToolW); toolAt.y = Mathf.Clamp(toolAt.y, 0, H - ToolH); bool onTool = Mx.Over(toolAt.x, toolAt.y, ToolW, ToolH) || toolHeld; Large(k); Mx.Box(0, 0, W, H, new Color(.03f, .07f, .13f, .28f)); Mx.Box(Cx - .5f, 0, 1, H, new Color(1, 1, 1, .10f)); Mx.Box(0, H / 2 - .5f, W, 1, new Color(1, 1, 1, .10f)); if (guideX >= 0) Mx.Box(guideX - 1, 0, 2, H, Mx.Of(Mx.Gold, .8f)); if (guideY >= 0) Mx.Box(0, guideY - 1, W, 2, Mx.Of(Mx.Gold, .8f));
            if (keying) { hudHeld = ""; KeyWindow(Cx - 350, H * .5f - 219, 700, 358); Large(1 / k); return; }
            if (hudHeld != "" && Snap == 2 && !MKeys.Fine) { for (float g = 100; g < W; g += 100) Mx.Box(g, 0, 1, H, new Color(1, 1, 1, .10f)); for (float g = 100; g < H; g += 100) Mx.Box(0, g, W, 1, new Color(1, 1, 1, .10f)); } for (int i = 0; i < HudPlan.N; i++) clash[i] = HudPlan.Clash(i);
            PartH over = null; float small = 1e9f; if (hudHeld == "" && !onTool) for (int i = 0; i < HudPlan.N; i++) { var p = partAt[i]; if (p == null || !HudPlan.On[i]) continue; var r = Real(p); if (Mx.Over(r.x, r.y, r.width, r.height) && r.width * r.height < small) { small = r.width * r.height; over = p; } }
            for (int i = 0; i < HudPlan.N; i++)
            {
                var p = partAt[i]; if (p == null || !HudPlan.On[i]) continue; var r = Real(p); bool on = Chosen(p), o = over == p || hot == p.id || hot == "cat" + p.cat, off = Hidden(p); Mx.Box(r.x, r.y, r.width, r.height, on ? new Color(1, .84f, .50f, .14f) : new Color(.35f, .65f, .95f, o ? .24f : .08f), 8); Mx.Edge(r.x, r.y, r.width, r.height, clash[i] ? new Color(1, .32f, .30f, .95f) : on ? Mx.Gold : new Color(.75f, .88f, 1, o ? .95f : .45f), on || clash[i] ? 3 : 1.5f, 8); // red: it lies over another one
                if (o || on || !Seen(p.id)) { string n = off ? p.n + " (hidden)" : p.n; float w = Mathf.Min(Mx.Wide(n, 17, Mx.Bold) + 20, 300), Y = r.height > 60 ? r.center.y - 14 : r.height > 22 ? r.center.y - 14 : r.y - 30; if (Y < 2) Y = r.yMax + 2; float X = Mathf.Clamp(r.center.x - w / 2, 4, W - w - 4); Mx.Box(X, Y, w, 28, new Color(.05f, .11f, .19f, .92f), 7); Mx.Text(X + 6, Y - 1, w - 12, 28, n, 17, on ? Mx.Gold : Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); }
            }
            // the window first, or its buttons would let clicks through; then the hand on the screen
            Large(1 / k); hot = ""; Mx.A = hudHeld != "" ? .22f : 1; bool gone = Tool_(toolAt.x, toolAt.y); Mx.A = 1; if (gone) return; Large(k);
            if (over != null) { float q = Mx.Wheel(0, 0, W, H); if (q != 0) { if (!Chosen(over)) Choose(over.id); Remember(); Resize(SizeOf(over) + .05f * Mathf.Sign(q), ClearOf(over)); LayKeep(); } }
            if (hudHeld == "" && !onTool && Mx.Click) { Mx.TakeClick(); if (over != null) { if (markCat != over.cat || markCat < 0) Choose(over.id); hudHeld = over.id; float s, a; hudGrab = Mx.Mouse - Mid(over, out s, out a); Remember(); Sfx.Play("tick", .5f); } else { mark = ""; markCat = -1; hideAsk = ""; } }
            guideX = guideY = -1; if (hudHeld != "") Drag(PartOf(hudHeld)); Large(1 / k);
        }
        static void Drag(PartH p)
        {
            if (p == null || !HudPlan.On[p.k]) { hudHeld = ""; return; } float s0, a0; var c = Mid(p, out s0, out a0); var r = Real(p); var to = Mx.Mouse - hudGrab; if (Snap == 2 && !MKeys.Fine) { float ex = r.x - c.x, ey = r.y - c.y; to.x = Mathf.Round((to.x + ex) / 20) * 20 - ex; to.y = Mathf.Round((to.y + ey) / 20) * 20 - ey; }
            else if (Snap == 1 && !MKeys.Fine)
            {
                // the edges of the thing itself, seen from its middle
                float l = r.x - c.x, t = r.y - c.y, rr = r.xMax - c.x, b = r.yMax - c.y, mx = r.center.x - c.x, my = r.center.y - c.y; if (Mathf.Abs(to.x + l - 16) < 9) { to.x = 16 - l; guideX = 16; } else if (Mathf.Abs(to.x + rr - W + 16) < 9) { to.x = W - 16 - rr; guideX = W - 16; } if (Mathf.Abs(to.y + t - 12) < 9) { to.y = 12 - t; guideY = 12; } else if (Mathf.Abs(to.y + b - H + 12) < 9) { to.y = H - 12 - b; guideY = H - 12; }
                if (guideX < 0 && Mathf.Abs(to.x + mx - Cx) < 7) { to.x = Cx - mx; guideX = Cx; } if (guideY < 0 && Mathf.Abs(to.y + my - H / 2) < 7) { to.y = H / 2 - my; guideY = H / 2; }
                for (int i = 0; i < HudPlan.N && (guideX < 0 || guideY < 0); i++) { var q = partAt[i]; if (q == null || !HudPlan.On[i] || q == p || Chosen(q)) continue; var z = Real(q).center; if (guideX < 0 && Mathf.Abs(to.x + mx - z.x) < 7) { to.x = z.x - mx; guideX = z.x; } if (guideY < 0 && Mathf.Abs(to.y + my - z.y) < 7) { to.y = z.y - my; guideY = z.y; } }
            }
            var d = to - c; if (d.sqrMagnitude > .01f) Shift(d); if (!Mx.Held) { hudHeld = ""; guideX = guideY = -1; LayKeep(); }
        }

        // ---- the window ----
        static bool Small_(float x, float y, bool on, bool half = false) { bool o = Mx.Point(x, y, 52, 27); Mx.Nine("bar", x, y, 52, 27, 24, 13.5f, Color.white); if (on) Mx.Nine("barfill", x + 2, y + 2, 48, 23, 24, 11.5f, Mx.Of(Mx.Warm(Mx.Accent), half ? .45f : 1)); float s = o ? 27 : 25; Mx.Img("knob", (on ? x + 26 : x + 1), y + 13.5f - s / 2, s, s); return Mx.Hit(x, y, 52, 27); }
        // true: the window is closed
        static bool Tool_(float tx, float ty)
        {
            Mx.Plate(tx, ty, ToolW, ToolH, .97f); float x = tx + 28, y = ty + 20; Mx.Head(x, y, 370, "Arrange the screen", 27, Mx.Cream); if (Mx.Btn(tx + ToolW - 146, y - 2, 118, 42, "Done", true)) { Close(); return true; } if (Mx.Btn(tx + ToolW - 252, y - 2, 98, 42, "Redo", false, redo.Count > 0, 19)) Redo_(); if (Mx.Btn(tx + ToolW - 358, y - 2, 98, 42, "Undo", false, undo.Count > 0, 19)) Undo_();
            // the head is the handle of the window
            if (Mx.Click && Mx.Over(tx, ty, ToolW, 62)) { Mx.TakeClick(); toolHeld = true; toolGrab = Mx.Mouse - toolAt; } if (toolHeld) { if (Mx.Held) toolAt = Mx.Mouse - toolGrab; else toolHeld = false; }
            y += 54; int c = Mx.Chips(x, y, ToolW - 56, Scenes, scene, 38, false, 18); if (c >= 0) scene = c; y += 52; List_(x, y, 372, 448); { float rx = x + 400, rw = ToolW - 456; int t = Mx.Chips(rx, y, rw, ToolTabs, tab_, 36, false, 17); if (t >= 0) { tab_ = t; typing = null; askGone = ""; } if (tab_ == 0) Chosen_(rx, y + 50, rw); else if (tab_ == 1) General(rx, y + 46, rw); else Layouts(rx, y + 46, rw); }
            Mx.Text(x, ty + ToolH - 44, ToolW - 56, 24, "Drag: move.   Wheel or , and . : size.   Arrows: a little.   Alt: no snapping.   Q E: next.   Enter: on or off.   Z Y: undo, redo", 15, Mx.Soft, TextAnchor.MiddleCenter); return false;
        }
        const float RowH = 34;
        static void List_(float x, float y, float w, float h)
        {
            Mx.Card(x, y, w, h, new Color(.05f, .11f, .18f, .55f)); int fit = (int)(h / RowH), n = 0; var rows = new List<KeyValuePair<int, PartH>>(); for (int c = 0; c < Cats.Length; c++) { rows.Add(new KeyValuePair<int, PartH>(c, null)); if (openCat[c]) foreach (var p in Of(c)) rows.Add(new KeyValuePair<int, PartH>(c, p)); }
            if (findIt) { findIt = false; int i = rows.FindIndex(q => q.Value != null && q.Value.id == mark); if (i >= 0) { if (i < listTop) listTop = i; else if (i >= listTop + fit) listTop = i - fit + 1; } } float wheel = Mx.Wheel(x, y, w, h); if (wheel != 0) listTop -= (int)Mathf.Sign(wheel) * 2; listTop = Mathf.Clamp(listTop, 0, Mathf.Max(0, rows.Count - fit));
            for (int i = listTop; i < rows.Count && n < fit; i++, n++)
            {
                int c = rows[i].Key; var p = rows[i].Value; float Y = y + n * RowH + 2, inn = p == null ? 0 : 30; bool on = p == null ? markCat == c : markCat < 0 && p.id == mark, o = Mx.Point(x + 4 + inn, Y, w - 82 - inn, RowH - 3); if (o) hot = p == null ? "cat" + c : p.id; if (on || o) Mx.Card(x + 4 + inn, Y, w - 18 - inn, RowH - 3, on ? new Color(.20f, .38f, .52f, .95f) : new Color(.14f, .28f, .40f, .7f)); if (on) Mx.CardRim(x + 4 + inn, Y, w - 18 - inn, RowH - 3, Mx.Gold);
                bool catOn = (catsOff >> c & 1) == 0; if (p == null)
                {
                    Mx.Sign(openCat[c] ? "down" : "right", x + 10, Y + 7, 17, Mx.Soft); Mx.Sign(Cats[c].sign, x + 34, Y + 5, 21, catOn ? Mx.Gold : Mx.Faint); Mx.Text(x + 64, Y - 1, w - 150, RowH - 3, Cats[c].n, 19, catOn ? Mx.Cream : Mx.Faint, TextAnchor.MiddleLeft, Mx.Bold); if (Small_(x + w - 72, Y + 2, catOn)) Switch(c, !catOn);
                    else if (Mx.Hit(x + 4, Y, 28, RowH - 3)) openCat[c] = !openCat[c]; else if (Mx.Hit(x + 4, Y, w - 82, RowH - 3)) { if (markCat == c) openCat[c] = !openCat[c]; else { tab_ = 0; openCat[c] = true; markCat = c; mark = ""; hideAsk = ""; } }
                }
                else { bool own = Own(p); Mx.Text(x + 46, Y - 1, w - 128, RowH - 3, p.n, 17, own && catOn ? Mx.Cream : Mx.Faint, TextAnchor.MiddleLeft); if (Small_(x + w - 72, Y + 2, own, !catOn)) Switch(p, !(own && catOn)); else if (Mx.Hit(x + 34, Y, w - 112, RowH - 3)) Choose(p.id); }
            }
            Mx.Bar_(x + w - 9, y + 4, h - 8, listTop, fit, rows.Count);
        }
        static void Chosen_(float x, float y, float w)
        {
            var l = Chosen(); if (l.Count == 0) { Mx.Text(x, y + 16, w, 130, "Click a part on the screen or in the list. A click on a category takes everything in it at once. Some things, such as fishing, are shown here only when you choose them.", 19, Mx.Cream, TextAnchor.UpperCenter, null, true); return; }
            if (hideAsk != "")
            {
                string why = null; PartH dear = null; foreach (var q in l) if (Dear(q) != null) { why = Dear(q); dear = q; break; } if (why == null) { hideAsk = ""; return; } Mx.Text(x, y, w, 30, markCat >= 0 ? "Hide all of this?" : "Hide " + dear.n + "?", 20, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x, y + 36, w, 84, why, 18, Mx.Cream, TextAnchor.UpperLeft, null, true); float b = (w - 12) / 2;
                if (Mx.Btn(x, y + 128, b, 44, "Keep it", true, true, 19)) hideAsk = ""; else if (Mx.Btn(x + b + 12, y + 128, b, 44, "Hide it", false, true, 19)) { if (markCat >= 0) Switch(markCat, false); else Switch(dear, false); } return;
            }
            var m = markCat >= 0 ? l[0] : PartOf(mark); bool on = markCat >= 0 ? (catsOff >> markCat & 1) == 0 : !Hidden(m); Mx.Text(x, y - 2, w - 70, 32, markCat >= 0 ? Cats[markCat].n + ", all of it" : together && m.bar ? "The whole bar" : m.n, 20, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); if (Small_(x + w - 54, y, on)) { if (markCat >= 0) Switch(markCat, !on); else Switch(m, !on); return; }
            // one line for each thing that can be set. Of a whole category the first part shows its value
            bool was = sliding; string before = LayText(); touched = false; float Y = y + 36; float v = SizeOf(m) * 100; if (Line(901, x, ref Y, w, "Size", ref v, 50, 200)) Resize(v / 100, ClearOf(m)); v = ClearOf(m) * 100; if (Line(902, x, ref Y, w, "Strength", ref v, 0, 100)) Resize(SizeOf(m), Mathf.Max(v / 100, markCat < 0 ? Least(m) : 0));
            bool flat = !World(m); if (flat) { v = WordsOf(m.k) * 100; if (Line(903, x, ref Y, w, "Text", ref v, 70, 160)) All_(q => Wish(q.k).Words = v / 100); v = BackOf(m.k) * 100; if (Line(904, x, ref Y, w, "Background", ref v, 0, 200)) All_(q => Wish(q.k).Back = v / 100); }
            if (markCat < 0) { if (Widens(m.k)) { v = WideOf(m.k) * 100; if (Line(905, x, ref Y, w, "Width", ref v, 50, 200)) Wish(m.k).Wide = v / 100; } if (Heightens(m.k)) { v = TallOf(m.k) * 100; if (Line(906, x, ref Y, w, m.k == HudPlan.Chat ? "Lines" : "Height", ref v, 50, 200)) Wish(m.k).Tall = v / 100; } }
            sliding = Mx.Dragging; if ((sliding || touched) && !was) { redo.Clear(); undo.Push(before); } if (touched && !sliding || was && !sliding) LayKeep(); Y += 4;
            // when it shows
            bool times = l.Exists(q => Timed(q)); if (times) { int now = ShowOf(m); int e = Mx.Chips(x, Y, w, Changes(m.k) || markCat >= 0 ? Shows3 : Shows2, now, 34, false, 16); if (e >= 0) { Remember(); foreach (var q in l) if (Timed(q) && Own(q)) SetShow(q, e); LayKeep(); } Y += 42; }
            if (markCat < 0 && Array.IndexOf(Colours, m.k) >= 0) { float s = 27, g = (w - s * Paints.Length) / (Paints.Length - 1); int on_ = wish[m.k] == null ? -1 : wish[m.k].Tint; for (int i = 0; i < Paints.Length; i++) { float X = x + i * (s + g); bool o = Mx.Point(X, Y, s, s); var c = Paints[i] < 0 ? Mx.Night2 : new Color((Paints[i] >> 16 & 255) / 255f, (Paints[i] >> 8 & 255) / 255f, (Paints[i] & 255) / 255f); Mx.Img("pip", X, Y, s, s, on_ == Paints[i] ? Mx.Gold : o ? Color.white : Mx.Faint); Mx.Img("pip", X + 3, Y + 3, s - 6, s - 6, c); if (Paints[i] < 0) Mx.Sign("cross", X + 7, Y + 7, s - 14, Mx.Soft); if (Mx.Hit(X, Y, s, s)) { Remember(); Wish(m.k).Tint = Paints[i]; LayKeep(); } } Y += 36; }
            if (markCat < 0 && (m.k == HudPlan.Health || m.k == HudPlan.Energy || m.k == HudPlan.Breath)) { bool up = UpOf(m.k); Mx.Text(x, Y, w - 70, 30, "Upright", 18, Mx.Soft, TextAnchor.MiddleLeft); if (Small_(x + w - 54, Y + 1, up)) { Remember(); Wish(m.k).Up = !up; if (up) lay.Remove(m.id); else { float a = ClearOf(m), z = SizeOf(m); lay.Remove(m.id); float far = m.k == HudPlan.Health ? -330 : m.k == HudPlan.Energy ? 330 : -270; Large(HudS); float X = Cx + far, Yy = H * .5f; lay[m.id] = new HudAt { ax = .5f, ay = .5f, x = X - Cx, y = Yy - H / 2, s = z, a = a }; Large(1 / HudS); } LayKeep(); } Y += 36; }
            if (markCat < 0 && (m.k == HudPlan.One || m.k == HudPlan.Two)) { Mx.Text(x, Y, 110, 34, "In a row", 18, Mx.Soft, TextAnchor.MiddleLeft); int e = Mx.Chips(x + 110, Y, w - 110, Numbers5, Columns(m.k) - 1, 34, false, 16); if (e >= 0) { Remember(); Wish(m.k).Row = e == 4 ? 0 : e + 1; LayKeep(); } Y += 42; }
            bool moved = l.Exists(q => lay.ContainsKey(q.id) || wish[q.k] != null && !wish[q.k].Plain && wish[q.k].When != HudWish.Never); if (Mx.Btn(x, Y, 150, 38, "Put back", false, moved, 18)) PutBack(); if (markCat < 0 && m.id.StartsWith("box") && Mx.Btn(x + 162, Y, 110, 38, "Delete", false, true, 17)) { Drop_(int.Parse(m.id.Substring(3))); return; } Y += 42;
            string say = markCat >= 0 ? "" : World(m) ? m.k == HudPlan.WRed ? "Goes round the whole screen" : "Follows somebody, so it has no place of its own" : m.k == HudPlan.Chat ? "Words of the server to everybody always show" : !Fits(m) ? Wield.Word("For classes with a pet") : clash[m.k] ? "Red: it lies over another part. See Tidy up" : ""; if (say != "") Mx.Text(x, Y, w, 24, say, 15, Mx.Soft, TextAnchor.MiddleLeft); // WEAPON
        }
        static readonly string[] ToolTabs = { "Part", "Everything", "Layouts" }, Shows3 = { "Always", "In a fight", "On change" }, Shows2 = { "Always", "In a fight" }, Numbers5 = { "1", "2", "3", "4", "5" }, Snaps = { "Nothing", "Parts", "Grid" };
        static readonly int[] Paints = { -1, 0xFFFFFF, 0xFFD680, 0xFF9A3C, 0xF25C70, 0xE58BC8, 0xA08CFF, 0x5C9EFF, 0x4FD2E8, 0x8FF2D6, 0x7BD15A }, Colours = { HudPlan.Health, HudPlan.Energy, HudPlan.Breath, HudPlan.Pet, HudPlan.Combo, HudPlan.Chat, HudPlan.Server, HudPlan.Frame, HudPlan.WNames, HudPlan.WBars, HudPlan.WLock, HudPlan.WAim };
        static bool Widens(int k) { return k == HudPlan.Health || k == HudPlan.Energy || k == HudPlan.Breath || k == HudPlan.Compass || k == HudPlan.Chat; } static bool Heightens(int k) { return Widens(k) && k != HudPlan.Compass; }
        static bool touched; static bool Line(int id, float x, ref float y, float w, string n, ref float v, float lo, float hi) { Mx.Text(x, y, 96, 34, n, 17, Mx.Soft, TextAnchor.MiddleLeft); bool c = Mx.Slide(id, x + 104, y - 1, w - 176, ref v, lo, hi, 5); Mx.Text(x + w - 58, y, 58, 34, Mathf.RoundToInt(v) + "%", 17, Mx.Cream, TextAnchor.MiddleRight, Mx.Bold); y += 36; touched |= c; return c; }
        static void All_(Action<PartH> f) { foreach (var p in Chosen()) if (!World(p)) f(p); }
        // which parts can wait for a fight or a change: what comes by itself, or is there in peace only, has its time already
        static bool Timed(PartH p) { int k = p.k; return Bars(k) || k == HudPlan.Face || k == HudPlan.Buffs || k == HudPlan.Compass || k == HudPlan.Round || k == HudPlan.Quest || k == HudPlan.Pet || k == HudPlan.PetSign || k == HudPlan.Server || k == HudPlan.Frame || k == HudPlan.Chat || k == HudPlan.News || k == HudPlan.WNames || k == HudPlan.WWords || k == HudPlan.WCrew || k == HudPlan.WPets; }
        static int ShowOf(PartH p) { int w = wish[p.k] == null ? 0 : wish[p.k].When; return !Timed(p) ? -1 : w == HudWish.OnChange ? 2 : Bars(p.k) ? w == HudWish.Ever ? 0 : 1 : w == HudWish.InFight ? 1 : 0; }
        static void SetShow(PartH p, int e) { if (e == 2 && !Changes(p.k)) return; Wish(p.k).When = e == 2 ? HudWish.OnChange : Bars(p.k) ? e == 0 ? HudWish.Ever : 0 : e == 1 ? HudWish.InFight : 0; }
        static void Undo_() { string now = LayText(); while (undo.Count > 0) { string t = undo.Pop(); if (t == now) continue; redo.Push(now); LayTake(t); LayKeep(); return; } }
        static void Redo_() { string now = LayText(); while (redo.Count > 0) { string t = redo.Pop(); if (t == now) continue; undo.Push(now); LayTake(t); LayKeep(); return; } }
        static int Snap { get { if (snap < 0) snap = In.Robot ? 1 : Mathf.Clamp(PlayerPrefs.GetInt("spire.hud.snap", 1), 0, 2); return snap; } set { snap = value; if (!In.Robot && !Showing) { PlayerPrefs.SetInt("spire.hud.snap", value); PlayerPrefs.Save(); } } }
        // moves apart what lies over each other, in the city, outside and in the Spire
        static void TidyUp()
        {
            Remember(); int keep = scene, moved = 0, left = 0; string was = mark; int cat = markCat; mark = ""; markCat = -1; Large(HudS);
            for (int pass = 0; pass < 2; pass++) for (scene = 0; scene < 3; scene++) { planAt = -1; Reckon(); if (HudPlan.Tidy() == 0) continue; for (int i = 0; i < HudPlan.N; i++) if (HudPlan.Moved[i]) { var p = partAt[i]; var m = p.at().center; float s = HudPlan.K[i], a = ClearOf(p); LayTo(p, new Vector2(HudPlan.X[i] + (m.x - HudPlan.DX[i]) * s, HudPlan.Y[i] + (m.y - HudPlan.DY[i]) * s), s, a); moved++; } }
            for (scene = 0; scene < 3; scene++) { planAt = -1; Reckon(); for (int i = 0; i < HudPlan.N; i++) if (HudPlan.Clash(i)) left++; }
            scene = keep; mark = was; markCat = cat; planAt = -1; Reckon(); Large(1 / HudS); LayKeep(); Say(left > 0 ? "There is not room enough for everything. Make some parts smaller" : moved > 0 ? "Everything has its own place now" : "Nothing lies over anything else");
        }
        // puts a part there without asking whether that is its usual place
        static void LayTo(PartH p, Vector2 c, float s, float a) { c.x = Mathf.Clamp(c.x, 20, W - 20); c.y = Mathf.Clamp(c.y, 12, H - 12); float ax = c.x < W * .34f ? 0 : c.x > W * .66f ? 1 : .5f, ay = c.y < H * .34f ? 0 : c.y > H * .66f ? 1 : .5f; lay[p.id] = new HudAt { ax = ax, ay = ay, x = c.x - ax * W, y = c.y - ay * H, s = Mathf.Clamp(s, .5f, 2), a = a }; }

        // ---- arrangements of one's own, one for a class, and one from a friend ----
        const string KeptAt = "spire.hud.kept"; const int KeptMost = 12; static List<KeyValuePair<string, string>> kept;
        static List<KeyValuePair<string, string>> Kept { get { if (kept != null) return kept; kept = new List<KeyValuePair<string, string>>(); if (!In.Robot) foreach (var r in PlayerPrefs.GetString(KeptAt, "").Split('\n')) { int t = r.IndexOf('\t'); if (t > 0 && kept.Count < KeptMost) kept.Add(new KeyValuePair<string, string>(r.Substring(0, t), r.Substring(t + 1))); } return kept; } }
        static void KeptSave() { if (In.Robot || Showing) return; var b = new System.Text.StringBuilder(); foreach (var q in Kept) b.Append(q.Key).Append('\t').Append(q.Value).Append('\n'); PlayerPrefs.SetString(KeptAt, b.ToString()); PlayerPrefs.Save(); }
        static string Clean(string s) { var b = new System.Text.StringBuilder(); foreach (char c in s ?? "") if (b.Length < 18 && (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '\'')) b.Append(c); return b.ToString().Trim(); }
        static readonly int[] DearOnes = { HudPlan.Health, HudPlan.Prompt }; const int DearCats = 1 << 0 | 1 << 7; // You, and Hints and messages
        static void Layouts(float x, float y, float w)
        {
            Mx.Section(x, y, w, "Your layouts, " + Kept.Count + " of " + KeptMost, false, 18); y += 38; Field("hudname", x, y, w - 104, ref layName, 18, "Give it a name"); string name = Clean(typing == "hudname" ? field : layName); int at = Kept.FindIndex(q => q.Key == name); if (Mx.Btn(x + w - 96, y + 2, 96, 42, at >= 0 ? "Replace" : "Keep", true, name != "" && (at >= 0 || Kept.Count < KeptMost), 17)) { typing = null; layName = ""; var q = new KeyValuePair<string, string>(name, LayBoth()); if (at >= 0) Kept[at] = q; else Kept.Add(q); KeptSave(); Say("Kept as " + name); } y += 56;
            const int fit = 5; float wheel = Mx.Wheel(x, y, w, fit * 38); if (wheel != 0) keepTop -= (int)Mathf.Sign(wheel); keepTop = Mathf.Clamp(keepTop, 0, Mathf.Max(0, Kept.Count - fit)); if (Kept.Count == 0) Mx.Text(x, y + 8, w, 60, "Arrange the screen, give it a name and press Keep.", 17, Mx.Soft, TextAnchor.UpperCenter, null, true);
            for (int i = keepTop; i < Kept.Count && i < keepTop + fit; i++) { float Y = y + (i - keepTop) * 38; var q = Kept[i]; Mx.Card(x, Y, w - 12, 34, new Color(.14f, .28f, .40f, .6f)); Mx.Text(x + 12, Y - 1, w - 190, 34, q.Key, 18, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); if (Mx.Btn(x + w - 170, Y + 1, 64, 32, "Use", false, true, 16)) { Remember(); LayTake(q.Value); LayKeep(); planAt = -1; Say(q.Key); } if (Mx.Btn(x + w - 100, Y + 1, 82, 32, askGone == q.Key ? "Sure?" : "Delete", false, true, 15)) { if (askGone == q.Key) { Kept.RemoveAt(i); KeptSave(); askGone = ""; break; } askGone = q.Key; } } Mx.Bar_(x + w - 6, y, fit * 38 - 4, keepTop, fit, Kept.Count);
            y += fit * 38 + 8; bool own = ClassOwn; Mx.Text(x, y, w - 70, 30, "Only for the " + P.c.name, 18, own ? Mx.Gold : Mx.Cream, TextAnchor.MiddleLeft); if (Small_(x + w - 54, y + 1, own)) { ClassOwn = !own; Say(own ? "The " + P.c.name + " uses the common one again" : "What you change now is for the " + P.c.name + " only"); } y += 42; float b = (w - 12) / 2;
            if (Mx.Btn(x, y, b, 40, "Copy as text", false, true, 17)) { var q = LayBoth().Split('#'); GUIUtility.systemCopyBuffer = HudShare.Make(q[0], q[1]); Say("Copied. Send it to a friend"); }
            if (Mx.Btn(x + b + 12, y, b, 40, "Paste a text", false, true, 17)) { string p, s, why; if (HudShare.Read(GUIUtility.systemCopyBuffer, Looks_.Length, Cats.Length, DearOnes, DearCats, out p, out s, out why)) { Remember(); LayTake(p + "#" + s); LayKeep(); planAt = -1; Say("Taken over. Undo brings yours back"); } else Say(why); }
            y += 46; Mx.Text(x, y, w, 24, "A text of a friend changes the look only", 15, Mx.Soft, TextAnchor.MiddleCenter);
        }
        static void Drop_(int gone) { for (int i = gone; i < Boxes.N; i++) { HudAt at; if (lay.TryGetValue("box" + (i + 1), out at)) lay["box" + i] = at; else lay.Remove("box" + i); int k = HudPlan.Box0 + i; if (k < HudPlan.N) wish[k] = k + 1 < HudPlan.N ? wish[k + 1] : null; } Boxes.Remove(gone); undo.Clear(); redo.Clear(); mark = ""; LayKeep(); }
        static readonly string[] Ready1 = { "Standard", "Two rows", "Small" }, Ready2 = { "Large", "Corners" };
        static void General(float x, float y, float w)
        {
            Mx.Section(x, y, w, "Ready made", false, 18); y += 34; int c = Mx.Chips(x, y, w, Ready1, -1, 36, false, 17), e = Mx.Chips(x, y + 42, w, Ready2, -1, 36, false, 17); if (e >= 0) c = e + 3; if (c >= 0) { Remember(); Standard(c); LayKeep(); } y += 90;
            int red = 0; for (int i = 0; i < HudPlan.N; i++) if (clash[i]) red++; if (Mx.Btn(x, y, w, 44, "Tidy up", red > 0, true, 19)) TidyUp(); y += 46; Mx.Text(x, y, w, 24, red > 0 ? "What has a red edge lies over something else" : "Moves apart what lies over something else", 15, red > 0 ? Mx.Rose : Mx.Soft, TextAnchor.MiddleCenter); y += 34;
            Mx.Text(x, y, 84, 34, "Snap to", 18, Mx.Soft, TextAnchor.MiddleLeft); c = Mx.Chips(x + 88, y, w - 88, Snaps, Snap, 34, false, 16); if (c >= 0) Snap = c; y += 42; Mx.Text(x, y, 84, 34, "Bars", 18, Mx.Soft, TextAnchor.MiddleLeft); c = Mx.Chips(x + 88, y, w - 88, Looks_, look, 34, false, 16); if (c >= 0) { Remember(); look = c; LayKeep(); }
            y += 42; Mx.Text(x, y, w - 70, 30, "Move the bar as one", 18, Mx.Soft, TextAnchor.MiddleLeft); if (Small_(x + w - 54, y + 1, together)) together = !together; y += 42; float bw = (w - 12) / 2; if (Mx.Btn(x, y, bw, 40, Boxes.N < Boxes.Most ? "Add a box" : "No more room", false, Boxes.N < Boxes.Most, 17) && Boxes.Add()) { undo.Clear(); redo.Clear(); string id = "box" + (Boxes.N - 1); lay.Remove(id); int k = HudPlan.Box0 + Boxes.N - 1; if (k < HudPlan.N) wish[k] = null; together = false; if (scene == 0) scene = 1; Choose(id); Say("Drag it where you want it. Put an ability in it under Skills"); }
            if (Mx.Btn(x + bw + 12, y, bw, 40, "Change keys", false, true, 17)) { keying = true; keyOf = -1; keySaid = ""; if (scene == 0) scene = 1; /* the boxes are there in a fight only */ }
        }
        // is there something to see of this part just now, or does only its box stand for it
        static bool Seen(string id)
        {
            switch (id) { case "combo": return P.comboN > 2; case "boss": return Fight.Boss != null; case "news": return Bag.News.Count > 0; case "quest": return HudQuest != null /* QHINT */; case "food": return Bag.Quick != null; case "pet": return P.c.id == WarlockWays.Cls; case "buffs": return Marks_(false) > 0; case "floor": return !P.peace && Game.Now == Mode.Spire; } return Array.IndexOf(HudMoreIds, id) < 0 && id != "fish";
        }
        static readonly string[] HudMoreIds = Array.ConvertAll(HudMore, p => p.id);
    }
}
