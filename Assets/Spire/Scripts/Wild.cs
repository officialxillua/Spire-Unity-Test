// Floor one outside the gate: animals that graze, flee, hunt and drop things, goblins in their camps, plants and stone to gather, people and animals to free, and the ones in the city who give quests.
// What lives where and how strong it is comes from the browser game (Resources/SpireData/wild.json).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    [Serializable] public class WildAt { public string n; public float w, d, rc, R, a, dm, mv, ln, hi, h0; public float[] h; public int big, un, ring; }
    [Serializable] public class WildK { public string n, m, id, coat; public int lv, hp, xp, m0, m1, co; public float r, h, s, res, rm, wv, wd, sh, fs, ag, v, po, tr, ear; /* HEAR: ear above 0: it is blind and hunts by sound; so many metres off it hears a run */ public string[] ld; public WildAt[] at; [NonSerialized] public float pw; [NonSerialized] public int was; public WildK Copy() { return (WildK)MemberwiseClone(); } public bool Gob { get { return m[0] == 'g'; } } }
    [Serializable] public class WildFile { public WildK[] kinds; public float[] spawns, nodes; }
    public class Den { public float heardAt; /* HEAR: when it may teach hearing again */ public bool extra, hidden; public WildK k; public Vector3 c; public float back; public Foe f; public float hp = -1; }
    public class Node { public int k; public Vector3 p; public float a, s, back; public GameObject g; }

    public static class Wild
    {
        static WildFile F; public static readonly List<Den> Dens = new List<Den>(); public static readonly List<Node> Nodes = new List<Node>(); public static bool On; public static float Fought = -99; static float look; public static Spot Here; static Transform root; static readonly Mesh[] shapes = new Mesh[4];
        static Hero P { get { return Fight.P; } }
        public static void Reset() { F = null; Dens.Clear(); Nodes.Clear(); On = false; Here = null; root = null; Array.Clear(shapes, 0, 4); Giver.Reset(); Rescue.Reset(); wen = null; Fought = -99; }
        static void Load() { if (F != null || !Isle.I) return; var t = Resources.Load<TextAsset>("SpireData/wild"); if (!t) { F = new WildFile { kinds = new WildK[0], spawns = new float[0], nodes = new float[0] }; return; } F = JsonUtility.FromJson<WildFile>(t.text); foreach (var w in F.kinds) if (w.m == "q13") w.po *= 2; /* Grandfather Moss, the boss of the wild: twice the guard, like every boss */ for (int i = 0; i + 2 < F.spawns.Length; i += 3) { var at = On3(F.spawns[i + 1], F.spawns[i + 2]); Dens.Add(new Den { k = Zones.Land(F.kinds[(int)F.spawns[i]], at), c = at }); } foreach (var b in Isle.I.Built) if (Isle.IsBeast(b.k)) { var wk = Array.Find(F.kinds, q => q.n == b.k.Substring(2)); if (wk != null) { var at = On3(b.x, b.z); Dens.Add(new Den { k = Zones.Land(wk, at), c = at }); } } for (int i = 0; i + 4 < F.nodes.Length; i += 5) Nodes.Add(new Node { k = (int)F.nodes[i], p = On3(F.nodes[i + 1], F.nodes[i + 2]), a = F.nodes[i + 3], s = F.nodes[i + 4] }); root = new GameObject("Wild things").transform; }
        static Vector3 On3(float x, float z) { return new Vector3(x, Isle.I.Floor(x, z), z); }
        public static WildK Kind(string n) { Load(); return Array.Find(F.kinds, k => k.n == n); }
        /// how high the ground is where something stands
        public static float Y(float x, float z) { if (Cave.On) return Cave.Floor(x, z); return On && Isle.I && (!GateNight.On || Isle.Outside(new Vector3(x, 0, z))) ? Isle.I.Floor(x, z) : 0; }
        public static float Gap(int lv) { int d = lv - P.level; return d > 0 ? 1 + .12f * d : Mathf.Max(.65f, 1 + .04f * d); }
        /// somebody hit or was hit: the weapon stays out for a while
        public static void Stir() { Fought = Fight.T; if (On && P != null && !P.drawn && !Steed.Reins /* TWO */) P.drawn = true; }

        // before the fight is reckoned
        public static void Tick(float dt)
        {
            Here = null; if (P == null || Game.Now != Mode.City || !Isle.I) { if (On) Leave(); Giver.Hide(); return; } Load(); bool now = Cave.On || (Isle.Outside(P.pos) || GateNight.On /* the fight is in the square */) && !Inside.On && !Inside.Auto; if (now && !On) { On = true; Fight.Active = true; Fight.Floor = 1; Fight.Wave = 0; look = 0; } else if (!now && On) Leave(); Giver.Tick(dt); Crystals.Offer(); if (!On) return;
            if (P.drawn && Fight.T - Fought > 16) { bool any = false; foreach (var f in Fight.Foes) if (f.Hunting) any = true; if (!any && Fight.Lock == null) P.drawn = false; } P.peace = !P.drawn || Steed.Reins; /* TWO: the one behind fights */
            look -= dt; if (look <= 0)
            {
                look = .25f; Den first = null; float fd = 74 * 74; foreach (var d in Dens)
                {
                    var c = d.f != null ? d.f.pos : d.c; float x = c.x - P.pos.x, z = c.z - P.pos.z, D = x * x + z * z; if (d.f == null) { if (D < fd && Time.time > d.back) { fd = D; first = d; } } else if (d.f.gone) { d.f = null; if (d.extra) d.back = 1e9f; }
                    else if (D > 98 * 98 && d.f.Alive) { d.f.Remove(); Fight.Foes.Remove(d.f); if (Fight.Lock == d.f) Fight.Lock = null; d.f = null; }
                }
                if (first != null && !Quiet) { Vector3 to = Vector3.zero; if (Cave.On || first.extra || QuestCamps.Place(first.c, Spot_(first), P.pos, Cam.Yaw, out to)) Wake(first, !Cave.On && !first.extra ? to : (Vector3?)null); else first.back = Time.time + 1.5f; /* nowhere to come from without standing before his nose: a little later */ }
            }
            if (!Cave.On) Zones.Tick(dt, P.pos); Gather(dt); Babies(); Rescue.Tick(dt); Stalls(dt); Angler.Tick(dt);
        }
        static Vector3 Spot_(Den d) { var p = d.c + Quaternion.Euler(0, UnityEngine.Random.value * 360, 0) * Vector3.forward * d.k.rm * .5f; if (Mathf.Abs(d.c.y - Y(p.x, p.z)) > 2) p = d.c; return p; }
        public static void Wake(Den d, Vector3? at = null) { var p = at ?? Spot_(d); Game.I.Keep(ref p); d.f = d.k.m == "ogre" ? new Ogre(d, p) : d.k.Gob ? (Foe)new Gob(d, p) : new Animal(d, p); Fight.Foes.Add(d.f); }
        static void Leave() { On = false; Here = null; foreach (var d in Dens) if (d.f != null) { d.f.Remove(); d.f = null; } Fight.Foes.Clear(); Fight.Orbs.Clear(); Fight.Lock = null; if (Game.Now == Mode.City) { Fight.Active = false; if (P != null) { P.drawn = false; P.peace = true; } } foreach (var n in Nodes) if (n.g) n.g.SetActive(false); Rescue.Hide(); Angler.Stop(); if (wen != null) { wen.Destroy(); wen = null; } }
        /// what a dead one leaves behind
        public static void Pay(Den d, Foe f)
        {
            if (NetFoes.NoPay) return; // NET-FOES: it fell for all, but this hero did not strike it
            var k = d.k; d.back = d.extra ? 1e9f : Time.time + k.res * UnityEngine.Random.Range(.85f, 1.2f); int gap = P.level - k.lv; float w = gap <= -1 ? Mathf.Min(1.25f, 1 - .08f * gap) : new[] { 1, 1, 1, 1, .7f, .45f, .25f, .12f }[Mathf.Min(7, gap)]; P.GainXp(Mathf.Max(1, Mathf.RoundToInt(k.xp * .5f * w)), true /* TREE: also for the weapon */); if (!Menus.On || In.Robot && !Loud) return;
            if (Quests.Soft(k.n) > 0) { Pops.Say(f.pos + Vector3.up * (k.h + .5f), "It has had enough", Pops.Good); Quests.Do("kill", k.n); return; } int m = UnityEngine.Random.Range(k.m0, k.m1 + 1); if (m > 0) Bag.Marks(m); Zones.Drop(k, f.boss, f.pos); foreach (var l in k.ld) { var q = l.Split(' '); if (UnityEngine.Random.value < float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture)) Food.Find(q[0], UnityEngine.Random.Range(1, int.Parse(q[2]) + 1)); } Quests.Do("kill", k.n); // FOOD
        }
        public static bool Loud, Quiet;
        /// the hero fell out here: he wakes where the road begins
        public static bool Fell() { if (!On) return false; if (GateNight.Fell()) return true; if (Cave.On) { Hud.Note("You fell. Somebody carries you out", 3.4f); Fight.Later(3.4f, () => { P.down = false; P.hp = 60; P.drawn = false; P.inv = 3; Cave.Carried(); }); return true; } Steed.Drop(); { float b_ = 1e9f; var w_ = Vector3.zero; bool near_ = Crystals.Wake(P.pos, ref b_, ref w_) && b_ < (P.pos - new Vector3(0, 0, -94)).magnitude; Hud.Note(near_ ? "You fell. The nearest clean light calls you back" : "You fell. Somebody carries you back to the road", 3.4f); } Fight.Later(3.4f, () => { P.down = false; P.hp = 60; P.drawn = false; P.inv = 3; var a = new Vector3(0, 0, -94); float best = (P.pos - a).magnitude; foreach (var p in Isle.I.plan.places) { if (p.big == 0 || p.name == "The great tower") continue; var q = new Vector3(p.x, 0, p.z + 24); if (Isle.Outside(q) && (q - P.pos).magnitude < best) { best = (q - P.pos).magnitude; a = q; } } Crystals.Wake(P.pos, ref best, ref a); /* a clean crystal that is nearer */ P.pos = a; Game.I.Keep(ref P.pos); Fight.Lock = null; }); return true; }

        // those who trade out in the open: Old Wen at Clover pond
        public static Person Wen { get { return wen; } } /* GIANT: he lends a hand at the line (Giants.cs) */
        static Person wen; static void Stalls(float dt)
        {
            if (!Menus.On) return; MD.Load(); foreach (var s in MD.F.shops)
            {
                if (s.town != 1) continue; float x = s.x - P.pos.x, z = s.z - P.pos.z, D = Mathf.Sqrt(x * x + z * z); if (s.k == "fisher") { if (D < 60) { var at = On3(s.x - 1.3f, s.z); if (wen == null) wen = new Person("Old Wen", false, "general", at, 1.4f); if (D < 6) wen.Face(P.pos, dt); wen.Tick(dt, D < 6); if (D < 5) { var v = P.pos - at; v.y = 0; if (v.magnitude < .6f && v.magnitude > .01f) P.pos += v.normalized * (.6f - v.magnitude); } } else if (D > 80 && wen != null) { wen.Destroy(); wen = null; } } if (D < 2.8f && s.k == "fisher" && Here == null && !Steed.Riding && !P.down) { var q = s; Here = new Spot { p = On3(s.x, s.z), r = 2.8f, say = s.k == "fisher" ? "Trade with Old Wen" : "Trade at " + s.n, go = () => Menus.At(q) }; }
            }
        }
        // a fawn or a piglet that is not afraid any more: food four times, and never run
        static void Babies()
        {
            if (Steed.Riding || P.down || P.Striking || P.speed > 2.6f) return; foreach (var f in Fight.Foes)
            {
                var o = f as Animal; if (o == null || !o.Calm || o.K.n != "Fawn" && o.K.n != "Striped piglet") continue; float D = (o.pos - P.pos).magnitude; for (int i = 0; i < 4 && o.trust > 0 /* from the first bite on */; i++) Fx.Dot(o.pos + Vector3.up * (o.K.h + .45f) + Cam.C.transform.right * (i - 1.5f) * .16f, .11f, i < o.trust ? Fx.Gold : new Color(.5f, .55f, .65f), .95f, false); if (D > 3.4f || o.eats > 0) continue; var b = o; string kind = o.K.n == "Fawn" ? "fawn" : "pig"; var pet = Array.Find(MD.F.pets, q => q.k == kind);
                if (o.trust >= 4) { Here = new Spot { p = o.pos, r = 3.4f, say = "Lift it into your basket", go = () => { if (!Bag.AddPet(kind)) return; foreach (var d in Dens) if (d.f == b) { d.f = null; d.back = Time.time + 400; } b.Remove(); Fight.Foes.Remove(b); P.Bow = .55f; Menus.Say(pet.n + " comes with you. Look under Tab, Pets"); Quests.Do("catch", kind); } }; return; }
                string food = pet == null ? null : Array.Find(pet.eats, k => Bag.Count(k) > 0); Here = new Spot { p = o.pos, r = 3.4f, say = food == null ? "It would like " + MD.Item(pet.eats[1]).n.ToLower() : "Put down " + MD.Item(food).n.ToLower(), go = () => { if (food == null) return; Bag.Take(food); b.Feed(); P.Bow = .55f; } }; return;
            }
        }

        // ---- gathering ----
        static readonly string[] What = { "moonwort", "iron", "wood" }, Say = { "Pick the moonwort", "Break off the ironstone", "Gather the fallen wood" }; static readonly float[] Wait = { 150, 200, 170 };
        static void Gather(float dt)
        {
            float best = 2.1f; bool free = !Steed.Riding && !P.Striking && P.height <= 0 && !P.down; foreach (var n in Nodes)
            {
                float x = n.p.x - P.pos.x, z = n.p.z - P.pos.z, D = x * x + z * z; bool up = Time.time > n.back && D < 80 * 80; if (up && !n.g) { n.g = new GameObject(What[n.k]); n.g.transform.SetParent(root, false); n.g.transform.position = new Vector3(n.p.x, Y(n.p.x, n.p.z), n.p.z); n.g.transform.rotation = Quaternion.Euler(0, n.a * Mathf.Rad2Deg, 0); n.g.transform.localScale = Vector3.one * n.s * (n.k == 1 ? 1.7f : n.k == 2 ? 2f : 1.25f); n.g.AddComponent<MeshFilter>().sharedMesh = Shape(n.k); n.g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Actor; }
                if (n.g && n.g.activeSelf != up) n.g.SetActive(up); if (!up || D > 34 * 34) continue; var c = n.g.transform.position + Vector3.up * (n.k == 0 ? .62f : .55f); float t = Time.time * 1.7f + n.a * 9; if (n.k == 0) Fx.Dot(c, .5f + .08f * Mathf.Sin(t), new Color(.62f, .86f, 1), .32f); { /* swells and fades instead of being switched on and off */ float gl = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.1f, .95f, Mathf.Sin(t * .8f))); if (gl > .01f) Fx.Star(c + new Vector3(Mathf.Sin(t * .7f) * .22f, .1f, Mathf.Cos(t * .5f) * .22f), .08f + .09f * gl, t * .5f, n.k == 1 ? Fx.Gold : Fx.White, .9f * gl); } D = Mathf.Sqrt(D); if (free && D < best) { best = D; var q = n; Here = new Spot { p = c, r = 2.1f, say = Say[n.k], go = () => Take(q) }; }
            }
        }
        static void Take(Node n)
        {
            var k = What[n.k]; if (Hands.Ask(n, k, Take)) return; int c = (UnityEngine.Random.value < .4f ? 2 : 1) + Hands.More, got = Food.Find(k, c) /* FOOD */; if (got == 0) { Menus.Say("Your bag is full"); return; } n.back = Time.time + Wait[n.k]; P.a = Mathf.Atan2(n.p.x - P.pos.x, n.p.z - P.pos.z); P.Bow = .55f; Fx.Burst(n.g.transform.position + Vector3.up * .4f, 14, n.k == 0 ? new Color(.7f, .95f, 1) : n.k == 1 ? new Color(1, .62f, .3f) : new Color(.85f, .62f, .36f), 2.2f); Sfx.Play(n.k == 1 ? "metal" : "pick", .8f); n.g.SetActive(false); Quests.Do("gather", k, got);
        }

        // ---- small models ----
        public class Clay
        {
            public readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>(); readonly List<Color32> C = new List<Color32>(); readonly List<int> I = new List<int>();
            static Color32 Hex(string s) { Color c; ColorUtility.TryParseHtmlString(s, out c); Color32 q = c; q.a = 0; return q; }
            /// a turned shape: pairs of radius and height
            public Clay Turn(float[] p, int n, Matrix4x4 m, string low, string high = null, float rough = 0, int seed = 1)
            {
                Color32 a = Hex(low), b = Hex(high ?? low); int o = P.Count, k = p.Length / 2; var R = new System.Random(seed); var w = new float[n * k]; for (int i = 0; i < w.Length; i++) w[i] = 1 + rough * ((float)R.NextDouble() - .5f) * 2; for (int i = 0; i < k; i++) for (int j = 0; j <= n; j++) { float g = j * Mathf.PI * 2 / n, r = p[i * 2] * w[i * n + j % n]; Vector3 q = new Vector3(Mathf.Sin(g) * r, p[i * 2 + 1] * (1 + (w[i * n + j % n] - 1) * .4f), Mathf.Cos(g) * r); float dr = p[Mathf.Min(k - 1, i + 1) * 2] - p[Mathf.Max(0, i - 1) * 2], dy = p[Mathf.Min(k - 1, i + 1) * 2 + 1] - p[Mathf.Max(0, i - 1) * 2 + 1]; var v = new Vector3(Mathf.Sin(g) * dy, -dr, Mathf.Cos(g) * dy); P.Add(m.MultiplyPoint3x4(q)); N.Add(m.MultiplyVector(v).normalized); C.Add(Color32.Lerp(a, b, i / (float)(k - 1))); }
                for (int i = 0; i < k - 1; i++) for (int j = 0; j < n; j++) { int A = o + i * (n + 1) + j, B = A + n + 1; I.Add(A); I.Add(A + 1); I.Add(B); I.Add(A + 1); I.Add(B + 1); I.Add(B); } return this;
            }
            public Clay Ball(Vector3 c, Vector3 r, string low, string high = null, float rough = 0, int seed = 1, int n = 12) { var p = new float[18]; for (int i = 0; i < 9; i++) { float g = (i / 8f - .5f) * Mathf.PI; p[i * 2] = Mathf.Cos(g) + .0001f; p[i * 2 + 1] = Mathf.Sin(g); } return Turn(p, n, Matrix4x4.TRS(c, Quaternion.identity, r), low, high, rough, seed); }
            public Mesh Made(string name) { var T = new List<Vector4>(); var U = new List<Vector4>(); for (int i = 0; i < N.Count; i++) { T.Add(new Vector4(N[i].x, N[i].y, N[i].z, 1)); U.Add(Vector4.zero); } var m = new Mesh { name = name }; m.SetVertices(P); m.SetNormals(N); m.SetTangents(T); m.SetColors(C); m.SetUVs(0, U); m.SetUVs(1, P); m.SetUVs(2, N); m.SetTriangles(I, 0); m.RecalculateBounds(); return m; }
        }
        static Matrix4x4 At(float x, float y, float z, float rx = 0, float ry = 0, float rz = 0) { return Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz), Vector3.one); }
        static Mesh Shape(int k)
        {
            if (shapes[k]) return shapes[k]; var c = new Clay(); if (k == 0) for (int i = 0; i < 7; i++)
                {
                    float a = i * 51.4f, h = i == 0 ? .52f : .34f + .06f * (i % 3), d = i == 0 ? 0 : .10f; var M = Matrix4x4.Rotate(Quaternion.Euler(0, a, 0)) * At(0, 0, d, i == 0 ? 0 : 17); c.Turn(new[] { .013f, 0, .010f, h * .5f, .007f, h }, 6, M, "#3f7a55", "#79b885"); c.Turn(new[] { .012f, h - .015f, .055f, h + .02f, .082f, h + .075f, .074f, h + .10f, .03f, h + .055f, .001f, h + .05f }, 10, M, "#b9dcf6", "#f6fcff", .10f, i + 2); c.Ball(M.MultiplyPoint3x4(new Vector3(0, h + .075f, 0)), Vector3.one * .02f, "#ffe9a6", "#fff6d8", 0, 1, 8);
                    var L = Matrix4x4.Rotate(Quaternion.Euler(0, a + 26, 0)) * At(0, 0, .03f, 62) * Matrix4x4.Scale(new Vector3(1, 1, .28f)); c.Turn(new[] { .004f, 0, .045f, .07f, .05f, .15f, .028f, .25f, .001f, .32f }, 8, L, "#3f7a55", "#6fb27a");
                }
            else if (k == 1)
            {
                c.Ball(new Vector3(0, .15f, 0), new Vector3(.30f, .25f, .27f), "#555a70", "#a3a7b8", .20f, 4, 9); c.Ball(new Vector3(.27f, .10f, .08f), new Vector3(.19f, .17f, .20f), "#4d5268", "#9196aa", .22f, 9, 8); c.Ball(new Vector3(-.21f, .08f, .15f), new Vector3(.16f, .13f, .15f), "#5a5f75", "#a8abbc", .22f, 13, 8);
                var v = new[] { new Vector4(.06f, .34f, .12f, 0), new Vector4(-.10f, .30f, .10f, -24), new Vector4(.30f, .22f, .14f, 22), new Vector4(-.24f, .17f, .20f, -30), new Vector4(.14f, .24f, .25f, 12) }; for (int i = 0; i < v.Length; i++) c.Turn(new[] { .055f, -.10f, .062f, .02f, .045f, .10f, .001f, .16f }, 6, At(v[i].x, v[i].y - .03f, v[i].z, 18, i * 40, v[i].w), "#a8481f", "#ffbe7a", .12f, i + 3);
            }
            else if (k == 2)
            {
                var v = new[] { new Vector4(-.10f, .08f, 17, .8f), new Vector4(.09f, .075f, -14, .9f), new Vector4(0, .19f, 57, .7f) }; foreach (var q in v) { var M = Matrix4x4.TRS(new Vector3(q.x, q.y, 0), Quaternion.Euler(0, q.z, 0) * Quaternion.Euler(90, 0, 0), Vector3.one); float l = q.w / 2, r = .068f; c.Turn(new[] { r * .92f, -l, r, -l * .5f, r * .96f, 0, r * 1.02f, l * .5f, r * .9f, l }, 11, M, "#6d4a34", "#94694a", .05f, 5); c.Turn(new[] { r * .92f, l * .999f, r * .6f, l * 1.004f, .001f, l * 1.006f }, 11, M, "#c99b62", "#f0cf97"); c.Turn(new[] { .001f, -l * 1.006f, r * .6f, -l * 1.004f, r * .92f, -l * .999f }, 11, M, "#f0cf97", "#c99b62"); }
                c.Ball(new Vector3(.16f, .15f, .10f), new Vector3(.05f, .022f, .06f), "#5c8f4c", "#93c06a", .2f, 3, 8); c.Ball(new Vector3(-.13f, .15f, -.16f), new Vector3(.06f, .02f, .05f), "#5c8f4c", "#93c06a", .2f, 7, 8);
            }
            return shapes[k] = c.Made(What[k]);
        }
        public static Quaternion Tilt(Vector3 p, float yaw) { float s = Mathf.Sin(yaw) * .5f, c = Mathf.Cos(yaw) * .5f; float f = Y(p.x + s, p.z + c) - Y(p.x - s, p.z - c); return Quaternion.Euler(-Mathf.Atan(f) * Mathf.Rad2Deg * .8f, 0, 0); }
    }

    // ---- an animal ----
    public class Animal : Foe
    {
        readonly WildK k; readonly Den den; readonly Quad q; readonly Hen hen; readonly Stiff body; bool under; string mode = "home"; Vector3 goal; float wait, speed, tired, cry, poise, jumpH, dead, leash; WildAt now; int hit; bool warnedA, seen; public int trust; public override int Lv { get { return k.lv; } } public float eats; public WildK K { get { return k; } }
        static KindD Of(WildK k) { return new KindD { s = Mathf.Max(.3f, k.h / 2), r = k.r }; } public override bool Hunting { get { return mode == "hunt"; } } public bool Calm { get { return mode == "home" && Alive; } }
        public Animal(Den d, Vector3 at) { den = d; k = d.k; type = "beast"; this.d = Of(k); pos = at; a = UnityEngine.Random.value * 6.28f; r = k.r; hp = max = k.hp * Life; st = "move"; poise = k.po; wait = UnityEngine.Random.Range(1f, 6f); if (k.m == "q7") hen = new Hen(); else if (k.m[0] == 'c') body = new Stiff(k); else { q = new Quad(k.m == "q2" ? "q1" : k.m); if (k.m == "q2") q.size *= 1.42f; if (!string.IsNullOrEmpty(k.id)) Coat(); q.Set("graze"); } goal = pos; if ((at - d.c).magnitude > k.rm + 3) { mode = "back"; a = Yaw(d.c - at); } /* walks in from the edge */ }
        // the furred ones of the caves: a known body in another coat and size
        void Coat() { switch (k.id) { case "K_BDG": q.size *= .52f; q.Dye(new Color(.62f, .62f, .66f), .9f, true); break; case "K_GLX": q.size *= 1.17f; q.Dye(new Color(.62f, .80f, 1), .62f); break; case "K_PBR": q.size *= 1.09f; q.Dye(new Color(.46f, .62f, .30f), .6f); break; case "K_WFX": q.Dye(new Color(.42f, .74f, .34f), .6f); break; } }
        /// words that stand where a blow does nothing; under the ground, or in its shell; the wind gone out of it
        float shutT; public string shut = ""; public void Under(bool on) { under = on; if (body != null) body.Hid = on; if (on) { now = null; if (st == "wind" || st == "swing" || st == "rec") st = "move"; } } public void Sag(bool on) { if (body != null) body.Sag = on; } public void Daze(float s) { if (!Alive) return; st = "stun"; t = 0; dur = s; now = null; jumpH = 0; poise = k.po; } public void Go(string n) { var b = Array.Find(k.at, z => z.n == n); if (b == null || !Alive) return; now = b; st = "wind"; t = 0; warnedA = false; hit = 0; }
        public override void Remove() { gone = true; if (body != null) body.Destroy(); if (q != null) q.Destroy(); if (hen != null) hen.Destroy(); }
        public string NetMode { get { return mode; } set { mode = value; } } public WildAt NetNow { get { return now; } } public float NetSpeed { get { return speed; } } public override void NetDie() { if (Alive) Die(); } // NET-FOES
        public override void Stun(float s) { if (!Alive || k.po > 0 && Fight.Served) return; NetFoes.Did(this, 1, s, 0); /* NET-FOES */ if (k.po > 0) { poise -= 60 * s; if (poise > 0) return; poise = k.po; } st = "stun"; t = 0; dur = s; now = null; jumpH = 0; }
        public override void Parried(bool near) { NetFoes.Did(this, 3, near ? 1 : 0, 0); /* NET-FOES */ openUntil = Fight.T + 1.8f; st = "stun"; t = 0; dur = near ? 1.6f : 1; now = null; jumpH = 0; }
        public override void Break() { Stun(3); }
        public override bool Hurt(float dmg, float yaw, float kb, float lift, bool big)
        {
            if (!Alive) return false; if (shut != "") { if (Fight.T > shutT) { shutT = Fight.T + .6f; Pops.Say(pos + Vector3.up * (k.h + .5f), shut, Pops.Plain); Fx.Burst(pos + Vector3.up * k.h * .6f, 10, Fx.Gold, 5, 5, .35f); Sfx.Play("metal", .5f, .7f, pos); } Anger(); return false; } if (st == "stun") dmg *= 1.35f; if (openUntil > Fight.T) dmg *= 1.3f; if (markUntil > Fight.T) dmg *= markD; dmg = NetFoes.Hit(this, Mathf.Max(1, Mathf.Round(dmg * UnityEngine.Random.Range(.94f, 1.06f))), yaw, kb, lift, big); /* NET-FOES */ BossParts.Hit(this, dmg, yaw); /* PART */ hp -= dmg; flash = .13f; if (onHurt != null && !NetFoes.Remote) onHurt(dmg); Wild.Stir(); trust = 0; Pops.Say(pos + Vector3.up * (k.h + .5f), ((int)dmg).ToString(), big ? Pops.Big : Pops.Plain); var at = pos + Vector3.up * k.h * .6f - new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * r * .5f; if (NetFoes.Remote) NetFoes.Soft(at); else /* NET-FOES */ { Fx.Hit(at, yaw, big, Fight.P.col); Sfx.Hit(big, at, "skirm", hp <= 0); }
            vel += new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * kb * (k.po > 0 ? .3f : 1) * .8f; if (hp <= 0 && !NetFoes.Holds(this) /* NET-FOES */) { Die(); return true; } bool fights = k.at.Length > 0 && (k.ag > 0 || k.co > 0); if (fights) { Anger(); foreach (var f in Fight.Foes) { var o = f as Animal; if (o != null && o != this && o.k == k && k.ag > 0 && (o.pos - pos).magnitude < 15) o.Anger(); } } else Scare();
            if (k.po > 0) { if (!Fight.Served) poise -= dmg * (big ? 1.4f : 1); if (poise <= 0) { poise = k.po; Stun(1.1f); } } else if (big || st != "swing") { st = "hurt"; t = 0; dur = big ? .5f : .28f; now = null; jumpH = 0; } return true;
        }
        public void Anger() { if (mode == "hunt" || !Alive) return; mode = "hunt"; cool = UnityEngine.Random.Range(.2f, .9f); leash = 0; quiet = 0; noise = Fight.P.pos; /* HEAR */ Cry(); }
        // HEAR: one that hunts by sound knows only where it heard the hero last
        Vector3 noise; float quiet; void Listen(Hero P, float D, float dt) { if (HearingCore.Hears(k.ear, Hearing.Loud, D, r)) { noise = P.pos; quiet = 0; } else quiet += dt; }
        /// for the sight of sounds (Hearing.cs): dug in, its body, and where it means to go
        public bool Buried { get { return under; } } public Transform Root { get { return q != null ? q.root : body != null ? body.root : null; } } public Vector3 Next { get { if (now != null || wait > 0 && mode == "home") return pos + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); if (mode == "hunt") return k.ear > 0 && !NetFoes.Led(this) ? noise : Fight.P.pos; if (mode == "flee") return pos * 2 - Fight.P.pos; return mode == "back" ? den.c : goal; } }
        void Scare() { if (mode == "flee") return; mode = "flee"; tired = 9; Fx.Dust(pos, 5, 2, .5f); }
        void Cry() { if (Fight.T < cry) return; cry = Fight.T + 7; if (k.h > 1.3f && k.at.Length > 0) Sfx.Play("roar", .55f, k.h > 2 ? .85f : 1.25f, pos); }
        // beaten for a chapter in which it lives on: 1 gets up and trots off, 2 lies down and sleeps for a while
        int soft; void Off_(float A, float dt) { if (dead > 9) { Remove(); return; } Turn(A + Mathf.PI, 2.5f, dt); speed = Mathf.Lerp(speed, dead < 1 ? 0 : k.v * .6f, 1 - Mathf.Exp(-3 * dt)); pos += new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * speed * dt; Game.I.Keep(ref pos); q.pitch = Mathf.Lerp(q.pitch, Wild.Tilt(pos, a).eulerAngles.x, 1 - Mathf.Exp(-14 * dt)); if (Mathf.Abs(q.pitch) > 180) q.pitch = 0; q.nod = Mathf.Lerp(q.nod, .35f, 1 - Mathf.Exp(-4 * dt)); q.Flash(0, Color.white); q.Tick(pos, a, speed, dt); }
        void Die() { soft = q == null ? 0 : Quests.Soft(k.n); st = "die"; t = 0; hp = 0; now = null; jumpH = 0; mode = "dead"; if (Fight.Lock == this) Fight.Lock = null; Fight.Stop(.05f); if (q != null && soft != 1) q.Set("die"); Wild.Pay(den, this); }
        void Turn(float A, float s, float dt) { a += Mathf.Clamp(Mathf.DeltaAngle(a * Mathf.Rad2Deg, A * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-s * dt)), -7 * dt, 7 * dt); }
        static float Yaw(Vector3 d) { return Mathf.Atan2(d.x, d.z); }
        public override void Tick(float dt)
        {
            var P = Fight.P; clock += dt; t += dt; flash -= dt; float slow = slowUntil > Fight.T ? 1 - slowBy : 1; if (burnT > 0 && Alive) { burnT -= dt; burnN -= dt; if (burnN <= 0) { burnN = .5f; WarlockWays.Ember(this); Fight.Soft(() => Hurt(burnD * .5f * Hero.Hard, a + Mathf.PI, 0, 0, false)); } } var to = P.pos - pos; Jerry.Lure(this, ref to); /* JERRY */ to.y = 0; float D = Mathf.Max(.01f, to.magnitude), A = Yaw(to), v = 0, pitch = 0, nod = 0; if (k.po > 0 && st != "stun") poise = Mathf.Min(k.po, poise + k.po * .04f * dt); bool blind = P.down || Steed.Reins && D > 6; /* TWO: who fights from behind the saddle is seen as if he stood there */
            if (k.ear > 0) Listen(P, D, dt); /* HEAR */ if (st == "die") { dead += dt; if (soft == 1) { Off_(A, dt); return; } if (soft == 2 && Mathf.Repeat(dead, 3.2f) < dt) Fx.Bits(Nose(), 3, new Color(.9f, .95f, 1), .3f, -.3f, 1.4f, .05f); if (dead > (soft == 2 ? 80 : 5.2f)) { Remove(); return; } }
            else if (st == "stun" || st == "hurt") { nod = st == "stun" ? .35f : -.25f * Mathf.Clamp01(1 - t / dur); if (t > dur) { st = "move"; t = 0; if (mode == "home") mode = "hunt"; } if (st == "stun" && UnityEngine.Random.value < dt * 10) Fx.Burst(pos + Vector3.up * k.h, 1, Fx.Gold, 1.5f, 1); }
            else if (now != null)
            {
                float w = now.w + .12f; if (st == "wind")
                {
                    if (t < w - .14f) Turn(k.ear > 0 && !NetFoes.Led(this) ? Yaw(noise - pos) : A, 6, dt); /* HEAR */ nod = -.28f * Mathf.Clamp01(t / w * 1.6f); pitch = -5 * Mathf.Clamp01(t / w * 1.6f); if (now.ln > 0) { var g = pos + Vector3.up * .1f; var f = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); Fx.Flat(g, g + f * now.ln * Mathf.Clamp01(t / w), k.r + .15f, Fx.Fire, .12f, .3f, false); if (UnityEngine.Random.value < dt * 14) Fx.Dust(pos - f * k.r, 2, 1.5f, .5f); } if (now.ring > 0) Fx.Ring(pos + Vector3.up * .1f, now.R * Mathf.Clamp01(t / w) - .15f, now.R * Mathf.Clamp01(t / w), Fx.Gold, 0, .5f);
                    if (!warnedA && t > w - .30f) { warnedA = true; Fx.Flash(Nose(), .55f + k.h * .3f, now.un > 0 ? Fx.Gold : new Color(1, .35f, .3f)); Sfx.Play(now.un > 0 ? "warnun" : "warn", .8f, 1, pos); } if (t >= w) { t = 0; st = "swing"; hit = 0; Sfx.Play("whoosh", .8f, 1.1f, pos); }
                }
                else if (st == "swing")
                {
                    float u = t / now.d; v = 0; pos += new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (D < r + .5f && now.ln <= 0 ? 0 : now.mv) * dt * (now.ln > 0 ? 1 : Mathf.Clamp01(1.4f - u)); if (now.ln > 0 && now.hi <= 0) v = now.mv; if (now.hi > 0) { jumpH = now.hi * 4 * u * (1 - u); pitch = Mathf.Lerp(-22, 18, u); } nod = Mathf.Sin(Mathf.Clamp01(u * 1.3f) * Mathf.PI) * (now.ring > 0 ? .1f : .55f); if (now.ring > 0) { pitch = u < .25f ? -26 * Mathf.Sin(u / .25f * Mathf.PI) : 0; if (hit == 0 && t > now.h0) { hit = 1; Fx.Shock(pos, now.R, Fx.Gold, .5f); Fx.Dust(pos, 14, 5, .9f); Sfx.Play("boom", .8f, 1, pos); Fight.Shake(.4f); if (D < now.R + .3f && P.height < .45f) P.TakeHit(now.dm * Zones.Blow(k), pos, true, this, true); } }
                    for (int i = hit * 2; i + 1 < now.h.Length && now.ring == 0; i += 2) if (t >= now.h[i] && t < now.h[i + 1] && D < r + now.R + .1f && P.height < k.h + .3f && Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, A * Mathf.Rad2Deg)) * Mathf.Deg2Rad < now.a / 2 + .2f) { hit = i / 2 + 1; P.TakeHit(now.dm * Zones.Blow(k), pos, now.un > 0, this, now.big > 0); Wild.Stir(); if (now == null) break; } if (now != null && t >= now.d) { t = 0; st = "rec"; jumpH = 0; }
                }
                else { if (t > now.rc) { st = "move"; t = 0; now = null; cool = UnityEngine.Random.Range(.6f, 1.8f); } }
            }
            else if (under) { v = 0; Turn(A, 2, dt); } else if (NetFoes.Led(this)) v = NetFoes.Walk(this, !blind && D < Sees(P)); /* NET-FOES */ else Think(P, to, D, A, blind, dt, ref v);
            speed = Mathf.Lerp(speed, v * slow, 1 - Mathf.Exp(-5 * dt)); if (st == "move" && speed > .05f) pos += new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * speed * dt; pos += new Vector3(vel.x, 0, vel.z) * dt; vel *= Mathf.Exp(-6 * dt);
            foreach (var o in Fight.Foes) if (o != this && o.Alive) { var g = pos - o.pos; g.y = 0; float m = g.magnitude, w = r + o.r + .15f; if (m < w && m > .01f) pos += g / m * (w - m) * .3f; } var keep = pos; Game.I.Keep(ref keep); if (mode == "flee" && (keep - pos).sqrMagnitude > .0004f) a += dt * 2.4f; pos = new Vector3(keep.x, Mathf.Lerp(pos.y, keep.y, 1 - Mathf.Exp(-12 * dt)), keep.z);
            var draw = pos + Vector3.up * (jumpH - Mathf.Max(0, dead - (soft == 2 ? 78.4f : 3.6f)) * k.h * .5f) + (flash > 0 ? UnityEngine.Random.insideUnitSphere * .03f : Vector3.zero); if (hen != null) { hen.Tick(draw, a, speed, mode == "flee", st == "die" ? Mathf.Clamp01(dead * 3) : 0, eats > 0 || wait > 0, dt); return; } if (body != null) { body.Flash(flash > 0 ? .6f : 0, Color.white); body.Tick(draw, a, st == "die" ? 0 : speed, dt, st, now, t); return; } q.pitch = Mathf.Lerp(q.pitch, pitch + Wild.Tilt(pos, a).eulerAngles.x, 1 - Mathf.Exp(-14 * dt)); if (Mathf.Abs(q.pitch) > 180) q.pitch = 0; q.nod = Mathf.Lerp(q.nod, nod, 1 - Mathf.Exp(-16 * dt)); q.Flash(flash > 0 ? .6f : 0, Color.white); q.Tick(draw, a, st == "die" ? 0 : speed, dt);
        }
        Vector3 Nose() { return pos + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (r + .3f * k.h) + Vector3.up * k.h * .75f; }
        void Think(Hero P, Vector3 to, float D, float A, bool blind, float dt, ref float v)
        {
            cool -= dt; if (mode == "hunt")
            {
                if (k.ear > 0) { if (quiet > HearingCore.GiveUp) { mode = "back"; return; } to = noise - pos; to.y = 0; D = Mathf.Max(.01f, to.magnitude); if (D > .3f) A = Yaw(to); else A = a; } // HEAR
                Wild.Fought = Mathf.Max(Wild.Fought, Fight.T - 8); leash = D > (Cave.Maze ? 46 : 24) || (pos - den.c).magnitude > 46 ? leash + dt : 0; if (P.down || leash > 2.5f || Steed.Reins /* TWO */ && D > 16) { mode = "back"; return; } int busy = 0; foreach (var f in Fight.Foes) { var o = f as Animal; if (f.atk != null || o != null && o.now != null) busy++; } float near = r + 1.1f; if (cool <= 0 && busy < 2) { var L = new List<WildAt>(); foreach (var b in k.at) if (D < (b.ln > 0 ? b.ln : r + b.R + .5f) && (b.ln <= 0 || D > 2.6f)) L.Add(b); BossParts.Pick(this, L); /* PART */ if (L.Count > 0) { now = L[UnityEngine.Random.Range(0, L.Count)]; st = "wind"; t = 0; warnedA = false; hit = 0; v = 0; return; } }
                if (D > near + (cool > .5f ? 1.6f : 0)) { v = D > 7 ? k.v : k.v * .62f; Turn(A + (cool > .5f ? .5f * Mathf.Sin(clock * .7f + r * 9) : 0), 7, dt); } else { v = 0; Turn(A, 5, dt); } return;
            }
            if (mode == "flee") { tired -= dt; if (k.co > 0 && k.at.Length > 0 && D < r + 1.1f && tired < 7) { Anger(); return; } v = k.v * (tired < 9 - k.tr ? .62f : 1); Turn(A + Mathf.PI + .45f * Mathf.Sin(clock * 2.2f), 5, dt); if (tired <= 0 && D > 12 || D > k.fs + 8) { mode = "back"; wait = 2; } return; }
            if (mode == "back") { var h = den.c - pos; h.y = 0; hp = Mathf.Min(max, hp + max * .12f * dt); if (h.magnitude < k.rm) { mode = "home"; goal = pos; wait = 3; return; } v = Mathf.Min(k.v * .5f, 3.4f); Turn(Yaw(h), 4, dt); if (D < Sees(P) && !blind) Notice(P, D); return; }
            // at home: a few steps, a mouthful of grass, a look round
            if (!blind && D < Sees(P)) { Notice(P, D); if (mode != "home") return; } if (eats > 0) { eats -= dt; if (q != null) q.Set("graze"); Turn(A, 3, dt); return; } var g = goal - pos; g.y = 0; if (wait > 0) { wait -= dt; if (q != null && wait < .1f) q.Set("idle"); if (wait <= 0) { goal = den.c + Quaternion.Euler(0, UnityEngine.Random.value * 360, 0) * Vector3.forward * k.rm * Mathf.Sqrt(UnityEngine.Random.value); tired = 14; } return; } tired -= dt; if (g.magnitude < .6f || tired < 0) { wait = UnityEngine.Random.Range(3f, k.wd * .7f); if (q != null) q.Set(UnityEngine.Random.value < .65f ? "graze" : "idle"); return; } v = k.wv; Turn(Yaw(g), 2.4f, dt);
        }
        float Sees(Hero P) { if (k.ear > 0) return HearingCore.Hears(k.ear, Hearing.Loud, new Vector2(P.pos.x - pos.x, P.pos.z - pos.z).magnitude, r) ? 1e9f : 0; /* HEAR */ bool soft = P.speed < 2.6f && P.height <= 0 && !Steed.Behind; /* TWO: nobody sneaks on a horse */ return HearingCore.Further(Hearing.Loud) /* HEAR */ * (k.ag > 0 ? k.ag * (soft ? .75f : 1) * (P.level > k.lv + 6 ? .5f : 1) : k.sh * (trust > 0 ? .15f : soft ? .28f : 1)); }
        void Notice(Hero P, float D) { if (k.ag > 0) { Anger(); return; } if (k.sh > 0) Scare(); }
        public void Feed() { trust++; eats = 3.2f; wait = 4; Fx.Burst(pos + Vector3.up * (k.h + .2f), 6, new Color(1, .6f, .7f), 1.2f, -1, .9f); Sfx.Play("gulp", .5f); }
    }

    // a meadow grouse: too small for a skeleton
    public class Hen
    {
        readonly Transform root, body, head, wl, wr, legs; float t = UnityEngine.Random.value * 9, fly; static Mesh B, H, W, L;
        public Hen() { if (!B) { var c = new Wild.Clay(); c.Ball(new Vector3(0, .24f, 0), new Vector3(.12f, .115f, .19f), "#e2c394", "#9a6238", .02f); c.Ball(new Vector3(0, .29f, -.20f), new Vector3(.075f, .035f, .15f), "#6b4630", "#a9713f", .05f, 4); c.Ball(new Vector3(0, .31f, .10f), new Vector3(.07f, .11f, .07f), "#ecd6ac", "#a9713f"); B = c.Made("grouse"); c = new Wild.Clay(); c.Ball(Vector3.zero, new Vector3(.055f, .058f, .065f), "#c58a52", "#a9713f"); c.Turn(new[] { .024f, 0, .016f, .03f, .001f, .06f }, 6, Matrix4x4.TRS(new Vector3(0, -.005f, .055f), Quaternion.Euler(100, 0, 0), Vector3.one), "#3a2a26"); foreach (int s in new[] { -1, 1 }) { c.Ball(new Vector3(s * .046f, .012f, .028f), Vector3.one * .012f, "#1c1420", null, 0, 1, 6); c.Ball(new Vector3(s * .036f, .044f, .02f), new Vector3(.02f, .012f, .028f), "#e0483a", "#ff7a5c", 0, 1, 6); } H = c.Made("grouse head"); c = new Wild.Clay(); c.Ball(new Vector3(.03f, -.02f, -.03f), new Vector3(.03f, .075f, .15f), "#6b4630", "#c08850", .05f, 6); W = c.Made("grouse wing"); c = new Wild.Clay(); foreach (int s in new[] { -1, 1 }) c.Turn(new[] { .03f, 0, .010f, .02f, .009f, .16f }, 6, Matrix4x4.Translate(new Vector3(s * .045f, 0, 0)), "#8a6a4a"); L = c.Made("grouse legs"); } root = new GameObject("Meadow grouse").transform; body = Make(B, root); head = Make(H, body); wl = Make(W, body); wr = Make(W, body); legs = Make(L, root); wr.localScale = new Vector3(-1, 1, 1); }
        static Transform Make(Mesh m, Transform up) { var g = new GameObject(m.name); g.transform.SetParent(up, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Actor; return g.transform; }
        public void Tick(Vector3 at, float a, float v, bool flee, float dead, bool peck, float dt) { t += dt; fly = Mathf.Lerp(fly, flee && dead <= 0 ? 1 : 0, 1 - Mathf.Exp(-3 * dt)); root.position = at + Vector3.up * fly * (1.5f + .2f * Mathf.Sin(t * 3)); root.rotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, dead * 86); body.localRotation = Quaternion.Euler(peck && v < .1f && Mathf.Sin(t * .9f) > .2f ? 24 : fly * -14, 0, 0); body.localPosition = Vector3.up * .02f * Mathf.Abs(Mathf.Sin(t * 9)) * Mathf.Clamp01(v); head.localPosition = new Vector3(0, .42f, .15f + .02f * Mathf.Sin(t * 9) * Mathf.Clamp01(v)); head.localRotation = Quaternion.Euler(peck && Mathf.Sin(t * .9f) > .2f ? 30 + 25 * Mathf.Sin(t * 8) : 0, 25 * Mathf.Sin(t * 1.1f) * (1 - fly), 0); float f = fly * (55 + 60 * Mathf.Sin(t * 34)); wl.localPosition = new Vector3(.10f, .28f, .02f); wr.localPosition = new Vector3(-.10f, .28f, .02f); wl.localRotation = Quaternion.Euler(0, 0, f); wr.localRotation = Quaternion.Euler(0, 0, -f); legs.localScale = new Vector3(1, 1 - .6f * fly, 1); }
        public void Destroy() { if (root) UnityEngine.Object.Destroy(root.gameObject); }
    }

    // ---- a goblin: the blows of the Spire's fighters, a home to guard ----
    public class Gob : Foe
    {
        readonly WildK k; readonly Den den; bool angry; public override int Lv { get { return k.lv; } } Vector3 goal; float wait, leash; float[] me; public override bool Hunting { get { return angry && Alive; } } static readonly Dictionary<string, KindD> shapes = new Dictionary<string, KindD>();
        static KindD Shape(WildK k) { KindD d; if (shapes.TryGetValue(k.n, out d) && d != null) return d; d = JsonUtility.FromJson<KindD>(JsonUtility.ToJson(DB.Kinds[k.m == "g4" ? "caster" : k.m == "g2" ? "skirm" : "grunt"])); d.s = k.h / 1.78f; d.r = k.r; d.sp = k.v * .78f; if (k.m == "g2") d.twin = 0; return shapes[k.n] = d; }
        public Gob(Den d, Vector3 at) : base(d.k.m == "g4" ? "caster" : d.k.m == "g2" ? "skirm" : "grunt", Shape(d.k), at, Skin(d.k)) { den = d; k = d.k; hp = max = k.hp * Life; name = k.n; power = 1; a = UnityEngine.Random.value * 6.28f; goal = pos; wait = UnityEngine.Random.Range(1f, 5f); st = "move"; if ((at - d.c).magnitude > k.rm + 3) { goal = d.c; wait = 0; a = Mathf.Atan2(d.c.x - at.x, d.c.z - at.z); } paid = () => Wild.Pay(den, this); if (k.coat != null && rig.beast != null && !Own(k)) rig.Coat(Looks.Hex(k.coat), .55f); }
        // those of the great tower have bodies of their own
        static readonly string[] Named = { "Goblin runt", "tw_runt", "Tunnel digger", "tw_digger", "Goblin knifer", "tw_knifer", "Goblin firepot", "tw_firepot", "Goblin hexer", "tw_hexer", "Goblin doorward", "tw_doorward", "Chained brute", "tw_brute" };
        static bool Own(WildK k) { return Array.IndexOf(Named, k.n) >= 0; } static string Skin(WildK k) { int i = Array.IndexOf(Named, k.n); return i >= 0 ? Named[i + 1] : k.m == "g3" ? "bruiser" : "goblin"; }
        public void Come() { Anger(); } public Vector3 Next { get { return angry ? Fight.P.pos : wait > 0 ? pos + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) : goal; } } // HEAR
        void Anger() { if (angry) return; angry = true; leash = 0; Settle(UnityEngine.Random.Range(.3f, 1.1f)); Sfx.Play("roar", .45f, k.m == "g3" ? 1.1f : 1.5f, pos); Pops.Say(pos + Vector3.up * (k.h + .5f), "!", Pops.Bad); }
        public override bool Hurt(float dmg, float yaw, float kb, float lift, bool big) { Wild.Stir(); Call(); if (k.m == "g3") { kb *= .4f; lift *= .3f; big = big && UnityEngine.Random.value < .4f; } return base.Hurt(dmg, yaw, kb, lift, big); }
        void Call() { Anger(); foreach (var f in Fight.Foes) { var o = f as Gob; if (o != null && (o.pos - pos).magnitude < 13 && Cave.See(o.pos, pos)) o.Anger(); } }
        public override void Tick(float dt)
        {
            power = Zones.Blow(k) * (k.m == "g3" ? 1.5f : 1.05f); var P = Fight.P; var to = P.pos - pos; to.y = 0; float D = to.magnitude; if (!angry && Alive && !P.down && !(Steed.Reins /* TWO */ && D > 9) && (D < k.ag * (P.speed < 2.6f && !Steed.Behind /* TWO */ ? .7f : 1) * HearingCore.Further(Hearing.Loud) && Cave.See(pos, P.pos) || D < HearingCore.Through(k.ag, Hearing.Loud) /* HEAR: also through a wall */)) { if (NetFoes.Led(this)) NetFoes.Want(this); else /* NET-FOES */ Call(); }
            if (NetFoes.Led(this)) { angry = NetFoes.Angry(this, angry); base.Tick(dt); return; } // NET-FOES: somebody else's game runs its mind
            if (angry || !Alive || st != "move") { if (angry) { Wild.Fought = Mathf.Max(Wild.Fought, Fight.T - 8); leash = D > 24 || (pos - den.c).magnitude > (Cave.Maze ? 75 : 42) ? leash + dt : 0; if ((P.down || leash > 3) && st == "move") { angry = false; goal = den.c; wait = 0; } } base.Tick(dt); return; }
            clock += dt; hp = Mathf.Min(max, hp + max * .1f * dt); var g = goal - pos; g.y = 0; float v = 0; if (wait > 0) { wait -= dt; if (wait <= 0) goal = den.c + Quaternion.Euler(0, UnityEngine.Random.value * 360, 0) * Vector3.forward * k.rm * Mathf.Sqrt(UnityEngine.Random.value); } else if (g.magnitude < .5f || (tetherT += dt) > 14) { tetherT = 0; wait = UnityEngine.Random.Range(3f, 9f); } else { v = (pos - den.c).magnitude > k.rm + 6 ? 2.6f : k.wv; a += Mathf.DeltaAngle(a * Mathf.Rad2Deg, Mathf.Atan2(g.x, g.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-4 * dt)); pos += new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * v * dt; } Idle(v, dt);
        }
        float tetherT;
    }

    // ---- one of the townspeople, standing or walking ----
    public class Person
    {
        public Rig rig; public Vector3 p; public float a, sp; readonly float seed; readonly bool fem; bool drest; public static readonly float[] Rest = { 0, .02f, 0, 0, .02f, 0, 0, 0, 0, 0, .05f, 0, -.14f, -.2f, .05f, 0, .14f, -.22f, 0, 0, -.05f, 0, 0, 0, .05f, 0, 1.45f, 0, 0 };
        // everything that chance decides about somebody of this name, always the same
        static Look Drawn(string who, bool fem, string trade, out float seed, out Garb.Plan plan)
        {
            int h = 17; foreach (char c in who) h = h * 31 + c; var R = new System.Random(h); seed = (float)R.NextDouble() * 9; string cls = "healer"; var L = Looks.Fresh(cls, fem).Copy(); L.skin = Looks.Hex(Looks.Skins[R.Next(7)]); L.hair = L.tip = Looks.Hex(Looks.Hairs[R.Next(9)]); L.eye = Looks.Hex(Looks.Eyes[R.Next(6)]); int[] s = fem ? new[] { 2, 3, 4, 5, 7, 8 } : new[] { 0, 1, 1, 5, 8 }; L.style = s[R.Next(s.Length)]; L.hat = 0; L.height = (float)R.NextDouble() * 1.2f - .6f; L.fat = (float)R.NextDouble() * .7f; L.eyes = R.Next(4); L.brows = R.Next(4); plan = Garb.Pick(R, fem, trade); return L;
        }
        /// what chance gives somebody of this name (Alikes.cs)
        public static void Given(string who, bool fem, string trade, out string wear, out Look look) { float s; Garb.Plan q; look = Drawn(who, fem, trade, out s, out q); wear = Rig.Chance(who, q); }
        /// are the clothes at hand? Asked before somebody is made, so that the game does not stop for them
        public static bool Ready(string who, bool fem, string trade) { float s; Garb.Plan q; Drawn(who, fem, trade, out s, out q); return WearData.Warm(Rig.Tailor(who, q), fem); }
        public Person(string who, bool fem, string trade, Vector3 at, float yaw, Action<Look> dress = null)
        {
            Garb.Plan plan; var L = Drawn(who, fem, trade, out seed, out plan); this.fem = fem; p = at; a = yaw; string cls = "healer";
            if (dress != null) dress(L); rig = new Rig(who, 1, 1, Rest); rig.Planned(plan); rig.WearSoon(cls, fem, L, plan); rig.Armed(false); rig.cls = cls; Array.Copy(Rest, rig.cur, 29);
        }
        public void Tick(float dt, bool talk = false)
        {
            if (rig.Fitting()) { rig.root.gameObject.SetActive(false); return; } if (!rig.root.gameObject.activeSelf) { rig.root.gameObject.SetActive(true); rig.Still(); } float T = Time.time; float[] o; if (sp > .15f) { o = rig.StrideOwn(Rest, sp, dt); rig.Free = rig.Steps = true; } else { o = rig.Own(Rest); /* Otto 4/07: both on the figure's own sheet, not a new one in every picture; o goes to Set below and nowhere else */ float s = Mathf.Sin(T * 1.6f + seed), slow = Mathf.Sin(T * .37f + seed), g = talk ? .5f + .5f * Mathf.Sin(T * 1.3f + seed) : 0; /* the hands speak only with the mouth; else the recorded ease */ rig.Steps = true; rig.Free = !talk; o[4] += .02f * s; o[8] = slow * (talk ? .08f : .3f); o[0] = -.006f * (1 + s); o[3] = .03f * slow; o[6] = -.03f * slow; o[10] = Mathf.Lerp(o[10], -.7f, g); o[13] = Mathf.Lerp(o[13], -1.3f - .3f * Mathf.Sin(T * 3.1f), g); o[11] = .25f * g; } rig.Set(p, a, o, sp > .15f ? 20 : 8, dt); rig.After(dt);
        }
        /// in a pose that somebody else has worked out
        public void Pose(float[] o, float dt) { if (rig.Fitting()) { rig.root.gameObject.SetActive(false); return; } if (!rig.root.gameObject.activeSelf) { rig.root.gameObject.SetActive(true); rig.Still(); } rig.Set(p, a, o, 9, dt); rig.After(dt); }
        public void Face(Vector3 q, float dt, float k = 3) { float w = Mathf.Atan2(q.x - p.x, q.z - p.z); a += Mathf.DeltaAngle(a * Mathf.Rad2Deg, w * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-k * dt)); }
        /// after somebody, at a polite distance
        public void Follow(Vector3 to, float dt, float keep = 1.7f) { var d = to - p; d.y = 0; float m = d.magnitude; if (m > 45) { p = to - d / m * 3; m = 3; } float v = m > keep ? Mathf.Clamp((m - keep) * 2.2f, .9f, 7.4f) : 0; sp = Mathf.Lerp(sp, v, 1 - Mathf.Exp(-6 * dt)); if (sp > .15f) { Face(to, dt, 8); p += new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * sp * dt; } Game.I.Keep(ref p); }
        public void Destroy() { rig.Destroy(); }
    }

    // ---- those who give quests: they stand where they always stood ----
    public static class Giver
    {
        class One { public GiverD d; public Vector3 p; public float yaw; public Person who; } static readonly List<One> all = new List<One>(); static float wait; static readonly HashSet<string> women = new HashSet<string> { "Mirrorkeeper Ilse", "Huntmaster Dagny", "Herbwife Oda", "Smith Halda", "Stablehand Juno", "Old Caro", "Keeper Tansy", "Reeve Sunniva", "Lampkeeper Ysra" }; static readonly Dictionary<string, string> trades = new Dictionary<string, string> { { "Smith Halda", "smith" }, { "Cook Bertil", "bakery" }, { "Tanner Roke", "tanner" }, { "Herbwife Oda", "alchemist" }, { "Stablehand Juno", "mounts" }, { "Smoker Torvald", "bakery" } };
        /// how somebody who gives quests looks, for the choice of the others (Alikes.cs)
        public static Alikes.Man Seen(GiverD d) { string w; Look l; Person.Given(d.n, women.Contains(d.n) || d.fem > 0, trades.ContainsKey(d.n) ? trades[d.n] : null, out w, out l); return new Alikes.Man { n = d.n, fem = women.Contains(d.n) || d.fem > 0, wear = w, hair = Towns.Hue(l.hair), style = l.style, x0 = d.x, x1 = d.x, z0 = d.z, z1 = d.z }; }
        static Person Make(GiverD d, Vector3 p, float yaw) { return new Person(d.n, women.Contains(d.n) || d.fem > 0, trades.ContainsKey(d.n) ? trades[d.n] : null, p, yaw); }
        /// the same person once more, far below the world, to be photographed (Faces)
        public static Person Likeness(GiverD d) { return Make(d, new Vector3(0, -900, 0), 0); }
        public static void Reset() { all.Clear(); wait = 1; }
        /// how many who should stand near the hero are not there yet (Loading)
        public static int Left() { int n = 0; var P = Fight.P; if (P == null || !Menus.On || Inside.On || Cave.On || Game.Now != Mode.City) return 0; foreach (var o in all) if ((P.pos - o.p).magnitude < 46 && (o.who == null || !o.who.rig.Dressed)) n++; return n; }
        // away from the city nobody of them stands about
        public static void Hide() { foreach (var o in all) if (o.who != null) { o.who.Destroy(); o.who = null; } }
        public static Vector3 Place(GiverD g) { var p = new Vector3(g.x, 0, g.z); foreach (var d in Inside.Doors) { var v = p - d.Key; v.y = 0; if (v.magnitude < 2.6f /* Aksel stood 2.31 m before Threshing House, and "Speak" hid "Enter" */) { var s = new Vector3(d.Value.z, 0, -d.Value.x); bool horses = g.n == "Stablehand Juno"; p = d.Key + d.Value * (horses ? 4.7f : 1.0f) + s * (Vector3.Dot(v, s) >= 0 ? 1 : -1) * (horses ? 1.5f : 2.1f); } } Game.I.Keep(ref p); return p; }
        public static void Tick(float dt)
        {
            if (!Menus.On) return; MD.Load(); if (all.Count == 0) foreach (var g in MD.F.givers) { var p = Place(g); var o = new One { d = g, p = p }; float cz = p.z > 60 ? 92 : 0; var to = new Vector3(0, 0, cz) - p; if (p.z < -100) to = Vector3.back; o.yaw = Mathf.Atan2(to.x, to.z); all.Add(o); } var P = Fight.P; wait -= Loading.On ? 9 : Time.unscaledDeltaTime; bool street = !Inside.On && !Cave.On; foreach (var o in all)
            {
                float D = (P.pos - o.p).magnitude; if (o.who == null) { if (D < 46 && wait <= 0 && street && (D < 8 || Calm.Newcomer()) /* Juno: Calm.cs */) { wait = .35f; o.who = Make(o.d, o.p, o.yaw); } continue; } if (D > 70 || !street && D > 30) { o.who.Destroy(); o.who = null; continue; } if (!street) { o.who.rig.root.gameObject.SetActive(false); continue; } bool near = D < 4.5f; if (near) o.who.Face(P.pos, dt); else o.who.Face(o.p + new Vector3(Mathf.Sin(o.yaw), 0, Mathf.Cos(o.yaw)), dt, 1.5f); o.who.Tick(dt, near); var v = P.pos - o.p; v.y = 0; if (v.magnitude < .55f && v.magnitude > .01f && !Steed.Riding) P.pos = o.p + v.normalized * .55f + Vector3.up * (P.pos.y - o.p.y);
                // a mark over those who have something for the hero, or wait for a word
                if (D < 40) { var id = Quests.Mark(o.d); if (id > 0 && Quests.MarkMain(o.d)) Cine.Over(o.p + Vector3.up * (2.35f + .06f * Mathf.Sin(Time.time * 2.4f)), id == 2); else if (id > 0) { var top = o.p + Vector3.up * (2.35f + .06f * Mathf.Sin(Time.time * 2.4f)); if (id == 1) { Fx.Strip(top + Vector3.up * .12f, top + Vector3.up * .52f, .035f, .085f, Fx.Gold, 1, 1, false); Fx.Dot(top, .13f, Fx.Gold, 1, false); } else { for (int i = -1; i < 2; i++) Fx.Dot(top + Cam.C.transform.right * i * .17f + Vector3.up * .1f, .13f, Fx.Teal, 1, false); } Fx.Dot(top + Vector3.up * .2f, .8f, id == 1 ? Fx.Gold : Fx.Teal, .22f); } }
            }
        }
    }

    // ---- somebody in need: the running quest says who and where, and what stands round them has to be beaten first ----
    public static class Rescue
    {
        class Who { public string k, n, beast, prop; public float r, size = 1; public bool fem; public int hollow; /* so many hollow guards stand round (GateNight.cs) */ public string[] by, cry; public string ty, end; }
        static readonly Who[] All = {
            new Who { k = "farmer", n = "Farmer Emmer", r = 13, by = new[] { "Boar", "Boar", "Striped piglet" }, cry = new[] { "Over here! They will not let me go!", "Help! Boars!", "I only wanted my hat back!" }, ty = "You came! I can walk, if you go first.", end = "The gate. I never thought I would love a wall so much." },
            new Who { k = "appr", n = "Linnea", fem = true, r = 14, by = new[] { "Brown bear" }, cry = new[] { "Is somebody there?", "Please, quietly, it is close!", "Help me!" }, ty = "I twisted my foot. Slowly, please.", end = "I can smell the bakery. Thank you, truly." },
            new Who { k = "trader", n = "Merchant Halvard", r = 14, prop = "cage", by = new[] { "Red goblin", "Goblin spearman" }, cry = new[] { "Untie me! They are arguing about recipes!", "Hey! You with the face! Help!", "I have gold! Well, I had gold!" }, ty = "My feet are free. Lead on, I am right behind you.", end = "Roofs! Doors! I will never complain about prices again." },
            new Who { k = "lost", n = "the lost traveller", fem = true, r = 9, by = new string[0], cry = new[] { "Hello? Which way is the city?", "I have passed this tree twice." }, ty = "Oh good, somebody who knows the way.", end = "So that is where they keep it. Thank you!" },
            new Who { k = "call", n = "Woodcutter Hale", r = 14, by = new[] { "Grey wolf", "Grey wolf", "Grey wolf" }, cry = new[] { "Up here! No, down here! Help!", "Wolves! More than two!", "My axe broke!" }, ty = "I owe you a tree. Let us go.", end = "Home. I will stay by the fire for a week." },
            new Who { k = "tilda", n = "Lamplighter Tilda", fem = true, r = 15, hollow = 3, by = new string[0], cry = new[] { "Up here! Do not look at them, look at the lamp!", "They only stand there! That is the worst of it!", "I have counted to nine thousand!" }, ty = "Are they gone? Then I am coming down. Hold the ladder.", end = "Home. Somebody has to light the road again. Tomorrow. No. Tonight." },
            new Who { k = "fawn", n = "the fawn", beast = "q4", r = 12, prop = "bush", by = new[] { "Boar", "Boar" } }, new Who { k = "pup", n = "the wolf pup", beast = "q9", size = .5f, r = 14, by = new[] { "Grey wolf", "Grey wolf" } }, new Who { k = "kit", n = "the fox kit", beast = "q8", size = .68f, r = 11, prop = "cage", by = new[] { "Red fox" } },
            new Who { k = "cub", n = "the bear cub", beast = "q11", size = .4f, r = 15, prop = "log", by = new[] { "Grey wolf", "Grey wolf" } }, new Who { k = "pig", n = "the piglet", beast = "q0", r = 12, prop = "mud", by = new[] { "Boar", "Boar" } } };
        static bool round; static string key = ""; static Vector3 at; static Person who; static Quad beast; static GameObject cage; static float ang, voice; static readonly Dictionary<string, Mesh> shapes = new Dictionary<string, Mesh>(); static readonly List<Den> guards = new List<Den>(); static int line;
        public static void Reset() { key = ""; who = null; beast = null; cage = null; shapes.Clear(); guards.Clear(); Runs.Clear(); }
        public static void Hide() { if (who != null) { who.Destroy(); who = null; } if (beast != null) { beast.Destroy(); beast = null; } if (cage) UnityEngine.Object.Destroy(cage); cage = null; key = ""; GateNight.Leave(); round = false; foreach (var d in guards) { if (d.f != null && d.f.Alive && !d.f.Hunting) { d.f.Remove(); Fight.Foes.Remove(d.f); d.f = null; } } guards.Clear(); Wild.Dens.RemoveAll(d => d.k == null || d.extra && (d.f == null || d.f.gone)); }
        static void Speak(Vector3 p, string s, float wait) { voice = wait; Pops.Say(p + Vector3.up * 2.2f, s, Pops.Good); Hearing.Voice(p); /* HEAR */ }
        public static void Tick(float dt)
        {
            GoalD g; string id = Quests.Need(out g); if (id == "") { if (key != "") Hide(); return; } var P = Fight.P; string n = g.w.Length > 0 ? g.w[0] : ""; var W = Array.Find(All, q => q.k == n); if (W == null) return; voice -= dt;
            if (key != id) { var had = who; var from = at; if (had != null && id.Substring(0, id.Length - 1) == key.Substring(0, key.Length - 1)) who = null; else had = null; Hide(); who = had; key = id; at = new Vector3(g.x, 0, g.z); at.y = Wild.Y(at.x, at.z); if (g.e == "free") Game.I.Keep(ref at); }
            if (g.e == "lead")
            {
                if (who == null) { var p = P.pos - P.Fwd * 2; Game.I.Keep(ref p); who = new Person(W.n, W.fem, null, p, P.a); } who.Follow(P.pos, dt); who.Tick(dt); if (new Vector2(g.x - who.p.x, g.z - who.p.z).magnitude < 13 && (P.pos - who.p).magnitude < 14) { Menus.Say(W.n[0] == 't' ? "She is safe" : W.n + " is safe"); Speak(who.p, string.IsNullOrEmpty(g.say) ? W.end : g.say, 5); Quests.Do("lead", n); } return;
            }
            float D = new Vector2(at.x - P.pos.x, at.z - P.pos.z).magnitude; if (D > 84) { if (who != null || beast != null) Hide(); return; }
            if (guards.Count == 0 && W.by.Length > 0) { int o = 0; foreach (var b in W.by) { var q = at + Quaternion.Euler(0, 40 + o++ * 125, 0) * Vector3.forward * 4.6f; Game.I.Keep(ref q); var k = Wild.Kind(b); if (k == null) continue; var d = new Den { k = Zones.Land(k, q), c = q, extra = true }; guards.Add(d); Wild.Dens.Add(d); Wild.Wake(d); } }
            if (W.hollow > 0 && !round && D < 30) { round = true; GateNight.Stand(at, W.hollow); }
            if (W.beast != null) { if (beast == null) { beast = new Quad(W.beast); beast.size *= W.size; ang = UnityEngine.Random.value * 6; Prop(W.prop); } beast.Tick(at + Vector3.up * (W.prop == "mud" ? -.12f : .02f), ang + .5f * Mathf.Sin(Time.time * .5f), 0, dt); }
            else { if (who == null) { who = new Person(W.n, W.fem, null, at, UnityEngine.Random.value * 6); Prop(W.prop); } who.Face(P.pos, dt, 2); who.Tick(dt, true); if (voice <= 0 && D < 40) Speak(who.p, W.cry[line++ % W.cry.Length], 6); }
            if (cage && D < 1.35f && D > .01f && !Steed.Riding && W.prop != "mud") { var v = P.pos - at; v.y = 0; P.pos = at + v.normalized * 1.35f; Game.I.Keep(ref P.pos); }
            Fx.Dot(at + Vector3.up * 2.7f, .5f + .08f * Mathf.Sin(Time.time * 3), Fx.Gold, .5f); if (D > 2.8f || Steed.Riding || P.down) return; bool clear = !GateNight.Near(at, W.r); foreach (var f in Fight.Foes) if (f.Alive && (f.Hunting || guards.Exists(d => d.f == f)) && (f.pos - at).magnitude < W.r) clear = false;
            Wild.Here = new Spot { p = at, r = 2.8f, say = clear ? "Free " + W.n : "Not while they are near", go = () =>
            {
                if (!clear) return; P.Bow = .55f; Fx.Burst(at + Vector3.up, 20, new Color(.75f, .55f, .35f), 4); Sfx.Play("metal", .8f); if (cage) UnityEngine.Object.Destroy(cage); cage = null; if (beast != null) { Runs.Add(new Run { q = beast, p = at, a = Mathf.Atan2(at.x - P.pos.x, at.z - P.pos.z) }); beast = null; } else Speak(who.p, W.ty, 8); Quests.Do("free", n);
            } };
        }
        class Run { public Quad q; public Vector3 p; public float a, t; } static readonly List<Run> Runs = new List<Run>();
        /// freed animals leap away
        public static void Away(float dt) { for (int i = Runs.Count - 1; i >= 0; i--) { var r = Runs[i]; r.t += dt; r.p += new Vector3(Mathf.Sin(r.a), 0, Mathf.Cos(r.a)) * 5 * dt; Game.I.Keep(ref r.p); r.q.Tick(r.p, r.a, 5, dt); if (r.t > 5) { r.q.Destroy(); Runs.RemoveAt(i); } } }
        static void Prop(string kind)
        {
            if (kind == null) return; Mesh m; if (!shapes.TryGetValue(kind, out m) || !m)
            {
                var c = new Wild.Clay(); if (kind == "cage") { float R = .95f, H = 1.95f; for (int i = 0; i < 14; i++) { float g = i * Mathf.PI * 2 / 14; c.Turn(new[] { .034f, 0, .042f, H * .5f, .034f, H }, 7, Matrix4x4.TRS(new Vector3(Mathf.Sin(g) * R, 0, Mathf.Cos(g) * R), Quaternion.Euler(Mathf.Cos(g) * -3, i * 20, Mathf.Sin(g) * 3), Vector3.one), "#5a3c2c", "#9a6c48", .1f, i + 1); } foreach (float y in new[] { .06f, H * .52f, H - .05f }) { int N = 28; for (int i = 0; i < N; i++) { float g = i * Mathf.PI * 2 / N; c.Turn(new[] { .036f, -.12f, .04f, 0, .036f, .12f }, 6, Matrix4x4.TRS(new Vector3(Mathf.Sin(g) * R, y, Mathf.Cos(g) * R), Quaternion.Euler(0, g * Mathf.Rad2Deg, 0) * Quaternion.Euler(0, 0, 90), Vector3.one), "#7a5238", "#b98553", .06f, i + 3); } } c.Ball(new Vector3(0, H * .52f, R + .05f), new Vector3(.09f, .11f, .05f), "#6f7488", "#c9cede"); }
                else if (kind == "bush") for (int i = 0; i < 26; i++) { float g = i * 2.4f, d = .75f + .35f * (i % 3) * .5f; var a = new Vector3(Mathf.Sin(g) * d, 0, Mathf.Cos(g) * d); c.Turn(new[] { .022f, 0, .028f, .35f, .018f, .75f, .004f, 1.1f }, 6, Matrix4x4.TRS(a, Quaternion.Euler(Mathf.Cos(g) * -48 + i % 5 * 5, g * 57, Mathf.Sin(g) * 48), Vector3.one), "#5b3b46", "#8f5d62", .2f, i + 1); if (i % 2 == 0) c.Ball(a * .8f + Vector3.up * (.35f + .1f * (i % 4)), new Vector3(.13f, .09f, .12f), "#3f6f4a", "#86b565", .3f, i + 5, 8); }
                else if (kind == "log") { c.Turn(new[] { .20f, -1.5f, .24f, -.6f, .22f, .4f, .17f, 1.5f }, 12, Matrix4x4.TRS(new Vector3(.25f, .55f, 0), Quaternion.Euler(78, 25, 0), Vector3.one), "#5f412f", "#94694a", .08f, 3); for (int i = 0; i < 5; i++) c.Turn(new[] { .05f, 0, .035f, .45f, .008f, .95f }, 7, Matrix4x4.TRS(new Vector3(.25f + .1f * i, .6f, -.6f + .4f * i), Quaternion.Euler(30 * (i % 3 - 1), 70 * i, 60 - 30 * i), Vector3.one), "#6d4a34", "#94694a", .1f, i); for (int i = 0; i < 9; i++) c.Ball(new Vector3(.3f + Mathf.Sin(i * 2.1f) * .9f, .75f + .2f * (i % 3), Mathf.Cos(i * 2.1f) * 1.1f), new Vector3(.34f, .2f, .3f), "#3f6f4a", "#8fbf6a", .28f, i + 3, 9); }
                else { c.Ball(new Vector3(0, -.02f, 0), new Vector3(1.35f, .07f, 1.2f), "#4a3328", "#7a5840", .06f, 3, 22); for (int i = 0; i < 9; i++) c.Ball(new Vector3(Mathf.Sin(i * .7f) * 1.25f, .02f, Mathf.Cos(i * .7f) * 1.12f), new Vector3(.24f, .09f, .2f), "#5b4030", "#8a664a", .2f, i + 2, 9); }
                m = shapes[kind] = c.Made(kind);
            }
            cage = new GameObject(kind); cage.transform.position = at; cage.AddComponent<MeshFilter>().sharedMesh = m; cage.AddComponent<MeshRenderer>().sharedMaterial = Mats.Actor;
        }
    }
}
