// What makes the map answer: a place lights up blue under the mouse, a click goes into it, the right button goes back one step. Close by one sees shops, the people who have work, and what the quests want;
// one step further out than the whole floor lie all the floors of the Spire. The sheet itself is drawn in MapView.cs. By Jerry Jr, for Owen.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class MapView
    {
        // ---- the places that light up: rounds and ovals, in metres, x z half width half depth ----
        class Zone_ { public string name, text; public float[] o; public Vector2 mid; public float x0, x1, z0, z1; public Texture2D light; }
        static List<Zone_> zones; static Zone_ over, inside; static Isle zonesOf;
        static void Zones()
        {
            if (zones != null && zonesOf == Isle.I) return; zonesOf = Isle.I; if (zones != null) foreach (var z in zones) if (z.light) UnityEngine.Object.Destroy(z.light); zones = new List<Zone_>(); foreach (var p in Isle.I.plan.places)
            {
                float[] o; switch (p.name) { case "The city": o = new float[] { 0, 4, 80, 80, 0, 130, 74, 170 }; break; case "The great tower": o = new[] { p.x, -795f, 105, 195 }; break; case "Fernshade": o = new float[] { 8, -545, 205, 155 }; break; case "The Broadmere": o = new float[] { 417, -1258, 238, 100 }; break; case "The meadow": o = new[] { p.x, p.z, 85f, 85 }; break; case "The Three Ways": o = new[] { p.x, p.z - 20, 105f, 72 }; break; default: o = p.kind == "dungeon" ? new[] { p.x, p.z, 48f, 60 } : p.big > 0 ? new[] { p.x, p.z - 30, 98f, 105 } : new[] { p.x, p.z, 105f, 105 }; break; }
                var q = new Zone_ { name = p.name, text = p.text, o = o, x0 = 1e9f, z0 = 1e9f, x1 = -1e9f, z1 = -1e9f }; for (int i = 0; i < o.Length; i += 4) { q.x0 = Mathf.Min(q.x0, o[i] - o[i + 2]); q.x1 = Mathf.Max(q.x1, o[i] + o[i + 2]); q.z0 = Mathf.Min(q.z0, o[i + 1] - o[i + 3]); q.z1 = Mathf.Max(q.z1, o[i + 1] + o[i + 3]); } q.mid = new Vector2((q.x0 + q.x1) / 2, (q.z0 + q.z1) / 2); zones.Add(q);
            }
        }
        // how far inside, in metres; below nothing is outside
        static float Deep(Zone_ z, float x, float y) { float d = -1e9f; for (int i = 0; i < z.o.Length; i += 4) { float a = (x - z.o[i]) / z.o[i + 2], b = (y - z.o[i + 1]) / z.o[i + 3]; d = Mathf.Max(d, (1 - Mathf.Sqrt(a * a + b * b)) * Mathf.Min(z.o[i + 2], z.o[i + 3])); } return d; }
        static Zone_ At_(Vector2 p) { Zone_ b = null; if (!Known(p)) return null; float s = 1e18f; foreach (var z in zones) { if (z == inside || Deep(z, p.x, p.y) <= 0) continue; float a = (z.x1 - z.x0) * (z.z1 - z.z0); if (a < s) { s = a; b = z; } } return b; }
        static Texture2D Light(Zone_ z)
        {
            if (z.light) return z.light; const int N = 192; float m = 8, w = z.x1 - z.x0 + 2 * m, h = z.z1 - z.z0 + 2 * m, px = Mathf.Max(w, h) / N; var c = new Color32[N * N]; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { float d = Deep(z, z.x0 - m + (i + .5f) / N * w, z.z0 - m + (j + .5f) / N * h), on = Mathf.Clamp01(d / px + .5f), rim = on * Mathf.Clamp01(1 - d / (px * 3.2f)), glow = d < 0 ? Mathf.Clamp01(1 + d / m) * .25f : 0; c[j * N + i] = new Color(1, 1, 1, Mathf.Max(on * .30f + rim * .60f, glow)); }
            z.light = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave }; z.light.SetPixels32(c); z.light.Apply(true, true); return z.light;
        }

        // ---- going in and back ----
        const float Nearest = 10; struct Step_ { public Vector2 at; public float zoom; public Zone_ zone; } static readonly Stack<Step_> back = new Stack<Step_>(); static bool glides, aimed; static Vector2 toAt; static float toZoom;
        static float Fit { get { return Mathf.Max(Screen.width / W, Screen.height / H); } } static float Least { get { return Mathf.Min(1, (Screen.height - Foot) / H / Fit); } }
        static Vector2 Ground(Vector2 m) { float f = Fit * Zoom; return new Vector2((At.x * W + (m.x - Screen.width / 2f) / f - AtX) / PerX, (AtZ - At.y * H - (m.y - Screen.height / 2f) / f) / PerZ); }
        static void Glide(Vector2 at, float zoom) { toZoom = Mathf.Clamp(zoom, Least, Nearest); toAt = Held(at, toZoom); glides = true; Sfx.Play("whoosh", .25f, 1.3f); }
        static void Into(Zone_ z) { back.Push(new Step_ { at = At, zoom = Zoom, zone = inside }); inside = z; over = null; CloseOf(z.name); var r = closeBox; if (r.width > 0) Glide(new Vector2(r.center.x / W, r.center.y / H), Mathf.Max(Screen.height / (r.height / 1.08f), Screen.width / (r.width / 1.02f)) / Fit); else Glide(Sheet(z.mid.x, z.mid.y), Screen.height / Mathf.Max(200, (z.z1 - z.z0) * PerZ * 1.7f) / Fit); }
        // a sharp picture of the place one looks at from near by: Resources/SpireIsle/close_<name>.bytes, and which part of the whole it shows
        static readonly string[] CloseUps = { "The city|thecity|611|224|1122|523", "The meadow|themeadow|663|376|1070|613", "Fernshade|fernshade|563|507|1184|870", "The great tower|thegreattower|565|683|1168|1035", "Pikeholt|pikeholt|878|996|1264|1222", "Barleymoor|barleymoor|419|260|805|486", "Highcroft|highcroft|952|227|1338|452", "Mossgate|mossgate|229|468|615|693", "Amberstead|amberstead|1112|506|1498|731", "Slatewick|slatewick|407|976|793|1201", "The Three Ways|thethreeways|703|938|1024|1125", "The Broadmere|thebroadmere|859|859|1580|1280", "The Oldwood|theoldwood|159|534|626|807", "Emberleaf Hills|emberleafhills|1141|422|1609|695", "The Golden Birches|thegoldenbirches|269|1012|736|1285", "Willow Banks|willowbanks|989|1068|1456|1341", "The Long Lea|thelonglea|582|945|1050|1218", "The Heart Oak|theheartoak|238|672|558|859", "The Drowned Bell|thedrownedbell|1181|926|1501|1113", "The Sunken Well|thesunkenwell|606|1036|926|1223" };
        static Texture2D close; static string closeIs; static Rect closeBox; static float closeA;
        static void CloseOf(string name) { if (closeIs == name && close) return; if (close) UnityEngine.Object.Destroy(close); close = null; closeIs = name; closeA = 0; closeBox = new Rect(); if (name != null) foreach (var s in CloseUps) { var q = s.Split('|'); if (q[0] != name) continue; float a = float.Parse(q[2]), b = float.Parse(q[3]); closeBox = new Rect(a, b, float.Parse(q[4]) - a, float.Parse(q[5]) - b); close = Picture("close_" + q[1]); } }
        static void CloseDraw(Vector2 o, float w, float h) { if (!close) return; closeA = Mathf.MoveTowards(closeA, Zoom > 1.25f ? 1 : 0, Mathf.Min(Time.unscaledDeltaTime, .05f) / .35f); if (closeA <= 0) { if (inside == null) CloseOf(null); return; } GUI.color = new Color(1, 1, 1, closeA); GUI.DrawTexture(new Rect(o.x + closeBox.x / W * w, o.y + closeBox.y / H * h, closeBox.width / W * w, closeBox.height / H * h), close); GUI.color = Color.white; }
        static void Back_()
        {
            if (back.Count > 0) { var s = back.Pop(); inside = s.zone; if (inside != null) CloseOf(inside.name); Glide(s.at, s.zoom); return; } inside = null; if (Zoom > Least * 1.04f) Glide(Home, Least);
        }
        static void ToFloors() { inside = over = null; hot = null; back.Clear(); glides = held = false; Fold(); Floors = true; floorAt = floorTo = 0; SkyOf(0); Sfx.Play("whoosh", .3f, .8f); }
        // out of a map to all the floors with the wheel: only for who goes on turning it for a good while
        static int outs; static float outsAt; const int Outs = 4; static bool Leaving { get { return outs > 0 && Time.unscaledTime - outsAt < 1.2f; } }
        static bool Out_() { float t = Time.unscaledTime; if (t - outsAt > 1.2f) outs = 0; else if (t - outsAt < .06f) return false; outsAt = t; if (++outs < Outs) return false; outs = 0; return true; }
        static void ToFloorsFrom(int i) { Fold(); floorAt = floorTo = i; Sfx.Play("whoosh", .3f, .8f); } static bool OnCorner(Vector2 m, float u) { return m.x < 400 * u && m.y < 336 * u && (m.y < 140 * u || m.x < 286 * u) || LegendRect(u).Contains(m) && slide < .5f; }
        static Rect FloorsBtn(float u) { return new Rect(40 * u, 152 * u, 236 * u, 52 * u); } static Rect StoryBtn(float u) { return new Rect(40 * u, 214 * u, 236 * u, 52 * u); } static Rect MistBtn(float u) { return new Rect(40 * u, 276 * u, 236 * u, 52 * u); }
        static void Afresh() { CloseOf(null); outs = 0; back.Clear(); inside = over = null; glides = Floors = false; Fold(); aimed = true; pinsAt = -9; if (!In.Robot) { Zoom = .1f; At = new Vector2(.5f, .5f); } }
        /// true: it was for the floors, or the sheet moves by itself just now
        static bool More(Vector2 m)
        {
            bool right = In.Aim && !aimed; aimed = In.Aim; float u = Screen.height / 1080f; if (Floors) { FloorsTick(m, right); return true; } if (!Isle.I) return false; Zones();
            if (right) { Back_(); return true; } if (In.Wheel < 0 && Zoom <= Least * 1.001f && !glides && Out_()) { ToFloors(); return true; } if (In.Wheel > 0) outs = 0;
            bool b1 = FloorsBtn(u).Contains(m), b2 = Drawn(0) && StoryBtn(u).Contains(m); bool b3 = Drawn(0) && MistBtn(u).Contains(m); if (!b1 && !b2 && !b3 && !held && OnCorner(m, u)) { hot = null; over = null; return true; } if ((b1 || b2 || b3) && !held) { hot = null; over = null; if (In.FireDown) { if (b1) ToFloors(); else if (b3) { NoFog = !NoFog; Sfx.Play("tick", .5f); } else { Unfold(0); if (sheetAt == 0) { Floors = true; Lore_(true); } } } return true; }
            if (glides) { if (In.Wheel != 0) glides = false; else { float k = 1 - Mathf.Exp(-9 * Time.unscaledDeltaTime); Zoom *= Mathf.Pow(toZoom / Zoom, k); At = Vector2.Lerp(At, toAt, k); if (Mathf.Abs(toZoom / Zoom - 1) < .004f && (toAt - At).magnitude < .0006f) { Zoom = toZoom; At = toAt; glides = false; } } }
            if (In.Wheel < 0 && inside != null && Zoom < 1.5f) { inside = null; back.Clear(); }
            hot = null; over = null; if (m.y < 125 * u || OnList(m)) { if (OnList(m)) { hot = listHot; if (In.MarkDown && listHot != null) Pick_(listHot); } return OnList(m) && Clicked(m); } hot = PinAt(m); if (hot == null && !(held && moved > 7 * u)) over = At_(Ground(m)); if (In.MarkDown && m.x >= 0 && m.y >= 0 && m.x < Screen.width && m.y < Screen.height) { if (hot != null) Pick_(hot); else Choose(m); } return false;
        }
        // a click on the list at the side: the marked line is shown and marked
        static bool Clicked(Vector2 m) { if (In.FireDown && listHot != null) Pick_(listHot); held = false; return true; }
        static void Pick_(Pin p) { if (Mark.On && (Mark.At - p.at).magnitude < 1) Mark.Clear(); else Mark.Set(p.at, p.name); }
        /// what a click on the sheet does: nearer to a place. The way is marked with X
        static bool Clicks() { if (hot != null) return true; if (over != null) { Into(over); return true; } return false; }

        // ---- shops, people with work, and what the quests want ----
        class Pin { public Vector2 at; public string name, line, sign; public bool main; /* the campaign: a violet lantern */ public int kind; /* 0 shop, 1 has work for you, 2 waits for you, 3 a quest leads here, 4 the one you follow */ public Vector2 on; public bool shown, fog; }
        static readonly List<Pin> pins = new List<Pin>(); static float pinsAt = -9; static Pin hot, listHot; static Rect list;
        static string SignOf(string k) { switch (k) { case "bow": case "weapon": return "swords"; case "armour": return "shield"; case "auction": case "bank": return k == "bank" ? "chest" : "scales"; case "guild": return "people"; case "books": return "book"; case "outfit": case "tailor": case "weaver": return "shirt"; case "pets": case "trainer": return "paw"; case "mounts": case "saddler": case "farrier": return "horse"; case "potions": case "alchemist": return "flask"; case "food": case "bakery": return "pot"; case "jewels": return "gift"; case "enchant": return "bolt"; case "maps": return "map"; case "gliders": case "furniture": return "house"; case "tavern": case "tavern2": case "tavern3": return "cup"; case "tanner": return "leaf"; case "smith": return "hammer"; case "fisher": case "fishmonger": return "fish"; } return "bag"; }
        static string Sells(ShopD s) { if (!string.IsNullOrEmpty(s.t) && !s.t.StartsWith("Enter ") && !s.t.StartsWith("Trade ") && !s.t.StartsWith("Order ")) return s.t; var n = new List<string>(); foreach (var k in s.s) { var it = MD.Item(k); if (it != null && n.Count < 3) n.Add(it.n); } return n.Count > 0 ? "Sells " + string.Join(", ", n.ToArray()) + (s.s.Length > 3 ? " and more" : "") : string.IsNullOrEmpty(s.keeper) ? "A shop" : "Kept by " + s.keeper; }
        static void Pins()
        {
            if (Time.unscaledTime < pinsAt + 1) return; pinsAt = Time.unscaledTime; string was = hot != null ? hot.name : null; pins.Clear(); MD.Load();
            foreach (var s in MD.F.shops) { var p = new Vector2(s.x, s.z); if (s.x == 0 && s.z == 0 && !Inside.DoorOf(s.n, out p, s.town) && !Towns.StandOf(Array.IndexOf(MD.F.shops, s), out p)) continue; pins.Add(new Pin { at = p, name = s.n, line = Sells(s), sign = SignOf(s.k) }); }
            Crystals.Pins((at_, n_, l_) => pins.Add(new Pin { at = at_, name = n_, line = l_, kind = 3, main = true })); var F = Quests.Followed; foreach (var g in MD.F.givers) { int k = Quests.Mark(g); if (k == 0) continue; string l = "Waits for you"; if (k == 1) { var o = Quests.Offers(g); var a = new List<string>(); foreach (var id in o) { var q = Quests.Get(id); if (q != null && a.Count < 3) a.Add(q.name); } l = a.Count > 0 ? "New: " + string.Join(", ", a.ToArray()) + (o.Count > 3 ? " and more" : "") : "Has work for you"; } var at = Giver.Place(g); pins.Add(new Pin { at = new Vector2(at.x, at.z), name = g.n, line = l, kind = k, main = Quests.MarkMain(g) }); }
            { var n_ = QuestNext.Star; if (n_ != null && n_.goals[0].e == "talk") { F = null; pins.Add(new Pin { at = new Vector2(n_.goals[0].x, n_.goals[0].z), name = n_.name, line = n_.goals[0].l, kind = 4, main = Cine.Main(n_) }); } } /* QHINT: the one to speak to next */ foreach (var id in Quests.Running) { var q = Quests.Get(id); if (q == null || q.on != 1) continue; for (int i = 0; i < q.goals.Length; i++) { var g = q.goals[i]; if (q.have[i] >= g.n || g.x == 0 && g.z == 0) continue; pins.Add(new Pin { at = QuestStar.At(g), name = q.name, line = g.l + (g.n > 1 ? "  " + q.have[i] + " / " + g.n : ""), kind = F != null && F.name == q.name ? 4 : 3, main = id == "s" }); } }
            if (was != null) hot = pins.Find(p => p.name == was);
        }
        // how many dots a metre has now. Close: single shops can be told apart
        static float Dots { get { return Fit * Zoom * PerX; } } static bool Close_ { get { return Dots > 1.9f * Screen.height / 1080f; } }
        static Pin PinAt(Vector2 m) { Pin b = null; float bd = 21 * Screen.height / 1080f; foreach (var p in pins) if (p.shown && !p.fog) { float d = (p.on - m).magnitude - p.kind; if (d < bd) { bd = d; b = p; } } return b; }
        static readonly Color Ink_ = new Color(.23f, .13f, .07f), Pale = new Color(.99f, .93f, .77f), Gold_ = new Color(.93f, .62f, .10f), Blue_ = new Color(.22f, .58f, 1);
        static Color Tone(int k) { return k == 0 ? new Color(.62f, .38f, .20f) : k == 1 ? Gold_ : k == 2 ? new Color(.16f, .60f, .44f) : k == 4 ? new Color(.86f, .24f, .16f) : new Color(.72f, .36f, .30f); }
        static void Badge(Vector2 q, float r, Pin p, bool lit, float u)
        {
            if (p.main) { if (lit) Disc(q, r * 1.7f, new Color(Blue_.r, Blue_.g, Blue_.b, .55f)); float a_ = Mx.A, z_ = r * (p.kind == 3 ? 2.9f : 3.5f); Mx.A = 1; Mx.Img(p.kind == 1 ? "campaign" : p.kind == 2 ? "campaign2" : "campaignsmall", q.x - z_ / 2, q.y - z_ / 2, z_, z_); Mx.A = a_; return; } if (lit) Disc(q, r * 1.55f, new Color(Blue_.r, Blue_.g, Blue_.b, .55f)); Disc(q + new Vector2(0, 2 * u), r * 1.18f, new Color(.2f, .1f, .03f, .4f)); Disc(q, r * 1.14f, Ink_); Disc(q, r, p.kind == 0 ? Pale : Tone(p.kind));
            if (p.kind == 0) { float a = Mx.A; Mx.A = 1; Mx.Sign(p.sign, q.x - r * .62f, q.y - r * .62f, r * 1.24f, Tone(0)); Mx.A = a; } else Plain(q, p.kind == 1 ? "!" : p.kind == 2 ? "?" : "\u2022", Mathf.RoundToInt(r * (p.kind > 2 ? 2.2f : 1.5f)), Color.white);
        }
        static void Plain(Vector2 p, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, Font f = null) { if (st == null) st = new GUIStyle(); st.font = f ? f : body; st.fontSize = size; st.alignment = a; st.clipping = TextClipping.Overflow; st.wordWrap = false; st.normal.textColor = c; GUI.Label(a == TextAnchor.MiddleCenter ? new Rect(p.x - 300, p.y - 30, 600, 60) : new Rect(p.x, p.y - 30, 900, 60), s, st); }
        static float Wide(string s, int size, Font f = null) { if (st == null) st = new GUIStyle(); st.font = f ? f : body; st.fontSize = size; st.wordWrap = false; return st.CalcSize(new GUIContent(s)).x; }
        static string Cut(string s, int size, float w) { if (string.IsNullOrEmpty(s) || Wide(s, size) <= w) return s ?? ""; int n = s.Length; while (n > 4 && Wide(s.Substring(0, n) + "...", size) > w) n--; return s.Substring(0, n).TrimEnd() + "..."; }
        // the blue light, under the names
        static void LightDraw(Vector2 o, float w, float h) { if (over == null) return; const float m = 8; var a = Sheet(over.x0 - m, over.z1 + m); var b = Sheet(over.x1 + m, over.z0 - m); GUI.color = new Color(Blue_.r, Blue_.g, Blue_.b, .88f + .12f * Mathf.Sin(Time.unscaledTime * 4)); GUI.DrawTexture(new Rect(o.x + a.x * w, o.y + a.y * h, (b.x - a.x) * w, (b.y - a.y) * h), Light(over)); GUI.color = Color.white; }
        static void PinsDraw(Vector2 o, float w, float h, float u)
        {
            Pins(); bool close = Close_; foreach (var p in pins) { var s = Sheet(p.at.x, p.at.y); p.on = o + new Vector2(s.x * w, s.y * h); p.fog = !Known(p.at); p.shown = p.fog ? p.kind == 4 : close || p.kind > 2; } /* under the mist only the quest one follows is marked, and it says nothing */
            // on the whole floor those who have work are counted, one sign for each place
            if (!close) foreach (var z in zones) { int n = 0, k = 1; foreach (var p in pins) if ((p.kind == 1 || p.kind == 2) && !p.fog && Deep(z, p.at.x, p.at.y) > -14) { n++; if (p.kind == 2) k = 2; } if (n == 0) continue; var s = Sheet(z.mid.x, z.mid.y); var q = o + new Vector2(s.x * w + 30 * u, s.y * h - 20 * u); Disc(q, 14 * u, Ink_); Disc(q, 12 * u, Tone(k)); Plain(q, n > 1 ? n.ToString() : k == 1 ? "!" : "?", Mathf.RoundToInt(16 * u), Color.white); }
            if (!close) foreach (var p in pins) if ((p.kind == 1 || p.kind == 2) && !p.fog && !zones.Exists(z => Deep(z, p.at.x, p.at.y) > -14)) p.shown = true;
            foreach (int turn in new[] { 0, 1 }) foreach (var p in pins) if (p.shown && p.kind > 0 == turn > 0 && p != hot) Badge(p.on, (p.kind == 0 ? 13 : p.kind == 4 ? 17 : 15) * u, p, false, u);
            if (hot != null && hot.shown) Badge(hot.on, 19 * u, hot, true, u);
        }
        // a strip of paper beside the mouse
        static void Note_(Vector2 m, string a, string b, string c, float u)
        {
            int s1 = Mathf.RoundToInt(22 * u), s2 = Mathf.RoundToInt(16 * u); b = Cut(b, s2, 560 * u); float w = Mathf.Max(Wide(a, s1, head), Mathf.Max(Wide(b, s2), string.IsNullOrEmpty(c) ? 0 : Wide(c, s2))) + 36 * u, h = (string.IsNullOrEmpty(b) ? 44 : 68) * u + (string.IsNullOrEmpty(c) ? 0 : 22 * u); float x = Mathf.Min(m.x + 22 * u, Screen.width - w - 8 * u), y = m.y + 24 * u; if (y + h > Screen.height - 8 * u) y = m.y - h - 14 * u;
            Strip(new Rect(x, y, w, h), u); Plain(new Vector2(x + 18 * u, y + 23 * u), a, s1, new Color(.25f, .13f, .06f), TextAnchor.MiddleLeft, head); if (!string.IsNullOrEmpty(b)) Plain(new Vector2(x + 18 * u, y + 48 * u), b, s2, new Color(.36f, .22f, .13f), TextAnchor.MiddleLeft); if (!string.IsNullOrEmpty(c)) Plain(new Vector2(x + 18 * u, y + h - 19 * u), c, s2, new Color(.10f, .38f, .66f), TextAnchor.MiddleLeft);
        }
        static bool OnList(Vector2 m) { return inside != null && list.width > 0 && list.Contains(m); }
        // the list at the side: quests first, then the shops of this place
        static void ListDraw(float u)
        {
            list = new Rect(); listHot = null; if (inside == null || glides) return; var Q = pins.FindAll(p => p.kind > 0 && !p.fog && Deep(inside, p.at.x, p.at.y) > -16); var S = pins.FindAll(p => p.kind == 0 && !p.fog && Deep(inside, p.at.x, p.at.y) > -16); Q.Sort((a, b) => b.kind != a.kind ? b.kind - a.kind : string.CompareOrdinal(a.name, b.name)); S.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            float w = 372 * u, x = Screen.width - w - 30 * u, y = 150 * u, room = Screen.height - y - 90 * u, heads = 64 * u + (Q.Count > 0 ? 34 * u : 0) + (S.Count > 0 ? 34 * u : 0) + 18 * u; int n = Q.Count + S.Count; float rh = n == 0 ? 0 : Mathf.Min(40 * u, (room - heads) / n); bool two = rh > 33 * u; float h = heads + rh * n + (n == 0 ? 34 * u : 0); list = new Rect(x, y, w, h); Strip(list, u);
            var m = new Vector2(In.Pointer.x, Screen.height - In.Pointer.y); float Y = y + 34 * u; Words(new Vector2(x + w / 2, Y), inside.name, Mathf.RoundToInt(27 * u), new Color(.25f, .13f, .06f), head, 0); Y += 30 * u; if (n == 0) { Plain(new Vector2(x + 20 * u, Y + 12 * u), "No quests or shops here now", Mathf.RoundToInt(17 * u), Ink_, TextAnchor.MiddleLeft); return; }
            foreach (var part in new[] { Q, S })
            {
                if (part.Count == 0) continue; Plain(new Vector2(x + 20 * u, Y + 16 * u), part == Q ? "Quests" : "Shops", Mathf.RoundToInt(19 * u), new Color(.62f, .27f, .10f), TextAnchor.MiddleLeft, head); Y += 34 * u; foreach (var p in part)
                {
                    var r = new Rect(x + 8 * u, Y, w - 16 * u, rh); if (r.Contains(m)) listHot = p; if (p == hot || p == listHot) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(Blue_.r, Blue_.g, Blue_.b, .25f), 0, 6 * u); Badge(new Vector2(x + 28 * u, Y + rh / 2), Mathf.Min(12 * u, rh * .40f), p, false, u); int a = Mathf.RoundToInt(Mathf.Min(17 * u, rh * .62f)), b = Mathf.RoundToInt(13 * u); float tw = w - 66 * u;
                    Plain(new Vector2(x + 50 * u, Y + (two ? rh * .30f : rh / 2)), Cut(p.name, a, tw), a, Ink_, TextAnchor.MiddleLeft); if (two) Plain(new Vector2(x + 50 * u, Y + rh * .74f), Cut(p.line, b, tw), b, new Color(.44f, .30f, .20f), TextAnchor.MiddleLeft); Y += rh;
                }
            }
        }
        static void TopDraw(float u)
        {
            ListDraw(u); var m = new Vector2(In.Pointer.x, Screen.height - In.Pointer.y); if (glides || In.Robot) return; var h = hot ?? listHot; if (h != null) { if (h == listHot) m = new Vector2(m.x - 10 * u, m.y); Note_(m, h.name, h.line, Mark.On && (Mark.At - h.at).magnitude < 1 ? "X: take the mark away" : "X: mark the way", u); }
            else if (over != null) { int q = 0, s = 0; foreach (var p in pins) if (!p.fog && Deep(over, p.at.x, p.at.y) > -14) { if (p.kind == 0) s++; else q++; } string c = q + s == 0 ? "" : (q > 0 ? q + (q == 1 ? " quest" : " quests") : "") + (q > 0 && s > 0 ? ", " : "") + (s > 0 ? s + (s == 1 ? " shop" : " shops") : ""); Note_(m, over.name, over.text, c == "" ? "Click: look closer" : c + ". Click: look closer", u); }
        }
        static string Keys_ { get { return Leaving && !(Floors && sheetAt < 0) ? "Keep scrolling out for all the floors" : Floors && sheetAt >= 0 ? layZoom > 1.06f ? "Right click: back    Drag to move    Wheel: nearer or further    M to close" : "Click a place to look closer    Right click: back to the floors    M to close" : Floors ? Top_ == 1 ? "Click the floor to look at it    M to close" : "Click a floor to look at it    Wheel: up and down the Spire    M to close" : inside != null || Zoom > Least * 1.04f ? "Click: look closer    Right click: back    X: place or remove the marker    M to close" : "Click a place to look closer    X: place or remove the marker    M to close"; } }

        // ---- all the floors, one above the other. Only the first has a map so far: a new one gets its sheet here ----
        public static bool Floors; /* who plays sees the floors that can be reached, one so far; the editor shows those that are planned as well */ static int Top_ { get { return Plans.Length > 0 ? 100 : Mathf.Clamp(Reached, 1, Names.Length); } } static float floorAt, floorTo; static int floorOver = -1; static readonly string[] Names = { "Floor One" };
        static Rect FloorRect(int i) { float u = Screen.height / 1080f, h = 520 * u, w = 420 * u; return new Rect(Screen.width / 2f - w / 2, Screen.height * .62f - h / 2 - (i - floorAt) * 600 * u, w, h); }
        static void FloorsTick(Vector2 m, bool right)
        {
            if (SheetTick(m, right)) return;
            if (In.Wheel != 0) floorTo = Mathf.Clamp(floorTo + Mathf.Sign(In.Wheel), 0, Top_ - 1); floorAt = Mathf.Lerp(floorAt, floorTo, 1 - Mathf.Exp(-9 * Time.unscaledDeltaTime)); floorOver = -1; if (m.y > 125 * Screen.height / 1080f) for (int i = Mathf.Max(0, (int)floorAt - 3); i < Mathf.Min(Top_, (int)floorAt + 5); i++) { var r = FloorRect(i); float a = (m.x - r.center.x) / (r.width / 2), b = (m.y - r.center.y) / (r.height / 2); if (a * a + b * b < 1) floorOver = i; }
            held = false; if (!In.FireDown || floorOver < 0) return; if (floorOver < Names.Length) Living(); else if (Drawn(floorOver)) Unfold(floorOver); else { Sfx.Play("tick", .5f); floorTo = floorOver; }
        }
        static void FloorsDraw(float u)
        {
            if (sheetAt >= 0) { SheetDraw(u); return; }
            float sw = Screen.width, sh = Screen.height; FloorsSky(u);
            // the Spire goes through all of them
            float y0 = Mathf.Min(sh, FloorRect(0).center.y), tw = 46 * u; if (y0 > 0) for (int k = 0; k < 8; k++) { float q = Mathf.Sin((k + .5f) / 8 * Mathf.PI); GUI.color = Color.Lerp(new Color(.50f, .56f, .70f), new Color(.93f, .94f, .97f), k < 4 ? .35f + q * .65f : q * .8f); GUI.DrawTexture(new Rect(sw / 2 - tw / 2 + k * tw / 8, 0, tw / 8 + .4f, y0), Texture2D.whiteTexture); } GUI.color = Color.white;
            for (int i = Mathf.Min(Top_ - 1, (int)floorAt + 5); i >= Mathf.Max(0, (int)floorAt - 3); i--)
            {
                var r = FloorRect(i); bool here = i < Names.Length, plan = !here && Planned(i), open = here || plan, on = i == floorOver; var c = r.center; /* a floor nobody has been to yet gets one of eight islands in mist, every other round of them mirrored */ string isle = plan ? "plan" + (i + 1) : open ? "floor" + (i + 1) : "isle" + (1 + i * 3 % 8); bool turned = !open && i / 8 % 2 == 1; var plate = Plate(isle); if (plate) { float wide = r.height * plate.width / plate.height; r = new Rect(c.x - wide / 2, r.y, wide, r.height); } if (!plate) { if (on) Oval(c, r.width / 2 + 13 * u, r.height / 2 + 13 * u, new Color(Blue_.r, Blue_.g, Blue_.b, .85f)); Oval(c + new Vector2(0, 26 * u), r.width / 2, r.height / 2, new Color(.10f, .13f, .21f)); Oval(c, r.width / 2, r.height / 2, new Color(.17f, .21f, .32f)); }
                if (plate) { var light = on && !plan ? Plate(isle + "_light") : null; if (on && plan) { float e = 9 * u; GUI.color = new Color(Blue_.r, Blue_.g, Blue_.b, .45f); for (int k = 0; k < 12; k++) { float g = k * Mathf.PI / 6; GUI.DrawTexture(new Rect(r.x + Mathf.Cos(g) * e, r.y + Mathf.Sin(g) * e, r.width, r.height), Shade(isle)); } } if (light) { float e = 40 * r.height / 420; GUI.color = new Color(Blue_.r, Blue_.g, Blue_.b, .9f); Turned(new Rect(r.x - e, r.y - e, r.width + 2 * e, r.height + 2 * e), light, turned); } GUI.color = open ? Color.white : new Color(.74f, .79f, .92f); Turned(r, plate, turned); GUI.color = Color.white; if (i == 0) MistOnIsle(r); } if (!open) { float z = 40 * u; GUI.color = new Color(.55f, .62f, .78f, .8f); GUI.DrawTexture(new Rect(c.x - z / 2, c.y - z / 2 - 80 * u, z, z), Mx.T("lock")); GUI.color = Color.white; }
                if (on && !plate) Oval(c, r.width / 2, r.height / 2, new Color(Blue_.r, Blue_.g, Blue_.b, .22f)); string n = plan ? Plans[i] : open ? Names[i] : "Floor " + (i + 1); Airy(new Vector2(c.x - 470 * u, c.y - 10 * u), n, Mathf.RoundToInt(30 * u), open ? Pale : new Color(.86f, .90f, .97f), TextAnchor.MiddleLeft, head); Airy(new Vector2(c.x - 470 * u, c.y + 22 * u), plan ? "Floor " + (i + 1) + ", planned. Click: its map" : open ? "You are here" : "Nobody has been there yet", Mathf.RoundToInt(17 * u), open ? new Color(.72f, 1, .92f) : new Color(.80f, .85f, .94f), TextAnchor.MiddleLeft);
            }
            Strip(new Rect(sw / 2 - 330 * u, sh - 62 * u, 660 * u, 44 * u), u); Words(new Vector2(sw / 2, sh - 41 * u), Keys_, Mathf.RoundToInt(18 * u), new Color(.36f, .22f, .13f), body);
        }
        // words on the open sky: with a dark edge, so that they can be read on a bright one too
        static void Airy(Vector2 p, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, Font f = null) { float e = Mathf.Max(1, size * .07f); for (int i = 0; i < 8; i++) { float g = i * Mathf.PI / 4; Plain(p + new Vector2(Mathf.Cos(g), Mathf.Sin(g)) * e, s, size, new Color(.10f, .13f, .24f, .62f), a, f); } Plain(p, s, size, c, a, f); }
        static void Turned(Rect r, Texture2D t, bool turned) { GUI.DrawTextureWithTexCoords(r, t, turned ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1)); }
        static void Oval(Vector2 c, float a, float b, Color k) { GUI.color = k; GUI.DrawTexture(new Rect(c.x - a, c.y - b, a * 2, b * 2), Round); GUI.color = Color.white; }
        // a big round one with a sharp edge: the small one of the marks gets blurred when it is as wide as a floor
        static Texture2D round; static Texture2D Round { get { if (round) return round; const int N = 1024; round = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; var c = new Color32[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float a = x - (N - 1) / 2f, b = y - (N - 1) / 2f; c[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(N / 2f - 1 - Mathf.Sqrt(a * a + b * b)) * 255)); } round.SetPixels32(c); round.Apply(true, true); return round; } }
        // a floor is its island alone, cut out of its map: Resources/SpireIsle/floor1.bytes and so on; floor1_light.bytes is the light round it, 40 points wider on each side when the island is 420 high
        static readonly Dictionary<string, Texture2D> plates = new Dictionary<string, Texture2D>();
        // ---- the floors that are planned: seen only in the editor. Their pictures lie in Assets/Spire/Floors~, which no build takes along: islandN.png is the island cut out, sheetN.jpg the whole layout with its towns, bosses and story ----
