// What each cave and dungeon has of its own: who lives there, the riddle, the water, the wind, and the three at the end. Places are written as (x, z) of the browser game.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Cave
    {
        static float water, clock, rope, blow, windA, show, wrong, hold; static bool dr, bk, ok, li, hi, cl, rg, tl, hs; static int seq, tries, bossPart; static Den boss; static List<Den>[] calls; static readonly float[] lit = new float[3]; static readonly int[] vane = new int[3]; static readonly float[] turn = new float[3]; static readonly int[] order = { 1, 0, 2, 1 }; static float windT, windWas, gust;
        static readonly List<GameObject> props = new List<GameObject>();

        // ---- who lives there ----
        static WildK KindOf(string id) { if (id[0] == 'K') return Array.Find(Stiff.Kinds, k => k.id == id); return Wild.Kind(id); }
        static readonly string[] Folk_ = {
            "K_CRP,K_CRP -4 -3.5;K_CRP 5.6 8.5;K_CRP -14 9.6", "K_CRT,K_CRT -3 7;K_CRT 6 11;K_CRT,K_CRP -1 14", "K_BDG 3.4 1.8;K_BDG -3.6 6.4;K_BDG -11.6 12.6;K_BDG 10.6 10.8", "K_GLX -5.4 6.4;K_GLX 5.6 5.4;K_GLX -1 12.4", "Goblin spearman,Red goblin 1.4 -5;Red goblin,Goblin bruiser -2.6 9.4;Red goblin 4.4 7",
            "K_PBR 1.6 9.4;K_WFX,K_WFX -5.6 4;K_WFX -15 15", "K_CAP 3.4 3.6;K_CAP -5 9.4;K_CAP 4.4 9.8;K_CAP -.6 12.6;K_CAP 17.6 20.4", "K_KNU 2 50;*K_RTL,K_RTL -7 43;*K_RTL,K_RTL 11 44;K_RTL,K_RTL 3 -14;K_RTL,K_RTL -4 13;K_RTL -17 22", "K_TOL 0 35;K_CRB -3 -25;K_CRB 4.6 -22.6;K_CRB,K_CRB -30 -20;K_CRB,K_CRB 31 -20;K_CRB 12.6 3.6", "K_WAT 0 49;K_GRD -6.4 1.8;K_GRD 6.4 1.8;K_GRD,K_GRD -1 18;K_GRD 14.4 15.8" };
        static List<Den> Live()
        {
            var L = new List<Den>(); var I = System.Globalization.CultureInfo.InvariantCulture; foreach (var g in Folk_[S.i].Split(';')) { bool hid = g[0] == '*'; var s = g.TrimStart('*'); int b = s.LastIndexOf(' '), a = s.LastIndexOf(' ', b - 1); float x = float.Parse(s.Substring(a + 1, b - a - 1), I), z = float.Parse(s.Substring(b + 1), I); var ks = s.Substring(0, a).Split(','); for (int j = 0; j < ks.Length; j++) { float w = j / (float)ks.Length * Mathf.PI * 2 + x, r = ks.Length > 1 ? 1.9f : 0; var k = KindOf(ks[j]); if (k == null) continue; L.Add(new Den { k = k, c = World(x + Mathf.Sin(w) * r, z + Mathf.Cos(w) * r), hidden = hid, back = hid ? 1e9f : 0 }); } } return L;
        }
        static Animal Boss { get { return boss == null ? null : boss.f as Animal; } } static bool Beaten { get { return boss != null && (boss.f != null && !boss.f.Alive || boss.f == null && boss.back > Time.time); } }
        static bool Ready() { return S.k == "well" && dr && water < .2f; }
        static void U(float x, float z, float r, Func<string> t, Action f) { uses.Add(new Use { x = x, z = z, r = r, t = t, f = f }); }
        static void Bong(float v) { Sfx.Play("bell", v, 1); Fight.Shake(.15f); }
        static GameObject Water(float x, float z, float rx, float rz, bool round = true) { var g = new GameObject("Water"); g.transform.SetParent(room.transform, false); g.transform.localPosition = new Vector3(-x, 0, z); var m = new Mesh(); int n = 40; if (round) { var V = new Vector3[n + 1]; var I = new int[n * 3]; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; V[i + 1] = new Vector3(Mathf.Sin(a) * rx, 0, Mathf.Cos(a) * rz); I[i * 3] = 0; I[i * 3 + 1] = i + 1; I[i * 3 + 2] = (i + 1) % n + 1; } m.vertices = V; m.triangles = I; } else { m.vertices = new[] { new Vector3(-rx, 0, -rz), new Vector3(-rx, 0, rz), new Vector3(rx, 0, rz), new Vector3(rx, 0, -rz) }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; } m.RecalculateNormals(); made.Add(m); g.AddComponent<MeshFilter>().sharedMesh = m; var q = g.AddComponent<MeshRenderer>(); q.sharedMaterial = Mats.Get("SpirePool"); q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; props.Add(g); return g; }
        static void Level(GameObject g, float y) { var p = g.transform.localPosition; p.y = y; g.transform.localPosition = p; }
        static Transform Thing(Mesh m, Vector3 at) { var g = Geo.Put(m, room.transform, Vector3.zero); g.transform.position = at; props.Add(g); return g.transform; }

        /// everything as it was when nobody had been here
        static void Trick()
        {
            props.Clear(); uses.Clear(); water = 1; clock = 0; rope = blow = show = wrong = hold = gust = windT = windWas = 0; dr = bk = ok = li = cl = rg = false; hi = true; seq = tries = bossPart = 0; boss = null; wellOb = -1; for (int i = 0; i < 3; i++) lit[i] = 0; foreach (var G in S.doors) { G.on = false; G.o = 0; }
            var D = S; switch (D.k)
            {
                case "well": Water(0, 3, 6.9f, 6.9f); { var o = new float[D.ob.Length + 5]; D.ob.CopyTo(o, 0); wellOb = D.ob.Length / 5; o[o.Length - 5] = 0; o[o.Length - 4] = 3; o[o.Length - 3] = 4.6f; D.ob = o; } U(7.4f, 3.4f, 2, () => dr ? null : "Pull the chain", () => { dr = true; Sfx.Play("boom", .4f, .7f); Hud.Note("Somewhere below, a plug gives up", 2); }); U(-15.6f, 11.6f, 1.8f, () => bk ? null : "Look at the buckets", () => { bk = true; Bag.Tell("Eleven buckets. This is where they go"); Bag.Marks(9); Quests.Do("look", "well"); }); break;
                case "fall": Water(12.9f, 11, 2.8f, 4.4f); U(13.4f, 11.2f, 2.6f, () => li ? null : "Look out through the water", () => { li = true; Hud.Note("Sky, all the way down", 2.2f); }); break;
                case "sett": U(1.9f, 3.2f, 1.7f, () => li ? null : "Taste the tea", () => { li = true; P.HealQuiet(30); Sfx.Play("gulp", .6f); Hud.Note("Nettle. Somebody has better manners than you", 2.4f); Quests.Do("tea", "sett"); }); break;
                case "crack": for (int i = 0; i < 3; i++) { int n = (int)D.st[i * 3 + 2]; U(-D.st[i * 3], D.st[i * 3 + 1] - .2f, 2.1f, () => ok ? null : "Touch the stone", () => Stone(n)); } break;
                case "cellar": U(6.9f, 12.6f, 1.9f, () => ok ? null : "Pull the one bottle without dust", () => { ok = true; D.doors[0].on = true; Hud.Note("The shelf was a door all along", 2); }); break;
                case "ice": Water(3.4f, 7.2f, 4.7f, 4.7f); U(-3.4f, 12.4f, 2.1f, () => li ? null : "Light the brazier", () => { li = true; clock = 0; Sfx.Play("fire", .6f); Hud.Note("The roots have never liked smoke", 2); }); break;
                case "caps": U(-2.6f, 5.6f, 1.8f, () => li ? null : "Read the little sign", () => { li = true; Hud.Note("\"The ones that glow are not mushrooms\"", 3); }); break;
                case "oak": show = 4; for (int i = 0; i < 3; i++) { int n = (int)D.st[i * 3 + 2], k = i; float x = -D.st[i * 3], z = D.st[i * 3 + 1]; U(x * .86f, -10 + (z + 10) * .82f, 2.2f, () => ok || wrong > 0 ? null : "Tap the comb", () => Comb(n)); } break;
                case "bell":
                    Water(-17.8f, -22, 4.6f, 2.7f, false); Water(18, -22, 4.7f, 2.7f, false); Water(0, 31, 12.4f, 11.8f); raft = Thing(Raft(), World(18, -22)); clap = Thing(Clapper(), World(-34.6f, -22, 1.15f)); bell = Thing(Bell_(.36f), World(-1.6f, 6, 1.7f)); for (int i = 0; i < 2; i++) { float e = i == 0 ? -1 : 1; ropes[i] = Thing(Rope(), World(e * 9, 31 + e * 3)); U(e * 8, 31 + e * 3, 2, () => Boss != null && Boss.Alive && rope <= 0 ? "Pull the bell rope" : null, Ring); }
                    U(-4.4f, -15.4f, 2, () => hi ? "Pull the rope: low water" : null, () => Tide(false)); U(4.4f, -15.4f, 2, () => hi ? null : "Pull the rope: high water", () => Tide(true)); U(-34.6f, -22, 2.1f, () => cl ? null : "Take the clapper", () => { cl = true; Hud.Note("A clapper without a bell. Somewhere is a bell without a clapper", 2.8f); Sfx.Play("metal", .5f, .8f); }); U(-11, -22, 2.2f, () => hi ? "Look at the water" : null, () => Hud.Note("Over your head, and you are dressed for something else", 2.2f)); U(11, -22, 2.2f, () => hi ? null : "Look down", () => Hud.Note("There is a raft down there. It would like some water", 2.2f));
                    U(-1.6f, 6.6f, 2.4f, () => rg ? null : cl ? "Hang the clapper in, and ring" : "Ring the bell", () => { if (!cl) { Hud.Note("It has no clapper. It swings, and says nothing", 2.2f); return; } rg = true; clock = 0; D.doors[2].on = true; Bong(1); Hud.Note("Something answers. It is larger", 2.4f); Quests.Do("ring", "bell"); }); break;
                case "watch": for (int i = 0; i < 3; i++) { vane[i] = new[] { 3, 1, 2 }[i]; turn[i] = vane[i] * Mathf.PI / 2; float x = new[] { -5.4f, 0, 5.4f }[i], z = i == 1 ? -.4f : -2; int k = i; vanes[i] = Thing(Vane(), World(x, z, .98f)); U(x, z - .6f, 2, () => ok ? null : "Turn the vane", () => Vane_(k)); } U(-3.2f, -51, 1.8f, () => bk ? null : "Read the watch book", () => { bk = true; Hud.Note("\"Day 9,112. Wind. Relief is late.\"", 3); Quests.Do("read", "watch"); }); break;
            }
        }
        /// after the dens are known
        static void Meet() { if (S.i > 6 && here.Count > 0) { boss = here[0]; if (S.k == "bell" && Quests.Wants("ring", "bell")) foreach (int i in new[] { 2, 3, 4, 5, 6, 7 }) Away_(here[i]); /* who comes for the small bell meets one crab, in the hall. Hit one of two, and the other comes too */ if (S.k == "oak") { var h = here.FindAll(d => d.hidden); calls = new[] { h.GetRange(0, 2), h.GetRange(2, 2) }; foreach (var d in h) if (d.f == null) d.back = 1e9f; } } }

        static void Away_(Den d) { if (d.f != null) { d.f.Remove(); Fight.Foes.Remove(d.f); if (Fight.Lock == d.f) Fight.Lock = null; d.f = null; } d.back = Time.time + 600; }
        static void Hum(int n, float v) { Sfx.Play("hum", v, new[] { .668f, 1, 1.5f }[n]); lit[n] = 1; }
        static void Stone(int n) { Hum(n, .8f); if (n != seq) { Fight.Later(.5f, () => { Hud.Note(tries++ > 0 ? "Low, middle, high. The stones have time" : "The stones fall silent. That was not the tune", 2.4f); Sfx.Play("tick", .6f, .6f); }); seq = 0; return; } if (++seq > 2) { ok = true; S.doors[0].on = true; Hud.Note("It opens on the last note", 2); Quests.Do("tune", "crack"); } }
        static void Comb(int n) { Hum(n, .7f); if (order[seq] != n) { seq = 0; wrong = 1.6f; Hud.Note(tries++ > 0 ? "Watch them once more, then do the same" : "The bees disagree", 1.8f); if (P.hp > 8) P.TakeHit(4, P.pos + Vector3.forward, false, null, false); return; } if (++seq >= order.Length) { ok = true; S.doors[0].on = true; Hud.Note("The roots let go", 2); } else show = 0; }
        static void Tide(bool h) { hi = h; Bong(.5f); Hud.Note(h ? "The water comes up" : "The water goes down", 1.8f); }
        static void Ring() { rope = 5; Bong(1); var f = Boss; if (f != null && f.shut != "") { hold = 0; f.shut = ""; f.Under(false); f.Daze(4.6f); Pops.Say(f.pos + Vector3.up * 4, "Rung out", Pops.Good); Fx.Shock(f.pos, 7, Fx.Gold, .7f); } }
        static void Vane_(int i) { vane[i] = (vane[i] + 1) % 4; if (i < 2) vane[i + 1] = (vane[i + 1] + 1) % 4; Sfx.Play("metal", .4f, .7f); if (vane[0] + vane[1] + vane[2] == 0) { ok = true; S.doors[0].on = true; Hud.Note("North, all three. The draught thinks better of it", 2.4f); } else if (tries++ == 0) Hud.Note("It took its neighbour along", 1.8f); }

        // ---- every step ----
        static float Dist(float x, float z) { return new Vector2(S.ox - x - P.pos.x, S.oz + z - P.pos.z).magnitude; }
        static void Play(float dt)
        {
            var D = S; clock += dt; float T = Time.time; rope = Mathf.Max(0, rope - dt); if (boss == null) Meet(); switch (D.k)
            {
                case "well": if (dr) water = Mathf.MoveTowards(water, 0, dt * .21f); { float y = -2.6f * (1 - water); Level(props[0], y - .16f + .02f * Mathf.Sin(T * 1.4f)); float s = (6.9f - 2 * Rig.Smooth(0, 1, 1 - water)) / 6.9f; props[0].transform.localScale = new Vector3(s, 1, s); if (dr && water > 0 && UnityEngine.Random.value < dt * 20) Fx.Burst(World(2.6f, 4.6f) + new Vector3(0, y - Floor(D.ox - 2.6f, D.oz + 4.6f), 0), 1, Foam, 1, 5, .4f, .05f, false); } break;
                case "fall": Level(props[0], Floor(D.ox - 14.1f, D.oz + 11) + .10f); Curtain(dt); break;
                case "crack": for (int i = 0; i < 3; i++) { int n = (int)D.st[i * 3 + 2]; float x = -D.st[i * 3], z = D.st[i * 3 + 1]; lit[n] = Mathf.Max(0, lit[n] - dt * .5f); if (!ok && Dist(x, z) < 4.5f && T > soonHum[n]) { soonHum[n] = T + 2.6f; Hum(n, .3f); lit[n] = .5f; } if (lit[n] > 0) { var c = n == 0 ? new Color(.6f, .5f, 1) : n == 1 ? new Color(.45f, .7f, 1) : new Color(.4f, 1, .9f); var q = World(x, z, 1.6f); Fx.Dot(q, 2.4f, c, .5f * lit[n]); float R = (1 - lit[n]) * 4 + .8f; Fx.Ring(World(x, z, .08f), R - .1f, R, c, .1f, .6f * lit[n]); } } break;
                case "ice": Level(props[0], Floor(D.ox - 3.4f, D.oz + 7.2f) + .09f); if (li) { Flames(World(-3.6f, 12.8f, 1.15f), 1.5f); if (clock > 2.4f) D.doors[0].on = true; } break;
                case "oak": Oak(dt); break;
                case "bell": Belfry(dt); break;
                case "watch": Watch(dt); break;
            }
        }
        static readonly float[] soonHum = new float[3]; static readonly Color Foam = new Color(.86f, .97f, 1);
        static void Flames(Vector3 q, float k) { float T = Time.time; Fx.Dot(q + Vector3.up * .2f, 2.2f * k, new Color(1, .55f, .22f), .16f); for (int j = 0; j < 8; j++) { float v = Mathf.Repeat(T * 1.1f + j / 8f, 1), w = (1 - v) * Mathf.Sin(Mathf.Min(1, v * 5) * Mathf.PI / 2); Fx.Dot(q + new Vector3(Mathf.Sin(T * 6 + j * 2.1f) * .12f * k * (1 + v), 1.0f * v * k, 0), .26f * k * w, new Color(1, Mathf.Lerp(.8f, .3f, v), .2f), .8f); } }
        // the sheet of water before the mouth of the second cave
        static void Curtain(float dt)
        {
            float X = S.ox - 15.6f, y = Floor(S.ox - 14.1f, S.oz + 11), T = Time.time; if (!Near(new Vector3(X, y, S.oz + 11), 40)) return; for (int i = 0; i < 26; i++) { float z = S.oz + 4.4f + i * .52f, a = .34f + .16f * Mathf.Sin(i * 2.3f + T * 3); Fx.Strip(new Vector3(X, y - 1, z), new Vector3(X, y + 6, z), .30f, .30f, i % 3 > 0 ? new Color(.72f, .90f, .97f) : new Color(.90f, .98f, 1), a, a, false); }
            for (int i = 0; i < 40; i++) { float v = Mathf.Repeat(T * (1.5f + .3f * (i % 4)) + i * .37f, 1), z = S.oz + 4.5f + i * 3.7f % 13, h = y + 6 - v * 7; Fx.Strip(new Vector3(X + .12f, h - 1.6f, z), new Vector3(X + .12f, h, z), .05f, .07f, Color.white, 0, .7f, false); } if (UnityEngine.Random.value < dt * 40) Fx.Burst(new Vector3(X + .5f + UnityEngine.Random.value, y + .15f, S.oz + 11 + UnityEngine.Random.Range(-4f, 4f)), 1, Foam, 1.4f, 3, .7f, .07f, false);
        }

        // ---- the Heart Oak: the combs show an order; at two thirds and one third Knurl sinks into the ground, calls his children, and mends until they are gone ----
        static void Oak(float dt)
        {
            var D = S; wrong = Mathf.Max(0, wrong - dt); for (int i = 0; i < 3; i++) lit[i] = Mathf.Max(ok ? .5f : 0, lit[i] - dt * 1.5f); if (!ok && Dist(0, -10) < 13) { float was = show; show += dt; if (seq == 0 && wrong <= 0) { float u = show % 6.4f; int i = (int)(u / .8f); if (i < order.Length && (int)(was % 6.4f / .8f) != i) Hum(order[i], .45f); } else if (seq > 0 && show > 7) { seq = 0; show = 5; } }
            for (int i = 0; i < 3; i++) { int n = (int)D.st[i * 3 + 2]; float x = -D.st[i * 3], z = D.st[i * 3 + 1]; var q = World(x * .95f, -10 + (z + 10) * .95f, 1.7f); if (!Near(q, 34)) continue; if (lit[n] > 0) { Fx.Dot(q, 2.4f, new Color(1, .72f, .2f), .7f * lit[n]); Fx.Dot(q, .9f, new Color(1, .95f, .7f), lit[n]); } for (int j = 0; j < 9; j++) { float t = Time.time * 1.3f + (i * 9 + j) * 2.1f; var b = World(x * .9f, -10 + (z + 10) * .9f, 1.7f + .7f * Mathf.Sin(t * 2.3f)) + new Vector3(1.1f * Mathf.Sin(t * 1.7f + j) + .5f * Mathf.Sin(t * 4.1f), 0, 1.1f * Mathf.Cos(t * 1.3f + j * 2)); Fx.Dot(b, .035f, j % 2 > 0 ? new Color(.95f, .7f, .15f) : new Color(.2f, .15f, .1f), .95f, false); } }
            if (Beaten) D.doors[1].on = true; var f = Boss; if (f == null || !f.Alive) return; float h = f.hp / f.max; if (h > .97f) bossPart = 0; if (bossPart < 2 && h < (bossPart == 0 ? .66f : .33f)) { hold = 26; foreach (var d in calls[bossPart]) { d.back = 0; Fx.Dust(d.c, 10, 4); } bossPart++; Hud.Note("Knurl sinks into the floor", 1.8f); Sfx.Play("boom", .8f, .8f, f.pos); Fight.Shake(.5f); }
            if (hold > 0) { hold -= dt; if (hold < 23 && calls[bossPart - 1].TrueForAll(d => d.f == null ? d.back > Time.time : !d.f.Alive)) hold = 0; f.shut = "Bark"; f.Under(true); f.hp = Mathf.Min(f.max, f.hp + f.max * .004f * dt); if (UnityEngine.Random.value < dt * 14) Fx.Dust(f.pos + new Vector3(UnityEngine.Random.Range(-1.5f, 1.5f), 0, UnityEngine.Random.Range(-1.5f, 1.5f)), 1, 2); if (hold <= 0) { f.shut = ""; f.Under(false); Sfx.Play("boom", .9f, 1, f.pos); Fight.Shake(.5f); Fx.Shock(f.pos, 6, Fx.Gold, .6f); Fx.Dust(f.pos, 20, 6); } }
        }
        // ---- the Drowned Bell: one rope for high water, one for low. Old Toll goes into his bell, and only the sound of another one gets in ----
        static Transform raft, clap, bell; static readonly Transform[] ropes = new Transform[2];
        static void Belfry(float dt)
        {
            var D = S; float T = Time.time; water = Mathf.MoveTowards(water, hi ? 1 : 0, dt * .45f); var a = D.doors[0]; var b = D.doors[1]; a.on = water < .12f; b.on = water > .9f; if (water > .12f) a.o = 0; if (water < .9f) b.o = 0; float y = Mathf.Lerp(-6.0f, -3.22f, water); Level(props[0], y + .12f + .02f * Mathf.Sin(T * 1.6f)); props[0].SetActive(water > .05f); Level(props[1], y + .02f * Mathf.Sin(T * 1.6f + 1)); Level(props[2], -4.6f + .07f); raft.position = new Vector3(D.ox - 18, Mathf.Lerp(-6.5f, -3.02f, water) + .03f * Mathf.Sin(T * 1.6f), D.oz - 22); raft.rotation = Quaternion.Euler(.6f * Mathf.Sin(T * 1.1f), 0, .9f * Mathf.Sin(T * 1.4f)); clap.gameObject.SetActive(!cl); bell.rotation = Quaternion.Euler(rg ? 20 * Mathf.Sin(T * 5) * Mathf.Exp(-clock * .6f) : 0, 0, 0);
            for (int i = 0; i < 2; i++) { float q = rope > 0 ? Mathf.Sin(rope * 9) * .25f * Mathf.Min(1, rope) : 0; float e = i == 0 ? -1 : 1; ropes[i].position = World(e * 9, 31 + e * 3, q * .4f); ropes[i].rotation = Quaternion.Euler(q * 8, 0, 0); }
            // whoever stands on the raft when the rope is pulled, or in the dip, is brought to the bank
            float x = D.ox - P.pos.x, z = P.pos.z - D.oz; if (Mathf.Abs(z + 22) < 3.2f && (water > .12f && x < -13.6f && x > -22.6f || water < .9f && x > 13.6f && x < 22.6f)) { P.pos = World(x < 0 ? x < -18 ? -24 : -11 : x < 18 ? 11 : 25, -22); Hud.Note("Wet to the knees", 1.4f); } if (Beaten) D.doors[3].on = true;
            var f = Boss; if (f == null || !f.Alive) return; float h = f.hp / f.max; if (h > .97f) bossPart = 0; if (bossPart < 3 && h < new[] { .72f, .44f, .18f }[bossPart]) { bossPart++; hold = 16; Hud.Note(tl ? "He is in. Ring him out" : "He has gone into the bell. It would be loud in there, if another one rang", 3); tl = true; Bong(.6f); } if (hold > 0) { hold -= dt; f.shut = "Bong"; f.Under(true); if (hold <= 0) { f.shut = ""; f.Under(false); f.Go("slam"); } }
        }
        // ---- Windgrave Watch: it blows. Behind a pillar it does not. The wind holds the Last Watch up; when it drops, the armour hangs on nothing ----
        static readonly Transform[] vanes = new Transform[3]; static float gale;
        static void Watch(float dt)
        {
            var D = S; float T = Time.time, x = D.ox - P.pos.x, z = P.pos.z - D.oz, u = clock % 5.6f, g = ok ? 0 : Rig.Smooth(2.4f, 2.9f, u) * (1 - Rig.Smooth(5.2f, 5.6f, u)); bool hall = z > 29; blow = z > -42 && z < -11 && Mathf.Abs(x) < 5 ? g : hall ? gust : 0; if (!hall) windA = Mathf.PI; for (int i = 0; i < 3; i++) { turn[i] += Mathf.DeltaAngle(turn[i] * Mathf.Rad2Deg, vane[i] * 90) * Mathf.Deg2Rad * (1 - Mathf.Exp(-7 * dt)); vanes[i].rotation = Quaternion.Euler(0, -(turn[i] + .05f * Mathf.Sin(T * 3 + i)) * Mathf.Rad2Deg, 0); }
            if (blow > .05f)
            {
                // anything broad to windward keeps it off
                float X = Mathf.Sin(windA), Z = Mathf.Cos(windA); bool safe = false; for (int i = 0; i + 4 < D.ob.Length; i += 5) { if (D.ob[i + 4] < .5f) continue; float a = -D.ob[i] - x, b = D.ob[i + 1] - z, l = -(a * X + b * Z), c = Mathf.Abs(a * Z - b * X); if (l > 0 && l < 4.2f && c < D.ob[i + 2] + .25f) safe = true; } if (!safe && !P.down) { P.pos += new Vector3(-X, 0, Z) * blow * 8.6f * dt; Keep(ref P.pos); } gale -= dt; if (gale < 0) { gale = .5f; Sfx.Play("whoosh", .35f * blow, .6f); }
                for (int i = 0; i < 26; i++) { float v = Mathf.Repeat(T * (1.1f + .25f * (i % 4)) + i * .171f, 1), o = i * 7.3f % 9 - 4.5f, l = v * 22 - 11; var q = P.pos + new Vector3(-(X * l - Z * o), 0, Z * l + X * o); if (Wall(q.x, q.z) > -.3f) continue; q.y = Floor(q.x, q.z) + .4f + i * .61f % 2.6f; Fx.Strip(q, q - new Vector3(-X, 0, Z) * (1.6f + blow), .02f, .02f, new Color(.9f, .97f, 1), .6f * blow * Mathf.Sin(Mathf.PI * v), 0); }
            }
            if (Beaten) { D.doors[1].on = true; gust = 0; } var f = Boss; if (f == null || !f.Alive) { gust = 0; return; } bool on = f.Hunting; windT = on ? windT + dt : 0; float s = windT % 15; bool drop = on && s >= 8.2f; gust = on ? Rig.Smooth(3.4f, 4, s) * (1 - Rig.Smooth(7.6f, 8.2f, s)) : 0; if (hall) windA = Mathf.PI + .9f * Mathf.Sin(Mathf.Floor(windT / 15) * 2.1f); f.Sag(drop && s < 13.6f); f.shut = on && s < 8.2f && gust > .3f ? "Blown off" : "";
            if (drop && windWas < 8.2f && windWas > 0) { f.Daze(5.2f); Hud.Note(hs ? "Now" : "The wind drops, and so does he", 1.8f); hs = true; } if (on && s < windWas) Hud.Note("The wind is back", 1.2f); if (on && s > 2.6f && windWas <= 2.6f) Hud.Note("Get behind a pillar", 1.4f); windWas = s;
        }

        // ---- the way down to Windgrave Watch: nothing is left of the tower but a hatch among fallen stones, and its weathercock ----
        static GameObject hatch; static Transform cock;
        static void Hatch()
        {
            var m = Array.Find(mouths, q => q.k == "watch"); if (m == null) return; float dx = m.x - P.pos.x, dz = m.z - P.pos.z; bool see = dx * dx + dz * dz < 180 * 180; if (!hatch) { if (!see) return; hatch = Geo.Put(Hatch_(), null, new Vector3(m.x, Isle.Ground(m.x, m.z), m.z)); hatch.name = "Windgrave hatch"; hatch.transform.rotation = Quaternion.Euler(0, m.a * Mathf.Rad2Deg, 0); cock = Geo.Put(Vane(), hatch.transform, new Vector3(-1.9f, 1.75f, -1.5f)).transform; cock.localScale = Vector3.one * .8f; }
            if (hatch.activeSelf != see) hatch.SetActive(see); if (see) cock.rotation = Quaternion.Euler(4, 40 + 25 * Mathf.Sin(Time.time * .5f) + 6 * Mathf.Sin(Time.time * 2.3f), 0);
        }
        static readonly float[] Cube_ = { .001f, -.5f, .7071f, -.5f, .7071f, .5f, .001f, .5f }; static void Block(Wild.Clay c, Vector3 p, Vector3 s, string low, string high = null, float yaw = 0, float pitch = 0, float roll = 0) { c.Turn(Cube_, 4, Matrix4x4.TRS(p, Quaternion.Euler(pitch, yaw, roll), s) * Matrix4x4.Rotate(Quaternion.Euler(0, 45, 0)), low, high); }
        static Mesh Hatch_()
        {
            var c = new Wild.Clay(); const string a = "#8a8f9c", b = "#a9aebb", k = "#6f7482"; Block(c, new Vector3(-1.05f, .22f, 0), new Vector3(.42f, .75f, 2.5f), k, b); Block(c, new Vector3(1.05f, .22f, 0), new Vector3(.42f, .75f, 2.5f), k, b); Block(c, new Vector3(0, .34f, -1.2f), new Vector3(2.5f, 1.0f, .44f), k, b); Block(c, new Vector3(0, .10f, 1.2f), new Vector3(2.4f, .34f, .40f), k, b);
            Block(c, new Vector3(0, .30f, 0), new Vector3(1.74f, .05f, 2.1f), "#15161f", "#15161f", 0, 9); for (int i = 0; i < 3; i++) Block(c, new Vector3(-.70f + i * .29f, .56f, 0), new Vector3(.27f, .07f, 2.12f), "#5b4334", i % 2 > 0 ? "#8a6448" : "#7a573e", 0, 9); foreach (float z in new[] { -.62f, .62f }) Block(c, new Vector3(-.41f, .61f - z * .16f, z), new Vector3(.88f, .04f, .13f), "#3a3d46", "#5b6168", 0, 9); for (int i = 0; i < 3; i++) Block(c, new Vector3(1.02f + i * .03f, .72f + .28f * i, 0), new Vector3(.07f, .27f, 2.1f), "#5b4334", i % 2 > 0 ? "#8a6448" : "#7a573e", 0, 0, -8); Block(c, new Vector3(.28f, .47f, .1f), new Vector3(.06f, .05f, 2.0f), "#c99a45", "#e8c86a", 0, 9);
            var R = new System.Random(4); for (int i = 0; i < 17; i++) { float w = i * .74f + .4f, q = 2.2f + 1.5f * (float)R.NextDouble(); if (Mathf.Abs(Mathf.DeltaAngle(w * 57.3f, 0)) < 42) continue; float s = .35f + .55f * (float)R.NextDouble(); Block(c, new Vector3(Mathf.Sin(w) * q, s * .26f, Mathf.Cos(w) * q), new Vector3(s * 1.5f, s * .9f, s), k, i % 3 > 0 ? a : b, R.Next(360), R.Next(-14, 14), R.Next(-14, 14)); }
            for (int i = 0; i < 4; i++) Block(c, new Vector3(-1.9f + (i % 2) * .05f, .2f + i * .36f, -1.5f), new Vector3(.86f - i * .11f, .36f, .80f - i * .09f), k, i % 2 > 0 ? a : b, i * 17); c.Turn(new[] { .001f, 1.4f, .05f, 1.4f, .035f, 2.0f, .001f, 2.0f }, 8, Matrix4x4.Translate(new Vector3(-1.9f, 0, -1.5f)), "#3a3d46"); return c.Made("Hatch");
        }

        // ---- small models that move ----
        static Mesh Raft() { var c = new Wild.Clay(); for (int i = 0; i < 14; i++) c.Turn(new[] { .001f, -2, .27f, -2, .30f, -1.9f, .31f, 0, .30f, 1.9f, .27f, 2, .001f, 2 }, 12, Matrix4x4.TRS(new Vector3(-4.2f + i * .65f, -.24f, 0), Quaternion.Euler(90, 0, 0), Vector3.one), i % 3 > 0 ? "#8a6a4c" : "#7a5a40", null, .04f, i + 1); foreach (float z in new[] { -1.5f, 1.5f }) c.Turn(new[] { .001f, -4.6f, .10f, -4.6f, .11f, 0, .10f, 4.6f, .001f, 4.6f }, 8, Matrix4x4.TRS(new Vector3(0, .08f, z), Quaternion.Euler(0, 0, 90), Vector3.one), "#5b4334"); return c.Made("Raft"); }
        static Mesh Clapper() { var c = new Wild.Clay(); c.Turn(new[] { .001f, 0, .045f, 0, .05f, .7f, .001f, .7f }, 8, Matrix4x4.identity, "#8f8a7a"); c.Ball(Vector3.zero, new Vector3(.17f, .2f, .17f), "#c9a45c", "#f0d48a"); return c.Made("Clapper"); }
        static Mesh Bell_(float s) { var c = new Wild.Clay(); float[] p = { .001f, 1.33f, .33f, 1.28f, .61f, 1.0f, .83f, .17f, 1.0f, -.14f, .94f, -.10f, .78f, .15f, .55f, .95f, .001f, 1.15f }; for (int i = 0; i < p.Length; i++) p[i] *= s; c.Turn(p, 22, Matrix4x4.identity, "#5f8f7f", "#8fc4ae"); c.Turn(new[] { .67f * s, .50f * s, .75f * s, .55f * s, .67f * s, .60f * s }, 22, Matrix4x4.identity, "#d9b45a"); return c.Made("Bell"); }
        static Mesh Rope() { var c = new Wild.Clay(); c.Turn(new[] { .001f, 1.3f, .05f, 1.3f, .05f, 8, .001f, 8 }, 8, Matrix4x4.identity, "#c9b08a"); c.Ball(new Vector3(0, 1.2f, 0), new Vector3(.15f, .2f, .15f), "#c96a4a", "#e8926a"); c.Turn(new[] { .001f, 9.15f, .3f, 9.1f, .55f, 8.8f, .7f, 8.2f, .86f, 7.9f, .8f, 8, .5f, 8.7f, .001f, 9 }, 20, Matrix4x4.identity, "#5f8f7f", "#8fc4ae"); return c.Made("Bell rope"); }
        static Mesh Vane() { var c = new Wild.Clay(); c.Turn(new[] { .001f, 0, .035f, 0, .035f, 1.2f, .001f, 1.2f }, 8, Matrix4x4.identity, "#c99a45"); c.Turn(new[] { .001f, -.75f, .035f, -.75f, .035f, .75f, .001f, .75f }, 8, Matrix4x4.TRS(new Vector3(0, 1.1f, 0), Quaternion.Euler(90, 0, 0), Vector3.one), "#d9b45a"); c.Turn(new[] { .34f, 0, .02f, .55f, .001f, .56f }, 4, Matrix4x4.TRS(new Vector3(0, 1.1f, .7f), Quaternion.Euler(90, 0, 0), new Vector3(1, 1, .14f)), "#e8c86a"); c.Turn(new[] { .001f, 0, .36f, 0, .14f, .5f, .001f, .5f }, 4, Matrix4x4.TRS(new Vector3(0, 1.1f, -1.1f), Quaternion.Euler(90, 0, 0), new Vector3(1, 1, .14f)), "#c8432f"); c.Ball(new Vector3(0, 1.3f, 0), Vector3.one * .10f, "#9ff0ff", "#e6fdff"); return c.Made("Vane"); }
    }
}
