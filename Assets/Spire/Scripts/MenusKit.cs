// The brushes of the new menus. One hand for everything: plates of night blue lacquer, thin gold lines, cream paper for what one reads, one accent colour for each class.
// The pictures lie as PNG in Resources/SpireMenus/*.bytes. They are loaded as sRGB (linear: false), like Looks.Icons and the map: Unity turns them back by itself when it draws the interface in a linear project. If they ever look too dark or too pale, Mx.Linear is the one switch.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Mx
    {
        public static bool Linear = false; public static float W, H, Scale = 1, A = 1, TextSize = 1, /* HUD-LAY: of the part of the screen that is drawn just now: how strong its background is, how large its words */ Back = 1, Part_ = 1; public static Vector2 Mouse; public static bool Click, Held, Dim; static float wheel;
        public static readonly Color Cream = new Color(1, .965f, .88f), Soft = new Color(.80f, .86f, .93f), Faint = new Color(.60f, .70f, .81f), Gold = new Color(1, .84f, .50f), Mint = new Color(.56f, .95f, .84f), Rose = new Color(1, .56f, .52f), Ink = new Color(.20f, .15f, .25f), InkSoft = new Color(.42f, .33f, .36f), InkGold = new Color(.60f, .38f, .10f), InkGood = new Color(.10f, .46f, .36f), InkBad = new Color(.72f, .22f, .20f), Night = new Color(.066f, .145f, .225f), Night2 = new Color(.12f, .25f, .36f);
        public static Color Accent = new Color(.29f, .56f, .91f);
        public static Font Body, Bold, Slant, Title; static GUIStyle st; static readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>(); static readonly Dictionary<int, Texture2D> cut = new Dictionary<int, Texture2D>(); static readonly Dictionary<int, float> ease = new Dictionary<int, float>(); static int salt;
        public static void Reset() { wide.Clear(); tex.Clear(); Sheets.Clear(); cut.Clear(); ease.Clear(); st = null; Body = null; whole = null; }

        // ---- the start of every picture ----
        public static void Begin()
        {
            if (Body == null) { Body = Resources.Load<Font>("SpireFonts/Kanit-Regular"); Bold = Resources.Load<Font>("SpireFonts/Kanit-SemiBold"); Slant = Resources.Load<Font>("SpireFonts/Kanit-Italic"); Title = Resources.Load<Font>("SpireFonts/Cinzel-Bold"); st = new GUIStyle { clipping = TextClipping.Overflow, richText = false }; }
            Scale = Mathf.Min(Screen.height / 1080f, Screen.width / 1500f); W = Screen.width / Scale; H = Screen.height / Scale; GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1)); var m = MKeys.Mouse; Mouse = new Vector2(m.x / Scale, (Screen.height - m.y) / Scale); A = 1; salt = 0; Dim = false; spots.Clear(); HudKeep.Reset(); /* Otto 6/04 */ HudCost.Hook(); HudCost.GcBegin(); /* Otto 6/08 */ HudCost.Begin(); /* Otto 6/01: for the measurement, nothing while it is off */
        }
        public static void End() { HudCost.End(); /* Otto 6/01 */ HudCost.GcEnd(); /* Otto 6/08 */ Click = false; wheel = 0; GUI.color = Color.white; GUI.matrix = Matrix4x4.identity; var t = was; was = spots; spots = t; }
        // the menus drawn at another size, for the pieces that stay on the screen while one plays
        public static void Size(float s) { Scale *= s; W /= s; H /= s; Mouse = Mouse / s; GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1)); }
        // the brushes moved and sized for one part of the screen. The shift is made of whole dots, or fine lines would show
        static float keepS, keepA; static Vector2 keepM; static Matrix4x4 keepX;
        public static void Shift(Vector2 o, float s, float a) { keepS = Scale; keepA = A; keepM = Mouse; keepX = GUI.matrix; var p = new Vector2(Mathf.Round(o.x * Scale), Mathf.Round(o.y * Scale)); Mouse = (Mouse - p / Scale) / s; Scale *= s; A *= a; GUI.matrix = Matrix4x4.TRS(new Vector3(p.x, p.y, 0), Quaternion.identity, new Vector3(Scale, Scale, 1)); }
        public static void Unshift() { Scale = keepS; A = keepA; Mouse = keepM; GUI.matrix = keepX; }
        public static void Feed(bool click, bool held, float w) { if (click) Click = true; Held = held; if (w != 0) wheel = w; }

        // ---- pictures ----
        // Juno: the sheets of the pages that were opened last stay, up to 128 MB; beyond that the one used longest ago goes, never one that was drawn within the last 30 pictures.
        // Every caller draws a sheet in the same picture in which it asks for it, so nobody is left holding one that went. A sheet that went is simply read again when its page opens.
        public static readonly Hold Sheets = new Hold("menu sheets", 128L << 20, 30); static int trimmed = -1;
        static void Trim() { trimmed = Time.frameCount; Hold.Sweep(trimmed); foreach (var k in Sheets.Over(trimmed)) { Texture2D o; if (tex.TryGetValue(k, out o) && o && o != Texture2D.whiteTexture) UnityEngine.Object.Destroy(o); tex.Remove(k); Sheets.Gone(k); } }
        public static Texture2D T(string n)
        {
            if (Time.frameCount != trimmed) Trim();
            Texture2D t; if (tex.TryGetValue(n, out t) && t) { if (t != Texture2D.whiteTexture) Sheets.Use(n, t.width * (long)t.height * 16 / 3, trimmed); return t; } var a = Resources.Load<TextAsset>("SpireMenus/" + n); if (a == null) { tex[n] = Texture2D.whiteTexture; Debug.LogWarning("Spire menus: no picture " + n); return Texture2D.whiteTexture; }
            Mark_.HudSheet.Begin(); long t0_ = System.Diagnostics.Stopwatch.GetTimestamp(); /* Otto 6/08: a mark and a note, nothing else */
            t = new Texture2D(2, 2, TextureFormat.RGBA32, true, Linear) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; t.LoadImage(a.bytes, n != "icons"); Resources.UnloadAsset(a); t.name = n; tex[n] = t;
            Mark_.HudSheet.End(); HudCost.Note("the sheet \"" + n + "\" was read from disk (" + ((System.Diagnostics.Stopwatch.GetTimestamp() - t0_) * 1000.0 / System.Diagnostics.Stopwatch.Frequency).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " ms)"); Sheets.Use(n, t.width * (long)t.height * 16 / 3, trimmed); return t;
        }
        // the skill pictures of the game, cut out one by one so that they can have round corners
        public static Texture2D Skill(int row, int col)
        {
            if (col == 10 && row >= 0 && row < DB.Classes.Length && DB.Classes[row].id == "dance") return DoubleJump.Icon(Linear); int k = row * 14 + col; Texture2D t; if (cut.TryGetValue(k, out t) && t) return t; if (!Looks.Icons) return Texture2D.whiteTexture; int w = Looks.Icons.width / 14, h = Looks.Icons.height / 13; t = new Texture2D(w, h, TextureFormat.RGBA32, true, Linear) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; t.SetPixels(Looks.Icons.GetPixels(col * w, Looks.Icons.height - (row + 1) * h, w, h)); t.Apply(true, true); cut[k] = t; HudCost.Note("a skill picture was cut out (" + row + "," + col + ")"); /* Otto 6/08 */ return t;
        }
        static Color Al(Color c) { c.a *= A; return c; }
        public static Color Of(Color c, float a) { return new Color(c.r, c.g, c.b, c.a * a); }
        public static void Box(float x, float y, float w, float h, Color c, float r = 0) { if (w <= 0 || h <= 0) return; HudCost.Draws++; GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Al(c), 0, r); }
        public static void Edge(float x, float y, float w, float h, Color c, float t, float r) { HudCost.Draws++; GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Al(c), t, r); }
        public static void Pic(Texture t, float x, float y, float w, float h, Color c, float r = 0) { HudCost.Draws++; GUI.DrawTexture(new Rect(x, y, w, h), t, ScaleMode.StretchToFill, true, 0, Al(c), 0, r); }
        public static void Img(string n, float x, float y, float w, float h, Color c) { GUI.color = Al(c); HudCost.Draws++; GUI.DrawTexture(new Rect(x, y, w, h), T(n)); GUI.color = Color.white; }
        public static void Img(string n, float x, float y, float w, float h) { Img(n, x, y, w, h, Color.white); }
        public static void Flip(string n, float x, float y, float w, float h, Color c, bool u, bool v) { GUI.color = Al(c); HudCost.Draws++; GUI.DrawTextureWithTexCoords(new Rect(x, y, w, h), T(n), new Rect(u ? 1 : 0, v ? 1 : 0, u ? -1 : 1, v ? -1 : 1)); GUI.color = Color.white; }
        public static void Part(string n, float x, float y, float w, float h, float u, float v, float uw, float vh, Color c) { GUI.color = Al(c); HudCost.Draws++; GUI.DrawTextureWithTexCoords(new Rect(x, y, w, h), T(n), new Rect(u, 1 - v - vh, uw, vh)); GUI.color = Color.white; }
        // one square of a sheet
        public static void Cell(string n, int i, int cols, float cell, float x, float y, float w, float h, Color c) { if (Faces.Draw(n, i, x, y, w, h, Al(c))) return; var t = T(n); float cw = cell / t.width, ch = cell / t.height; Part(n, x, y, w, h, i % cols * cw, i / cols * ch, cw, ch, c); }
        static float Dot(float v) { return Scale > 0 ? Mathf.Round(v * Scale) / Scale : v; }
        // nine parts: the corners stay, the rest is stretched. b the corner in dots of the picture, u as large as it is drawn
        public static void Nine(string n, float x, float y, float w, float h, float b, float u, Color c, float by = -1, float uy = -1)
        {
            if (Back < 1 && n == "plaque") c.a *= Back; /* HUD-LAY */ var t = T(n); if (by < 0) { by = b; uy = u; } float k = Mathf.Min(1, Mathf.Min(w / 2 / u, h / 2 / uy)); u *= k; uy *= k; float bu = b / t.width, bv = by / t.height; GUI.color = Al(c);
            // the edges lie on whole dots of the screen, or fine lines show between the parts
            float x1 = Dot(x), x2 = Dot(x + u), x3 = Mathf.Max(x2, Dot(x + w - u)), x4 = Dot(x + w), y1 = Dot(y), y2 = Dot(y + uy), y3 = Mathf.Max(y2, Dot(y + h - uy)), y4 = Dot(y + h);
            if (Nines > 0 && !HudKeep.Catching /* Otto 6/04 */ && Whole(t, x1, x2, x3, x4, y1, y2, y3, y4, b, by)) { GUI.color = Color.white; return; }
            for (int j = 0; j < 3; j++) { float Y = j == 0 ? y1 : j == 1 ? y2 : y3, hh = (j == 0 ? y2 : j == 1 ? y3 : y4) - Y, V = j == 0 ? 1 - bv : j == 1 ? bv : 0, vh = j == 1 ? 1 - 2 * bv : bv; if (hh <= .01f) continue; for (int i = 0; i < 3; i++) { float X = i == 0 ? x1 : i == 1 ? x2 : x3, ww = (i == 0 ? x2 : i == 1 ? x3 : x4) - X, U = i == 0 ? 0 : i == 1 ? bu : 1 - bu, uw = i == 1 ? 1 - 2 * bu : bu; if (ww > .01f) { HudCost.Draws++; GUI.DrawTextureWithTexCoords(new Rect(X, Y, ww, hh), t, new Rect(U, V, uw, vh)); } } }
            GUI.color = Color.white;
        }
        /// Otto, step 11, A TEST THAT IS OFF: how the nine-part brush draws. 0: nine pieces, as always. 1: in one piece (one draw call instead of up to nine) wherever that fills exactly the same dots as today,
        /// that is where the corners of both sides come out equally wide. 2: always in one piece; the right and the lower corners may then be one dot wider or narrower than today. Developer menu > Picture
        public static int Nines = 0; /* Otto 6/03: taken back to the old way. The fourth run showed one slider of the Settings page drawn differently in one piece (1,502 dots, where a frame has no middle left), and the rows say it saves nothing that can be told from zero */ static GUIStyle whole;
        // one picture with a border, as Unity's own buttons are drawn: the corners keep their size, the rest is stretched. The border counts in dots of the picture, so the brush is scaled until a corner is as large as it is drawn
        static bool Whole(Texture2D t, float x1, float x2, float x3, float x4, float y1, float y2, float y3, float y4, float b, float by)
        {
            int bi = (int)b, bj = (int)by; float a = x2 - x1, e = y2 - y1; if (Event.current == null || Event.current.type != EventType.Repaint || bi != b || bj != by || bi < 1 || bj < 1 || bi * 2 > t.width || bj * 2 > t.height || a <= .01f || e <= .01f) return false;
            if (Nines < 2 ? Mathf.Abs(x4 - x3 - a) > .001f || Mathf.Abs(y4 - y3 - e) > .001f || x3 - x2 < .5f / Scale || y3 - y2 < .5f / Scale /* Otto 6/03: a middle must be left */ : x4 - x1 < a * 2 - .001f || y4 - y1 < e * 2 - .001f) return false;
            if (whole == null) whole = new GUIStyle(); whole.normal.background = t; var o = whole.border; o.left = o.right = bi; o.top = o.bottom = bj; float sx = a / bi, sy = e / bj; var m = GUI.matrix;
            GUI.matrix = m * Matrix4x4.TRS(new Vector3(x1, y1, 0), Quaternion.identity, new Vector3(sx, sy, 1)); HudCost.Draws++; whole.Draw(new Rect(0, 0, (x4 - x1) / sx, (y4 - y1) / sy), false, false, false, false); GUI.matrix = m; return true;
        }
        static readonly string[] Signs = "hero bag skills quest map book people gear sound screen mouse keys log fish paw horse cup chat party swords heart bolt boot shield sword clock gift hammer scales chest house cards wheel smile door play eye flask plus minus cross left right down up tower rock leaf pot pick pen shirt sort drop sun moon walk camera".Split(' ');
        static Dictionary<string, int> signNo; public static void Sign(string n, float x, float y, float s, Color c) { int i; if (signNo == null) { signNo = new Dictionary<string, int>(); for (int j = 0; j < Signs.Length; j++) if (!signNo.ContainsKey(Signs[j])) signNo[Signs[j]] = j; } if (signNo.TryGetValue(n, out i)) /* HUD-LAY: found at once, not by going through all sixty */ Cell("glyphs", i, 10, 96, x, y, s, s, c); }
        static Matrix4x4 keep; public static void Spin(float x, float y, float deg, float s = 1) { keep = GUI.matrix; GUI.matrix = keep * Matrix4x4.Translate(new Vector3(x, y, 0)) * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, deg), Vector3.one * s) * Matrix4x4.Translate(new Vector3(-x, -y, 0)); } public static void Even() { GUI.matrix = keep; }

        // ---- words ----
        static readonly GUIContent word = new GUIContent(); struct Said { public string s; public int size; public Font f; public bool Same(Said o) { return size == o.size && (object)f == (object)o.f && s == o.s; } } class SaidSame : IEqualityComparer<Said> { public bool Equals(Said a, Said b) { return a.Same(b); } public int GetHashCode(Said a) { return a.s.GetHashCode() * 31 + a.size; } } static readonly Dictionary<Said, float> wide = new Dictionary<Said, float>(new SaidSame());
        // measured once for every word and size, and then known
        public static float Wide(string s, int size, Font f = null) { var k = new Said { s = s, size = Mathf.RoundToInt(size * (f == Title ? 1 : TextSize)), f = f ?? Body }; float v; if (wide.TryGetValue(k, out v)) return v; v = Wide_(s, size, f); if (wide.Count > 3000) { wide.Clear(); HudCost.Note("the remembered widths of 3000 texts were thrown away"); /* Otto 6/08 */ } wide[k] = v; return v; }
        static float Wide_(string s, int size, Font f) { using var mark_ = Mark_.HudWide.Auto(); /* Otto 6/08 */ st.font = f ?? Body; st.fontSize = Mathf.RoundToInt(size * (f == Title ? 1 : TextSize)); st.wordWrap = false; word.text = s; return st.CalcSize(word).x; }
        /// the letters of the screen are drawn once at the start, in the sizes that are used most, so that no sign has to wait for them
        public static void Letters()
        {
            Font b = Resources.Load<Font>("SpireFonts/Kanit-Regular"), s = Resources.Load<Font>("SpireFonts/Kanit-SemiBold"); string all = ""; for (char c = ' '; c < (char)127; c++) all += c;
            foreach (int k in new[] { 15, 16, 17, 18, 19 }) if (b) b.RequestCharactersInTexture(all, k); foreach (int k in new[] { 16, 17, 18, 21, 25, 27 }) if (s) s.RequestCharactersInTexture(all, k);
        }
        public static float Tall(string s, int size, float w, Font f = null) { st.font = f ?? Body; st.fontSize = Mathf.RoundToInt(size * (f == Title ? 1 : TextSize)); st.wordWrap = true; word.text = s; return st.CalcHeight(word, w); }
        static void Put(Rect q, string s, Color c, Color under, float dx, float dy) { if (under.a > .01f) { st.normal.textColor = Al(under); HudCost.Draws++; GUI.Label(new Rect(q.x + dx, q.y + dy, q.width, q.height), s, st); } st.normal.textColor = Al(c); HudCost.Draws++; GUI.Label(q, s, st); }
        // on dark: a soft shadow below. On paper (dark letters) none. What is too long for its line is made smaller, never cut
        public static void Text(float x, float y, float w, float h, string s, int size, Color c, TextAnchor a = TextAnchor.UpperLeft, Font f = null, bool wrap = false)
        {
            if (string.IsNullOrEmpty(s)) return; f = f ?? Body; if (!wrap && s.IndexOf('\n') < 0) { float ww = Wide(s, size, f); if (ww > w && ww > 0) size = Mathf.Max(11, (int)(size * w / ww)); } else if (h > 0 && a == TextAnchor.UpperLeft) while (size > 13 && Tall(s, size, w, f) > h + 2) size--;
            st.font = f; st.fontSize = Mathf.RoundToInt(size * (f == Title ? 1 : TextSize)); st.alignment = a; st.fontStyle = FontStyle.Normal; st.wordWrap = wrap; bool light = c.r + c.g + c.b > 1.95f; Put(new Rect(x, y, w, h), s, c, light ? new Color(.02f, .05f, .12f, .62f * c.a) : Color.clear, 0, 2);
        }
        public static void Head(float x, float y, float w, string s, int size, Color c, TextAnchor a = TextAnchor.UpperLeft) { Text(x, y, w, size * 1.35f, s, size, c, a, Title); }
        public static void Num(float x, float y, float w, float h, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter) { Text(x, y, w, h, s, size, c, a, Bold); }
        // a small number or word over a picture: ringed with dark, so that it can be read on anything
        public static void Ring(float x, float y, float w, float h, string s, int size, Color c, TextAnchor a) { st.font = Bold; st.fontSize = Part_ == 1 ? size : Mathf.RoundToInt(size * Part_) /* HUD-LAY */; st.alignment = a; st.wordWrap = false; st.normal.textColor = Al(new Color(.03f, .07f, .14f, .9f * c.a)); for (int i = 0; i < 8; i++) { float q = i * .7854f; HudCost.Draws++; GUI.Label(new Rect(x + Mathf.Cos(q) * 1.8f, y + Mathf.Sin(q) * 1.8f, w, h), s, st); } st.normal.textColor = Al(c); HudCost.Draws++; GUI.Label(new Rect(x, y, w, h), s, st); }

        // ---- the hand: mouse, or arrow keys and a pad that go from place to place ----
        static List<Rect> spots = new List<Rect>(), was = new List<Rect>(); public static bool Keys; static Rect on;
        public static bool Over(float x, float y, float w, float h) { return !Dim && Mouse.x >= x && Mouse.x <= x + w && Mouse.y >= y && Mouse.y <= y + h; }
        public static bool Point(float x, float y, float w, float h) { if (Dim) return false; spots.Add(new Rect(x, y, w, h)); if (Keys) return Mathf.Abs(on.x - x) < 1 && Mathf.Abs(on.y - y) < 1 && Mathf.Abs(on.width - w) < 1; return Over(x, y, w, h); }
        public static bool Hit(float x, float y, float w, float h) { if (!Click || Dim) return false; bool o = Keys ? Mathf.Abs(on.x - x) < 1 && Mathf.Abs(on.y - y) < 1 && Mathf.Abs(on.width - w) < 1 : Over(x, y, w, h); if (!o) return false; Click = false; Sfx.Play("tick", .5f); return true; }
        public static bool TakeClick() { if (!Click || Dim) return false; Click = false; return true; }
        public static void Go(int dx, int dy)
        {
            if (was.Count == 0) return; if (!Keys) { Keys = true; on = was[0]; float d0 = 1e9f; foreach (var r in was) { float d = (r.center - Mouse).magnitude; if (d < d0) { d0 = d; on = r; } } return; }
            float best = 1e9f; Rect to = on; var c = on.center; foreach (var r in was) { var d = r.center - c; float al = d.x * dx + d.y * dy, side = Mathf.Abs(d.x * dy) + Mathf.Abs(d.y * dx); if (al < 4) continue; float s = al + side * 2.4f; if (s < best) { best = s; to = r; } } on = to;
        }
        public static void MouseMoved() { Keys = false; }
        public static float Wheel(float x, float y, float w, float h) { if (wheel == 0 || !Over(x, y, w, h)) return 0; float v = wheel; wheel = 0; return v; }
        // a value that runs softly to where it should be; one for each place on the screen
        public static float Ease(float x, float y, bool up, float speed = 12) { int k = ((int)(x * 2) * 7919 + (int)(y * 2)) * 31 + salt + Menus.PageNo * 131071; float v; ease.TryGetValue(k, out v); if (ease.Count > 3000) ease.Clear(); v = Mathf.MoveTowards(v, up ? 1 : 0, Time.unscaledDeltaTime * speed); ease[k] = v; return v * v * (3 - 2 * v); }
        public static float Pulse(float speed = 3) { return .5f + .5f * Mathf.Sin(Time.unscaledTime * speed); }

        // ---- plates ----
        public static void Plate(float x, float y, float w, float h, float a = .94f, bool frame = true) { if (Back < 1) { if (Back <= 0) return; Nine("plate", x, y, w, h, 56, 28, Of(Night, a * Back)); return; } /* HUD-LAY */ Nine("shadow", x - 34, y - 30, w + 68, h + 72, 96, 60, Of(Color.white, .75f)); Nine("plate", x, y, w, h, 56, 28, Of(Night, a)); Img("brush", x + 8, y + 8, w - 16, h - 16, new Color(.50f, .78f, .95f, .95f)); if (frame) Nine("frame", x, y, w, h, 56, 28, Color.white); }
        public static void Page(float x, float y, float w, float h) { Nine("shadow", x - 34, y - 30, w + 68, h + 72, 96, 60, Of(Color.white, .8f)); Nine("plate", x, y, w, h, 56, 28, new Color(.955f, .90f, .79f)); Pic(T("paper"), x + 13, y + 1.5f, w - 26, h - 3, Color.white); Pic(T("paper"), x + 1.5f, y + 14, w - 3, h - 28, Color.white); Nine("frameink", x + 5, y + 5, w - 10, h - 10, 56, 28, new Color(.66f, .48f, .27f, .85f)); }
        public static void Card(float x, float y, float w, float h, Color c) { if (Back < 1) c.a *= Back; /* HUD-LAY */ Nine("card", x, y, w, h, 24, 12, c); } public static void CardRim(float x, float y, float w, float h, Color c) { Nine("cardrim", x, y, w, h, 24, 12, c); }
        public static void Corners(float x, float y, float w, float h, float s, Color c) { Flip("corner", x, y, s, s, c, false, false); Flip("corner", x + w - s, y, s, s, c, true, false); Flip("corner", x, y + h - s, s, s, c, false, true); Flip("corner", x + w - s, y + h - s, s, s, c, true, true); }
        public static void Rule(float x, float y, float w, Color c) { float h = 32, k = Mathf.Min(1, w / 512); h *= k; Img("rule", x, y - h / 2, w, h, c); }
        public static void Line(float x, float y, float w, Color c) { Img("tail", x, y - 8, w, 16, c); }
        // a heading over a group: words and a line that runs out
        public static void Section(float x, float y, float w, string s, bool paper = false, int size = 21) { var c = paper ? InkGold : Gold; float n = Mathf.Min(w, Wide(s, size, Bold)); Text(x, y, w, 32, s, size, c, TextAnchor.MiddleLeft, Bold); if (w - n > 70) Line(x + n + 14, y + 17, w - n - 14, Of(c, .75f)); }

        // ---- things to press ----
        public static bool Btn(float x, float y, float w, float h, string s, bool main = false, bool can = true, int size = 21, string sign = null, bool paper = false)
        {
            bool o = can && Point(x, y, w, h); float e = Ease(x, y, o); var c = !can ? new Color(.30f, .37f, .45f, paper ? .55f : .75f) : main ? Color.Lerp(Warm(Accent), Color.white, .10f * e) : paper ? Color.Lerp(new Color(.25f, .40f, .53f), new Color(.33f, .53f, .68f), e) : Color.Lerp(new Color(.18f, .33f, .46f), new Color(.28f, .48f, .62f), e);
            if (e > .01f) Nine("btn", x - 5 * e, y - 3 * e, w + 10 * e, h + 6 * e, 80, 28, new Color(1, .86f, .55f, .28f * e), 40, 22); Nine("btn", x, y, w, h, 80, h * .36f, c, 50, h * .45f); if (can) Nine("btnrim", x, y, w, h, 80, h * .36f, main ? Color.white : Of(Color.white, .55f + .45f * e), 50, h * .45f); else Nine("btnink", x, y, w, h, 80, h * .36f, new Color(1, 1, 1, .22f), 50, h * .45f);
            float gw = sign != null ? h * .5f + 8 : 0, tw = Mathf.Min(w - h * .7f - gw, Wide(s, size, Bold)), X = x + (w - tw - gw) / 2; var t = can ? Color.Lerp(Cream, Color.white, e) : new Color(.72f, .78f, .84f, .85f); if (sign != null) Sign(sign, X, y + h * .25f, h * .5f, t); Text(X + gw, y - 1, tw + 2, h, s, size, t, TextAnchor.MiddleLeft, Bold); return can && Hit(x, y, w, h);
        }
        // an accent strong enough for a button with light words on it
        public static Color Warm(Color c) { float h, s, v; Color.RGBToHSV(c, out h, out s, out v); return Color.HSVToRGB(h, Mathf.Clamp(s, .45f, .80f), Mathf.Clamp(v, .50f, .68f)); }
        static Color litOf = new Color(-1, 0, 0), lit; public static Color Lit(Color c) { if (c.r == litOf.r && c.g == litOf.g && c.b == litOf.b) return lit; /* HUD-LAY: the same colour as the last time, as for ten boxes in a row */ float h, s, v; Color.RGBToHSV(c, out h, out s, out v); litOf = c; return lit = Color.HSVToRGB(h, Mathf.Min(s, .58f), Mathf.Max(v, .95f)); }
        public static bool Mini(float x, float y, float s, string sign, bool can = true, bool paper = false) { bool o = can && Point(x, y, s, s); float e = Ease(x, y, o); Img("disc", x - 3, y - 3, s + 6, s + 6, can ? Color.white : new Color(.6f, .65f, .7f, .6f)); if (e > 0) Img("discfill", x + 2, y + 2, s - 4, s - 4, Of(Warm(Accent), e)); Sign(sign, x + s * .25f, y + s * .25f, s * .5f, can ? Cream : new Color(1, 1, 1, .35f)); return can && Hit(x, y, s, s); }
        public static void KeyCap(float x, float y, string k, float h = 30) { float w = CapW(k, h); Nine("key", x, y, w, h, 34, h * .36f, Color.white); Text(x, y - h * .05f, w, h * .94f, k, Mathf.RoundToInt(h * .55f), Ink, TextAnchor.MiddleCenter, Bold); } public static float CapW(string k, float h = 30) { return Mathf.Max(h, Wide(k, Mathf.RoundToInt(h * .55f), Bold) + h * .6f); }
        // key and word, one after another, in the middle of x
        public static void Hints(float cx, float y, params string[] s) { float w = 0; for (int i = 0; i < s.Length; i += 2) w += CapW(s[i], 28) + 8 + Wide(s[i + 1], 17) + 30; float x = cx - (w - 30) / 2; for (int i = 0; i < s.Length; i += 2) { KeyCap(x, y, s[i], 28); x += CapW(s[i], 28) + 8; Text(x, y, 400, 28, s[i + 1], 17, Soft, TextAnchor.MiddleLeft); x += Wide(s[i + 1], 17) + 30; } }
        // a row of names, one of them chosen
        public static int Chips(float x, float y, float w, string[] n, int on, float h = 42, bool paper = false, int size = 19)
        {
            int hit = -1; float gap = 8, tot = 0; var ws = new float[n.Length]; for (int i = 0; i < n.Length; i++) { ws[i] = Wide(n[i], size, Bold) + 40; tot += ws[i] + gap; } float k = Mathf.Min(1, w / (tot - gap)), X = x; for (int i = 0; i < n.Length; i++) { float ww = ws[i] * k; bool o = Point(X, y, ww, h); float e = Ease(X, y, o), q = Ease(X, y + .5f, i == on); Card(X, y, ww, h, Color.Lerp(paper ? new Color(.80f, .69f, .50f, .45f + .3f * e) : new Color(.16f, .30f, .42f, .80f + .2f * e), Warm(Accent), q)); if (q > 0 || e > 0) CardRim(X, y, ww, h, Of(Gold, Mathf.Max(q, e * .6f))); Text(X + 8, y - 1, ww - 16, h, n[i], size, paper && i != on ? Ink : i == on ? Color.white : Cream, TextAnchor.MiddleCenter, Bold); if (Hit(X, y, ww, h)) hit = i; X += ww + gap * k; } return hit;
        }
        public static float Bar(float x, float y, float w, float h, float v, Color c, bool paper = false) { v = Mathf.Clamp01(v); if (paper) { Box(x, y, w, h, new Color(.62f, .48f, .30f, .35f), h / 2); } else Nine("bar", x - 2, y - 2, w + 4, h + 4, 24, h / 2 + 2, Color.white); if (v > 0) Nine("barfill", x, y, Mathf.Max(h, w * v), h, 24, h / 2, c); return v; }
        static int drag = -1; public static void Drop() { drag = -1; } public static bool Dragging { get { return drag >= 0; } }
        public static bool Slide(int id, float x, float y, float w, ref float v, float lo, float hi, float step, bool paper = false)
        {
            float k = Mathf.InverseLerp(lo, hi, v), old = v; bool o = Point(x - 10, y, w + 20, 36); float e = Ease(x, y, o || drag == id); Bar(x, y + 12, w, 12, k, Lit(Accent), paper); float s = 32 + 6 * e; Img("knob", x + w * k - s / 2, y + 18 - s / 2, s, s); if (Click && !Dim && Over(x - 14, y, w + 28, 36)) { Click = false; drag = id; } if (!Held) drag = drag == id ? -1 : drag; if (drag == id) v = Mathf.Round(Mathf.Lerp(lo, hi, Mathf.Clamp01((Mouse.x - x) / w)) / step) * step; else if (o) { float q = Wheel(x - 14, y, w + 28, 36); if (q != 0) v = Mathf.Clamp(v + step * Mathf.Sign(q), lo, hi); } if (Keys && o && Click) { Click = false; v = v + step > hi + .001f ? lo : v + step; } return Mathf.Abs(v - old) > 1e-5f;
        }
        public static bool Switch(float x, float y, bool on) { bool o = Point(x, y, 78, 38); float e = Ease(x, y, o), q = Ease(x, y + .5f, on); Nine("bar", x, y, 78, 38, 24, 19, Color.white); if (q > 0) Nine("barfill", x + 3, y + 3, 72, 32, 24, 16, Of(Warm(Accent), q)); Img("knob", x + 2 + 40 * q - e, y + 1 - e, 36 + 2 * e, 36 + 2 * e); return Hit(x, y, 78, 38); }
        public static void Bar_(float x, float y, float h, int top, int rows, int all) { if (all <= rows) return; Box(x, y, 6, h, new Color(1, 1, 1, .12f), 3); float k = rows / (float)all; Box(x, y + h * top / all, 6, h * k, Of(Gold, .85f), 3); }

        // ---- places for things ----
        // one square with something in it. rare < 0: no colour. Says whether it was pressed
        public static bool Slot(float x, float y, float s, int rare, bool on, bool can = true, bool paper = false) { bool o = Point(x, y, s, s); float e = Ease(x, y, o); Img("slot", x, y, s, s); if (rare >= 0) Img("slotrare", x, y, s, s, Of(Gear.RareC[rare], can ? .92f : .4f)); if (e > 0) Img("slotover", x, y, s, s, Of(Color.white, e * .9f)); if (on) { float g = s * .333f / 2; Img("slotsel", x - g, y - g, s + 2 * g, s + 2 * g); } return Hit(x, y, s, s); }
        public static void Item(string k, float x, float y, float s, float a = 1) { if (k == "$") { Img("coin", x + s * .1f, y + s * .1f, s * .8f, s * .8f, Of(Color.white, a)); return; } var i = MD.Item(k); if (i != null) { if (k == Refine.Stone) Img("refstone", x, y, s, s, Of(Color.white, a)); else Cell("items", i.ic, 10, 160, x, y, s, s, Of(Color.white, a)); } }
        public static void Piece(string id, int c, float x, float y, float s, float a = 1) { int i; var sh = Gear.Sheet(id, c, out i); if (i >= 0) Cell(sh, i, 12, 192, x, y, s, s, Of(Color.white, a)); int d = Gear.Dye(c); if (d > 0 && d < 11) { Img("pip", x + s * .72f, y + s * .04f, s * .22f, s * .22f, new Color(.05f, .08f, .15f, .9f)); Img("pip", x + s * .745f, y + s * .065f, s * .17f, s * .17f, Looks.Hex(MD.F.dyes[d - 1])); } int p = Gear.Plus(c); if (p > 0) Ring(x, y + s - Mathf.Max(18, s * .34f), s, Mathf.Max(18, s * .34f), "+" + p, Mathf.Clamp((int)(s * .26f), 13, 30), Of(p > 6 ? Gold : Cream, a), TextAnchor.LowerLeft); }
        public static void Coin(float x, float y, float h, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft) { float w = Wide(s, size, Bold), t = h * .82f + 6 + w; if (a == TextAnchor.MiddleRight) x -= t; else if (a == TextAnchor.MiddleCenter) x -= t / 2; Img("coin", x, y + h * .09f, h * .82f, h * .82f); Text(x + h * .82f + 6, y, w + 4, h, s, size, c, TextAnchor.MiddleLeft, Bold); }
        // a face in a frame
        public static void Face(string sheet, int i, int cols, float cell, float x, float y, float s, Color back, bool round = false, float a = 1) { if (round) { Img("disc", x - s * .04f, y - s * .04f, s * 1.08f, s * 1.08f, Of(Color.white, a)); } else { Card(x, y, s, s, Of(back, a)); Img("glow", x + s * .1f, y, s * .8f, s * .8f, new Color(1, .93f, .78f, .30f * a)); } Cell(sheet, i, cols, cell, x + (round ? s * .13f : 3), y + (round ? s * .08f : 3), s - (round ? s * .26f : 6), s - (round ? s * .26f : 6), Of(Color.white, a)); if (!round) CardRim(x, y, s, s, Of(Gold, .9f * a)); }
        // a soft dark cloud behind words that stand over the open world
        public static void Veil(float x, float y, float w, float h, float a = .8f) { if (Back > 0) Nine("veil", x - 90, y - 74, w + 180, h + 148, 150, 120, Of(Color.white, a * Back)); } // HUD-LAY: Back
        public static void Wash(float a) { Pic(T("night"), 0, 0, W, H, Of(Color.white, a)); }
        public static void Empty(float x, float y, float w, float h, string head, string text, bool paper = false) { float s = Mathf.Min(150, h * .42f), t = Tall(text, 19, Mathf.Min(w - 60, 560)), Y = y + Mathf.Max(0, (h - s * 1.5f - 60 - t) / 2); Img("lantern", x + w / 2 - s / 2, Y, s, s * 1.5f); Text(x + 20, Y + s * 1.5f + 8, w - 40, 36, head, 25, paper ? Ink : Cream, TextAnchor.MiddleCenter, Bold); float tw = Mathf.Min(w - 60, 560); Text(x + (w - tw) / 2, Y + s * 1.5f + 48, tw, t, text, 19, paper ? InkSoft : Soft, TextAnchor.UpperCenter, null, true); }
        public static void Offline(float x, float y, float w) { Card(x, y, w, 40, new Color(.52f, .30f, .20f, .9f)); CardRim(x, y, w, 40, Of(Gold, .7f)); Img("lock", x + 14, y + 9, 22, 22, Gold); Text(x + 46, y, w - 56, 40, "Not connected yet. This works as soon as the game has a server.", 18, Cream, TextAnchor.MiddleLeft); }
    }
}
