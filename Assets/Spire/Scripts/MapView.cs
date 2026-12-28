// The map of Floor One, the one of the browser game: the painted sheet with every place on it. Drag to move it, the wheel to come nearer, and an arrow shows where the hero stands and which way he looks.
using UnityEngine;

namespace SpireTest
{
    public static class MapView
    {
        public static bool Open; public static float Zoom = .1f; public static Vector2 At = new Vector2(.5f, .44f); static Texture2D sheet, dot; static Font head, body; static GUIStyle st; static Vector2 drag; static bool held; static float age;
        const float W = 4136, H = 2574; // the sheet, 1.1 points to a metre
        // from a place of the world to the sheet, 0 to 1
        public static Vector2 Sheet(float x, float z) { return new Vector2((1880 + x) * 1.1f / W, (519 - z) * 1.1f / H); }
        public static void Show(bool on, Vector3 at) { Open = on; age = 0; if (on) { var s = Sheet(at.x, at.z); At = Vector2.Lerp(new Vector2(.5f, .5f), s, .6f); } }
        static bool Load()
        {
            if (sheet) return true; var t = Resources.Load<TextAsset>("SpireIsle/map"); if (!t) return false; sheet = new Texture2D(2, 2, TextureFormat.RGB24, true, false) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 1 }; sheet.LoadImage(t.bytes, true); Resources.UnloadAsset(t);
            dot = new Texture2D(64, 64, TextureFormat.RGBA32, true, true); var c = new Color32[4096]; for (int i = 0; i < 4096; i++) { float d = new Vector2(i % 64 - 31.5f, i / 64 - 31.5f).magnitude; c[i] = new Color(1, 1, 1, Mathf.Clamp01(31 - d)); } dot.SetPixels32(c); dot.Apply(true, true); head = Resources.Load<Font>("SpireFonts/Cinzel-Bold"); body = Resources.Load<Font>("SpireFonts/Kanit-SemiBold"); return true;
        }
        static void Strip(Rect q, float u) { var full = new Rect(0, 0, 1, 1); GUI.DrawTexture(q, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.23f, .13f, .07f, .95f), 0, 9 * u); q.x += 3 * u; q.y += 3 * u; q.width -= 6 * u; q.height -= 6 * u; GUI.DrawTexture(q, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.95f, .87f, .68f, .97f), 0, 7 * u); }
        static void Disc(Vector2 p, float r, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(p.x - r, p.y - r, r * 2, r * 2), dot); GUI.color = Color.white; }
        static void Words(Vector2 p, string s, int size, Color c, Font f, float paper = .8f)
        {
            if (st == null) st = new GUIStyle(); st.font = f; st.fontSize = size; st.alignment = TextAnchor.MiddleCenter; st.clipping = TextClipping.Overflow; var q = new Rect(p.x - 300, p.y - 30, 600, 60); st.normal.textColor = new Color(.99f, .94f, .80f, paper); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; GUI.Label(new Rect(q.x + Mathf.Cos(a) * size * .10f, q.y + Mathf.Sin(a) * size * .10f, q.width, q.height), s, st); } st.normal.textColor = c; GUI.Label(q, s, st);
        }
        public static void Draw(Vector3 hero, float yaw)
        {
            if (!Open || !Isle.I || !Load()) return; float sw = Screen.width, sh = Screen.height, u = sh / 1080, fit = Mathf.Max(sw / W, sh / H); float least = Mathf.Min(1, sh / H / fit); Zoom = Mathf.Clamp(Zoom, least, 6); var e = Event.current;
            if (!In.Robot) { if (e.type == EventType.ScrollWheel) { float z = Mathf.Clamp(Zoom * (e.delta.y < 0 ? 1.15f : 1 / 1.15f), least, 6), k = 1 / (fit * Zoom) - 1 / (fit * z); var m = e.mousePosition - new Vector2(sw, sh) / 2; At += new Vector2(m.x * k / W, m.y * k / H); Zoom = z; } if (e.type == EventType.MouseDown) { held = true; drag = e.mousePosition; } if (e.type == EventType.MouseUp) held = false; if (e.type == EventType.MouseDrag && held) { var m = e.mousePosition - drag; drag = e.mousePosition; At -= new Vector2(m.x / (W * fit * Zoom), m.y / (H * fit * Zoom)); } }
            float w = W * fit * Zoom, h = H * fit * Zoom; At.x = w <= sw ? .5f : Mathf.Clamp(At.x, sw / 2 / w, 1 - sw / 2 / w); At.y = h <= sh + 1 ? .5f : Mathf.Clamp(At.y, sh / 2 / h, 1 - sh / 2 / h); if (e.type != EventType.Repaint) return; var o = new Vector2(sw / 2 - At.x * w, sh / 2 - At.y * h); GUI.color = new Color(.11f, .07f, .05f); GUI.DrawTexture(new Rect(0, 0, sw, sh), Texture2D.whiteTexture); GUI.color = Color.white; GUI.DrawTexture(new Rect(o.x, o.y, w, h), sheet);
            foreach (var p in Isle.I.plan.places)
            {
                var s = Sheet(p.x, p.z); var q = o + new Vector2(s.x * w, s.y * h); bool cave = p.kind == "dungeon"; if (p.big == 0 && Zoom < 1.25f && !cave) continue; float r = (cave ? 11 : p.big > 0 ? 13 : 0) * u; var ink = new Color(.23f, .13f, .07f);
                if (r > 0) { Disc(q + new Vector2(0, 2 * u), r * 1.25f, new Color(.2f, .1f, .03f, .35f)); Disc(q, r * 1.2f, ink); Disc(q, r, new Color(.99f, .93f, .77f)); Disc(q, r * .62f, cave ? new Color(.45f, .27f, .62f) : p.name == "The great tower" ? new Color(.16f, .55f, .62f) : p.name == "The city" ? new Color(.86f, .60f, .16f) : new Color(.72f, .27f, .18f)); }
                Words(q + new Vector2(0, r > 0 ? r * 1.2f + 15 * u : 0), p.name, Mathf.RoundToInt((p.big > 0 ? 23 : 17) * u), cave ? new Color(.30f, .15f, .45f) : ink, p.big > 0 ? head : body, r > 0 ? .85f : .5f); if (Zoom > 2.1f && !string.IsNullOrEmpty(p.text)) Words(q + new Vector2(0, r * 1.2f + 37 * u), p.text, Mathf.RoundToInt(15 * u), new Color(.36f, .22f, .13f), body, .7f);
            }
            // the hero
            { var s = Sheet(hero.x, hero.z); var q = o + new Vector2(s.x * w, s.y * h); float b = 1 + .12f * Mathf.Sin(Time.unscaledTime * 4); Disc(q, 25 * u * b, new Color(.10f, .72f, .78f, .28f)); Disc(q, 14 * u, new Color(.10f, .14f, .30f)); Disc(q, 11.5f * u, new Color(.16f, .82f, .86f)); var keep = GUI.matrix; GUIUtility.RotateAroundPivot(yaw * Mathf.Rad2Deg, q); for (int i = 0; i < 10; i++) { float t = i / 10f; GUI.color = Color.Lerp(new Color(.10f, .14f, .30f), Color.white, .92f); float wi = 10 * u * (1 - t); GUI.DrawTexture(new Rect(q.x - wi, q.y - (13 + 14 * t) * u, wi * 2, 1.9f * u), Texture2D.whiteTexture); } GUI.color = Color.white; GUI.matrix = keep; }
            // the name of the floor in the corner, the keys below, on strips of paper
            Strip(new Rect(40 * u, 34 * u, 400 * u, 104 * u), u); Strip(new Rect(sw / 2 - 270 * u, sh - 62 * u, 540 * u, 44 * u), u);
            Words(new Vector2(240 * u, 74 * u), "Floor One", Mathf.RoundToInt(46 * u), new Color(.25f, .13f, .06f), head, .9f); Words(new Vector2(240 * u, 116 * u), "The first floor of the Spire", Mathf.RoundToInt(20 * u), new Color(.36f, .22f, .13f), body); Words(new Vector2(sw / 2, sh - 41 * u), "Drag to move    Wheel to come nearer    M to close", Mathf.RoundToInt(18 * u), new Color(.36f, .22f, .13f), body);
        }
    }
}