#if UNITY_EDITOR
        static readonly string[] Plans = { "Floor One", "The Red Fallow", "The Brimful", "Stemfall", "The Hollow Glacier", "Hangwind", "Wickmere", "Tickover", "The Glass Dunes", "Headover", "Undercap", "Creasemoor", "Boltmead", "Lower Encore", "Settlemere", "The Overdue", "The Nodding Five", "Evenstill", "Longtrellis", "Clinkerhaven", "Longrusset", "Whalefallow", "Steepleigh", "Twicewater", "Lodehollow", "Daubmouth", "Bidewell", "Barbarrow", "Tollgate Flat", "Yulemarrow", "Drysalt Reef", "Curtainfall", "Slowgold", "Lesser Gibbous", "Quarrelstead", "Nosegay Vale", "Trundleveld", "Slipperstrand", "Nicely", "Perchance", "The Great Spill", "Woolgather", "Overtone", "Bottomlit", "Domino Court", "Ambleway", "Midblow", "Coldframe", "Homefell", "Sevenswell" };
        static bool Planned(int i) { return i > 0 && i < Plans.Length; } static bool Drawn(int i) { return i >= 0 && i < Plans.Length; }
        static Texture2D Plan(string file, bool mips, bool keep = false) { var p = Application.dataPath + "/Spire/Floors~/" + file; if (!System.IO.File.Exists(p)) return null; var t = new Texture2D(2, 2, TextureFormat.RGBA32, mips, false) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; t.LoadImage(System.IO.File.ReadAllBytes(p), !keep); return t; }
