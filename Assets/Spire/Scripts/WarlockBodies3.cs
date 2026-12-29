// Grudge, the Warlock's third pet (key 9), in the place of Scruff: a tall demon in black iron and worn violet cloth, with a two-handed axe. By Terry.
// His axe broke once. The Warlock's light holds the edge to the rest of it, and the same light runs in the cracks of his iron. That is what binds him, and he keeps count.
// One skin over bones, like the heroes, so that elbows and knees bend round. The shape was sculpted outside and lies in Resources/SpirePets/grudge.bytes; paint and colours are the game's own.
// Every movement is made: keys on a time line (Clips), the axe leads and the hands go where it is, the feet stay where they are put. Nothing is left to physics but the lag of cloth, hair and tail.
// Two looks on the same bones and moves: grudge_wild.bytes (bare and horned, all violet, with the body and face of our heroes: that skin is a second block in the file, painted by their own shader, as Cinder's is) and the first one, grudge.bytes. Which one: WarlockWays.GrudgeWild in WarlockGrudge.cs.
// He faces +z, his right is +x, lengths are metres. 2.33 m to the crown, 2.53 m to the tips of the horns.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public class DemonBody : PetBody2
    {
        // ---- the bones, in the order of the file ----
        const int Hips = 0, Belly = 1, Chest = 2, Neck = 3, Head = 4, Jaw = 5, Pad = 6, Arm = 8, Elb = 10, Fore = 12, Turn = 14, Hand = 16, Fing = 18, Tip = 20, Thumb = 22, Thigh = 24, Knee = 26, Shin = 28, Foot = 30, Toe = 32, Axe = 34, Tail = 35, Front = 42, Back = 46, Cape = 54, Tress = 64, Bones = 68;
        const float UpA = .37f, LoA = .35f, UpL = .55f, LoL = .54f, Ankle = .11f, Ball = .13f, Ref = .35f, Blade = 1.44f;

        // ---- the sculpted shape ----
        static Vector3[] J; // the same bones for both looks
        static readonly DemonShape[] shapes = { new DemonShape("grudge"), new DemonShape("grudge_wild") }; readonly DemonShape shape = shapes[WarlockWays.GrudgeWild ? 1 : 0]; bool Wild { get { return shape == shapes[1]; } }
        static readonly Color Violet = new Color(.52f, .28f, 1); Color Hue { get { return Wild ? Violet : Fx.Hex; } }
        class DemonShape
        {
        readonly string file; public Mesh mesh; public List<Vector3> P, N; public List<Vector4> T4, U; public List<Color32> C; public BoneWeight[] W; public List<int> I; public Mesh bare; public List<Vector3> P2 = new List<Vector3>(), N2 = new List<Vector3>(); public List<Vector4> T2 = new List<Vector4>(), R2 = new List<Vector4>(); public BoneWeight[] W2; public List<int> I2 = new List<int>(); Vector4 face; Material paint; public DemonShape(string file) { this.file = file; }
        public bool Load()
        {
            if (mesh) return true; if (P == null)
            {
                var ta = Resources.Load<TextAsset>("SpirePets/" + file); if (!ta) { Debug.LogError("Spire: Resources/SpirePets/" + file + ".bytes is missing"); return false; }
                var d = ta.bytes; int o = 0; Func<int> Int = () => { o += 4; return BitConverter.ToInt32(d, o - 4); }; Func<float> F = () => { o += 4; return BitConverter.ToSingle(d, o - 4); }; Func<Vector3> V = () => { float x = F(), y = F(), z = F(); return new Vector3(x, y, z); }; if (Int() != 0x31474452) return false; int nv = Int(), ni = Int(), nb = Int(); J = new Vector3[nb]; for (int i = 0; i < nb; i++) J[i] = V();
                P = new List<Vector3>(nv); N = new List<Vector3>(nv); T4 = new List<Vector4>(nv); U = new List<Vector4>(nv); C = new List<Color32>(nv); W = new BoneWeight[nv]; I = new List<int>(ni);
                for (int i = 0; i < nv; i++) { P.Add(V()); N.Add(new Vector3((sbyte)d[o], (sbyte)d[o + 1], (sbyte)d[o + 2]).normalized); U.Add(new Vector4(d[o + 3], 0, 0, 0)); var s = new Vector3((sbyte)d[o + 4], (sbyte)d[o + 5], (sbyte)d[o + 6]).normalized; T4.Add(new Vector4(s.x, s.y, s.z, 1)); C.Add(new Color32 { r = d[o + 8], g = d[o + 9], b = d[o + 10], a = d[o + 11] }); W[i] = new BoneWeight { boneIndex0 = d[o + 12], boneIndex1 = d[o + 13], boneIndex2 = d[o + 14], boneIndex3 = d[o + 15], weight0 = d[o + 16] / 255f, weight1 = d[o + 17] / 255f, weight2 = d[o + 18] / 255f, weight3 = d[o + 19] / 255f }; o += 20; }
                for (int i = 0; i < ni; i++, o += 2) I.Add(BitConverter.ToUInt16(d, o));
                if (o + 28 <= d.Length && Int() == 0x4e4b5343)
                {
                    nv = Int(); ni = Int(); face = new Vector4(F(), F(), F(), F()); W2 = new BoneWeight[nv];
                    for (int i = 0; i < nv; i++) { P2.Add(V()); var a = V(); R2.Add(new Vector4(a.x, a.y, a.z, F())); N2.Add(new Vector3((sbyte)d[o], (sbyte)d[o + 1], (sbyte)d[o + 2]).normalized); var s = new Vector3((sbyte)d[o + 4], (sbyte)d[o + 5], (sbyte)d[o + 6]).normalized; T2.Add(new Vector4(s.x, s.y, s.z, 1)); o += 8; W2[i] = new BoneWeight { boneIndex0 = d[o], boneIndex1 = d[o + 1], boneIndex2 = d[o + 2], boneIndex3 = d[o + 3], weight0 = d[o + 4] / 255f, weight1 = d[o + 5] / 255f, weight2 = d[o + 6] / 255f, weight3 = d[o + 7] / 255f }; o += 8; }
                    for (int i = 0; i < ni; i++, o += 2) I2.Add(BitConverter.ToUInt16(d, o));
                }
            }
            mesh = Fresh(file); if (I2.Count > 0) bare = Bare(file + " skin"); return true;
        }
        public Mesh Bare(string name) { var m = new Mesh { name = name }; m.SetVertices(P2); m.SetNormals(N2); m.SetTangents(T2); m.SetUVs(0, R2); m.boneWeights = W2; m.SetTriangles(I2, 0); var b = new Matrix4x4[J.Length]; for (int i = 0; i < b.Length; i++) b[i] = Matrix4x4.Translate(-J[i]); m.bindposes = b; m.RecalculateBounds(); return m; }
        // what the creator of people sets for a hero (Figure.Paint), chosen for him. His eyes are light and lie on the face as a shape of their own
        public Material Paint
        {
            get
            {
                if (paint) return paint; var m = paint = new Material(Mats.Get("SpirePerson")) { name = "Grudge skin" }; m.SetTexture("_Parts", People.Parts); m.SetVector("_SkinC", People.Ink("#6846b6")); m.SetVector("_EyeC", People.Ink("#c79bff")); m.SetVector("_HairC", People.Ink("#1b1230")); m.SetVector("_Pick", new Vector4(1, 1, 2, 0)); m.SetVector("_Face0", new Vector4(face.x, face.y, face.z, 0)); m.SetFloat("_BrowY", face.w); m.SetFloat("_Musc", 1); m.SetFloat("_Male", 1); m.SetFloat("_Age", .35f);
                m.SetVector("_MkL", new Vector4(.24f, .13f, .42f, .60f)); return m;
            }
        }
        public Mesh Fresh(string name) { var m = new Mesh { name = name }; m.SetVertices(P); m.SetNormals(N); m.SetTangents(T4); m.SetColors(C); m.SetUVs(0, U); m.SetUVs(1, P); m.SetUVs(2, N); m.boneWeights = W; m.SetTriangles(I, 0); var b = new Matrix4x4[J.Length]; for (int i = 0; i < b.Length; i++) b[i] = Matrix4x4.Translate(-J[i]); m.bindposes = b; m.RecalculateBounds(); return m; }
        }

        // ---- a pose is a row of numbers ----
        // hips: place and turn. belly, chest: turn against the piece below. head: turn as seen from the ground. axe: the place on the haft .35 from its butt, and its turn. rs, ls: where on the haft the hands are. on: the left hand holds it (1) or is free (0) at wrist. feet: place, heel up in degrees, turned out. up: he leaves the ground. held: the axe goes with the chest
        const int pHip = 0, pHipR = 3, pBel = 6, pChe = 9, pHea = 12, pJaw = 15, pAxe = 16, pAxeQ = 19, pRs = 23, pLs = 24, pOn = 25, pWri = 26, pCurl = 29, pL = 30, pR = 35, pUp = 40, pGlow = 41, pHeld = 42, Count = 43;
        class Clip
        {
            public string name; public float[] t; public float[][] k, m;
            /// keys, one line each: the time, then what changes from the key before it
            public Clip(string name, string keys, float[] start)
            {
                this.name = name; var T = new List<float>(); var K = new List<float[]>(); var was = start; Vector3 D = D0, E_ = E0;
                foreach (var line in keys.Split('\n'))
                {
                    var L = line.Trim(); if (L == "") continue; var a = (float[])was.Clone(); var words = L.Split('|'); T.Add(Num(words[0])); if (words.Length > 1 && words[1].Trim() == "stand") { a = (float[])start.Clone(); D = D0; E_ = E0; }
                    for (int i = 1; i < words.Length; i++) { var w = words[i].Trim().Split(' '); if (w[0] == "stand") continue; if (w[0] == "D") { D = new Vector3(Num(w[1]), Num(w[2]), Num(w[3])); continue; } if (w[0] == "E") { E_ = new Vector3(Num(w[1]), Num(w[2]), Num(w[3])); continue; } int c = Place_(w[0]); for (int j = 1; j < w.Length; j++) a[c + j - 1] = Num(w[j]); }
                    Aim(a, D, E_, was); K.Add(a); was = a;
                }
                t = T.ToArray(); k = K.ToArray(); int n = t.Length; m = new float[n][]; for (int i = 0; i < n; i++) m[i] = new float[Count];
                // a curve through the keys that never runs past them: it rests where the keys turn round
                for (int c = 0; c < Count; c++) for (int i = 1; i < n - 1; i++) { float h0 = t[i] - t[i - 1], h1 = t[i + 1] - t[i], d0 = (k[i][c] - k[i - 1][c]) / h0, d1 = (k[i + 1][c] - k[i][c]) / h1; if (d0 * d1 > 0) { float w1 = 2 * h1 + h0, w2 = h1 + 2 * h0; m[i][c] = (w1 + w2) / (w1 / d0 + w2 / d1); } }
            }
            static float Num(string s) { return float.Parse(s.Trim(), CultureInfo.InvariantCulture); }
            static int Place_(string s) { switch (s) { case "hip": return pHip; case "turn": return pHipR; case "bel": return pBel; case "che": return pChe; case "hea": return pHea; case "jaw": return pJaw; case "axe": return pAxe; case "rs": return pRs; case "ls": return pLs; case "on": return pOn; case "wri": return pWri; case "curl": return pCurl; case "L": return pL; case "R": return pR; case "up": return pUp; case "glow": return pGlow; case "held": return pHeld; } throw new Exception("Grudge: no such word in a move: " + s); }
            public void At(float x, float[] o) { int n = t.Length; if (x <= t[0]) { Array.Copy(k[0], o, Count); return; } if (x >= t[n - 1]) { Array.Copy(k[n - 1], o, Count); return; } int i = 0; while (x > t[i + 1]) i++; float h = t[i + 1] - t[i], u = (x - t[i]) / h, u2 = u * u, u3 = u2 * u, a = 2 * u3 - 3 * u2 + 1, b = (u3 - 2 * u2 + u) * h, c = 3 * u2 - 2 * u3, d = (u3 - u2) * h; for (int j = 0; j < Count; j++) o[j] = k[i][j] * a + m[i][j] * b + k[i + 1][j] * c + m[i + 1][j] * d; }
        }
        // the haft points along d (from butt to blade), the edge looks towards e
        static void Aim(float[] a, Vector3 d, Vector3 e, float[] near) { d = d.normalized; e = (e - d * Vector3.Dot(e, d)).normalized; var q = Quaternion.LookRotation(e, d); float s = near != null && near[pAxeQ] * q.x + near[pAxeQ + 1] * q.y + near[pAxeQ + 2] * q.z + near[pAxeQ + 3] * q.w < 0 ? -1 : 1; a[pAxeQ] = q.x * s; a[pAxeQ + 1] = q.y * s; a[pAxeQ + 2] = q.z * s; a[pAxeQ + 3] = q.w * s; }
        static readonly Vector3 D0 = new Vector3(.13f, .70f, -.70f), E0 = new Vector3(1, .05f, -.30f); static readonly float[] stand = Stand_();
        static float[] Stand_() { var a = new float[Count]; Put_(a, pHip, 0, 1.150f, 0, 1, 5, 0, 2, -1, 0, 2, -8, 0, 4, 3, 0, 0); Put_(a, pAxe, .192f, 1.438f, .622f); Aim(a, D0, E0, null); Put_(a, pRs, .70f, .30f, 0, -.435f, 1.185f, .035f, .45f); Put_(a, pL, -.155f, 0, .075f, 0, -14, .175f, 0, -.090f, 0, 24); a[pHeld] = 1; return a; }
        static void Put_(float[] a, int at, params float[] v) { for (int i = 0; i < v.Length; i++) a[at + i] = v[i]; }

        // ---- the moves: time | what is where ----
        static readonly MoveOf[] all = { new MoveOf("cut", .85f, .30f), new MoveOf("sweep", 1.30f, .56f), new MoveOf("cleave", 1.45f, .64f), new MoveOf("taunt", 1.95f, .56f), new MoveOf("guard", 3f, .26f, true), new MoveOf("leap", 1.45f, .74f), new MoveOf("power", 1.60f, .72f), new MoveOf("mark", 1.15f, .42f), new MoveOf("call", Coming, .90f), new MoveOf("leave", Going, .40f), new MoveOf("fall", Falling, .78f) };
        public const float Coming = 1.60f, Going = 1.15f, Falling = 2.45f; public override MoveOf[] Moves { get { return all; } }
        static readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>();
        static readonly string[] keys = {
"cut", @"0 | stand | held 0
.14 | hip .02 1.11 -.05 | turn 3 24 0 | che -2 18 0 | hea 5 2 0 | axe .27 1.80 .20 | D .20 .62 -.76 | E .1 .80 .60 | on 1 | ls .05 | L -.15 .08 .20 0 -8
.225 | hip .02 1.09 .07 | turn 6 4 0 | che 4 2 0 | axe .13 1.72 .46 | D .10 .93 .35 | E -.10 -.35 .93 | L -.14 .03 .36 0 -4
.30 | hip .01 1.05 .14 | turn 10 -10 0 | che 12 -12 0 | hea 8 0 0 | axe .04 1.30 .56 | D .02 .02 1 | E -.35 -.94 0 | L -.14 0 .38 0 -4 | jaw .25
.38 | hip 0 1.03 .15 | turn 12 -20 0 | che 16 -20 0 | axe -.14 1.10 .47 | D -.60 -.36 .71 | E -.52 -.50 -.69
.50 | hip 0 1.04 .13 | axe -.17 1.09 .45 | D -.66 -.34 .67 | jaw 0
.66 | hip .01 1.10 .06 | turn 5 -4 0 | che 6 -10 0 | hea 5 2 0 | axe .10 1.50 .46 | D .05 .98 .20 | E .55 -.20 .80 | L -.15 .07 .24 8 -9 | on .6
.76 | hip 0 1.13 .02 | turn 2 3 0 | che 3 -8 0 | axe .27 1.52 .60 | D .14 .84 -.50 | E 1 .05 -.2 | on .1 | rs .60 | L -.155 .03 .14 3 -12
.85 | stand",
"sweep", @"0 | stand | held 0
.16 | hip .02 1.12 -.02 | turn 2 22 0 | che 0 12 0 | axe .42 1.60 .26 | D .42 .66 -.62 | E .80 0 .55 | on 1 | ls .05 | L -.14 .09 .20 0 -8
.32 | hip .05 1.07 -.05 | turn 4 40 0 | bel 0 8 0 | che 0 20 0 | hea 5 6 0 | axe .42 1.33 .10 | D .62 .18 -.76 | E .76 0 .62 | L -.13 0 .37 0 4 | R .18 0 -.09 0 34
.45 | hip .05 1.05 -.05 | turn 4 45 0 | che 0 24 0 | axe .43 1.31 .06 | D .52 .16 -.84 | E .84 0 .52
.515 | hip .03 1.04 .04 | turn 7 14 0 | bel 0 2 0 | che 5 6 0 | axe .33 1.24 .34 | D .97 .02 .22 | E -.22 0 .97 | jaw .5
.56 | hip .01 1.04 .09 | turn 9 -4 0 | bel 0 -3 0 | che 8 -6 0 | axe .17 1.20 .50 | D .48 -.04 .88 | E -.88 0 .48
.62 | hip -.01 1.04 .11 | turn 9 -18 0 | bel 0 -6 0 | che 8 -18 0 | axe -.06 1.19 .50 | D -.45 -.05 .89 | E -.89 0 -.45 | R .18 0 -.09 14 38
.70 | hip -.03 1.05 .10 | turn 7 -28 0 | che 6 -26 0 | hea 5 -4 0 | axe -.25 1.22 .36 | D -.95 .04 .31 | E -.31 0 -.95
.80 | rs .52 | turn 6 -33 0 | che 4 -28 0 | axe -.31 1.26 .27 | D -.97 .16 -.18 | E .18 0 -.97 | jaw .1
.90 | axe -.30 1.27 .27 | D -.96 .20 -.20
1.08 | hip 0 1.11 .04 | turn 3 -8 0 | bel 0 0 0 | che 2 -14 0 | axe .02 1.50 .46 | D -.28 .95 .10 | E .45 .10 -.88 | L -.14 .07 .24 6 -5 | R .175 0 -.09 4 30 | on .6 | jaw 0
1.20 | hip 0 1.135 .02 | turn 2 2 0 | che 2 -10 0 | axe .29 1.54 .60 | D .13 .86 -.48 | E 1 .05 -.2 | on .1 | rs .60 | L -.155 .03 .14 3 -12
1.30 | stand",
"cleave", @"0 | stand | held 0
.18 | hip 0 1.13 -.02 | turn 0 8 0 | che -4 4 0 | axe .17 1.92 .36 | D .10 .80 -.58 | E .10 .58 .80 | on 1 | ls .05
.38 | hip 0 1.155 -.05 | turn -7 0 0 | bel -6 0 0 | che -14 0 0 | hea 0 0 0 | axe .015 2.40 .10 | D .02 .26 -.96 | E 0 .96 .26 | L -.15 .10 .22 10 -8
.46 | hip 0 1.155 -.04 | turn -8 0 0 | che -15 0 0 | axe .015 2.41 .06 | D .02 .10 -.99 | E 0 .99 .10 | L -.15 .10 .28 10 -8 | jaw .2
.54 | hip 0 1.13 .03 | turn -1 0 0 | bel 0 0 0 | che -5 0 0 | hea 3 0 0 | axe .01 2.36 .30 | D .01 .60 -.80 | E 0 .80 .60 | L -.15 .06 .38 4 -7 | jaw .6
.595 | hip 0 1.07 .09 | turn 7 0 0 | bel 4 0 0 | che 8 0 0 | hea 8 0 0 | axe .01 1.95 .60 | D .01 .88 .48 | E 0 -.48 .88 | L -.15 .015 .44 0 -6 | jaw .7
.64 | hip 0 1.0 .14 | turn 13 0 0 | bel 7 0 0 | che 16 0 0 | hea 13 0 0 | axe 0 1.16 .68 | D 0 -.20 .98 | E 0 -.98 -.20 | L -.15 0 .45 0 -6 | R .175 0 -.09 22 20
.70 | hip 0 .95 .16 | turn 18 0 0 | bel 9 0 0 | che 23 0 0 | hea 16 0 0 | axe 0 .97 .62 | D 0 -.33 .94 | E 0 -.94 -.33
.90 | hip 0 .97 .15 | axe 0 .98 .61 | D 0 -.32 .95 | jaw .1
1.14 | hip 0 1.08 .08 | turn 7 2 0 | bel 3 0 0 | che 8 0 0 | hea 8 2 0 | axe .10 1.34 .56 | D .06 .62 .78 | E .50 -.68 .50 | R .175 0 -.09 5 22 | L -.15 .06 .30 8 -9
1.28 | hip 0 1.13 .03 | turn 3 4 0 | che 3 -4 0 | axe .26 1.53 .56 | D .13 .93 -.33 | E 1 .02 -.2 | rs .58 | L -.155 .03 .14 3 -12 | on .3 | jaw 0
1.45 | stand",
"taunt", @"0 | stand | held 0
.20 | hip .02 1.14 0 | che 0 2 0 | axe .42 1.42 .32 | D .16 .98 -.10 | E 1 .1 0 | rs .55 | R .24 .07 -.02 0 28
.42 | hip .02 1.15 0 | axe .52 .82 .26 | D .04 1 0 | rs .82 | R .28 0 0 0 32 | che -4 4 0
.56 | hip .03 1.06 .04 | turn 6 0 0 | che 14 6 0 | hea 14 0 0 | axe .53 .356 .24 | D .03 1 .02 | E 1 0 .15 | rs 1.10 | glow .5 | wri -.46 1.20 .14 | L -.17 .06 .10 0 -16
.76 | hip .02 1.10 .05 | turn -3 0 0 | bel -7 0 0 | che -9 0 0 | hea -7 0 0 | jaw 1 | wri -.80 1.50 .20 | curl .12 | glow 1 | L -.25 0 .12 0 -24
1.34 | hip .02 1.09 .05 | turn -4 0 0 | che -11 0 0 | hea -10 0 0 | jaw 1 | wri -.82 1.54 .19 | glow .8
1.52 | hip .02 1.12 .03 | turn 1 2 0 | bel 0 0 0 | che 2 0 0 | hea 5 2 0 | jaw .1 | wri -.58 1.24 .12 | curl .4 | glow .1 | axe .53 .37 .24 | rs 1.02
1.64 | L -.20 .06 .09 4 -18 | R .28 0 0 0 32
1.70 | hip .01 1.14 .01 | turn 1 4 0 | che 1 -5 0 | axe .40 1.20 .34 | D .12 .98 -.14 | E 1 .05 -.1 | rs .62 | wri -.47 1.18 .06 | L -.17 .02 .08 1 -15 | R .275 .02 -.01 2 31
1.82 | R .22 .06 -.05 6 28 | L -.155 0 .075 0 -14 | axe .24 1.44 .56 | D .14 .80 -.56 | E 1 .05 -.25 | rs .68
1.95 | stand",
"guard", @"0 | stand | held 0
.13 | hip 0 1.10 .05 | turn 5 10 0 | axe .06 1.40 .46 | D .52 .84 -.10 | E .40 -.10 .90 | on 1 | ls .16 | rs .70 | L -.18 .09 .24 0 -8 | R .21 .05 -.13 8 34
.26 | hip 0 1.02 .13 | turn 8 14 0 | bel 3 0 0 | che 6 4 0 | hea 6 0 0 | axe -.20 1.22 .47 | D .80 .58 .06 | E -.05 -.04 1 | rs .96 | ls .27 | L -.20 0 .38 0 -10 | R .24 0 -.16 0 42 | glow .6
1.40 | hip 0 1.035 .13 | glow .8
2.65 | hip 0 1.02 .13 | glow .6
2.82 | hip 0 1.10 .05 | turn 4 8 0 | che 3 -2 0 | axe .10 1.45 .46 | D .40 .90 -.15 | E .75 -.10 .60 | rs .60 | ls .18 | on .5 | L -.18 .07 .22 5 -12 | R .21 .05 -.12 6 32 | glow 0
3 | stand",
"leap", @"0 | stand | held 0
.18 | hip 0 .86 -.02 | turn 20 8 0 | bel 6 0 0 | che 14 6 0 | hea 6 0 0 | axe .33 1.62 .62 | rs .48 | D .20 .45 -.87 | E .50 .70 .45 | on 1 | ls .05 | glow .3
.28 | hip 0 1.14 .05 | turn 8 0 0 | bel 0 0 0 | che 2 0 0 | axe .30 1.86 .42 | D .16 .60 -.78 | E .10 .78 .62 | L -.15 0 .075 42 -12 | R .175 0 -.09 42 20 | up .04
.38 | up .70 | L -.15 .16 .16 34 -8 | R .17 .24 -.20 56 14 | axe .06 2.38 .26 | D .03 .34 -.94 | E 0 .94 .34 | turn -4 0 0 | che -12 0 0
.48 | hip 0 1.12 .02 | up .98 | turn -8 0 0 | che -18 0 0 | axe .015 2.40 .06 | D .02 .12 -.99 | E 0 .99 .12 | L -.16 .30 .26 10 -8 | R .17 .30 -.28 52 14 | jaw .8
.60 | hip 0 1.10 .04 | up .66 | turn 0 0 0 | che -6 0 0 | axe .01 2.42 .32 | D .01 .60 -.80 | E 0 .80 .60 | L -.17 .16 .32 -6 -8
.68 | up .22 | hip 0 1.0 .10 | turn 10 0 0 | bel 5 0 0 | che 10 0 0 | axe .01 1.96 .70 | D .01 .84 .54 | E 0 -.54 .84 | L -.18 .02 .37 0 -10 | R .19 .08 -.26 44 18 | glow 1
.74 | up 0 | hip 0 .84 .14 | turn 16 0 0 | bel 8 0 0 | che 19 0 0 | hea 14 0 0 | axe 0 1.06 .70 | D 0 -.24 .97 | E 0 -.97 -.24 | L -.18 0 .38 0 -10 | R .20 0 -.27 40 20
.82 | hip 0 .74 .14 | turn 20 0 0 | bel 9 0 0 | che 22 0 0 | hea 16 0 0 | axe 0 .84 .66 | D 0 -.26 .965 | E 0 -.965 -.26 | jaw .3 | glow .6
1.0 | hip 0 .78 .13 | axe 0 .87 .66
1.24 | hip 0 1.06 .05 | turn 7 2 0 | bel 2 0 0 | che 8 0 0 | hea 8 2 0 | axe .12 1.36 .54 | D .08 .74 .66 | E .60 -.55 .55 | L -.165 .07 .22 8 -12 | R .19 .05 -.20 18 22 | jaw 0 | glow .1
1.45 | stand",
"power", @"0 | stand | held 0
.09 | axe .29 1.46 .60 | D .13 .88 -.42 | E 1 .02 -.2
.18 | axe .20 1.46 .48 | D .08 .99 -.08 | E 1 0 .1 | on 1 | ls .14 | hip 0 1.12 0 | glow .1
.38 | hip 0 1.06 -.01 | turn 6 0 0 | bel 3 0 0 | che 6 0 0 | hea 22 0 0 | axe 0 1.10 .44 | D 0 1 .03 | E 1 0 0 | rs .46 | L -.20 0 .10 0 -18 | glow .5
.60 | hip 0 1.03 -.01 | che 9 0 0 | hea 26 0 0 | axe 0 1.06 .43 | glow .8
.72 | hip 0 1.175 .02 | turn -3 0 0 | bel -5 0 0 | che -9 0 0 | hea -16 0 0 | axe .03 1.86 .42 | D .02 1 .02 | glow 1.4 | jaw .8 | L -.20 0 .10 12 -18 | R .175 0 -.09 12 24
1.10 | hip 0 1.165 .02 | axe .03 1.84 .42 | jaw .7 | glow 1.1 | L -.20 0 .10 4 -18 | R .175 0 -.09 4 24
1.36 | hip 0 1.13 .01 | turn 1 3 0 | bel 0 0 0 | che 2 -4 0 | hea 3 2 0 | axe .17 1.60 .44 | D .08 .98 -.15 | E 1 0 -.1 | on .4 | jaw 0 | glow .2 | rs .50 | L -.18 .05 .09 4 -16
1.49 | hip 0 1.14 0 | axe .29 1.50 .60 | D .13 .86 -.48 | E 1 .04 -.2 | on .1 | glow 0 | L -.155 .01 .08 1 -14
1.60 | stand",
"mark", @"0 | stand | held 0
.20 | hip .02 1.13 -.02 | turn 1 18 0 | che 0 8 0 | axe .34 1.62 .30 | D .14 .97 -.20 | E .60 .15 .78 | rs .50 | L -.15 .07 .20 0 -10
.33 | hip .01 1.11 .05 | turn 4 -2 0 | che 2 -8 0 | axe .38 1.56 .48 | D .02 .70 .72 | E .10 -.78 .62 | L -.15 0 .30 0 -10
.42 | hip 0 1.10 .09 | turn 5 -14 0 | che 3 -16 0 | hea 5 0 0 | axe .36 1.47 .41 | D -.10 .13 1 | E 0 -1 .13 | rs .48 | glow 1.2 | jaw .45 | wri -.46 1.22 -.10
.78 | axe .36 1.47 .41 | D -.10 .11 1 | glow .9 | jaw .2
.86 | axe .36 1.54 .54 | D .02 .60 .80 | E .40 -.78 .50 | che 3 -13 0
.95 | hip .01 1.13 .04 | turn 2 0 0 | che 2 -8 0 | hea 4 3 0 | axe .30 1.60 .58 | D .08 .97 .20 | E .90 -.12 .30 | rs .44 | glow .2 | jaw 0 | L -.155 .06 .18 5 -12 | wri -.44 1.19 0
1.15 | stand",
"fall", @"0 | stand | held 0
.24 | hip .02 1.08 -.12 | turn -8 8 4 | bel -4 0 0 | che -10 4 0 | hea -4 6 6 | axe .36 1.30 .32 | D .12 .98 .05 | E 1 0 .1 | rs .60 | jaw .5 | R .19 .05 -.22 6 24
.42 | hip .03 .98 -.08 | turn 4 4 2 | che 6 0 0 | hea 8 2 2 | axe .42 .60 .50 | E 1 0 .5 | rs .92 | R .19 .07 -.46 30 18 | L -.15 0 .075 0 -14
.56 | hip .03 .84 -.02 | turn 8 2 0 | che 10 0 0 | hea 14 0 0 | axe .43 .356 .54 | D 0 1 0 | rs 1.04 | wri -.26 .95 .30 | L -.16 .07 .17 0 -12 | R .19 .01 -.66 60 12
.78 | hip .03 .63 .02 | turn 6 0 0 | bel 6 0 0 | che 14 0 0 | hea 26 0 0 | axe .43 .356 .55 | rs .92 | wri -.20 .765 .335 | curl .75 | jaw .2 | L -.17 0 .28 0 -12 | R .18 0 -.70 74 8
1.10 | hip .03 .625 .02 | che 17 0 0 | hea 33 0 0 | jaw 0
2.45 | hip .03 .62 .02 | che 20 0 0 | hea 38 0 0",
"call", @"0 | stand | held 0 | hip .03 .63 .02 | turn 6 0 0 | bel 6 0 0 | che 17 0 0 | hea 34 0 0 | axe .43 .356 .55 | D 0 1 0 | E 1 0 .5 | rs .92 | wri -.20 .765 .335 | curl .75 | L -.17 0 .28 0 -12 | R .18 0 -.70 74 8 | up -2.05 | glow 1
.12 | up -2.05
.74 | up 0 | glow .7
.90 | che 12 0 0 | hea 6 0 0 | hip .03 .64 .03 | glow 1.1
1.06 | hip .03 .84 .04 | turn 9 0 0 | che 8 0 0 | hea 5 0 0 | rs .96 | wri -.28 .98 .32 | R .18 0 -.69 62 10
1.22 | hip .02 1.04 .02 | turn 5 2 0 | bel 3 0 0 | che 4 0 0 | axe .44 .74 .48 | D .06 1 -.02 | rs .78 | wri -.46 1.16 .12 | R .19 .10 -.32 26 20 | L -.17 0 .28 0 -12 | glow .4
1.40 | hip .01 1.13 .01 | turn 2 4 0 | bel 2 0 0 | che 2 -6 0 | hea 4 3 0 | axe .30 1.42 .40 | D .12 .97 -.20 | E 1 .05 -.2 | rs .50 | R .175 0 -.09 0 24 | L -.16 .05 .16 5 -13 | glow .1
1.60 | stand",
"leave", @"0 | stand | held 0
.22 | axe .42 .95 .32 | D .08 1 -.03 | E 1 .05 0 | rs .78 | wri -.30 1.40 .34 | curl .8 | glow .3
.40 | axe .44 .356 .28 | D .02 1 0 | rs 1.06 | wri -.115 1.60 .245 | curl 1 | hea 24 0 0 | che 9 -4 0 | hip .01 1.10 .01 | glow .9
.56 | hea 28 0 0 | up 0
1.12 | up -2.75 | glow 1.2
1.15 | up -2.80" };
        static Clip ClipOf(string n) { if (clips.Count == 0) for (int i = 0; i < keys.Length; i += 2) clips[keys[i]] = new Clip(keys[i], keys[i + 1], stand); Clip c; clips.TryGetValue(n, out c); return c; }

        // ---- who he is just now ----
        readonly SkinnedMeshRenderer skin, skin2; readonly Transform[] b = new Transform[Bones]; readonly Vector3[] p = new Vector3[Bones]; readonly Quaternion[] q = new Quaternion[Bones];
        readonly float[] now = (float[])stand.Clone(), from = new float[Count], way = new float[Count], go_ = new float[Count]; string source = "way"; float mix = 9, mixFor = .15f;
        int mode; float t, step, amp, run, going, shake, hitAt, turnWas, lean, wound = -1, held, swing, clip0; bool begun, snapped, flew; int next; string blow = "cut"; Mesh torn, torn2; float[] when, when2; Vector3 lastRoot; Quaternion lastTurn = Quaternion.identity;

        public DemonBody(bool whole = false)
        {
            root = new GameObject("Grudge").transform; if (!shape.Load()) return; for (int i = 0; i < Bones; i++) { b[i] = new GameObject("bone" + i).transform; b[i].SetParent(root, false); } var g = new GameObject("skin"); g.transform.SetParent(root, false); skin = g.AddComponent<SkinnedMeshRenderer>(); skin.sharedMaterial = Mats.Actor; skin.bones = b; skin.rootBone = root; skin.quality = SkinQuality.Bone4; skin.sharedMesh = shape.mesh; skin.localBounds = new Bounds(new Vector3(0, 1.3f, 0), new Vector3(5, 5, 5)); skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; own.Add(skin);
            if (shape.bare) { g = new GameObject("bare skin"); g.transform.SetParent(root, false); skin2 = g.AddComponent<SkinnedMeshRenderer>(); skin2.sharedMaterial = shape.Paint; skin2.bones = b; skin2.rootBone = root; skin2.quality = SkinQuality.Bone4; skin2.sharedMesh = shape.bare; skin2.localBounds = skin.localBounds; skin2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; own.Add(skin2); }
            MakeRows(); if (!whole) { mode = 1; Do("call"); }
        }
        public override bool Ready { get { return mode == 0 && (act == null || act.name != "call"); } }
        /// the middle of the blade
        public override Vector3 Muzzle { get { return root ? World(p[Axe] + q[Axe] * new Vector3(0, Blade, .22f)) : Vector3.zero; } }
        protected override void Began(string n) { wound = -1; if (n == "call") { mode = 1; } else if (n == "fall") { mode = 6; t = 0; } else if (n == "leave") { mode = 5; t = 0; } }
        /// the blow that was being drawn back lands (Bite), or he comes down from a leap (Fly)
        public override void Snap() { snapped = true; } public override void Hurt() { hurt = .14f; shake = 1; hitAt = clock; }
        /// sends him away. Beaten (Do("fall")) he kneels and goes to dust, otherwise he bows and sinks into the circle he came from
        public override void Leave() { if (!root || !skin) { Destroy(); return; } if (mode != 6) Do("leave"); float l = mode == 6 ? Falling : Going; var at = root.position - Vector3.up * lifted; float yaw = turnWas; Last(l, dt => Set(at, yaw, 0, 0, 0, 1, dt)); } float lifted;
        public override void Destroy() { base.Destroy(); if (torn) UnityEngine.Object.Destroy(torn); if (torn2) UnityEngine.Object.Destroy(torn2); torn = torn2 = null; }

        // ---- standing and going ----
        void Way(float v, float dt, float[] o)
        {
            bool walks = v > .2f; amp = Mathf.MoveTowards(amp, walks ? 1 : 0, dt * 4.5f); run = Mathf.Lerp(run, S(2.6f, 4.6f, v), 1 - Mathf.Exp(-8 * dt)); float round = 1.20f + .42f * Mathf.Min(v, 9), was = step; step += dt * v / round; float share = Mathf.Min(.60f, (.98f + .10f * run) / round), half = share * round / 2 * amp;
            float a = step * Mathf.PI * 2, sway = Mathf.Sin(a + .3f) * amp, slow = Mathf.Sin(clock * 1.35f), br = slow * (1 - amp), look = Mathf.Sin(clock * .37f) * Mathf.Sin(clock * .23f + 1) * (1 - amp); Array.Copy(stand, o, Count); float two = Mathf.Cos(a * 2 + .55f);
            o[pHip] += -.018f * sway * (1 - run) + .012f * Mathf.Sin(clock * .5f) * (1 - amp); o[pHip + 1] += .018f * amp - .075f * run + two * (.014f + .030f * run) * amp + .006f * br; o[pHip + 2] += .02f * run; o[pHipR] += 2 * amp + 9 * run; o[pHipR + 1] = 5 * (1 - amp) - 7 * sway * (1 + .3f * run); o[pHipR + 2] = 2.5f * Mathf.Cos(a) * amp;
            o[pBel] += 2 * run + .8f * br; o[pBel + 1] += 3 * sway; o[pChe] += 3 * run + 1.6f * br + lean; o[pChe + 1] += 9 * sway * (1 + .3f * run) + 4 * amp; o[pChe + 2] = -1.5f * Mathf.Cos(a) * amp; o[pAxe] += .060f * run; o[pAxe + 1] -= .010f * run; o[pHea] += 1.2f * br - 2 * run; o[pHea + 1] = 3 * (1 - amp) + 26 * look; o[pHea + 2] = 2 * look;
            float sw = Mathf.Sin(a + .15f); o[pWri] += .02f * run + .03f * Mathf.Abs(sway) * run; o[pWri + 1] += .02f * amp + (.13f + .10f * sw) * run + .008f * br; o[pWri + 2] += (.03f + .20f * sw) * amp + (.08f + .14f * sw) * run * amp; o[pCurl] = .45f + .3f * run;
            for (int k = 0; k < 2; k++)
            {
                float g = Mathf.Repeat(step + k * .5f, 1), at, up = 0, pit; if (g < share) { float u = g / share; at = half * (1 - 2 * u); pit = u < .14f ? -16 * (1 - u / .14f) * (1 - run) : u > .62f ? (34 + 14 * run) * S(.62f, 1.05f, u) : 0; } else { float u = (g - share) / (1 - share), e = u * u * (3 - 2 * u); at = half * (-1 + 2 * (e + .10f * Mathf.Sin(u * Mathf.PI) * u)); up = Mathf.Sin(u * Mathf.PI) * (.075f + .16f * run * (1 - .45f * u)); pit = Mathf.Lerp(31 + 12 * run, -16 * (1 - run), S(0, 1, u)) + 30 * run * Mathf.Sin(Mathf.Clamp01(u * 1.6f) * Mathf.PI); }
                int c = k == 0 ? pL : pR; o[c] = Mathf.Lerp(stand[c], (k == 0 ? -1 : 1) * (.115f - .045f * run), amp); o[c + 1] = up * amp; o[c + 2] = Mathf.Lerp(stand[c + 2], at, amp); o[c + 3] = pit * amp; o[c + 4] = Mathf.Lerp(stand[c + 4], k == 0 ? -7 : 7, amp); if (walks && Mathf.Floor(was + k * .5f) != Mathf.Floor(step + k * .5f)) { var f = World(new Vector3(o[c], 0, half)); if (run > .5f) Fx.Dust(f, 2, 1.4f); Sfx.Play("hoofg", .22f + .12f * run, .72f, f); }
            }
        }
        // the row that is wanted now, softly out of the one before
        void Blend(string s, float[] to, float over, float dt) { if (s != source) { source = s; Array.Copy(now, from, Count); mix = 0; mixFor = over; } mix += dt; float k = S(0, mixFor, mix); float d = 0; for (int i = 0; i < 4; i++) d += from[pAxeQ + i] * to[pAxeQ + i]; for (int i = 0; i < Count; i++) { float f = from[i]; if (d < 0 && i >= pAxeQ && i < pAxeQ + 4) f = -f; now[i] = k >= 1 ? to[i] : f + (to[i] - f) * k; } }

        public override void Set(Vector3 at, float yaw, float v, float mouth, float tumble, float size, float dt)
        {
            if (!root || !skin) return; clock += dt; t += dt; if (!begun) { begun = true; turnWas = yaw; lastRoot = at; lastTurn = E(0, yaw * Mathf.Rad2Deg); } float bend = Mathf.DeltaAngle(turnWas * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg) / Mathf.Max(dt, .001f); turnWas = yaw; lean = Mathf.Lerp(lean, Mathf.Clamp(Mathf.Abs(bend) * .015f, 0, 4), 1 - Mathf.Exp(-5 * dt)); shake = Mathf.MoveTowards(shake, 0, dt * 3.2f);
            string did = act != null ? act.name : ""; bool moment = Acting(dt); if (moment) Moment(did); if (mode == 1 && act == null) mode = 0; Way(mode == 0 ? v : 0, dt, way);
            // drawn back by Bite (mouth 0 to 1), held there for a breath, and down at Snap: each time another blow
            bool fly = Mathf.Abs(tumble) > .01f && mode == 0; if (act != null || fly || mode != 0) wound = -1;
            else if (mouth > .001f && wound < 0) { wound = 0; swing = 0; held = 0; blow = next == 0 ? "cut" : next == 1 ? "sweep" : "cleave"; next = (next + 1) % 3; clip0 = blow == "cut" ? .17f : blow == "sweep" ? .45f : .46f; }
            var mv = wound >= 0 ? Move(blow) : null; if (wound >= 0)
            {
                if (snapped && wound < 1) { wound = 1; swing = mv.moment; Moment(blow); } else if (wound >= 1) { swing += dt; if (swing >= mv.length) wound = -1; } else if (mouth <= .001f) wound = -1; else { held = mouth >= 1 ? held + dt : 0; swing = Mathf.Max(swing, mouth < 1 ? clip0 * mouth : Mathf.Min(mv.moment - .004f, clip0 + held * (mv.moment - clip0) / .135f)); }
            }
            else if (snapped && flew && mode == 0 && act == null) { act = Move("leap"); actT = act.moment; actK = 1; Moment("leap"); }
            snapped = false; flew = fly;
            going = Mathf.MoveTowards(going, v > .2f && mode == 0 ? 1 : 0, dt * 6);
            if (fly) { act = null; float k = Mathf.Clamp01((tumble + 60) / 200); ClipOf("leap").At(Mathf.Lerp(.30f, .72f, k), go_); go_[pUp] = 0; Blend("fly", go_, .10f, dt); }
            else if (act != null || mode == 6 || mode == 5) { string n = act != null ? act.name : mode == 6 ? "fall" : "leave"; ClipOf(n).At(act != null ? actT : 99, go_); Feet(); Blend(n, go_, n == "leap" && actT > .7f ? .06f : .13f, dt); }
            else if (wound >= 0) { ClipOf(blow).At(swing, go_); Feet(); Blend("blow" + next, go_, .11f, dt); }
            else Blend("way", way, .20f, dt);
            float z = now[pUp]; lifted = z; root.position = at + Vector3.up * (z * size); root.rotation = E(0, yaw * Mathf.Rad2Deg); root.localScale = Vector3.one * size; Solve(); Rows(dt); for (int i = 0; i < Bones; i++) { b[i].localPosition = p[i]; b[i].localRotation = q[i]; }
            if (mode == 6) Dust_(Mathf.Clamp01((t - 1.15f) / 1.15f)); Shine(at, dt); Blink(dt); lastRoot = root.position; lastTurn = root.rotation;
        }
        // while he walks, his feet walk, whatever the arms do
        void Feet() { if (going <= 0) return; float g = S(0, 1, going); for (int i = pL; i < pUp; i++) go_[i] = Mathf.Lerp(go_[i], way[i], g); go_[pHip + 1] = Mathf.Lerp(go_[pHip + 1], Mathf.Min(go_[pHip + 1], way[pHip + 1]), g); go_[pHip + 2] = Mathf.Lerp(go_[pHip + 2], way[pHip + 2], g); go_[pHipR + 1] = Mathf.Lerp(go_[pHipR + 1], go_[pHipR + 1] * .35f, g); }

        // ---- from the row to the bones ----
        void On(int j, int up, Quaternion turn) { p[j] = p[up] + q[up] * (J[j] - J[up]); q[j] = turn; }
        static Quaternion Along(Vector3 d, Vector3 back) { return Quaternion.LookRotation((-back + d * Vector3.Dot(back, d)).normalized, -d); }
        static void Bend(Vector3 s, Vector3 h, float a, float c, Vector3 pole, out Vector3 e, out Vector3 w) { var v = h - s; float d = Mathf.Clamp(v.magnitude, Mathf.Abs(a - c) + .05f, (a + c) * .9985f); v = v.normalized; pole = (pole - v * Vector3.Dot(pole, v)).normalized; float x = (a * a - c * c + d * d) / (2 * d), y = Mathf.Sqrt(Mathf.Max(0, a * a - x * x)); e = s + v * x + pole * y; w = s + v * d; }
        static Quaternion Half(Quaternion a, Quaternion c, float k) { return Quaternion.Slerp(a, c, k); }
        Vector3 AnkleOf(int c, out Quaternion turn, out Quaternion flat) { flat = E(0, now[c + 4]); turn = flat * E(now[c + 3]); var pivot = new Vector3(0, 0, now[c + 3] > 0 ? Ball : -.05f); return new Vector3(now[c], now[c + 1], now[c + 2]) + flat * pivot + turn * (new Vector3(0, Ankle, 0) - pivot); }
        void Solve()
        {
            float blowBack = shake > 0 ? Mathf.Sin(shake * Mathf.PI) * (mode == 0 ? 1 : .3f) : 0; p[Hips] = new Vector3(now[pHip], now[pHip + 1] - .03f * blowBack, now[pHip + 2] - .05f * blowBack); q[Hips] = E(now[pHipR] - 4 * blowBack, now[pHipR + 1], now[pHipR + 2]);
            // both feet must be within reach of the hips
            for (int n = 0; n < 3; n++) for (int k = 0; k < 2; k++) { Quaternion x, y; var a = AnkleOf(k == 0 ? pL : pR, out x, out y); var h = p[Hips] + q[Hips] * (J[Thigh + k] - J[Hips]); var d = a - h; float most = (UpL + LoL) * .996f, flat = d.x * d.x + d.z * d.z; if (d.sqrMagnitude > most * most) p[Hips].y -= -d.y - Mathf.Sqrt(Mathf.Max(.01f, most * most - flat)); }
            On(Belly, Hips, q[Hips] * E(now[pBel], now[pBel + 1], now[pBel + 2])); On(Chest, Belly, q[Belly] * E(now[pChe] - 9 * blowBack, now[pChe + 1] + 5 * blowBack, now[pChe + 2])); var face = E(now[pHea] - 10 * blowBack, now[pHea + 1], now[pHea + 2] + 5 * blowBack); On(Neck, Chest, Half(q[Chest], face, .5f)); On(Head, Neck, Half(Half(q[Chest], face, .5f), face, .9f)); On(Jaw, Head, q[Head] * E(22 * now[pJaw] + (now[pJaw] > .6f ? 1.5f * Mathf.Sin(clock * 50) : 0)));
            // the axe, and how far it goes with the chest
            var aq = new Quaternion(now[pAxeQ], now[pAxeQ + 1], now[pAxeQ + 2], now[pAxeQ + 3]); float len = Mathf.Sqrt(aq.x * aq.x + aq.y * aq.y + aq.z * aq.z + aq.w * aq.w); aq = new Quaternion(aq.x / len, aq.y / len, aq.z / len, aq.w / len); var ap = new Vector3(now[pAxe], now[pAxe + 1], now[pAxe + 2]); if (now[pHeld] > 0) { if (!home) Home(); var turn = q[Chest] * Quaternion.Inverse(homeQ); var with = p[Chest] + turn * (ap - homeP); ap = Vector3.Lerp(ap, with, now[pHeld]); aq = Half(aq, turn * aq, now[pHeld]); } else if (blowBack > 0) ap += new Vector3(0, .02f, -.05f) * blowBack;
            var butt = ap - aq * new Vector3(0, Ref, 0); var along = aq * Vector3.up;
            for (int n = 0; n < 5; n++) { butt += Clear(butt, along); butt -= ArmTo(1, butt + along * now[pRs], along, 1); if (now[pOn] > .01f) butt -= ArmTo(0, butt + along * now[pLs], along, 1) * (n < 4 ? .85f * S(0, .8f, now[pOn]) : 0); } ArmTo(1, butt + along * now[pRs], along, 1); ArmTo(0, butt + along * now[pLs], along, now[pOn]); p[Axe] = butt; q[Axe] = aq;
            for (int k = 0; k < 2; k++)
            {
                Quaternion ft, flat; var a = AnkleOf(k == 0 ? pL : pR, out ft, out flat); var h = p[Hips] + q[Hips] * (J[Thigh + k] - J[Hips]); Vector3 e, w; var pole = flat * Vector3.forward + Vector3.up * .12f + q[Hips] * Vector3.forward * .4f; Bend(h, a, UpL, LoL, pole, out e, out w); p[Thigh + k] = h; q[Thigh + k] = Along((e - h).normalized, -pole); p[Knee + k] = p[Shin + k] = e; q[Shin + k] = Along((w - e).normalized, -pole); q[Knee + k] = Half(q[Thigh + k], q[Shin + k], .5f); p[Foot + k] = w; q[Foot + k] = ft; p[Toe + k] = w + ft * (J[Toe + k] - J[Foot + k]); float pit = now[(k == 0 ? pL : pR) + 3], air = now[(k == 0 ? pL : pR) + 1]; q[Toe + k] = ft * E(-Mathf.Clamp(pit, 0, 60) * (1 - .6f * Mathf.Clamp01(air * 12)));
            }
        }
        // the lower end of the haft stays in front of his belly
        Vector3 Clear(Vector3 butt, Vector3 along)
        {
            Vector3 lo = p[Hips] + q[Hips] * new Vector3(0, .02f, 0), hi = p[Chest] + q[Chest] * new Vector3(0, .16f, 0), ax = hi - lo; float worst = 0; for (int i = 0; i <= 6; i++) { var x = butt + along * (.10f * i - .02f); float k = Mathf.Clamp01(Vector3.Dot(x - lo, ax) / ax.sqrMagnitude); var o = x - (lo + ax * k); var d = Quaternion.Inverse(q[Chest]) * o; float far = Mathf.Sqrt(d.x * d.x / 1.69f + d.y * d.y + d.z * d.z), miss = .205f - far; if (miss > worst) worst = miss; }
            return worst > 0 ? q[Chest] * new Vector3(0, 0, worst) : Vector3.zero;
        }
        static bool home; static Vector3 homeP; static Quaternion homeQ; static void Home() { home = true; var h = E(stand[pHipR], stand[pHipR + 1], stand[pHipR + 2]); var l = h * E(stand[pBel], stand[pBel + 1], stand[pBel + 2]); homeP = new Vector3(stand[pHip], stand[pHip + 1], stand[pHip + 2]) + h * (J[Belly] - J[Hips]) + l * (J[Chest] - J[Belly]); homeQ = l * E(stand[pChe], stand[pChe + 1], stand[pChe + 2]); }
        // one arm: the hand closes round the haft at this place, thumb towards the blade; on 0: the wrist goes where the row says. Gives back what is missing
        Vector3 ArmTo(int k, Vector3 grip, Vector3 along, float on)
        {
            float s = k == 0 ? -1 : 1; var rest = p[Chest] + q[Chest] * (J[Arm + k] - J[Chest]); var hold = new Vector3(-s * .046f, -.104f, 0); var free = new Vector3(now[pWri], now[pWri + 1], now[pWri + 2]); Vector3 sh = rest, e = rest, w = grip; Quaternion hq = Quaternion.identity; Vector3 pole = Vector3.zero; Vector3 want = on > .5f ? grip : free; var lost = Vector3.zero;
            for (int n = 0; n < 4; n++)
            {
                var d = want - rest; sh = rest + new Vector3(0, .085f * Mathf.Clamp01(d.y / .55f), 0) + q[Chest] * new Vector3(-s * .05f * Mathf.Clamp01(d.y / .5f) - .10f * s * Mathf.Clamp01(-s * d.x / .6f) * .5f, 0, .055f * Mathf.Clamp(d.z / .6f, -.5f, 1));
                float high = S(.02f, .48f, d.y); pole = q[Chest] * Vector3.Lerp(new Vector3(s * .42f, -.55f, -.72f), new Vector3(s * 1, -.05f, .28f), high); Bend(sh, want, UpA, LoA, pole, out e, out w); lost = want - w; var fore = (w - e).normalized; var gq = Quaternion.LookRotation(along, -fore); var fwd = q[Chest] * new Vector3(-s * .35f, 0, 1); var fq = Quaternion.LookRotation((fwd - fore * Vector3.Dot(fwd, fore)).normalized, -fore); hq = Half(fq, gq, S(0, 1, on)); var g2 = Vector3.Lerp(free, grip - gq * hold, S(0, 1, on)); want = g2;
            }
            var up = (e - sh).normalized; var lo = (w - e).normalized; p[Arm + k] = sh; q[Arm + k] = Along(up, pole * -1 + lo * 0); q[Arm + k] = Hinge(up, lo, pole); p[Elb + k] = p[Fore + k] = e; q[Fore + k] = Hinge2(up, lo, pole); q[Elb + k] = Half(q[Arm + k], q[Fore + k], .5f); p[Pad + k] = sh; q[Pad + k] = q[Chest] * Half(Quaternion.identity, Quaternion.Inverse(q[Chest]) * q[Arm + k], k == 1 ? .28f : .40f);
            // half of the hand's turn already happens in the forearm
            var x = q[Fore + k] * Vector3.forward; var y = hq * Vector3.forward; y = (y - lo * Vector3.Dot(y, lo)).normalized; float ang = Mathf.Atan2(Vector3.Dot(Vector3.Cross(x, y), lo), Vector3.Dot(x, y)) * Mathf.Rad2Deg; q[Turn + k] = Quaternion.AngleAxis(ang * .62f, lo) * q[Fore + k]; p[Turn + k] = e + lo * (LoA * .5f); p[Hand + k] = w; q[Hand + k] = hq;
            float cu = Mathf.Lerp(k == 0 ? now[pCurl] : 1, 1, S(0, 1, on)), wave = (1 - on) * (k == 0 ? 1 : 0) * 3 * Mathf.Sin(clock * 1.1f); q[Fing + k] = hq * E(0, 0, -s * (88 * cu + wave)); p[Fing + k] = w + hq * (J[Fing + k] - J[Hand + k]); q[Tip + k] = q[Fing + k] * E(0, 0, -s * (96 * cu + wave)); p[Tip + k] = p[Fing + k] + q[Fing + k] * (J[Tip + k] - J[Fing + k]); p[Thumb + k] = w + hq * (J[Thumb + k] - J[Hand + k]); q[Thumb + k] = hq * E(20 * cu, 0, -s * 44 * cu); return lost;
        }
        // the back of the elbow looks the way the elbow points
        static Quaternion Hinge(Vector3 up, Vector3 lo, Vector3 pole) { var back = pole - up * Vector3.Dot(pole, up); return Along(up, back.normalized); }
        static Quaternion Hinge2(Vector3 up, Vector3 lo, Vector3 pole) { var side = Vector3.Cross(up, pole).normalized; var back = Vector3.Cross(side, lo).normalized; if (Vector3.Dot(back, pole) < 0 && Vector3.Dot(lo, up) > 0) back = -back; return Along(lo, back); }

        // ---- cloth, hair and tail: rows of points that come a little late. They hang on the bones and keep out of his legs ----
        class Row { public int b, n, on; public float len, stiff, damp; public Vector3[] x, old; public bool tail; }
        readonly List<Row> rows = new List<Row>(); void MakeRows() { AddRow(Front, 4, Hips, 90, 7); AddRow(Back, 4, Hips, 60, 6); AddRow(Back + 4, 4, Hips, 60, 6); AddRow(Cape, 5, Chest, 42, 5); AddRow(Cape + 5, 5, Chest, 42, 5); AddRow(Tress, 4, Head, 60, 6); AddRow(Tail, 7, Hips, 55, 7); rows[rows.Count - 1].tail = true; }
        void AddRow(int b, int n, int on, float stiff, float damp) { var r = new Row { b = b, n = n, on = on, stiff = stiff, damp = damp, len = (J[b + 1] - J[b]).magnitude, x = new Vector3[n + 1], old = new Vector3[n + 1] }; for (int i = 0; i <= n; i++) r.x[i] = r.old[i] = i < n ? J[b + i] : J[b + n - 1] * 2 - J[b + n - 2]; rows.Add(r); }
        Vector3 Out(Vector3 a, Vector3 u, Vector3 v, float r, Vector3 lean_) { var d = v - u; float k = Mathf.Clamp01(Vector3.Dot(a - u, d) / d.sqrMagnitude); var c = u + d * k; var o = a - c; float m = o.magnitude; if (m >= r) return a; o = o + lean_ * .05f; return c + o.normalized * r; }
        void Rows(float dt)
        {
            // the points live on him; what he moved since the last picture, they have not moved yet
            var back = Quaternion.Inverse(root.rotation); var shift = lastRoot - root.position; bool far = shift.magnitude > 1.5f; var spin = back * lastTurn; float sc = root.localScale.x; int n = Mathf.Max(1, Mathf.CeilToInt(dt / .009f)); float h = dt / n;
            foreach (var r in rows)
            {
                if (!far && dt > 1e-4f) for (int i = 1; i <= r.n; i++) { var ox = r.x[i]; r.x[i] = back * shift * (.42f / sc) + spin * ox; var vel = Vector3.ClampMagnitude(spin * r.old[i], 6); r.old[i] = vel; }
                p[r.b] = p[r.on] + q[r.on] * (J[r.b] - J[r.on]); var a = p[r.b]; Vector3 hang = Vector3.down, side = q[r.on] * Vector3.forward; side.y = 0; side = side.normalized; bool front = r.b == Front, cape = r.b == Cape || r.b == Cape + 5; Vector3 away = front ? side : -side;
                for (int s = 0; s < n; s++)
                {
                    var goal = a; var prev = a; for (int i = 1; i <= r.n; i++)
                    {
                        Vector3 d; if (r.tail) { float u = (i - 1) / 6f, w = clock * (1.3f + 2.6f * amp) - u * 2.6f; d = q[Hips] * new Vector3(0, 0, -1); d.y = 0; d = d.normalized; float dip = Mathf.Lerp(-58, 34, S(.08f, 1, u)) * Mathf.Deg2Rad; var sd = Vector3.Cross(Vector3.up, d); d = d * Mathf.Cos(dip) + Vector3.up * Mathf.Sin(dip) + sd * (Mathf.Sin(w) * (.10f + .42f * u) - .20f * u); d = d.normalized; }
                        else { float u = (i - 1) / (float)r.n; d = (hang + away * (cape ? .10f : r.b == Tress ? .10f : .07f) + side * (0) + new Vector3(Mathf.Sin(clock * 1.7f + i * .9f + r.b), 0, Mathf.Cos(clock * 1.3f + i * .7f + r.b)) * (.018f + .03f * u)).normalized; }
                        goal = prev + d * r.len; var x = r.x[i]; var v = r.old[i]; v += ((goal - x) * r.stiff - v * r.damp) * h; x += v * h;
                        if (!r.tail && r.b != Tress) for (int k = 0; k < 2; k++) { float off = cape ? .02f : 0; x = Out(x, p[Thigh + k], p[Shin + k], .118f + off, away); x = Out(x, p[Shin + k], p[Foot + k], .100f + off, away); } if (cape) { x = Out(x, p[Hips] + q[Hips] * new Vector3(-.06f, -.10f, .02f), p[Chest] + q[Chest] * new Vector3(-.10f, .30f, .0f), .205f, away); if (r.b == Cape) x = Out(x, p[Arm], p[Fore], .10f, away - q[Chest] * Vector3.right); } if (r.b == Tress) x = Out(x, p[Chest] + q[Chest] * new Vector3(0, -.1f, 0), p[Neck], .225f, away);
                        if (x.y + root.position.y < 0) { } float low = -now[pUp] + .03f; if (now[pUp] > -.01f && x.y < low) x.y = low; x = prev + (x - prev).normalized * r.len; r.old[i] = v; r.x[i] = x; prev = x;
                    }
                }
                r.x[0] = a; for (int i = 0; i < r.n; i++) { var d = (r.x[i + 1] - r.x[i]).normalized; p[r.b + i] = r.x[i]; q[r.b + i] = r.tail ? Quaternion.LookRotation(-d, q[Hips] * Vector3.up) : Along(d, (r.b == Tress ? q[Head] : cape ? q[Chest] : q[Hips]) * new Vector3(0, 0, -1)); }
            }
        }

        // ---- beaten: he goes to dust from the horns down, and the dust is light ----
        readonly List<int> left = new List<int>(); readonly List<Color32> burn = new List<Color32>();
        void Dust_(float k)
        {
            var P = shape.P; var I = shape.I;
            if (k <= 0 || !skin) return; if (when == null)
            {
                torn = shape.Fresh("grudge dust"); torn.MarkDynamic(); skin.sharedMesh = torn; when = new float[I.Count / 3]; float hi = .1f; var h = new float[P.Count]; for (int i = 0; i < h.Length; i++) { h[i] = Posed(i).y; hi = Mathf.Max(hi, h[i]); } for (int i = 0; i < when.Length; i++) { var c = P[I[i * 3]]; float n = Mathf.Sin(c.x * 41 + c.z * 23) * Mathf.Sin(c.y * 37 + c.x * 19) * .5f + .5f, m = Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.55f, 1); when[i] = (1 - h[I[i * 3]] / hi) * .70f + .20f * n + .05f * m; }
                if (skin2) { var Q2 = shape.P2; var K2 = shape.I2; torn2 = shape.Bare("grudge skin, dust"); torn2.MarkDynamic(); skin2.sharedMesh = torn2; when2 = new float[K2.Count / 3]; for (int i = 0; i < when2.Length; i++) { int j = K2[i * 3]; var c = Q2[j]; float n = Mathf.Sin(c.x * 41 + c.z * 23) * Mathf.Sin(c.y * 37 + c.x * 19) * .5f + .5f, m = Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.55f, 1); when2[i] = (1 - Posed(c, shape.W2[j]).y / hi) * .70f + .20f * n + .05f * m; } }
            }
            left.Clear(); burn.Clear(); burn.AddRange(shape.C); var pink = Wild ? new Color(.62f, .42f, 1, 1) : new Color(1, .42f, .78f, 1); Color32 hot = pink; int sparks = 0; for (int i = 0; i < when.Length; i++) { if (when[i] < k) { if (when[i] > k - .022f && i % 61 == 0 && sparks++ < 5) Fx.Burst(World(Posed(I[i * 3])), 1, Hue, .7f, -1.6f, .9f, .05f); continue; } for (int j = 0; j < 3; j++) { left.Add(I[i * 3 + j]); if (when[i] < k + .035f) burn[I[i * 3 + j]] = hot; } } torn.SetColors(burn); torn.SetTriangles(left, 0); if (skin2) { left.Clear(); for (int i = 0; i < when2.Length; i++) if (when2[i] >= k) for (int j = 0; j < 3; j++) left.Add(shape.I2[i * 3 + j]); torn2.SetTriangles(left, 0); }
        }
        Vector3 Posed(int i) { return Posed(shape.P[i], shape.W[i]); } Vector3 Posed(Vector3 v, BoneWeight w) { return (p[w.boneIndex0] + q[w.boneIndex0] * (v - J[w.boneIndex0])) * w.weight0 + (p[w.boneIndex1] + q[w.boneIndex1] * (v - J[w.boneIndex1])) * w.weight1 + (p[w.boneIndex2] + q[w.boneIndex2] * (v - J[w.boneIndex2])) * w.weight2 + (p[w.boneIndex3] + q[w.boneIndex3] * (v - J[w.boneIndex3])) * w.weight3; }

        // ---- light and dust, which hurt nobody ----
        void Moment(string n)
        {
            var c = World(p[Axe] + q[Axe] * new Vector3(0, Blade, .38f)); c.y = root.position.y; if (n == "cleave") { Fx.Dust(c, 12, 4); Fx.Shock(c, 1.3f, Hue, .32f); Sfx.Play("boom", .35f, 1.2f, c); } else if (n == "leap") { shake = .25f; Fx.Dust(c, 18, 6); Fx.Shock(c, 2.4f, Hue, .42f); Sfx.Play("boom", .6f, .95f, c); } else if (n == "cut" || n == "sweep") Sfx.Play("whoosh", n == "sweep" ? .7f : .5f, n == "sweep" ? .62f : .85f, c);
            else if (n == "taunt") { var g = World(p[Axe]); Fx.Dust(g, 8, 3); Fx.Shock(g, 2.6f, Hue, .55f); Sfx.Play("metal", .5f, .6f, g); } else if (n == "power") { Fx.Flash(Muzzle, .6f, Hue); Fx.Shock(root.position, 3, Hue, .6f); } else if (n == "mark") Fx.Flash(Muzzle, .35f, Hue); else if (n == "fall") Fx.Dust(World(new Vector3(.18f, 0, .05f)), 9, 2.5f); else if (n == "guard") Fx.Flash(Muzzle, .25f, Hue);
        }
        readonly Vector3[] trail = new Vector3[24]; readonly float[] trailA = new float[24]; int trailN; Vector3 tipWas; bool tipKnown;
        void Shine(Vector3 at, float dt)
        {
            float gone = mode == 6 ? Mathf.Clamp01((t - 1.15f) / 1.0f) : 0, on = 1 - gone, pulse = .8f + .2f * Mathf.Sin(clock * 2.4f), gl = now[pGlow]; Fx.Dot(World(p[Chest] + q[Chest] * new Vector3(.02f, .235f, .20f)), .13f + .10f * gl, Hue, (.30f + .25f * gl) * pulse * on); var m = p[Axe] + q[Axe] * new Vector3(0, Blade, .27f); Fx.Dot(World(m), .26f + .20f * gl, Hue, (.22f + .38f * gl) * pulse * on); if (mode == 0) for (int s = -1; s <= 1; s += 2) Fx.Dot(World(p[Head] + q[Head] * (Wild ? new Vector3(s * .046f, .090f, .088f) : new Vector3(s * .036f, .115f, .108f))), .040f + .02f * gl, Hue, .35f + .3f * gl);
            // the trace of the edge, only where it is fast
            var tip = World(p[Axe] + q[Axe] * new Vector3(0, Blade + .05f, .40f)); if (dt > 1e-4f) { float sp = tipKnown ? (tip - tipWas).magnitude / dt : 0; tipKnown = true; tipWas = tip; for (int i = trail.Length - 1; i > 0; i--) { trail[i] = trail[i - 1]; trailA[i] = trailA[i - 1] - dt * 5.5f; } trail[0] = tip; trailA[0] = source == "way" || mode == 1 || sp > 90 ? 0 : S(7, 15, sp); trailN = Mathf.Min(trailN + 1, trail.Length); } for (int i = 0; i + 1 < trailN; i++) if (trailA[i + 1] > 0 && trailA[i] > 0) Fx.Strip(trail[i], trail[i + 1], .15f * trailA[i], .15f * trailA[i + 1], Hue, .34f * trailA[i], .34f * trailA[i + 1]);
            // while light gathers in the axe, it comes from all sides
            if (act != null && act.name == "power" && actT < act.moment) for (int i = 0; i < 6; i++) { float u = Mathf.Repeat(clock * 1.7f + i / 6f, 1), g = i * 2.4f; var o = World(m) + new Vector3(Mathf.Sin(g), .5f * Mathf.Cos(i * 1.7f), Mathf.Cos(g)) * (1.1f * (1 - u)); Fx.Strip(o, Vector3.Lerp(o, World(m), .25f), .004f, .030f, Hue, 0, .8f * u * gl); }
            if (act != null && act.name == "guard" && gl > .05f) for (int i = 0; i < 7; i++) { float x = (i - 3) * .17f; Fx.Strip(World(new Vector3(x, .25f + .5f * x * x, .78f - x * x * .5f)), World(new Vector3(x, 1.95f - .5f * x * x, .78f - x * x * .5f)), .085f, .085f, Hue, .05f * gl, .22f * gl); }
            float ring = act == null ? 0 : act.name == "call" ? S(0, .15f, actT) * (1 - S(1.0f, 1.45f, actT)) : act.name == "leave" ? S(.15f, .45f, actT) * (1 - S(1.0f, 1.15f, actT)) : 0; if (ring > 0) { var g = at + Vector3.up * .05f; Fx.Ring(g, .86f * ring, .95f * ring, Hue, .9f * ring, .9f * ring); Fx.Ring(g, 0, .9f * ring, Hue, .15f * ring, .5f * ring); for (int i = 0; i < 6; i++) { float a = clock * .8f + i * 1.047f; Fx.Ring(g, 1.0f * ring, 1.10f * ring, Hue, .8f * ring, 0, true, a, .6f); } }
            Fx.Ring(new Vector3(at.x, at.y + .04f, at.z), 0, .50f, new Color(.12f, .06f, .16f), .45f * on * (now[pUp] < -.1f ? .3f : 1), 0, false);
        }
    }
}
