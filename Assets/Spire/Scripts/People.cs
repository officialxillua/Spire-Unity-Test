// The people of the game. One pair of bodies, a woman's and a man's, that every hero and every NPC can be made from. How somebody looks is one plain piece of data
// (PersonLook, saved as text); a Figure is that person standing in the world. How to use it: Assets/Spire/PEOPLE.md. The files in Resources/SpirePeople hold bodies, hair and recorded moves.
// All of them are adults: the limits in Morph() and Tall() keep height, legs, head, eyes and cheeks within grown-up measures, and Age runs from 20 to 70.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace SpireTest
{
    // one slider of the creator. zero: it runs from 0 to 100, all others from -100 to 100
    public class Knob { public string id, name, group; public bool zero, face; }
    public static class Knobs
    {
        public static readonly Knob[] All; static readonly Dictionary<string, int> at = new Dictionary<string, int>();
        const string Body = "Overall:height=Height,muscle=Muscle*,weight=Weight,soft=Softness|Head and neck:head=Head size,neck=Neck length,neckwidth=Neck width|Upper body:shoulders=Shoulders,chest=Chest,back=Back width,torso=Torso length,waist=Waist,belly=Belly|Arms:upperarms=Upper arms,forearms=Forearms,armlen=Arm length,hands=Hand size|Hips and legs:hips=Hips,butt=Butt,thighs=Thighs,calves=Calves,ankles=Ankles,leglen=Leg length,feet=Foot size";
        const string Face = "Shape:age=Age*,facewidth=Face width,cheekbones=Cheekbones,cheeks=Cheeks,jaw=Jaw,chin=Chin length,chinwidth=Chin width|Eyes:eyesize=Eye size,eyewidth=Eye width,eyeheight=Eye height,eyespace=Eye spacing,eyetilt=Eye tilt,browheight=Brow height|Nose:nosesize=Nose size,nosewidth=Nose width,nosebridge=Nose bridge,nosetip=Nose tip,noseheight=Nose height|Mouth:mouthwidth=Mouth width,mouthheight=Mouth height,lips=Lips|Ears:ears=Ear size,earpoint=Ear points*";
        static Knobs()
        {
            var L = new List<Knob>(); foreach (var page in new[] { Body, Face }) foreach (var g in page.Split('|')) { var q = g.Split(':'); foreach (var s in q[1].Split(',')) { var k = s.TrimEnd('*').Split('='); at[k[0]] = L.Count; L.Add(new Knob { id = k[0], name = k[1], group = q[0], zero = s.EndsWith("*"), face = page == Face }); } } All = L.ToArray();
        }
        public static int Find(string id) { int i; return at.TryGetValue(id, out i) ? i : -1; }
        public static int Fit(int i, int v) { return Mathf.Clamp(v, All[i].zero ? 0 : -100, 100); }
    }

    // how a person looks. Colours are written "#rrggbb"
    [Serializable]
    public class PersonLook : ISerializationCallbackReceiver
    {
        [Serializable] public class Slid { public string id; public int v; }
        public bool female; public List<Slid> sliders = new List<Slid>();              // only the sliders that are not at 0
        public int eye, brow, mouth;                                                  // Calm Sharp Bright, Soft Straight Bold, Calm Smile Stern
        public string skin = "#ffcdc0", eyeColor, browColor = "", hair, hairColor, tipColor = ""; // no brow or tip colour: that of the hair. No hair: bald
        public int makeup, makeupStrength = 100;                                      // women only: None Natural Rose Soft smoke Golden hour Berry. Strength 0 to 150, 100 is the look as it was drawn
        [NonSerialized] public int[] v = new int[Knobs.All.Length];

        public PersonLook() : this(true) { }
        // the standard person, where Reset leads back to
        public PersonLook(bool fem) { female = fem; eye = brow = fem ? 0 : 1; eyeColor = fem ? "#c8402f" : "#3f86d8"; hair = fem ? "pony" : "short"; hairColor = fem ? "#ffd36b" : "#2b3566"; }
        public int this[string id] { get { int i = Knobs.Find(id); return i < 0 ? 0 : v[i]; } set { int i = Knobs.Find(id); if (i >= 0) v[i] = Knobs.Fit(i, value); } }
        public void OnBeforeSerialize() { sliders.Clear(); for (int i = 0; i < v.Length; i++) if (v[i] != 0) sliders.Add(new Slid { id = Knobs.All[i].id, v = v[i] }); }
        public void OnAfterDeserialize() { v = new int[Knobs.All.Length]; foreach (var s in sliders) this[s.id] = s.v; }
        public string Save(bool pretty = false) { return JsonUtility.ToJson(this, pretty); }
        // null if the text is no person
        public static PersonLook Load(string json) { if (string.IsNullOrEmpty(json)) return null; try { return JsonUtility.FromJson<PersonLook>(json); } catch (ArgumentException) { return null; } }
        static float R { get { return UnityEngine.Random.value; } } static string Any(string[] a) { return a[UnityEngine.Random.Range(0, a.Length)]; }
        public static PersonLook Random(bool fem)
        {
            var l = new PersonLook(fem); for (int i = 0; i < l.v.Length; i++) l.v[i] = Knobs.Fit(i, Mathf.RoundToInt(Knobs.All[i].zero ? Mathf.Pow(R, 2.2f) * 85 : (R + R - 1) * 80));
            l.eye = UnityEngine.Random.Range(0, 3); l.brow = UnityEngine.Random.Range(0, 3); l.mouth = UnityEngine.Random.Range(0, 3); l.skin = Any(People.Skins); l.eyeColor = Any(People.Eyes); do l.hair = Any(Looks.Styles); while (Looks.Cut(l.hair, fem) != l.hair); l.hairColor = Any(People.Hairs); l.tipColor = R < .3f ? Any(People.Hairs) : ""; return l;
        }
    }

    // a ready face for the creator: everything on the page Face except the age, and the kind of eyes, brows and mouth. Colours, hair and makeup stay as they are
    public class FaceLook
    {
        public readonly string name; readonly int eye, brow, mouth; readonly int[] v = new int[Knobs.All.Length];
        FaceLook(string name, int eye, int brow, int mouth, string set) { this.name = name; this.eye = eye; this.brow = brow; this.mouth = mouth; foreach (var s in set.Split(' ')) { var q = s.Split('='); int i = Knobs.Find(q[0]); if (i >= 0) v[i] = int.Parse(q[1]); } }
        static bool Mine(int i) { return Knobs.All[i].face && Knobs.All[i].id != "age"; }
        public bool On(PersonLook l) { if (l.eye != eye || l.brow != brow || l.mouth != mouth) return false; for (int i = 0; i < v.Length; i++) if (Mine(i) && l.v[i] != v[i]) return false; return true; }
        public void Put(PersonLook l) { l.eye = eye; l.brow = brow; l.mouth = mouth; for (int i = 0; i < v.Length; i++) if (Mine(i)) l.v[i] = Knobs.Fit(i, v[i]); }
        public static FaceLook[] Of(bool fem) { return fem ? women : men; }
        static readonly FaceLook[] women = {
            new FaceLook("Sweetheart", 0, 0, 1, "facewidth=-6 cheekbones=20 cheeks=18 jaw=-40 chin=-32 chinwidth=-30 eyesize=-30 eyetilt=5 browheight=55 nosesize=-25 nosetip=15 noseheight=8 lips=5 mouthwidth=14 mouthheight=12"),
            new FaceLook("Elegant", 0, 0, 0, "facewidth=-30 cheekbones=40 cheeks=-20 jaw=-35 chinwidth=-25 eyewidth=16 eyetilt=32 browheight=60 nosewidth=-28 nosebridge=20 nosesize=-10 lips=24 mouthwidth=4 mouthheight=6 eyesize=-36"),
            new FaceLook("Fierce", 1, 2, 2, "facewidth=-12 cheekbones=60 cheeks=-34 jaw=-10 chin=-8 chinwidth=-14 eyesize=-40 eyewidth=18 eyetilt=60 browheight=22 nosebridge=24 nosewidth=-14 lips=34 mouthwidth=16 mouthheight=6"),
            new FaceLook("Gentle", 0, 0, 1, "facewidth=8 cheekbones=5 cheeks=30 jaw=-22 chin=-34 chinwidth=-8 eyesize=-32 eyetilt=-20 browheight=70 nosesize=-18 nosewidth=10 noseheight=6 lips=18 mouthwidth=22 mouthheight=14 eyewidth=2"),
            new FaceLook("Noble", 1, 1, 0, "facewidth=-20 cheekbones=30 cheeks=-14 jaw=-20 chin=8 chinwidth=-16 eyesize=-42 eyewidth=16 eyetilt=18 browheight=50 nosebridge=34 nosewidth=-24 lips=8 mouthwidth=-6"),
            new FaceLook("Fox", 1, 0, 1, "facewidth=-14 cheekbones=50 cheeks=-6 jaw=-50 chin=-14 chinwidth=-45 eyewidth=20 eyetilt=70 browheight=48 nosesize=-26 nosetip=24 lips=14 mouthwidth=26 mouthheight=10 eyesize=-34"),
            new FaceLook("Radiant", 0, 0, 1, "cheekbones=42 cheeks=4 jaw=-14 chin=-14 chinwidth=-8 eyesize=-32 eyewidth=10 eyetilt=24 browheight=62 nosewidth=26 nosebridge=-6 lips=60 mouthwidth=30 mouthheight=8"),
            new FaceLook("Dreamy", 0, 0, 0, "facewidth=-14 cheekbones=12 cheeks=10 jaw=-34 chin=-22 chinwidth=-26 eyesize=-26 eyewidth=4 eyetilt=-14 browheight=75 nosesize=-22 lips=30 mouthwidth=-14 mouthheight=10") };
        static readonly FaceLook[] men = {
            new FaceLook("Hero", 1, 1, 0, "facewidth=-4 cheekbones=20 cheeks=-10 jaw=10 chin=6 chinwidth=5 eyewidth=10 eyetilt=10 nosebridge=10 eyesize=-8"),
            new FaceLook("Prince", 0, 0, 1, "facewidth=-15 cheekbones=22 cheeks=-10 jaw=-18 chin=4 chinwidth=-15 eyesize=-10 eyewidth=8 eyetilt=6 browheight=10 nosewidth=-15 nosebridge=12 lips=10"),
            new FaceLook("Warrior", 1, 2, 2, "facewidth=10 cheekbones=30 cheeks=-20 jaw=35 chin=12 chinwidth=28 eyesize=-8 eyewidth=10 eyetilt=12 browheight=-15 nosesize=12 nosebridge=28 nosewidth=10 mouthwidth=12"),
            new FaceLook("Rogue", 1, 1, 1, "facewidth=-14 cheekbones=38 cheeks=-28 jaw=-4 chin=12 chinwidth=-14 eyewidth=14 eyetilt=35 browheight=-6 nosebridge=16 nosewidth=-14 mouthwidth=14 eyesize=-14"),
            new FaceLook("Gentle", 0, 0, 1, "facewidth=4 cheeks=10 jaw=-2 chin=-4 eyesize=-10 eyetilt=-14 browheight=14 nosewidth=6 lips=12 mouthwidth=8"),
            new FaceLook("Cold", 1, 1, 2, "facewidth=-20 cheekbones=34 cheeks=-26 jaw=-10 chin=16 chinwidth=-12 eyesize=-8 eyewidth=20 eyetilt=20 nosebridge=24 nosewidth=-22 lips=-5 mouthwidth=-6"),
            new FaceLook("Champion", 2, 2, 1, "facewidth=6 cheekbones=22 cheeks=-6 jaw=24 chin=8 chinwidth=18 eyesize=-14 eyewidth=8 eyetilt=8 nosewidth=20 nosesize=6 lips=28 mouthwidth=18"),
            new FaceLook("Scholar", 0, 0, 0, "facewidth=-12 cheekbones=12 cheeks=-14 jaw=-14 chin=8 chinwidth=-6 eyesize=-12 eyewidth=8 browheight=18 nosebridge=20 nosewidth=-12 noseheight=-4 lips=4") };
    }

    // reads one of the packed files. Arrays lie low bytes first, then high bytes
    class Unpack
    {
        readonly byte[] d; int o;
        public Unpack(byte[] packed) { using (var z = new GZipStream(new MemoryStream(packed), CompressionMode.Decompress)) using (var m = new MemoryStream()) { z.CopyTo(m); d = m.ToArray(); } }
        public Unpack(string name) { var t = Resources.Load<TextAsset>("SpirePeople/" + name); if (!t) throw new FileNotFoundException("Resources/SpirePeople/" + name + ".bytes is missing"); using (var z = new GZipStream(new MemoryStream(t.bytes), CompressionMode.Decompress)) using (var m = new MemoryStream()) { z.CopyTo(m); d = m.ToArray(); } Resources.UnloadAsset(t); }
        public int I() { o += 4; return BitConverter.ToInt32(d, o - 4); } public float F() { o += 4; return BitConverter.ToSingle(d, o - 4); } public Vector3 V() { float x = F(), y = F(); return new Vector3(x, y, F()); }
        public string S() { int l = d[o++]; o += l; return System.Text.Encoding.UTF8.GetString(d, o - l, l); }
        public byte[] Bytes(int n) { var a = new byte[n]; Buffer.BlockCopy(d, o, a, 0, n); o += n; return a; }
        public short[] Shorts(int n) { var a = new short[n]; for (int i = 0; i < n; i++) a[i] = (short)(d[o + i] | d[o + n + i] << 8); o += n * 2; return a; }
        // 16 bit numbers, each as the step from the one before it
        public int[] Deltas(int n, bool signed) { var a = new int[n]; int s = 0; for (int i = 0; i < n; i++) { s = s + (d[o + i] | d[o + n + i] << 8) & 0xffff; a[i] = signed ? (short)s : s; } o += n * 2; return a; }
        public Vector3[] Places(int n, float k) { var x = Shorts(n); var y = Shorts(n); var z = Shorts(n); var a = new Vector3[n]; for (int i = 0; i < n; i++) a[i] = new Vector3(x[i] * k, y[i] * k, z[i] * k); return a; }
        public Vector3[] Ways(int n) { var a = new Vector3[n]; for (int i = 0; i < n; i++) a[i] = new Vector3((sbyte)d[o + i], (sbyte)d[o + n + i], (sbyte)d[o + n * 2 + i]) / 127; o += n * 3; return a; }
        public int[] Tris(int n) { var a = new int[n]; for (int c = 0; c < 3; c++) { var s = Shorts(n / 3); for (int i = 0; i < s.Length; i++) a[i * 3 + c] = (ushort)s[i]; } return a; }
        public BoneWeight[] Weights(int n)
        {
            var a = new BoneWeight[n]; int j = o, w = o + n * 4; o += n * 8; for (int i = 0; i < n; i++) { float s = 1f / Mathf.Max(1, d[w + i] + d[w + n + i] + d[w + n * 2 + i] + d[w + n * 3 + i]); a[i] = new BoneWeight { boneIndex0 = d[j + i], boneIndex1 = d[j + n + i], boneIndex2 = d[j + n * 2 + i], boneIndex3 = d[j + n * 3 + i], weight0 = d[w + i] * s, weight1 = d[w + n + i] * s, weight2 = d[w + n * 2 + i] * s, weight3 = d[w + n * 3 + i] * s }; } return a;
        }
    }

    // one of the two bodies as it lies in its file, with everything that the sliders move
    public class BodyData
    {
        public class Morph { public string id; public float s; public Vector3[] joints; }
        public bool female; public int n; public float scale, ex, ey, my; public string[] names; public int[] up, tris; public Vector3[] J; public Vector4[] uv; public BoneWeight[] W; public Morph[] morphs; readonly Dictionary<string, int> at = new Dictionary<string, int>(); public readonly Dictionary<string, byte[]> extra = new Dictionary<string, byte[]>();
        public NativeArray<Vector3> rest, nor, low, mv; public NativeArray<ushort> tri, mi; public NativeArray<int> start;
        BoneWeight[] softW; public BoneWeight[] SoftW { get { return softW ?? (softW = FigureSoft.Weights(this, n, i => new Vector3(-uv[i].x, uv[i].y, uv[i].z), W, null)); } }
        public int Bone(string name) { int i; return at.TryGetValue(name, out i) ? i : -1; }
        public BodyData(bool fem)
        {
            female = fem; var u = new Unpack(fem ? "body_f" : "body_m"); n = u.I(); int nt = u.I(), nb = u.I(), nm = u.I(); scale = u.F(); ex = u.F(); ey = u.F(); my = u.F(); names = new string[nb]; up = new int[nb]; J = new Vector3[nb]; for (int i = 0; i < nb; i++) { names[i] = u.S(); at[names[i]] = i; up[i] = u.I(); J[i] = u.V(); }
            const Allocator A = Allocator.Persistent; var P = u.Places(n, 1 / 16000f); rest = new NativeArray<Vector3>(P, A); nor = new NativeArray<Vector3>(u.Ways(n), A); tris = u.Tris(nt); var t = new ushort[nt]; for (int i = 0; i < nt; i++) t[i] = (ushort)tris[i]; tri = new NativeArray<ushort>(t, A); W = u.Weights(n); var crease = u.Bytes(n);
            // the shader paints face, underwear and muscles by where a point lies on the resting body, counted with the figure's left as +x
            uv = new Vector4[n]; for (int i = 0; i < n; i++) uv[i] = new Vector4(-P[i].x, P[i].y, P[i].z, crease[i] / 255f);
            var V = new List<Vector3>(480000); var I = new List<ushort>(480000); int all = fem ? nm + 1 : nm; morphs = new Morph[all]; start = new NativeArray<int>(all + 1, A);
            for (int m = 0; m < nm; m++) { var q = morphs[m] = new Morph { id = u.S(), s = u.F() }; int c = u.I(), k = 0; foreach (var s in u.Shorts(c)) { k += (ushort)s; I.Add((ushort)k); } V.AddRange(u.Places(c, 1)); q.joints = u.Places(nb, 1); start[m + 1] = V.Count; }
            if (fem) { PeopleChest.Learn(P, tris); for (int i = 0; i < n; i++) { Vector3 d; if (PeopleChest.Shift(P[i], out d)) { I.Add((ushort)i); V.Add(d); } } morphs[nm] = new Morph { id = PeopleChest.Id, s = 1, joints = new Vector3[nb] }; start[nm + 1] = V.Count; }
            for (int e = u.I(); e > 0; e--) { var name = u.S(); extra[name] = u.Bytes(n); }
            mv = new NativeArray<Vector3>(V.ToArray(), A); mi = new NativeArray<ushort>(I.ToArray(), A); low = new NativeArray<Vector3>(n, A); new Facing { P = rest, tri = tri, o = low }.Run();
        }
        public void Drop() { if (!rest.IsCreated) return; rest.Dispose(); nor.Dispose(); low.Dispose(); mv.Dispose(); tri.Dispose(); mi.Dispose(); start.Dispose(); }
    }

    // which way a skin faces at every corner
    [BurstCompile(FloatMode = FloatMode.Fast, DisableSafetyChecks = true)]
    public struct Facing : IJob
    {
        [ReadOnly] public NativeArray<Vector3> P; [ReadOnly] public NativeArray<ushort> tri; public NativeArray<Vector3> o; public void Execute() { Of(P, tri, o); }
        public static Vector3 Unit(Vector3 v) { float m = (float)Math.Sqrt(v.x * v.x + v.y * v.y + v.z * v.z); return m > 0 ? v / m : v; }
        public static void Of(NativeArray<Vector3> P, NativeArray<ushort> tri, NativeArray<Vector3> o)
        {
            for (int i = 0; i < o.Length; i++) o[i] = new Vector3(0, 0, 0);
            for (int i = 0; i < tri.Length; i += 3) { int a = tri[i], b = tri[i + 1], c = tri[i + 2]; Vector3 p = P[a], u = P[b] - p, v = P[c] - p, q = new Vector3(u.y * v.z - u.z * v.y, u.z * v.x - u.x * v.z, u.x * v.y - u.y * v.x); o[a] += q; o[b] += q; o[c] += q; }
            for (int i = 0; i < o.Length; i++) o[i] = Unit(o[i]);
        }
    }

    // the skin after the sliders: every place moved, and which way it faces then
    [BurstCompile(FloatMode = FloatMode.Fast, DisableSafetyChecks = true)]
    public struct Shaping : IJob
    {
        [ReadOnly] public NativeArray<Vector3> rest, nor, low, mv; [ReadOnly] public NativeArray<ushort> tri, mi; [ReadOnly] public NativeArray<int> start; [ReadOnly] public NativeArray<float> w; public NativeArray<Vector3> P, N, now; public NativeArray<Vector4> T;
        static float Ease(float a, float b, float x) { x = (x - a) / (b - a); x = x < 0 ? 0 : x > 1 ? 1 : x; return x * x * (3 - 2 * x); }
        public void Execute()
        {
            for (int i = 0; i < P.Length; i++) P[i] = rest[i];
            for (int m = 0; m < w.Length; m++) { float k = w[m]; if (k != 0) for (int i = start[m]; i < start[m + 1]; i++) { int j = mi[i]; P[j] = P[j] + mv[i] * k; } }
            Facing.Of(P, tri, now);
            for (int i = 0; i < P.Length; i++)
            {
                var v = Facing.Unit(nor[i] + now[i] - low[i]); T[i] = new Vector4(v.x, v.y, v.z, 1);   // the ink line goes this way
                // light falls on a drawn face as on an egg, without the small forms of nose and eyes
                var r = rest[i]; float f = Ease(-.015f, .035f, r.z) * Ease(1.652f, 1.690f, r.y) * (1 - Ease(.078f, .094f, r.x < 0 ? -r.x : r.x)); if (f > 0) v = Facing.Unit(v + (Facing.Unit(new Vector3(r.x, (r.y - 1.735f) * .42f, r.z + .035f)) - v) * (f * .86f)); N[i] = v;
            }
        }
    }

    public static class People
    {
        public static readonly string[] Skins = { "#ffd9cd", "#ffcdc0", "#f3b89c", "#dc9a78", "#b87552", "#8a5239", "#5f3628" }, Eyes = { "#c8402f", "#3f86d8", "#3fa468", "#c98a2b", "#7d55c7", "#8a5a3c", "#7f8ea6", "#4be07a" }, Brows = { "#2a2430", "#5b3b2b", "#a9793e", "#d9c9a8", "#8f8c9a", "#a33b2e" }, Hairs = { "#2b3566", "#231c2a", "#8a5230", "#c04430", "#e8894a", "#ffd36b", "#efeaf6", "#4a3a86", "#3d7fb8", "#2f8f7a", "#d86a98", "#6d2036" };
        public static readonly string[] Styles = { "", "layer", "short", "bob", "long", "wavy", "pony", "side", "braid", "knot", "rule", "oneside", "twoplait", "broad", "steps", "plumb", "swallow", "drill", "strands", "fan", "wavy2", "forelocks", "twins", "bunfall", "bobtail", "mbun", "mback", "crest", "meye", "mop", "mband", "mbowl", "mwave", "mpart", "mcurt", "mlong1", "mlion", "mtail", "mknot", "mwind", "mside", "mullet", "mflat" }, StyleNames = { "Bald", "Swept layers", "Short and choppy", "Full bob", "Long and flowing", "Face-framing", "High ponytail", "Side ponytail", "Braid", "Topknot", "Ruler fringe", "Long, to one side", "Two small plaits", "Long and level", "Three lengths", "Straight down", "Bob with swallowtail", "Drill curls", "Loose strands", "Fanned out", "Every end curls", "Two forelocks", "Curled twin tails", "Buns, rest down", "Bob with a long secret", "Bun and one lock", "Thrown back", "Tall crest", "One eye off duty", "Curly mop", "Headband", "Bowl, no patience", "Side wave", "Long parting", "Wavy parting", "Long on one side", "Up front, down behind", "High tail", "Strict topknot", "Always windy", "Combed over", "Mullet, in earnest", "Flat top" };
        public static readonly string[] EyeNames = { "Calm", "Sharp", "Bright" }, BrowNames = { "Soft", "Straight", "Bold" }, MouthNames = { "Calm", "Smile", "Stern" }, MakeupNames = { "None", "Natural", "Rose", "Soft smoke", "Golden hour", "Berry" };
        // for every makeup: eyeshadow, lips, blush (a colour and how strong), and then eyeliner, freckles, beauty mark, shimmer
        static readonly Vector4[][] Makeups = {
            new Vector4[] { Vector4.zero, Vector4.zero, Vector4.zero, Vector4.zero },
            new Vector4[] { new Vector4(0.9f, 0.56f, 0.42f, 0.56f), new Vector4(0.88f, 0.42f, 0.4f, 0.58f), new Vector4(1f, 0.68f, 0.62f, 0.48f), new Vector4(0f, 0f, 0f, 0.52f) },
            new Vector4[] { new Vector4(0.93f, 0.36f, 0.56f, 0.62f), new Vector4(0.88f, 0.17f, 0.34f, 0.7f), new Vector4(1f, 0.56f, 0.68f, 0.58f), new Vector4(0f, 0f, 0f, 0.56f) },
            new Vector4[] { new Vector4(0.3f, 0.22f, 0.32f, 0.66f), new Vector4(0.7f, 0.38f, 0.36f, 0.66f), new Vector4(1f, 0.7f, 0.68f, 0.35f), new Vector4(0.8f, 0f, 0f, 0f) },
            new Vector4[] { new Vector4(0.9f, 0.58f, 0.18f, 0.67f), new Vector4(0.8f, 0.3f, 0.2f, 0.66f), new Vector4(1f, 0.66f, 0.52f, 0.47f), new Vector4(0f, 0.8f, 0f, 0.76f) },
            new Vector4[] { new Vector4(0.52f, 0.17f, 0.46f, 0.62f), new Vector4(0.55f, 0.05f, 0.2f, 0.73f), new Vector4(1f, 0.58f, 0.66f, 0.48f), new Vector4(0.8f, 0f, 1f, 0.36f) } };
        public static Vector4 Makeup(PersonLook l, int part) { if (!l.female || l.makeup <= 0 || l.makeup >= Makeups.Length) return Vector4.zero; var v = Makeups[l.makeup][part]; float k = Mathf.Clamp(l.makeupStrength, 0, 150) / 100f; return part < 3 ? new Vector4(v.x, v.y, v.z, Mathf.Min(1, v.w * k)) : new Vector4(Mathf.Min(1, v.x * k), Mathf.Min(1, v.y * k), Mathf.Min(1, v.z * k), Mathf.Min(1, v.w * k)); }

        static BodyData woman, man; static Texture2D parts; static readonly Dictionary<string, HairData> hairs = new Dictionary<string, HairData>();
        public static BodyData Body(bool fem) { return fem ? woman ?? (woman = new BodyData(true)) : man ?? (man = new BodyData(false)); }
        public static HairData Hair(string style) { HairData h; if (!hairs.TryGetValue(style, out h)) { System.Threading.Tasks.Task<HairData> t; if (coming.TryGetValue(style, out t)) { coming.Remove(style); try { h = t.Result; } catch (Exception) { h = null; } } hairs[style] = h = h ?? new HairData(style); } return h; }
        // while the game starts: all hair is unpacked on the other cores, and both bodies are read, so that nobody has to wait for them later
        static readonly Dictionary<string, System.Threading.Tasks.Task<HairData>> coming = new Dictionary<string, System.Threading.Tasks.Task<HairData>>();
        public static void Early() { var face = Parts; foreach (var n in new[] { "SpirePerson", "SpireWear" }) Mats.Get(n); foreach (var s in Styles) { if (s == "" || hairs.ContainsKey(s) || coming.ContainsKey(s)) continue; var a = Resources.Load<TextAsset>("SpirePeople/hair_" + s); if (!a) continue; var b = a.bytes; Resources.UnloadAsset(a); string n = s; coming[s] = System.Threading.Tasks.Task.Run(() => new HairData(n, b)); } /* the first woman and the first man cost far more than all who follow: they are made here, where nobody waits for a picture */ foreach (bool fem in new[] { true, false }) { var l = From(Looks.Fresh("healer", fem), fem); l.hair = ""; new Figure(l).Destroy(); } }
        // red the iris, green the white of the eye, blue the dark lines
        public static Texture2D Parts { get { if (!parts) { parts = new Texture2D(2, 2, TextureFormat.RGBA32, true, true) { name = "Face parts" }; parts.LoadImage(Resources.Load<TextAsset>("SpirePeople/faceparts").bytes); parts.wrapMode = TextureWrapMode.Clamp; parts.filterMode = FilterMode.Trilinear; parts.anisoLevel = 6; } return parts; } }
        // a ready person: Resources/SpirePeople/Presets/<name>.json, written by hand or copied from Dev mode
        public static PersonLook Preset(string name) { var t = Resources.Load<TextAsset>("SpirePeople/Presets/" + name); var l = t ? PersonLook.Load(t.text) : null; if (l == null) Debug.LogWarning("Spire: no person called " + name + " in Resources/SpirePeople/Presets"); return l ?? new PersonLook(true); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { Drop(); Application.quitting -= Drop; Application.quitting += Drop; }
        static void Drop() { Figure.FreeAll(); if (woman != null) woman.Drop(); if (man != null) man.Drop(); woman = man = null; hairs.Clear(); coming.Clear(); parts = null; Moves.Forget(); Blows.Forget(); WearData.Forget(); HelmData.Forget(); }

        // a person out of the short description of a look (Look): what other players send, and what townspeople are thought up with. And the other way round
        static string Hex(Color c) { return "#" + ColorUtility.ToHtmlStringRGB(c).ToLowerInvariant(); } static int Part(float v) { return Mathf.RoundToInt(Mathf.Clamp(v, -1, 1) * 100); }
        public static PersonLook From(Look o, bool fem)
        {
            var l = new PersonLook(fem) { skin = Hex(o.skin), eyeColor = Hex(o.eye), hairColor = Hex(o.hair), tipColor = o.fade ? Hex(o.tip) : "", hair = o.style >= 0 && o.style < Looks.Styles.Length ? Looks.Cut(o.style, fem) : "", eye = Mathf.Clamp(o.eyes, 0, 2), brow = Mathf.Clamp(o.brows, 0, 2) };
            l["height"] = Part(o.height); l["weight"] = Part(o.fat * .8f); l["muscle"] = Part(o.muscle); l["head"] = Part(o.head); l["shoulders"] = Part(o.shoulders + o.strong * .4f); l["chest"] = Part(o.chest); l["waist"] = Part(o.waist); l["hips"] = Part(o.hips + o.curve * .4f); l["upperarms"] = Part(o.arms); l["leglen"] = Part(o.legs); l["thighs"] = Part(o.thighs); l["eyesize"] = Part(o.eyeSize); l["mouthwidth"] = Part(o.mouth); return l;
        }
        public static Look Short(PersonLook l)
        {
            Func<string, Color> C = h => { Color c; return ColorUtility.TryParseHtmlString(h, out c) ? c : Color.grey; }; int st = Array.IndexOf(Looks.Styles, Looks.Cut(l.hair, l.female)); bool tip = !string.IsNullOrEmpty(l.tipColor);
            return new Look { skin = C(l.skin), eye = C(l.eyeColor), hair = C(l.hairColor), tip = C(tip ? l.tipColor : l.hairColor), fade = tip, style = Mathf.Max(0, st), eyes = l.eye, brows = l.brow, height = l["height"] / 100f, fat = Mathf.Clamp(l["weight"] / 80f, -1, 1), muscle = l["muscle"] / 100f, head = l["head"] / 100f, shoulders = l["shoulders"] / 100f, chest = l["chest"] / 100f, waist = l["waist"] / 100f, hips = l["hips"] / 100f, arms = l["upperarms"] / 100f, legs = l["leglen"] / 100f, thighs = l["thighs"] / 100f, eyeSize = l["eyesize"] / 100f, mouth = l["mouthwidth"] / 100f };
        }

        // ---- how far a slider goes ----
        // Dalton's own settings from 28 December are the standard faces: the sliders start from there
        static float Base(bool fem, string m)
        {
            if (fem) switch (m) { case "eyesize": return 30; case "eyespace": return -100; case "eyetilt": return -57; case "browheight": return -76; case "nosesize": return -34; case "mouthwidth": return -22; case "lips": return 41; }
            else switch (m) { case "eyesize": return 11; case "eyespace": return -80; } return 0;
        }
        public static float Curve(bool fem, string m, float w)
        {
            if (m == "head") return w * (w > 0 ? .35f : .8f); if (w > 0) return m == "eyesize" || m == "cheeks" ? w * .5f : w;
            switch (m) { case "weight": return w * .45f; case "leglen": return w * .35f; case "lips": case "nosesize": case "jaw": return w * .6f; case "chest": case "hips": case "butt": return fem ? w * .5f : w; case "torso": case "armlen": case "belly": return w * .5f; } return w;
        }
        static float Less(bool fem, string m, float v) { if (v > 0 && m == "eyesize") return fem ? .12f : .3f; if (v > 0 && m == "eyewidth") return .5f; /* eyes grow only a little beyond the standard ones, never huge */ float b = Base(fem, m); return b * v > 0 ? Mathf.Max(.3f, 1 - Mathf.Abs(b) / 130) : 1; }
        public static float Morph(PersonLook l, string m) { if (m == PeopleChest.Id) return PeopleChest.Of(l); float v = l[m]; return Curve(l.female, m, Base(l.female, m) / 100) + Curve(l.female, m, v / 100 * Less(l.female, m, v)); }
        public static float BrowY(PersonLook l) { float v = l["browheight"]; return (Base(l.female, "browheight") + v * Less(l.female, "browheight", v)) / 100 * .007f; }
        public static float Tall(int v) { return v / 100f * (v < 0 ? .055f : .085f); }
        // what stands beside a slider
        public static string Show(PersonLook l, int i) { string id = Knobs.All[i].id; int v = l.v[i]; return id == "age" ? Mathf.FloorToInt(20.5f + v * .5f).ToString() : id == "height" ? Mathf.RoundToInt((l.female ? 175 : 185) * (1 + Tall(v))) + " cm" : v.ToString(); }

        // the shaders think in the colours of the screen, so these go to them untouched, as plain numbers
        public static Vector4 Ink(string hex, float k = 1) { Color c; if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.grey; return new Vector4(c.r * k, c.g * k, c.b * k, 1); }
    }

    // a person standing in the world. Make one, call Follow or Drive on its walk every frame, and Destroy it at the end
    public class Figure
    {
        public readonly Transform root; public Transform[] bones; public PersonLook look; public BodyData body; public Vector3[] J; public float size = 1, armX; public Walk walk; public FigureHair hair; public FigureSoft soft; public Transform[] skins; /* skins: the bones and behind them the soft places */
        Mesh mesh; SkinnedMeshRenderer skin; Material mat; public FigureWear wear; public FigureHelm helm; string cap = ""; string dress = ""; public bool held; public bool plain; /* far off: hair and cloth do not swing */ public bool later; /* KIT-CORES: hair is worked out on another core. Not the hero */ public float over; public SkinnedMeshRenderer Skin { get { return skin; } } /* held: a Rig decides where the bones are. over: how high above the ground */ int[] had; int head; readonly List<Transform> made = new List<Transform>(); NativeArray<Vector3> P, N, now; NativeArray<Vector4> T; NativeArray<float> w;
        // where every bone is and how it is turned, counted from the feet in the body's own measure
        public Vector3[] at; public Quaternion[] rot; public int Head { get { return head; } }

        static readonly List<Figure> all = new List<Figure>(); public static void FreeAll() { foreach (var f in all) f.Free(); all.Clear(); }
        void Free() { if (hair != null) hair.Free(); if (wear != null) wear.Free(); if (P.IsCreated) { P.Dispose(); N.Dispose(); now.Dispose(); T.Dispose(); w.Dispose(); } }
        public Figure(PersonLook l, Transform up = null) { all.Add(this); root = new GameObject("Person").transform; root.SetParent(up, false); Wear(l); }
        // ---- Juno (Calm.cs): a body made in parts. Run 7: one dressing step of a townsperson took 14 to 23 ms in a single picture, and the step that makes the body is the large one.
        // Figure(sex, up) makes nothing yet; More(until) does the parts of Build one after the other and stops when the clock says so (it gives true while something is left).
        // When it is through, the figure is what Build left it, and Wear(look) goes on from there without building again. Build itself runs the same parts in one go, as before.
        IEnumerator<int> parts_;
        public Figure(bool female, Transform up) { all.Add(this); root = new GameObject("Person").transform; root.SetParent(up, false); parts_ = BuildParts(female).GetEnumerator(); }
        public bool More(long until) { if (parts_ == null) return false; do { if (!parts_.MoveNext()) { parts_ = null; return false; } } while (System.Diagnostics.Stopwatch.GetTimestamp() < until); return true; }
        static readonly Unity.Profiling.ProfilerMarker markBones = new Unity.Profiling.ProfilerMarker("Spire body made: joints"), markSkin = new Unity.Profiling.ProfilerMarker("Spire body made: skin and mesh"), markSoft = new Unity.Profiling.ProfilerMarker("Spire body made: soft parts, paint, walk"), markLists = new Unity.Profiling.ProfilerMarker("Spire body made: lists");
        // takes on a look. Only what has changed is worked out anew
        public void Wear(PersonLook l)
        {
            look = l; if (body == null || body.female != l.female) Build(l.female); bool same = had != null; if (same) for (int i = 0; i < had.Length; i++) if (had[i] != l.v[i]) { same = false; break; } Lean.Lap("body, made"); if (!same) Shape(); Lean.Lap("body, shaped");
            string style = Looks.Cut(l.hair, l.female); if (hair != null && hair.d.style != style) { if (Seen) Rays.Rest(); hair.Destroy(); hair = null; if (style == "" && helm != null) helm.Over(null); } bool fresh = hair == null && style != ""; if (fresh) { hair = new FigureHair(this, People.Hair(style)); if (helm != null) hair.Under(helm.h); } if (hair != null && (fresh || !same)) hair.Fit(); Paint(); Lean.Lap("hair");
        }
        // puts on an outfit (Gowns, Resources/SpireWear). Empty: only the underwear
        public void Dress(string id, bool later = false) /* later: its shape is asked for in a step of its own */
        {
            id = id ?? ""; int bar = id.IndexOf('|'); string top = bar < 0 ? "" : id.Substring(bar + 1); if (bar >= 0) id = id.Substring(0, bar); if (top != cap) { cap = top; Crown(); } if (id == dress && (id != "" || wear != null)) return; dress = id; Clothe(); Lean.Lap("outfit, on the body"); if (wear != null && !later) wear.Shape(); Lean.Lap("outfit, shaped");
        }
        // the helmet, by the name of the outfit it belongs to, and the hair beneath it
        // can somebody see it already? Then the rays have to rest while it changes
        bool Seen { get { return root && root.gameObject.activeInHierarchy && Time.frameCount > born; } } readonly int born = Time.frameCount;
        void Crown() { if (Seen) Rays.Rest(); if (helm != null) { var old = helm; helm = null; old.skin.enabled = false; Later.Do(4, old.Destroy); } var h = cap == "" ? null : HelmData.Get(cap, body.female); if (h != null) { helm = new FigureHelm(this, h); helm.Shape(); } if (hair != null) { hair.Under(h); hair.Fit(); hair.fresh = true; } }
        void Clothe() { if (Seen) Rays.Rest(); if (wear != null) { var old = wear; wear = null; old.skin.enabled = false; if (old.hang) old.hang.enabled = false; Later.Do(4, old.Destroy); /* the rays must not look at a body that changes its shape: that stops the graphics card. So they rest for a few pictures */ Rays.Rest(); } Lean.Lap(""); var d = WearData.Get(dress == "" && WearData.Has("under") ? "under" : dress, body.female); /* undressed: the underwear is an outfit too */ Lean.Lap("outfit, read"); if (d != null) wear = new FigureWear(this, d); Lean.Lap("outfit, made"); Cover(d != null ? d.skin : body.tris); }
        // how much of the skin is shown. A body that somebody sees gets another mesh for it, and the old one stays until the graphics card is through with it: to exchange the triangles under its hands stops the card
        void Cover(int[] t)
        {
            if (!Seen || !Rays.Busy || skin.sharedMesh != mesh) { mesh.triangles = t; return; } var old = mesh; mesh = UnityEngine.Object.Instantiate(old); mesh.name = "Person"; mesh.MarkDynamic(); mesh.triangles = t; skin.sharedMesh = mesh; Later.Do(6, () => { if (old) UnityEngine.Object.Destroy(old); });
        }
        public IEnumerable<Renderer> Renderers { get { yield return skin; if (hair != null) yield return hair.Skin; if (helm != null) yield return helm.skin; if (wear != null) { yield return wear.skin; if (wear.hang) yield return wear.hang; } } }
        static readonly Mesh[] first = new Mesh[2];
        void Build(bool fem) { foreach (var p in BuildParts(fem)) { } }
        IEnumerable<int> BuildParts(bool fem) // Juno: the lines of Build, with a place to stop between them and after every eight joints; the marks show which of them is the large one
        {
            markLists.Begin(); Clear(); body = People.Body(fem); int nb = body.J.Length; const Allocator A = Allocator.Persistent; P = new NativeArray<Vector3>(body.n, A); N = new NativeArray<Vector3>(body.n, A); now = new NativeArray<Vector3>(body.n, A); T = new NativeArray<Vector4>(body.n, A); w = new NativeArray<float>(body.morphs.Length, A);
            head = body.Bone("Head"); J = new Vector3[nb]; at = new Vector3[nb]; rot = new Quaternion[nb]; bones = new Transform[nb]; markLists.End(); yield return 0; for (int i = 0; i < nb; i++) { markBones.Begin(); bones[i] = Bone(body.names[i]); markBones.End(); if ((i & 7) == 7) yield return 1; } yield return 1; markSkin.Begin(); var g = new GameObject("Body"); g.transform.SetParent(root, false); skin = g.AddComponent<SkinnedMeshRenderer>(); // the first of each is put together from the numbers, all who follow are copies of it: that is many times faster
            int kind = fem ? 0 : 1; if (!first[kind]) { var m = first[kind] = new Mesh { name = "Person" }; m.SetVertices(body.rest); m.SetNormals(body.nor); m.SetTangents(T); m.SetUVs(0, body.uv); m.boneWeights = body.SoftW; m.triangles = body.tris; }
            markSkin.End(); yield return 2; markSkin.Begin(); mesh = UnityEngine.Object.Instantiate(first[kind]); mesh.name = "Person"; mesh.MarkDynamic(); markSkin.End(); yield return 3; markSoft.Begin(); soft = new FigureSoft(this); skins = soft.With(bones); markSoft.End(); yield return 4; markSoft.Begin(); mat = new Material(Mats.Get("SpirePerson")) { name = "Person" }; mat.SetTexture("_Parts", People.Parts); skin.sharedMaterial = mat; markSoft.End(); yield return 5; markSoft.Begin(); walk = new Walk(this); markSoft.End(); yield return 6; had = null; if (dress != "") Clothe(); if (cap != "") { helm = null; var h = HelmData.Get(cap, fem); if (h != null) helm = new FigureHelm(this, h); }
        }
        public Transform Bone(string name) { var t = new GameObject(name).transform; t.SetParent(root, false); made.Add(t); return t; }
        public void Unbone(Transform t) { made.Remove(t); if (t) UnityEngine.Object.Destroy(t.gameObject); }
        public void Soft(SkinnedMeshRenderer s) { s.quality = SkinQuality.Bone4; s.rootBone = root; s.localBounds = new Bounds(new Vector3(0, 1, 0), new Vector3(2.6f, 2.8f, 2.6f)); }
        void Shape()
        {
            had = (int[])look.v.Clone(); Array.Copy(body.J, J, J.Length); for (int m = 0; m < body.morphs.Length; m++) { var q = body.morphs[m]; float k = w[m] = People.Morph(look, q.id) * q.s; if (k != 0) for (int i = 0; i < J.Length; i++) J[i] += q.joints[i] * k; }
            new Shaping { rest = body.rest, nor = body.nor, low = body.low, mv = body.mv, tri = body.tri, mi = body.mi, start = body.start, w = w, P = P, N = N, now = now, T = T }.Run();
            mesh.SetVertices(P); mesh.SetNormals(N); mesh.SetTangents(T); mesh.bindposes = soft.Rest(); mesh.RecalculateBounds(); skin.bones = skins; skin.sharedMesh = mesh; Soft(skin);
            size = body.scale * (1 + People.Tall(look["height"])); root.localScale = Vector3.one * size;
            // how much wider the hips are than the standard ones: the arms keep clear of them
            float a = 0, b = 0; for (int i = 0; i < body.n; i += 3) { var r = body.rest[i]; if (r.y > .92f && r.y < 1.10f && r.x > -.26f && r.x < 0) { a = Mathf.Max(a, Mathf.Abs(P[i].x)); b = Mathf.Max(b, -r.x); } } armX = Mathf.Max(0, (a - b) * 1.5f) + (wear != null ? wear.d.arm : 0); walk.Legs(); if (wear != null) wear.Shape(); if (helm != null) helm.Shape();
        }
        void Paint()
        {
            var l = look; string hc = string.IsNullOrEmpty(l.hairColor) ? "#2a2430" : l.hairColor; mat.SetFloat("_Musc", l["muscle"] / 100f); mat.SetFloat("_Male", l.female ? 0 : 1); mat.SetFloat("_Age", l["age"] / 100f); mat.SetFloat("_BrowY", People.BrowY(l)); mat.SetVector("_SkinC", People.Ink(l.skin)); mat.SetVector("_EyeC", People.Ink(l.eyeColor)); mat.SetVector("_HairC", string.IsNullOrEmpty(l.browColor) ? People.Ink(hc, .62f) : People.Ink(l.browColor));
            mat.SetVector("_Scalp", hair != null ? People.Ink(hc, .84f) : Vector4.zero); mat.SetVector("_Pick", new Vector4(Mathf.Clamp(l.eye, 0, 2), Mathf.Clamp(l.brow, 0, 2), Mathf.Clamp(l.mouth, 0, 2), 0)); mat.SetVector("_Face0", new Vector4(body.ex, body.ey, body.my, 0)); mat.SetVector("_MkL", People.Makeup(l, 0)); mat.SetVector("_MkP", People.Makeup(l, 1)); mat.SetVector("_MkB", People.Makeup(l, 2)); mat.SetVector("_MkX", People.Makeup(l, 3)); if (hair != null) hair.Paint(People.Ink(hc), People.Ink(string.IsNullOrEmpty(l.tipColor) ? hc : l.tipColor));
        }
        // hands the bones to Unity, and lets the hair swing
        public void Pose(float dt, float clock) { Lean.Bones.Begin(); for (int i = 0; i < bones.Length; i++) bones[i].SetLocalPositionAndRotation(at[i], rot[i]); soft.Swing(dt); Lean.Bones.End(); Lean.Hair.Begin(); if (hair != null) { if (plain) hair.fresh = true; hair.Swing(plain ? 0 : dt, clock); } if (helm != null) { if (plain) helm.Still(); helm.Swing(plain ? 0 : dt); } Lean.Hair.End(); Lean.Wear.Begin(); if (wear != null && !plain) wear.Swing(dt); Lean.Wear.End(); if (later && (!plain || Lean.Batch <= 1)) Lean.Send(); /* begin now. KIT-SEND */ }
        public void Chain(int i) { int u = body.up[i]; at[i] = at[u] + rot[u] * (J[i] - J[u]); } public NativeArray<Vector3> Places { get { return P; } }
        // the middle of the face over the feet, in the measure of the world
        public float FaceY { get { return (J[head].y + .075f) * size; } }
        // the bone of a name, to hang something on it: "RightHand", "Head", "Spine"
        public Transform Find(string bone) { int i = body.Bone(bone); return i < 0 ? null : bones[i]; }
        public void Show(bool on) { if (root.gameObject.activeSelf != on) { root.gameObject.SetActive(on); if (on) Still(); } }
        public void Still() { walk.Still(); soft.Still(); if (wear != null) wear.Still(); }
        void Clear()
        {
            if (hair != null) { hair.Destroy(); hair = null; } if (wear != null) { wear.Destroy(); wear = null; } if (helm != null) { helm.Destroy(); helm = null; } if (body == null) return; foreach (var t in made) if (t) UnityEngine.Object.Destroy(t.gameObject); made.Clear(); if (skin) UnityEngine.Object.Destroy(skin.gameObject); UnityEngine.Object.Destroy(mesh); UnityEngine.Object.Destroy(mat); Free(); body = null;
        }
        public void Destroy() { all.Remove(this); Clear(); if (root) UnityEngine.Object.Destroy(root.gameObject); }
    }
}
