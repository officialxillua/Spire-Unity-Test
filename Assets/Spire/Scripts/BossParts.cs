// Parts of a boss that break off, in the game (Abel, 31 December). The numbers, the table and the rules are in PartsCore.cs, what becomes of the body in PartsShape.cs.
// Other files only call in here, each line marked PART: Hit (Foe.Hurt, Animal.Hurt), Own and Area (Hero.cs: how the blow was struck), Weight and Trick (which blow a boss picks),
// Item (MenusData.cs: the piece in the bag), Wares (MenusTown.cs: what a smith makes of it), DevParts (DevMenu.cs). While On is false, or nobody fights a boss, each of them does nothing.
// Nothing here runs for a boss who is not near, and nothing makes garbage while nothing breaks.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    [DefaultExecutionOrder(60)] // after the fight is reckoned
    public class BossParts : MonoBehaviour
    {
        public static bool On = true;
        // ---- a boss in the fight ----
        class One
        {
            public Foe f; public PartBoss B; public PartFight F; public float own; public bool over; public readonly int[] shown = new int[PartRules.Most]; public readonly float[] at = new float[PartRules.Most * 3], wide = new float[PartRules.Most]; public int seenAt = -1;
            // the body: one skin with joints, or loose pieces
            public SkinnedMeshRenderer skin; public Transform[] bones; public Matrix4x4[] bind; public Transform root; public Mesh whole, mine; public readonly PartShape[] shape = new PartShape[PartRules.Most]; public readonly GameObject[] crack = new GameObject[PartRules.Most], cap = new GameObject[PartRules.Most]; public readonly List<Mesh> made = new List<Mesh>(); public Raw raw; public readonly Raw[] raws = new Raw[PartRules.Most];
        }
        class Raw { public Vector3[] P, N; public int[] X; public BoneWeight[] W; public byte[] bone; public float[] p, n; }
        class Fallen { public Transform t; public Vector3 v, axis; public float spin, life, half; public Quaternion rest; public bool lies; public Mesh m, c; }
        static readonly List<One> all = new List<One>(); static readonly List<Fallen> lying = new List<Fallen>(); static float scan, owe; static int place; static NetRoom room; static Pop word; static One wordOf; static bool own, area; /// developer menu: names and how far each part is, always
        public static bool Show;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { all.Clear(); lying.Clear(); room = null; word = null; book = null; Show = false; if (Application.isBatchMode) return; var g = new GameObject("Parts of bosses"); DontDestroyOnLoad(g); g.AddComponent<BossParts>(); }

        // ---- who has parts ----
        static string Key(Foe f)
        {
            var an = f as Animal; if (an != null) return an.K.m == "q13" ? "moss" : an.K.id; if (f is Ogre) return "brogmar"; if (f.type == "boss" && f.name == null && !f.clone && !f.helper && f.GetType() == typeof(Foe) && Game.Now == Mode.Spire) return DB.Floors[Fight.Floor - 1].theme; return null;
        }
        static One Of(Foe f) { for (int i = 0; i < all.Count; i++) if (all[i].f == f) return all[i]; return null; }
        static void Scan()
        {
            foreach (var f in Fight.Foes)
            {
                if (!f.Alive || Of(f) != null) continue; var b = PartRules.Of(Key(f)); if (b == null) continue; var o = new One { f = f, B = b }; if (!Body(o)) continue; var q = o; o.F = new PartFight(b, -1, f.max, 0, UnityEngine.Random.Range(1, int.MaxValue)); o.F.Broke += (i, loud) => Off(q, i, loud); o.F.Whole += () => Mended(q); all.Add(o);
            }
        }
        static bool Body(One o)
        {
            var an = o.f as Animal; var root = an != null ? an.Root : o.f.rig != null ? o.f.rig.root : null; if (!root) return false; o.root = root; if (an != null && an.K.m[0] == 'c') return true; // loose pieces: children in the order of Stiff
            o.skin = o.f.rig != null && o.f.rig.beast != null ? o.f.rig.beast.skin : root.GetComponentInChildren<SkinnedMeshRenderer>(); if (!o.skin || !o.skin.sharedMesh || !o.skin.sharedMesh.isReadable) return false; o.whole = o.skin.sharedMesh; o.bones = o.skin.bones; o.bind = o.whole.bindposes; foreach (var p in o.B.parts) if (p.bone >= o.bones.Length || p.bone < 0) return false; return true;
        }
        static MeshFilter Bit(One o, int i) { return i >= 0 && i < o.root.childCount ? o.root.GetChild(i).GetComponent<MeshFilter>() : null; }
        // how a part's place in the mesh lies in the world just now
        static Matrix4x4 Lies(One o, int part) { int b = o.B.parts[part].bone; if (o.skin) return o.bones[b].localToWorldMatrix * o.bind[b]; var t = b < o.root.childCount ? o.root.GetChild(b) : o.root; return t.localToWorldMatrix; }
        static void Places(One o) { if (o.seenAt == Time.frameCount || !o.root) return; o.seenAt = Time.frameCount; for (int i = 0; i < o.B.parts.Length; i++) { var d = o.B.parts[i]; var m = Lies(o, i); var p = m.MultiplyPoint3x4(new Vector3(d.at[0], d.at[1], d.at[2])); o.at[i * 3] = p.x; o.at[i * 3 + 1] = p.y; o.at[i * 3 + 2] = p.z; o.wide[i] = d.wide * m.GetColumn(1).magnitude * 1.2f; } }
        static Vector3 Place(One o, int i) { Places(o); return new Vector3(o.at[i * 3], o.at[i * 3 + 1], o.at[i * 3 + 2]); }

        // ---- what the blows say (PART) ----
        /// the hero's own blow is about to land, struck by his own hand and aim; the next one is an area
        public static void Own() { own = !Fight.Served; } public static void Area() { area = true; }
        static int Aimed(One o) { Places(o); var e = Cam.Eye; var l = Cam.Look; return PartRules.ByEye(e.x, e.y, e.z, l.x, l.y, l.z, o.at, o.wide, o.B.parts.Length, o.F.Mask); }
        static int Beside(One o, float yaw) { return PartRules.BySide(o.B, o.F.Mask, (yaw + Mathf.PI - o.f.a) * Mathf.Rad2Deg); }
        /// a blow of this game landed on somebody: dmg as it was reckoned, yaw the way it went
        public static void Hit(Foe f, float dmg, float yaw)
        {
            bool mine = own, wide = area; own = area = false; if (all.Count == 0 || !On || NetFoes.Remote) return; var o = Of(f); if (o == null || o.over) return; dmg = Mathf.Min(dmg, Mathf.Max(0, f.hp)); o.own += dmg;
            int i = mine && !wide ? Aimed(o) : -1; if (i < 0) i = Beside(o, yaw); if (i >= 0) o.F.Hit(i, dmg * (mine && !wide ? 1 : PartRules.Half), NetRoom.Now);
        }
        /// how much more often a boss picks this blow: 0 never
        public static float Weight(Foe f, string blow) { if (all.Count == 0) return 1; var o = Of(f); return o == null ? 1 : PartRules.Weight(o.B, o.F.Mask, blow); }
        /// its waiting time until the same blow may come again, shorter for those that stand in for a lost one
        public static float Wait(Foe f, string blow) { return Weight(f, blow) > 1 ? PartRules.Sooner : 1; }
        /// may a lord of the Spire still do what he does beside his blows?
        public static bool Trick(Foe f) { return Weight(f, "trick") > 0; }
        /// an animal's blows within reach: what is lost goes out, what stands in for it lies in the hat twice
        public static void Pick(Foe f, List<WildAt> L) { if (all.Count == 0) return; var o = Of(f); if (o == null || o.F.Mask == 0) return; for (int i = L.Count - 1; i >= 0; i--) { float w = PartRules.Weight(o.B, o.F.Mask, L[i].n); if (w <= 0) L.RemoveAt(i); else if (w > 1) L.Add(L[i]); } }

        // ---- once a picture ----
        void Update()
        {
            own = area = false; Room_(); float dt = Mathf.Min(Time.deltaTime, .1f); int here = (int)Game.Now * 1000 + (Cave.On ? 100 + Cave.Number : Game.Now == Mode.Spire ? Fight.Floor : 0); if (here != place) { place = here; foreach (var q in lying) Gone(q); lying.Clear(); } for (int i = lying.Count - 1; i >= 0; i--) if (!Fall(lying[i], dt)) { Gone(lying[i]); lying.RemoveAt(i); }
            if (!On) { if (all.Count > 0) { foreach (var o in all) Drop(o); all.Clear(); } Word(); return; }
            if ((scan -= Time.unscaledDeltaTime) <= 0) { scan = .3f; Scan(); } if (all.Count == 0) { Word(); Owed(); return; } double now = NetRoom.Now;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var o = all[i]; var f = o.f; if (!f.Alive) { if (!o.over) { o.over = true; if (f.hp <= 0) Fell(o); } if (f.gone || !o.root) { Drop(o); all.RemoveAt(i); } continue; }
                int leader, den = NetFoes.Where(f, out leader); o.F.Den = den; if (o.F.Fight == 0) o.F.Lives(f.max); /* a helper may make it stronger at the start */ if (room != null) o.F.Called(room.Me); o.F.Leads(den < 0 || room == null || leader == room.Me, now);
                if (Wild.On && o.F.Lead && o.F.Fight != 0 && !f.Hunting && f.hp >= f.max * .999f) { o.F.Anew(); o.own = 0; }
                for (int p = 0; p < o.B.parts.Length; p++) { int s = o.F.Step(p); if (s != o.shown[p] && s < 4) Cracked(o, p, s); }
                if (den >= 0 && room != null) { var w = o.F.Word(now); if (w != null) Say(o, w, leader); }
            }
            Word();
        }
        void OnDestroy() { if (room != null) room.Told -= Told; room = null; foreach (var o in all) Drop(o); all.Clear(); foreach (var q in lying) Gone(q); lying.Clear(); }

        // ---- the words of the others ----
        static void Room_() { var r = NetPlay.Served ? NetPlay.Live : null; if (r == room) return; if (room != null) room.Told -= Told; room = r; if (room != null) room.Told += Told; }
        static void Say(One o, string w, int leader)
        {
            if (!o.F.Lead) { SeenWords.Tell(room, leader, w, true); return; } int n = 0; foreach (var p in room.Peers.Values) { if (p.last == null || p.last.place != 0) continue; float x = p.last.x - o.f.pos.x, z = p.last.z - o.f.pos.z; if (x * x + z * z < 100 * 100 && n++ < 16) SeenWords.Tell(room, p.id, w, false); }
        }
        static void Told(NetPeer p, string m)
        {
            bool his; int den; if (all.Count == 0 || !PartFight.Is(m, out his, out den)) return; for (int i = 0; i < all.Count; i++) { var o = all[i]; if (o.over || o.F.Den != den) continue; int leader; if (NetFoes.Where(o.f, out leader) != den) return; o.F.Called(room.Me); o.F.Hear(p.id, m, leader, o.f.hp / Mathf.Max(1, o.f.max), NetRoom.Now); return; }
        }

        // ---- cracks, and the moment it breaks ----
        static PartShape Shape(One o, int i)
        {
            if (o.shape[i] != null) return o.shape[i]; var d = o.B.parts[i]; Mesh m = o.skin ? o.whole : null; Raw r = o.skin ? o.raw : null; if (!o.skin) { var q = Bit(o, d.bone); if (!q || !q.sharedMesh || !q.sharedMesh.isReadable) return null; m = q.sharedMesh; }
            if (r == null)
            {
                r = new Raw { P = m.vertices, N = m.normals, X = m.triangles }; int n = r.P.Length; r.p = new float[n * 3]; r.n = new float[n * 3]; r.bone = new byte[n]; if (o.skin) r.W = m.boneWeights; for (int k = 0; k < n; k++) { var p = r.P[k]; var q = r.N[k]; r.p[k * 3] = p.x; r.p[k * 3 + 1] = p.y; r.p[k * 3 + 2] = p.z; r.n[k * 3] = q.x; r.n[k * 3 + 1] = q.y; r.n[k * 3 + 2] = q.z; r.bone[k] = (byte)(r.W != null ? Most(r.W[k]) : d.bone); } if (o.skin) o.raw = r; else o.raws[i] = r;
            }
            return o.shape[i] = new PartShape(r.p, r.n, r.X, r.bone, o.skin ? o.bones.Length - 2 : 99, d);
        }
        static int Most(BoneWeight w) { int b = w.boneIndex0; float m = w.weight0; if (w.weight1 > m) { m = w.weight1; b = w.boneIndex1; } if (w.weight2 > m) { m = w.weight2; b = w.boneIndex2; } if (w.weight3 > m) b = w.boneIndex3; return b; }
        static Color32 Hex(string s, float glow = 0) { Color32 c = Looks.Hex(s); c.a = (byte)(glow * 255); return c; }
        // a small mesh in one colour, that goes along with the body
        static GameObject Lay(One o, int part, PartMesh p, Color32 c, string name)
        {
            if (p.Count == 0) return null; var d = o.B.parts[part]; var m = new Mesh { name = name }; int n = p.Count; var P = new Vector3[n]; var N = new Vector3[n]; var T = new Vector4[n]; var C = new Color32[n]; var U = new List<Vector4>(n); for (int i = 0; i < n; i++) { P[i] = new Vector3(p.P[i * 3], p.P[i * 3 + 1], p.P[i * 3 + 2]); N[i] = new Vector3(p.N[i * 3], p.N[i * 3 + 1], p.N[i * 3 + 2]); T[i] = new Vector4(N[i].x, N[i].y, N[i].z, 1); C[i] = c; U.Add(new Vector4(0, o.skin && !Plain(o) ? -1 : 0, 0, 0)); }
            if (n > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.vertices = P; m.normals = N; m.tangents = T; m.colors32 = C; m.SetUVs(0, U); m.SetUVs(1, P); m.SetUVs(2, N); o.made.Add(m); var g = new GameObject(name);
            if (o.skin) { var W = new BoneWeight[n]; for (int i = 0; i < n; i++) W[i] = p.from[i] >= 0 ? o.raw.W[p.from[i]] : new BoneWeight { boneIndex0 = d.bone, weight0 = 1 }; m.boneWeights = W; m.bindposes = o.bind; m.triangles = p.I.ToArray(); m.RecalculateBounds(); g.transform.SetParent(o.skin.transform.parent, false); var s = g.AddComponent<SkinnedMeshRenderer>(); s.sharedMaterial = o.skin.sharedMaterial; s.bones = o.bones; s.rootBone = o.skin.rootBone; s.sharedMesh = m; s.localBounds = o.skin.localBounds; s.updateWhenOffscreen = false; }
            else { m.triangles = p.I.ToArray(); m.RecalculateBounds(); g.transform.SetParent(Bit(o, d.bone).transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Actor; }
            return g;
        }
        // the four-legged ones without a painted skin take their colours from the corners anyway
        static bool Plain(One o) { return o.skin.sharedMaterial && o.skin.sharedMaterial.shader.name == "Spire/Paint"; }
        static bool Near(One o) { return Fight.P != null && (o.f.pos - Fight.P.pos).sqrMagnitude < 60 * 60; }
        static void Cracked(One o, int i, int s)
        {
            bool more = s > o.shown[i]; o.shown[i] = s; if (o.crack[i]) Destroy(o.crack[i]); o.crack[i] = null; if (s < 1 || !Near(o)) { if (s > 0) o.shown[i] = 0; return; } var q = Shape(o, i); if (q == null) return; var d = o.B.parts[i]; bool bright = Looks.Hex(d.crack).maxColorComponent > .7f; o.crack[i] = Lay(o, i, q.Cracks(s), Hex(d.crack, bright ? .5f : 0), "Cracks"); if (!more) return;
            var at = Place(o, i); Fx.Bits(at, 5 + 4 * s, Looks.Hex(d.fresh), 2.5f, 9, .7f, .045f); Sfx.Play("mt_" + d.stuff + "_l", .25f + .08f * s, 1.15f - .1f * s, at);
        }
        // it is off. loud: it happened now; else one came late and only sees what is left
        static void Off(One o, int i, bool loud)
        {
            o.shown[i] = 4; if (!o.root) return; if (o.crack[i]) Destroy(o.crack[i]); o.crack[i] = null; var d = o.B.parts[i]; var q = Shape(o, i); if (q != null) try { if (loud) Throw(o, i, q); Stump(o, i, q); } catch (Exception e) { Debug.LogException(e); }
            if (o.F.Lead) { Who_(); Book.Broken(o.B.key, o.F.Mask); Keep(); } if (!loud) return;
            if (o.F.Lead) { var an = o.f as Animal; if (an != null) an.Daze(PartRules.Stagger); else o.f.PartOff(PartRules.Stagger); } if (!Near(o)) return; var at = Place(o, i); Fx.Bits(at, 26, Looks.Hex(d.fresh), 5, 9, 1, .06f); Fx.Burst(at, 18, Looks.Hex(d.fresh), 5, 6, .6f); Fx.Dust(o.f.pos, 10, 5); Fight.Stop(.09f); Fight.Shake(.55f); Sfx.Play("mt_" + d.stuff + "_h", .6f, .8f, at); Sfx.Play("boom", .4f, 1.15f, at);
            Pops.Say(at, d.say + " broken", Pops.Good); Hud.Note(PartRules.Says(o.B, i), 2.6f);
        }
        static void Stump(One o, int i, PartShape q)
        {
            var d = o.B.parts[i]; if (o.skin)
            {
                // a copy of this one body, its corners drawn together at the cut; a second part goes into the same copy
                if (!o.mine) { o.mine = Instantiate(o.whole); o.mine.name = o.whole.name + ", broken"; o.made.Add(o.mine); } var P = o.mine.vertices; var N = o.mine.normals; var p = (float[])o.raw.p.Clone(); var n = (float[])o.raw.n.Clone(); q.Stump(p, n); for (int k = 0; k < P.Length; k++) if (q.In[k] != 0) { P[k] = new Vector3(p[k * 3], p[k * 3 + 1], p[k * 3 + 2]); N[k] = new Vector3(n[k * 3], n[k * 3 + 1], n[k * 3 + 2]); } o.mine.vertices = P; o.mine.normals = N; o.skin.sharedMesh = o.mine;
            }
            else
            {
                var t = Bit(o, d.bone); var r = o.raws[i]; if (r == null || r.P.Length != t.sharedMesh.vertexCount) return; var m = Instantiate(t.sharedMesh); o.made.Add(m); var p = (float[])r.p.Clone(); var n = (float[])r.n.Clone(); q.Stump(p, n); var P = new Vector3[r.P.Length]; var N = new Vector3[P.Length]; for (int k = 0; k < P.Length; k++) { P[k] = new Vector3(p[k * 3], p[k * 3 + 1], p[k * 3 + 2]); N[k] = new Vector3(n[k * 3], n[k * 3 + 1], n[k * 3 + 2]); } m.vertices = P; m.normals = N; was[t] = t.sharedMesh; t.sharedMesh = m;
            }
            o.cap[i] = Lay(o, i, q.Cap(false), Hex(d.fresh, d.fresh == "#ff9a3c" ? .5f : 0), "Fresh break");
        }
        static readonly Dictionary<MeshFilter, Mesh> was = new Dictionary<MeshFilter, Mesh>();
        // a new fight: whole again
        static void Mended(One o)
        {
            for (int i = 0; i < PartRules.Most; i++) { if (o.crack[i]) Destroy(o.crack[i]); if (o.cap[i]) Destroy(o.cap[i]); o.crack[i] = o.cap[i] = null; o.shown[i] = 0; } if (o.skin) { o.skin.sharedMesh = o.whole; o.mine = null; } else if (o.root) foreach (var d in o.B.parts) { var t = Bit(o, d.bone); Mesh m; if (t && was.TryGetValue(t, out m)) { t.sharedMesh = m; was.Remove(t); } } Free(o); o.own = 0;
        }
        static void Free(One o) { foreach (var m in o.made) if (m) Destroy(m); o.made.Clear(); }
        static void Drop(One o) { if (!o.over && o.root && !o.f.gone) Mended(o); else { if (!o.skin && o.root) foreach (var d in o.B.parts) { var t = Bit(o, d.bone); if (t) was.Remove(t); } Free(o); } if (was.Count > 0 && all.Count <= 1) was.Clear(); if (wordOf == o) wordOf = null; }

        // ---- the piece: one simple arc, then it lies still ----
        static void Throw(One o, int i, PartShape q)
        {
            if (!Near(o)) return; var d = o.B.parts[i]; var p = q.Piece(); if (p.Count == 0) return; var c = PartShape.Middle(p); var mid = new Vector3(c[0], c[1], c[2]); var src = o.skin ? o.whole : Bit(o, d.bone).sharedMesh; var m = Loose(p, mid, src, null); var k = Lies(o, i); var g = new GameObject(d.say + " of " + o.B.name); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = o.skin ? o.skin.sharedMaterial : Mats.Actor;
            var t = g.transform; t.position = k.MultiplyPoint3x4(mid); Vector3 f = k.GetColumn(2), u = k.GetColumn(1); if (f.sqrMagnitude > 1e-8f && u.sqrMagnitude > 1e-8f) t.rotation = Quaternion.LookRotation(f, u); t.localScale = new Vector3(k.GetColumn(0).magnitude, u.magnitude, f.magnitude);
            Mesh e = null; var cap = q.Cap(true); if (cap.Count > 0) { var C = new Color32[cap.Count]; var h = Hex(d.fresh); for (int j = 0; j < C.Length; j++) C[j] = h; e = Loose(cap, mid, null, C); if (!o.skin || Plain(o)) e.SetUVs(0, new List<Vector4>(new Vector4[cap.Count])); var w = new GameObject("Fresh break"); w.transform.SetParent(t, false); w.AddComponent<MeshFilter>().sharedMesh = e; w.AddComponent<MeshRenderer>().sharedMaterial = g.GetComponent<MeshRenderer>().sharedMaterial; }
            // it lies on its flattest side
            var s = Vector3.Scale(m.bounds.size, t.localScale); var flat = s.x <= s.y && s.x <= s.z ? Vector3.right : s.y <= s.z ? Vector3.up : Vector3.forward; var away = t.position - o.f.pos; away.y = 0; if (away.sqrMagnitude < .04f) away = Quaternion.Euler(0, UnityEngine.Random.value * 360, 0) * Vector3.forward; away = away.normalized;
            var side = Quaternion.Euler(0, UnityEngine.Random.Range(-40f, 40f), 0) * away; lying.Add(new Fallen { t = t, v = side * 3.6f + Vector3.up * 4.2f, axis = Vector3.Cross(Vector3.up, side), spin = 300, life = 75, half = Mathf.Min(s.x, Mathf.Min(s.y, s.z)) * .5f, rest = Quaternion.FromToRotation(t.rotation * flat, (t.rotation * flat).y < 0 ? Vector3.down : Vector3.up) * t.rotation, m = m, c = e }); if (lying.Count > 6) { Gone(lying[0]); lying.RemoveAt(0); }
        }
        static Mesh Loose(PartMesh p, Vector3 mid, Mesh src, Color32[] plain)
        {
            int n = p.Count; var P = new Vector3[n]; var N = new Vector3[n]; var T = new Vector4[n]; var R = new Vector3[n]; var U = new List<Vector4>(n); var C = plain ?? new Color32[n]; List<Vector4> su = null; Color32[] sc = null; Vector4[] st = null; if (src) { su = new List<Vector4>(); src.GetUVs(0, su); sc = src.colors32; st = src.tangents; }
            for (int i = 0; i < n; i++) { R[i] = new Vector3(p.P[i * 3], p.P[i * 3 + 1], p.P[i * 3 + 2]); P[i] = R[i] - mid; N[i] = new Vector3(p.N[i * 3], p.N[i * 3 + 1], p.N[i * 3 + 2]); int k = p.from[i]; T[i] = st != null && st.Length > 0 ? st[k] : new Vector4(N[i].x, N[i].y, N[i].z, 1); U.Add(su != null && su.Count > 0 ? su[k] : new Vector4(0, -1, 0, 0)); if (sc != null && sc.Length > 0) C[i] = sc[k]; }
            var m = new Mesh { name = "Piece" }; if (n > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.vertices = P; m.normals = N; m.tangents = T; m.colors32 = C; m.SetUVs(0, U); m.SetUVs(1, R); m.SetUVs(2, N); m.triangles = p.I.ToArray(); m.RecalculateBounds(); return m;
        }
        static bool Fall(Fallen q, float dt)
        {
            if (!q.t) return false; q.life -= dt; if (q.life <= 0 || Fight.P != null && (q.t.position - Fight.P.pos).sqrMagnitude > 120 * 120) return false; if (q.lies) { if (q.life < 1.5f) q.t.position += Vector3.down * dt * (q.half + .2f); else if (q.t.rotation != q.rest) q.t.rotation = Quaternion.Slerp(q.t.rotation, q.rest, 1 - Mathf.Exp(-14 * dt)); return true; }
            float k = Fight.stop > 0 ? .08f : 1; dt *= k; q.v += Vector3.down * 14 * dt; var p = q.t.position + q.v * dt; var keep = new Vector3(p.x, 0, p.z); if (Game.I) Game.I.Keep(ref keep); p.x = keep.x; p.z = keep.z; if (!Wild.On) { float r = new Vector2(p.x, p.z).magnitude; if (r > 13.5f) { p.x *= 13.5f / r; p.z *= 13.5f / r; } } q.t.rotation = Quaternion.AngleAxis(q.spin * dt, q.axis) * q.t.rotation; float y = Wild.Y(p.x, p.z) + q.half * .8f; if (p.y <= y && q.v.y < 0) { p.y = y; q.lies = true; Fx.Dust(p, 7, 2.5f, .7f); Sfx.Play("land", .4f, .8f, p); } q.t.position = p; return true;
        }
        static void Gone(Fallen q) { if (q.t) Destroy(q.t.gameObject); if (q.m) Destroy(q.m); if (q.c) Destroy(q.c); }

        // ---- the small word at the part one aims at: one word, used again and again ----
        static void Word()
        {
            One o = null; int i = -1; if (On && all.Count > 0 && !Hud.Open && !Dev.NoText && Fight.P != null && !Fight.P.down) { float best = 30 * 30; foreach (var q in all) { if (q.over || !q.root || !q.F.Live(NetRoom.Now)) continue; float d = (q.f.pos - Fight.P.pos).sqrMagnitude; if (d > best || !Wild.On && !q.f.Hittable) continue; int k = Aimed(q); if (k >= 0) { best = d; o = q; i = k; } } }
            if (Show && Dev.Allowed) Tell(); if (i < 0) { if (word != null) { Pops.All.Remove(word); word = null; } wordOf = null; return; } if (word == null) word = new Pop { c = new Color(1, .97f, .90f, 1), size = 21 }; if (!Pops.All.Contains(word)) Pops.All.Add(word); word.t = .3f; /* it stands, it does not rise */ word.p = Place(o, i); word.s = o.B.parts[i].say; wordOf = o;
        }
        static float tellAt; static void Tell() { foreach (var o in all) { if (o.over || !o.root) continue; for (int i = 0; i < o.B.parts.Length; i++) Fx.Ring(Place(o, i), o.wide[i] * .95f, o.wide[i], o.F.Off(i) ? Fx.White : Color.Lerp(Fx.Gold, Fx.Fire, o.F.Done(i)), .6f, .6f); } if (Time.time < tellAt) return; tellAt = Time.time + .8f; foreach (var o in all) if (!o.over && o.root) for (int i = 0; i < o.B.parts.Length; i++) Pops.Say(Place(o, i), o.B.parts[i].say + " " + Mathf.RoundToInt(o.F.Done(i) * 100) + " %", Pops.Block); }

        // ---- the piece for everybody who helped, once a day for each boss ----
        static PartBook book; static string whose; static string Key_ { get { return Who.P + "spire.unity.parts"; } }
        /// what was broken and who has which piece, in one place (also for whoever wants to bring a boss back with a broken horn: Book.Last)
        public static PartBook Book { get { Who_(); return book; } }
        static void Who_() { if (book != null && whose == Who.P) return; whose = Who.P; PartBook b = null; var s = PlayerPrefs.GetString(Key_, ""); if (s != "") try { b = JsonUtility.FromJson<PartBook>(s); } catch (Exception) { } book = PartBook.Mend(b); }
        static void Keep() { if (book == null || In.Robot || Who.Between || Menus.Showing || whose != Who.P) return; PlayerPrefs.SetString(Key_, JsonUtility.ToJson(book)); PlayerPrefs.Save(); }
        static int Today { get { return PartRules.Day(DateTimeOffset.UtcNow.ToUnixTimeSeconds()); } }
        static void Fell(One o)
        {
            if (!Menus.On || In.Robot) return; var k = Book.Fell(o.B, o.F.Mask, o.own, o.f.max, Today); if (k == null) { if (o.F.Mask != 0 && PartRules.Helped(o.own, o.f.max)) Bag.Tell(o.B.what + ": one a day"); return; } Give(k); Keep();
        }
        static void Give(string k) { if (Bag.Put(k, 1, true) > 0) Sfx.Play("coin", .5f); else { Book.Owe(k); Bag.Tell(PartRules.OfItem(k).what + " waits for room in your bag"); } }
        // a full bag loses nothing
        static void Owed() { if ((owe -= Time.unscaledDeltaTime) > 0) return; owe = 4; if (!Menus.On || In.Robot || Fight.P == null || Game.Now == Mode.Pick || Book.owed.Length == 0 || Bag.Full) return; var k = Book.Paid(); if (k != null) { Give(k); Keep(); } }

        // ---- in the bag, and at the smith ----
        static readonly Dictionary<string, ItemD> items = new Dictionary<string, ItemD>();
        /// MD.Item asks here for a name it does not know. Null: not one of mine
        public static ItemD Item(string k)
        {
            if (k == null || k.Length < 6 || k[0] != 'b') return null; ItemD i; if (items.TryGetValue(k, out i)) return i; var b = PartRules.OfItem(k); if (b == null) return null; return items[k] = new ItemD { k = k, n = b.what, t = b.text + " A smith knows what to make of it.", kind = "smith", v = b.worth, r = b.rare, ic = b.ic };
        }
        /// what comes of a piece, for this class
        public static int Code(PartBoss b, string id) { int c = b.place == 7 ? Gear.Spire(id, b.kind) : Gear.Code(b.place, b.kind); return c != 0 ? c : Gear.Code(1, 29 + Mathf.Clamp(b.kind, 0, 2)); }
        static readonly Dictionary<int, RecipeD> recipes = new Dictionary<int, RecipeD>(); static string recipesOf = "";
        /// a smith makes the gear of the Spire out of a piece one has: surely that one, where the lord himself leaves it only by luck
        public static void Wares(ShopD s, string id, Action<int, RecipeD> add)
        {
            if (!On || s.k != "smith") return; if (recipesOf != id) { recipes.Clear(); recipesOf = id; } foreach (var b in PartRules.All)
            {
                if (Bag.Count(b.item) < 1) continue; int c = Code(b, id); RecipeD r; if (!recipes.TryGetValue(c, out r)) { r = Gear.Recipe(id, c); var l = new List<string>(r.i); l.Insert(0, b.item + " 1"); r.i = l.ToArray(); recipes[c] = r; } add(c, r);
            }
        }

        // ---- developer menu ----
        static One Nearest() { One o = null; float d = 1e9f; foreach (var q in all) { if (q.over || Fight.P == null) continue; float m = (q.f.pos - Fight.P.pos).sqrMagnitude; if (m < d) { d = m; o = q; } } return o; }
        public static string[] DevNames() { var o = Nearest(); return o == null ? new string[0] : Array.ConvertAll(o.B.parts, p => p.say); }
        public static void DevBreak(int i) { var o = Nearest(); if (o == null) return; if (!o.F.Lead) Hud.Note("Another game leads this boss", 2); else if (!o.F.Force(i)) Hud.Note("Off already, or too few blows would be left", 2); }
        public static void DevAgain() { book = new PartBook(); whose = Who.P; Keep(); } public static void DevPieces() { foreach (var b in PartRules.All) if (Bag.Count(b.item) < 1) Bag.Put(b.item, 1); }
    }

    public static partial class Hud
    {
        /// developer menu, page Test
        static void DevParts(float X, ref float y, float ww)
        {
#if UNITY_EDITOR
            Title(X, ref y, "Parts of a boss"); var N = BossParts.DevNames(); if (N.Length == 0) { Text(X, y, ww, 30, "No boss with parts near you", 17, Dim, TextAnchor.MiddleLeft); y += 34; } else { int q = Row(X, ref y, ww, Array.ConvertAll(N, n => "Break: " + n), -1, 3); if (q >= 0) { int i = q; Game.Next = () => { Show(Panel.None); BossParts.DevBreak(i); }; } }
            if (Tick_(X, y, ww / 2, "Show what is hit", BossParts.Show)) BossParts.Show = !BossParts.Show; if (Tick_(X + ww / 2, y, ww / 2, "Parts break", BossParts.On)) BossParts.On = !BossParts.On; y += 46; int z = Row(X, ref y, ww, new[] { "One of each piece", "New pieces today" }, -1, 2); if (z == 0) BossParts.DevPieces(); if (z == 1) BossParts.DevAgain();
#endif
        }
    }
}
