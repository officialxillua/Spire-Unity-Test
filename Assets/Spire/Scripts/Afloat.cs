// In and on the water of Floor One's great lake, the Broadmere: swimming, and the boats that lie off Pikeholt. Walk in until it is deep and one swims; E takes a boat, climbs onto the planks or steps out again.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Afloat
    {
        const float Rest = -1.6f, Deep = 1.30f, Deck = -.58f, Mast = .55f, Boom = 1.30f, Stern = 1.5f;
        // where one walks over the water: x0, z0, x1, z1, half the width
        static readonly float[] J = { 246, -1322, 252, -1271, 1.7f, 262.5f, -1272.2f, 238.5f, -1269.8f, 2.1f, 250.4f, -1285, 266, -1287, 1.1f, 248.2f, -1298, 232.5f, -1295, 1.1f, 281, -1327, 285, -1291, 1.5f, 285, -1292, 272.5f, -1293.5f, 1.3f };
        // how far from the nearest planks (under nought: on them), and the middle of them
        public static float Plank(float x, float z, out Vector3 mid, out float half)
        {
            mid = Vector3.zero; half = 1; if (x < 215 || x > 305 || z < -1336 || z > -1256) return 99; float best = 99; for (int i = 0; i < J.Length; i += 5) { float dx = J[i + 2] - J[i], dz = J[i + 3] - J[i + 1], t = Mathf.Clamp01(((x - J[i]) * dx + (z - J[i + 1]) * dz) / (dx * dx + dz * dz)), X = J[i] + dx * t, Z = J[i + 1] + dz * t, d = Mathf.Sqrt((x - X) * (x - X) + (z - Z) * (z - Z)) - J[i + 4]; if (d < best) { best = d; mid = new Vector3(X, Deck, Z); half = J[i + 4]; } } return best;
        }
        public static bool OnPlanks(float x, float z) { Vector3 m; float h; return Plank(x, z, out m, out h) <= 0; }
        static Hero P { get { return Game.I ? Game.I.hero : null; } }
        static bool Place { get { return Game.Now == Mode.City && Isle.I && !Cave.On && !Inside.On; } }
        /// how high the water stands there now, with its waves; only over the lake
        public static float Level(float x, float z) { return Isle.Lake ? Isle.Lake.HeightAt(x, z) : Rest; }
        public static bool Over(float x, float z) { return x > 172 && x < 656 && z < -1149 && z > -1368 && Isle.Ground(x, z) < Rest; }
        /// may this one go out of his depth here? Only the hero himself, and not on horseback
        public static bool May(Vector3 p) { var me = P; if (me == null || !Place || Steed.Riding) return false; float x = p.x - me.pos.x, z = p.z - me.pos.z; return x * x + z * z < 2.6f && Over(p.x, p.z); }
        /// swimming, or under way in a boat
        public static bool In { get; private set; } public static bool Aboard { get { return mine != null && mine.on; } } public static bool On { get { return In || Aboard; } }
        public static float Lift { get; private set; }
        static float S(float a, float b, float x) { return Rig.Smooth(a, b, x); }
        static Vector3 Dir(float a) { return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); }
        static readonly Color Spray = new Color(.86f, .97f, 1);

        // ---- the marks a body leaves on the water: rings that widen and go ----
        struct Wave { public Vector3 p; public float t, l, r, a; } static readonly List<Wave> rings = new List<Wave>();
        static void Mark(Vector3 p, float r, float l = 1.6f, float a = .5f) { if (rings.Count < 70) rings.Add(new Wave { p = p, l = l, r = r, a = a }); }
        static void Splash(Vector3 p, float k) { p.y = Level(p.x, p.z); Fx.Burst(p, (int)(18 * k), Spray, 3.4f * k, 9, .6f, .05f, false); for (int i = 0; i < 3; i++) Mark(p, .9f + i * .55f * k, 1.1f + i * .3f, .6f); Sfx.Play("splash", Mathf.Clamp(.55f * k, .2f, 1), UnityEngine.Random.Range(.92f, 1.08f), p); }

        // ---- swimming ----
        static float go, stroke, bank, stopT, wet, pace; static bool crawl;
        static readonly int SwimAt = Shader.PropertyToID("_SpireSwim");
        static bool Swims(Hero me, float dt, Vector3 d, bool sprint, out float[] pose, out float rate)
        {
            pose = null; rate = 15; bool was = In; Shader.SetGlobalVector(SwimAt, Vector4.zero); float bed = Isle.Ground(me.pos.x, me.pos.z), top = Level(me.pos.x, me.pos.z); bool deep = Place && !Steed.Riding && Over(me.pos.x, me.pos.z) && bed < Rest - Deep - (was ? -.05f : .06f) && (was || !OnPlanks(me.pos.x, me.pos.z)) && me.height < .12f; In = deep; if (!deep) { if (was) { Mark(me.pos + Vector3.up * .1f, 1); Fx.Burst(me.pos + Vector3.up * .5f, 8, Spray, 1.6f, 7, .5f, .04f, false); } return false; }
            if (!was) { go = 0; stroke = 0; Splash(me.pos, me.vy < -3 || me.pos.y > top - .9f ? 1.5f : .7f); me.drawn = false; Fight.Lock = null; Folk.Sitting = null; Acts.Stop(); }
            float want = d.magnitude; crawl = sprint && want > .3f; float v = want > .1f ? crawl ? 4.3f : 2.5f : 0, turn = 0; if (want > .1f) { float e = Mathf.DeltaAngle(me.a * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad; turn = Mathf.Clamp(e * 3.4f, -2.9f, 2.9f); me.a += turn * dt; v *= Mathf.Lerp(1, .35f, Mathf.InverseLerp(.7f, 2.4f, Mathf.Abs(e))); }
            float T = Fight.T; go = Mathf.MoveTowards(go, want > .1f ? 1 : 0, dt * 2.6f); bank = Mathf.Lerp(bank, turn * .16f, 1 - Mathf.Exp(-5 * dt)); float was1 = stroke; stroke += dt * (go > .05f ? crawl ? 1.05f : .78f : .62f); float u = stroke - Mathf.Floor(stroke); bool beat = Mathf.Floor(stroke) != Mathf.Floor(was1);
            // the push of a stroke is felt, then one glides
            float push = go > .3f && !crawl ? .72f + .62f * S(.52f, .72f, u) * (1 - S(.72f, 1, u)) + .25f * S(.02f, .3f, u) * (1 - S(.3f, .5f, u)) : 1; pace = Mathf.Lerp(pace, v * push, 1 - Mathf.Exp(-(v > pace ? 3.2f : 1.7f) * dt)); me.pos += Dir(me.a) * pace * dt; me.velocity = Dir(me.a) * pace; me.speed = pace; me.height = 0; me.vy = 0; Game.I.Keep(ref me.pos); top = Level(me.pos.x, me.pos.z); me.pos.y = Mathf.Max(top - Deep, Isle.Ground(me.pos.x, me.pos.z));
            // upright and treading water
            var q = new float[29]; float k = stroke * Mathf.PI * 2, s = Mathf.Sin(k), c = Mathf.Cos(k); q[1] = .10f; q[4] = .06f; q[7] = -.14f + .03f * s; q[8] = .22f * Mathf.Sin(T * .5f); q[10] = -.78f - .10f * c; q[12] = -.72f - .34f * s; q[13] = -.62f - .16f * c; q[14] = -.78f - .10f * c; q[16] = .72f + .34f * s; q[17] = -.62f - .16f * c; q[18] = -.72f + .34f * s; q[20] = -.30f; q[21] = 1.05f + .42f * c; q[22] = -.72f - .34f * s; q[24] = .30f; q[25] = 1.05f - .42f * c; q[26] = 1.45f; float hip = -.64f + .035f * s;
            // stretched out: the breast stroke, or the crawl for who is in a hurry
            var w = new float[29]; float low;
            if (!crawl)
            {
                float pull = S(.02f, .34f, u) * (1 - S(.36f, .52f, u)), tuck = S(.28f, .46f, u) * (1 - S(.52f, .74f, u)), knees = S(.26f, .50f, u) * (1 - S(.54f, .68f, u)), kick = S(.52f, .64f, u) * (1 - S(.68f, .84f, u)); w[1] = 1.34f - .20f * tuck; w[3] = bank * .5f; w[4] = -.10f - .16f * tuck; w[7] = -.86f - .14f * tuck; w[8] = bank * 1.2f; for (int i = 0; i < 2; i++) { int a = i == 0 ? 10 : 14, l = i == 0 ? 18 : 22; float z = i == 0 ? -1 : 1; w[a] = Mathf.Lerp(Mathf.Lerp(-2.86f, -2.35f, pull), -1.55f, tuck); w[a + 2] = z * (.05f + 1.12f * pull * (1 - tuck) + .16f * tuck); w[a + 3] = -.06f - .35f * pull - 1.75f * tuck; w[l] = .10f - .78f * knees + .04f * kick; w[l + 2] = z * (.04f + .50f * knees + .46f * kick); w[l + 3] = .10f + 1.62f * knees; } low = -.21f + .07f * tuck;
            }
            else
            {
                float r = Mathf.Sin(k) * .42f; w[1] = 1.40f; w[3] = bank * .4f; w[2] = 0; w[4] = -.08f; w[5] = r * .8f; w[7] = -.72f; w[8] = -r * .7f + bank; for (int i = 0; i < 2; i++) { int a = i == 0 ? 10 : 14, l = i == 0 ? 18 : 22; float z = i == 0 ? -1 : 1, h = Mathf.Repeat(u + i * .5f, 1), down = S(.04f, .54f, h), back = S(.54f, .98f, h), over = Mathf.Sin(Mathf.PI * Mathf.Clamp01((h - .54f) / .44f)); w[a] = Mathf.Lerp(-2.9f, .12f, down) + (-2.9f - .12f) * back; w[a + 2] = z * (.05f + 1.25f * over); w[a + 3] = -.10f - .75f * Mathf.Sin(Mathf.PI * down) - 1.05f * over; float f = Mathf.Sin(k * 3 + i * Mathf.PI); w[l] = .04f + .20f * f; w[l + 3] = .16f - .14f * f; w[l + 2] = z * .04f; } low = -.17f;
            }
            w[26] = 1.45f; float g = S(0, 1, go); pose = Rig.Mix(q, w, g); float leg = Mathf.Max((.45f * Mathf.Cos(pose[18]) + .45f * Mathf.Cos(pose[18] + pose[21])) * Mathf.Cos(pose[20]), (.45f * Mathf.Cos(pose[22]) + .45f * Mathf.Cos(pose[22] + pose[25])) * Mathf.Cos(pose[24])); pose[0] = Mathf.Lerp(hip, low, g) + Deep - (leg + .05f); rate = crawl ? 24 : 17; Seat = me.pos - Vector3.up * (me.pos.y - (top - Deep));
            Shader.SetGlobalVector(SwimAt, new Vector4(me.pos.x, top, me.pos.z, 1.75f));
            // rings, and drops where a hand goes in
            wet -= dt; if (wet <= 0) { wet = go > .3f ? .30f : 1.05f; Mark(me.pos + Dir(me.a) * (go > .3f ? .55f : 0), go > .3f ? 1.5f : 1.1f, 1.7f, go > .3f ? .5f : .3f); } if (go > .4f && (beat || crawl && Mathf.Floor(stroke * 2) != Mathf.Floor(was1 * 2))) { var at = me.pos + Dir(me.a) * .8f + new Vector3(Mathf.Cos(me.a), 0, -Mathf.Sin(me.a)) * (crawl ? (u < .5f ? .3f : -.3f) : 0); at.y = top; Fx.Burst(at, crawl ? 9 : 4, Spray, crawl ? 2 : 1.1f, 8, .45f, .035f, false); Sfx.Play("swim", crawl ? .5f : .34f, UnityEngine.Random.Range(.88f, 1.12f), at); }
            swum += pace * dt; if (swum > 10) { swum -= 10; Quests.Do("swim", "lake", 10); } return true;
        }
        static Vector3 Seat; static float swum;

        // ---- the boats ----
        class Boat { public Transform t; public Transform sail; public readonly Transform[] oar = new Transform[2]; public Vector3 p; public float a, v, om, ef, y, ro, pi, b, side = 1, ph, go, dr, time, wake, bump; public int c; public bool on; public int by; /* NET-BOAT: the number of the other player who is in it */ public float reach; public readonly float[] f = { -1.32f, -1.32f }, th = { -.03f, -.03f }; }
        static readonly List<Boat> fleet = new List<Boat>(); static Boat mine; static Mesh[] parts; static readonly Material[] mask = new Material[1];
        static readonly float[] Where = { 255.6f, -1302, -.12f, 0, 243.2f, -1285, -3.2f, 3, 279.4f, -1308, -.06f, 1, 288.4f, -1298, -3.0f, 4, 300, -1261, -1.1f, 2, 330, -1293, -2.2f, 5 };
        static readonly float[] Big = { -2.62f, .56f, -2.1f, .80f, -1.2f, .96f, -.2f, 1.00f, .8f, .90f, 1.7f, .64f, 2.4f, .31f, 2.78f, .05f }, Small = { -2.12f, .45f, -1.6f, .64f, -.6f, .74f, .4f, .73f, 1.2f, .56f, 1.8f, .29f, 2.1f, .05f };
        static bool Row(Boat o) { return o.c > 2; }
        // over the inside of a hull lies a skin nobody sees, so that the lake is not drawn there
        static Mesh Lid(float[] s, float y) { int n = s.Length / 2; var V = new Vector3[n * 2]; var I = new int[(n - 1) * 6]; for (int i = 0; i < n; i++) { V[i * 2] = new Vector3(-s[i * 2 + 1], y, s[i * 2]); V[i * 2 + 1] = new Vector3(s[i * 2 + 1], y, s[i * 2]); } for (int i = 0; i < n - 1; i++) { int a = i * 2, o = i * 6; I[o] = a; I[o + 1] = a + 2; I[o + 2] = a + 1; I[o + 3] = a + 1; I[o + 4] = a + 2; I[o + 5] = a + 3; } var m = new Mesh { name = "Lid", vertices = V, triangles = I }; m.RecalculateNormals(); m.RecalculateBounds(); return m; }
        static Mesh[] lids;
        // wood and sailcloth are said outright (uv.z = 20 + the kind); from the colour alone a red hull would be taken for bricks. The pattern then also stays on the boat while it moves
        static Mesh Made(Mesh m, int part) { var V = m.vertices; var C = m.colors32; var U = new List<Vector4>(V.Length); for (int i = 0; i < V.Length; i++) { bool brown = C[i].r > C[i].g * 1.2f && C[i].g > C[i].b && C[i].r < 182; U.Add(new Vector4(0, 0, part < 6 && V[i].y > 1.04f && !brown ? 20 : 26, 0)); } m.SetUVs(0, U); return m; }
        static bool Make()
        {
            if (fleet.Count > 0) return true; if (parts == null) { var t = Resources.Load<TextAsset>("SpireData/boats"); if (!t) return false; var d = t.bytes; int o = 4; parts = new Mesh[BitConverter.ToInt32(d, 0)]; for (int i = 0; i < parts.Length; i++) parts[i] = Made(Geo.Read(d, ref o, "Boat " + i), i); lids = new[] { Lid(Big, .50f), Lid(Small, .44f) }; var s = Resources.Load<Shader>("SpireShaders/SpireLid"); if (s) mask[0] = new Material(s) { renderQueue = 2960 }; }
            for (int i = 0; i < Where.Length; i += 4)
            {
                var b = new Boat { p = new Vector3(Where[i], 0, Where[i + 1]), a = Where[i + 2], c = (int)Where[i + 3], y = Rest }; b.t = Geo.Put(parts[b.c * 2], null, Vector3.zero, false).transform; b.t.name = "Boat"; if (mask[0]) { var l = new GameObject("Lid"); l.transform.SetParent(b.t, false); l.AddComponent<MeshFilter>().sharedMesh = lids[Row(b) ? 1 : 0]; var r = l.AddComponent<MeshRenderer>(); r.sharedMaterial = mask[0]; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                if (Row(b)) for (int k = 0; k < 2; k++) b.oar[k] = Geo.Put(parts[b.c * 2 + 1], b.t, Vector3.zero, false).transform; else b.sail = Geo.Put(parts[b.c * 2 + 1], b.t, new Vector3(0, 0, Mast), false).transform; fleet.Add(b);
            }
            return true;
        }
        // is there room for a boat? 0 yes, 1 ground, 2 planks
        static int Room(float x, float z, float a) { float s = Mathf.Sin(a), c = Mathf.Cos(a); for (int i = 0; i < 5; i++) { float u = i == 2 ? .8f : i == 3 ? -.8f : 0, v = i == 0 ? 2.5f : i == 1 ? -2.2f : i < 4 ? .6f : 0, X = x + u * c + v * s, Z = z - u * s + v * c; if (Isle.Ground(X, Z) > Rest - .5f) return 1; Vector3 m; float h; if (Plank(X, Z, out m, out h) < .35f) return 2; } return 0; }
        static void Take(Boat o) { var me = P; if (me == null || me.down || Steed.Riding || o.by != 0 /* NET-BOAT */) return; Acts.Stop(); Folk.Sitting = null; Fight.Lock = null; In = false; mine = o; o.on = true; o.time = 0; o.v = 0; me.drawn = false; me.velocity = Vector3.zero; Sfx.Play("splash", .3f, .8f); Quests.Do("boat", Row(o) ? "row" : "sail"); if (!told) { told = true; Hud.Note(Row(o) ? "Row with the walking keys. E steps out" : "Steer the sail with the walking keys. E steps out", 3.2f); } } static bool told;
        /// off the boat, to the nearest planks or shallows, or into the water
        public static void Out()
        {
            var o = mine; var me = P; mine = null; if (o == null) return; o.on = false; o.v = 0; o.go = 0; if (me == null) return; float bd = 9; var best = o.p + new Vector3(Mathf.Cos(o.a), 0, -Mathf.Sin(o.a)) * 1.7f; for (int i = 0; i < 48; i++) { float a = o.a + Mathf.PI / 2 + i * .785f, r = 1.7f + i / 8 * .8f; var q = o.p + Dir(a) * r; float w = (OnPlanks(q.x, q.z) ? 0 : Isle.Ground(q.x, q.z) > Rest - .9f ? 1 : 5) + r * .2f; if (w < bd) { bd = w; best = q; } } Vector3 m; float h; if (Plank(best.x, best.z, out m, out h) <= 0) { var v = best - m; v.y = 0; best = m + Vector3.ClampMagnitude(v, Mathf.Max(.2f, h - .4f)); } In = false; me.pos = best; me.a = o.a; Game.I.Keep(ref me.pos); me.rig.Still();
        }
        static void Sail(Boat o, Vector3 d, float dt)
        {
            o.time += dt; float l = d.magnitude, v = 0; bool row = Row(o); bool aground = Room(o.p.x, o.p.z, o.a) == 1; if (l > .1f) { float e = Mathf.DeltaAngle(o.a * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad, mt = Mathf.Lerp(1.5f, 1.05f, Mathf.Min(1, o.v / 9)); o.om = Mathf.Lerp(o.om, Mathf.Clamp(e * 2.2f, -mt, mt), 1 - Mathf.Exp(-3 * dt)); o.ef = l; v = (row ? 4.7f * (.80f + .42f * o.dr) : 9 * Mathf.Lerp(.86f, 1.12f, Mathf.InverseLerp(.5f, 2.2f, Weather.Wind))) * l * (Mathf.Abs(e) > 1.9f ? .25f : Mathf.Lerp(1, .5f, Mathf.Abs(e) / 1.9f)); } else { o.ef = 0; o.om = Mathf.Lerp(o.om, 0, 1 - Mathf.Exp(-2.5f * dt)); }
            o.a += o.om * dt; o.v += Mathf.Clamp(v - o.v, -4.5f * dt, 3.6f * dt); float X = o.p.x + Mathf.Sin(o.a) * o.v * dt, Z = o.p.z + Mathf.Cos(o.a) * o.v * dt; int r = Room(X, Z, o.a); if (r == 0 || aground && Isle.Ground(X, Z) < Isle.Ground(o.p.x, o.p.z)) { o.p.x = X; o.p.z = Z; }
            else { float s = o.v; if (Room(X, o.p.z, o.a) == 0) o.p.x = X; else if (Room(o.p.x, Z, o.a) == 0) o.p.z = Z; else { var g = new Vector2(Isle.Ground(o.p.x + 3, o.p.z) - Isle.Ground(o.p.x - 3, o.p.z), Isle.Ground(o.p.x, o.p.z + 3) - Isle.Ground(o.p.x, o.p.z - 3)); if (r == 2) { Vector3 m; float h; Plank(o.p.x, o.p.z, out m, out h); g = new Vector2(m.x - o.p.x, m.z - o.p.z); } if (g.sqrMagnitude > 1e-6f) g.Normalize(); o.p.x -= g.x * dt * .9f; o.p.z -= g.y * dt * .9f; } o.v *= Mathf.Exp(-3.5f * dt); if (s > 3.5f && o.bump < Time.time) { o.bump = Time.time + 1.4f; o.v *= .3f; Fight.Shake(.25f); Sfx.Play("block", .5f, .55f, o.p); } }
            if (o.v > 1 && (o.wake -= dt) < 0) { o.wake = .16f; var back = o.p - Dir(o.a) * 2.3f; Mark(back, .9f + o.v * .12f, 1.8f, Mathf.Min(.6f, .15f + o.v * .06f)); if (o.v > 4) foreach (int s in new[] { -1, 1 }) { var q = o.p + Dir(o.a) * 1.9f + new Vector3(Mathf.Cos(o.a), 0, -Mathf.Sin(o.a)) * s * .6f; q.y = o.y + .1f; Fx.Burst(q, 2, Spray, 1.4f, 6, .5f, .045f, false); } } way += o.v * dt; if (way > 20) { way -= 20; Quests.Do("sail", "lake", 20); }
        }
        static float way;
        // the hull on the waves, the sail in the wind, the oars in the hands
        static void Float(Boat o, float dt)
        {
            float s = Mathf.Sin(o.a), c = Mathf.Cos(o.a), T = Time.time; bool near = Cam.Eye.x == 0 || (Cam.Eye - o.p).sqrMagnitude < 90000; float f = near ? Level(o.p.x + s * 1.8f, o.p.z + c * 1.8f) : Rest, b = near ? Level(o.p.x - s * 1.8f, o.p.z - c * 1.8f) : Rest, r = near ? Level(o.p.x + c * .8f, o.p.z - s * .8f) : Rest, l = near ? Level(o.p.x - c * .8f, o.p.z + s * .8f) : Rest, y = (f + b + r + l) / 4, e = 1 - Mathf.Exp(-7 * dt);
            o.y = Mathf.Lerp(o.y, y + .06f, e); o.pi = Mathf.Lerp(o.pi, -Mathf.Atan2(f - b, 3.6f) * .8f - .008f * o.v, e); o.ro = Mathf.Lerp(o.ro, Mathf.Atan2(r - l, 1.6f) * .45f - o.om * .10f * Mathf.Min(1, o.v / 4) + .015f * Mathf.Sin(T * 1.3f), e); o.p.y = o.y; o.t.SetPositionAndRotation(o.p, Quaternion.Euler(o.pi * Mathf.Rad2Deg, o.a * Mathf.Rad2Deg, o.ro * Mathf.Rad2Deg));
            if (!Row(o)) { float side = Mathf.Sin(Mathf.Atan2(.6f, 1) - o.a) > 0 ? 1 : -1; o.side = Mathf.Lerp(o.side, side, 1 - Mathf.Exp(-1.2f * dt)); float tb = o.on ? Mathf.Clamp(o.side * .16f - o.om * .40f + .02f * Mathf.Sin(T * 1.9f), -.46f, .46f) : o.side * .10f + .05f * Mathf.Sin(T * .9f + o.c); o.b = Mathf.Lerp(o.b, tb, 1 - Mathf.Exp(-4.5f * dt)); o.sail.localRotation = Quaternion.Euler(0, -o.b * Mathf.Rad2Deg, 0); return; }
            float go = o.on ? Mathf.Max(o.ef, Mathf.Abs(o.om) * .5f) : 0; o.go = Mathf.Lerp(o.go, go > .08f ? 1 : 0, 1 - Mathf.Exp(-4 * dt)); if (o.on) o.ph = Mathf.Repeat(o.ph + dt * (.50f + .16f * Mathf.Min(1, go)) * o.go, 1); float D = .42f; bool pull = o.ph < D; float x = pull ? S(0, D, o.ph) : 1 - S(D + .04f, .97f, o.ph); o.reach = Mathf.Lerp(.62f, -.46f, x); float lift = pull ? .47f * Mathf.Min(1, .45f + Mathf.Sin(Mathf.PI * o.ph / D) * .8f) : .04f + .10f * Mathf.Sin(Mathf.PI * (o.ph - D) / (1 - D)); o.dr = o.go * (pull ? Mathf.Sin(Mathf.PI * Mathf.Min(1, o.ph / D)) : 0);
            // at rest the blades trail over the water; without anybody they lie along the hull
            for (int k = 0; k < 2; k++) { int g = k == 0 ? 1 : -1; float str = Mathf.Clamp(1 - g * o.om * .75f, .15f, 1.25f), wf = o.on ? Mathf.Lerp(-.10f, o.reach * str, o.go) : -1.32f, wt = o.on ? Mathf.Lerp(.12f, lift, o.go) : -.03f; float q = 1 - Mathf.Exp(-(o.on ? 14 : 4) * dt); o.f[k] = Mathf.Lerp(o.f[k], wf, q); o.th[k] = Mathf.Lerp(o.th[k], wt, q); var A = Along(g, o.f[k], o.th[k]); var up = (Vector3.up - A * A.y).normalized; o.oar[k].localPosition = new Vector3(g * .80f, .64f, -.12f); o.oar[k].localRotation = Quaternion.LookRotation(Vector3.Cross(-A, up), up); if (o.on && pull && o.go > .5f && o.ph - dt * .7f < 0) { var at = o.t.TransformPoint(new Vector3(g * .80f, .64f, -.12f) + A * 1.8f); at.y = o.y; Mark(at, .8f, 1.3f, .5f); if (k == 0) Sfx.Play("swim", .4f, .8f, at); } }
        }
        static Vector3 Along(int g, float f, float th) { return new Vector3(g * Mathf.Cos(f) * Mathf.Cos(th), -Mathf.Sin(th), Mathf.Sin(f) * Mathf.Cos(th)); }
        static bool Crew(Hero me, Vector3 d, float dt, out float[] pose, out float rate)
        {
            pose = null; rate = 22; var o = mine; if (o == null || !o.on) return false; if (!Place || Steed.Riding || me.down) { Out(); return false; } Sail(o, d, dt); Float(o, dt); me.velocity = Dir(o.a) * o.v; me.speed = 0; me.height = 0; me.vy = 0; var p = new float[29]; p[26] = 1.45f; float T = Time.time;
            if (Row(o))
            {
                float f = Mathf.Lerp(-.1f, o.reach, o.go), ln = .12f + .46f * f / .62f; p[1] = .10f + ln * .35f; p[4] = .04f + ln * .75f; p[7] = -.10f - ln * .55f; p[8] = .18f * Mathf.Sin(T * .4f) * (1 - o.go); p[10] = p[14] = -1; p[12] = -.2f; p[13] = p[17] = -.6f; p[16] = .2f; p[18] = p[22] = -1.36f - .10f * ln; p[20] = -.13f; p[24] = .13f; p[21] = p[25] = .74f - .22f * ln; var seat = o.t.TransformPoint(new Vector3(0, .47f, .30f)); me.a = o.a + Mathf.PI; float leg = (.45f * Mathf.Cos(p[18]) + .45f * Mathf.Cos(p[18] + p[21])) * Mathf.Cos(p[20]); me.pos = new Vector3(o.p.x, o.y, o.p.z); Seat = new Vector3(seat.x, o.y, seat.z); p[0] = seat.y - o.y - (leg + .05f); hands[0] = o.t.TransformPoint(new Vector3(-.80f, .64f, -.12f) - Along(-1, o.f[1], o.th[1]) * .66f); hands[1] = o.t.TransformPoint(new Vector3(.80f, .64f, -.12f) - Along(1, o.f[0], o.th[0]) * .66f); wide = .9f; rate = 26;
            }
            else
            {
                float b = o.b, lean = Mathf.Clamp(-o.om * .10f, -.16f, .16f); p[1] = .10f; p[3] = lean; p[4] = .12f; p[5] = b * .25f; p[6] = lean * .6f; p[7] = -.10f; p[8] = -b * .4f; p[10] = p[14] = -1; p[12] = -.2f; p[13] = p[17] = -.7f; p[16] = .2f; p[18] = -.16f; p[20] = -.20f; p[21] = .26f; p[22] = .02f; p[24] = .20f; p[25] = .20f; p[0] = -.03f; var stand = o.t.TransformPoint(new Vector3(Mathf.Clamp(Mathf.Sin(b) * 1.5f, -.5f, .5f), .23f, -Stern - .30f)); me.a = o.a + Mathf.Clamp(-b * .5f, -.2f, .2f); me.pos = new Vector3(o.p.x, o.y, o.p.z); Seat = stand; for (int i = 0; i < 2; i++) { float r = i == 0 ? 1.74f : 1.98f; hands[i] = o.t.TransformPoint(new Vector3(Mathf.Sin(b) * r, Boom - .03f, Mast - Mathf.Cos(b) * r)); } wide = .7f; rate = 16;
            }
            pose = p; return true;
        }
        static readonly Vector3[] hands = new Vector3[2]; static float wide;

        // ---- every step of the hero, before he moves himself; true while the water has him ----
        public static bool Step(Hero me, Vector3 d, bool sprint, float dt)
        {
            float[] p; float r; if (Crew(me, d, dt, out p, out r)) { Down(me); me.rig.Set(Seat, me.a, p, r, dt); var o = mine; if (o != null) for (int i = 0; i < 2; i++) me.rig.Reach(i, hands[i], new Vector3((i == 0 ? 1 : -1) * wide, -.75f, -.35f)); me.rig.After(dt); return true; }
            if (Swims(me, dt, d, sprint, out p, out r)) { Down(me); me.rig.Set(Seat, me.a, p, r, dt); me.rig.After(dt); return true; } return false;
        }
        static void Down(Hero me) { me.rig.Armed(false); me.rig.Air = false; me.rig.Busy = true; }

        /// every frame, after the things that offer E
        public static void Tick(float dt)
        {
            var me = P; Lift = Mathf.Lerp(Lift, Aboard ? Row(mine) ? .35f : 1 : 0, 1 - Mathf.Exp(-3 * dt)); bool there = Place && me != null && me.pos.z < -900; if (!there) { if (mine != null) Out(); In = false; foreach (var b in fleet) if (b.t && b.t.gameObject.activeSelf) b.t.gameObject.SetActive(false); rings.Clear(); return; }
            if (!Make()) return; foreach (var b in fleet) { if (!b.t.gameObject.activeSelf) b.t.gameObject.SetActive(true); if (!b.on) { b.v = 0; b.om = Mathf.Lerp(b.om, 0, 1 - Mathf.Exp(-2 * dt)); Float(b, dt); } }
            for (int i = rings.Count - 1; i >= 0; i--) { var w = rings[i]; w.t += dt; if (w.t > w.l) { rings.RemoveAt(i); continue; } rings[i] = w; float k = w.t / w.l, r = w.r * (.25f + .75f * Mathf.Sqrt(k)); var q = w.p; q.y = Level(q.x, q.z) + .05f; Fx.Ring(q, r * .86f, r, Spray, 0, w.a * (1 - k) * (1 - k), false); }
            if (me.down || Hud.Open || Steed.Riding) return; string say = null; Action act = null; var at = me.pos;
            if (Aboard) { if (mine.time > .6f) { say = "Step out"; act = Out; } }
            else
            {
                float bd = 3.7f; foreach (var b in fleet) { var o = b; if (o.by != 0) continue; /* NET-BOAT: somebody else is in it */ float e = new Vector2(o.p.x - me.pos.x, o.p.z - me.pos.z).magnitude; if (e < bd) { bd = e; at = o.p; say = Row(o) ? "Take the rowing boat" : "Take the sailing boat"; act = () => Take(o); } } Vector3 m; float h; if (say == null && In && Plank(me.pos.x, me.pos.z, out m, out h) < 1.1f) { say = "Climb up"; act = () => { var v = me.pos - m; v.y = 0; In = false; me.pos = m + Vector3.ClampMagnitude(v, Mathf.Max(.2f, h - .5f)); Game.I.Keep(ref me.pos); me.rig.Still(); Fx.Burst(me.pos + Vector3.up * .6f, 10, Spray, 1.6f, 7, .5f, .04f, false); Sfx.Play("splash", .3f, 1.2f); }; }
            }
            if (say != null) Wild.Here = new Spot { p = at, r = 30, say = say, go = act };
        }
        // ---- NET-BOAT: for those who play with him (BoatSeen.cs). Mine: which boat he is in, -1 none. Told: how boat i lies. Lead: another player's boat is
        // laid where he has it and floats as if crewed; Leave: he is out, it lies where it is; Lie: it was left there. NetSeat: where the figure sits or swims
        public static int Mine { get { return mine != null && mine.on ? fleet.IndexOf(mine) : -1; } } public static Vector3 NetSeat { get { return Seat; } }
        public static bool Told(int i, out Vector3 p, out float a, out float v, out float om) { p = Vector3.zero; a = v = om = 0; if (i < 0 || i >= fleet.Count) return false; var b = fleet[i]; p = b.p; a = b.a; v = b.v; om = b.om; return true; }
        public static bool Lead(int i, int by, Vector3 p, float a, float v, float om, float dt, out Vector3 seat)
        {
            seat = p; if (i < 0 || i >= fleet.Count) return false; var b = fleet[i]; if (b == mine || !b.t || !b.t.gameObject.activeSelf || b.by != 0 && b.by != by) return false; b.by = by; b.on = true; b.p.x = p.x; b.p.z = p.z; b.a = a; b.v = v; b.om = om; b.ef = v > .4f ? 1 : 0; b.time += dt; Float(b, dt);
            if (b.v > 1 && (b.wake -= dt) < 0) { b.wake = .16f; Mark(b.p - Dir(b.a) * 2.3f, .9f + b.v * .12f, 1.8f, Mathf.Min(.6f, .15f + b.v * .06f)); }
            seat = Row(b) ? b.t.TransformPoint(new Vector3(0, .47f, .30f)) : b.t.TransformPoint(new Vector3(Mathf.Clamp(Mathf.Sin(b.b) * 1.5f, -.5f, .5f), .23f, -Stern - .30f)); return true;
        }
        public static void Leave(int i, int by) { if (i < 0 || i >= fleet.Count) return; var b = fleet[i]; if (b.by != by) return; b.by = 0; if (b != mine) { b.on = false; b.v = 0; b.go = 0; } }
        public static void Lie(int i, Vector3 p, float a) { if (i < 0 || i >= fleet.Count) return; var b = fleet[i]; if (b == mine || b.by != 0 || Room(p.x, p.z, a) != 0) return; b.p.x = p.x; b.p.z = p.z; b.a = a; b.v = 0; }
        public static void Reset() { mine = null; In = false; fleet.Clear(); rings.Clear(); Lift = 0; told = false; }
        // for the photo script
        public static string Bench(int k) { if (!Make()) return "no boats"; Take(fleet[k]); return mine != null ? "aboard " + mine.c : "no"; } public static float Speed { get { return Aboard ? mine.v : pace; } } public static Vector3 Hand(int i) { return hands[i]; }
    }
}
