// How the Warlock's abilities look: the second look of the thin ones. By Abel. Nothing in here hurts, heals, waits or aims; all of that stays where it was (Skills.cs, WarlockFiends.cs, WarlockHexes.cs).
// One switch for each ability. In the Unity editor the new look is on until somebody turns it off (button at the foot of the tree page). For players it is off until "on" is true in SpireData/abellooks.json.
// Where an old light has to give way, Skills.cs asks Draws(): true means "I have drawn it", and the old line is left out. That call is also how this file learns of every beat of a beam, at the very moment it hurts.
// Everything hangs on Fx: when the fight is cleared, all of it is gone. Chance here is a dice of its own, so that the fight rolls the same numbers with either look.
using System;
using System.Collections.Generic;
using UnityEngine;
using Ev = System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, System.Action>>;

namespace SpireTest
{
    public static class WarlockLook
    {
        // ---- the switches ----
        /// thinnest first, as they were found
        public static readonly string[] All = { "xk0", "xT8", "wl1_7", "xT5", "xT3", "xk2", "wl2_7", "xT6", "xT4", "xT9", "x3", "xk1", "xT7" };
        [Serializable] class OneL { public bool on; public string move, name, text; } [Serializable] class ListL { public OneL[] looks; }
        static HashSet<string> given; static readonly Dictionary<string, bool> mine = new Dictionary<string, bool>();
        static HashSet<string> Given { get { if (given != null) return given; given = new HashSet<string>(); var t = Resources.Load<TextAsset>("SpireData/abellooks"); var l = t ? JsonUtility.FromJson<ListL>(t.text) : null; if (l != null && l.looks != null) foreach (var a in l.looks) if (a.on) given.Add(a.move); return given; } }
        public static bool Has(string move) { return move != null && Array.IndexOf(All, move) >= 0; }
        public static bool Any { get { return Given.Count > 0; } }
        /// does this ability wear its new look
        public static bool New(string move)
        {
            if (!Has(move)) return false;
#if UNITY_EDITOR
            bool v; if (!mine.TryGetValue(move, out v)) mine[move] = v = PlayerPrefs.GetInt("spire.dev.look." + move, 1) == 1; return v;
#else
            return Given.Contains(move);
#endif
        }
        public static void Turn(string move) { if (!Has(move)) return; bool v = !New(move); mine[move] = v; PlayerPrefs.SetInt("spire.dev.look." + move, v ? 1 : 0); PlayerPrefs.Save(); }
        public static void Reset() { given = null; mine.Clear(); links.Clear(); sick.Clear(); shell = hide = null; Imp_(false); }

