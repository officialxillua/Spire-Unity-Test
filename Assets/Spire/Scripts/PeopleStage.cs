// Who the heroes are: one person for every class, as a woman and as a man, and the pages of the creator where they are shaped.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class PeopleStage
    {
        public static float Zoom = 1; static float near; static readonly Dictionary<string, PersonLook> kept = new Dictionary<string, PersonLook>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { Zoom = 1; near = 0; bare = Gowns.Bareheaded = false; kept.Clear(); }

        // every class keeps its own person, a man and a woman, between one game and the next
        static string Key(string cls, bool fem) { return Who.P + "spire.person." + Wield.One(cls) + (fem ? "_f" : "_m"); } // WEAPON
        /// a hero was deleted: the next one of this class begins with a face of its own
        public static void Forget(string cls) { foreach (bool f in new[] { true, false }) { kept.Remove(Key(cls, f)); PlayerPrefs.DeleteKey(Key(cls, f)); } }
        public static PersonLook Of(string cls, bool fem) { string k = Key(cls, fem); PersonLook l; if (kept.TryGetValue(k, out l)) return l; l = In.Robot ? null : PersonLook.Load(PlayerPrefs.GetString(k, "")); if (l == null && !In.Robot && Who.P != "" && Heroes.Has(cls)) l = PersonLook.Load(PlayerPrefs.GetString("spire.person." + cls + (fem ? "_f" : "_m"), "")); /* from before the looks belonged to an account */ if (l == null) l = new PersonLook(fem); l.female = fem; l.hair = Looks.Cut(l.hair, fem); return kept[k] = l; }
        public static PersonLook Now { get { return Of(DB.Classes[Game.I.classI].id, Game.I.female); } }
        public static void Put(PersonLook l) { l.female = Game.I.female; l.hair = Looks.Cut(l.hair, l.female); kept[Key(DB.Classes[Game.I.classI].id, l.female)] = l; Apply(); }
        // after a change in the creator
        public static void Apply() { var l = Now; var h = Game.I.hero; if (h != null && h.rig != null && h.rig.man != null) h.rig.Again(); if (!In.Robot) PlayerPrefs.SetString(Key(DB.Classes[Game.I.classI].id, l.female), l.Save()); }

        static bool bare; public static void Tick(float dt) { { var me = Game.I.hero; if (me != null && me.rig != null && Menus.On && Bag.Class == me.c.id) { var w = Bag.Me.w; if (w != null && w.Length > 8) me.rig.Rearm(Gear.Plain(w[7]), Gear.Plain(w[8])); } } { var me = Game.I.hero; if (me != null && me.rig != null) me.rig.Unarmed = Game.Now == Mode.Pick && Hud.Now == Panel.Pick && Hud.Tab == 1; } Faces.Tick(); { bool b = Game.Now == Mode.Pick && Hud.Now == Panel.Pick && Hud.Tab > 1; if (b != bare) { bare = Gowns.Bareheaded = b; var h = Game.I.hero; if (h != null && h.rig != null && h.rig.man != null) h.rig.Again(); } } if (Game.Now == Mode.Pick && !Hud.Paused) Zoom = Mathf.Clamp(Zoom * (1 - In.Wheel * .08f), .55f, 1.5f); }
        // the camera of the creator: all of the figure, or close to the face or the hair
        public static bool View(Camera C, float dt)
        {
            var fig = Game.I.hero != null && Game.I.hero.rig != null ? Game.I.hero.rig.man : null; if (fig == null || Game.Now != Mode.Pick) return false; float to = Hud.Tab == 2 || Hud.Tab == 4 ? 1 : Hud.Tab == 3 ? .8f : 0; near = Mathf.Lerp(near, to, 1 - Mathf.Exp(-6 * dt)); float d = Mathf.Lerp(4.3f, 1.0f, near) * Zoom, full = fig.FaceY * .56f, close = Mathf.Clamp01((d - .9f) / 3.2f); var t = Game.I.hero.pos + new Vector3(0, Mathf.Lerp(fig.FaceY - .01f, full, close), 0); C.fieldOfView = 38; C.transform.position = t + new Vector3(0, .10f * close, -d); C.transform.LookAt(t); return true;
        }
    }

    // the pages Body, Face, Hair and Look of the creator
    public static partial class Hud
    {
        static void Knob_(int i, float x, ref float y, float w)
        {
            var l = PeopleStage.Now; var k = Knobs.All[i]; float lo = k.zero ? 0 : -100, v = l.v[i], q = x + w * Mathf.InverseLerp(lo, 100, v), z = x + w * Mathf.InverseLerp(lo, 100, 0), yy = y + 35; bool on = Grab(300 + i, x - 10, y + 20, w + 20, 30); Text(x, y, w, 26, k.name, 18, Cream, TextAnchor.UpperLeft, true); Text(x, y, w, 26, People.Show(l, i), 17, v == 0 ? Dim : GoldC, TextAnchor.UpperRight);
            Box(x, yy - 3, w, 6, new Color(1, 1, 1, .16f), 3); Box(Mathf.Min(q, z), yy - 3, Mathf.Abs(q - z), 6, Lilac, 3); if (!k.zero) Box(z - 1, yy - 7, 2, 14, new Color(1, 1, 1, .4f)); Dot(q, yy, on ? 12 : 9, Color.white); Dot(q, yy, on ? 7 : 5, Lilac); y += 53;
            if (on) { int n = Mathf.RoundToInt(Mathf.Lerp(lo, 100, Mathf.Clamp01((mouse.x - x) / w))); if (Mathf.Abs(n) < 2) n = 0; n = Knobs.Fit(i, n); if (n != l.v[i]) { l.v[i] = n; Changed(); } }
        }
        static void Groups(bool face, string names, float x, float y, float w) { string last = null; for (int i = 0; i < Knobs.All.Length; i++) { var k = Knobs.All[i]; if (k.face != face || names.IndexOf(k.group, StringComparison.Ordinal) < 0) continue; if (k.group != last) { last = k.group; Text(x, y, w, 30, last, 21, GoldC, TextAnchor.UpperLeft, true); y += 34; } Knob_(i, x, ref y, w); } }
        static void Choice(float x, ref float y, float w, string s, string[] names, ref int v) { Text(x, y, w, 28, s, 21, Cream, TextAnchor.UpperLeft, true); float b = (w - 16) / 3; for (int i = 0; i < 3; i++) if (Btn(x + i * (b + 8), y + 36, b, 44, names[i], v == i, true, 18) && v != i) { v = i; Changed(); } y += 98; }
        // the makeup of a woman, and below it how strong it is, from nothing to half as much again
        static void Makeup_(float x, ref float y, float w)
        {
            var l = PeopleStage.Now; if (!l.female) return; var N = People.MakeupNames; float b = (w - 16) / 3; Text(x, y, w, 28, "Makeup", 21, Cream, TextAnchor.UpperLeft, true); y += 36;
            for (int i = 0; i < N.Length; i++) if (Btn(x + i % 3 * (b + 8), y + i / 3 * 50, b, 42, N[i], l.makeup == i, true, 16) && l.makeup != i) { l.makeup = i; Changed(); } y += (N.Length + 2) / 3 * 50 + 8; if (l.makeup <= 0) return;
            const int Most = 150; float q = x + w * Mathf.Clamp01(l.makeupStrength / (float)Most), yy = y + 35; bool on = Grab(380, x - 10, y + 20, w + 20, 30); Text(x, y, w, 26, "Makeup strength", 18, Cream, TextAnchor.UpperLeft, true); Text(x, y, w, 26, l.makeupStrength + "%", 17, l.makeupStrength == 100 ? Dim : GoldC, TextAnchor.UpperRight);
            Box(x, yy - 3, w, 6, new Color(1, 1, 1, .16f), 3); Box(x, yy - 3, q - x, 6, Lilac, 3); Box(x + w * 100 / Most - 1, yy - 7, 2, 14, new Color(1, 1, 1, .4f)); Dot(q, yy, on ? 12 : 9, Color.white); Dot(q, yy, on ? 7 : 5, Lilac); y += 53;
            if (on) { int n = Mathf.RoundToInt(Mathf.Clamp01((mouse.x - x) / w) * Most); if (Mathf.Abs(n - 100) < 3) n = 100; if (n != l.makeupStrength) { l.makeupStrength = n; Changed(); } }
        }
        static void Faces_(float x, ref float y, float w)
        {
            var l = PeopleStage.Now; var F = FaceLook.Of(l.female); float b = (w - 16) / 3; Text(x, y, w, 28, "Ready faces", 21, GoldC, TextAnchor.UpperLeft, true); y += 34; for (int i = 0; i < F.Length; i++) { bool on = F[i].On(l); if (Btn(x + i % 3 * (b + 8), y + i / 3 * 46, b, 40, F[i].name, on, true, 16) && !on) { F[i].Put(l); Changed(); } } y += (F.Length + 2) / 3 * 46 + 10;
        }
        // presets and a free colour. none: what an empty colour is called, and other: what it looks like
        static void Ink_(float x, ref float y, float w, string s, ref string hex, string[] ready, int id, string none = null, string other = null)
        {
            bool empty = string.IsNullOrEmpty(hex); if (none != null) { if (Btn(x, y, w, 40, s + ": " + none, empty, true, 17)) { hex = empty ? other : ""; Changed(); } y += 50; if (empty) { y += 6; return; } } var c = Looks.Hex(empty ? other ?? "#ffffff" : hex); var was = c; Picker(x, y, w, s, ref c, ready, id); if (c != was) hex = "#" + ColorUtility.ToHtmlStringRGB(c).ToLowerInvariant(); y += 40 + (ready.Length + 5) / 6 * 48 + 12 + 130 + 22 + 30;
        }
        static void PeoplePages()
        {
            var G = Game.I; var l = PeopleStage.Now; float LX = 60, RX = W - 380, SW = 320, y = 116; Text(0, H - 124, W, 26, Tab == 1 ? "Without the outfit, so that the body can be seen" : "", 16, Dim, TextAnchor.UpperCenter);
            if (Tab == 1) { Groups(false, "Overall|Head and neck|Upper body", LX, 108, SW); Groups(false, "Arms|Hips and legs", RX, 108, SW); }
            else if (Tab == 2) { Groups(true, "Shape|Eyes", LX, 108, SW); float fy = 108; Faces_(RX, ref fy, SW); Groups(true, "Nose|Mouth|Ears", RX, fy, SW); }
            else if (Tab == 3)
            {
                // a picture of every cut that fits this head, five beside each other; the first one is no hair at all. Under them the name of the one that is worn or pointed at
                var all = new List<int> { 0 }; for (int i = 1; i < People.Styles.Length; i++) if (Looks.Fits(i - 1, l.female)) all.Add(i); int n = all.Count; float cw = SW / 5, bh = Mathf.Min(cw, (H - 116 - 190) / Mathf.Ceil(n / 5f)); int show = Mathf.Max(0, System.Array.IndexOf(People.Styles, l.hair ?? "")); for (int k = 0; k < n; k++)
                {
                    int i = all[k]; float hx = LX + k % 5 * cw, hy = y + 40 + k / 5 * bh; bool on = (l.hair ?? "") == People.Styles[i]; if (Over(hx, hy, cw - 4, bh - 4)) show = i; if (Btn(hx, hy, cw - 4, bh - 4, i == 0 ? "None" : "", on, true, 15) && !on) { l.hair = People.Styles[i]; Changed(); }
                    if (i > 0) { float z = Mathf.Min(cw, bh) - 8; Mx.Cell("hairs", Looks.Own(i - 1, l.female), 10, 112, hx + (cw - 4 - z) / 2, hy + (bh - 4 - z) / 2, z, z, Color.white); }
                }
                Text(LX, y, SW + 60, 28, "Hair: " + People.StyleNames[show], 21, Cream, TextAnchor.UpperLeft, true);
                Ink_(RX, ref y, SW, "Hair colour", ref l.hairColor, People.Hairs, 370); Ink_(RX, ref y, SW, "Tips", ref l.tipColor, People.Hairs, 372, "same as the hair", People.Hairs[5]);
            }
            else
            {
                Choice(LX, ref y, SW, "Eyes", People.EyeNames, ref l.eye); Choice(LX, ref y, SW, "Brows", People.BrowNames, ref l.brow); Choice(LX, ref y, SW, "Mouth", People.MouthNames, ref l.mouth); Ink_(LX, ref y, SW, "Skin", ref l.skin, People.Skins, 374); Makeup_(LX, ref y, SW);
                y = 116; Ink_(RX, ref y, SW, "Eye colour", ref l.eyeColor, People.Eyes, 376); Ink_(RX, ref y, SW, "Brow colour", ref l.browColor, People.Brows, 378, "same as the hair", People.Brows[0]);
            }
            if (Btn(RX, H - 116, SW / 2 - 8, 48, "Reset", false, true, 19)) Game.Next = () => PeopleStage.Put(new PersonLook(G.female)); if (Btn(RX + SW / 2 + 8, H - 116, SW / 2 - 8, 48, "Random", false, true, 19)) Game.Next = () => PeopleStage.Put(PersonLook.Random(G.female));
        }
    }
}
