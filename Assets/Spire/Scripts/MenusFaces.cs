// The faces in the menus: the small picture at the top left, the hero's page, the choice of class, the players' page, the givers of quests, the keepers of shops.
// They used to be painted beforehand. Now each is a photograph of the very person: the same body, hair, outfit and helmet as in the world, taken anew as soon as something about them changes.
// Mx.Cell asks here before it takes a square out of the old sheets.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Faces
    {
        class Shot { public string key = "", want = ""; public RenderTexture t; public Func<Sitter> who; public float asked = -9, seen = -9; public int size; public bool failed; public float raw = -1; public int tries; /* the editor was still making shaders: what is not ready is drawn in plain cyan, so the picture is taken again at raw */ }
        // whoever sits for the picture: made for it, or somebody who stands in the world anyway
        class Sitter { public Figure f; public Person p; public Rig rig; public float low, high; public Action done; }
        static readonly Dictionary<string, Shot> all = new Dictionary<string, Shot>(); static Camera eye; static Shot now; static Sitter sits; static int step; static float rest, wait;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { all.Clear(); eye = null; now = null; sits = null; step = 0; rest = 0; Keepers.Clear(); }
        /// who stands behind the counter of a shop at the moment (Folk)
        public static readonly Dictionary<string, Rig> Keepers = new Dictionary<string, Rig>();

        static readonly string[] heroIds = new string[64];
        /// draws the person instead of the square of an old sheet. False: this sheet is none of people
        public static bool Draw(string sheet, int i, float x, float y, float w, float h, Color c)
        {
            if (sheet != "heroes" && sheet != "givers" && sheet != "keepers") return false; string id = sheet == "heroes" && i >= 0 && i < heroIds.Length ? heroIds[i] ?? (heroIds[i] = sheet + i) : sheet + i; /* HUD-LAY: the face of the hero is asked for in every picture */ if (sheet == "keepers") { var s = Menus.Counter_; id = sheet + (s != null ? s.n + s.keeper : i.ToString()); } Shot q; if (!all.TryGetValue(id, out q)) all[id] = q = new Shot { size = sheet == "givers" ? 768 : 384 }; float T = Time.unscaledTime; q.seen = T;
            // a look three times a second whether something is different
            if (T - q.asked > .33f) { q.asked = T; Ask(q, sheet, i); }
            if (q.t && !q.t.IsCreated()) q.key = ""; if (q.t && q.key != "") { GUI.color = c; GUI.DrawTexture(new Rect(x, y, w, h), q.t, ScaleMode.StretchToFill, true); GUI.color = Color.white; } return true;
        }
        static void Ask(Shot q, string sheet, int i)
        {
            if (sheet == "heroes")
            {
                if (i < 0 || i / 2 >= DB.Classes.Length) return; string cls = DB.Classes[i / 2].id; bool fem = i % 2 == 1; var l = PeopleStage.Of(cls, fem); var w = Worn(cls, fem); if (w.Length == 6) w = Dyes.With(cls, w, fem, Bag.Class == cls ? Bag.Me : In.Robot || !Menus.On ? null : Bag.Other(cls)); if (!In.Robot && !Gowns.Ready(cls, w, fem)) return; /* it is still being read: asked again soon */ string gown = Masks.Gown(cls, w) ?? Gowns.Of(cls, w); q.want = l.Save() + "/" + gown + "/" + Suit.Sign(w); q.who = () => { var f = new Figure(l); f.Dress(gown); Dyes.On(f, w); float up = f.helm != null ? .40f : .34f; return new Sitter { f = f, low = -.36f, high = up, done = f.Destroy }; };
            }
            else if (sheet == "givers")
            {
                var g = Array.Find(MD.F.givers, v => v.face == i); if (g == null) return; q.want = g.n; q.who = () => { var p = Giver.Likeness(g); return new Sitter { p = p, rig = p.rig, low = -.62f, high = .32f, done = p.Destroy }; };
            }
            else
            {
                var s = Menus.Counter_; Rig r = null; if (s != null) Keepers.TryGetValue(s.n, out r); bool there = r != null && r.man != null && r.root && r.root.gameObject.activeInHierarchy; string n = s != null && s.keeper != "" ? s.keeper : "The keeper " + i, k = s != null ? s.k : null; if (there) { q.want = "there " + n; q.who = () => new Sitter { rig = r, low = -.36f, high = .32f }; } else if (q.key.StartsWith("there")) q.want = q.key; else { q.want = n; q.who = () => { var p = new Person(n, Folk.Woman(n), k, Far, 0); return new Sitter { p = p, rig = p.rig, low = -.36f, high = .32f, done = p.Destroy }; }; }
            }
        }
        // what the hero of a class has on: his own bag knows it
        static int[] Worn(string cls, bool fem) { if (Bag.Class == cls) return Suit.Mine(cls); if (In.Robot || !Menus.On) return Suit.Class(cls); var b = Bag.Other(cls); if (b.w == null || b.w.Length < 6) return Suit.Class(cls); return Costume.Of(cls, b, fem); }

        static readonly Vector3 Far = new Vector3(0, -900, 0);
        /// once a picture of the game: one person at a time comes in, stands still for a moment, and is photographed
        public static void Tick()
        {
            if (now == null)
            {
                rest -= Time.unscaledDeltaTime; if (rest > 0) return; float T = Time.unscaledTime; Shot best = null; foreach (var q in all.Values) if (q.who != null && !q.failed && (q.want != q.key || q.raw >= 0 && T >= q.raw) && T - q.seen < .6f && (best == null || q.key == "" && best.key != "")) best = q; if (best == null) return; now = best; step = 0; wait = 0; now.asked = T;
                try { taking = now.want; sits = now.who(); } catch (Exception e) { Debug.LogException(e); now.failed = true; now = null; sits = null; } return;
            }
            // the clothes of townspeople are made ready beside the game: whoever is not dressed yet is not photographed yet
            if (step == 0 && sits != null && sits.p != null && sits.p.rig.Fitting()) { wait += Time.unscaledDeltaTime; if (wait < 6) return; if (sits.done != null) sits.done(); sits = null; now = null; rest = 1; return; }
            step++; try { if (step == 1) { if (sits.f != null) { sits.f.walk.Put(Far, 0); for (int i = 0; i < 10; i++) sits.f.walk.Drive(Vector2.zero, 0, 1 / 30f); } else if (sits.p != null) for (int i = 0; i < 10; i++) sits.p.Tick(1 / 30f); return; } if (step == 2) { Photograph(); return; } } catch (Exception e) { Debug.LogException(e); now.failed = true; } if (sits != null && sits.done != null) sits.done(); sits = null; now = null; rest = .05f;
        }
        static string taking;
        // in the editor shaders are made while the game runs. A picture that is kept has to wait for them; a finished build has them all
        static void Take()
        {
            if (now.key != taking) now.tries = 0; now.raw = -1;
#if UNITY_EDITOR
            bool beside = UnityEditor.ShaderUtil.allowAsyncCompilation; UnityEditor.ShaderUtil.allowAsyncCompilation = false; try { eye.Render(); } finally { UnityEditor.ShaderUtil.allowAsyncCompilation = beside; }
            if (UnityEditor.ShaderUtil.anythingCompiling && now.tries++ < 20) now.raw = Time.unscaledTime + .8f;
#else
            eye.Render();
#endif
            now.key = taking;
        }
        static void Photograph()
        {
            var fig = sits.f ?? (sits.rig != null ? sits.rig.man : null); if (fig == null) { now.failed = true; return; } if (!eye) { eye = new GameObject("Faces").AddComponent<Camera>(); eye.enabled = false; eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = new Color(0, 0, 0, 0); eye.cullingMask = 1 << 31; eye.fieldOfView = 18; eye.allowHDR = false; eye.nearClipPlane = .3f; eye.farClipPlane = 12; }
            if (!now.t) now.t = new RenderTexture(now.size, now.size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4, name = "Face" };
            var foot = fig.root; var turn = foot.rotation * Quaternion.Euler(0, 16, 0); var head = foot.position + Vector3.up * fig.FaceY; var at = head + Vector3.up * (sits.low + sits.high) / 2; var to = turn * new Vector3(0, .03f, 1); eye.transform.position = at + to * ((sits.high - sits.low) / 2 / Mathf.Tan(9 * Mathf.Deg2Rad)); eye.transform.LookAt(at);
            // the light of a studio, whatever the weather is outside
            var sun = Gfx.Sun; var was = sun ? sun.transform.rotation : Quaternion.identity; var col = sun ? sun.color : Color.white; float power = sun ? sun.intensity : 1; var shade = sun ? sun.shadows : LightShadows.None; Vector4 a = Shader.GetGlobalVector("_SpireShade"), b = Shader.GetGlobalVector("_SpireAir"), rim = Shader.GetGlobalVector("_SpireRim"); float lamps = Shader.GetGlobalFloat("_SpireLampN"); var L = new List<Renderer>(fig.Renderers); var layer = new int[L.Count]; var hid = new bool[L.Count];
            try
            {
                if (sun) { sun.transform.rotation = Quaternion.LookRotation(-(turn * new Vector3(-.45f, .62f, .80f))); sun.color = new Color(1, .97f, .92f); sun.intensity = 1; sun.shadows = LightShadows.None; } Shader.SetGlobalVector("_SpireShade", new Vector4(.66f, .64f, .86f, 1)); Shader.SetGlobalVector("_SpireAir", new Vector4(b.x, b.y, b.z, 0)); Shader.SetGlobalVector("_SpireRim", new Vector4(1, .84f, .62f, 1)); Shader.SetGlobalFloat("_SpireLampN", 0);
                for (int i = 0; i < L.Count; i++) if (L[i]) { layer[i] = L[i].gameObject.layer; hid[i] = !L[i].enabled; L[i].gameObject.layer = 31; L[i].enabled = true; } eye.targetTexture = now.t; Take();
            }
            finally
            {
                eye.targetTexture = null; for (int i = 0; i < L.Count; i++) if (L[i]) { L[i].gameObject.layer = layer[i]; L[i].enabled = !hid[i]; } if (sun) { sun.transform.rotation = was; sun.color = col; sun.intensity = power; sun.shadows = shade; } Shader.SetGlobalVector("_SpireShade", a); Shader.SetGlobalVector("_SpireAir", b); Shader.SetGlobalVector("_SpireRim", rim); Shader.SetGlobalFloat("_SpireLampN", lamps);
            }
        }
    }
    public static partial class Menus { /// the shop whose counter is open
        public static ShopD Counter_ { get { return win == SpireTest.Win.Shop ? shop : null; } } }
}