#else
        static readonly string[] Plans = { }; static bool Planned(int i) { return false; } static bool Drawn(int i) { return false; } static Texture2D Plan(string file, bool mips, bool keep = false) { return null; }
#endif
        // the outline of an island for the light round it: its own picture, all in white
        static readonly Dictionary<string, Texture2D> shades = new Dictionary<string, Texture2D>();
        static Texture2D Shade(string i) { Texture2D t; if (shades.TryGetValue(i, out t) && t) return t; var p = Plate(i); if (!p) return Texture2D.whiteTexture; int w = p.width / 4, h = p.height / 4; var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32); var was = RenderTexture.active; Graphics.Blit(p, rt); RenderTexture.active = rt; t = new Texture2D(w, h, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; t.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt); var c = t.GetPixels32(); for (int k = 0; k < c.Length; k++) c[k] = new Color32(255, 255, 255, c[k].a); t.SetPixels32(c); t.Apply(false, true); return shades[i] = t; }
        // one floor laid open: first the map alone, as large as the screen lets it. A button brings the lore: a page of parchment glides in from the right, the map makes room for it, and the writing (loreN.png: what the layout says, without its paper) rolls over the page with the wheel
        static int sheetAt = -1; static Texture2D layout, page, words; static float layZoom = 1, loreAt, loreTo, slide; static Vector2 layAt, layDrag; static bool layHeld, layPage, lore; const float LoreWide = .42f;
        // how much of each picture is map: from the left, from the top, in ten thousandths
        static readonly int[] Edges = { 6846, 8946, 6892, 9110, 6892, 9920, 6887, 8300, 6900, 8363, 6896, 8675, 6896, 8193, 6892, 8315, 6892, 8373, 6900, 8251, 6892, 8256, 6908, 8298, 6896, 7907, 6892, 8252, 6892, 7274, 6900, 8203, 6908, 7692, 6892, 8298, 6892, 8241, 6887, 7696, 6887, 8180, 6887, 7958, 6887, 8305, 6904, 8255, 6896, 7866, 6892, 8304, 6892, 7833, 6887, 8235, 6904, 7958, 6892, 7808, 6896, 7810, 6896, 8078, 6892, 7235, 6896, 7274, 6900, 6844, 6900, 7693, 6892, 7197, 6896, 7687, 6892, 7603, 6892, 6579, 6892, 7123, 6887, 7533, 6887, 7296, 6900, 7123, 6896, 6742, 6892, 7296, 6900, 7086, 6887, 7413, 6883, 6773, 7513, 6277 };
        const float Torn = .988f; /* the torn edge of the paper stays out */ static float EdgeX { get { return sheetAt == 0 ? 1 : Edges[sheetAt * 2] / 10000f * Torn; } } static float EdgeY { get { return sheetAt == 0 ? 1 : Edges[sheetAt * 2 + 1] / 10000f * Torn; } }
        static void Living() { Fold(); Floors = false; Zoom = Least; At = Home; SkyOf(0); Sfx.Play("whoosh", .3f, 1.3f); }
        static void Unfold(int i) { Fold(); layout = i == 0 ? sheet : Plan("sheet" + (i + 1) + ".jpg", true); if (!layout) { if (i < Names.Length) Living(); else Sfx.Play("tick", .5f); return; } sheetAt = i; SkyOf(i); floorAt = floorTo = i; Spots_(i); layGoes = false; spot = null; layZoom = 1; layAt = new Vector2(.5f, .5f); layHeld = false; lore = false; loreAt = loreTo = slide = 0; Sfx.Play("whoosh", .3f, 1.3f); }
        static void Fold() { if (layout && layout != sheet) UnityEngine.Object.Destroy(layout); if (page) UnityEngine.Object.Destroy(page); if (words) UnityEngine.Object.Destroy(words); layout = page = words = null; sheetAt = -1; }
        static float Glided { get { return slide * slide * slide * (slide * (slide * 6 - 15) + 10); } } static float MapWide { get { return Screen.width * (1 - LoreWide * Glided); } }
        static void Lore_(bool on) { lore = on; if (lore) { if (!page) page = Plan("page.png", true); if (!words) words = Plan("lore" + (sheetAt + 1) + ".png", true); loreAt = loreTo = 0; } layHeld = false; Sfx.Play("whoosh", .22f, lore ? 1.5f : 1.1f); }
        // the page: where it lies, where the writing on it may be seen, and how high all of the writing is
        static Rect PageRect { get { float w = Screen.width * LoreWide; return new Rect(MapWide - w * .02f, 0, w * 1.02f, Screen.height); } }
        static Rect WordsRect(float u) { var p = PageRect; return new Rect(p.x + p.width * .095f, 176 * u, p.width * .83f, Screen.height - 236 * u); }
        static float WordsHigh(float u) { return words ? WordsRect(u).width * words.height / words.width : 0; }
        static bool layGoes; static Vector2 layToAt, layPress; static float layToZoom, layMoved;
        // where the picture lies on the screen
        static Rect LayRect(float zoom, ref Vector2 at)
        {
            float mw = MapWide, sh = Screen.height, w0 = layout.width * EdgeX, h0 = layout.height * EdgeY, fit = Mathf.Min(mw / w0, (sh - Foot) / h0) * zoom, w = w0 * fit, h = h0 * fit; at.x = w <= mw ? .5f : Mathf.Clamp(at.x, mw / 2 / w, 1 - mw / 2 / w); at.y = h <= sh ? (sh / 2 - Mathf.Max(0, (sh - Foot - h) / 2)) / h : Mathf.Clamp(at.y, sh / 2 / h, 1 - sh / 2 / h); return new Rect(mw / 2 - at.x * w, sh / 2 - at.y * h, w, h);
        }
        static void LayGlide(Vector2 at, float zoom) { layToZoom = zoom; layToAt = at; LayRect(zoom, ref layToAt); layGoes = true; Sfx.Play("whoosh", .25f, 1.3f); }
        static bool SheetTick(Vector2 m, bool right)
        {
            if (sheetAt < 0) return false; float u = Screen.height / 1080f, sh = Screen.height; if (!layout) { Fold(); return true; } if (right) { if (layZoom > 1.06f) LayGlide(new Vector2(.5f, .5f), 1); else if (sheetAt == 0) Living(); else { Fold(); Sfx.Play("whoosh", .3f, .8f); } return true; }
            if (In.FireDown) { if (StoryBtn(u).Contains(m)) { if (sheetAt == 0 && lore) { lore = false; Living(); } else Lore_(!lore); return true; } if (FloorsBtn(u).Contains(m)) { ToFloorsFrom(sheetAt); return true; } if (MistBtn(u).Contains(m)) { if (sheetAt == 0) NoFog = !NoFog; else FogPlans = !FogPlans; Sfx.Play("tick", .5f); return true; } layHeld = true; layPage = m.x > MapWide; layDrag = layPress = m; layMoved = 0; }
            var step = layHeld ? m - layDrag : Vector2.zero; layDrag = m; layMoved += step.magnitude; bool click = layHeld && !In.Fire && !layPage && layMoved < 7 * u; if (!In.Fire) layHeld = false;
            float now = Time.unscaledDeltaTime; slide = Mathf.MoveTowards(slide, lore ? 1 : 0, Mathf.Min(now, .05f) / .55f); float mw = MapWide, most = Mathf.Max(0, WordsHigh(u) - WordsRect(u).height); if (slide > 0 && (layHeld ? layPage : m.x > mw)) { loreTo -= step.y; if (In.Wheel != 0) loreTo -= Mathf.Sign(In.Wheel) * 210 * u; loreTo = Mathf.Clamp(loreTo, 0, most); if (layHeld) loreAt = Mathf.Clamp(loreAt - step.y, 0, most); } else if (slide > 0) loreTo = Mathf.Clamp(loreTo, 0, most); loreAt = Mathf.Lerp(loreAt, loreTo, 1 - Mathf.Exp(-11 * now)); bool there = slide > 0 && (layHeld ? layPage : m.x > mw); if (there) step = Vector2.zero;
            if (layGoes) { if (In.Wheel != 0 && !there || layHeld && layMoved > 7 * u) layGoes = false; else { LayRect(layToZoom, ref layToAt); float k = 1 - Mathf.Exp(-8 * now); layZoom *= Mathf.Pow(layToZoom / layZoom, k); layAt = Vector2.Lerp(layAt, layToAt, k); if (Mathf.Abs(layToZoom / layZoom - 1) < .004f && (layToAt - layAt).magnitude < .001f) { layZoom = layToZoom; layAt = layToAt; layGoes = false; } } }
            var r = LayRect(layZoom, ref layAt); if (In.Wheel != 0 && !there) { if (In.Wheel < 0 && layZoom <= 1.001f) { if (Out_()) { Fold(); Sfx.Play("whoosh", .3f, .8f); return true; } } else { outs = 0; float was = layZoom; layZoom = Mathf.Clamp(layZoom * (1 + Mathf.Sign(In.Wheel) * .18f), 1, 6); var c = new Vector2(m.x - mw / 2, m.y - sh / 2); layAt += new Vector2(c.x / r.width, c.y / r.height) * (1 - was / layZoom); } }
            layAt -= new Vector2(step.x / r.width, step.y / r.height); r = LayRect(layZoom, ref layAt); spot = there || layGoes || layHeld && layMoved > 7 * u || m.x > mw || OnCorner(m, u) || sheetAt > 0 && FogPlans ? null : SpotAt(m, r); if (click && spot != null) LayGlide(spot.at, spot.wide ? 2.3f : 3.3f); return true;
        }
        static void SheetBtn(Rect r, string s, float u) { var m = new Vector2(In.Pointer.x, Screen.height - In.Pointer.y); bool on = r.Contains(m); if (on) GUI.DrawTexture(new Rect(r.x - 4 * u, r.y - 4 * u, r.width + 8 * u, r.height + 8 * u), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(Blue_.r, Blue_.g, Blue_.b, .75f), 0, 12 * u); Strip(r, u); Words(r.center, s, Mathf.RoundToInt(21 * u), new Color(.36f, .22f, .13f), body); }
        static void SheetDraw(float u)
        {
            float sw = Screen.width, sh = Screen.height, mw = MapWide; if (!layout) return; var r = LayRect(layZoom, ref layAt);
            if (Skies()) SkyPart(new Rect(0, 0, sw, sh), sheetAt, r.y, r.height, 1); GUI.DrawTextureWithTexCoords(r, layout, new Rect(0, 1 - EdgeY, EdgeX, EdgeY)); if (skies) { Feather(r, sheetAt, mw, u); SideClouds(r, sheetAt, mw, u); } SpotLight(r); if (sheetAt == 0) MistDraw(r); else if (FogPlans) PlanMist(r);
            if (slide > 0 && page)
            {
                var p = PageRect; for (int i = 0; i < 9; i++) { GUI.color = new Color(.03f, .03f, .08f, .055f); GUI.DrawTexture(new Rect(p.x + p.width * .03f - (i + 1) * 4 * u, 0, (i + 1) * 4 * u, sh), Texture2D.whiteTexture); } GUI.color = Color.white; GUI.DrawTexture(p, page);
                // the writing comes a little after the page, and rises into its place
                float k = Mathf.Clamp01((slide - .45f) / .55f), late = (1 - k) * (1 - k) * 46 * u; var ink = new Color(.34f, .19f, .09f, k); float mid = p.x + p.width * .51f; string big = sheetAt < Plans.Length ? Plans[sheetAt] : "";
                Plain(new Vector2(mid, 62 * u + late), sheetAt == 0 ? "The first floor of the Spire" : "Floor " + (sheetAt + 1), Mathf.RoundToInt(20 * u), new Color(.55f, .36f, .16f, k), TextAnchor.MiddleCenter); Plain(new Vector2(mid, 102 * u + late), big, Mathf.RoundToInt(40 * u), ink, TextAnchor.MiddleCenter, head);
                float lw = p.width * .30f; GUI.color = new Color(.63f, .42f, .19f, k * .8f); GUI.DrawTexture(new Rect(mid - lw - 14 * u, 143 * u + late, lw, 2 * u), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(mid + 14 * u, 143 * u + late, lw, 2 * u), Texture2D.whiteTexture); GUI.color = Color.white; { var keep = GUI.matrix; var c = new Vector2(mid, 144 * u + late); GUIUtility.RotateAroundPivot(45, c); GUI.color = new Color(.80f, .56f, .22f, k); GUI.DrawTexture(new Rect(c.x - 5 * u, c.y - 5 * u, 10 * u, 10 * u), Texture2D.whiteTexture); GUI.matrix = keep; GUI.color = Color.white; }
                if (words)
                {
                    var v = WordsRect(u); float all = WordsHigh(u); GUI.BeginGroup(new Rect(v.x, v.y, v.width, v.height)); GUI.color = new Color(1, 1, 1, k); GUI.DrawTexture(new Rect(0, late - loreAt, v.width, all), words); GUI.color = Color.white; GUI.EndGroup();
                    // the writing sinks into the parchment above and below, instead of being cut off
                    for (int e = 0; e < 2; e++) { if (e == 0 ? loreAt < 2 : loreAt > all - v.height - 2) continue; const int Steps = 12; float band = 44 * u; for (int i = 0; i < Steps; i++) { float y = e == 0 ? v.y + band * i / Steps : v.yMax - band * (i + 1) / Steps, hi = band / Steps + .5f; GUI.color = new Color(1, 1, 1, (1 - i / (float)Steps) * k); GUI.DrawTextureWithTexCoords(new Rect(v.x, y, v.width, hi), page, new Rect((v.x - p.x) / p.width, 1 - (y + hi) / sh, v.width / p.width, hi / sh)); } GUI.color = Color.white; }
                    if (all > v.height) { float x = p.x + p.width * .945f, part = v.height / all, top = v.y + (v.height - v.height * part) * loreAt / (all - v.height); GUI.DrawTexture(new Rect(x, v.y, 4 * u, v.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.55f, .36f, .16f, .22f * k), 0, 2 * u); GUI.DrawTexture(new Rect(x - u, top, 6 * u, v.height * part), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.55f, .36f, .16f, .75f * k), 0, 3 * u); }
                }
            }
            LegendDraw(sheetAt, 1 - Glided, u); Corner(sheetAt < Plans.Length ? Plans[sheetAt] : "Floor " + (sheetAt + 1), sheetAt == 0 ? FogLine : FogPlans ? "Floor " + (sheetAt + 1) + ", explored 0%" : "Floor " + (sheetAt + 1) + " of the Spire, planned", lore, sheetAt == 0 ? !NoFog : FogPlans, u);
            float wide = Mathf.Min(720 * u, mw - 20 * u); Strip(new Rect(mw / 2 - wide / 2, sh - 56 * u, wide, 42 * u), u); Words(new Vector2(mw / 2, sh - 36 * u), Keys_, Mathf.RoundToInt(Mathf.Lerp(18, 14, Glided) * u), new Color(.36f, .22f, .13f), body);
            if (spot != null && !In.Robot) Note_(new Vector2(In.Pointer.x, sh - In.Pointer.y), spot.name, spot.text, layZoom < 2 ? "Click: look closer" : "", u);
        }
        // Juno: the islands of the tower's picture (17 pictures, about 38 MB with their lights) stayed after the map was shut. Now they go when they were not drawn for 1800 pictures
        // (half a minute), down to 12 MB, each together with its white outline. While the map shows them they are drawn in every picture, so none of them can go. Read again when the map opens.
        public static readonly Hold Plates = MakePlates();
        static Hold MakePlates() { var h = new Hold("map islands", 12L << 20, 1800); Hold.Sweeps.Add(now => { if (h.Total <= h.Limit) return; foreach (var k in h.Over(now)) { Texture2D o; if (plates.TryGetValue(k, out o) && o) UnityEngine.Object.Destroy(o); plates.Remove(k); if (shades.TryGetValue(k, out o) && o && o != Texture2D.whiteTexture) UnityEngine.Object.Destroy(o); shades.Remove(k); h.Gone(k); } }); return h; }
        static Texture2D Used(string i, Texture2D t) { if (t) Plates.Use(i, t.width * (long)t.height * 16 / 3, Time.frameCount); return t; }
        static Texture2D Plate(string i)
        {
            Texture2D t; if (plates.TryGetValue(i, out t) && t) return Used(i, t); if (i.StartsWith("plan", StringComparison.Ordinal)) return Used(i, plates[i] = Plan("island" + i.Substring(4) + ".png", true)); var a = Resources.Load<TextAsset>("SpireIsle/" + i); if (!a) return null; t = new Texture2D(2, 2, TextureFormat.RGBA32, true, false) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; t.LoadImage(a.bytes, true); Resources.UnloadAsset(a); return Used(i, plates[i] = t);
        }
    }
}
