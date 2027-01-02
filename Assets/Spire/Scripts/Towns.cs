// Life in the towns of Floor One: the doors of the shops and houses, the traders at their tables, people who go about their day, fires with somebody at them, and the wagons on the roads between the towns.
// Where walkers and wagons are follows from the clock of the world, so that everybody meets the same ones.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Towns
    {
        [Serializable] class ManD { public string n, skin, hair, eye, dye, hs, say, trade, job; public int who, fem, shop = -1; public float x, z, a, off, L; public float[] W; } [Serializable] class CartD { public string nm, A, B, c; public int coat, fem; public float[] P; } [Serializable] public class LotD { public int room, price, g, s; public string n, t, town; /* the floor one can use, in square metres */ public float m; } [Serializable] public class SayD { public string n, t; }
        [Serializable] class FileD { public ManD[] people; public CartD[] wagons; public LotD[] lots; public SayD[] says; }
        class Man { public ManD d; public Person who; public Vector3 p, was; public float a, said, spd; public bool here; /* the ground opens: how long he runs already, which way, and whether he is indoors */ public float ran, stuck; public Vector3 flee; public bool gone; } class Cart { public CartD d; public float[] S; public float l, lag, a, sp, turn, said; public Vector3 p; public bool there; public Transform t; public readonly Transform[] w = new Transform[4]; public Quad horse; public Person who; public ShopD shop; public int i; } class Fire { public Vector3 p; public float t; }
        static FileD F; static readonly List<Man> men = new List<Man>(); static readonly List<Cart> carts = new List<Cart>(); static readonly List<Fire> fires = new List<Fire>(); static float wait; static Mesh[] shape;
        static Hero P { get { return Game.I ? Game.I.hero : null; } }
        public static LotD[] Lots { get { Load(); return F.lots; } } public static string SayOf(string n) { Load(); var s = Array.Find(F.says, q => q.n == n); return s == null ? "" : s.t; }
        /// what somebody of the towns says, whoever it is (InspectPeople.cs)
        public static string LineOf(string n) { string s = SayOf(n); if (s != "") return s; var m = Array.Find(F.people, q => q.n == n); return m == null || m.say == null ? "" : m.say; }
        static void Load() { if (F != null) return; var t = Resources.Load<TextAsset>("SpireData/towns"); F = t ? JsonUtility.FromJson<FileD>(t.text) : new FileD { people = new ManD[0], wagons = new CartD[0], lots = new LotD[0], says = new SayD[0] }; }
        static Vector3 On(float x, float z) { var p = new Vector3(x, 0, z); if (Isle.Outside(p)) p.y = Isle.I.Floor(x, z); return p; } static double Clock { get { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0; } }
        public static void Reset() { foreach (var w in spare.Empty()) w.Destroy(); /* Juno */ men.Clear(); carts.Clear(); fires.Clear(); wait = 1; away.Clear(); streetOff = false; }
        // Otto, step 08: with the eye in a room and its door shut, nobody of the street can be seen, and Tick (below) leaves them standing. So they are put away for that time, as the quest givers are (Giver.Tick), and come back
        // just as they stood, in the same picture in which the street is drawn again. Whoever is still being dressed is not shown yet anyway and is left alone. Called by Unseen at the end of every picture
        static readonly List<GameObject> away = new List<GameObject>(); static bool streetOff;
        static void Put(Transform t) { if (t && t.gameObject.activeSelf) { t.gameObject.SetActive(false); away.Add(t.gameObject); } }
        public static void Street(bool on)
        {
            if (streetOff == !on) return; streetOff = !on;
            if (on) { foreach (var g in away) if (g) g.SetActive(true); away.Clear(); return; }
            foreach (var m in men) if (m.who != null && m.who.rig != null) Put(m.who.rig.root);
            foreach (var c in carts) { if (c.who != null && c.who.rig != null) Put(c.who.rig.root); Put(c.t); if (c.horse != null) Put(c.horse.root); }
        }

        static void Begin()
        {
            Load(); foreach (var d in F.people) if (!Fewer.Out(d.n)) men.Add(new Man { d = d, a = d.a }); Strollers.Each((k, fem, W, L, a, x, z) => { if (!Fewer.Out("Citizen " + k)) men.Add(new Man { d = new ManD { n = "Citizen " + k, say = "", trade = "", job = "", fem = fem ? 1 : 0, x = x, z = z, a = a, off = W == null ? 0 : a, L = L, W = W }, a = a }); }); /* FEWER */ for (int i = 0; i < F.wagons.Length; i++) { var d = F.wagons[i]; int n = d.P.Length / 2; var c = new Cart { d = d, i = i, S = new float[n] }; for (int k = 1; k < n; k++) c.S[k] = c.S[k - 1] + new Vector2(d.P[k * 2] - d.P[k * 2 - 2], d.P[k * 2 + 1] - d.P[k * 2 - 1]).magnitude; c.l = c.S[n - 1]; carts.Add(c); }
            Choose();
            var f = men.FindAll(m => m.d.job == "fire"); for (int i = 0; i + 1 < f.Count; i += 2) fires.Add(new Fire { p = new Vector3(f[i].d.x, 0, f[i].d.z) + new Vector3(Mathf.Sin(f[i].d.a), 0, Mathf.Cos(f[i].d.a)) * 1.735f });
        }
        static Person Make(string n, bool fem, string trade, string skin, string hair, string eye, string hs, Vector3 at, float a) { return new Person(n, fem, trade, at, a, L => { Dress(n, L, skin, hair, eye, hs); }); }
        static void Dress(string n, Look L, string skin, string hair, string eye, string hs) { Own(L, skin, hair, eye, hs); int h, c; if (Alikes.Head(n, out h, out c)) { L.hair = L.tip = new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255); L.style = c; } }
        public static int Hue(Color c) { Color32 q = c; return q.r << 16 | q.g << 8 | q.b; }
        // nobody twice in one place: whoever has a name stays as he is, the walkers and the citizens are chosen round them (Alikes.cs)
        static void Choose()
        {
            var l = new List<Alikes.Man>(); MD.Load(); if (MD.F != null && MD.F.givers != null) foreach (var g in MD.F.givers) l.Add(Giver.Seen(g));
            foreach (var m in men)
            {
                var d = m.d; string w; Look k; Person.Given(d.n, d.fem > 0, d.trade != "" ? Work(d.trade) : null, out w, out k); Own(k, d.skin, d.hair, d.eye, d.hs); var o = new Alikes.Man { n = d.n, fem = d.fem > 0, free = d.n.StartsWith("walker ") || d.n.StartsWith("Citizen "), wear = w, hair = Hue(k.hair), style = k.style, x0 = d.x, x1 = d.x, z0 = d.z, z1 = d.z };
                if (d.W != null && d.W.Length > 5) { o.x0 = o.z0 = 1e9f; o.x1 = o.z1 = -1e9f; for (int i = 0; i + 2 < d.W.Length; i += 3) { o.x0 = Mathf.Min(o.x0, d.W[i + 1]); o.x1 = Mathf.Max(o.x1, d.W[i + 1]); o.z0 = Mathf.Min(o.z0, d.W[i + 2]); o.z1 = Mathf.Max(o.z1, d.W[i + 2]); } } l.Add(o);
            }
            Alikes.Set(l);
        }
        static void Own(Look L, string skin, string hair, string eye, string hs) { if (skin == null) return; L.skin = Looks.Hex(skin); L.hair = L.tip = Looks.Hex(hair); L.eye = Looks.Hex(eye); int s = hs == "long" ? 3 : hs == "bob" ? 2 : hs == "pony" ? 5 : hs == "braid" ? 7 : hs == "knot" ? 8 : hs == "layer" || hs == "swept" ? 0 : 1; L.style = s; }
        static string Work(string shop) { switch (shop) { case "tw0": return "bakery"; case "tw1": return "tailor"; case "tw2": return "alchemist"; case "tw3": return "bakery"; case "tw4": return "smith"; case "tw5": return "tavern"; } return "general"; }

        /// where somebody stands who trades, for the map
        public static bool StandOf(int shop, out Vector2 at) { at = Vector2.zero; Load(); foreach (var d in F.people) if (d.shop == shop && d.n != "" && !d.n.StartsWith("walker")) { at = new Vector2(d.x, d.z); return true; } return false; }
        /// every step, after the wild has said what E does
        public static void Tick(float dt)
        {
            var me = P; if (me == null) return; bool on = Game.Now == Mode.City && Isle.I && me.pos.z < 175; if (!on) { Away(); if (me.pos.z >= 175 && Game.Now == Mode.City && Isle.I && !Inside.Roofed && !Inside.Auto && !Cave.On && !Steed.Riding && !me.down) LandDoors.Knock(me.pos); /* the palace */ return; } if (men.Count == 0) Begin(); if (Inside.Roofed || Cave.On) return; wait -= Loading.On ? 9 : dt; bool free = !Steed.Riding && !me.down && !Afloat.On && !Fight.Foes.Exists(f => f.Hunting);
            float best = 2.1f; int door = -1; string dn = ""; Vector3 dp = Vector3.zero; if (free && !Inside.Auto) Inside.NearDoor(me.pos, ref best, ref door, ref dn, ref dp); if (door >= 0) { int k = door; Wild.Here = new Spot { p = dp, r = 3, say = "Enter " + dn, go = () => Inside.I.EnterBy(k) }; } else if (free && !Inside.Auto) LandDoors.Knock(me.pos); /* the doors behind which nobody lives (LandDoors.cs) */
            double T = Clock; foreach (var m in men) One(m, me, T, dt, free && door < 0); foreach (var c in carts) Roll(c, me, T, dt, free && door < 0); foreach (var f in fires) Burn(f, me, dt);
        }
        /// JERRY: a fire near, and a place to sit at it where nobody sits yet
        public static bool FireNear(Vector3 p, float r, out Vector3 fire, out Vector3 seat)
        {
            fire = seat = p; foreach (var f in fires) { float x = f.p.x - p.x, z = f.p.z - p.z; if (x * x + z * z > r * r) continue; fire = f.p; float best = -1; for (int i = 0; i < 8; i++) { float g = i * Mathf.PI / 4; var q = f.p + new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)) * 1.6f; float free = 99; foreach (var m in men) if (m.d.job == "fire") { float a = m.d.x - q.x, b = m.d.z - q.z; free = Mathf.Min(free, a * a + b * b); } if (free > best) { best = free; seat = q; } } return best > .8f; } return false;
        }
        /// how many who should be near the hero are not there yet (Loading)
        public static int Left()
        {
            var me = P; if (me == null || Game.Now != Mode.City || !Isle.I || me.pos.z >= 175 || Inside.Roofed || Cave.On) return 0; int n = 0; double T = Clock;
            foreach (var m in men) { var p = new Vector3(m.d.x, 0, m.d.z); float a; if (m.d.W != null && m.d.W.Length > 5) Way(m.d, T, out p, out a); if (new Vector2(p.x - me.pos.x, p.z - me.pos.z).magnitude < 57 && (m.who == null || !m.who.rig.Dressed)) n++; }
            foreach (var c in carts) if (c.there && (c.who == null || !c.who.rig.Dressed)) n++; return n;
        }
        // Juno (Calm.cs, Spare): the last few who walked out of reach are kept hidden instead of thrown away, and shown again when they come back. Each keeps his body in memory meanwhile (some MB), so only a few
        public static int Kept = 8; static readonly Spare<Man, Person> spare = new Spare<Man, Person>(); public static int Spared { get { return spare.Count; } }
        static void Leaves(Man m) { var w = m.who; m.who = null; if (w == null) return; if (!Calm.On || Kept <= 0) { w.Destroy(); return; } if (w.rig != null && w.rig.root) w.rig.root.gameObject.SetActive(false); var gone = spare.Keep(m, w, Kept); if (gone != null) { gone.Destroy(); Calm.Gone++; } }
        static void Away() { foreach (var w in spare.Empty()) w.Destroy(); foreach (var m in men) if (m.who != null) { m.who.Destroy(); m.who = null; m.here = false; } foreach (var c in carts) Drop(c); }
        static void Aside(Hero me, Vector3 p, float r) { var v = me.pos - p; v.y = 0; float m = v.magnitude; if (m < r && m > .01f && me.height < 1.2f) me.pos += v / m * (r - m); }

        // where a walker is: he stands where two times share one place
        static bool Way(ManD d, double T, out Vector3 p, out float a) { float u = (float)((T + d.off) % d.L); var W = d.W; int n = W.Length / 3, i = 0; while (i < n - 2 && W[i * 3 + 3] <= u) i++; float t0 = W[i * 3], t1 = W[i * 3 + 3], k = Mathf.Clamp01((u - t0) / Mathf.Max(.01f, t1 - t0)); var A = new Vector2(W[i * 3 + 1], W[i * 3 + 2]); var B = new Vector2(W[i * 3 + 4], W[i * 3 + 5]); var q = Vector2.Lerp(A, B, k); bool go = (B - A).sqrMagnitude > .01f; if (!go && i > 0) A = new Vector2(W[i * 3 - 2], W[i * 3 - 1]); a = Mathf.Atan2(B.x - A.x, B.y - A.y); p = new Vector3(q.x, 0, q.y); return go; }
        // Juno: marks inside "Spire towns", so that Measure says which part of a newcomer is long: asking for his outfit's file, or making him
        static readonly Unity.Profiling.ProfilerMarker markAsk = new Unity.Profiling.ProfilerMarker("Spire towns: outfit asked for"), markMake = new Unity.Profiling.ProfilerMarker("Spire towns: person made");
        static bool Ready_(ManD d) { markAsk.Begin(); bool ok = Person.Ready(d.n, d.fem > 0, d.trade != "" ? Work(d.trade) : null); markAsk.End(); return ok; }
        // ---- everybody runs (GateNight.cs). Away from the crack, round the corners of the houses, until nobody sees them any more ----
        static readonly string[] Cries = { "RUN!", "Get indoors!", "The ground! The ground is open!", "What IS that?", "Leave the stall! Leave it!", "To the houses!", "Not that way!", "Mind the children!", "It is coming up!" }; static int cry; static float cryAt;
        static void Runs(Man m, Hero me, float dt)
        {
            var w = m.who; if (w == null) return; if (m.gone) { if (w.rig.root && w.rig.root.gameObject.activeSelf) w.rig.root.gameObject.SetActive(false); return; }
            var c = GateNight.Center; if (m.ran == 0) { float far = (m.p - c).magnitude; m.ran = -.15f - UnityEngine.Random.value * .9f - far * .012f; m.flee = m.p - c; m.flee.y = 0; if (m.flee.sqrMagnitude < 1) m.flee = Vector3.forward; m.flee = Quaternion.Euler(0, UnityEngine.Random.Range(-35f, 35f), 0) * m.flee.normalized; m.stuck = 0; }
            if (m.ran < 0) { m.ran += dt; if (m.ran >= 0) { m.ran = .001f; if (Time.time > cryAt) { cryAt = Time.time + .55f; Pops.Say(m.p + Vector3.up * 2.2f, Cries[cry++ % Cries.Length], Pops.Bad); } } w.p = m.p; w.sp = 0; w.Face(c, dt, 7); w.Tick(dt); return; }
            m.ran += dt; float v = 5.1f + Mathf.Repeat(m.d.x * 3.7f + m.d.z, 1.5f); var np = m.p + m.flee * v * dt; var off = np - me.pos; off.y = 0; if (off.sqrMagnitude < .8f) np += (off.sqrMagnitude > .001f ? off.normalized : Vector3.right) * v * dt; Game.I.Keep(ref np); float went = new Vector2(np.x - m.p.x, np.z - m.p.z).magnitude;
            // a wall: along it, on the side that leads away, and round the next corner
            if (went < v * dt * .55f) { m.stuck += dt; if (m.stuck > .05f) { m.stuck = 0; float side = Mathf.Repeat(m.d.x * 7.3f, 2) < 1 ? 1 : -1; m.flee = Quaternion.Euler(0, side * UnityEngine.Random.Range(28f, 62f), 0) * m.flee; } } else { m.stuck = 0; var away = m.p - c; away.y = 0; m.flee = Vector3.Slerp(m.flee, away.normalized, dt * .35f).normalized; }
            m.p = np; m.spd = v; w.p = np; w.sp = Mathf.Lerp(w.sp, v, 1 - Mathf.Exp(-9 * dt)); float yaw = Mathf.Atan2(m.flee.x, m.flee.z); w.a += Mathf.DeltaAngle(w.a * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-9 * dt)); w.Tick(dt);
            if (m.ran > 3) { var s = Cam.C.WorldToViewportPoint(np + Vector3.up); bool seen = s.z > 0 && s.x > -.05f && s.x < 1.05f; if (!seen || m.ran > 11 || (np - c).sqrMagnitude > 50 * 50) m.gone = true; }
        }
        /// it is over: they come out again (the picture is dark just then)
        public static void Calmed() { foreach (var m in men) { if (m.ran == 0) continue; m.ran = 0; m.gone = false; m.spd = 0; if (m.who != null) { m.who.sp = 0; Leaves(m); } } }
        /// does this body belong to somebody of the town, who runs by himself?
        public static bool Mine(Transform t) { foreach (var m in men) if (m.who != null && m.who.rig != null && m.who.rig.root && t.IsChildOf(m.who.rig.root)) return true; return false; }
        /// how many run, and how many are out of sight already (for the test)
        public static int There { get { int c = 0; foreach (var m in men) if (m.who != null) c++; return c; } }
        public static string Fled() { int a = 0, b = 0, c = 0; foreach (var m in men) { if (m.who == null) continue; c++; if (m.gone) b++; else if (m.ran > 0) a++; } return c + " people, " + a + " run, " + b + " out of sight"; }
        static void One(Man m, Hero me, double T, float dt, bool free)
        {
            if (GateNight.Panic) { Runs(m, me, dt); return; } var d = m.d; bool walks = d.W != null && d.W.Length > 5, go = false; float a = m.a; var p = new Vector3(d.x, 0, d.z); if (walks) go = Way(d, T, out p, out a); float D = new Vector2(p.x - me.pos.x, p.z - me.pos.z).magnitude; if (D > 70) { if (m.who != null) Leaves(m); /* Juno: was Destroy */ m.here = false; return; } p = On(p.x, p.z);
            if (m.who == null && D <= 58) { var back = spare.Take(m); if (back != null) { m.who = back; m.p = p; Calm.Back++; } } // Juno: he was kept: he is shown again as he was (Person.Tick shows him)
            if (m.who == null) { if (D > 58 || wait > 0 || !Ready_(d) || D > 8 && !Calm.Newcomer() /* Juno: one newcomer a picture, none after a long one; whoever is close comes at once */) return; wait = .3f; markMake.Begin(); m.who = Make(d.n, d.fem > 0, d.trade != "" ? Work(d.trade) : null, d.skin, d.hair, d.eye, d.hs, p, a); markMake.End(); m.p = p; }
            var w = m.who; bool close = D < 5; m.said -= dt;
            if (d.job != "") { w.p = p; w.a = m.a; if (d.job == "fire") { w.Pose(Folk.Sit(.40f, Time.time, d.x), dt); Aside(me, p, .55f); } else w.Pose(d.job == "sweep" ? Sweep(Time.time + d.x, w.a) : Hang(Time.time + d.x), dt); if (close && m.said <= 0 && D < 2.4f) { m.said = 25; } return; }
            if (walks)
            {
                // round the hero, not through him; after that back onto the way
                var to = p; var v = to - me.pos; v.y = 0; if (v.magnitude < .75f) to = me.pos + (v.sqrMagnitude > .001f ? v.normalized : Vector3.right) * .75f; var q = Vector3.Lerp(m.p, to, 1 - Mathf.Exp(-6 * dt)); if ((to - m.p).magnitude > 6) q = to; float s = dt > 0 ? new Vector2(q.x - m.p.x, q.z - m.p.z).magnitude / dt : 0; m.p = On(q.x, q.z); m.spd = Mathf.Lerp(m.spd, go ? s : 0, 1 - Mathf.Exp(-6 * dt)); w.p = m.p; w.sp = m.spd; w.a += Mathf.DeltaAngle(w.a * Mathf.Rad2Deg, a * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-6 * dt)); w.Tick(dt); return;
            }
            w.p = p; if (close && d.L >= 0) w.Face(me.pos, dt); else w.a += Mathf.DeltaAngle(w.a * Mathf.Rad2Deg, m.a * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-2 * dt)); w.Tick(dt, close || d.L < 0 && Mathf.Sin(Time.time * .35f + d.x + (d.fem > 0 ? 3.1f : 0)) > .1f); Aside(me, p, .6f); if (D < 4 && m.said <= 0 && d.say != "") { m.said = 40; Pops.Say(p + Vector3.up * 2.15f, d.say, Pops.Good); }
            if (D < 3.4f && free && d.shop >= 0 && d.shop < MD.F.shops.Length) { var s = MD.F.shops[d.shop]; Wild.Here = new Spot { p = p, r = 4, say = "Trade with " + d.n, go = () => Menus.At(s) }; }
        }
        static float[] Sweep(float T, float a) { float s = Mathf.Sin(T * 2.1f), e = Mathf.Sin(T * 2.1f - .6f); var p = (float[])Person.Rest.Clone(); p[0] = -.03f; p[1] = .06f; p[2] = .10f * s; p[4] = .16f; p[5] = .22f * s; p[7] = .26f; p[8] = -.12f * s; p[10] = -.52f + .05f * e; p[11] = .30f + .35f * e; p[12] = -.10f; p[13] = -.78f; p[14] = -.98f; p[15] = -.52f + .22f * e; p[16] = .12f; p[17] = -.55f; p[18] = -.12f; p[21] = .2f; p[22] = .10f; p[25] = .12f; return p; }
        static float[] Hang(float T) { float u = Mathf.Repeat(T * .16f, 1), down = Mathf.Clamp01(Mathf.Sin(u * Mathf.PI * 2) * 2 - .8f), s = Mathf.Sin(T * 1.7f); var p = (float[])Person.Rest.Clone(); p[4] = .04f + .75f * down; p[1] = .25f * down; p[0] = -.10f * down; p[7] = -.28f + .5f * down; p[10] = Mathf.Lerp(-2.45f + .10f * s, -.95f, down); p[13] = Mathf.Lerp(-.45f - .15f * s, -.2f, down); p[14] = Mathf.Lerp(-2.40f - .10f * s, -.9f, down); p[17] = Mathf.Lerp(-.5f + .15f * s, -.2f, down); p[12] = -.12f; p[16] = .12f; p[18] = -.35f * down; p[21] = .5f * down; p[22] = -.30f * down; p[25] = .5f * down; return p; }

        // the flames of the fire between the logs
        static void Burn(Fire f, Hero me, float dt)
        {
            float D = new Vector2(f.p.x - me.pos.x, f.p.z - me.pos.z).magnitude; if (D > 80) return; if (f.p.y == 0) f.p = On(f.p.x, f.p.z);
            Aside(me, f.p, .75f); f.t -= dt; if (f.t > 0 || D > 60) return; f.t = .05f; { /* Otto 4/09: in a block of its own, so that the box for the flame's numbers is only made when a flame is */ float u = UnityEngine.Random.Range(-.16f, .16f), v = UnityEngine.Random.Range(-.16f, .16f), k0 = 1 - (Mathf.Abs(u) + Mathf.Abs(v)) * 1.6f, h = UnityEngine.Random.Range(.45f, .8f) * k0; var p = f.p + new Vector3(u, .16f, v); var hot = new Color(1, .78f, .34f); var red = new Color(1, .40f, .12f); Fx.Add(.45f, k => { var q = p + new Vector3(.05f * k, h * k, 0); Fx.Dot(q, .19f * k0 * (1.15f - k), Color.Lerp(hot, red, k), .85f * Mathf.Sin(Mathf.Min(1, k * 1.25f + .1f) * Mathf.PI) + .05f); }); if (UnityEngine.Random.value < .08f) Fx.Burst(p + Vector3.up * .4f, 1, hot, .8f, -.6f, 1.2f, .025f); }
        }

        // ---- the wagons ----
        const float Pace = 2, Stand = 48;
        static Vector2 At(Cart c, float s) { var S = c.S; s = Mathf.Clamp(s, 0, c.l); int a = 0, b = S.Length - 1; while (b - a > 1) { int m = (a + b) >> 1; if (S[m] <= s) a = m; else b = m; } float t = (s - S[a]) / Mathf.Max(.01f, S[b] - S[a]); return Vector2.Lerp(new Vector2(c.d.P[a * 2], c.d.P[a * 2 + 1]), new Vector2(c.d.P[b * 2], c.d.P[b * 2 + 1]), t); }
        static void Drop(Cart c) { if (c.t) UnityEngine.Object.Destroy(c.t.gameObject); c.t = null; if (c.horse != null) c.horse.Destroy(); c.horse = null; if (c.who != null) c.who.Destroy(); c.who = null; }
        static void Roll(Cart c, Hero me, double T, float dt, bool free)
        {
            // it waits a while for whoever trades, and makes up for it afterwards
            var side = new Vector3(Mathf.Cos(c.a), 0, -Mathf.Sin(c.a)); var f = new Vector3(Mathf.Sin(c.a), 0, Mathf.Cos(c.a)); var man = c.p + f * 2.6f - side * 1.5f; bool near = c.there && new Vector2(man.x - me.pos.x, man.z - me.pos.z).magnitude < 3.4f && c.lag < 25; c.lag = near ? c.lag + dt : Mathf.Max(0, c.lag - dt * .35f);
            float R = c.l - 24, L = R / Pace + Stand; double u = (T - c.lag + c.i * 211) % (2 * L); bool back = u >= L; float v = (float)(back ? u - L : u), k = Mathf.Clamp01((v - Stand) / (L - Stand)), s = 12 + (back ? 1 - k : k) * R, w = back ? -1 : 1; bool go = v > Stand; var q = At(c, s); if (new Vector2(q.x - me.pos.x, q.y - me.pos.z).magnitude > 95) { c.there = false; if (c.t) Drop(c); return; }
            var A = At(c, s + w * 1.3f); var B = At(c, s - w * 1.3f); float want = Mathf.Atan2(A.x - B.x, A.y - B.y); if (!c.there || new Vector2(q.x - c.p.x, q.y - c.p.z).magnitude > 30) { c.a = want; c.p = new Vector3(q.x, 0, q.y); c.there = true; } c.a += Mathf.Clamp(Mathf.DeltaAngle(c.a * Mathf.Rad2Deg, want * Mathf.Rad2Deg) * Mathf.Deg2Rad, -1, 1) * (1 - Mathf.Exp(-(go ? 3 : .8f) * dt)); float e = 1 - Mathf.Exp(-6 * dt); var was = c.p; c.p.x = Mathf.Lerp(c.p.x, q.x + side.x * 1.0f, e); c.p.z = Mathf.Lerp(c.p.z, q.y + side.z * 1.0f, e); float sp = dt > 0 ? new Vector2(c.p.x - was.x, c.p.z - was.z).magnitude / dt : 0; c.sp = Mathf.Lerp(c.sp, near || !go ? 0 : Mathf.Min(sp, 2.3f), 1 - Mathf.Exp(-4 * dt)); c.turn += c.sp * dt / .54f;
            if (!c.t)
            {
                if (wait > 0 || !Quad.There("h0")) return; wait = .3f; if (shape == null) { var t = Resources.Load<TextAsset>("SpireData/wagons"); if (!t) return; int o = 4; shape = new Mesh[BitConverter.ToInt32(t.bytes, 0)]; var d = t.bytes; for (int i = 0; i < shape.Length; i++) shape[i] = Geo.Read(d, ref o, "Wagon " + i); } c.t = Geo.Put(shape[c.i], null, Vector3.zero, false).transform; c.t.name = "Wagon"; for (int i = 0; i < 4; i++) c.w[i] = Geo.Put(shape[6], c.t, new Vector3(i % 2 == 0 ? -.98f : .98f, .55f, i < 2 ? -.95f : .95f), false).transform; c.horse = new Quad(HorseLook.Body(c.d.coat), null, HorseLook.Gaits(c.d.coat)); c.horse.Tack(false, Color.white, Color.white);
            }
            if (c.who == null) { if (wait > 0 || !Calm.Newcomer() /* Juno */) return; wait = .3f; c.who = Make(c.d.nm, c.d.fem > 0, "general", null, null, null, null, On(man.x, man.z), c.a); var from_ = c.d.A; /* Otto 4/09: the formula below held on to the wagon itself, which made an object for every wagon in every picture */ c.shop = Array.Find(MD.F.shops, z => z.town == 3 && z.n == Near(from_)); }
            f = new Vector3(Mathf.Sin(c.a), 0, Mathf.Cos(c.a)); side = new Vector3(f.z, 0, -f.x); float y0 = Isle.I.Floor(c.p.x - f.x * 1.2f, c.p.z - f.z * 1.2f), y1 = Isle.I.Floor(c.p.x + f.x * 1.2f, c.p.z + f.z * 1.2f); c.t.SetPositionAndRotation(new Vector3(c.p.x, (y0 + y1) / 2, c.p.z), Quaternion.Euler(-Mathf.Atan2(y1 - y0, 2.4f) * Mathf.Rad2Deg, c.a * Mathf.Rad2Deg, .5f * Mathf.Sin(c.turn * 1.7f))); foreach (var o in c.w) o.localRotation = Quaternion.Euler(c.turn * Mathf.Rad2Deg, 0, 0);
            var h = c.p + f * 3.35f; h.y = Isle.I.Floor(h.x, h.z); c.horse.Tick(h, c.a, c.sp > .15f ? c.sp : 0, dt); man = c.p + f * 2.6f - side * 1.5f; c.who.p = On(man.x, man.z); c.who.sp = c.sp; float D = new Vector2(man.x - me.pos.x, man.z - me.pos.z).magnitude; if (near && c.sp < .3f) c.who.Face(me.pos, dt); else c.who.a += Mathf.DeltaAngle(c.who.a * Mathf.Rad2Deg, c.a * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-5 * dt)); c.who.Tick(dt, near); c.said -= dt;
            if (!Steed.Riding) { Aside(me, c.p - f * .7f, 1.3f); Aside(me, c.p + f * .7f, 1.3f); Aside(me, c.p + f * 2.9f, .85f); Aside(me, c.p + f * 3.9f, .85f); Aside(me, c.who.p, .55f); } if (D < 4 && c.said <= 0) { c.said = 60; Pops.Say(c.who.p + Vector3.up * 2.15f, "From " + Nice(c.d.A) + " to " + Nice(c.d.B) + " and back. The horse knows the way, I only talk.", Pops.Good); }
            if (D < 3.4f && free && c.shop != null) { var z = new ShopD { n = c.d.nm, k = "general", t = "", keeper = c.d.nm, town = 3, s = c.shop.s, buys = c.shop.buys, gear = new string[0], lamps = new int[0] }; Wild.Here = new Spot { p = c.who.p, r = 4, say = "Trade with " + c.d.nm, go = () => Menus.At(z) }; }
        }
        static string Nice(string t) { return t == "ThreeWays" ? "The Three Ways" : t; } static string Near(string t) { switch (t) { case "Barleymoor": return "Miller Hanne"; case "Highcroft": return "Weaver Olaf"; case "Mossgate": return "Forester Vigga"; case "Amberstead": return "Orchard Keeper Milo"; case "Slatewick": return "Stonecutter Berit"; } return "Innkeeper Rolf"; }
        // for the photo script
        public static Vector3 CartAt(int i) { return i < carts.Count ? carts[i].p : Vector3.zero; } public static Vector2 RoadOf(int i) { if (men.Count == 0) Begin(); var c = carts[i]; float R = c.l - 24, L = R / Pace + Stand; double u = (Clock + c.i * 211) % (2 * L); bool back = u >= L; float v = (float)(back ? u - L : u), k = Mathf.Clamp01((v - Stand) / (L - Stand)); return At(c, 12 + (back ? 1 - k : k) * R); } public static int Awake { get { int n = 0; foreach (var m in men) if (m.who != null) n++; return n; } }
    }
}