        // ---- small tools ----
        static System.Random dice = new System.Random(5); static float R(float a, float b) { return a + (b - a) * (float)dice.NextDouble(); }
        static readonly Color Plum = new Color(.20f, .05f, .22f), Hex = Fx.Hex, Pale = new Color(1, .80f, .92f), Mend = new Color(.62f, 1, .62f), Blood = new Color(.95f, .16f, .28f), Sick = new Color(.78f, .84f, .34f);
        static Vector3 Dir(float a, float r) { return new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r); }
        static float Yaw(Vector3 d) { return Mathf.Atan2(d.x, d.z); }
        static float S(float a, float b, float x) { x = Mathf.Clamp01((x - a) / Mathf.Max(1e-4f, b - a)); return x * x * (3 - 2 * x); }
        static float Bow(float k) { return Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI); }
        static Vector3 Up(float h) { return new Vector3(0, h, 0); }
        // on the ground under this place, a little above it
        static Vector3 Floor(Vector3 p, float h = .05f) { return Wild.On ? new Vector3(p.x, Wild.Y(p.x, p.z) + h, p.z) : new Vector3(p.x, p.y + h, p.z); }
        /// weak computers have the particles turned down; they get fewer pieces here too
        static bool Plain { get { return Flow.Amount < .6f; } }
        static Vector3 Chest(Foe f) { return f.Chest + Up(f.height); }
        static float dt { get { return Mathf.Clamp(Fight.T - drawnAt, 0, .1f); } } static float drawnAt;

        // ================ asked by Skills.cs and Fight.cs where an old light stands ================
        public static bool Draws(string m, Hero p, Foe f)
        {
            if (p != null && UmbraInk.Draws(m, p, f)) return true; /* the ink of UmbraInk.cs, while that switch is on */ if (p == null || p.c.id != "warlock" || !New(m)) return false;
            if (f != null) softAt = Fight.T; switch (m) { case "xk0": Beat(m, p, f, .26f); return true; case "xT5": Beat(m, p, f, .42f); return true; case "xT3": Ill(p, f); return true; case "xk2": Imp(p); return true; default: return true; }
        }
        // a beam strikes many times a second. With the big mark of a sword's hit for every one of them nobody sees the beam: its blows get a small mark of their own (asked by Fx.Hit)
        static float softAt = -1; static Color softC = Hex; /// the next blow of this moment is a small one (pets, WarlockPets3.cs)
        public static void Small() { Small(Hex); } public static void Small(Color c) { softAt = Fight.T; softC = c; } public static bool Soft(Vector3 at, bool big) { if (softAt != Fight.T || big) return false; softAt = -1; float s = R(0, 3); var c = softC; Fx.Add(.16f, k => { Fx.Star(at, .34f * (1 - k), s + k, c, 1 - k); Fx.Dot(at, .26f * (1 - k), c, .7f * (1 - k)); }); return true; }
        /// the moments of a cast. Only light and sound go into the list
        public static void Events(Hero p, string m, Ev E)
        {
            if (p == null || p.c.id != "warlock" || UmbraInk.Leads(m) || !New(m)) return; Action<float, Action> At = (t, f) => E.Add(new KeyValuePair<float, Action>(t, f));
            switch (m)
            {
                case "xk0": At(.01f, () => Gather(p, .20f)); At(.11f, () => { var f = p.target != null && p.target.Hittable ? p.target : Combat.For(p) ? null : Fight.Near(p.pos, 14, p.a, 1.5f); if (f != null) Reach(m, p, f, .22f); }); break;
                case "xT5": At(.02f, () => Gather(p, .22f)); At(.14f, () => { var f = p.Mark(12); if (f != null) Reach(m, p, f, .26f); }); break;
                case "xT8": At(.05f, () => Drip(p, p.mL > 0 && Extra(q => q.h > 0))); At(.2f, () => shell = Raise(p, "mirror", 0, p.X, p.mL > 1.05f)); break;
                case "wl1_7": At(.2f, () => hide = Raise(p, "hide", 1, p.X, p.mL > 1.05f)); break;
                case "xT3": At(.02f, () => Gather(p, .26f)); At(.27f, () => { var f = p.Mark(); if (f != null) Spit(p.rig != null ? Hand(p, true) : p.Chest, f); }); break;
                case "xT4": At(.05f, () => Sink(p)); At(.239f, () => Rake(p, Extra(q => q.b > 0))); break;
                case "xT6": { var at = p.Aim(); At(.10f, () => Jaws(at, 2.4f * p.mR, .52f, p.a, p.X, p)); } break;
                case "x3": { var at = p.Aim(); At(.42f, () => Claws(at, 1.8f * p.mR, Extra(q => q.b > 0))); } break;
                case "xk1": { var at = p.Aim(); At(.12f, () => Scratch(at, 3.2f * p.mR, .78f)); At(.9f, () => { float r = 3.2f * p.mR, l = 5 * p.mL; bool tar = Extra(q => q.s > 0); var x = Fight.cx; Circle(at, r, l, tar); Fight.Later(0, () => { foreach (var z in Fight.Zones) if (z.cx == x && z.t < .2f && z.c == Hex) z.quiet = true; }); }); } break;
                case "xT7": At(.10f, () => Breathe(p, .26f)); At(.36f, () => Howl(p, 5 * p.mR, 9)); break;
                case "xT9": At(.46f, () => Rift(p.Front(1.2f), p.a, 9 * p.mR, 4 * p.mL, Extra(q => q.H > 0), p)); break;
            }
        }
        // has this cast an upgrade like that
        static bool Extra(Func<ModD, bool> what) { var x = Fight.cx; if (x == null) return false; return what(new ModD { D = x.D, H = x.H, s = x.slow, b = x.b, h = x.h, L = x.L, R = x.R, x = x.x ? 1 : 0 }); }

        // ================ where a hero's body is ================
        static Transform Bone(Hero p, string n) { return p.rig != null && p.rig.man != null ? p.rig.man.Find(n) : null; }
        static Vector3 Hand(Hero p, bool right) { var h = Bone(p, right ? "RightMiddleProximal" : "LeftMiddleProximal"); return h ? h.position : p.Chest + p.Fwd * .5f + Dir(p.a + Mathf.PI / 2, right ? .2f : -.25f); }
        static Vector3 Elbow(Hero p, bool right) { var h = Bone(p, right ? "RightLowerArm" : "LeftLowerArm"); return h ? h.position : p.Chest + Dir(p.a + Mathf.PI / 2, right ? .3f : -.3f) - Up(.12f); }
        // how far cloth and body stand out from the spine at the height of the chest, in sixteen directions: measured once for every body and outfit, sleeves left out
        const int Round = 16; static readonly float[] girth = new float[Round]; static object girthOf, girthBody; static float girthSize;
        static float Girth(Hero p, float side)
        {
            var man = p.rig != null ? p.rig.man : null; if (man == null) return .24f; var w = man.wear; if (girthBody != (object)man || girthOf != (object)w || girthSize != man.size) Measure(man, w);
            float g = Mathf.Repeat(side / (Mathf.PI * 2) * Round, Round); int i = (int)g % Round; return Mathf.Lerp(girth[i], girth[(i + 1) % Round], g - (int)g);
        }
        static void Measure(Figure man, FigureWear w)
        {
            girthBody = man; girthOf = w; girthSize = man.size; for (int i = 0; i < Round; i++) girth[i] = 0; int b = man.body.Bone("UpperChest"); if (b < 0) { for (int i = 0; i < Round; i++) girth[i] = .24f; return; } var o = man.J[b]; var names = man.body.names; float z = man.size;
            Action<Vector3, int> see = (v, bone) => { if (Mathf.Abs(v.y - o.y + .02f) > .10f) return; string n = names[bone]; if (n != "UpperChest" && n != "Chest" && n != "Spine" && n != "Neck") return; float x = v.x - o.x, y = v.z - o.z, r = Mathf.Sqrt(x * x + y * y) * z; int k = Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(x, y) / (Mathf.PI * 2), 1) * Round) % Round; girth[k] = Mathf.Max(girth[k], r); };
            if (w != null && w.at != null) for (int i = 0; i < w.d.nw && i < w.at.Length; i++) see(w.at[i], w.d.W[w.d.rep[i]].boneIndex0); var P = man.Places; if (P.IsCreated) for (int i = 0; i < P.Length; i += 2) see(P[i], man.body.W[i].boneIndex0);
            for (int i = 0; i < Round; i++) girth[i] = Mathf.Clamp(girth[i], .13f, .36f);
        }
        // the place on the chest a cord is tied to: on the cloth, on the side that looks at the enemy, never further round than the ribs. It hangs on the bone, so it goes wherever the body goes
        static void Breast(Hero p, Vector3 to, ref float side, out Vector3 at, out Vector3 n)
        {
            var t = Bone(p, "UpperChest"); float front = p.a; if (t) { var f = t.rotation * Vector3.forward; f.y = 0; if (f.sqrMagnitude > .01f) front = Yaw(f); } float want = Mathf.Clamp(Mathf.DeltaAngle(front * Mathf.Rad2Deg, Yaw(to - p.pos) * Mathf.Rad2Deg), -72, 72) * Mathf.Deg2Rad; side += Mathf.Clamp((want - side) * (1 - Mathf.Exp(-9 * dt)), -5 * dt, 5 * dt); var d = new Vector3(Mathf.Sin(side), 0, Mathf.Cos(side));
            if (t) { n = t.rotation * d; at = t.position + n * (Girth(p, side) + .015f) + t.rotation * Up(.055f); n.y *= .3f; n = n.normalized; } else { n = Dir(front + side, 1); at = p.pos + Up(p.height + 1.22f) + n * .24f; }
        }

        // ================ Soul siphon and Life tether: something alive between two bodies ================
        const int N = 14;
        class Link
        {
            public string m; public Hero p; public Foe f; public float born, reach, until, side, over = -1, tie, strain, r; public bool hit, thirst, wither, cruel, calm; public Vector3 end; public readonly List<float> gulps = new List<float>(); public readonly float[] lift = new float[4], way = { 1, -1, -1, 1 }; public readonly Vector3[] q = new Vector3[N + 1]; public readonly float[] rise = new float[N + 1]; public float seed; public int drunk;
        }
        static readonly List<Link> links = new List<Link>();
        // the thread leaves the hand and is on its way to the enemy; it arrives in the moment of the first blow
        static Link Reach(string m, Hero p, Foe f, float at)
        {
            links.RemoveAll(l => l.p != Fight.P || Fight.T > l.until + 2 || Fight.T < l.born); var o = links.Find(l => l.m == m && l.f == f && l.over < 0); if (o != null) { o.until = Fight.T + .3f; return o; }
            var x = Fight.cx; float now = m == "xk0" ? .11f : .14f; var k = new Link { m = m, p = p, f = f, born = Fight.T, reach = Mathf.Max(.05f, (at - now) / .82f), until = Fight.T + .34f, end = Chest(f), seed = R(0, 30), calm = m == "xT5", r = 9.5f * p.mR }; if (x != null) { k.thirst = x.H > 0 || m == "xT5"; k.wither = x.slow > 0; k.cruel = x.D > 1.12f; }
            links.Add(k); Sfx.Play("cast", .30f, k.calm ? .75f : .95f); float last = Fight.T; Fx.Add(30, _ => { if (k.over >= 0 && Fight.T > k.over + .6f || k.p != Fight.P) return; drawnAt = last; Tie(k); last = Fight.T; }); return k;
        }
        // a blow of the beam: it hurts now, and what it took sets out for the chest
        static void Beat(string m, Hero p, Foe f, float hold)
        {
            foreach (var l in links) if (l.m == m && l.f != f && l.over < 0 && m == "xk0") l.over = Fight.T; var k = links.Find(l => l.m == m && l.f == f && l.over < 0 && l.p == p && Fight.T <= l.until + .05f && Fight.T >= l.born); if (k == null) { k = Reach(m, p, f, 0); k.tie = 1; }
            k.until = Fight.T + hold; if (!k.hit) { k.hit = true; Fx.Flash(Chest(f), .55f, Hex); if (!Plain) Fx.Shade(f.rig, Hex, .22f); Fight.Shake(.12f); } if (k.gulps.Count < 6) k.gulps.Add(Fight.T);
        }
        // how a cord goes round an arm or the book: the whole bend is moved up or down, smoothly, on the side that is nearer
        static void Clear(Link k, int i, Vector3 a, Vector3 b, float r, float on)
        {
            float best = 1e9f, u = 0; Vector3 near = Vector3.zero; int at = 0; for (int j = 1; j < N; j++) { var c = k.q[j]; if ((c - k.q[0]).sqrMagnitude > 2.6f) break; var ab = b - a; float v = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector3.Dot(c - a, ab) / ab.sqrMagnitude) : 0; var d = c - (a + ab * v); if (d.magnitude < best) { best = d.magnitude; near = d; at = j; u = d.y; } }
            float want = 0; if (at > 0 && best < r * 2.2f) { float flat = Mathf.Sqrt(near.x * near.x + near.z * near.z), need = Mathf.Sqrt(Mathf.Max(0, r * r - flat * flat)); if (need > 0) { if (u * k.way[i] < -.7f * need) k.way[i] = -k.way[i]; want = k.way[i] > 0 ? Mathf.Max(0, need - u) : Mathf.Min(0, -need - u); } }
            k.lift[i] += (want * on - k.lift[i]) * (1 - Mathf.Exp(-30 * dt)); if (Mathf.Abs(k.lift[i]) < .002f || at == 0) return; var m = k.q[at]; for (int j = 1; j < N; j++) { float w = (k.q[j] - m).magnitude / .55f; if (w < 2.4f) k.q[j] += Up(k.lift[i] * Mathf.Exp(-w * w)); }
        }
        // over the book, which lies open before the chest (PeopleBook.cs): wherever it is held just now, the cord is lifted off its pages, softly, and a little before it would touch them
        static readonly float[] need = new float[N + 1];
        static void Over(Link k, float on)
        {
            var rig = k.p.rig; var b = rig != null && rig.root ? rig.root.Find("Book") : null; if (!b || rig.man == null) return; float z = rig.man.size, wide = .20f * z + .045f, high = .15f * z + .045f, low = -.02f * z - .045f, top = .08f * z + .055f; var back = Quaternion.Inverse(b.rotation); var o = b.position; var u = back * Vector3.up; for (int j = 0; j <= N; j++) need[j] = 0;
            for (int j = 1; j <= N; j++) for (int h = 0; h < 3; h++)
            {
                var w = Vector3.Lerp(k.q[j - 1], k.q[j], (h + 1) / 3f); if ((w - o).sqrMagnitude > .36f) continue; var c = back * (w - o); if (c.y > top) continue; float x = Mathf.Clamp(c.x, -wide, wide), y = Mathf.Max(c.y, low), v = Mathf.Clamp(c.z, -high, high), off = new Vector3(c.x - x, c.y - y, c.z - v).magnitude; if (off > .12f) continue;
                float e = Mathf.Abs(u.y) > .05f ? ((u.y > 0 ? top : low) - y) / u.y : 9; if (Mathf.Abs(u.x) > .05f) e = Mathf.Min(e, ((u.x > 0 ? wide : -wide) - x) / u.x); if (Mathf.Abs(u.z) > .05f) e = Mathf.Min(e, ((u.z > 0 ? high : -high) - v) / u.z); e = Mathf.Min(.45f, e) * (1 - off / .12f); need[j] = Mathf.Max(need[j], e); if (j > 1) need[j - 1] = Mathf.Max(need[j - 1], e);
            }
            for (int j = 1; j <= N; j++) { float up = 0; for (int i = Mathf.Max(1, j - 4); i <= Mathf.Min(N, j + 4); i++) if (need[i] > 0) { float d = (k.q[i] - k.q[j]).magnitude / .30f; up = Mathf.Max(up, need[i] * Mathf.Exp(-d * d)); } k.rise[j] += (up * on - k.rise[j]) * (1 - Mathf.Exp(-34 * dt)); } for (int j = 1; j <= N; j++) k.q[j] += Up(k.rise[j]);
        }
        static void Tie(Link k)
        {
            float T = Fight.T; var p = k.p; bool alive = k.f.Hittable && !p.down; if (alive) k.end = Chest(k.f); if (k.over < 0 && (T > k.until || !alive)) { k.over = T; Sfx.Play("gulp", k.hit ? .40f : 0, k.calm ? .9f : 1.1f); }
            float gone = k.over < 0 ? 0 : (T - k.over) / .42f; if (gone >= 1.25f) return; float outk = Mathf.Clamp01((T - k.born) / k.reach); if (k.hit) outk = 1; k.tie = Mathf.MoveTowards(k.tie, k.hit || gone > 0 ? 1 : 0, dt / .27f); float tie = S(0, 1, k.tie);
            // its end at the Warlock: first the palm, then along a small bow in front of him to the chest, and there it stays
            Vector3 at, n; Breast(p, k.end, ref k.side, out at, out n); var h = Hand(p, true); var a = tie >= 1 ? at : Vector3.Lerp(h, at, tie) + n * (.20f * Bow(tie)); var d = k.end - a; float D = Mathf.Max(.2f, d.magnitude); var e = d / D; var z = k.end - e * Mathf.Min(k.f.r * .95f, D * .3f); var c1 = a + Vector3.Lerp(e, n, tie * .85f) * Mathf.Min(.62f, D * .33f); var c2 = z - e * Mathf.Min(.8f, D * .3f) + Up(.10f + .07f * Mathf.Sin(T * 2.3f + k.seed));
            k.strain = k.calm ? S(k.r * .72f, k.r, (k.f.pos - p.pos).magnitude) : 0; float sway = (k.calm ? .12f : .11f) * (1 - .7f * k.strain), run = k.calm ? 4.2f : 8.5f; var s = Vector3.Cross(e, Vector3.up).normalized;
            for (int i = 0; i <= N; i++) { float u = Mathf.Pow(i / (float)N, 1.4f), v = 1 - u; var c = a * (v * v * v) + c1 * (3 * v * v * u) + c2 * (3 * v * u * u) + z * (u * u * u); float w = Bow(u) * sway * Mathf.Min(1, D * .35f); k.q[i] = c + s * (w * Mathf.Sin(u * 7 + T * run + k.seed)) + Up(w * .7f * Mathf.Sin(u * 5 + T * run * .8f + k.seed * 2) + k.strain * .03f * Bow(u) * Mathf.Sin(T * 60 + i)); }
            Clear(k, 0, Elbow(p, false), Hand(p, false), .11f, tie); Clear(k, 1, Elbow(p, true), h, .19f, tie); var ul = Bone(p, "LeftUpperArm"); var ur = Bone(p, "RightUpperArm"); if (ul) Clear(k, 2, ul.position, Elbow(p, false), .10f, tie); if (ur) Clear(k, 3, ur.position, Elbow(p, true), .10f, tie);
            Over(k, tie);
            // from where to where it can be seen: it grows out of the hand, and at the end the last of it runs into the chest
            float head = gone > 0 ? Mathf.Max(0, 1 - S(0, 1, gone)) : outk, thick = (k.calm ? .024f : .020f) * (k.cruel ? 1.25f : 1) * (1 - .45f * k.strain); var core = Color.Lerp(k.thirst ? Color.Lerp(Hex, Blood, .5f) : Hex, Pale, k.strain * .7f); float beat = k.calm ? Mathf.Pow(Mathf.Max(0, Mathf.Sin(T * 5.2f)), 4) : 0;
            Vector3 o = k.q[0]; float wo = 0; for (int i = 0; i <= N; i++)
            {
                float u = i / (float)N; if (u > head + 1f / N) break; var c = k.q[i]; if (u > head) c = Vector3.Lerp(k.q[Mathf.Max(0, i - 1)], c, (head * N) - (i - 1)); float w = thick * (.75f + .45f * u + .25f * Mathf.Sin(u * 21 - T * run * 1.4f + k.seed)) + thick * beat * .8f; foreach (float g in k.gulps) { float x = 1 - (T - g) / .34f - u; w += thick * 1.1f * Mathf.Exp(-x * x * 90); } if (gone > 0) w *= 1 + .8f * Bow(gone);
                if (i > 0) { if (!Plain) Fx.Strip(o, c, wo * 3.4f, w * 3.4f, core, .16f, .16f); Fx.Strip(o, c, wo * 1.75f, w * 1.75f, Plum, .95f, .95f, false); Fx.Strip(o, c, wo * 1.15f, w * 1.15f, core * .92f, 1, 1, false); Fx.Needle(o + Up(wo * .35f), c + Up(w * .35f), wo * .30f, w * .30f, Pale, .8f); }
                // two thin strands wind round it and tighten where something is being swallowed
                if (!Plain && i > 0) for (int j = 0; j < 2; j++) { float g0 = (u - 1f / N) * 13 - T * run * .9f + j * Mathf.PI, g1 = u * 13 - T * run * .9f + j * Mathf.PI, r0 = (.045f + wo) * Bow(u - 1f / N + .06f), r1 = (.045f + w) * Bow(u + .06f); Fx.Strip(o + s * (Mathf.Cos(g0) * r0) + Up(Mathf.Sin(g0) * r0), c + s * (Mathf.Cos(g1) * r1) + Up(Mathf.Sin(g1) * r1), .010f, .010f, j > 0 ? core : Plum, .9f, .9f, false); } o = c; wo = w;
            }
            if (outk < 1) { Fx.Dot(o, .16f, core, 1); Fx.Dot(o, .07f, Fx.White, 1); }
            if (tie > .02f && gone < 1) { float open = tie * (1 - gone * .6f); Fx.Dot(a, .13f + .05f * open + .05f * beat, Plum, .6f * open, false); Fx.Dot(a, .10f + .06f * open + .06f * beat, core, .85f * open); for (int i = 0; i < 3; i++) { float g = T * 1.7f + i * 2.094f; var side = Vector3.Cross(n, Vector3.up).normalized; var r = side * Mathf.Cos(g) + Vector3.up * Mathf.Sin(g); Fx.Strip(a + r * .05f, a + r * (.13f + .02f * beat) + n * .02f, .020f, .003f, core, .9f * open, .1f); } }
            // what it holds on by at the other end
            if (k.hit && gone <= 0) { int hooks = k.cruel ? 5 : 3; float R0 = k.f.r * .75f + .10f; for (int i = 0; i < hooks; i++) { float g = i * 6.283f / hooks + k.seed + .25f * Mathf.Sin(T * 3 + i); var v = s * Mathf.Cos(g) + Vector3.up * Mathf.Sin(g); var m = z + v * (R0 * .62f) - e * .07f; var t = z + v * (R0 * (.95f - .12f * beat)) + e * (k.f.r * .75f); var o1 = z; for (int j = 1; j <= 4; j++) { float u = j / 4f, y = 1 - u; var c = z * (y * y) + m * (2 * y * u) + t * (u * u); Fx.Strip(o1, c, .034f * (1.1f - u), .034f * (.85f - u * .8f), Plum, .95f, .95f, false); Fx.Strip(o1, c, .016f * (1.1f - u), .016f * (.85f - u * .8f), k.cruel ? Pale : core, 1, 1, false); o1 = c; } } if (k.wither) for (int i = 0; i < 3; i++) { float g = T * .9f + i * 2.094f; Fx.Ring(k.f.pos + Up(k.f.height + .25f + i * .34f), k.f.r + .06f, k.f.r + .11f, new Color(.62f, .58f, .70f), .55f, .15f, false, g, 2.6f); } }
            // the wisps: small, with a tail and two eyes, pulled out of the enemy and swallowed by the chest
            for (int i = k.gulps.Count - 1; i >= 0; i--)
            {
                float g = (T - k.gulps[i]) / .34f; if (g >= 1) { k.gulps.RemoveAt(i); Drink(k, a, n); continue; } if (k.calm && k.gulps.Count > 1 && i % 2 == 1) continue; float u = (1 - g) * N; int j = Mathf.Clamp((int)u, 0, N - 1); var c = Vector3.Lerp(k.q[j], k.q[j + 1], u - j); var t = (k.q[Mathf.Min(N, j + 2)] - k.q[j]).normalized; float z_ = (k.thirst ? .135f : .11f) * (.5f + .5f * Mathf.Min(1, g * 5)); var col = k.thirst ? Color.Lerp(Pale, Mend, g) : Pale;
                Fx.Strip(c, c + t * (z_ * 4.2f), z_ * .75f, .01f, Color.Lerp(core, Pale, .55f), .85f, 0, false); Fx.Dot(c, z_ * 1.7f, core, .38f); Fx.Dot(c, z_ * 1.05f, Plum, .8f, false); Fx.Dot(c, z_ * .92f, col, 1, false); if (!Plain) { var v = Vector3.Cross(t, Vector3.up).normalized * (z_ * .3f); Fx.Dot(c + v - t * .02f, z_ * .20f, Plum, 1, false); Fx.Dot(c - v - t * .02f, z_ * .20f, Plum, 1, false); }
            }
            if (gone > 0) foreach (int i in new[] { 0, 1 }) if (gone < .5f) Fx.Dot(k.end + Up(.15f * i), .22f * (1 - gone * 2), core, .5f);
        }
        // it has arrived: this is the health that was already counted, now it is seen
        static void Drink(Link k, Vector3 a, Vector3 n)
        {
            k.drunk++; if (k.p.down) return; float big = k.thirst ? 1.25f : 1; Func<Vector3> on = () => k.over < 0 || Fight.T < k.over + .5f ? k.q[0] : a; Fx.Add(.30f, q => { var c = on(); float o = 1 - q; Fx.Dot(c, (.14f + .20f * q) * big, Mend, .42f * o); Fx.Dot(c, .06f * big * o, Fx.White, .7f * o); }); Fx.Bits(a + n * .04f, k.thirst ? 3 : 2, Mend, .7f, -2.2f, .7f, .022f); if (k.drunk % 3 == 1) Sfx.Play("gulp", .16f, 1.25f + .04f * Mathf.Min(6, k.drunk));
        }
        // before anything flies: dust of light is drawn into the palm
        static void Gather(Hero p, float l) { var a = new float[7]; for (int i = 0; i < a.Length; i++) a[i] = R(0, 6.28f); Fx.Add(l, k => { var h = Hand(p, true); for (int i = 0; i < a.Length; i++) { float g = a[i] + k * 3.5f, r = .50f * (1 - k) * (1 - k); var d = new Vector3(Mathf.Cos(g), Mathf.Sin(g * 1.7f + i), Mathf.Sin(g)) * r; Fx.Strip(h + d, h + d * 1.35f, .012f, .002f, Hex, k, 0); } Fx.Dot(h, .10f + .09f * k, Plum, .7f * k, false); Fx.Dot(h, .06f + .11f * k, Hex, k); }); }

        // ================ Blood mirror (glass) and Thick hide (scales) ================
        class Shell { public Hero p; public string key; public int kind, n, hits; public float born, end = -1, hp, last, spin, life; public bool full, thick, breaks, seen; public float[] flare, dent, crack; public Vector2[][] lines; }
        static Shell shell, hide;
        static Buff Of(Hero p, string key) { foreach (var b in p.buffs) if (b.key == key && b.until > Fight.T) return b; return null; }
        static Shell Raise(Hero p, string key, int kind, bool full, bool thick)
        {
            int n = kind == 0 ? Plain ? 6 : 8 : Plain ? 7 : 14; var s = new Shell { p = p, key = key, kind = kind, n = n, full = full, thick = thick, born = Fight.T, last = Fight.T, hp = p.hp, life = (kind == 0 ? 5 : 6) * p.mL, flare = new float[n], dent = new float[n], crack = new float[n], lines = new Vector2[n][] };
            for (int j = 0; j < n; j++) { var o = new Vector2(R(-.10f, .10f), R(-.35f, .35f)); var L = new Vector2[11]; L[0] = o; for (int i = 0; i < 5; i++) { float g = i * 1.257f + R(-.4f, .4f); var d = new Vector2(Mathf.Cos(g), Mathf.Sin(g) * 1.6f); L[1 + i * 2] = o + d * R(.10f, .16f) + new Vector2(R(-.04f, .04f), R(-.04f, .04f)); L[2 + i * 2] = o + d * R(.26f, .42f); } s.lines[j] = L; }
            Sfx.Play(kind == 0 ? "ice" : "metal", .35f, kind == 0 ? 1.4f : .6f); Fx.Add(60, _ => { if (s.end >= 0 && Fight.T > s.end + .5f || s.p != Fight.P) return; Shield(s); }); return s;
        }
        static void Shield(Shell s)
        {
            float T = Fight.T, d = Mathf.Clamp(T - s.last, 0, .1f), age = T - s.born; s.last = T; var p = s.p; var b = Of(p, s.key); if (b != null) s.seen = true;
            bool on = !p.down && (s.kind == 1 ? WarlockWays.HideOn : age < .1f || b != null); if (s.end < 0 && !on) { s.end = T; s.breaks = s.hits >= 3 || p.down; if (s.breaks) Burst(s); else Sfx.Play("whoosh", .25f, 1.5f); }
            float gone = s.end < 0 ? 0 : Mathf.Clamp01((T - s.end) / .45f); if (gone > 0 && s.breaks) return; float left = s.kind == 1 ? WarlockWays.HideLeft : b != null ? b.until - T : 0, worn = s.end >= 0 ? 1 : 1 - Mathf.Clamp01(left / Mathf.Max(.1f, s.life)); s.spin += d * (s.kind == 0 ? .16f : -.22f);
            // was he hit? A blow leaves him pushed away from where it came, and untouchable for a moment; the price of a spell does neither
            float lost = s.hp - p.hp; s.hp = p.hp; if (s.end < 0 && lost > .5f && p.inv > .5f) { var from = p.push.magnitude > .4f ? Yaw(-p.push) : p.a; Struck(s, from, lost); }
            var eye = Cam.Eye - p.pos; eye.y = 0; eye = eye.normalized; float show = Mathf.Min(1, age * 6) * (1 - gone); bool glass = s.kind == 0; int row = glass ? s.n : s.n > 7 ? s.n / 2 : s.n; float R0 = glass ? .92f : .60f, late = left < 1 && s.end < 0 ? .72f + .28f * Mathf.Sin(T * 22) : 1; var rim = glass ? s.full ? Color.Lerp(Blood, Fx.White, .35f) : Blood : Hex;
            for (int j = 0; j < s.n; j++)
            {
                s.flare[j] = Mathf.Max(0, s.flare[j] - d * 3.2f); s.dent[j] = Mathf.Lerp(s.dent[j], 0, 1 - Mathf.Exp(-9 * d)); int up = j / row; float g = (j % row + up * .5f) * 6.283f / row + s.spin, put = S(0, 1, (age - .018f * j) / .24f), far = R0 + (1 - put) * .9f + gone * .25f - .16f * s.dent[j]; var o = Dir(g, 1); var side = Dir(g + Mathf.PI / 2, 1); float face = Vector3.Dot(o, eye), a = show * late * put * (face > .25f ? .42f : 1);
                float w = glass ? .985f * Mathf.PI * R0 / row : .98f * Mathf.PI * R0 / row, h = glass ? .92f : .30f; var c = p.pos + Up(p.height + (glass ? 1.06f : up == 0 ? 1.28f : .84f) - (1 - put) * .6f + (glass ? gone * .5f : -gone * gone * .9f)); Func<float, float, Vector3> v = (x, y) => c + o * (far * (glass ? 1 - .20f * y * y : 1 + .12f * -y)) + side * (x * w) + Up(y * h);
                float f = s.flare[j]; var line = Color.Lerp(rim, Fx.White, f * .8f); float t = (glass ? .011f : .016f) * (s.thick ? 1.7f : 1) * (1 + f); Vector3 A, B, C, D, E, F; if (glass) { A = v(0, 1); B = v(1, .58f); C = v(1, -.58f); D = v(0, -1); E = v(-1, -.58f); F = v(-1, .58f); } else { A = v(-1, .9f); B = v(1, .9f); C = v(.95f, -.1f); D = v(0, -1); E = v(-.95f, -.1f); F = A; }
                float broad = w * Mathf.Abs(face) * (glass ? .95f : .9f); if (broad > .02f) { if (glass) { Fx.Strip(v(0, .8f), v(0, -.8f), broad, broad, Color.Lerp(rim * .8f, Fx.White, f * .5f), (.13f + .40f * f) * a, (.24f + .40f * f) * a, false); if (!Plain) { float q = Mathf.Repeat(T * .45f + j * .37f, 1.6f); if (q < 1) Fx.Strip(v(-.5f, q * 1.5f - .9f), v(.3f, q * 1.5f - .6f), broad * .10f, broad * .05f, Fx.White, .22f * a, 0); } } else Fx.Strip(v(0, .9f), v(0, -.85f), broad, broad * .35f, Color.Lerp(Plum, Hex, .20f + f * .8f), .80f * a, .80f * a, false); }
                Action<Vector3, Vector3> edge = (x, y) => { Fx.Strip(x, y, t * 1.9f, t * 1.9f, glass ? rim * .7f : Plum, .8f * a, .8f * a, false); Fx.Needle(x, y, t * .8f, t * .8f, line, .85f * a); };
                edge(A, B); edge(B, C); edge(C, D); edge(D, E); edge(E, F); if (glass) edge(F, A);
                // cracks: where it was struck at once, and everywhere as its time runs out
                if (glass) { float cr = Mathf.Max(s.crack[j], Mathf.Clamp01((worn - .5f) * 2 * (.55f + .45f * Mathf.Repeat(j * .618f, 1)))); int m = Mathf.Min(5, (int)(cr * 5.99f)); var L = s.lines[j]; for (int i = 0; i < m; i++) { var k0 = v(L[0].x / .4f, L[0].y); var k1 = v(L[1 + i * 2].x / .4f, L[1 + i * 2].y); var k2 = v(L[2 + i * 2].x / .4f, L[2 + i * 2].y); Fx.Needle(k0, k1, .008f, .007f, Pale, .9f * a); Fx.Needle(k1, k2, .007f, .002f, Pale, .8f * a); } }
            }
            if (glass) { Fx.Ring(Floor(p.pos, .06f), R0 - .05f, R0 + .02f, rim, .15f * show, .55f * show * late); Fx.Ring(Floor(p.pos, .05f), 0, R0, rim, 0, .10f * show); }
        }
        static void Struck(Shell s, float from, float lost)
        {
            s.hits++; int row = s.kind == 0 ? s.n : s.n > 7 ? s.n / 2 : s.n; for (int j = 0; j < s.n; j++) { float g = (j % row + j / row * .5f) * 6.283f / row + s.spin, d = Mathf.Abs(Mathf.DeltaAngle(g * Mathf.Rad2Deg, from * Mathf.Rad2Deg)) / 60; if (d > 1.8f) continue; float q = Mathf.Exp(-d * d * 1.6f); s.flare[j] = Mathf.Max(s.flare[j], q); s.dent[j] = Mathf.Max(s.dent[j], q); s.crack[j] = Mathf.Min(1, s.crack[j] + q * Mathf.Clamp(.35f + lost * .02f, .35f, .8f)); }
            var p = s.p; var at = p.pos + Up(p.height + 1.15f) + Dir(from, s.kind == 0 ? .92f : .62f); if (s.kind == 1) { Fx.Bits(at, 5, Hex, 2.4f); Sfx.Play("metal", .35f, .7f); var pet = WarlockWays.PetAt; if (pet != null) { var o = pet.Value; Fx.Add(.32f, k => { var c = Vector3.Lerp(at, o, Mathf.Min(1, k * 1.8f)); Fx.Strip(at, c, .012f, .05f, Hex, .2f * (1 - k), .8f * (1 - k)); Fx.Dot(c, .16f, Hex, 1 - k); }); } return; }
            Sfx.Play("ice", .5f, 1.5f); Fx.Flash(at, .36f, Blood); Foe b = null; float bd = 7; foreach (var f in Fight.Foes) if (f.Hittable) { var d = f.pos - p.pos; d.y = 0; float D = d.magnitude + Mathf.Abs(Mathf.DeltaAngle(Yaw(d) * Mathf.Rad2Deg, from * Mathf.Rad2Deg)) * .04f; if (D < bd) { bd = D; b = f; } } if (b == null) return;
            // what is thrown back, as splinters of the same pane
            var to = b; int m = s.full ? 6 : 4; var w = new Vector3[m]; for (int i = 0; i < m; i++) w[i] = new Vector3(R(-.35f, .35f), R(-.3f, .4f), R(-.35f, .35f)); Fx.Add(.22f, k => { var e = Chest(to); for (int i = 0; i < m; i++) { float u = Mathf.Clamp01(k * 1.5f - i * .08f); if (u <= 0 || u >= 1) continue; var c = Vector3.Lerp(at, e, u) + w[i] * Bow(u); var d = (e - at).normalized; Fx.Needle(c - d * .20f, c + d * .08f, .002f, .035f, i % 2 > 0 ? Pale : Blood, .95f); } });
        }
        static void Burst(Shell s)
        {
            var p = s.p; Sfx.Play("ice", .8f, .8f); Fight.Shake(.18f); var c = p.pos + Up(p.height); int m = Plain ? 14 : 30; var a = new Vector3[m]; var v = new Vector3[m]; for (int i = 0; i < m; i++) { float g = R(0, 6.28f); a[i] = c + Dir(g, .92f) + Up(R(.3f, 1.9f)); v[i] = Dir(g + R(-.4f, .4f), R(1.5f, 4)) + Up(R(.5f, 3)); } var col = s.kind == 0 ? Blood : Hex;
            Fx.Add(.55f, k => { float t = k * .55f; for (int i = 0; i < m; i++) { var q = a[i] + v[i] * t - Up(6.5f * t * t); float g = i * 1.7f + t * 14; var d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), Mathf.Sin(g * .7f)) * (.09f + .05f * (i % 3)); Fx.Strip(q - d, q + d, .055f, .004f, i % 3 == 0 ? Pale : col, .9f * (1 - k), .9f * (1 - k), i % 2 == 0); } });
        }
        // the blood that the mirror is made of
        static void Drip(Hero p, bool warm) { float s = R(0, 6); Fx.Add(.30f, k => { var o = p.pos + Up(p.height); for (int i = 0; i < 6; i++) { float g = s + i * 1.047f + k * 2.4f; var a = o + Up(1.15f) + Dir(g, .25f + .67f * k); var b = o + Dir(g - .35f, .92f * k + .1f) + Up(1.15f - 1.05f * k); Fx.Strip(a, b, .05f * (1 - k * .5f), .012f, Blood, .9f, .5f, false); } if (warm) Fx.Dot(o + Up(1.2f), .5f * k, Mend, .5f * (1 - k)); }); }

        // ================ Creeping plague ================
        class Sore { public Foe f; public float born, until, beat, seed; } static readonly List<Sore> sick = new List<Sore>();
        static void Spit(Vector3 a, Foe f) { Sfx.Play("cast", .35f, .7f); Fx.Add(.12f, k => { var b = Chest(f); var c = Vector3.Lerp(a, b, k); Fx.Strip(c, Vector3.Lerp(a, b, Mathf.Max(0, k - .35f)), .13f, .01f, Plum, .9f, 0, false); Fx.Dot(c, .20f, Hex, .9f); Fx.Dot(c + Up(.05f), .07f, Sick, 1); }); }
        static void Ill(Hero p, Foe f)
        {
            float T = Fight.T; sick.RemoveAll(q => T > q.until + 1 || !q.f.Alive || T < q.born); var o = sick.Find(q => q.f == f); if (o != null) { o.until = T + .62f; o.beat = T; return; }
            // somebody new: it came over from the nearest one who has it
            Foe s = null; float bd = 7 * p.mR; foreach (var q in sick) { float d = (q.f.pos - f.pos).magnitude; if (d < bd) { bd = d; s = q.f; } } if (s != null) { var from = s; Sfx.Play("whoosh", .25f, 1.6f, f.pos); Fx.Add(.34f, k => { var c = Vector3.Lerp(Chest(from), Chest(f), k) + Up(1.1f * Bow(k)); for (int i = 0; i < 5; i++) { float g = i * 1.3f + k * 9; Fx.Dot(c + new Vector3(Mathf.Cos(g), Mathf.Sin(g * 1.4f), Mathf.Sin(g)) * .16f, .07f, i % 2 > 0 ? Sick : Plum, .95f, false); } Fx.Dot(c, .24f, Hex, .6f); }); }
            var n = new Sore { f = f, born = T, until = T + .62f, beat = T, seed = R(0, 9) }; sick.Add(n); Fx.Add(30, _ => { if (Fight.T > n.until + .4f || !n.f.Hittable || n.f.gone) return; Fester(n); });
        }
        static void Fester(Sore q)
        {
            float T = Fight.T, age = T - q.born, a = Mathf.Clamp01((q.until + .4f - T) * 2.5f), pulse = Mathf.Clamp01(1 - (T - q.beat) * 3.4f), s = q.f.d.s, r = q.f.r * .72f + .05f, high = Mathf.Min(1, .25f + age * .35f) * 1.55f * s; var o = q.f.pos + Up(q.f.height);
            // veins that climb from the feet, further with every second
            int m = Plain ? 3 : 5; for (int i = 0; i < m; i++) { Vector3 b = Vector3.zero; for (int j = 0; j <= 6; j++) { float u = j / 6f, y = u * high * (.75f + .25f * Mathf.Repeat(i * .618f, 1)), g = q.seed + i * 6.283f / m + Mathf.Sin(u * 5 + i * 2 + q.seed) * .55f; var c = o + Dir(g, r * (1.05f - .25f * u)) + Up(y + .03f); if (j > 0) { float w = .030f * (1.15f - u) * (1 + pulse * .7f); Fx.Strip(b, c, w * 1.7f, w * 1.4f, Plum, .85f * a, .85f * a, false); Fx.Needle(b, c, w * .5f, w * .4f, Color.Lerp(Hex, Sick, u * .4f), (.45f + .55f * pulse) * a); } b = c; } }
            // boils that swell and burst with every beat, and what flies about him
            for (int i = 0; i < 3; i++) { float k = Mathf.Repeat((T - q.beat) * 2 + .001f, 1); var c = o + Dir(q.seed * 3 + i * 2.2f, r * .95f) + Up((.55f + .32f * i) * s); float z = .055f + .05f * k; Fx.Dot(c, z, Sick, .85f * a, false); Fx.Dot(c + Up(z * .25f), z * .4f, Pale, .8f * a, false); } if (!Plain) for (int i = 0; i < 6; i++) { float g = T * (2.1f + .3f * i) + i * 1.9f + q.seed; Fx.Dot(o + Dir(g, r + .22f + .10f * Mathf.Sin(g * 1.7f)) + Up((.9f + .45f * Mathf.Sin(g * .8f + i)) * s), .026f, Plum, .95f * a, false); }
            Fx.Ring(Floor(q.f.pos, .05f), 0, q.f.r + .35f + .25f * pulse, Plum, .42f * a, 0, false);
        }

        // ================ Summon fiend: a small creature with wings instead of a dot ================
        static FiendBody imp; static float impAt = -9, impYaw, impT;
        static void Imp(Hero p)
        {
            float T = Fight.T, d = Mathf.Clamp(T - impAt, 0, .1f); if (imp == null) { imp = new FiendBody(1); impYaw = p.a; impT = T; Fx.Burst(p.Chest + Up(1), 12, Hex, 3, -2); } impAt = T; var at = p.pos + new Vector3(Mathf.Cos(T * 1.6f) * 1.1f, 1.92f + Mathf.Sin(T * 3) * .12f, Mathf.Sin(T * 1.6f) * 1.1f); var f = Fight.Near(at, 14, 0, 4); float want = f != null ? Yaw(f.pos - at) : p.a; impYaw += Mathf.DeltaAngle(impYaw * Mathf.Rad2Deg, want * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-9 * d));
            float load = f != null ? Mathf.Clamp01(1 - Fight.petCool / .5f) : 0, grow = S(0, .3f, T - impT) * Mathf.Clamp01(Fight.petT * 4), flap = Mathf.Sin(T * 17); imp.Set(at, impYaw, 0, load, -6 + 8 * load, .48f * Mathf.Max(.05f, grow), d); var c = at + Up(.24f * grow); var side = Dir(impYaw + Mathf.PI / 2, 1); var back = Dir(impYaw, -.12f); foreach (int s in new[] { -1, 1 }) { var a = c + back + side * (s * .12f); var e = a + side * (s * .30f * grow) + Up((.14f + .16f * flap) * grow); var t = e + side * (s * .24f * grow) + Up((-.10f + .20f * flap) * grow) + back; Fx.Strip(a, e, .05f, .10f, Plum, .95f, .95f, false); Fx.Strip(e, t, .10f, .01f, Plum, .95f, .95f, false); Fx.Needle(a, e, .010f, .010f, Hex, .9f); Fx.Needle(e, t, .010f, .003f, Hex, .9f); }
            if (load > 0) { var h = c + Dir(impYaw, .24f); Fx.Dot(h, .05f + .13f * load, Hex, load); Fx.Dot(h, .06f * load, Fx.White, load); } if (Fight.petT < 2 && Mathf.Repeat(T * 5, 1) < .5f) Fx.Dot(c, .3f, Hex, .3f);
        }
        static void Imp_(bool stay) { if (stay || imp == null) return; imp.Destroy(); imp = null; }
        /// once a picture, from the Warlock's Keeper: a creature nobody asks for any more goes
        public static void Keep() { if (imp != null && (Fight.petT <= 0 || Fight.P == null || Fight.T < impAt || Fight.T > impAt + .3f || !New("xk2"))) { Fx.Burst(imp.Place + Up(.2f), 10, Hex, 3, -2); Imp_(false); } }

        // ================ Borrowed strength: the knots of the others lie round his arms ================
        public static void Loan(Hero p, int n, List<Foe> from)
        {
            float T = Fight.T, k = Mathf.Clamp01(n / 10f); if (n > 0) foreach (bool right in new[] { true, false }) { Vector3 a = Elbow(p, right), b = Hand(p, right), d = b - a, s = Vector3.Cross(d, Vector3.up).normalized, u = Vector3.Cross(s, d).normalized; int m = Plain ? 8 : 14; var o = Vector3.zero; for (int i = 0; i <= m; i++) { float v = i / (float)m, g = v * (5 + 9 * k) - T * 6, r = .075f + .015f * Mathf.Sin(T * 9 + v * 6); var c = a + d * v + (s * Mathf.Cos(g) + u * Mathf.Sin(g)) * r; if (i > 0) { Fx.Strip(o, c, .020f, .020f, Plum, .8f, .8f, false); Fx.Needle(o, c, .008f + .008f * k, .008f + .008f * k, Hex, .9f); } o = c; } Fx.Dot(b, .10f + .16f * k, Hex, .35f + .35f * k); }
            // a loose thread from everyone who lends, with a drop of strength running along it
            for (int i = 0; i < from.Count && i < (Plain ? 3 : 5); i++) { Vector3 a = Chest(from[i]), b = Hand(p, i % 2 == 0), o = a; float run = Mathf.Repeat(T * .9f + i * .31f, 1); for (int j = 1; j <= 8; j++) { float v = j / 8f; var c = Vector3.Lerp(a, b, v) - Up(.45f * Bow(v)); Fx.Strip(o, c, .012f, .012f, Hex, .35f, .35f); o = c; } Fx.Dot(Vector3.Lerp(a, b, run) - Up(.45f * Bow(run)), .085f, Pale, .9f); }
        }

        // ================ Maw: two jaws that shut like a trap ================
        static void Jaws(Vector3 at, float r, float l, float yaw, bool locked, Hero p)
        {
            var axis = Dir(yaw + Mathf.PI / 2, 1); var side = Dir(yaw, 1); at = Floor(at, .02f); float t0 = Fight.T; bool shut = false; Fx.Add(l + (locked ? 1.0f : .60f), _ =>
            {
                float t = Fight.T - t0, rise = S(.04f, l * .62f, t), bite = S(l - .075f, l, t), sink = S(l + (locked ? .72f : .34f), l + (locked ? 1f : .60f), t); if (!shut && t >= l) { shut = true; Sfx.Play("metal", .5f, .55f, at); } float chew = t > l && t < l + .3f ? .10f * Mathf.Abs(Mathf.Sin((t - l) * 24)) : 0, ang = Mathf.Lerp(.16f, 1.50f, bite - chew), down = (1 - rise) * .7f + sink * r * 1.1f; Fx.Ring(at + Up(.02f), 0, r * rise * (1 - sink), Plum, .85f, .45f, false);
                foreach (int s in new[] { -1, 1 })
                {
                    var H = side * (s * Mathf.Cos(ang)) + Up(Mathf.Sin(ang)); var Nn = Up(Mathf.Cos(ang)) - side * (s * Mathf.Sin(ang)); Vector3 o = Vector3.zero; int n = Plain ? 8 : 12; for (int i = 0; i <= n; i++) { float g = (i / (float)n - .5f) * Mathf.PI; var c = at + axis * (r * Mathf.Sin(g)) + H * (r * .92f * Mathf.Cos(g)) - Up(down); if (i > 0) { Fx.Strip(o, c, .13f, .13f, Plum, 1, 1, false); Fx.Strip(o, c, .045f, .045f, Hex, 1, 1, false); } o = c; if (i == 0 || i == n) continue; float h = r * (i % 2 > 0 ? .34f : .22f) * rise; Fx.Strip(c, c + Nn * h, .085f, .008f, new Color(1, .93f, .86f), 1, 1, false); }
                }
            });
        }
        // ================ Rising claws ================
        static void Claws(Vector3 at, float r, bool foul)
        {
            at = Floor(at, 0); int n = 5; float s = R(0, 6); Fx.Dust(at, 8, 4); Fx.Add(.85f, k => { float g = S(0, .13f, k), sink = S(.62f, 1, k), shut = S(.10f, .30f, k); Fx.Ring(at + Up(.05f), 0, r * .95f, Plum, .8f * (1 - sink), .15f, false); for (int i = 0; i < n; i++) { float a = s + i * 6.283f / n, h = r * (i % 2 > 0 ? 1.15f : .95f) * g; var b = at + Dir(a, r * .78f) - Up(sink * r * 1.2f); var m = b + Dir(a, r * .22f * (1 - shut)) + Up(h * .75f); var t = Vector3.Lerp(b + Up(h * 1.25f), at + Up(h * .95f - sink * r * 1.2f), .30f + .55f * shut); Vector3 o = b; float wo = r * .15f; for (int j = 1; j <= 5; j++) { float u = j / 5f, v = 1 - u; var c = b * (v * v) + m * (2 * v * u) + t * (u * u); float w = r * .15f * Mathf.Pow(1 - u, .8f) + .004f; Fx.Strip(o, c, wo, w, Plum, 1, 1, false); Fx.Strip(o, c, wo * .34f, w * .34f, foul ? Color.Lerp(Hex, Sick, u) : Hex, 1, 1, false); o = c; wo = w; } if (foul && !Plain) { float q = Mathf.Repeat(k * 5 + i * .3f, 1); Fx.Dot(o - Up(q * .7f), .045f * (1 - q), Sick, 1 - sink, false); } } });
        }
        // ================ Shadow step ================
        static void Sink(Hero p)
        {
            var o = p.pos; Func<Vector3, float, Action<float>> pool = (at, grow) => k => { float r = .95f * (grow > 0 ? S(0, .35f, k) * (1 - S(.6f, 1, k)) : 1 - k); var g = Floor(at, .05f); Fx.Ring(g, 0, r, Plum, .95f, .55f, false); Fx.Ring(g, r - .05f, r + .03f, Hex, .1f, .75f * (1 - k)); for (int i = 0; i < 5; i++) { float a = i * 1.257f + k * 3; var b = g + Dir(a, r * .8f); Fx.Strip(b, b + Up(.55f * (1 - k)) + Dir(a + 1, .18f), .07f, .005f, Plum, .85f * (1 - k), 0, false); } };
            if (!Plain) Fx.Shade(p.rig, Hex, .45f); Fx.Add(.55f, pool(o, 0)); Fight.Later(.03f, () => { var e = p.pos; Fx.Add(.7f, pool(e, 1)); var a = Floor(o, .06f); var b = Floor(e, .06f); Fx.Add(.32f, k => Fx.Flat(Vector3.Lerp(a, b, k * .8f), b, .22f * (1 - k), Plum, .1f, .85f, false)); });
        }
        static void Rake(Hero p, bool burns) { float yaw = p.a, s = R(0, 9); for (int i = -1; i <= 1; i++) { int j = i; Fx.Add(.30f, k => Fx.Arc(p.pos + Up(p.height + 1.05f + .24f * j), yaw, 2.75f - .15f * Mathf.Abs(j), 2.1f, .42f, burns ? Color.Lerp(Hex, WarlockWays.Lick, .7f) : Hex, k < .35f ? 1 : 1 - (k - .35f) / .65f, Mathf.Min(1, k * 5 + .2f), s + j, .15f)); } }
        // ================ Hex circle ================
        // where it will open is scratched into the ground first, line by line
        static void Scratch(Vector3 at, float r, float l) { var g = Floor(at, .07f); Fx.Add(l, k => { for (int i = 0; i < 7; i++) { float u = Mathf.Clamp01(k * 7.6f - i); if (u <= 0) break; Vector3 a = g + Dir(i * 2.693f, r * .92f), b = g + Dir((i + 1) * 2.693f, r * .92f); Fx.Flat(a, Vector3.Lerp(a, b, u), .035f, Hex, .9f, .9f); if (u < 1) Fx.Dot(Vector3.Lerp(a, b, u) + Up(.06f), .15f, Fx.White, .9f); } }); }
        static void Circle(Vector3 at, float r, float l, bool tar)
        {
            var g = Floor(at, .06f); float t0 = Fight.T; Fx.Add(l + .30f, _ =>
            {
                float t = Fight.T - t0, open = S(0, .22f, t), shut = S(l - .05f, l + .28f, t), q = r * open * (1 - shut), beat = 1 - Mathf.Repeat(t, .45f) / .45f, turn = t * .35f; if (q < .05f) return; Fx.Ring(g, 0, q, Plum, tar ? .80f : .55f, tar ? .55f : .20f, false); Fx.Ring(g, q - .09f, q, Hex, .5f, .95f); Fx.Ring(g, q * .80f, q * .80f + .035f, Hex, .7f, .7f); Fx.Ring(g, 0, q, Hex, .10f * beat, .16f * beat);
                for (int i = 0; i < 7; i++) Fx.Flat(g + Dir(i * 2.693f + turn, q * .80f), g + Dir((i + 1) * 2.693f + turn, q * .80f), .028f, Hex, .75f, .75f); for (int i = 0; i < 10; i++) Fx.Flat(g + Dir(i * .628f - turn, q * .84f), g + Dir(i * .628f - turn + (i % 2 > 0 ? .06f : -.06f), q * .95f), .035f, Pale, .7f, .7f);
                // it draws inwards: streaks run round and into the middle, and there something breathes
                int m = Plain ? 4 : 9; for (int i = 0; i < m; i++) { float u = Mathf.Repeat(t * .75f + i * .618f, 1), a = i * 2.4f + u * 2.6f, d = q * (1 - u); Fx.Flat(g + Dir(a, d) + Up(.01f), g + Dir(a - .22f, Mathf.Min(q, d + .35f)) + Up(.01f), .045f * (1 - u * .5f), Hex, .9f * u, 0); } Fx.Dot(at + Up(.35f + .06f * Mathf.Sin(t * 3)), .30f + .12f * beat, Plum, .8f, false); Fx.Dot(at + Up(.35f), .20f + .16f * beat, Hex, .6f);
                if (tar && !Plain) foreach (var f in Fight.Foes) if (f.Hittable && (f.pos - at).magnitude < q + f.r) for (int i = 0; i < 3; i++) { float a = i * 2.1f + f.r * 9; var b = Floor(f.pos + Dir(a, f.r + .15f), .03f); Fx.Strip(b, f.pos + Dir(a, f.r * .5f) + Up(.45f), .08f, .02f, Plum, .95f, .85f, false); }
            });
        }
        // ================ Dread howl ================
        static Vector3 Mouth(Hero p) { var h = Bone(p, "Head"); return h ? h.position + Up(.08f) + p.Fwd * .12f : p.pos + Up(p.height + 1.6f); }
        static void Breathe(Hero p, float l) { Fx.Add(l, k => { var m = Mouth(p); for (int i = 0; i < 8; i++) { float g = i * .785f, r = 1.3f * (1 - k); var c = m + Dir(p.a + g, r) + Up(.25f * Mathf.Sin(g * 3)); Fx.Strip(c, Vector3.Lerp(c, m, .3f), .004f, .022f, Hex, 0, .8f * k); } }); }
        static void Howl(Hero p, float r, float far)
        {
            Func<Vector3> m = () => Mouth(p); var o = p.pos; for (int j = 0; j < 3; j++) { float late = j * .16f, s = R(0, 9); Fx.Add(.62f + late, k => { float t = (k * (.62f + late) - late) / .62f; if (t <= 0) return; float q = .9f + far * (1 - (1 - t) * (1 - t)) * .58f * (1 - late); int n = Plain ? 18 : 30; Vector3 a = Vector3.zero; for (int i = 0; i <= n; i++) { float g = i * 6.283f / n; var c = Floor(o, 0) + Dir(g, q * (1 + .035f * Mathf.Sin(g * 9 + s + t * 20))) + Up(.95f + .30f * Mathf.Sin(g * 5 + s) * (1 - t)); if (i > 0) { Fx.Strip(a, c, .16f * (1 - t), .16f * (1 - t), Plum, .55f * (1 - t), .55f * (1 - t), false); Fx.Needle(a, c, .035f * (1 - t), .035f * (1 - t), Hex, .9f * (1 - t)); } a = c; } }); }
            // for a moment there is a face over him that has nothing but a mouth and two eyes
            Fx.Add(.75f, k => { float a = S(0, .15f, k) * (1 - S(.55f, 1, k)); var c = o + Up(p.height + 2.75f + .25f * k); var s = Dir(Cam.Yaw + Mathf.PI / 2, 1); float w = .42f, h = .30f + .42f * S(0, .35f, k); Vector3 b = Vector3.zero; Fx.Strip(c + Up(h * .85f), c - Up(h * .85f), w * .7f, w * .7f, Plum, .75f * a, .75f * a, false); for (int i = 0; i <= 14; i++) { float g = i * 6.283f / 14; var e = c + s * (w * Mathf.Cos(g)) + Up(h * Mathf.Sin(g)); if (i > 0) { Fx.Needle(b, e, .035f, .035f, Hex, a); if (i % 2 == 0) Fx.Strip(e, Vector3.Lerp(e, c, .35f), .05f, .005f, Pale, a, a, false); } b = e; } foreach (int j in new[] { -1, 1 }) Fx.Needle(c + s * (j * .18f) + Up(h + .16f), c + s * (j * .52f) + Up(h + .38f), .02f, .06f, Hex, a); });
            foreach (var f in Fight.Foes) if (f.Hittable && (f.pos - o).magnitude - f.r < far) { var u = f; Fx.Add(3, k => { if (!u.Hittable || u.slowUntil < Fight.T) return; var c = Chest(u) + Up(.95f * u.d.s); var s = Dir(Cam.Yaw + Mathf.PI / 2, 1); for (int i = -1; i <= 1; i++) { var b = c + s * (.17f * i) + Up(.02f * Mathf.Sin(Fight.T * 40 + i)); Fx.Needle(b, b + s * (.05f * i) + Up(.17f), .010f, .022f, Pale, .8f * (1 - k * .5f)); } }); }
        }
        // ================ Rift ================
        static void Rift(Vector3 o, float yaw, float l, float life, bool hungry, Hero p)
        {
            int n = Mathf.Clamp((int)(l / .5f), 8, 26); var side = Dir(yaw + Mathf.PI / 2, 1); var f = Dir(yaw, 1); var q = new Vector3[n + 1]; var w = new float[n + 1]; for (int i = 0; i <= n; i++) { q[i] = Floor(o + f * (l * i / n) + side * (i % 2 > 0 ? R(.03f, .20f) : R(-.20f, -.03f)), .07f); w[i] = i == 0 || i == n ? .02f : R(.20f, .38f); } float t0 = Fight.T;
            Fx.Add(life + .4f, _ =>
            {
                float t = Fight.T - t0, tear = t / .22f, open = S(0, .3f, t) * (1 - S(life - .1f, life + .35f, t)); var deep = new Color(.07f, .01f, .10f); Func<int, float> broad = i => Mathf.Max(.02f, (w[i] + w[i + 1]) * .5f * open * (1 + .12f * Mathf.Sin(t * 7 + i))); int upTo = Mathf.Min(n - 1, (int)(tear * n));
                for (int j = 0; j < 2; j++) for (int i = 0; i <= upTo; i++) { float a = broad(i) + (j == 0 ? .075f : 0); var c = j == 0 ? Hex : deep; var h = Up(.015f * j); var d = (q[i + 1] - q[i]).normalized * (a * .45f); Fx.Flat(q[i] + h - d, q[i + 1] + h + d, a, c, 1, 1, false); }
                for (int i = 0; i <= upTo && !Plain; i++) { float u = Mathf.Repeat(t * 1.1f + i * .618f, 1); var c = Vector3.Lerp(q[i], q[i + 1], Mathf.Repeat(i * .37f, 1)); Fx.Strip(c + Up(1.5f * u), c + Up(1.5f * u + .3f) + side * (.1f * Mathf.Sin(i + t * 3)), .035f * (1 - u), .003f, i % 3 == 0 ? Pale : Hex, .9f * (1 - u) * open, 0); }
                // arms of the dark that take hold of whoever is near
                int held = 0; foreach (var e in Fight.Foes) { if (held >= 5 || !e.Hittable) continue; var d = e.pos - o; float u = Vector3.Dot(d, f), v = Vector3.Dot(d, side); if (u < -1 || u > l + 1 || Mathf.Abs(v) > 3.2f) continue; held++; var b = q[Mathf.Clamp(Mathf.RoundToInt(u / l * n), 0, n)]; var z = e.pos + Up(.35f + e.height); for (int j = -1; j <= 1; j += 2) { var c = Vector3.Lerp(b, z, .5f) + Up(.9f) + side * (.3f * j * Mathf.Sin(t * 4)); Vector3 a = b; for (int i = 1; i <= 6; i++) { float x = i / 6f, y = 1 - x; var g = b * (y * y) + c * (2 * y * x) + z * (x * x); Fx.Strip(a, g, .09f * (1.1f - x), .09f * (.95f - x), Plum, .95f * open, .95f * open, false); a = g; } Fx.Dot(z, .16f, Hex, .5f * open); } if (hungry && !p.down) { float x = Mathf.Repeat(t * 1.6f + held * .3f, 1); var c = Vector3.Lerp(z, p.Chest, x) + Up(.8f * Bow(x)); Fx.Dot(c, .10f, Mend, .8f * open); Fx.Strip(c, Vector3.Lerp(z, p.Chest, Mathf.Max(0, x - .12f)) + Up(.8f * Bow(Mathf.Max(0, x - .12f))), .05f, .004f, Mend, .7f * open, 0); } }
            });
        }
    }
}
