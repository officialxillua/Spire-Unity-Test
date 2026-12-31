// Hearing, a life skill: steps, growls and voices are seen as soft rings in the air, in the dark and behind what stands in the way. With more skill one sees a rough shape, then a clear one and where it means to go.
// The rules and all their numbers are in HearingCore.cs, how it looks in SpireShaders/SpireHearing.shader. Here: who makes a noise near the hero, what of it is shown, and what is learned by it.
// Nothing of it is seen indoors, in the arena or on the levels of the Spire. Townspeople and whoever is in a house never make a ring. The sounds themselves are not touched: Sfx only tells what it plays (Heard). By Milo.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    [DefaultExecutionOrder(950)]
    public class Hearing : MonoBehaviour
    {
        public const string Key = "hear"; const string Pref = "spire.set.seesounds";
        /// the switch in Settings, Sound. One learns by ear all the same
        public static bool Shown = true; public static void Keep() { if (In.Robot) return; PlayerPrefs.SetInt(Pref, Shown ? 1 : 0); PlayerPrefs.Save(); }
        /// only for trying out: level 0 to 3, -1 as learned
        public static int Try = -1;
        public static int Level { get { return Dev.Allowed && Try >= 0 ? Try : Menus.On ? HearingCore.Level(Bag.Life(Key)) : 0; } }
        /// how loud the hero is just now
        public static float Loud { get { var P = Fight.P; return P == null || P.down ? 0 : HearingCore.Loud(P.speed, P.height > .05f || P.Dashing, P.Striking, Steed.Riding); } }

        // ---- the page of the life skills ----
        public const string How = "Listen for what you cannot see: behind a wall, over a hill, under the ground, in the dark. Go to it and find it, and you have learned something. Sneak past what has no eyes: it hears you run.";
        public static readonly string[] Names = { "Beginner", "Middle", "Master" }, Brings = { "A blurred ring shows where a sound came from, close by", "A rough shape: a wolf or a person", "A clear shape from far away, also through walls, and where it means to go" };
        /// the tenth life skill, put to those of menus.json when it is read
        public static LifeD[] Enlist(LifeD[] s) { if (s == null || Array.Exists(s, q => q.k == Key)) return s; var o = new LifeD[s.Length + 1]; s.CopyTo(o, 0); o[s.Length] = new LifeD { k = Key, n = "Hearing", t = "Find by its sound what you cannot see" }; return o; }

        // ---- who makes a noise near the hero ----
        class Src
        {
            public object who; public Foe foe; public NetPeer man; public Vector3 at, last, from; public float yaw, h, walked, breath, look, lit, heardAt, range, need, d, speed; public int kind, heard; public bool here, behind, buried, came, found, placed; public Shell shell;
            public void Clear() { who = null; foe = null; man = null; walked = lit = heardAt = look = range = need = speed = 0; heard = 0; behind = buried = came = found = placed = false; shell = null; }
        }
        const int Person = 1, Beast = 2, Low = 3, Bird = 4, Cap_ = 5, Box = 6, Way = 7;
        class Ring { public bool on; public Src s; public Vector3 at; public float t, life, size, a, seed; public Color c; }
        // a second paint on the creature's own body, taken off again when it falls silent
        class Shell { public Material m; public Src s; public readonly List<Renderer> on = new List<Renderer>(); }
        static Hearing I; readonly Src[] src = new Src[HearingCore.Follow]; readonly Ring[] rings = new Ring[HearingCore.Most]; readonly Shell[] shells = new Shell[HearingCore.Bodies]; static readonly List<Renderer> found = new List<Renderer>(); static readonly Dictionary<int, float> chests = new Dictionary<int, float>();
        float wait, dark; int level; bool any; static readonly Unity.Profiling.ProfilerMarker mark = new Unity.Profiling.ProfilerMarker("Spire hearing");
        static readonly int ShowId = Shader.PropertyToID("_Show"), ColorId = Shader.PropertyToID("_Color");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { I = null; Try = -1; chests.Clear(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin()
        {
            if (I || Application.isBatchMode) return; Shown = PlayerPrefs.GetInt(Pref, 1) == 1; var g = new GameObject("Hearing"); DontDestroyOnLoad(g); I = g.AddComponent<Hearing>(); for (int i = 0; i < I.src.Length; i++) I.src[i] = new Src(); for (int i = 0; i < I.rings.Length; i++) I.rings[i] = new Ring(); for (int i = 0; i < I.shells.Length; i++) I.shells[i] = new Shell();
        }
        // out in the open and in the caves, nowhere else
        static bool Here { get { return Game.I != null && Game.I.hero != null && Fight.P != null && Game.Now == Mode.City && !Inside.On && !Inside.Auto && !Inn.In && !Loading.On && !Menus.Showing && !In.Robot && !Cave.Going; } }

        /// Sfx plays something at a place of the world
        public static void Heard(string n, float v, Vector3 at)
        {
            if (!I || !I.any) return; switch (n) { case "roar": I.Near(at, Noise.Growl); break; case "whinny": I.Near(at, Noise.Voice); break; case "boom": if (v > .5f) I.Near(at, Noise.Blow); break; case "hoof": case "hoofg": I.Near(at, Noise.Hoof); break; }
        }
        /// somebody calls
        public static void Voice(Vector3 at) { if (I && I.any) I.Near(at, Noise.Voice); }
        // from whoever stands there; else from the place alone
        void Near(Vector3 at, Noise n)
        {
            Src s = null; float best = 2.5f * 2.5f; foreach (var q in src) { if (q.who == null || q.man != null) continue; float d = (q.at - at).sqrMagnitude; if (d < best) { best = d; s = q; } } if (s != null) { Pulse(s, n); return; }
            float D = Flat(at, Fight.P.pos); if (D < 2.5f || level == 0 || !Shown) return; bool b = !Free(Fight.P.pos, at, 1); Show(null, at + Vector3.up, n, HearingCore.Clear(D, HearingCore.Range(level, n, b)) * HearingCore.Need(dark, b));
        }
        static float Flat(Vector3 a, Vector3 b) { a.x -= b.x; a.z -= b.z; return Mathf.Sqrt(a.x * a.x + a.z * a.z); }

        void LateUpdate()
        {
            using var m = mark.Auto(); if (!Here) { if (any) Stop(); return; } any = true; float dt = Mathf.Min(Time.deltaTime, .05f); wait -= dt; if (wait <= 0) { wait = .1f; Gather(); } Hidden(); Draw(dt);
        }
        void Stop() { any = false; foreach (var s in src) Forget(s); foreach (var r in rings) { r.on = false; r.s = null; } if (sheet) sheet.enabled = false; }
        void Forget(Src s) { if (s.who == null) return; if (s.shell != null) Bare(s.shell); foreach (var r in rings) if (r.s == s) r.s = null; s.Clear(); }
        void OnDestroy() { foreach (var q in shells) if (q != null) Bare(q); }

        // ten times a second: who is near, has he moved, is something in between
        void Gather()
        {
            var P = Fight.P; level = Level; dark = Mathf.Max(Cave.On ? .8f : 0, Mathf.Max(Weather.On ? Weather.Night : 0, Weather.On ? Weather.Fog * .6f : 0)); float ear = Mathf.Max(HearingCore.Ear, HearingCore.Range(level, Noise.Growl, false)), far = ear * ear; foreach (var s in src) s.here = false;
            if (Wild.On) foreach (var f in Fight.Foes) { if (!f.Alive || f.passive || (f.pos - P.pos).sqrMagnitude > far) continue; var s = Of(f); if (s == null) break; if (!s.placed) Body(s, f); s.at = f.pos; s.yaw = f.a; var a = f as Animal; s.buried = a != null && a.Buried; }
            var live = NetPlay.Live; if (live != null && NetPlay.I) foreach (var p in live.Peers.Values) { var at = NetPlay.I.Where(p.id); if (at == null || p.last == null || (p.last.flags & (8 | 1024 | SteedWord.Rides | BoatWord.Aboard)) != 0 || (at.Value - P.pos).sqrMagnitude > HearingCore.OthersRun * HearingCore.OthersRun) continue; var s = Of(p); if (s == null) break; s.man = p; s.kind = Person; s.h = 1.75f; s.at = at.Value; s.yaw = p.last.yaw; s.speed = p.last.speed; }
            for (int i = 0; ; i++) { Vector3 at; object who; int id; bool shut; if (!Cave.HearChest(i, out at, out who, out id, out shut)) break; float until; if (!shut || (at - P.pos).sqrMagnitude > HearingCore.Ear * HearingCore.Ear || chests.TryGetValue(id, out until) && until > Time.time) continue; var s = Of(who); if (s == null) break; s.kind = Box; s.h = .7f; s.at = at; }
            foreach (var s in src)
            {
                if (s.who == null) continue; if (!s.here) { Forget(s); continue; } if (!s.placed) { s.placed = true; s.last = s.at; s.breath = UnityEngine.Random.Range(.4f, 3); }
                s.d = Flat(s.at, P.pos); s.look -= .1f; if (s.look <= 0) { s.look = .3f + .1f * UnityEngine.Random.value; s.behind = s.buried || !Free(P.pos, s.at, s.h); } s.need = HearingCore.Need(dark, s.behind);
                float went = Flat(s.at, s.last); s.last = s.at; if (went > 3) went = 0; s.walked += went; s.breath -= .1f; if (s.walked > Mathf.Clamp(s.h * .9f, .7f, 2.2f)) { s.walked = 0; Pulse(s, Noise.Step); } else if (s.breath <= 0) { s.breath = UnityEngine.Random.Range(2.6f, 4.4f); if (s.man == null) Pulse(s, s.kind == Box ? Noise.Chest : Noise.Breath); }
                Learn(s, P);
            }
        }
        Src Of(object who) { Src free = null; foreach (var s in src) { if (s.who == who) { s.here = true; return s; } if (s.who == null && free == null) free = s; } if (free == null) return null; free.Clear(); free.who = who; free.foe = who as Foe; free.here = true; return free; }
        static void Body(Src s, Foe f)
        {
            var a = f as Animal; if (a == null) { s.kind = Person; s.h = f.d != null ? 1.78f * f.d.s : 1.7f; return; } var k = a.K; s.h = k.h; if (k.m == "q7") s.kind = Bird; else if (k.m[0] != 'c') s.kind = Beast; else { string id = k.id ?? ""; s.kind = id.StartsWith("K_CR", StringComparison.Ordinal) || id == "K_TOL" ? Low : id == "K_GRD" || id == "K_WAT" ? Person : Cap_; }
        }
        // is the way between the two free of rock, or of a hill
        static bool Free(Vector3 a, Vector3 b, float h)
        {
            if (Cave.On) return Cave.HearFree(a, b); if (!Wild.On) return true; float l = Flat(a, b); int n = Mathf.Clamp((int)(l / 2), 1, 18); a.y += 1.5f; b.y += h * .7f; for (int i = 1; i < n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); if (Wild.Y(p.x, p.z) > p.y + .15f) return false; } return true;
        }

        // ---- a noise ----
        void Pulse(Src s, Noise n)
        {
            if (s.d < .1f) s.d = Flat(s.at, Fight.P.pos); if (s.d < 1.2f) return; float range = s.man != null ? HearingCore.OthersRange(level, s.speed, s.behind) : HearingCore.Range(level, n, s.behind); s.range = Mathf.Max(range, s.range * .9f);
            if (s.man == null && s.d < Mathf.Max(HearingCore.Ear * HearingCore.Carry[(int)n] / HearingCore.Carry[(int)Noise.Step], range) && HearingCore.Unseen(dark, s.behind, s.d))
            {
                if (s.heard == 0 || Time.time - s.heardAt > 40) { s.heard = 0; s.from = Fight.P.pos; s.came = s.foe != null && s.foe.Hunting; } s.heard++; s.heardAt = Time.time;
            }
            if (level == 0 || !Shown) return; float a = HearingCore.Clear(s.d, range) * s.need; if (a < HearingCore.Least) return; s.lit = 1; Show(s, s.at + Vector3.up * (n == Noise.Step ? .25f : s.h * .6f), n, a);
        }
        // one ring for each, and never more than Most of them: the faintest makes room for a clearer one
        void Show(Src s, Vector3 at, Noise n, float a)
        {
            if (a < HearingCore.Least) return; Ring free = null, weak = null; foreach (var r in rings) { if (!r.on) { if (free == null) free = r; continue; } if (s != null ? r.s == s : r.s == null && (r.at - at).sqrMagnitude < 4) { if (r.t < .55f * r.life && n != Noise.Growl) return; free = r; break; } if (weak == null || r.a * (1 - r.t / r.life) < weak.a * (1 - weak.t / weak.life)) weak = r; }
            if (free == null) { if (weak.a * (1 - weak.t / weak.life) > a * .6f) return; free = weak; } bool big = n == Noise.Growl || n == Noise.Voice || n == Noise.Blow; free.on = true; free.s = s; free.at = at; free.t = 0; free.life = big ? 1.5f : 1.05f; free.size = n == Noise.Blow ? 1.6f : big ? 1.25f : n == Noise.Breath || n == Noise.Chest ? .5f : .6f; free.a = a * (big ? .8f : .55f); free.seed = UnityEngine.Random.value * 6.28f;
            free.c = n == Noise.Growl || n == Noise.Blow ? Warm : n == Noise.Voice || n == Noise.Chest ? Gold : Cool;
        }
        static readonly Color Cool = new Color(.52f, .78f, .95f), Gold = new Color(1, .80f, .46f), Warm = new Color(1, .58f, .40f);

        // ---- learning: gone to where the sound was, and there it is ----
        void Learn(Src s, Hero P)
        {
            if (s.found || s.man != null || s.heard < HearingCore.Times || P.down || Steed.Riding || !Menus.On) return; float went = Flat(s.from, s.at) - s.d; if (!HearingCore.Found(s.heard, s.came, went, s.d, !s.behind, s.buried)) return; s.found = true; int n;
            if (s.kind == Box) { Vector3 at; object who; int id; bool shut; for (int i = 0; Cave.HearChest(i, out at, out who, out id, out shut); i++) if (who == s.who) chests[id] = Time.time + HearingCore.Again; n = HearingCore.Chest; }
            else { foreach (var d in Wild.Dens) if (d.f == s.foe) { if (d.heardAt > Time.time) return; d.heardAt = Time.time + HearingCore.Again; break; } n = HearingCore.Creature; }
            Teach(n, s.at + Vector3.up * (s.h + .4f));
        }
        /// points for something found by its sound. For what is still to come too, such as a thief: Hearing.Teach(HearingCore.Thief, where)
        public static void Teach(int points, Vector3 at)
        {
            int was = HearingCore.Level(Bag.Life(Key)); Bag.Learn(Key, points); Bag.Save(); int now = HearingCore.Level(Bag.Life(Key)); Pops.Say(at, "Found by ear", Pops.Good); if (now > was) Menus.Say("Hearing: " + Names[now - 1] + ". " + Brings[now - 1]);
        }

        // ---- the picture: one sheet of squares turned to the eye, filled anew while something is heard ----
        const int Squares = HearingCore.Most + HearingCore.Follow * 2; readonly Vector3[] vp = new Vector3[Squares * 4]; readonly Vector4[] vq = new Vector4[Squares * 4], vk = new Vector4[Squares * 4]; readonly Color[] vc = new Color[Squares * 4]; Mesh mesh; MeshRenderer sheet; int used, before;
        void Make()
        {
            var g = new GameObject("Sounds seen"); g.transform.SetParent(transform, false); mesh = new Mesh { name = "Sounds seen" }; mesh.MarkDynamic(); var ix = new int[Squares * 6]; for (int i = 0; i < Squares; i++) { int o = i * 6, v = i * 4; ix[o] = v; ix[o + 1] = v + 1; ix[o + 2] = v + 2; ix[o + 3] = v; ix[o + 4] = v + 2; ix[o + 5] = v + 3; }
            mesh.vertices = vp; mesh.colors = vc; mesh.SetUVs(0, vq); mesh.SetUVs(1, vk); mesh.SetTriangles(ix, 0, false); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 8000); g.AddComponent<MeshFilter>().sharedMesh = mesh; sheet = g.AddComponent<MeshRenderer>(); sheet.sharedMaterial = Mats.Get("SpireHearing"); sheet.shadowCastingMode = ShadowCastingMode.Off; sheet.receiveShadows = false; sheet.enabled = false;
        }
        void Square(Vector3 mid, Vector3 r, Vector3 u, float kind, float t, float blur, float seed, Color c, float a)
        {
            if (used >= Squares) return; int o = used++ * 4; c.a = a; for (int i = 0; i < 4; i++) { float x = i == 1 || i == 2 ? 1 : -1, y = i > 1 ? 1 : -1; vp[o + i] = mid + r * x + u * y; vq[o + i] = new Vector4(x, y, kind, t); vk[o + i] = new Vector4(blur, seed, 0, 0); vc[o + i] = c; }
        }
        void Draw(float dt)
        {
            bool busy = false; foreach (var r in rings) if (r.on) busy = true; foreach (var s in src) if (s.who != null && s.lit > 0) busy = true; if (!busy && used == 0) return; if (!sheet) Make(); used = 0; var C = Cam.C; if (!C || !Shown) { foreach (var r in rings) r.on = false; foreach (var s in src) s.lit = 0; foreach (var q in shells) if (q.s != null) Bare(q); sheet.enabled = false; return; }
            var T = C.transform; Vector3 right = T.right, up = T.up, eye = T.position; float blur = HearingCore.BlurRing[level]; foreach (var r in rings)
            {
                if (!r.on) continue; r.t += dt; if (r.t >= r.life) { r.on = false; r.s = null; continue; } float far = (r.at - eye).magnitude, s = Mathf.Min(r.size * 2.2f, Mathf.Max(r.size, far * .028f)); Square(r.at, right * s, up * s, 0, r.t / r.life, blur, r.seed, r.c, r.a);
            }
            foreach (var s in src)
            {
                if (s.who == null || s.lit <= 0) { if (s.shell != null) Bare(s.shell); continue; } s.lit -= dt / 2; if (level < 2) continue; if (s.foe != null) { if (!s.foe.Alive) { s.lit = 0; continue; } s.at = s.foe.pos; s.yaw = s.foe.a; } else if (s.man != null) { var at = NetPlay.I ? NetPlay.I.Where(s.man.id) : null; if (at == null) { s.lit = 0; continue; } s.at = at.Value; }
                float a = HearingCore.Clear(s.d, s.range * HearingCore.ShapeWithin) * s.need * Mathf.SmoothStep(0, 1, Mathf.Min(1, s.lit * 1.6f)); if (a < .02f) { if (s.shell != null) Bare(s.shell); continue; } var col = s.foe != null && s.foe.Hunting ? Warm : s.kind == Box ? Gold : Cool;
                if (level > 2 && s.foe != null && s.shell == null) Wear(s); if (s.shell != null) { col.a = 1; s.shell.m.SetColor(ColorId, col); s.shell.m.SetFloat(ShowId, a * .8f); }
                else
                {
                    // seen from the side it is long, from the front narrow; it looks to the side it goes to
                    var way = new Vector3(Mathf.Sin(s.yaw), 0, Mathf.Cos(s.yaw)); var flat = new Vector3(right.x, 0, right.z).normalized; float side = Vector3.Dot(way, flat), half = s.h * .55f, wide = s.kind == Beast ? s.h * .78f * Mathf.Lerp(.42f, 1, Mathf.Abs(side)) : s.kind == Bird ? half * Mathf.Lerp(.7f, 1, Mathf.Abs(side)) : s.kind == Low ? s.h * .95f : s.kind == Box ? s.h * .8f : half; if (side < 0 && (s.kind == Beast || s.kind == Bird)) wide = -wide;
                    Square(s.at + Vector3.up * (s.buried ? .1f : half * .95f), flat * wide, Vector3.up * half, s.kind, 0, HearingCore.BlurShape[level], 0, col, a * (level > 2 ? .55f : .38f));
                }
                if (level > 2 && s.kind != Box && !s.buried) Go(s, a, col, eye);
            }
            if (used == 0) { sheet.enabled = false; before = 0; return; } for (int i = used * 4; i < before * 4; i++) vp[i] = Vector3.zero; before = used; mesh.vertices = vp; mesh.colors = vc; mesh.SetUVs(0, vq); mesh.SetUVs(1, vk); sheet.enabled = true;
        }
        // a wisp in the air before it: where it means to go
        void Go(Src s, float a, Color c, Vector3 eye)
        {
            Vector3 to; if (s.foe is Animal b) to = b.Next - s.at; else if (s.foe is Gob g) to = g.Next - s.at; else if (s.man != null && s.speed > .3f) to = new Vector3(Mathf.Sin(s.yaw), 0, Mathf.Cos(s.yaw)); else return; to.y = 0; float l = to.magnitude; if (l < .4f) return; to /= l; float len = .35f + s.h * .35f; var mid = s.at + Vector3.up * s.h * .55f + to * (s.h * .55f + len); var u = Vector3.Cross(to, mid - eye).normalized * (.10f + .05f * s.h); Square(mid, to * len, u, Way, 0, .3f, 0, c, a * .5f);
        }

        // the creature's own body, drawn once more in one pale colour through everything (level 3). At most Bodies at once; the rest keep the painted shape
        void Wear(Src s)
        {
            Shell q = null; foreach (var e in shells) if (e.s == null) { q = e; break; } if (q == null) return; Transform root = null; if (s.foe is Animal a) root = a.Root; else if (s.foe.rig != null) root = s.foe.rig.root; if (!root) return; if (!q.m) { q.m = new Material(Mats.Get("SpireHearing", 1)) { name = "Heard" }; q.m.SetFloat("_Body", 1); }
            root.GetComponentsInChildren(false, found); q.on.Clear(); foreach (var r in found) { if (!(r is SkinnedMeshRenderer) && !(r is MeshRenderer) || q.on.Count >= 24) continue; var m = r.sharedMaterials; if (m.Length == 0 || m.Length > 2) continue; var n = new Material[m.Length + 1]; m.CopyTo(n, 0); n[m.Length] = q.m; r.sharedMaterials = n; q.on.Add(r); } found.Clear(); if (q.on.Count == 0) return; q.m.SetFloat(ShowId, 0); q.s = s; s.shell = q;
        }
        static void Bare(Shell q) { foreach (var r in q.on) { if (!r) continue; var m = r.sharedMaterials; int i = Array.IndexOf(m, q.m); if (i < 0) continue; var n = new Material[m.Length - 1]; for (int j = 0, k = 0; j < m.Length; j++) if (j != i) n[k++] = m[j]; r.sharedMaterials = n; } q.on.Clear(); if (q.s != null) q.s.shell = null; q.s = null; }

        // ---- for trying out: a rootling dug in close by. It comes out when somebody stands over it ----
        static Animal dug; void Hidden() { if (dug == null) return; if (!dug.Alive || dug.gone) { dug = null; return; } if (Flat(dug.pos, Fight.P.pos) > 2.2f) return; dug.Under(false); dug.Anger(); Fx.Dust(dug.pos, 10, 4); dug = null; }
        public static string Hide()
        {
            var P = Fight.P; if (!Wild.On || !Here) return "Only outside the gate or in a cave"; var k = Array.Find(Stiff.Kinds, q => q.id == "K_RTL"); if (k == null) return "No rootling here"; if (dug != null) return "One is there already"; var at = Vector3.zero; bool ok = false; float turn = UnityEngine.Random.value * 360;
            for (int i = 0; i < 48 && !ok; i++) { var p = P.pos + Quaternion.Euler(0, turn + i * 47, 0) * Vector3.forward * (9 - i * .08f); if (Cave.On && !Cave.HearOpen(p) || i < 24 && Cave.On && Free(P.pos, p, 1)) continue; var q = p; Game.I.Keep(ref q); if (Flat(p, q) > .5f) continue; at = q; ok = true; }
            if (!ok) return "No room for it here"; var d = new Den { k = k, c = at, extra = true }; Wild.Dens.Add(d); Wild.Wake(d, at); dug = d.f as Animal; if (dug == null) return "It did not come"; dug.Under(true); return "Dug in within nine metres. Walk about and look for it";
        }
    }

    public static partial class Cave
    {
        /// HEAR: is there no rock between the two
        public static bool HearFree(Vector3 a, Vector3 b)
        {
            if (!On || raw == null) return true; if (Maze) return See(a, b); float x = b.x - a.x, z = b.z - a.z; int n = Mathf.CeilToInt(Mathf.Sqrt(x * x + z * z) / .7f); for (int i = 1; i < n; i++) { float u = i / (float)n; if (Wall(a.x + x * u, a.z + z * u) > .1f) return false; }
            foreach (var G in S.doors) { if (G.o > .6f) continue; float s = Mathf.Sin(G.a), c = Mathf.Cos(G.a), ax = a.x - S.ox - G.x, az = a.z - S.oz - G.z, v0 = ax * s + az * c, v1 = v0 + x * s + z * c; if (v0 * v1 >= 0) continue; float u = v0 / (v0 - v1); if (Mathf.Abs((ax + x * u) * c - (az + z * u) * s) < G.w) return false; } return true;
        }
        /// HEAR: room for somebody to stand
        public static bool HearOpen(Vector3 p) { return !On || raw == null || (Maze ? !Stone(p) : Wall(p.x, p.z) < -.7f); }
        /// HEAR: the chests of this place, one after the other. False: no more
        public static bool HearChest(int i, out Vector3 at, out object who, out int id, out bool shut) { at = Vector3.zero; who = null; id = 0; shut = false; if (!On || raw == null || S.ch == null || i >= S.ch.Length) return false; var c = S.ch[i]; who = c; id = c.i > 99 ? 1000 + Number * 100 + i : c.i; shut = c.t && !Got(c); if (c.t) at = c.t.position; return true; }
    }

    public static partial class Menus
    {
        // the three steps of hearing, on the page of the life skills
        static void HearRanks(float X, float q, float ww)
        {
            int have = Bag.Life(Hearing.Key), l = HearingCore.Level(have); Mx.Section(X, q, ww, "Steps", true); q += 42; for (int i = 0; i < 3; i++) { bool has = l > i; Mx.Img(has ? "check" : "piprim", X + 2, q + 7, 20, 20, has ? Mx.InkGood : Mx.InkGold); Mx.Text(X + 34, q, ww - 150, 32, Hearing.Names[i], 20, has ? Mx.Ink : Mx.InkSoft, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(X + ww - 120, q, 120, 32, HearingCore.From[i] + " points", 17, Mx.InkSoft, TextAnchor.MiddleRight); q += 32; float th = Mx.Tall(Hearing.Brings[i], 17, ww - 34); Mx.Text(X + 34, q, ww - 34, th, Hearing.Brings[i], 17, has ? Mx.InkGood : Mx.InkSoft, TextAnchor.UpperLeft, null, true); q += th + 12; }
            Mx.Text(X, q + 4, ww, 28, "You have " + have + " points", 18, Mx.InkGold, TextAnchor.MiddleLeft, Mx.Bold);
        }
    }

    public static partial class Hud
    {
        // the developer menu, page Test
        static void DevHearing(float X, ref float y, float ww)
        {
            Title(X, ref y, "Hearing, " + Bag.Life(Hearing.Key) + " points"); int q = Row(X, ref y, ww, new[] { "As learned", "0", "1", "2", "3" }, Hearing.Try + 1, 5); if (q >= 0) Hearing.Try = q - 1; if (Btn(X, y, ww, 40, "Hide a creature close by", false, true, 18)) Game.Next = () => { Show(Panel.None); Note(Hearing.Hide(), 2.6f); }; y += 50;
        }
    }
}
