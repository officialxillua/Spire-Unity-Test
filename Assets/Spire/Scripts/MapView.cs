// The map of Floor One: the island as it is drawn for every floor, with every place on it. Drag to move it, the wheel to come nearer, and an arrow shows where the hero stands and which way he looks.
using UnityEngine;

namespace SpireTest
{
    public static partial class MapView
    {
        public static bool Open; public static float Zoom = .1f; public static Vector2 At = new Vector2(.5f, .44f); static Texture2D sheet, flat, dot; static Font head, body; static GUIStyle st; static Vector2 drag; static bool held; static float age;
        const float W = 1650, H = 1660, PerX = .847f, PerZ = .53361f, AtX = 866.58f, AtZ = 403.84f; // the picture, seen from a little above: a metre is wider than it is high
        // from a place of the world to the picture, 0 to 1
        public static Vector2 Sheet(float x, float z) { return new Vector2((AtX + x * PerX) / W, (AtZ - z * PerZ) / H); }
        // the older sheet, painted straight from above, is still the small map in the corner of the screen
        public static Vector2 Flat(float x, float z) { return new Vector2((1880 + x) * 1.1f / 4136, (519 - z) * 1.1f / tall); }
        // the strip with the keys has its own room below the picture
        static float Foot { get { return 66 * Screen.height / 1080f; } } static Vector2 Home { get { return new Vector2(.5f, Screen.height / 2f / (H * Fit * Least)); } }
        static Vector2 Held(Vector2 a, float zoom) { float sw = Screen.width, sh = Screen.height, w = W * Fit * zoom, h = H * Fit * zoom; return new Vector2(w <= sw ? .5f : Mathf.Clamp(a.x, sw / 2 / w, 1 - sw / 2 / w), h <= sh + 1 ? sh / 2 / h : Mathf.Clamp(a.y, sh / 2 / h, 1 - sh / 2 / h)); }
        public static void Show(bool on, Vector3 at) { Open = on; age = 0; if (on) Afresh(); if (on && In.Robot) { var s = Sheet(at.x, at.z); At = Vector2.Lerp(new Vector2(.5f, .5f), s, .6f); } }
        public static Texture2D Paper { get { if (!flat) { var t = Resources.Load<TextAsset>("SpireIsle/map"); if (!t) return null; var b = t.bytes; Resources.UnloadAsset(t); flat = Pressed(b); if (!flat) { flat = new Texture2D(2, 2, TextureFormat.RGB24, false, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 1 }; flat.LoadImage(b, true); } tall = flat.height; } return flat; } } public static Vector2 Size(float metres) { return new Vector2(metres * 1.1f / 4136, metres * 1.1f / tall); }
        // the older sheet comes pressed for the graphics card (BC7: "SMAP", width, height, then the picture from its lowest row on, packed); a plain JPG in its place still works. SpireMini.shader only ever reads the full size, so there are no smaller ones
        static float tall = 2574;
        static Texture2D Pressed(byte[] b)
        {
            if (b.Length < 12 || b[0] != 'S' || b[1] != 'M' || b[2] != 'A' || b[3] != 'P') return null; int w = System.BitConverter.ToInt32(b, 4), h = System.BitConverter.ToInt32(b, 8), n = 0, k; var raw = new byte[w * h];
            using (var g = new System.IO.Compression.GZipStream(new System.IO.MemoryStream(b, 12, b.Length - 12), System.IO.Compression.CompressionMode.Decompress)) while (n < raw.Length && (k = g.Read(raw, n, raw.Length - n)) > 0) n += k;
            var t = new Texture2D(w, h, TextureFormat.BC7, false, false) { name = "Paper map", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 1 }; t.LoadRawTextureData(raw); t.Apply(false, true); return t;
        }
        static Vector2 pressed; static float moved;
        static bool Load()
        {
            if (sheet && dot) return true; var t = Resources.Load<TextAsset>("SpireIsle/floorone"); if (!t) return false; if (sheet) UnityEngine.Object.Destroy(sheet); sheet = new Texture2D(2, 2, TextureFormat.RGB24, true, false) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 1 }; sheet.LoadImage(t.bytes, false); Resources.UnloadAsset(t); sheet.Compress(true); sheet.Apply(false, true); Skies();
            dot = new Texture2D(64, 64, TextureFormat.RGBA32, true, true); var c = new Color32[4096]; for (int i = 0; i < 4096; i++) { float d = new Vector2(i % 64 - 31.5f, i / 64 - 31.5f).magnitude; c[i] = new Color(1, 1, 1, Mathf.Clamp01(31 - d)); } dot.SetPixels32(c); dot.Apply(true, true); head = Resources.Load<Font>("SpireFonts/Cinzel-Bold"); body = Resources.Load<Font>("SpireFonts/Kanit-SemiBold"); return true;
        }
        static void Strip(Rect q, float u) { var full = new Rect(0, 0, 1, 1); GUI.DrawTexture(q, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.23f, .13f, .07f, .95f), 0, 9 * u); q.x += 3 * u; q.y += 3 * u; q.width -= 6 * u; q.height -= 6 * u; GUI.DrawTexture(q, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.95f, .87f, .68f, .97f), 0, 7 * u); }
        static void Disc(Vector2 p, float r, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(p.x - r, p.y - r, r * 2, r * 2), dot); GUI.color = Color.white; }
        static void Words(Vector2 p, string s, int size, Color c, Font f, float paper = .8f)
        {
            if (st == null) st = new GUIStyle(); st.font = f; st.fontSize = size; st.alignment = TextAnchor.MiddleCenter; st.clipping = TextClipping.Overflow; var q = new Rect(p.x - 300, p.y - 30, 600, 60); st.normal.textColor = new Color(.99f, .94f, .80f, paper); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; GUI.Label(new Rect(q.x + Mathf.Cos(a) * size * .10f, q.y + Mathf.Sin(a) * size * .10f, q.width, q.height), s, st); } st.normal.textColor = c; GUI.Label(q, s, st);
        }
        // the mouse: drag to move the sheet, the wheel to come nearer to where the pointer is
        public static void Tick()
        {
            if (!Open || In.Robot || In.Chat) { held = false; return; } float sw = Screen.width, sh = Screen.height, fit = Fit, least = Least; var m = new Vector2(In.Pointer.x, sh - In.Pointer.y); Zoom = Mathf.Clamp(Zoom, least, Nearest); if (More(m)) return;
            if (In.Wheel != 0) { float z = Mathf.Clamp(Zoom * Mathf.Pow(1.18f, In.Wheel), least, Nearest), k = 1 / (fit * Zoom) - 1 / (fit * z); var c = m - new Vector2(sw, sh) / 2; At += new Vector2(c.x * k / W, c.y * k / H); Zoom = z; }
            if (In.Fire) { if (!held) { pressed = m; moved = 0; } else moved += (m - drag).magnitude; if (held && moved > 7 * sh / 1080) glides = false; if (held) At -= new Vector2((m.x - drag.x) / (W * fit * Zoom), (m.y - drag.y) / (H * fit * Zoom)); held = true; drag = m; } else { if (held && moved < 7 * sh / 1080 && m.y > 125 * sh / 1080 && !Clicks()) { } held = false; }
        }
        /// the name of a floor and what can be done with its map: the same on every map, in the same place
        static void Corner(string name, string line, bool story, bool fog, float u)
        {
            Strip(new Rect(40 * u, 34 * u, 350 * u, 104 * u), u); int size = Mathf.RoundToInt(46 * u); float w = Wide(name, size, head); if (w > 318 * u) size = Mathf.FloorToInt(size * 318 * u / w);
            Words(new Vector2(215 * u, 74 * u), name, size, new Color(.25f, .13f, .06f), head, .9f); Words(new Vector2(215 * u, 116 * u), line, Mathf.RoundToInt(19 * u), new Color(.36f, .22f, .13f), body);
            SheetBtn(FloorsBtn(u), "All floors", u); if (!Drawn(0)) return; SheetBtn(StoryBtn(u), story ? "Hide the lore" : "Show the lore", u); SheetBtn(MistBtn(u), fog ? "Fog of war: on" : "Fog of war: off", u);
        }
        // X marks a place: the name under the pointer if there is one, else the spot itself. X on the mark takes it away
        static void Choose(Vector2 m)
        {
            float sw = Screen.width, sh = Screen.height, fit = Mathf.Max(sw / W, sh / H) * Zoom; var p = Ground(m); var s = p; float near = 24 * sh / 1080 / fit / PerX; if (Mark.On && (Mark.At - p).magnitude < near) { Mark.Clear(); return; }
            string n = "Your mark"; float best = near; if (Known(p)) foreach (var q in Isle.I.plan.places) { if (q.big == 0 && Zoom < 1.25f && q.kind != "dungeon") continue; float d = new Vector2(q.x - p.x, q.z - p.y).magnitude; if (d < best) { best = d; n = q.name; s = new Vector2(q.x, q.z); } } Mark.Set(best < near ? s : p, n);
        }
        public static void Draw(Vector3 hero, float yaw)
        {
            if (!Open || !Isle.I || !Load()) return; float sw = Screen.width, sh = Screen.height, u = sh / 1080, fit = Fit; Zoom = Mathf.Clamp(Zoom, Least, Nearest); var e = Event.current;
            float w = W * fit * Zoom, h = H * fit * Zoom; At = Held(At, Zoom); if (e.type != EventType.Repaint) return; var o = new Vector2(sw / 2 - At.x * w, sh / 2 - At.y * h); if (Floors) { FloorsDraw(u); return; }
            var pic = new Rect(o.x, o.y, w, h); if (Skies()) SkyPart(new Rect(0, 0, sw, sh), 0, pic.y, h, 1); else { GUI.color = new Color(.36f, .68f, .88f); GUI.DrawTexture(new Rect(0, 0, sw, sh), Texture2D.whiteTexture); } GUI.color = Color.white; GUI.DrawTexture(pic, sheet); if (skies) { Feather(pic, 0, sw, u); SideClouds(pic, 0, sw, u); } CloseDraw(o, w, h); Zones(); LightDraw(o, w, h); MistDraw(pic);
            CampsDraw(o, w, h, u); /* CampZones.cs */ PinsDraw(o, w, h, u); if (Mark.On) { var s = Sheet(Mark.At.x, Mark.At.y); var q = o + new Vector2(s.x * w, s.y * h); float z = 46 * u; var pin = Mx.T("pin"); GUI.color = new Color(.1f, .06f, .03f, .9f); GUI.DrawTexture(new Rect(q.x - z / 2 - 3 * u, q.y - z - 3 * u, z + 6 * u, z + 6 * u), pin); GUI.color = Mark.Col; GUI.DrawTexture(new Rect(q.x - z / 2, q.y - z, z, z), pin); GUI.color = Color.white; }
            // the hero
            { var s = Sheet(hero.x, hero.z); var q = o + new Vector2(s.x * w, s.y * h); float b = 1 + .12f * Mathf.Sin(Time.unscaledTime * 4); Disc(q, 25 * u * b, new Color(.10f, .72f, .78f, .28f)); Disc(q, 14 * u, new Color(.10f, .14f, .30f)); Disc(q, 11.5f * u, new Color(.16f, .82f, .86f)); var keep = GUI.matrix; GUIUtility.RotateAroundPivot(yaw * Mathf.Rad2Deg, q); for (int i = 0; i < 10; i++) { float t = i / 10f; GUI.color = Color.Lerp(new Color(.10f, .14f, .30f), Color.white, .92f); float wi = 10 * u * (1 - t); GUI.DrawTexture(new Rect(q.x - wi, q.y - (13 + 14 * t) * u, wi * 2, 1.9f * u), Texture2D.whiteTexture); } GUI.color = Color.white; GUI.matrix = keep; }
            // the keys below and the name of the floor in the corner, on strips of paper
            Strip(new Rect(sw / 2 - 350 * u, sh - 62 * u, 700 * u, 44 * u), u); Words(new Vector2(sw / 2, sh - 41 * u), Keys_, Mathf.RoundToInt(18 * u), new Color(.36f, .22f, .13f), body); LegendDraw(0, 1, u); Corner("Floor One", FogLine, false, !NoFog, u); TopDraw(u);
        }
    }
}
