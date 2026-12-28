// Everything drawn over the picture: the fight, the menus, the choice of a class and the creator. The mouse is read by In, so it works with either input system.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public enum Panel { None, Pick, Levels, Talents, Pause, Won, Fell, Test }

    public class Pop { public Vector3 p; public string s; public Color c; public float t, size, dx, tilt; }
    public static class Pops
    {
        public static readonly Color Plain = new Color(1, .97f, .90f), Big = new Color(1, .80f, .30f), Good = new Color(.55f, 1, .80f), Bad = new Color(1, .45f, .42f), Block = new Color(.72f, .82f, 1); public static readonly List<Pop> All = new List<Pop>();
        public static void Say(Vector3 at, string s, Color c) { if (All.Count > 60) All.RemoveAt(0); bool n = s.Length > 0 && char.IsDigit(s[0]); All.Add(new Pop { p = at, s = s, c = c, size = c == Big ? 46 : n ? 31 : 25, dx = UnityEngine.Random.Range(-34f, 34f), tilt = UnityEngine.Random.Range(-9f, 9f) }); }
        public static void Tick(float dt) { for (int i = All.Count - 1; i >= 0; i--) { All[i].t += dt; if (All[i].t > .95f) All.RemoveAt(i); } }
        public static void Clear() { All.Clear(); }
    }

    public static partial class Hud
    {
        public static float Red; static string note = ""; static float noteT, noteL; static Panel panel; static bool click, held; static Vector2 mouse; static float scale = 1, W, H, age, fps = 60, hpLag = 1, bossLag = 1, comboPop; static int comboWas; static GUIStyle st; static int sel; static Font body, bold, slant, title;
        static readonly Color Ink = new Color(.085f, .070f, .175f, .88f), Ink2 = new Color(.16f, .13f, .30f, .92f), Cream = new Color(1, .97f, .90f), Dim = new Color(.78f, .76f, .90f), GoldC = new Color(1, .80f, .42f), Mint = new Color(.45f, .95f, .86f), Lilac = new Color(.62f, .52f, .98f), No = new Color(.50f, .48f, .62f);
        public static bool Open { get { return panel != Panel.None; } } public static bool Paused { get { return panel != Panel.None && panel != Panel.Pick && panel != Panel.Test && Game.Now != Mode.City; } } public static Panel Now { get { return panel; } }
        // the creator
        public static int Tab; static readonly string[] Tabs = { "Class", "Body", "Face", "Hair", "Colour" }; static int drag = -1; static bool dirty; static float dirtyT; public static float Turn, TurnV; static Texture2D wheel, fade, ball; static Color hsv; static int colourOf;

        public static void Reset() { panel = Panel.None; note = ""; Red = 0; st = null; wheel = fade = ball = null; body = null; Tab = 0; drag = -1; }
        public static void Show(Panel p) { panel = p; sel = 0; click = false; age = 0; drag = -1; if (!In.Robot) { Cursor.lockState = p == Panel.None ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = p != Panel.None; } }
        public static void Note(string s, float t) { note = s; noteT = noteL = t; }
        public static void Tick(float dt)
        {
            age += dt; Red = Mathf.Max(0, Red - dt * 2); noteT -= dt; comboPop = Mathf.Max(0, comboPop - dt * 5); held = In.Fire; if (In.FireDown) click = true; if (!held) drag = -1; if (Time.unscaledDeltaTime > 0) fps = Mathf.Lerp(fps, 1 / Time.unscaledDeltaTime, .05f);
            if (panel == Panel.Pick) { if (drag == 99) TurnV = In.Look.x * 6; Turn += TurnV * dt * 1.6f; TurnV *= Mathf.Exp(-5 * dt); if (dirty && (dirtyT -= dt) <= 0) { dirty = false; dirtyT = .05f; Game.I.Redress(); } }
            if (In.Down(Act.Photo)) Photo.Take(null);
            if (In.Down(Act.Pause)) { if (panel == Panel.None) Show(Panel.Pause); else if (panel == Panel.Pause || panel == Panel.Talents || panel == Panel.Levels || panel == Panel.Test) Show(Panel.None); }
            else if (In.Down(Act.Tree) && (panel == Panel.None || panel == Panel.Talents)) Show(panel == Panel.None ? Panel.Talents : Panel.None);
            else if (In.Down(Act.Test) && (panel == Panel.None || panel == Panel.Test || panel == Panel.Pause)) Show(panel != Panel.Test ? Panel.Test : Panel.None);
            else if (panel == Panel.Pick && In.Down(Act.LockOn)) Tab = (Tab + 4) % 5; else if (panel == Panel.Pick && In.Down(Act.Use)) Tab = (Tab + 1) % 5;
            if (panel == Panel.Talents) for (int i = 0; i < 10; i++) if (In.Down(Act.S1 + i)) { Game.I.hero.Bind(i, sel); Game.I.Save(); }
        }

        // ---- brushes ----
        static Texture2D Make(int w, int h, Func<float, float, Color> f) { var t = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; var c = new Color[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) c[y * w + x] = f((x + .5f) / w, (y + .5f) / h); t.SetPixels(c); t.Apply(); return t; }
        static void Set()
        {
            if (st == null) st = new GUIStyle(GUI.skin.label) { clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0), richText = false };
            if (body == null) { body = Resources.Load<Font>("SpireFonts/Kanit-Regular"); bold = Resources.Load<Font>("SpireFonts/Kanit-SemiBold"); slant = Resources.Load<Font>("SpireFonts/Kanit-Italic"); title = Resources.Load<Font>("SpireFonts/Cinzel-Bold"); }
            if (fade == null) { fade = Make(64, 1, (x, y) => new Color(1, 1, 1, x * x * (3 - 2 * x))); ball = Make(64, 64, (x, y) => { float r = new Vector2(x - .5f, y - .5f).magnitude * 2; return new Color(1, 1, 1, Mathf.Clamp01((1 - r) * 24)); }); wheel = Make(96, 64, (x, y) => Color.HSVToRGB(x, y < .5f ? 1 : 1 - (y - .5f) * 2, y < .5f ? y * 2 : 1)); }
        }
        static void Box(float x, float y, float w, float h, Color c, float r = 0) { if (w <= 0 || h <= 0) return; GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, r); }
        static void Edge(float x, float y, float w, float h, Color c, float t, float r) { GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, t, r); }
        static void Fade(float x, float y, float w, float h, Color c, bool left = false) { GUI.color = c; if (left) GUI.DrawTextureWithTexCoords(new Rect(x, y, w, h), fade, new Rect(1, 0, -1, 1)); else GUI.DrawTexture(new Rect(x, y, w, h), fade); GUI.color = Color.white; }
        static void Dot(float x, float y, float r, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(x - r, y - r, r * 2, r * 2), ball); GUI.color = Color.white; }
        // everything between Lean and Even stands aslant around x, y
        static Matrix4x4 keep; static void Lean(float x, float y, float k = -.22f) { keep = GUI.matrix; var m = Matrix4x4.identity; m.m01 = k; m.m03 = -k * y; GUI.matrix = keep * m; } static void Even() { GUI.matrix = keep; }
        static void Spin(float x, float y, float deg, float s = 1) { keep = GUI.matrix; GUI.matrix = keep * Matrix4x4.Translate(new Vector3(x, y, 0)) * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, deg), Vector3.one * s) * Matrix4x4.Translate(new Vector3(-x, -y, 0)); }
        static void Gem(float x, float y, float r, Color c) { Spin(x, y, 45); Box(x - r, y - r, r * 2, r * 2, c, 1); Even(); }
        static Font face; static void Text(float x, float y, float w, float h, string s, int size, Color c, TextAnchor a = TextAnchor.UpperLeft, bool strong = false, bool wrap = false, float ink = .55f)
        {
            st.font = face != null ? face : strong ? bold : body; st.fontSize = size; st.alignment = a; st.fontStyle = FontStyle.Normal; st.wordWrap = wrap; var q = new Rect(x, y, w, h); st.normal.textColor = new Color(.05f, .03f, .14f, c.a * ink); GUI.Label(new Rect(x + 1, y + 2, w, h), s, st); if (ink > .8f) { GUI.Label(new Rect(x - 1.5f, y, w, h), s, st); GUI.Label(new Rect(x + 1.5f, y, w, h), s, st); GUI.Label(new Rect(x, y - 1.5f, w, h), s, st); } st.normal.textColor = c; GUI.Label(q, s, st);
        }
        static void Head(float x, float y, float w, string s, int size, Color c, TextAnchor a = TextAnchor.UpperLeft) { face = title; Text(x, y, w, size * 1.4f, s, size, c, a); face = null; }
        static float Wide(string s, int size, Font f) { st.font = f; st.fontSize = size; st.wordWrap = false; return st.CalcSize(new GUIContent(s)).x; }
        static bool Over(float x, float y, float w, float h) { return mouse.x >= x && mouse.x <= x + w && mouse.y >= y && mouse.y <= y + h; }
        static bool Hit(float x, float y, float w, float h) { if (!click || !Over(x, y, w, h)) return false; click = false; Sfx.Play("tick", .5f); return true; }
        static void Sheet(float x, float y, float w, float h, string head = null, string sub = null) { Box(x - 6, y - 6, w + 12, h + 12, new Color(.05f, .03f, .12f, .35f), 16); Box(x, y, w, h, Ink, 12); Fade(x + 12, y, w * .7f, 3, GoldC, true); Edge(x, y, w, h, new Color(Lilac.r, Lilac.g, Lilac.b, .28f), 1.5f, 12); if (head != null) { Gem(x + 34, y + 42, 7, GoldC); Head(x + 54, y + 18, w - 80, head, 34, Cream); if (sub != null) Text(x + 56, y + 62, w - 90, 28, sub, 19, Dim); } }
        static bool Btn(float x, float y, float w, float h, string s, bool on = false, bool can = true, int size = 23)
        {
            bool o = can && Over(x, y, w, h); float k = o ? 6 : 0; Lean(x, y + h / 2); Box(x - k, y, w + k * 2, h, !can ? new Color(.14f, .12f, .22f, .75f) : on ? new Color(.40f, .30f, .82f, .97f) : o ? new Color(.30f, .24f, .60f, .97f) : Ink2, 5); if (can) Box(x - k, y, 5, h, on || o ? GoldC : Mint, 2); if (on || o) Fade(x + w * .3f, y + h - 2, w * .7f + k, 2, GoldC); Even();
            Text(x + 14, y, w - 28, h, s, size, can ? on || o ? Color.white : Cream : No, TextAnchor.MiddleCenter, on || o); return can && Hit(x, y, w, h);
        }
        static void Icon(float x, float y, float s, int row, int col, float a = 1) { if (!Looks.Icons) return; GUI.color = new Color(1, 1, 1, a); GUI.DrawTextureWithTexCoords(new Rect(x, y, s, s), Looks.Icons, new Rect(col / 14f, 1 - (row + 1) / 13f, 1 / 14f, 1 / 13f)); GUI.color = Color.white; }
        static void Tile(float x, float y, float s, int row, int col, Color c, bool on, float a = 1) { Lean(x, y + s / 2, -.12f); Box(x - 3, y - 3, s + 6, s + 6, new Color(.06f, .04f, .14f, .9f), 9); Icon(x, y, s, row, col, a); Edge(x - 3, y - 3, s + 6, s + 6, on ? GoldC : new Color(c.r, c.g, c.b, .75f * a), on ? 3 : 2, 9); Even(); }
        static void Bar(float x, float y, float w, float h, float v, float lag, Color a, Color b)
        {
            Lean(x, y + h / 2, -.5f); Box(x - 3, y - 3, w + 6, h + 6, new Color(.06f, .04f, .14f, .85f), 3); Box(x, y, w, h, new Color(.24f, .20f, .36f, .9f), 2); if (lag > v) Box(x, y, w * Mathf.Clamp01(lag), h, new Color(1, .93f, .75f, .85f), 2); float q = w * Mathf.Clamp01(v); Box(x, y, q, h, a, 2); if (q > 2) { var c = GUI.color; GUI.color = b; GUI.DrawTexture(new Rect(x, y, q, h), fade); GUI.color = c; Box(x, y + 1, q, h * .28f, new Color(1, 1, 1, .28f), 1); Box(x + q - 3, y, 3, h, new Color(1, 1, 1, .8f)); } Even();
        }

        public static void Draw()
        {
            if (Event.current.type != EventType.Repaint || Game.I == null || Game.I.hero == null) return; Set();
            scale = Mathf.Min(Screen.height / 1080f, Screen.width / 1500f); W = Screen.width / scale; H = Screen.height / scale; GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1)); var m = In.Pointer; mouse = new Vector2(m.x / scale, (Screen.height - m.y) / scale); var P = Game.I.hero;
            if (Red > 0) { var c = new Color(1, .12f, .20f, Red * .42f); Fade(0, 0, W * .22f, H, c, true); Fade(W * .78f, 0, W * .22f, H, c); }
            DevLine(P); if (panel != Panel.Pick && !Dev.NoText) { DrawPops(); if (!P.peace) DrawFight(P); else DrawCity(P); }
            if (noteT > 0 && note != "") { float a = Mathf.Clamp01(noteT * 2.5f) * Mathf.Clamp01((noteL - noteT) * 5 + .15f), nw = Mathf.Min(W - 80, Wide(note, 32, bold) + 160), dx = (1 - Mathf.Clamp01((noteL - noteT) * 5)) * 60; var c = new Color(.07f, .05f, .17f, .78f * a); Fade(W / 2 - nw / 2 - dx, H * .2f, nw / 2, 58, c); Fade(W / 2 - dx, H * .2f, nw / 2, 58, c, true); var g = new Color(GoldC.r, GoldC.g, GoldC.b, a * .9f); Fade(W / 2 - nw / 2, H * .2f, nw / 2, 2, g); Fade(W / 2, H * .2f, nw / 2, 2, g, true); Fade(W / 2 - nw / 2, H * .2f + 56, nw / 2, 2, g); Fade(W / 2, H * .2f + 56, nw / 2, 2, g, true); Text(0 - dx, H * .2f, W, 58, note, 32, new Color(Cream.r, Cream.g, Cream.b, a), TextAnchor.MiddleCenter, true); }
            Text(W - 130, 8, 118, 24, Mathf.RoundToInt(fps) + " fps", 16, new Color(1, 1, 1, .6f), TextAnchor.UpperRight);
            switch (panel) { case Panel.Pick: Pick(); break; case Panel.Levels: Levels(); break; case Panel.Talents: Talents(P); break; case Panel.Pause: Pause(); break; case Panel.Won: Won(P); break; case Panel.Fell: Fell(); break; case Panel.Test: DevMenu(P); break; }
            click = false; GUI.matrix = Matrix4x4.identity;
        }
        static void DrawPops()
        {
            foreach (var p in Pops.All) { var s = Cam.C.WorldToScreenPoint(p.p); if (s.z < 0) continue; float k = p.t / .95f, z = k < .12f ? Mathf.Lerp(2.1f, 1, k / .12f) : 1 - Mathf.Max(0, k - .6f) * .5f, x = s.x / scale + p.dx * (1 + k), y = H - s.y / scale - 70 * (1 - (1 - k) * (1 - k)); Spin(x, y, p.tilt * (1 - k), z); face = slant; Text(x - 200, y - 34, 400, 68, p.s, (int)p.size, new Color(p.c.r, p.c.g, p.c.b, Mathf.Clamp01((1 - k) * 2.8f)), TextAnchor.MiddleCenter, true, false, .95f); face = null; Even(); }
        }
        static void DrawCity(Hero P)
        {
            Fade(0, 14, 470, P.Points > 0 ? 104 : 78, new Color(.07f, .05f, .17f, .72f), true); Icon(20, 24, 56, Game.I.classI, 12); Edge(20, 24, 56, 56, GoldC, 2, 8); Text(90, 20, 400, 36, P.c.name, 27, Cream, TextAnchor.UpperLeft, true); Text(90, 54, 400, 26, "Level " + P.level, 18, Dim); if (P.Points > 0) Text(24, 88, 500, 26, P.Points + (P.Points == 1 ? " talent point to spend (L)" : " talent points to spend (L)"), 18, GoldC);
            Text(24, H - 36, 900, 26, "WASD move    Shift run    X jump    L talents    Esc menu    ` dev mode    F2 photo", 16, new Color(1, 1, 1, .75f), TextAnchor.UpperLeft, false, false, .8f);
            if (Game.I.here != null && panel == Panel.None) { float w = Wide(Game.I.here.say, 26, bold) + 130, x = W / 2 - w / 2, y = H * .72f + 3 * Mathf.Sin(Time.unscaledTime * 3); Box(x, y, w, 56, Ink, 28); Edge(x, y, w, 56, GoldC, 2, 28); Box(x + 10, y + 9, 38, 38, Cream, 9); Text(x + 10, y + 9, 38, 38, "E", 24, new Color(.15f, .1f, .3f), TextAnchor.MiddleCenter, true, false, 0); Text(x + 62, y, w - 80, 56, Game.I.here.say, 26, Cream, TextAnchor.MiddleLeft, true); }
        }
        static readonly string[] KeyName = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0" };
        static void DrawFight(Hero P)
        {
            int row = Game.I.classI; float dt = Time.unscaledDeltaTime, hp = P.hp / 100; hpLag = hpLag < hp ? hp : Mathf.MoveTowards(hpLag, hp, dt * .35f); bool drunk = P.c.res == "drunk", mana = P.c.res == "mana"; float w = 420, y = H - 168, cx = W / 2;
            // life to the left of the middle, strength to the right, stamina under both
            Bar(cx - w - 14, y, w, 22, hp, hpLag, P.hp < 30 ? new Color(1, .22f, .30f) : new Color(.88f, .20f, .38f), new Color(1, .55f, .50f)); Bar(cx + 14, y, w, 22, P.energy / 100, 0, mana ? new Color(.28f, .42f, 1) : drunk ? new Color(.95f, .52f, .12f) : new Color(.52f, .44f, .95f), mana ? new Color(.45f, .90f, 1) : drunk ? new Color(1, .85f, .40f) : new Color(.80f, .78f, 1)); Bar(cx - 190, y + 32, 380, 7, P.stamina / 100, 0, P.winded ? new Color(1, .35f, .35f) : new Color(.35f, .85f, .62f), new Color(.80f, 1, .75f));
            Text(cx - w - 14, y - 27, 300, 26, "HP  " + Mathf.CeilToInt(P.hp), 18, Cream, TextAnchor.UpperLeft, true); Text(cx + 14 + w - 300, y - 27, 300, 26, (mana ? "Mana  " : drunk ? "Drink  " : "Energy  ") + (int)P.energy, 18, Cream, TextAnchor.UpperRight, true);
            int n = 10; float s = 62, g = 13, bx = cx - (n * (s + g) - g) / 2, by = H - 106;
            for (int i = 0; i < n; i++)
            {
                float X = bx + i * (s + g); int k = P.slots[i]; if (k < 0) { Lean(X, by + s / 2, -.12f); Box(X, by, s, s, new Color(.09f, .07f, .19f, .55f), 8); Edge(X, by, s, s, new Color(1, 1, 1, .14f), 1.5f, 8); Even(); Text(X, by, s, s, KeyName[i], 17, new Color(1, 1, 1, .35f), TextAnchor.MiddleCenter); continue; }
                var d = P.c.skills[k]; float left = P.ready[k] - Fight.T, tot = d.cd * P.CastOf(k).T, back = Mathf.Clamp01(-left * 4); bool poor = left <= 0 && P.energy < d.cost * (drunk ? .55f : 1); Tile(X, by, s, row, k, P.col, left <= 0 && back < 1, left > 0 ? .42f : poor ? .55f : 1);
                if (left > 0) { Lean(X, by + s / 2, -.12f); Box(X, by, s, s * Mathf.Clamp01(left / Mathf.Max(.1f, tot)), new Color(.05f, .03f, .14f, .72f), 6); Even(); Text(X, by, s, s, left < 9.95f ? left.ToString("0.0") : ((int)left).ToString(), 24, Color.white, TextAnchor.MiddleCenter, true, false, .9f); }
                Box(X - 5, by + s - 15, 22, 20, new Color(.08f, .05f, .18f, .95f), 5); Text(X - 5, by + s - 15, 22, 20, KeyName[i], 15, left > 0 ? Dim : GoldC, TextAnchor.MiddleCenter, true);
            }
            // the move of the class, to the left, and the parry to the right
            { float X = bx - 96, cd = P.classReady - Fight.T; Tile(X, by - 2, 66, row, 11, P.col, false, cd > 0 ? .45f : 1); if (cd > 0) Text(X, by, 66, 62, Mathf.CeilToInt(cd).ToString(), 26, Color.white, TextAnchor.MiddleCenter, true, false, .9f); Box(X - 5, by + 49, 22, 20, new Color(.08f, .05f, .18f, .95f), 5); Text(X - 5, by + 49, 22, 20, "Z", 15, GoldC, TextAnchor.MiddleCenter, true); X = bx + n * (s + g) + 21; Tile(X, by - 2, 66, 12, 0, Mint, false); Box(X - 5, by + 49, 22, 20, new Color(.08f, .05f, .18f, .95f), 5); Text(X - 5, by + 49, 22, 20, "F", 15, GoldC, TextAnchor.MiddleCenter, true); }
            Text(0, H - 32, W, 24, "C launch     " + (P.c.block > 0 ? "right mouse block     " : "") + "Space dodge     Q lock on     X jump", 15, new Color(1, 1, 1, .62f), TextAnchor.MiddleCenter, false, false, .8f);
            Text(28, H - 84, 300, 30, P.c.name, 23, Cream, TextAnchor.UpperLeft, true, false, .8f); Text(28, H - 56, 300, 24, "Level " + P.level + (P.Points > 0 ? "    " + P.Points + " points (L)" : ""), 17, P.Points > 0 ? GoldC : Dim, TextAnchor.UpperLeft, false, false, .8f); Bar(32, H - 28, 230, 6, P.level >= 50 ? 1 : P.xp / (float)DB.XpFor(P.level), 0, GoldC, Cream);
            if (P.comboN != comboWas) { if (P.comboN > comboWas) comboPop = 1; comboWas = P.comboN; } if (P.comboN > 2) { float a = Mathf.Clamp01(P.comboT * 1.4f), x = W - 190, yy = H * .40f; Spin(x, yy, -7, 1 + comboPop * .28f); face = slant; Text(x - 200, yy - 60, 280, 110, P.comboN.ToString(), 92, Color.Lerp(Color.white, P.col, .55f) * new Color(1, 1, 1, a), TextAnchor.MiddleRight, true, false, .95f); Text(x + 88, yy + 2, 120, 40, "hits", 34, new Color(1, 1, 1, a), TextAnchor.MiddleLeft, true, false, .95f); face = null; Even(); Bar(x - 60, yy + 52, 210, 6, P.comboT / 2.4f, 0, P.col, Color.white); }
            if (Game.Now == Mode.Spire) { Fade(0, 14, 430, 72, new Color(.07f, .05f, .17f, .72f), true); Head(26, 18, 500, DB.Floors[Fight.Floor - 1].n, 27, Cream); Text(28, 54, 400, 26, "Level " + Fight.Floor, 17, Dim); for (int i = 1; i < 5; i++) Gem(122 + i * 26, 66, i == 4 ? 7 : 5, i < Fight.Wave ? Mint : i == Fight.Wave ? GoldC : new Color(1, 1, 1, .22f)); }
            var b = Fight.Boss; if (b != null)
            {
                float q = 860, X = cx - q / 2, v = b.hp / b.max; bossLag = bossLag < v ? v : Mathf.MoveTowards(bossLag, v, dt * .22f); Fade(X - 60, 14, q / 2 + 60, 54, new Color(.07f, .05f, .17f, .7f)); Fade(cx, 14, q / 2 + 60, 54, new Color(.07f, .05f, .17f, .7f), true); var nm = DB.Floors[Fight.Floor - 1].boss; Head(X, 18, q, nm, 30, Cream, TextAnchor.UpperCenter); float half = Wide(nm, 30, title) / 2 + 34; Gem(cx - half, 41, 6, GoldC); Gem(cx + half, 41, 6, GoldC);
                Bar(X, 74, q, 20, v, bossLag, b.shielded ? new Color(.45f, .52f, .72f) : b.rage ? new Color(1, .30f, .15f) : new Color(.80f, .16f, .34f), b.rage ? new Color(1, .75f, .25f) : new Color(1, .48f, .42f)); Box(X + q * .5f - 1, 74, 2, 20, new Color(1, 1, 1, .8f)); Bar(X + q * .15f, 103, q * .7f, 7, b.po / 100, 0, new Color(1, .74f, .28f), new Color(1, .95f, .65f));
            }
            else bossLag = 1;
            if (Fight.Lock != null) { var s2 = Cam.C.WorldToScreenPoint(Fight.Lock.Chest); if (s2.z > 0) { float x = s2.x / scale, yy = H - s2.y / scale, r = 24 + 3 * Mathf.Sin(Time.unscaledTime * 5); Spin(x, yy, 45 + Time.unscaledTime * 40); Edge(x - r, yy - r, r * 2, r * 2, GoldC, 3, 2); Even(); Gem(x, yy, 3, Color.white); } }
            foreach (var f in Fight.Foes) if (!f.boss && f.Hittable && f.hp < f.max) { var s2 = Cam.C.WorldToScreenPoint(f.pos + Vector3.up * (2.2f * f.d.s + f.height)); if (s2.z > 0) Bar(s2.x / scale - 40, H - s2.y / scale, 80, 7, f.hp / f.max, 0, new Color(.88f, .25f, .34f), new Color(1, .65f, .45f)); }
            if (In.Aim || P.c.far > 0) { var c = new Color(1, 1, 1, .85f); Gem(cx, H / 2, 3, c); foreach (int q in new[] { -1, 1 }) { Box(cx + q * 17 - 6, H / 2 - 1, 12, 2, c); Box(cx - 1, H / 2 + q * 17 - 6, 2, 12, c); } }
        }

        // ---- the choice of a class, and the creator ----
        static Look L { get { return Looks.Of(DB.Classes[Game.I.classI].id, Game.I.female); } }
        static void Changed() { dirty = true; if (dirtyT < 0) dirtyT = 0; }
        static bool Grab(int id, float x, float y, float w, float h) { if (click && drag < 0 && Over(x, y, w, h)) { drag = id; click = false; } return drag == id; }
        static void Slider(int id, float x, float y, float w, string s, ref float v, string lo = null, string hi = null)
        {
            Text(x, y, w, 26, s, 19, Cream, TextAnchor.UpperLeft, true); Text(x, y, w, 26, Mathf.RoundToInt(v * 100).ToString("+0;-0;0"), 17, Dim, TextAnchor.UpperRight); float yy = y + 40; Box(x, yy - 3, w, 6, new Color(1, 1, 1, .16f), 3); float q = x + w * (v * .5f + .5f), mid = x + w / 2; Box(Mathf.Min(q, mid), yy - 3, Mathf.Abs(q - mid), 6, Lilac, 3); Box(mid - 1, yy - 7, 2, 14, new Color(1, 1, 1, .4f)); bool on = Grab(id, x - 10, yy - 16, w + 20, 32); Dot(q, yy, on ? 13 : 10, Color.white); Dot(q, yy, on ? 8 : 6, Lilac); if (on) { float n = Mathf.Clamp((mouse.x - x) / w * 2 - 1, -1, 1); if (Mathf.Abs(n) < .04f) n = 0; if (n != v) { v = n; Changed(); } }
        }
        static bool Swatch(float x, float y, float r, Color c, bool on) { if (on) Dot(x, y, r + 5, Color.white); else Dot(x, y, r + 2, new Color(0, 0, 0, .5f)); Dot(x, y, r, c); return Hit(x - r - 3, y - r - 3, r * 2 + 6, r * 2 + 6); }
        static void Arrows(float x, float y, float w, string s, string name, ref int v, int n) { Text(x, y, w, 26, s, 19, Dim); Box(x, y + 28, w, 50, Ink2, 8); Text(x, y + 28, w, 50, name, 22, Cream, TextAnchor.MiddleCenter, true); foreach (int q in new[] { -1, 1 }) { float X = q < 0 ? x : x + w - 46; if (Over(X, y + 28, 46, 50)) Box(X, y + 28, 46, 50, new Color(1, 1, 1, .12f), 8); Text(X, y + 28, 46, 48, q < 0 ? "‹" : "›", 36, GoldC, TextAnchor.MiddleCenter, true); if (Hit(X, y + 28, 46, 50)) { v = (v + q + n) % n; Changed(); } } }
        static void Pick()
        {
            var G = Game.I; var K = DB.Classes; var c = K[G.classI]; var l = L; Color cc = Fx.Of(c.id);
            // the tabs
            { float w = 150, x = W / 2 - w * 2.5f; Fade(x - 220, 22, w * 2.5f + 220, 52, new Color(.05f, .03f, .14f, .7f)); Fade(W / 2, 22, w * 2.5f + 220, 52, new Color(.05f, .03f, .14f, .7f), true); foreach (int q in new[] { -1, 1 }) { float X = q < 0 ? x - 46 : x + w * 5 + 12; Box(X, 31, 34, 34, Cream, 8); Text(X, 31, 34, 34, q < 0 ? "Q" : "E", 21, new Color(.15f, .1f, .3f), TextAnchor.MiddleCenter, true, false, 0); if (Hit(X, 31, 34, 34)) Tab = (Tab + q + 5) % 5; } for (int i = 0; i < 5; i++) { bool on = Tab == i, o = Over(x + i * w, 22, w, 52); Text(x + i * w, 22, w, 50, Tabs[i], 24, on ? Color.white : o ? Cream : Dim, TextAnchor.MiddleCenter, on); if (on) { Fade(x + i * w + 20, 68, w / 2 - 20, 3, GoldC); Fade(x + i * w + w / 2, 68, w / 2 - 20, 3, GoldC, true); } if (Hit(x + i * w, 22, w, 52)) Tab = i; } }
            // the other body, and on to the city
            foreach (int q in new[] { 0, 1 }) if (Btn(W / 2 - 300 + q * 150, H - 84, 138, 52, q == 0 ? "Male" : "Female", G.female == (q == 1), true, 20)) { int j = q; Game.Next = () => G.Choose(G.classI, j == 1); } if (Btn(W / 2 + 20, H - 88, 290, 60, "Enter the city", true, true, 25)) Game.Next = () => G.ToCity(true);
            if (Tab == 0)
            {
                Fade(0, 0, 520, H, new Color(.05f, .03f, .14f, .82f), true); if (Looks.Logo) GUI.DrawTexture(new Rect(34, 8, 190, 190), Looks.Logo); Text(236, 150, 200, 28, "Unity test", 19, Dim); float y0 = 206, h = Mathf.Min(64, (H - 240) / K.Length);
                for (int i = 0; i < K.Length; i++) { bool on = G.classI == i, o = Over(36, y0 + i * h, 370, h - 8); var kc = Fx.Of(K[i].id); float dx = on ? 18 : o ? 9 : 0; Lean(36, y0 + i * h + h / 2); if (on) Fade(36, y0 + i * h, 400, h - 8, new Color(kc.r * .75f, kc.g * .75f, kc.b * .8f, .75f), true); else Fade(36, y0 + i * h, 340, h - 8, new Color(.20f, .16f, .38f, o ? .9f : .6f), true); Box(36, y0 + i * h, 4, h - 8, on ? GoldC : kc, 2); Even(); Icon(56 + dx, y0 + i * h + 5, h - 18, i, 12); Edge(56 + dx, y0 + i * h + 5, h - 18, h - 18, on ? GoldC : new Color(1, 1, 1, .25f), 1.5f, 7); Text(56 + dx + h, y0 + i * h, 300, h - 8, K[i].name, on ? 26 : 23, on ? Color.white : Cream, TextAnchor.MiddleLeft, on); if (Hit(36, y0 + i * h, 370, h - 8) && !on) { int j = i; Game.Next = () => G.Choose(j, G.female); } }
                float w = 520, x = W - w; Fade(x - 60, 0, w + 60, H, new Color(.05f, .03f, .14f, .84f)); Head(x + 30, 100, w - 50, c.name, 44, Cream); Fade(x + 30, 164, 380, 3, cc, true); Text(x + 30, 178, w - 70, 90, c.blurb, 20, Cream, TextAnchor.UpperLeft, false, true); Gem(x + 38, 284, 6, GoldC); Text(x + 56, 268, w - 80, 32, "First talent tree: " + c.way, 24, GoldC, TextAnchor.UpperLeft, true); Text(x + 30, 302, w - 70, 28, c.role, 18, Dim);
                int n = c.skills.Length; float rh = Mathf.Min(60, (H - 440) / n); int over = -1; for (int i = 0; i < n; i++) { float y = 342 + i * rh; if (Over(x + 24, y, w - 50, rh)) over = i; if (over == i) Fade(x + 24, y, w - 50, rh - 4, new Color(1, 1, 1, .10f), true); Icon(x + 32, y + 3, rh - 10, G.classI, i); Edge(x + 32, y + 3, rh - 10, rh - 10, new Color(cc.r, cc.g, cc.b, .8f), 1.5f, 6); Text(x + 38 + rh, y, 280, rh - 4, c.skills[i].name, 20, Cream, TextAnchor.MiddleLeft, true); Text(x + w - 170, y, 130, rh - 4, c.skills[i].lv <= 1 ? "from the start" : "level " + c.skills[i].lv, 16, Dim, TextAnchor.MiddleRight); }
                if (over >= 0) { float th = 128, y = Mathf.Min(H - th - 20, 342 + over * rh); Sheet(x - 400, y, 376, th); Text(x - 380, y + 12, 340, 28, c.skills[over].name, 21, GoldC, TextAnchor.UpperLeft, true); Text(x - 380, y + 42, 340, 84, c.skills[over].desc, 17, Cream, TextAnchor.UpperLeft, false, true); }
                return;
            }
            Fade(0, 0, 470, H, new Color(.05f, .03f, .14f, .62f), true); Fade(W - 470, 0, 470, H, new Color(.05f, .03f, .14f, .62f)); Icon(40, 34, 60, G.classI, 12); Edge(40, 34, 60, 60, GoldC, 2, 9); Text(114, 34, 300, 34, c.name, 25, Cream, TextAnchor.UpperLeft, true); Text(114, 66, 300, 26, G.female ? "Female" : "Male", 18, Dim); float LX = 60, RX = W - 380, SW = 320;
            if (Tab == 1)
            {
                // the triangle: lean, broad, strong; the square: how the shoulders and the waist stand to each other
                float s = 250, tx = LX + 35, ty = 190; Text(LX, 140, SW, 30, "Build", 23, Cream, TextAnchor.UpperCenter, true); Vector2 A = new Vector2(tx + s / 2, ty + 28), B = new Vector2(tx, ty + 28 + s * .84f), D = new Vector2(tx + s, ty + 28 + s * .84f); int rows = 42; for (int i = 0; i < rows; i++) { float u = i / (float)rows, wd = s * u; Box(A.x - wd / 2, A.y + u * s * .84f, wd, s * .84f / rows + .6f, new Color(.55f, .48f, .90f, .20f + .16f * u)); } Text(tx, ty - 4, s, 26, "Muscular", 18, Dim, TextAnchor.UpperCenter); Text(tx - 55, B.y + 8, 130, 26, "Slim", 18, Dim, TextAnchor.UpperCenter); Text(D.x - 75, D.y + 8, 130, 26, "Heavy", 18, Dim, TextAnchor.UpperCenter);
                float mu = Mathf.Clamp01(l.muscle), pf = l.fat; Vector2 dot = new Vector2(A.x + pf * s / 2 * (1 - mu), Mathf.Lerp(B.y, A.y, mu * .9f + .04f)); if (Grab(1, tx - 10, ty + 10, s + 20, s * .84f + 40)) { float v = Mathf.Clamp01((B.y - mouse.y) / (B.y - A.y)); float mm = Mathf.Clamp01((v - .04f) / .9f), ff = Mathf.Clamp((mouse.x - A.x) / Mathf.Max(20, s / 2 * (1 - mm)), -1, 1); if (mm != l.muscle || ff != l.fat) { l.muscle = mm; l.fat = ff; Changed(); } } Dot(dot.x, dot.y, 13, Color.white); Dot(dot.x, dot.y, 8, Lilac);
                float qx = LX + 60, qy = 520, q = 200; Text(LX, 470, SW, 30, "Frame", 23, Cream, TextAnchor.UpperCenter, true); Box(qx, qy, q, q, new Color(.55f, .48f, .90f, .26f), 6); Edge(qx, qy, q, q, new Color(1, 1, 1, .25f), 1.5f, 6); Box(qx + q / 2 - .5f, qy, 1, q, new Color(1, 1, 1, .2f)); Box(qx, qy + q / 2 - .5f, q, 1, new Color(1, 1, 1, .2f)); Text(qx - 20, qy - 24, q + 40, 24, "Curved", 17, Dim, TextAnchor.UpperCenter); Text(qx - 20, qy + q + 2, q + 40, 24, "Straight", 17, Dim, TextAnchor.UpperCenter); Text(qx - 76, qy, 68, q, "Narrow", 17, Dim, TextAnchor.MiddleRight); Text(qx + q + 8, qy, 76, q, "Broad", 17, Dim, TextAnchor.MiddleLeft);
                if (Grab(2, qx - 8, qy - 8, q + 16, q + 16)) { float a = Mathf.Clamp((mouse.x - qx) / q * 2 - 1, -1, 1), b = -Mathf.Clamp((mouse.y - qy) / q * 2 - 1, -1, 1); if (a != l.strong || b != l.curve) { l.strong = a; l.curve = b; Changed(); } } Dot(qx + q * (l.strong * .5f + .5f), qy + q * (.5f - l.curve * .5f), 13, Color.white); Dot(qx + q * (l.strong * .5f + .5f), qy + q * (.5f - l.curve * .5f), 8, Lilac);
                float y = 130; Slider(10, RX, y, SW, "Height", ref l.height); Slider(11, RX, y += 74, SW, "Head", ref l.head); Slider(12, RX, y += 74, SW, "Shoulders", ref l.shoulders); Slider(13, RX, y += 74, SW, "Chest", ref l.chest); Slider(14, RX, y += 74, SW, "Waist", ref l.waist); Slider(15, RX, y += 74, SW, "Hips", ref l.hips); Slider(16, RX, y += 74, SW, "Arms", ref l.arms); Slider(17, RX, y += 74, SW, "Leg length", ref l.legs); Slider(18, RX, y += 74, SW, "Thighs", ref l.thighs);
            }
            else if (Tab == 2) { Arrows(LX, 150, SW, "Eyes", Looks.EyeNames[l.eyes], ref l.eyes, 4); Arrows(LX, 256, SW, "Eyebrows", Looks.BrowNames[l.brows], ref l.brows, 4); Picker(LX, 380, SW, "Eye colour", ref l.eye, Looks.Eyes, 60); float y = 150; Slider(30, RX, y, SW, "Eye size", ref l.eyeSize); Slider(31, RX, y += 74, SW, "Brow height", ref l.browHeight); Slider(32, RX, y += 74, SW, "Brow tilt", ref l.browTilt); Slider(33, RX, y += 74, SW, "Mouth width", ref l.mouth); Slider(11, RX, y += 74, SW, "Head", ref l.head); }
            else if (Tab == 3) { for (int i = 0; i < Looks.Styles.Length; i++) { bool on = l.style == i; if (Btn(LX, 140 + i * 62, SW, 52, Looks.StyleNames[i], on, true, 21) && !on) { l.style = i; Changed(); } } Picker(RX, 140, SW, "Hair colour", ref l.hair, Looks.Hairs, 70); if (Btn(RX, 560, SW, 50, l.fade ? "Coloured ends: on" : "Coloured ends: off", l.fade, true, 20)) { l.fade = !l.fade; Changed(); } if (l.fade) Picker(RX, 640, SW, "Colour of the ends", ref l.tip, null, 80); }
            else { Picker(LX, 140, SW, "Skin", ref l.skin, Looks.Skins, 90); Picker(LX, 560, SW, "Eyes", ref l.eye, Looks.Eyes, 60, false); Picker(RX, 140, SW, "Hair", ref l.hair, Looks.Hairs, 70); }
            if (Btn(RX, H - 150, SW / 2 - 8, 48, "Start over", false, true, 19)) { Looks.Put(c.id, G.female, Looks.Fresh(c.id, G.female), true); Changed(); } if (Btn(RX + SW / 2 + 8, H - 150, SW / 2 - 8, 48, "Surprise me", false, true, 19)) { var f = l; f.style = UnityEngine.Random.Range(0, 9); f.eyes = UnityEngine.Random.Range(0, 4); f.brows = UnityEngine.Random.Range(0, 4); f.hair = f.tip = Looks.Hex(Looks.Hairs[UnityEngine.Random.Range(0, Looks.Hairs.Length)]); f.eye = Looks.Hex(Looks.Eyes[UnityEngine.Random.Range(0, Looks.Eyes.Length)]); f.fat = UnityEngine.Random.Range(-.7f, .5f); f.muscle = UnityEngine.Random.Range(0, .8f); f.strong = UnityEngine.Random.Range(-.6f, .7f); f.curve = UnityEngine.Random.Range(-.6f, .7f); f.height = UnityEngine.Random.Range(-.7f, .8f); Changed(); }
            if (drag < 0 && click && mouse.x > 480 && mouse.x < W - 480 && mouse.y > 90 && mouse.y < H - 110) { drag = 99; click = false; }
        }
        static void Picker(float x, float y, float w, string s, ref Color c, string[] ready, int id, bool full = true)
        {
            Text(x, y, w, 28, s, 21, Cream, TextAnchor.UpperLeft, true); Box(x + w - 46, y + 2, 46, 24, c, 6); y += 40; if (ready != null) { int per = 6; for (int i = 0; i < ready.Length; i++) { var q = Looks.Hex(ready[i]); if (Swatch(x + 22 + i % per * 54, y + 18 + i / per * 48, 17, q, Mathf.Abs(q.r - c.r) + Mathf.Abs(q.g - c.g) + Mathf.Abs(q.b - c.b) < .02f)) { c = q; Changed(); } } y += (ready.Length + per - 1) / per * 48 + 12; }
            float h, sa, v; Color.RGBToHSV(c, out h, out sa, out v); float bh = full ? 130 : 96; GUI.DrawTexture(new Rect(x, y, w, bh), wheel, ScaleMode.StretchToFill, false, 0, Color.white, 0, 8); Edge(x, y, w, bh, new Color(1, 1, 1, .3f), 1.5f, 8); bool on = Grab(id, x, y, w, bh); float py = sa > .985f || v < .999f && sa >= v ? v * .5f : 1 - sa * .5f; if (on) { float u = Mathf.Clamp01((mouse.x - x) / w) * .999f, t = 1 - Mathf.Clamp01((mouse.y - y) / bh); var q = Color.HSVToRGB(u, t < .5f ? 1 : 1 - (t - .5f) * 2, t < .5f ? t * 2 : 1); if (q != c) { c = q; Changed(); } } Dot(x + w * h, y + bh * (1 - py), 9, Color.white); Dot(x + w * h, y + bh * (1 - py), 6, c);
            y += bh + 22; Text(x, y - 10, 60, 24, "Dark", 15, Dim); Text(x + w - 60, y - 10, 60, 24, "Light", 15, Dim, TextAnchor.UpperRight); float bx = x + 52, bw = w - 104; Box(bx, y - 2, bw, 6, new Color(1, 1, 1, .2f), 3); Dot(bx + bw * v, y + 1, 9, Color.white); if (Grab(id + 1, bx - 8, y - 14, bw + 16, 30)) { float n = Mathf.Clamp((mouse.x - bx) / bw, .04f, 1); if (Mathf.Abs(n - v) > .004f) { c = Color.HSVToRGB(h, sa, n); Changed(); } }
        }

        // ---- the other sheets ----
        static void Levels()
        {
            float w = 980, h = 850, x = W / 2 - w / 2, y = H / 2 - h / 2; Sheet(x, y, w, h, "Climb the Spire", "Ten levels. Each has three waves and a lord"); int best = Game.I.Best;
            for (int i = 0; i < 10; i++) { var f = DB.Floors[i]; float Y = y + 108 + i * 62; bool can = i < best, o = can && Over(x + 34, Y, w - 68, 54); Lean(x + 34, Y + 27); Fade(x + 34, Y, w - 68, 54, can ? new Color(f.Col.r * .55f + .08f, f.Col.g * .45f + .06f, f.Col.b * .55f + .16f, o ? .98f : .72f) : new Color(.16f, .14f, .25f, .7f), true); Box(x + 34, Y, 5, 54, can ? o ? GoldC : f.Col : No, 2); Even(); face = slant; Text(x + 60, Y, 60, 54, (i + 1).ToString(), 32, can ? Cream : No, TextAnchor.MiddleLeft, true); face = null; Text(x + 122, Y, 400, 54, f.n, 25, can ? Color.white : No, TextAnchor.MiddleLeft, true); Text(x + 440, Y, w - 520, 54, can ? f.boss : "Beat level " + i + " first", 20, can ? Cream : No, TextAnchor.MiddleRight); if (can && Hit(x + 34, Y, w - 68, 54)) { int j = i + 1; Game.Next = () => Game.I.Enter(j); } }
            if (Btn(x + 40, y + h - 82, 240, 52, "Back")) Game.Next = () => Show(Panel.None);
        }
        static void Talents(Hero P)
        {
            float w = 1300, h = 920, x = W / 2 - w / 2, y = H / 2 - h / 2; int row = Game.I.classI; Sheet(x, y, w, h, P.c.name + ": " + P.c.way, P.c.wayDesc); face = slant; Text(x + w - 340, y + 22, 300, 50, P.Points + (P.Points == 1 ? " point" : " points"), 34, P.Points > 0 ? GoldC : Dim, TextAnchor.UpperRight, true); face = null; int n = P.c.skills.Length; float rh = 716f / n;
            for (int i = 0; i < n; i++) { var s = P.c.skills[i]; bool own = P.own[i] >= 0, on = sel == i, o = Over(x + 34, y + 106 + i * rh, 500, rh - 8); float Y = y + 106 + i * rh; Lean(x + 34, Y + rh / 2, -.1f); Fade(x + 34, Y, 500, rh - 8, on ? new Color(.42f, .32f, .86f, .95f) : new Color(.24f, .19f, .45f, o ? .95f : .65f), true); if (on) Box(x + 34, Y, 4, rh - 8, GoldC, 2); Even(); Icon(x + 48, Y + 5, rh - 18, row, i, own ? 1 : .38f); Edge(x + 48, Y + 5, rh - 18, rh - 18, own ? P.col : No, 2, 7); Text(x + 60 + rh, Y, 270, rh - 8, s.name, 22, own ? Color.white : Dim, TextAnchor.MiddleLeft, own); int k = Array.IndexOf(P.slots, i); for (int b = 0; b < 3; b++) Gem(x + 392 + b * 18, Y + rh / 2 - 4, 4, own && (P.own[i] >> b & 1) == 1 ? GoldC : new Color(1, 1, 1, .22f)); Text(x + 440, Y, 84, rh - 8, own ? k >= 0 ? "Key " + KeyName[k] : "No key" : P.level < s.lv ? "Level " + s.lv : "2 points", 16, own && k >= 0 ? GoldC : Dim, TextAnchor.MiddleRight); if (Hit(x + 34, Y, 500, rh - 8)) sel = i; }
            var d = P.c.skills[sel]; float X = x + 580; bool has = P.own[sel] >= 0; Icon(X, y + 110, 96, row, sel, has ? 1 : .5f); Edge(X, y + 110, 96, 96, GoldC, 2.5f, 12); Head(X + 118, y + 108, 560, d.name, 32, Cream); Text(X + 118, y + 156, 560, 26, "Costs " + d.cost + (P.c.res == "mana" ? " mana" : P.c.res == "drunk" ? " drink" : " energy") + ", ready again after " + d.cd + " s", 18, Dim); Text(X, y + 226, 680, 100, d.desc, 21, Cream, TextAnchor.UpperLeft, false, true);
            if (!has) { if (Btn(X, y + 330, 440, 56, P.level < d.lv ? "Needs level " + d.lv : "Learn for 2 points", false, P.level >= d.lv && P.Points >= 2)) { P.Learn(sel, -1); Game.I.Save(); } } else Text(X, y + 340, 660, 30, "Press a number key to put it there.", 18, GoldC);
            for (int b = 0; b < d.mods.Length; b++) { float Y = y + 408 + b * 124; bool on = has && (P.own[sel] >> b & 1) == 1; Box(X, Y, 680, 110, on ? new Color(.32f, .25f, .66f, .95f) : new Color(.17f, .14f, .32f, .95f), 10); if (on) Edge(X, Y, 680, 110, GoldC, 2, 10); Gem(X + 24, Y + 29, 6, on ? GoldC : No); Text(X + 44, Y + 12, 420, 32, d.mods[b].n, 22, on ? GoldC : Cream, TextAnchor.UpperLeft, true); Text(X + 22, Y + 48, 470, 60, d.mods[b].t, 18, Dim, TextAnchor.UpperLeft, false, true); if (on) Text(X + 520, Y, 140, 110, "Taken", 21, GoldC, TextAnchor.MiddleCenter, true); else if (Btn(X + 520, Y + 30, 138, 50, "1 point", false, has && P.Points > 0, 20)) { P.Learn(sel, b); Game.I.Save(); } }
            if (Btn(X, y + h - 84, 230, 52, "Close (L)")) Game.Next = () => Show(Panel.None); if (Btn(X + 260, y + h - 84, 300, 52, "Take all points back")) { for (int i = 0; i < 11; i++) P.own[i] = i < 3 ? 0 : -1; for (int i = 0; i < 10; i++) P.slots[i] = i < 3 ? i : -1; Game.I.Save(); }
        }
        static void Pause()
        {
            float w = 560, h = 640, x = W / 2 - w / 2, y = H / 2 - h / 2, X = x + 50, ww = w - 100; Sheet(x, y, w, h, "Menu"); if (Btn(X, y + 96, ww, 56, "Go on")) Game.Next = () => Show(Panel.None); if (Btn(X, y + 166, ww, 56, "Talents")) Game.Next = () => Show(Panel.Talents); if (Btn(X, y + 236, ww, 56, "Back to the city", false, Game.Now != Mode.City)) Game.Next = () => Game.I.ToCity(); if (Btn(X, y + 306, ww, 56, "Class and creator", false, Game.Now == Mode.City)) Game.Next = Game.I.ToPick;
            Text(X, y + 390, 240, 44, "Mouse speed  " + Cam.Sens.ToString("0.0"), 21, Cream, TextAnchor.MiddleLeft); if (Btn(X + 270, y + 390, 84, 44, "-")) Cam.Sens = Mathf.Max(.2f, Cam.Sens - .1f); if (Btn(X + 372, y + 390, 84, 44, "+")) Cam.Sens = Mathf.Min(3, Cam.Sens + .1f); Text(X, y + 450, 240, 44, "Sound  " + Mathf.RoundToInt(Sfx.Volume * 100), 21, Cream, TextAnchor.MiddleLeft); if (Btn(X + 270, y + 450, 84, 44, "-")) Sfx.Volume = Mathf.Max(0, Sfx.Volume - .1f); if (Btn(X + 372, y + 450, 84, 44, "+")) Sfx.Volume = Mathf.Min(1, Sfx.Volume + .1f);
            if (Btn(X, y + 512, ww, 48, "Dev mode  (`)")) Game.Next = () => Show(Panel.Test); Text(X, y + 572, ww, 50, "F2 takes a photo and puts it in your Discord Outbox.", 17, Dim, TextAnchor.UpperLeft, false, true);
        }
        static void Won(Hero P)
        {
            int f = Fight.Floor; float w = 720, h = 470, x = W / 2 - w / 2, y = H / 2 - h / 2 - 30, k = Mathf.Clamp01(age * 3); Sheet(x, y, w, h); Spin(W / 2, y + 60, 0, 1 + (1 - k) * .6f); Head(x, y + 30, w, f < 10 ? "Level cleared" : "The top of the Spire", 46, GoldC, TextAnchor.UpperCenter); Even(); Text(x, y + 108, w, 30, DB.Floors[f - 1].n, 22, Dim, TextAnchor.UpperCenter); foreach (int q in new[] { 0, 1 }) { float X = x + 130 + q * 260; Text(X, y + 146, 200, 26, q == 0 ? "Time" : "Longest chain", 18, Dim, TextAnchor.UpperCenter); face = slant; Text(X, y + 170, 200, 50, q == 0 ? (int)Fight.clock / 60 + ":" + ((int)Fight.clock % 60).ToString("00") : P.bestCombo + " hits", 34, Cream, TextAnchor.UpperCenter, true); face = null; }
            if (Btn(x + 110, y + 240, w - 220, 58, f < 10 ? "On to level " + (f + 1) + ": " + DB.Floors[f].n : "Once more", true, true, 23)) { int n = f < 10 ? f + 1 : f; Game.Next = () => Game.I.Enter(n); } if (Btn(x + 110, y + 312, w - 220, 52, "Back to the city")) Game.Next = () => Game.I.ToCity(); if (Btn(x + 110, y + 380, w - 220, 52, "Talents" + (P.Points > 0 ? " (" + P.Points + " points)" : ""))) { Game.Next = () => { Game.I.ToCity(); Show(Panel.Talents); }; }
        }
        static void Fell()
        {
            float w = 700, h = 400, x = W / 2 - w / 2, y = H / 2 - h / 2; Sheet(x, y, w, h); Head(x, y + 28, w, "You fell", 44, Pops.Bad, TextAnchor.UpperCenter); Text(x + 60, y + 104, w - 120, 80, Fight.Wave == 4 ? DB.Floors[Fight.Floor - 1].tip : "Watch for the glint on a weapon just before it swings. That is the moment to parry.", 20, Cream, TextAnchor.MiddleCenter, false, true); if (Btn(x + 110, y + 206, w - 220, 58, Fight.Wave == 4 ? "Try the lord again" : "Try again", true)) Game.Next = Game.I.Retry; if (Btn(x + 110, y + 282, w - 220, 52, "Back to the city")) Game.Next = () => Game.I.ToCity();
        }
    }
}
