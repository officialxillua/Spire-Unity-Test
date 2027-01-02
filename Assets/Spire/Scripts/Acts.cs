// What the hero does while standing still: the emotes of the wheel (K), and fishing. The emotes were recorded from the browser game (Resources/SpireData/emotes.bytes), the fishing follows its rules
// (Resources/SpireData/fishing.bytes: the waters, the baits, 25 fish and eight poles).
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace SpireTest
{
    public static class Packed
    {
        public static byte[] Open(string file, out string head, out int body) { head = null; body = 0; var t = Resources.Load<TextAsset>(file); if (!t) return null; byte[] r; using (var m = new MemoryStream()) { using (var g = new GZipStream(new MemoryStream(t.bytes), CompressionMode.Decompress)) g.CopyTo(m); r = m.ToArray(); } Resources.UnloadAsset(t); int n = BitConverter.ToInt32(r, 0); head = Encoding.UTF8.GetString(r, 4, n); body = 4 + n; return r; }
    }

    public static class Acts
    {
        [Serializable] class ClipE { public string n; public float d; public int F, f, at; } [Serializable] class FileE { public float fps; public ClipE[] clips; } const int W = 33;
        static FileE file; static float[] data; static ClipE now; static float t, from; static readonly float[] a = new float[W], a2 = new float[W]; static string name = ""; static int beat;
        public static void Reset() { file = null; data = null; now = null; Angler.Reset(); Menus.Emote = Play; }
        public static bool On { get { return now != null || Angler.On || Giants.Helping /* GIANT */; } } public static string Name { get { return now != null ? name : Angler.On || Giants.Helping ? "Fishing" : ""; } }
        static bool Load() { if (file != null) return data != null; string h; int o; var r = Packed.Open("SpireData/emotes", out h, out o); if (r == null) { file = new FileE { clips = new ClipE[0] }; return false; } file = JsonUtility.FromJson<FileE>(h); data = new float[(r.Length - o) / 4]; Buffer.BlockCopy(r, o, data, 0, data.Length * 4); return true; }
        public static void Play(string n)
        {
            var P = Fight.P; if (P == null || P.down || !P.peace && !Wild.On || Steed.Riding || P.height > 0 || Fight.Foes.Exists(f => f.Hunting) || !Load()) return; var c = Array.Find(file.clips, q => q.n == n && q.F == (P.female ? 1 : 0)); if (c == null) return; if (n == "Toss coin") { if (Bag.Me.m < 1) { Menus.Say("You have no marks to toss"); return; } Bag.Marks(-1, false); } Angler.Stop(); P.drawn = false; P.peace = true; now = c; name = n; t = 0; beat = -1; from = 0; if (Folk.Sitting == null) P.a = Cam.Yaw + Mathf.PI; else now = null;
        }
        public static void Stop() { now = null; Angler.Stop(); Giants.LetGo(); /* GIANT */ }
        /// the pose while something goes on. False: the hero moves by himself
        public static bool Body(Hero me, Vector3 d, float dt, out float[] pose, out float rate, out Vector3 off)
        {
            pose = null; rate = 16; off = Vector3.zero; if (now == null && !Angler.On && !Giants.Helping /* GIANT */) return false; if (d.magnitude > .3f || !me.peace || me.down || me.height > 0 || Steed.Riding || Game.Now == Mode.Spire) { Stop(); return false; } if (Angler.On) return Angler.Body(me, dt, out pose, out rate); if (Giants.Helping) return Giants.Body(me, dt, out pose, out rate); // GIANT: the hands on somebody else's line
            t += dt; float len = (now.f - 1) / file.fps; if (now.d > 0 && t >= now.d) { now = null; return false; } float at = t; bool dance = now.n == "Dance"; if (now.d <= 0) { if (dance) at = t % len; else if (t > len - 1) { float lo = 3, k = len - lo - 1; at = lo + (t - lo) % k; } }
            Read(now, at, a); if (now.d <= 0 && !dance && t > 3) { float lo = 3, k = len - lo - 1, u = (at - lo) / 1f; if (u < 1 && t > len - 1) { Read(now, at + k, a2); u = u * u * (3 - 2 * u); for (int i = 0; i < W; i++) a[i] = Mathf.Lerp(a2[i], a[i], u); } }
            pose = new float[29]; Array.Copy(a, pose, 29); var f = me.Fwd; off = new Vector3(f.z, 0, -f.x) * -a[29] + f * a[30] + Vector3.up * a[31]; rate = t < .2f ? 16 : 34; Extra(me, dt); return true;
        }
        static void Read(ClipE c, float s, float[] o) { float x = Mathf.Clamp(s * file.fps, 0, c.f - 1.001f); int i = (int)x; float u = x - i; int A = c.at + i * W, B = A + W; for (int k = 0; k < W; k++) { float p = data[A + k], q = data[B + k]; if (k < 29 && Mathf.Abs(q - p) > 3) q += p > q ? Mathf.PI * 2 : -Mathf.PI * 2; o[k] = p + (q - p) * u; } }
        // a little light and noise with it
        static readonly Color[] Conf = { new Color(1, .42f, .35f), new Color(1, .8f, .3f), new Color(.35f, .9f, .85f), new Color(.75f, .55f, 1), new Color(.6f, .95f, .45f) };
        static bool At(float s, float dt) { return t >= s && t - dt < s; }
        static void Extra(Hero P, float dt)
        {
            var top = P.pos + Vector3.up * 2.15f; switch (name)
            {
                case "Cheer": if (At(.36f, dt) || At(1.14f, dt)) { foreach (var c in Conf) Fx.Bits(top, 6, c, 4.5f, 6, 1.4f, .055f); Sfx.Play("level", .25f); } break;
                case "Clap": for (int i = 0; i < 7; i++) if (At(.38f + i / 2.9f, dt)) { Sfx.Play("tick", .8f, .8f); Fx.Bits(P.Chest + P.Fwd * .35f, 4, Fx.Gold, 1.5f, 2, .3f); } break;
                case "Cry": if (t > .6f && t < 4.1f && UnityEngine.Random.value < dt * 14) Fx.Bits(P.pos + Vector3.up * 1.62f + P.Fwd * .16f + new Vector3(P.Fwd.z, 0, -P.Fwd.x) * (UnityEngine.Random.value < .5f ? -.05f : .05f), 1, new Color(.55f, .85f, 1), .7f, 7, .5f, .03f); break;
                case "Dance": { int b = Mathf.FloorToInt(t * 124 / 60); if (b != beat) { beat = b; { var p = P.pos + Vector3.up * .12f; var c = Conf[b % 5]; float R = b % 4 == 0 ? 1.7f : 1; Fx.Add(.42f, k => Fx.Ring(p, R * k, R * k + .10f, c, .1f * (1 - k), .9f * (1 - k))); } Sfx.Play("tick", .5f, b % 2 == 0 ? .7f : 1.3f); } } break;
                case "Point": if (At(.4f, dt)) { Fx.Flash(P.Chest + P.Fwd * .85f + Vector3.up * .3f, .55f, Fx.Gold); Sfx.Play("tick", .8f, 1.4f); } break;
                case "Think": if (At(4.4f, dt)) { Fx.Flash(top + Vector3.up * .1f, .5f, Fx.Gold); Sfx.Play("level", .2f, 1.4f); } break;
                case "Toss coin": if (At(.86f, dt)) { Sfx.Play("metal", .4f, 1.5f); var p = P.Chest + P.Fwd * .4f; var v = P.Fwd * 2.2f; Fx.Add(.9f, k => { var q = p + v * k * .9f + Vector3.up * (3.4f * k * .9f - 4.9f * k * k * .81f); Fx.Dot(q, .09f, Fx.Gold, 1, false); Fx.Star(q, .16f, k * 20, Fx.Gold, .8f); }); } break;
                case "Battle cry": if (At(.9f, dt)) { Fx.Shock(P.pos, 4, Fx.Fire, .7f); Sfx.Play("roar", .5f, 1.4f); } break;
                case "Juggle stars": if (t > .5f && t < 5.4f) for (int i = 0; i < 3; i++) { float k = Mathf.Repeat(t * 1.1f + i / 3f, 1); Fx.Star(P.Chest + P.Fwd * .35f + new Vector3(P.Fwd.z, 0, -P.Fwd.x) * Mathf.Lerp(-.3f, .3f, k) + Vector3.up * (3.6f * k * (1 - k)), .20f, t * 6, Conf[i + 1], 1); } break;
                case "Blessing": case "Rise up": case "Float": if (UnityEngine.Random.value < dt * 9) Fx.Bits(P.pos + UnityEngine.Random.insideUnitSphere * .7f + Vector3.up, 1, Fx.Gold, .4f, -1.2f, 1.1f, .045f); break;
                case "The oath": if (At(1.2f, dt)) { Fx.Pillar(P.pos, .8f, Fx.Gold); Sfx.Play("holy", .5f); } break; case "Call the hawk": if (At(.8f, dt)) Sfx.Play("whinny", .3f, 2.2f); break;
            }
        }
    }

    // ---- fishing ----
    public static class Angler
    {
        [Serializable] class MeshF { public string n; public int at, nv, ni; } [Serializable] class WaterF { public string n; public int k, m, pond; public float y, lk, cx, cz; public float[] p, r; } [Serializable] class KindF { public string k; public int w, d, r; public float c0, c1; } [Serializable] class BaitF { public string k; public float[] r; public float q; } [Serializable] class FileF { public MeshF[] meshes; public WaterF[] waters; public KindF[] fish; public BaitF[] baits; public float[] pole; }
        class Place { public WaterF w; public Vector3 p; public string id; public bool gold; public float r; }
        static FileF F; static byte[] raw; static int body; static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>(); static readonly List<Place> all = new List<Place>(); static readonly Dictionary<string, int> gone = new Dictionary<string, int>(); static float look; static Place near;
        class PoleK { public float w = 1, r = 1, e = 1, a = 1, d, q = 1, qn = 1, s, z; } static readonly PoleK[] Poles = { new PoleK(), new PoleK { w = .66f }, new PoleK { r = 1.4f }, new PoleK { e = .67f }, new PoleK { d = 5, a = 1.5f }, new PoleK { s = .5f }, new PoleK { w = .8f, qn = 2 }, new PoleK { q = 2.3f, z = .35f } }; static PoleK Pole { get { return Poles[Mathf.Clamp(Bag.Me.pole, 0, 7)]; } }
        public enum Ph { Idle, Cast, Wait, Bite, Reel, Got, Lost } public static Ph S; public static bool On { get { return at != null; } } static Place at; static float t, wait, nibble, nib, ten, dst, pullT, slack, q = .5f, bend, lv; static bool pull, hold; static KindF fish; static string bait = ""; public static int Cm; public static bool New, Record, Kept; static Vector3 bob; static readonly Transform[] rod = new Transform[5]; static Transform floater, caught; static GameObject set; static readonly string[] Baits = { "worm", "cricket", "minnow", "glowfly" };
        public static float Tension { get { return ten; } } public static float Near { get { return 1 - dst; } } public static bool Pulls { get { return pull; } } public static string Fish { get { return fish == null ? "" : fish.k; } } public static int Rare { get { return fish == null ? 0 : fish.r; } }
        public static void Reset() { F = null; raw = null; meshes.Clear(); all.Clear(); gone.Clear(); near = null; at = null; set = null; look = 0; }
        static bool Load() { if (F != null) return raw != null; string h; raw = Packed.Open("SpireData/fishing", out h, out body); F = raw == null ? new FileF() : JsonUtility.FromJson<FileF>(h); return raw != null; }
        public static Mesh Shape(string n)
        {
            Mesh m; if (meshes.TryGetValue(n, out m) && m) return m; if (!Load()) return null; var q = Array.Find(F.meshes, v => v.n == n); if (q == null) return null; int o = body + q.at, nv = q.nv; var P = new Vector3[nv]; var N = new Vector3[nv]; var T = new Vector4[nv]; var C = new Color32[nv]; var U = new Vector4[nv]; for (int i = 0; i < nv; i++) { P[i] = new Vector3(BitConverter.ToSingle(raw, o + i * 12), BitConverter.ToSingle(raw, o + i * 12 + 4), BitConverter.ToSingle(raw, o + i * 12 + 8)); int k = o + nv * 12 + i * 4; N[i] = new Vector3((sbyte)raw[k], (sbyte)raw[k + 1], (sbyte)raw[k + 2]).normalized; T[i] = new Vector4(N[i].x, N[i].y, N[i].z, 1); k += nv * 4; C[i] = new Color32(raw[k], raw[k + 1], raw[k + 2], 0); }
            var I = new int[q.ni]; Buffer.BlockCopy(raw, o + nv * 20, I, 0, q.ni * 4); m = new Mesh { name = n, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = P, normals = N, tangents = T, colors32 = C }; m.SetUVs(0, U); m.SetUVs(1, P); m.SetUVs(2, N); m.triangles = I; m.RecalculateBounds(); return meshes[n] = m;
        }
        static Transform Thing(string n, Transform up) { var g = new GameObject(n); g.transform.SetParent(up, false); g.AddComponent<MeshFilter>().sharedMesh = Shape(n); g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Actor; return g.transform; }
        static float Hash(float a, float b, float c) { double v = Math.Sin(a * 127.1 + b * 311.7 + c * 74.7) * 43758.5453; return (float)(v - Math.Floor(v)); }
        // the places there are now, the same for everybody: they move on every few minutes
        static void Find()
        {
            const double Span = 230; double now = (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds; all.Clear(); for (int w = 0; w < F.waters.Length; w++) { var W = F.waters[w]; for (int i = 0; i < W.m; i++) { double s = now + Hash(w, i, 3) * Span, e = Math.Floor(s / Span), u = s - e * Span; if (u > Span - 22) continue; float E = (float)(e % 100000), x, z; if (W.pond > 0) { float a = (i + Hash(w * 9 + i, E, 1) * .9f) / W.m * Mathf.PI * 2 + E * 1.7f, r = W.r[(int)(Mathf.Repeat(a / (Mathf.PI * 2), 1) * W.r.Length) % W.r.Length] * Mathf.Lerp(.42f, .80f, Hash(w * 9 + i, E, 2)); x = W.cx - Mathf.Cos(a) * r; z = W.cz + Mathf.Sin(a) * r; } else { int n = W.p.Length / 2, j = Mathf.Min(n - 1, W.n == "Fern brook" ? (int)((i + Hash(w * 9 + i, E, 1)) / W.m * n) : (int)(Hash(w * 9 + i, E, 1) * n) % n); x = W.p[j * 2]; z = W.p[j * 2 + 1]; } string id = w + "/" + i + "/" + E; int c; if (gone.TryGetValue(id, out c) && c >= 6) continue; all.Add(new Place { w = W, id = id, p = new Vector3(x, W.y, z), gold = Hash(w * 9 + i, E, 4) < .13f, r = UnityEngine.Random.value }); } }
        }
        /// JERRY: the nearest place with fish, for somebody who fishes beside the hero
        public static bool NearWater(Vector3 p, float r, out Vector3 at) { at = p; float b = r; if (!Wild.On) return false; foreach (var s in all) { float x = s.p.x - p.x, z = s.p.z - p.z, d = Mathf.Sqrt(x * x + z * z); if (d > 2 && d < b) { b = d; at = s.p; } } return b < r; }
        static List<string> Have { get { var L = new List<string>(); foreach (var b in Baits) if (Bag.Count(b) > 0) L.Add(b); return L; } }
        public static string Bait { get { var L = Have; string b = Baits[Mathf.Clamp(Bag.Me.bait, 0, 3)]; return L.Contains(b) ? b : L.Count > 0 ? L[0] : ""; } }
        public static void Swap() { var L = Have; if (L.Count == 0) return; Bag.Me.bait = Array.IndexOf(Baits, L[(L.IndexOf(Bait) + 1) % L.Count]); Bag.Save(); Sfx.Play("tick", .6f); }

        /// every frame out of doors
        public static void Tick(float dt)
        {
            Giants.Early(dt); /* GIANT: the keys at a giant's line, and the offer to take hold of somebody's */ near = null; if (!Wild.On || !Load()) { if (On) Stop(); return; } var P = Fight.P; if ((look -= dt) < 0) { look = 1; Find(); }
            foreach (var s in all)
            {
                float d = new Vector2(s.p.x - P.pos.x, s.p.z - P.pos.z).magnitude; if (d > 60) continue; var c = s.gold ? new Color(1, .82f, .35f) : new Color(.8f, .97f, 1); s.r -= dt * .8f; if (s.r < 0) { s.r = 1; var q = s.p + new Vector3(UnityEngine.Random.Range(-.35f, .35f), .05f, UnityEngine.Random.Range(-.35f, .35f)); float R = UnityEngine.Random.Range(.7f, 1.25f); Fx.Add(1.7f, k => Fx.Ring(q, R * k, R * k + .05f, c, .1f * (1 - k), .8f * (1 - k))); } if (UnityEngine.Random.value < dt * (s.gold ? 8 : 2)) Fx.Bits(s.p + new Vector3(UnityEngine.Random.Range(-.6f, .6f), .1f, UnityEngine.Random.Range(-.6f, .6f)), 1, c, .8f, 1, .8f, s.gold ? .05f : .035f);
                float reach = (s.w.n == "Fern brook" ? 5.6f : 9.4f) + Pole.d; if (!On && d < reach && (near == null || d < new Vector2(near.p.x - P.pos.x, near.p.z - P.pos.z).magnitude)) near = s;
            }
            if (!On) { if (near != null && !Steed.Riding && !P.down && !P.Striking && (Wild.Here == null || Wild.Here.say.StartsWith("Trade")) && !Fight.Foes.Exists(f => f.Hunting)) { var s = near; Wild.Here = new Spot { p = s.p, r = 20, say = "Fish here", go = () => Begin(s) }; } return; }
            Wild.Here = null; bool press = In.Down(Act.Use) || In.FireDown || In.Down(Act.Jump) || In.Down(Act.Dodge); hold = (In.Held(Act.Use) || In.Fire) && !Hud.Open; if (Hud.Open) press = false; if (press) Press(); if (On && !Hud.Open && In.Down(Act.Parry)) Swap(); if (On) Run(dt);
        }
        static void Begin(Place s)
        {
            var P = Fight.P; var b = Bag.Me; if (b.fi.Length == 0 && Have.Count == 0) { Bag.Put("worm", 6, true); Menus.Say("Six worms to start with"); } if (Bait == "") { Menus.Say("You need bait. Old Wen at Clover pond sells it, and so do food shops"); return; } Acts.Stop(); P.drawn = false; P.peace = true; at = s; P.a = Mathf.Atan2(s.p.x - P.pos.x, s.p.z - P.pos.z); P.velocity = Vector3.zero; S = Ph.Idle; t = 0; q = .5f; bend = 0; set = new GameObject("Fishing"); int k = Mathf.Clamp(b.pole, 0, 7); for (int i = 0; i < 5; i++) rod[i] = Thing("pole" + k + "_" + i, set.transform); floater = Thing("bob", set.transform); caught = null; Cast();
        }
        public static void Stop() { if (at == null) return; at = null; if (set) UnityEngine.Object.Destroy(set); set = null; }
        static void Cast() { if (Bait == "") { Menus.Say("No bait left"); Stop(); return; } int c; if (!all.Exists(s => s.id == at.id) || gone.TryGetValue(at.id, out c) && c >= 6) { Menus.Say("The fish have moved on"); Stop(); return; } S = Ph.Cast; t = 0; bait = Bait; fish = null; if (caught) UnityEngine.Object.Destroy(caught.gameObject); caught = null; Sfx.Play("whoosh", .5f, .8f); }
        static void Press()
        {
            if (S == Ph.Idle || (S == Ph.Got || S == Ph.Lost) && t > .7f) Cast(); else if (S == Ph.Wait && t > .4f) { S = Ph.Idle; t = 0; Menus.Say("Too soon"); Plop(.5f); } else if (S == Ph.Bite) { if (UnityEngine.Random.value >= Pole.s) Bag.Take(bait); S = Ph.Reel; t = 0; ten = .42f; dst = 1; pull = false; pullT = UnityEngine.Random.Range(.8f, 1.5f); slack = 0; Sfx.Play("strap", .8f); Plop(1.4f); Giants.Struck(at.w.n, at.p); /* GIANT: now and then it is one */ }
        }
        static void Plop(float k) { var p = at.p + Vector3.up * .05f; Fx.Add(.7f, u => Fx.Ring(p, .7f * k * u, .7f * k * u + .06f, new Color(.8f, .97f, 1), .1f * (1 - u), .9f * (1 - u))); Fx.Bits(p, Mathf.CeilToInt(10 * k), new Color(.75f, .95f, 1), 2.6f * k, 9, .5f, .045f); Sfx.Play("drip", .5f * k, 1, null); Sfx.Play("ice", .12f * k, .6f); }
        static int asked; static KindF Pick()
        {
            bool n = Quests.Night; var T = Array.FindAll(F.fish, f => (f.w & at.w.k) != 0 && (f.d == 0 || (f.d == 2) == n) && Quests.Asks("fish", f.k)); if (T.Length > 0 && (++asked > 2 || UnityEngine.Random.value < .34f)) { asked = 0; return T[UnityEngine.Random.Range(0, T.Length)]; } /* a fish that a quest waits for is one of the next three */ float luck = Pole.q * (n ? Pole.qn : 1); var B = Array.Find(F.baits, b => b.k == bait); var w = new float[5]; float s = 0; for (int i = 0; i < 5; i++) { w[i] = (at.gold && i > 1 ? B.r[i] * 2.2f : B.r[i]) * (i > 1 ? luck * at.w.lk : 1); s += w[i]; } float x = UnityEngine.Random.value * s; int r = 0; while (r < 4 && (x -= w[r]) > 0) r++;
            for (; r >= 0; r--) { var L = Array.FindAll(F.fish, f => f.r == r && (f.w & at.w.k) != 0 && (f.d == 0 || (f.d == 2) == n)); if (L.Length > 0) return L[UnityEngine.Random.Range(0, L.Length)]; } return F.fish[0];
        }
        static void Lose(string s) { S = Ph.Lost; t = 0; Menus.Say(s); Sfx.Play("cork", .6f, .8f); }
        /// GIANT: the giant on this line is gone (0), landed (1), or it comes up to fight and the rod is put away (2)
        public static void GiantOver(int how, string say) { if (at == null) return; if (how == 2) { Stop(); return; } S = how == 1 ? Ph.Idle : Ph.Lost; t = 0; ten = 0; dst = 1; pull = false; if (say != null) Menus.Say(say); } // GIANT
        static void Run(float dt)
        {
            t += dt; nib = Mathf.Max(0, nib - dt); if (S == Ph.Reel && Giants.Mine) { Giants.Reel(out ten, out dst, out pull, out hold); return; } /* GIANT: a giant is not reeled in, it is held in time (Giants.cs) */ if (S == Ph.Cast) { if (t > .95f) { S = Ph.Wait; t = 0; wait = UnityEngine.Random.Range(2.6f, 7.5f) * Array.Find(F.baits, b => b.k == bait).q * Pole.w; nibble = UnityEngine.Random.Range(1.2f, 3); Plop(1); } }
            else if (S == Ph.Wait) { if ((nibble -= dt) < 0 && wait - t > .9f) { nibble = UnityEngine.Random.Range(1.2f, 3); nib = .25f; Plop(.35f); } if (t > wait) { S = Ph.Bite; t = 0; fish = Pick(); Plop(1.2f); Sfx.Play("level", .15f, 1.6f); } }
            else if (S == Ph.Bite) { if (t > new[] { 1.5f, 1.4f, 1.3f, 1.2f, 1.1f }[fish.r] * Pole.a) { Bag.Take(bait); Lose("It took the bait and left"); } }
            else if (S == Ph.Reel)
            {
                float st = new[] { .34f, .5f, .66f, .8f, .94f }[fish.r], pl = pull ? 1 : 0; pullT -= dt; if (pullT <= 0) { pull = !pull; pullT = pull ? UnityEngine.Random.Range(.45f, .7f + fish.r * .12f) : UnityEngine.Random.Range(1.6f - fish.r * .08f, 2.8f - fish.r * .14f); }
                if (hold) { ten += (.42f + st * pl * .55f) * dt * Pole.e; dst -= Pole.r * dt / new[] { 2.6f, 3.4f, 4.2f, 5, 5.8f }[fish.r] * (ten > .28f ? 1 : .5f) * (pull ? .25f : 1); if ((nibble -= dt) < 0) { nibble = .09f + .08f * ten; Sfx.Play("tick", .25f, 1.1f + ten * .6f); } } else { ten -= (.60f - st * pl * .36f) * dt; dst += pl * st * .05f * dt; } dst = Mathf.Min(1, dst); slack = ten <= 0 ? slack + dt : 0; ten = Mathf.Max(0, ten); if (pull && UnityEngine.Random.value < dt * 7) Plop(.5f); if (dst <= 0) Got(); else if (ten >= 1) Lose("The line snapped"); else if (slack > 1.7f) Lose("It slipped the hook");
            }
            else if (S == Ph.Got && t > 5.4f || S == Ph.Lost && t > 2.4f) { S = Ph.Idle; t = 0; if (caught) UnityEngine.Object.Destroy(caught.gameObject); caught = null; }
        }
        static void Got()
        {
            float k = Mathf.Min(1, UnityEngine.Random.value + Pole.z * UnityEngine.Random.value * 1.6f); Cm = Mathf.RoundToInt(Mathf.Lerp(fish.c0, fish.c1, k * k * .8f + UnityEngine.Random.value * .2f)); var was = Bag.Fish(fish.k); New = was == null; Record = was != null && Cm > was.cm; int had = Bag.Count(fish.k); S = Ph.Got; t = 0; int c; gone.TryGetValue(at.id, out c); gone[at.id] = c + 1; Bag.Caught(fish.k, Cm); Kept = Bag.Count(fish.k) > had; Fight.P.GainXp(new[] { 2, 3, 6, 14, 35 }[fish.r] * 2); Plop(2); Sfx.Play("level", .35f + .1f * fish.r, 1 + .1f * fish.r); caught = Thing(fish.k, set.transform);
            if (fish.r > 2) { var col = fish.r == 3 ? new Color(.75f, .52f, 1) : new Color(1, .6f, .22f); Fx.Shock(Fight.P.pos, 4, col, .8f); Fx.Burst(Fight.P.Chest, 50, col, 6, 2, 1.2f); }
        }

        // ---- the body, the rod, the line ----
        static float Win(float a, float b, float c, float d, float x) { return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(c, d, x))); }
        public static bool Body(Hero me, float dt, out float[] p, out float rate)
        {
            p = new float[29]; rate = S == Ph.Cast ? 30 : 16; float T = Time.time, b = Mathf.Sin(T * 1.3f), u = t; float dr = .03f; p[4] = .05f + .012f * b; p[7] = .12f; p[8] = .05f * Mathf.Sin(T * .4f); Set3(p, 10, -.66f, .14f, -.12f, -1.12f); Set3(p, 14, -.86f, -.46f, .12f, -1.18f);
            if (S == Ph.Cast) { float k = Win(0, .34f, .40f, .54f, u), f = Win(.44f, .56f, .72f, .95f, u); Set3(p, 10, -.66f - 1.75f * k - .62f * f, .14f, -.12f, -1.12f - .65f * k + .75f * f); Set3(p, 14, -.86f - 1.35f * k - .4f * f, -.46f, .12f, -1.18f - .5f * k + .55f * f); p[4] = .05f - .20f * k + .16f * f; p[5] = -.25f * k + .15f * f; }
            else if (S == Ph.Bite) { p[4] += .10f; p[7] += .1f; p[10] += .10f + .05f * Mathf.Sin(T * 30); dr = .06f; }
            else if (S == Ph.Reel) { lv = Mathf.Lerp(lv, hold ? 1 : 0, 1 - Mathf.Exp(-10 * dt)); float w = pull ? 1 : 0, h = hold ? 1 : 0, c = T * 15 * h; p[4] = -.16f * lv + .10f * w + .02f * Mathf.Sin(T * 21) * w; p[5] = .06f * Mathf.Sin(T * 2.2f); Set3(p, 10, -.92f - .42f * lv + .22f * w, .16f, -.12f, -1.20f); Set3(p, 14, -1.02f - .30f * lv + .07f * Mathf.Sin(c) * h, -.50f + .06f * Mathf.Cos(c) * h, .12f, -1.22f + .07f * Mathf.Cos(c) * h); dr = .08f + .03f * w; p[7] = .02f; }
            else if (S == Ph.Got) { bool big = fish.r > 1 || Cm > 70; float a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.10f, .42f, u)), up = big ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1, 1.6f, u)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4.3f, 4.8f, u))) : 0, c = Win(.52f, .70f, .78f, 1.05f, u), q0 = Mathf.Sin(u * 2.3f) * .03f + (u > .6f ? .04f * Mathf.Sin(u * 21) * Mathf.Exp(-(u - .6f) * 1.3f) : 0), y = (big ? -1.12f : -.66f) + .30f * c + q0; Func<float, float, float, float> k = (i, j, l) => Mathf.Lerp(Mathf.Lerp(i, j, a), l, up); p[4] = k(.05f, -.05f + .16f * c, -.20f); p[7] = k(.1f, -.06f + .12f * c, -.16f); Set3(p, 10, k(-.6f, y, -2.62f + q0), k(.14f, .10f, .10f), k(-.12f, -.16f, -.34f), k(-1.1f, -.98f, -.42f)); Set3(p, 14, k(-.8f, y, -2.62f + q0), k(-.4f, -.10f, -.10f), k(.12f, .16f, .34f), k(-1.1f, -.98f, -.42f)); dr = .03f + .09f * c; float w = Mathf.Atan2(Cam.Eye.x - me.pos.x, Cam.Eye.z - me.pos.z); me.a += Mathf.DeltaAngle(me.a * Mathf.Rad2Deg, w * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-5 * dt)); }
            else if (S == Ph.Lost) { float a = Win(.05f, .35f, 1.5f, 2.1f, u); p[4] = .16f * a; p[7] = .40f * a; p[8] = .16f * Mathf.Sin(u * 7) * a; dr = .05f; }
            if (S != Ph.Got) { float w = Mathf.Atan2(at.p.x - me.pos.x, at.p.z - me.pos.z); me.a += Mathf.DeltaAngle(me.a * Mathf.Rad2Deg, w * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-8 * dt)); } float bn = Mathf.Sqrt(dr) * 1.35f; p[18] = -.18f - bn * .55f; p[21] = bn * 1.1f; p[22] = .16f - bn * .55f; p[25] = bn * 1.1f + .05f; p[20] = me.female ? -.05f : -.13f; p[24] = me.female ? .05f : .13f; p[26] = 1.45f; return true;
        }
        static void Set3(float[] p, int i, float x, float y, float z, float e) { p[i] = x; p[i + 1] = y; p[i + 2] = z; p[i + 3] = e; }
        /// after the figure has moved
        public static void Draw(float dt)
        {
            if (!On || !set) return; var P = Fight.P; poleNow = Bag.Me.pole; Draw_(P.rig, P.pos, P.a, dt); // NET-FISH: the drawing itself is Draw_, so that it can draw for another figure too
        }
        // ---- NET-FISH: for those who play with him (FishSeen.cs). Told: how his fishing stands. Seen: one other angler; DrawFor draws rod, line, float and catch
        // at that figure with the very code below, by lending it the few values it reads; Show hides them, Drop takes them away
        static int poleNow;
        public static bool Told(out int phase, out float time, out Vector3 spot, out int pole, out int kind, out int cm, out bool pulls, out bool holds) { bool on = at != null; phase = on ? (int)S : -1; time = t; spot = on ? at.p : Vector3.zero; pole = Mathf.Clamp(Bag.Me.pole, 0, 7); kind = on && fish != null && F != null ? Array.IndexOf(F.fish, fish) : -1; cm = Cm; pulls = pull; holds = hold; return on; }
        public class Seen { public Ph S; public float t, q = .5f, bend, ten, dst = 1, nib; public bool hold, pull; public Vector3 spot, bob; public int pole, kind = -1, cm, made = -1, madeFish = -1; public GameObject set; public readonly Transform[] rod = new Transform[5]; public Transform floater, caught; }
        public static void Show(Seen o, bool on) { if (o.set && o.set.activeSelf != on) o.set.SetActive(on); }
        public static void Drop(Seen o) { if (o.set) UnityEngine.Object.Destroy(o.set); o.set = null; o.caught = null; o.made = o.madeFish = -1; }
        static readonly Place lent = new Place();
        public static void DrawFor(Seen o, Rig rig, Vector3 pos, float a, float dt)
        {
            if (rig == null || rig.b == null || !Load() || F.pole == null) return; int k = Mathf.Clamp(o.pole, 0, 7); if (!o.set || o.made != k) { Drop(o); o.set = new GameObject("Fishing of another"); for (int i = 0; i < 5; i++) o.rod[i] = Thing("pole" + k + "_" + i, o.set.transform); o.floater = Thing("bob", o.set.transform); o.made = k; }
            Show(o, true); bool got = o.S == Ph.Got && o.kind >= 0 && o.kind < F.fish.Length; if (o.caught && (!got || o.madeFish != o.kind)) { UnityEngine.Object.Destroy(o.caught.gameObject); o.caught = null; } if (got && !o.caught) { o.caught = Thing(F.fish[o.kind].k, o.set.transform); o.madeFish = o.kind; }
            // lend: what Draw_ reads is this angler's for one call, then one's own again
            var S0 = S; float t0 = t, q0 = q, b0 = bend, n0 = ten, d0 = dst, i0 = nib; bool h0 = hold, p0 = pull; var at0 = at; var f0 = floater; var c0 = caught; var k0 = fish; int m0 = Cm, pl0 = poleNow; var bob0 = bob; var r0 = new Transform[5]; Array.Copy(rod, r0, 5);
            try { S = o.S == Ph.Got && !got ? Ph.Idle : o.S; t = o.t; q = o.q; bend = o.bend; ten = o.ten; dst = o.dst; nib = o.nib; hold = o.hold; pull = o.pull; lent.p = o.spot; at = lent; floater = o.floater; caught = o.caught; fish = got ? F.fish[o.kind] : null; Cm = o.cm; poleNow = k; bob = o.bob; Array.Copy(o.rod, rod, 5); Draw_(rig, pos, a, dt); o.q = q; o.bend = bend; o.bob = bob; }
            finally { S = S0; t = t0; q = q0; bend = b0; ten = n0; dst = d0; nib = i0; hold = h0; pull = p0; at = at0; floater = f0; caught = c0; fish = k0; Cm = m0; poleNow = pl0; bob = bob0; Array.Copy(r0, rod, 5); }
        }
        static void Draw_(Rig rig, Vector3 pos, float a, float dt)
        {
            float T = Time.time, u = t; float Q = S == Ph.Cast ? u < .40f ? 2.3f : .05f : S == Ph.Reel ? .80f + (hold ? .32f : 0) - (pull ? .35f : 0) : S == Ph.Bite ? .30f : S == Ph.Got ? .75f : .50f, B = S == Ph.Reel ? .35f + 1.1f * ten : S == Ph.Cast ? u > .38f && u < .6f ? -1 : .3f : S == Ph.Bite ? .9f : .18f; q = Mathf.Lerp(q, Q, 1 - Mathf.Exp(-(S == Ph.Cast ? 13 : 9) * dt)); bend = Mathf.Lerp(bend, B, 1 - Mathf.Exp(-11 * dt)); bool rodOn = S != Ph.Got; float sa = Mathf.Sin(a), ca = Mathf.Cos(a), L = F.pole[Mathf.Clamp(poleNow, 0, 7)]; var h = rig.b[11].position; h -= new Vector3(sa * Mathf.Cos(q), Mathf.Sin(q), ca * Mathf.Cos(q)) * .10f; for (int i = 0; i < 5; i++) { float e = q - bend * i * i * .075f; var d = new Vector3(sa * Mathf.Cos(e), Mathf.Sin(e), ca * Mathf.Cos(e)); rod[i].gameObject.SetActive(rodOn); rod[i].position = h; rod[i].rotation = Quaternion.FromToRotation(Vector3.up, d); rod[i].localScale = new Vector3(1, L, 1); h += d * L; }
            var w = at.p; floater.gameObject.SetActive(S == Ph.Wait || S == Ph.Bite || S == Ph.Cast && u > .44f); if (S == Ph.Cast) { float v = Mathf.Clamp01((u - .44f) / .5f); bob = v <= 0 ? h + Vector3.down * .35f : Vector3.Lerp(h, w, v) + Vector3.up * 3.2f * v * (1 - v); Cord(h, bob, v > 0 ? -.15f : 0); }
            else if (S == Ph.Wait || S == Ph.Bite || S == Ph.Reel) { float n = S == Ph.Bite ? -.10f + .03f * Mathf.Sin(T * 26) : S == Ph.Reel ? -.09f : .018f * Mathf.Sin(T * 2.1f) - .05f * Mathf.Sin(nib * 12); var x = w; if (S == Ph.Reel) { var to = pos - w; to.y = 0; float D = to.magnitude, m = Mathf.Max(0, D - 1.9f), f = Mathf.Min(1, (1 - dst) * .9f) * m / Mathf.Max(D, .1f), j = pull ? 2 : 1; x = w + to * f + new Vector3(Mathf.Sin(T * 3.1f), 0, Mathf.Cos(T * 2.6f)) * .35f * j * dst; if (UnityEngine.Random.value < dt * 14) Fx.Bits(x + Vector3.up * .05f, 1, new Color(.8f, .97f, 1), 1.4f, 7, .4f, .04f); } bob = x + Vector3.up * n; Cord(h, bob + Vector3.up * .1f, S == Ph.Reel ? .35f * (1 - ten) : .45f); }
            floater.position = bob; floater.rotation = Quaternion.Euler(14 * Mathf.Sin(T * 1.7f), 0, 11 * Mathf.Sin(T * 1.3f));
            if (S == Ph.Got && caught) { var A = rig.b[11].position; var C = rig.b[15].position; var m = (A + C) / 2 + new Vector3(sa, 0, ca) * .05f + Vector3.up * .05f; float z = Mathf.Clamp(.46f + Cm * .0062f, .5f, 1.55f), k = Mathf.Clamp01((u - .05f) / .55f), e = Mathf.Exp(-(u - .6f) * .9f); if (k < 1) { caught.position = Vector3.Lerp(w, m, k) + Vector3.up * 4.8f * k * (1 - k); caught.rotation = Quaternion.Euler(k * 360, a * Mathf.Rad2Deg + 90, 0); } else { caught.position = m; caught.rotation = Quaternion.Euler(0, a * Mathf.Rad2Deg + 90 + 6 * Mathf.Sin(u * 26) * e, 6 + 6 * Mathf.Sin(u * 17) * e); } caught.localScale = Vector3.one * z; if (fish.r > 1) Fx.Dot(caught.position, z * .9f, fish.r == 2 ? new Color(.35f, .68f, 1) : fish.r == 3 ? new Color(.74f, .45f, 1) : new Color(1, .8f, .25f), .22f); }
        }
        static void Cord(Vector3 a, Vector3 b, float sag) { var q = a; for (int i = 1; i <= 9; i++) { float k = i / 9f; var c = Vector3.Lerp(a, b, k) + Vector3.down * sag * 4 * k * (1 - k); Fx.Strip(q, c, .006f, .006f, new Color(.96f, .94f, .88f), .9f, .9f, false); q = c; } }
        /// for a picture or a test: hook something at once
        public static void Force(string k) { fish = Array.Find(F.fish, f => f.k == k); S = Ph.Bite; t = 0; } public static string FirstPlace(out Vector3 p) { Find(); p = all.Count > 0 ? all[0].p : Vector3.zero; return all.Count > 0 ? all[0].w.n : ""; } public static List<string> Waters() { Load(); Find(); var L = new List<string>(); foreach (var s in all) L.Add(s.w.n + " " + s.p.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " " + s.p.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)); return L; }
    }

    public static partial class Menus
    {
        // the panel while a line is out
        static readonly string[] FishSay = { "Cast again when you are ready", "Casting", "Wait for the float to go under", "Now! Strike!", "Hold to reel. Let go when it pulls", "", "Better luck with the next one" }, FishKey = { "Cast", "Casting", "Reel in", "Strike", "Hold to reel", "Cast again", "Cast again" };
        static void Fishing_()
        {
            if (!Angler.On || win != SpireTest.Win.None) return; if (GiantPanel_()) return; /* GIANT: the beats of a giant in the place of the reel */ int s = (int)Angler.S; float w = 620, x = Cx - w / 2, y = H - 208; Mx.Plate(x, y, w, 118, .93f); string say = FishSay[s]; if (s == 4) say = Angler.Pulls ? "It pulls! Let go a little" : Angler.Tension > .78f ? "Too tight" : Angler.Tension < .12f ? "Too slack, reel" : "Hold to reel";
            if (s == 5) { var i = MD.Item(Angler.Kept ? Food.Seen(Angler.Fish) : Angler.Fish); /* FOOD: how good this one is */ Mx.Img("slot", x + 20, y + 17, 84, 84); Mx.Img("slotrare", x + 20, y + 17, 84, 84, Gear.RareC[i.r]); Mx.Item(Angler.Fish, x + 26, y + 23, 72); Mx.Text(x + 122, y + 16, 360, 34, i.n, 25, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 122, y + 50, 380, 26, Gear.Rare[i.r] + (Angler.New ? ", new in your book" : Angler.Record ? ", your longest" : ""), 18, Color.Lerp(Gear.RareC[i.r], Color.white, .3f), TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 122, y + 76, 380, 26, Angler.Cm + " cm. " + (Angler.Kept ? "Worth " + i.v + " marks." : "Your bag is full, so you let it go."), 18, Mx.Soft, TextAnchor.MiddleLeft); }
            else { Mx.Text(x + 30, y + 14, w - 60, 40, say, 24, s == 3 || s == 4 && (Angler.Pulls || Angler.Tension > .78f) ? Mx.Gold : Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); if (s == 4) { float bx = x + 30, bw = w - 60; Mx.Bar(bx, y + 62, bw, 12, Angler.Near, Mx.Mint); Mx.Nine("bar", bx - 2, y + 84, bw + 4, 16, 24, 8, Color.white); Mx.Box(bx + bw * .12f, y + 87, bw * .66f, 10, new Color(.35f, .85f, .75f, .45f), 5); Mx.Box(bx + bw * .78f, y + 87, bw * .22f, 10, new Color(1, .35f, .35f, .55f), 5); Mx.Img("pip", bx + bw * Angler.Tension - 12, y + 80, 24, 24, Mx.Gold); } }
            if (s != 4 && s != 5) { string b = Angler.Bait; float bx = x + 30; if (b != "") { Mx.Item(b, bx, y + 58, 44); Mx.Text(bx + 54, y + 58, 240, 44, MD.Item(b).n + ", " + Bag.Count(b) + " left", 18, Mx.Soft, TextAnchor.MiddleLeft); Mx.KeyCap(bx + 270, y + 66, "F", 28); Mx.Text(bx + 306, y + 58, 120, 44, "other bait", 17, Mx.Soft, TextAnchor.MiddleLeft); } }
            if (s != 5) { Mx.KeyCap(x + w - 170, y + (s == 4 ? 18 : 64), "E", 32); Mx.Text(x + w - 130, y + (s == 4 ? 12 : 58), 120, 44, FishKey[s], 18, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); }
        }
    }
}
