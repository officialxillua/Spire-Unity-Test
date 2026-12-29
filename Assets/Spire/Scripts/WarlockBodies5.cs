// Cinder, a fire caster for the Warlock, in Nettle's place (key 8) while the switch says so (WarlockPets5.cs): a grown demon woman with ram's horns, a braid and a staff that carries its ember in a small gold cage. By Jimmy.
// Calm, and a little amused by it all. A flame floats over her left hand; it is what she throws, and it grows again.
// Built like Grudge (WarlockBodies3.cs, by Terry), whose way of moving this is: one skin over bones, moves written as keys on a time line, feet that stay where they are put; only cloth, hair and tail lag behind. No physics.
// She faces +z, her right is +x, lengths are metres. 1.76 m with the horns. The shape is in Resources/SpirePets/cinder.bytes.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public class CinderBody : PetBody2
    {
        // ---- the bones, in the order of the file ----
        const int Hips = 0, Belly = 1, Chest = 2, Neck = 3, Head = 4, Jaw = 5, Pad = 6, Arm = 8, Elb = 10, Fore = 12, Turn = 14, Hand = 16, Fing = 18, Tip = 20, Thumb = 22, Thigh = 24, Knee = 26, Shin = 28, Foot = 30, Toe = 32, Axe = 34, Tail = 35, Front = 42, Back = 46, Cape = 54, Tress = 64, Bones = 68;
        const float UpA = .255f, LoA = .234f, UpL = .43f, LoL = .42f, Ankle = .095f, Ball = .10f, Ref = .35f, Cage = 1.60f;

        // ---- the sculpted shape ----
        static Vector3[] J; static Mesh mesh; static List<Vector3> P, N; static List<Vector4> T4, U; static List<Color32> C; static BoneWeight[] W; static List<int> I;
        // the skin that is seen (head, neck, shoulders, arms) is the heroes' own, and their shader paints it (SpirePerson, see People.cs): so she has the face, the lines and the light of our people
        static Mesh bare; static List<Vector3> P2 = new List<Vector3>(), N2 = new List<Vector3>(); static List<Vector4> T2 = new List<Vector4>(), R2 = new List<Vector4>(); static BoneWeight[] W2; static List<int> I2 = new List<int>(); static Vector4 face; static Material paint; static Texture2D parts;
        static bool Load()
        {
            if (mesh) return true; if (P == null)
            {
                var ta = Resources.Load<TextAsset>("SpirePets/cinder"); if (!ta) { Debug.LogError("Spire: Resources/SpirePets/cinder.bytes is missing"); return false; }
                var d = ta.bytes; int o = 0; Func<int> Int = () => { o += 4; return BitConverter.ToInt32(d, o - 4); }; Func<float> F = () => { o += 4; return BitConverter.ToSingle(d, o - 4); }; Func<Vector3> V = () => { float x = F(), y = F(), z = F(); return new Vector3(x, y, z); }; if (Int() != 0x31474452) return false; int nv = Int(), ni = Int(), nb = Int(); J = new Vector3[nb]; for (int i = 0; i < nb; i++) J[i] = V();
                P = new List<Vector3>(nv); N = new List<Vector3>(nv); T4 = new List<Vector4>(nv); U = new List<Vector4>(nv); C = new List<Color32>(nv); W = new BoneWeight[nv]; I = new List<int>(ni);
                for (int i = 0; i < nv; i++) { P.Add(V()); N.Add(new Vector3((sbyte)d[o], (sbyte)d[o + 1], (sbyte)d[o + 2]).normalized); U.Add(new Vector4(d[o + 3], 0, 0, 0)); var s = new Vector3((sbyte)d[o + 4], (sbyte)d[o + 5], (sbyte)d[o + 6]).normalized; T4.Add(new Vector4(s.x, s.y, s.z, 1)); C.Add(new Color32 { r = d[o + 8], g = d[o + 9], b = d[o + 10], a = d[o + 11] }); W[i] = new BoneWeight { boneIndex0 = d[o + 12], boneIndex1 = d[o + 13], boneIndex2 = d[o + 14], boneIndex3 = d[o + 15], weight0 = d[o + 16] / 255f, weight1 = d[o + 17] / 255f, weight2 = d[o + 18] / 255f, weight3 = d[o + 19] / 255f }; o += 20; }
                for (int i = 0; i < ni; i++, o += 2) I.Add(BitConverter.ToUInt16(d, o));
                P2.Clear(); N2.Clear(); T2.Clear(); R2.Clear(); I2.Clear(); if (o + 28 > d.Length || Int() != 0x4e4b5343) { Debug.LogError("Spire: cinder.bytes has no face, it is an old one"); return false; } nv = Int(); ni = Int(); face = new Vector4(F(), F(), F(), F()); W2 = new BoneWeight[nv];
                for (int i = 0; i < nv; i++) { P2.Add(V()); var a = V(); R2.Add(new Vector4(a.x, a.y, a.z, F())); N2.Add(new Vector3((sbyte)d[o], (sbyte)d[o + 1], (sbyte)d[o + 2]).normalized); var s = new Vector3((sbyte)d[o + 4], (sbyte)d[o + 5], (sbyte)d[o + 6]).normalized; T2.Add(new Vector4(s.x, s.y, s.z, 1)); o += 8; W2[i] = new BoneWeight { boneIndex0 = d[o], boneIndex1 = d[o + 1], boneIndex2 = d[o + 2], boneIndex3 = d[o + 3], weight0 = d[o + 4] / 255f, weight1 = d[o + 5] / 255f, weight2 = d[o + 6] / 255f, weight3 = d[o + 7] / 255f }; o += 8; }
                for (int i = 0; i < ni; i++, o += 2) I2.Add(BitConverter.ToUInt16(d, o));
            }
            mesh = Fresh("cinder"); bare = Bare("cinder skin"); return true;
        }
        static Mesh Bare(string name) { var m = new Mesh { name = name }; m.SetVertices(P2); m.SetNormals(N2); m.SetTangents(T2); m.SetUVs(0, R2); m.boneWeights = W2; m.SetTriangles(I2, 0); var b = new Matrix4x4[J.Length]; for (int i = 0; i < b.Length; i++) b[i] = Matrix4x4.Translate(-J[i]); m.bindposes = b; m.RecalculateBounds(); return m; }
        // what the creator of people sets for a hero (Figure.Paint), chosen for her. The picture with the parts of the face is the heroes' own, only the pupils are slits (SpirePets/cinder_face.bytes)
        static Material Skin_
        {
            get
            {
                if (paint) return paint; if (!parts) { var ta = Resources.Load<TextAsset>("SpirePets/cinder_face"); if (ta) { parts = new Texture2D(2, 2, TextureFormat.RGBA32, true, true) { name = "Cinder face" }; parts.LoadImage(ta.bytes); parts.wrapMode = TextureWrapMode.Clamp; parts.filterMode = FilterMode.Trilinear; parts.anisoLevel = 6; } else parts = People.Parts; }
                var m = paint = new Material(Mats.Get("SpirePerson")) { name = "Cinder skin" }; m.SetTexture("_Parts", parts); m.SetVector("_SkinC", People.Ink("#b4696b")); m.SetVector("_EyeC", People.Ink("#a04dff")); m.SetVector("_HairC", People.Ink("#3a1626")); m.SetVector("_Scalp", People.Ink("#35151f")); m.SetVector("_Pick", new Vector4(1, 1, 1, 0)); m.SetVector("_Face0", new Vector4(face.x, face.y, face.z, 0)); m.SetFloat("_BrowY", face.w); m.SetFloat("_Musc", 0); m.SetFloat("_Male", 0); m.SetFloat("_Age", 0);
                m.SetVector("_MkL", new Vector4(.40f, .12f, .46f, .62f)); m.SetVector("_MkP", new Vector4(.50f, .11f, .34f, .70f)); m.SetVector("_MkB", new Vector4(.80f, .34f, .52f, .14f)); m.SetVector("_MkX", new Vector4(.8f, 0, 0, 0)); return m;
            }
        }
        static Mesh Fresh(string name) { var m = new Mesh { name = name }; m.SetVertices(P); m.SetNormals(N); m.SetTangents(T4); m.SetColors(C); m.SetUVs(0, U); m.SetUVs(1, P); m.SetUVs(2, N); m.boneWeights = W; m.SetTriangles(I, 0); var b = new Matrix4x4[J.Length]; for (int i = 0; i < b.Length; i++) b[i] = Matrix4x4.Translate(-J[i]); m.bindposes = b; m.RecalculateBounds(); return m; }

        // ---- a pose is a row of numbers ----
        // axe: here it is the staff. han: where the right hand is; the staff follows it. pal, fin: where the left palm looks and where its fingers point. glow: how large the flame is
        // hips: place and turn. belly, chest: turn against the piece below. head: turn as seen from the ground. axe: the place on the haft .35 from its butt, and its turn. rs, ls: where on the haft the hands are. on: the left hand holds it (1) or is free (0) at wrist. feet: place, heel up in degrees, turned out. up: he leaves the ground. held: the axe goes with the chest
        const int pHip = 0, pHipR = 3, pBel = 6, pChe = 9, pHea = 12, pJaw = 15, pAxe = 16, pAxeQ = 19, pRs = 23, pLs = 24, pOn = 25, pWri = 26, pCurl = 29, pL = 30, pR = 35, pUp = 40, pGlow = 41, pHeld = 42, pPal = 43, pFin = 46, Count = 49;
        class Clip
        {
            public string name; public float[] t; public float[][] k, m;
            /// keys, one line each: the time, then what changes from the key before it
            public Clip(string name, string keys, float[] start)
            {
                this.name = name; var T = new List<float>(); var K = new List<float[]>(); var was = start; Vector3 D = D0, E_ = E0, H = Hand0;
                foreach (var line in keys.Split('\n'))
                {
                    var L = line.Trim(); if (L == "") continue; var a = (float[])was.Clone(); var words = L.Split('|'); T.Add(Num(words[0])); if (words.Length > 1 && words[1].Trim() == "stand") { a = (float[])start.Clone(); D = D0; E_ = E0; H = Hand0; }
                    for (int i = 1; i < words.Length; i++) { var w = words[i].Trim().Split(' '); if (w[0] == "stand") continue; if (w[0] == "D") { D = new Vector3(Num(w[1]), Num(w[2]), Num(w[3])); continue; } if (w[0] == "E") { E_ = new Vector3(Num(w[1]), Num(w[2]), Num(w[3])); continue; } if (w[0] == "han") { H = new Vector3(Num(w[1]), Num(w[2]), Num(w[3])); continue; } int c = Place_(w[0]); for (int j = 1; j < w.Length; j++) a[c + j - 1] = Num(w[j]); }
                    Aim(a, D, E_, was); { var at = H - D.normalized * (a[pRs] - Ref); a[pAxe] = at.x; a[pAxe + 1] = at.y; a[pAxe + 2] = at.z; } K.Add(a); was = a;
                }
                t = T.ToArray(); k = K.ToArray(); int n = t.Length; m = new float[n][]; for (int i = 0; i < n; i++) m[i] = new float[Count];
                // a curve through the keys that never runs past them: it rests where the keys turn round
                for (int c = 0; c < Count; c++) for (int i = 1; i < n - 1; i++) { float h0 = t[i] - t[i - 1], h1 = t[i + 1] - t[i], d0 = (k[i][c] - k[i - 1][c]) / h0, d1 = (k[i + 1][c] - k[i][c]) / h1; if (d0 * d1 > 0) { float w1 = 2 * h1 + h0, w2 = h1 + 2 * h0; m[i][c] = (w1 + w2) / (w1 / d0 + w2 / d1); } }
            }
            static float Num(string s) { return float.Parse(s.Trim(), CultureInfo.InvariantCulture); }
            static int Place_(string s) { switch (s) { case "hip": return pHip; case "turn": return pHipR; case "bel": return pBel; case "che": return pChe; case "hea": return pHea; case "jaw": return pJaw; case "axe": return pAxe; case "rs": return pRs; case "ls": return pLs; case "on": return pOn; case "wri": return pWri; case "curl": return pCurl; case "L": return pL; case "R": return pR; case "up": return pUp; case "glow": return pGlow; case "held": return pHeld; case "pal": return pPal; case "fin": return pFin; } throw new Exception("Cinder: no such word in a move: " + s); }
            public void At(float x, float[] o) { int n = t.Length; if (x <= t[0]) { Array.Copy(k[0], o, Count); return; } if (x >= t[n - 1]) { Array.Copy(k[n - 1], o, Count); return; } int i = 0; while (x > t[i + 1]) i++; float h = t[i + 1] - t[i], u = (x - t[i]) / h, u2 = u * u, u3 = u2 * u, a = 2 * u3 - 3 * u2 + 1, b = (u3 - 2 * u2 + u) * h, c = 3 * u2 - 2 * u3, d = (u3 - u2) * h; for (int j = 0; j < Count; j++) o[j] = k[i][j] * a + m[i][j] * b + k[i + 1][j] * c + m[i + 1][j] * d; }
        }
        // the haft points along d (from butt to blade), the edge looks towards e
        static void Aim(float[] a, Vector3 d, Vector3 e, float[] near) { d = d.normalized; e = (e - d * Vector3.Dot(e, d)).normalized; var q = Quaternion.LookRotation(e, d); float s = near != null && near[pAxeQ] * q.x + near[pAxeQ + 1] * q.y + near[pAxeQ + 2] * q.z + near[pAxeQ + 3] * q.w < 0 ? -1 : 1; a[pAxeQ] = q.x * s; a[pAxeQ + 1] = q.y * s; a[pAxeQ + 2] = q.z * s; a[pAxeQ + 3] = q.w * s; }
        static readonly Vector3 D0 = new Vector3(.05f, 1, -.05f), E0 = new Vector3(0, 0, 1), Hand0 = new Vector3(.355f, 1.065f, .155f); static readonly float[] stand = Stand_();
        static float[] Stand_() { var a = new float[Count]; Put_(a, pHip, .012f, .962f, 0, 0, 7, -1.5f, 0, -2, 1.5f, 1, -7, 1, 2, -3, 2, 0); Aim(a, D0, E0, null); Put_(a, pRs, 1.068f, .30f, 0, -.300f, 1.075f, .215f, .22f); Put_(a, pL, -.118f, 0, .075f, 0, -17, .092f, 0, -.035f, 0, 13); a[pGlow] = 1; Put_(a, pPal, .10f, 1, .05f, -.30f, .06f, 1); var at = Hand0 - D0.normalized * (a[pRs] - Ref); Put_(a, pAxe, at.x, at.y, at.z); return a; }
        static void Put_(float[] a, int at, params float[] v) { for (int i = 0; i < v.Length; i++) a[at + i] = v[i]; }

        // ---- the moves: time | what is where ----
        static readonly MoveOf[] all = { new MoveOf("throw", .72f, .24f), new MoveOf("triple", 1.25f, .26f), new MoveOf("wave", 1.20f, .50f), new MoveOf("burst", 1.35f, .50f), new MoveOf("shield", 3f, .32f, true), new MoveOf("call", 1.25f, .44f), new MoveOf("stepback", .62f, .10f), new MoveOf("play", 2.3f, .95f), new MoveOf("arrive", Coming, .80f), new MoveOf("leave", Going, .42f), new MoveOf("fall", Falling, .76f) };
        public const float Coming = 1.50f, Going = 1.10f, Falling = 2.40f; public override MoveOf[] Moves { get { return all; } }
        static readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>();
        static readonly string[] keys = {
"throw", @"0 | stand
.11 | hip .02 .945 -.035 | turn 0 -14 0 | bel 0 -4 0 | che -5 -20 0 | hea 1 -2 2 | wri -.300 1.42 -.02 | pal .35 .75 .55 | fin -.35 .75 -.55 | curl .30 | glow 1.35 | L -.118 .05 .16 0 -10 | R .092 0 -.035 0 20
.17 | che -5 -16 0 | wri -.285 1.45 .03 | L -.112 .03 .22 -4 -8
.235 | hip .005 .930 .055 | turn 5 10 0 | bel 2 4 0 | che 6 16 0 | hea 4 0 0 | wri -.130 1.37 .400 | pal 0 .15 1 | fin 0 1 .25 | curl .05 | glow 1.3 | L -.110 0 .25 0 -8 | R .092 0 -.035 14 22
.245 | glow 0
.36 | hip .005 .930 .055 | che 7 18 0 | wri -.110 1.32 .425 | fin .05 1 .45
.54 | hip .01 .952 .02 | turn 1 8 -1 | bel 0 0 1 | che 1 -2 1 | hea 2 -3 2 | wri -.255 1.13 .29 | pal .1 1 .2 | fin -.25 .15 1 | curl .22 | glow .35 | L -.116 .03 .15 4 -14 | R .092 0 -.035 2 14
.72 | stand",
"triple", @"0 | stand
.12 | hip .02 .945 -.03 | turn 0 -14 0 | bel 0 -4 0 | che -5 -20 0 | wri -.300 1.42 -.02 | pal .35 .75 .55 | fin -.35 .75 -.55 | glow 1.3 | L -.118 .05 .15 0 -10
.255 | hip .005 .932 .045 | turn 4 10 0 | bel 2 4 0 | che 6 16 0 | hea 4 0 0 | wri -.130 1.37 .400 | pal 0 .15 1 | fin 0 1 .25 | curl .05 | L -.110 0 .22 0 -8 | R .092 0 -.035 10 20 | glow 1.2
.265 | glow 0
.36 | wri -.150 1.32 .36 | che 5 12 0 | han .30 1.16 .10 | D .06 .92 -.38 | rs 1.02
.44 | turn 2 16 0 | che -2 16 0 | han .31 1.22 .03 | D .05 .72 -.69 | wri -.21 1.18 .28 | pal .1 1 .2 | fin -.3 .1 1 | glow .35
.535 | hip .01 .925 .07 | turn 6 -8 0 | bel 2 -6 0 | che 8 -16 0 | hea 5 2 0 | han .145 1.25 .400 | D -.02 .28 .96 | rs .98 | wri -.29 1.16 .12 | glow .8 | L -.110 0 .22 0 -8
.62 | han .150 1.23 .40 | D -.02 .24 .97 | wri -.31 1.27 .02
.73 | hip .02 .938 .02 | turn 2 -14 0 | bel 0 -4 0 | che -3 -20 0 | hea 2 0 0 | han .30 1.12 .20 | D .04 .97 .20 | rs 1.04 | wri -.300 1.44 -.03 | pal .35 .75 .55 | fin -.35 .75 -.55 | glow 1.5
.835 | hip 0 .915 .085 | turn 7 12 0 | bel 3 5 0 | che 9 20 0 | hea 6 0 0 | han .35 1.06 .14 | D .05 1 -.05 | rs 1.068 | wri -.115 1.36 .430 | pal 0 .15 1 | fin 0 1 .25 | curl .05 | L -.110 0 .25 0 -8 | R .095 0 -.035 24 22 | glow 1.5
.845 | glow 0
.97 | wri -.105 1.30 .44 | fin .05 1 .45
1.10 | hip .01 .95 .025 | turn 1 8 -1 | bel 0 0 1 | che 1 -2 1 | hea 2 -3 2 | wri -.255 1.13 .29 | pal .1 1 .2 | fin -.25 .15 1 | curl .22 | glow .35 | L -.116 .03 .15 4 -14 | R .092 0 -.035 2 14
1.25 | stand",
"wave", @"0 | stand
.16 | hip .03 .94 -.02 | turn 2 24 0 | bel 0 8 0 | che 0 18 0 | hea 2 -4 0 | han .40 1.22 .02 | D .42 .72 -.55 | rs .98 | wri -.20 1.20 .30 | L -.120 .04 .16 0 -12
.32 | hip .035 .925 -.03 | turn 3 32 0 | bel 0 12 0 | che 0 22 0 | han .41 1.18 -.06 | D .74 .34 -.58 | rs .94 | L -.125 0 .24 0 -8 | R .100 0 -.05 0 30 | glow .6
.42 | hip .02 .92 .02 | turn 5 10 0 | bel 1 2 0 | che 4 4 0 | han .32 1.13 .30 | D .80 .12 .58 | rs .92
.50 | hip .0 .915 .055 | turn 6 -8 0 | bel 1 -5 0 | che 6 -10 0 | hea 5 0 0 | han .13 1.12 .41 | D .08 .06 1 | rs .92 | R .100 0 -.05 10 30 | wri -.30 1.12 .10 | pal .3 .9 .2
.59 | hip -.01 .92 .055 | turn 5 -20 0 | bel 0 -8 0 | che 5 -18 0 | han -.02 1.13 .38 | D -.72 .10 .69
.70 | turn 4 -24 0 | che 4 -20 0 | han -.05 1.16 .33 | D -.88 .24 .40 | glow .8
.92 | hip .005 .945 .02 | turn 1 -4 0 | bel 0 -2 0 | che 1 -8 0 | hea 2 -2 1 | han .20 1.18 .32 | D -.10 .97 .22 | rs 1.0 | wri -.29 1.09 .20 | pal .1 1 .05 | L -.120 .04 .15 6 -12 | R .092 0 -.035 2 18
1.06 | han .33 1.12 .20 | D .06 .99 -.03 | rs 1.06 | turn 0 5 -1
1.20 | stand",
"burst", @"0 | stand
.16 | hip .01 .955 .0 | turn -2 6 0 | che -3 -4 0 | han .28 1.28 .24 | D .03 1 -.04 | rs 1.03 | wri -.34 1.24 .14 | pal 0 1 0 | glow 1.2
.34 | hip 0 .985 .01 | turn -4 0 0 | bel -4 0 0 | che -9 0 0 | hea -8 0 0 | han .16 1.50 .30 | D .01 1 -.06 | rs 1.0 | wri -.36 1.55 .10 | pal .2 1 0 | glow 1.5 | L -.125 .02 .09 12 -16 | R .100 .01 -.03 14 16
.43 | hip 0 .975 .02 | han .155 1.52 .31
.50 | hip 0 .845 .045 | turn 12 0 0 | bel 5 0 0 | che 12 0 0 | hea 12 0 0 | han .15 .985 .39 | D 0 1 0 | rs .985 | wri -.40 .98 .20 | pal 0 -1 .1 | fin -.6 .1 .8 | curl 0 | glow 0 | L -.150 0 .16 0 -20 | R .140 0 -.10 6 28
.58 | hip 0 .820 .05 | turn 14 0 0 | che 15 0 0 | hea 6 0 0 | wri -.42 .96 .18
.86 | hip 0 .830 .045 | hea 0 0 0
1.10 | hip .005 .92 .02 | turn 3 4 0 | bel 0 0 0 | che 3 -3 0 | hea 1 -2 2 | han .25 1.04 .28 | D .03 1 -.02 | rs 1.04 | wri -.33 1.06 .21 | pal .1 1 .05 | fin -.30 .06 1 | curl .22 | glow .45 | L -.125 .03 .11 4 -18 | R .10 .02 -.05 6 18
1.22 | han .34 1.075 .18 | D .05 1 -.05 | rs 1.065
1.35 | stand",
"shield", @"0 | stand
.16 | hip 0 .94 .01 | turn 2 -4 0 | che 0 -4 0 | han .24 1.22 .30 | D -.02 1 -.02 | rs 1.03 | wri -.30 1.36 .12 | pal 0 .5 .9 | fin -.2 .9 -.3 | glow 1.4 | L -.130 .02 .14 0 -14
.32 | hip 0 .915 .025 | turn 4 -6 0 | bel 1 0 0 | che 3 -6 0 | hea 3 6 3 | han .17 1.24 .36 | D -.07 1 .02 | wri -.235 1.40 .33 | pal 0 .1 1 | fin -.12 1 .1 | curl .10 | glow .15 | L -.135 0 .17 0 -14 | R .115 0 -.07 0 24
1.1 | hip 0 .920 .025 | wri -.250 1.415 .325 | hea 2 5 5
1.9 | hip 0 .914 .025 | wri -.225 1.39 .335 | hea 3 6 3
2.65 | hip 0 .918 .025 | wri -.240 1.40 .33
2.82 | hip .005 .945 .01 | turn 1 4 -1 | bel 0 0 1 | che 1 -5 1 | hea 2 -2 2 | han .29 1.12 .24 | D .02 1 -.04 | rs 1.055 | wri -.28 1.16 .27 | pal .1 1 .2 | fin -.3 .15 1 | curl .22 | glow .7 | L -.122 .02 .11 4 -16 | R .097 .02 -.05 4 16
3 | stand",
"call", @"0 | stand
.18 | hip .02 .955 -.02 | turn 0 -4 0 | che -3 -12 0 | hea 0 2 5 | wri -.27 1.34 .12 | pal .4 .3 .9 | fin -.2 1 -.1 | curl .30 | glow 1.2
.36 | hip .01 .955 .02 | turn 1 8 0 | che 2 10 0 | hea 1 -2 7 | wri -.150 1.395 .385 | pal 0 -1 .1 | fin .06 .08 1 | curl .28 | glow 1.0
.44 | wri -.140 1.39 .410 | glow 1.5
.62 | wri -.150 1.385 .395 | hea 2 -3 8 | glow .5
.72 | wri -.175 1.33 .360 | pal .1 1 .1 | fin -.05 .1 1 | curl .10
.84 | wri -.185 1.33 .350 | curl .72 | hea -2 -3 9
.95 | curl .20
1.05 | wri -.24 1.18 .29 | curl .35 | hea 1 -3 5 | glow .8 | turn 0 8 -1 | che 0 -2 1
1.25 | stand",
"stepback", @"0 | stand
.07 | hip .01 .90 .0 | turn 8 6 0 | che 6 -4 0 | han .34 1.10 .22 | D .03 .97 .20 | rs 1.05
.16 | hip .0 .955 -.02 | up .07 | turn 7 4 0 | che 9 -6 0 | hea 6 0 0 | han .30 1.16 .28 | D .0 .82 .56 | rs 1.0 | wri -.36 1.16 .20 | L -.115 .02 .20 -14 -10 | R .095 .05 -.16 34 14 | glow .8
.30 | hip 0 .945 -.03 | up .05 | turn 9 4 0 | che 10 -6 0 | L -.115 .05 .22 -10 -10 | R .095 .03 -.18 20 14
.38 | up 0 | hip .0 .880 -.02 | turn 12 6 0 | che 9 -5 0 | L -.118 0 .17 0 -12 | R .100 0 -.14 10 16 | han .32 1.08 .24 | D .02 .95 .28 | rs 1.03
.50 | hip .01 .945 0 | turn 2 7 -1 | che 2 -6 1 | hea 2 -2 2 | han .345 1.07 .18 | D .04 1 .02 | rs 1.062 | wri -.31 1.09 .21 | L -.118 .02 .11 3 -15 | R .094 0 -.06 2 14 | glow 1
.62 | stand",
"play", @"0 | stand
.28 | hip .016 .960 0 | hea 9 -14 3 | wri -.275 1.10 .24 | pal .15 1 .1 | curl .35 | glow 1.1
.50 | wri -.262 1.225 .275 | curl .05 | hea 0 -12 4
.95 | wri -.268 1.215 .270 | hea -7 -12 5 | glow 1.35 | curl .02
1.30 | wri -.275 1.10 .245 | hea 10 -14 4 | curl .30 | glow 1.0
1.62 | wri -.285 1.09 .235 | pal .3 1 .35 | fin -.1 .15 1 | curl .55 | hea 12 -14 2 | glow .7
1.86 | pal .1 1 .05 | fin -.3 .06 1 | curl .08 | glow 1.4 | hea 8 -11 2
2.3 | stand",
"fall", @"0 | stand
.22 | hip .02 .915 -.08 | turn -7 8 3 | bel -4 0 0 | che -10 4 0 | hea -6 6 6 | han .33 1.08 .22 | rs 1.03 | wri -.34 1.10 .10 | glow .5 | R .10 .04 -.17 6 18
.42 | hip .02 .80 -.05 | turn 6 4 2 | che 8 0 0 | hea 10 2 4 | han .30 1.02 .32 | D .02 1 0 | rs 1.02 | R .11 .05 -.34 34 12 | wri -.30 .98 .22 | glow .2
.60 | hip .02 .63 -.01 | turn 8 2 0 | che 12 0 0 | hea 16 0 2 | han .25 .93 .38 | rs .93 | R .11 .01 -.50 62 8 | L -.125 .03 .19 0 -10
.76 | hip .02 .510 .0 | turn 5 0 0 | bel 5 0 0 | che 13 0 0 | hea 24 0 2 | han .22 .87 .38 | rs .87 | wri -.19 .60 .28 | pal 0 -1 0 | fin .1 0 1 | glow 0 | L -.130 0 .24 0 -10 | R .105 0 -.52 76 6
1.10 | hip .02 .505 0 | che 17 0 0 | hea 31 0 0
2.40 | hip .02 .500 0 | che 20 0 0 | hea 36 0 0",
"arrive", @"0 | stand | hip 0 .72 .02 | turn 14 -30 0 | bel 6 0 0 | che 18 -20 0 | hea 24 10 0 | han .24 .92 .28 | rs .92 | D .02 1 0 | wri -.12 1.00 .34 | pal .6 .6 -.3 | fin .8 .1 .5 | curl .8 | glow .2 | L -.130 0 .17 0 -14 | R .115 0 -.12 14 18 | up -1.72
.10 | up -1.72
.55 | up 0 | glow .6
.66 | hip 0 .70 .02
.80 | hip 0 .90 .01 | turn 3 0 0 | bel 0 0 0 | che 0 0 0 | hea 4 0 0 | han .32 1.03 .22 | rs 1.03 | wri -.36 1.20 .16 | pal .1 1 .1 | fin -.5 .1 .8 | curl .05 | glow 1.6
1.05 | hip .01 .958 0 | turn -1 6 -1 | che -3 -5 1 | hea -3 -4 6 | han .35 1.06 .17 | rs 1.062 | wri -.34 1.15 .19 | glow 1.2 | L -.122 .02 .10 3 -16 | R .096 .01 -.06 3 15
1.50 | stand",
"leave", @"0 | stand
.20 | hea 1 -4 6 | wri -.24 1.20 .30 | pal .1 1 0 | curl .1 | glow 1.3
.36 | wri -.20 1.30 .30 | pal .5 .8 .2 | curl .9 | glow .5 | hea 4 -4 6
.42 | glow 0 | curl 1
.56 | up 0 | che 4 -3 0 | hea 9 -3 4
1.05 | up -2.05
1.10 | up -2.10" };
        static Clip ClipOf(string n) { if (clips.Count == 0) for (int i = 0; i < keys.Length; i += 2) clips[keys[i]] = new Clip(keys[i], keys[i + 1], stand); Clip c; clips.TryGetValue(n, out c); return c; }

        // ---- who he is just now ----
        readonly SkinnedMeshRenderer skin, skin2; readonly Transform[] b = new Transform[Bones]; readonly Vector3[] p = new Vector3[Bones]; readonly Quaternion[] q = new Quaternion[Bones];
        readonly float[] now = (float[])stand.Clone(), from = new float[Count], way = new float[Count], go_ = new float[Count]; string source = "way"; float mix = 9, mixFor = .15f;
        int mode; float t, step, amp, run, going, shake, hitAt, turnWas, lean, wound = -1, held, swing, clip0; bool begun, snapped, flew; const string blow = "throw"; Mesh torn, torn2; float[] when, when2; Vector3 lastRoot; Quaternion lastTurn = Quaternion.identity;

        public CinderBody(bool whole = false)
        {
            root = new GameObject("Cinder").transform; if (!Load()) return; for (int i = 0; i < Bones; i++) { b[i] = new GameObject("bone" + i).transform; b[i].SetParent(root, false); } var g = new GameObject("skin"); g.transform.SetParent(root, false); skin = g.AddComponent<SkinnedMeshRenderer>(); skin.sharedMaterial = Mats.Actor; skin.bones = b; skin.rootBone = root; skin.quality = SkinQuality.Bone4; skin.sharedMesh = mesh; skin.localBounds = new Bounds(new Vector3(0, 1.3f, 0), new Vector3(5, 5, 5)); skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; own.Add(skin);
            g = new GameObject("bare skin"); g.transform.SetParent(root, false); skin2 = g.AddComponent<SkinnedMeshRenderer>(); skin2.sharedMaterial = Skin_; skin2.bones = b; skin2.rootBone = root; skin2.quality = SkinQuality.Bone4; skin2.sharedMesh = bare; skin2.localBounds = skin.localBounds; skin2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; own.Add(skin2);
            MakeRows(); if (!whole) { mode = 1; Do("arrive"); }
        }
        public override bool Ready { get { return mode == 0 && (act == null || act.name != "arrive"); } }
        /// where the fire of the move that is running starts: over her left hand, in the cage of the staff, or at its foot on the ground
        public override Vector3 Muzzle { get { if (!root) return Vector3.zero; string n = act != null ? act.name : wound >= 0 ? blow : ""; return n == "wave" || n == "triple" && actT > .40f && actT < .72f ? CageAt : n == "burst" ? World(p[Axe]) : World(flame); } }
        Vector3 CageAt { get { return World(p[Axe] + q[Axe] * new Vector3(0, Cage, 0)); } } Vector3 flame; float quiet;
        /// the three shots of "triple", in seconds after it began (at the speed 1)
        public static readonly float[] Three = { .26f, .54f, .84f };
        // Nettle's moves by her names (WarlockPets3.cs), until Cinder has abilities of her own. They begin just before the fire leaves, as Nettle's do
        public override void Show(string n, float quick = 1) { if (mode != 0) return; string m = n == "volley" ? "burst" : n == "line" ? "wave" : n == "bristle" || n == "gobble" ? "play" : n == "recall" ? "call" : n == "thorns" ? "triple" : "throw"; if (Do(m, quick) >= 0 && m != "play" && m != "call") actT = Mathf.Max(0, act.moment - .07f); }
        protected override void Began(string n) { wound = -1; quiet = 0; if (n == "arrive") mode = 1; else if (n == "fall") { mode = 6; t = 0; } else if (n == "leave") { mode = 5; t = 0; } }
        /// the blow that was being drawn back lands (Bite), or he comes down from a leap (Fly)
        public override void Snap() { snapped = true; } public override void Hurt() { hurt = .14f; shake = 1; hitAt = clock; }
        /// sends him away. Beaten (Do("fall")) he kneels and goes to dust, otherwise he bows and sinks into the circle he came from
        public override void Leave() { if (!root || !skin) { Destroy(); return; } if (mode != 6) Do("leave"); float l = mode == 6 ? Falling : Going; var at = root.position - Vector3.up * lifted; float yaw = turnWas; Last(l, dt => Set(at, yaw, 0, 0, 0, 1, dt)); } float lifted;
        public override void Destroy() { base.Destroy(); if (torn) UnityEngine.Object.Destroy(torn); if (torn2) UnityEngine.Object.Destroy(torn2); torn = torn2 = null; }

        // ---- standing and going ----
        void Way(float v, float dt, float[] o)
        {
            bool walks = v > .2f; amp = Mathf.MoveTowards(amp, walks ? 1 : 0, dt * 4.5f); run = Mathf.Lerp(run, S(2.4f, 4.4f, v), 1 - Mathf.Exp(-8 * dt)); float round = .98f + .40f * Mathf.Min(v, 8), was = step; step += dt * v / round; float share = Mathf.Min(.60f, (.80f + .10f * run) / round), half = share * round / 2 * amp;
            float a = step * Mathf.PI * 2, sway = Mathf.Sin(a + .3f) * amp, slow = Mathf.Sin(clock * 1.25f), br = slow * (1 - amp), look = Mathf.Sin(clock * .31f) * Mathf.Sin(clock * .19f + 1) * (1 - amp); Array.Copy(stand, o, Count); float two = Mathf.Cos(a * 2 + .55f);
            o[pHip] = Mathf.Lerp(stand[pHip] + .014f * Mathf.Sin(clock * .42f), -.016f * sway * (1 - run), amp); o[pHip + 1] += .004f * amp - .050f * run + two * (.011f + .026f * run) * amp + .004f * br; o[pHip + 2] += .02f * run; o[pHipR] += 1 * amp + 10 * run; o[pHipR + 1] = 7 * (1 - amp) - 7 * sway * (1 + .3f * run); o[pHipR + 2] = -1.5f * (1 - amp) + 3.2f * Mathf.Cos(a) * amp * (1 - .4f * run);
            o[pBel] += 2 * run + .8f * br; o[pBel + 1] += 3 * sway; o[pBel + 2] = 1.5f * (1 - amp) - 1.6f * Mathf.Cos(a) * amp; o[pChe] += 4 * run + 1.6f * br + lean; o[pChe + 1] += 8 * sway * (1 + .3f * run) + 5 * amp; o[pChe + 2] = 1 * (1 - amp) - 1.8f * Mathf.Cos(a) * amp; o[pHea] += 1.2f * br - 3 * run; o[pHea + 1] = -3 * (1 - amp) + 22 * look; o[pHea + 2] = 2 + 3 * look;
            // the staff: a walking stick at a walk, carried low and slanting when she runs
            { float st = Mathf.Sin(a); var han = Vector3.Lerp(new Vector3(.355f - .010f * amp, 1.065f + .045f * amp * Mathf.Max(0, -Mathf.Cos(a)), .155f * (1 - amp) + amp * (.10f - .15f * st)), new Vector3(.315f, .905f + .02f * two, .05f - .10f * st), run); var d = Vector3.Lerp(new Vector3(.05f, 1, -.05f + amp * .16f * st), new Vector3(.18f, .62f, .78f), run); float rs = Mathf.Lerp(1.068f, .86f, run); o[pRs] = rs; Aim(o, d, E0 + new Vector3(0, -.8f * run, 0), stand); var at = han - d.normalized * (rs - Ref); o[pAxe] = at.x; o[pAxe + 1] = at.y; o[pAxe + 2] = at.z; }
            float sw = Mathf.Sin(a + .15f); o[pWri] += .015f * Mathf.Sin(clock * .8f) * (1 - amp) - .01f * run; o[pWri + 1] += .012f * Mathf.Sin(clock * 1.25f + .5f) * (1 - amp) + (.02f + .05f * sw) * run; o[pWri + 2] += .035f * sw * amp - (.02f - .10f * sw) * run * amp; o[pPal + 2] += .35f * run; o[pCurl] = .22f + .06f * Mathf.Sin(clock * 2.1f) + .15f * run; o[pGlow] = 1 - .25f * run;
            for (int k = 0; k < 2; k++)
            {
                float g = Mathf.Repeat(step + k * .5f, 1), at, up = 0, pit; if (g < share) { float u = g / share; at = half * (1 - 2 * u); pit = u < .14f ? -16 * (1 - u / .14f) * (1 - run) : u > .62f ? (34 + 14 * run) * S(.62f, 1.05f, u) : 0; } else { float u = (g - share) / (1 - share), e = u * u * (3 - 2 * u); at = half * (-1 + 2 * (e + .10f * Mathf.Sin(u * Mathf.PI) * u)); up = Mathf.Sin(u * Mathf.PI) * (.055f + .15f * run * (1 - .45f * u)); pit = Mathf.Lerp(31 + 12 * run, -16 * (1 - run), S(0, 1, u)) + 30 * run * Mathf.Sin(Mathf.Clamp01(u * 1.6f) * Mathf.PI); }
                int c = k == 0 ? pL : pR; o[c] = Mathf.Lerp(stand[c], (k == 0 ? -1 : 1) * (.062f - .022f * run), amp); o[c + 1] = up * amp; o[c + 2] = Mathf.Lerp(stand[c + 2], at, amp); o[c + 3] = pit * amp; o[c + 4] = Mathf.Lerp(stand[c + 4], k == 0 ? -5 : 5, amp); if (walks && Mathf.Floor(was + k * .5f) != Mathf.Floor(step + k * .5f)) { var f = World(new Vector3(o[c], 0, half)); if (run > .5f) Fx.Dust(f, 1, 1.1f); }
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
            else if (mouth > .001f && wound < 0) { wound = 0; swing = 0; held = 0; clip0 = .11f; }
            var mv = wound >= 0 ? Move(blow) : null; if (wound >= 0)
            {
                if (snapped && wound < 1) { wound = 1; swing = mv.moment; Moment(blow); } else if (wound >= 1) { swing += dt; if (swing >= mv.length) wound = -1; } else if (mouth <= .001f) wound = -1; else { held = mouth >= 1 ? held + dt : 0; swing = Mathf.Max(swing, mouth < 1 ? clip0 * mouth : Mathf.Min(mv.moment - .004f, clip0 + held * (mv.moment - clip0) / .135f)); }
            }
            else if (snapped && flew && mode == 0 && act == null) Fx.Dust(root.position, 6, 2.5f);
            snapped = false; flew = fly;
            going = Mathf.MoveTowards(going, v > .2f && mode == 0 ? 1 : 0, dt * 6);
            if (fly) { act = null; float k = Mathf.Clamp01((tumble + 60) / 200); ClipOf("stepback").At(Mathf.Lerp(.06f, .36f, k), go_); go_[pUp] = 0; Blend("fly", go_, .10f, dt); }
            else if (act != null || mode == 6 || mode == 5) { string n = act != null ? act.name : mode == 6 ? "fall" : "leave"; ClipOf(n).At(act != null ? actT : 99, go_); Feet(); Blend(n, go_, .10f, dt); }
            else if (wound >= 0) { ClipOf(blow).At(swing, go_); Feet(); Blend("blow", go_, .11f, dt); }
            else Blend("way", way, .20f, dt);
            float z = now[pUp]; lifted = z; root.position = at + Vector3.up * (z * size); root.rotation = E(0, yaw * Mathf.Rad2Deg); root.localScale = Vector3.one * size; Solve(); Rows(dt); for (int i = 0; i < Bones; i++) { b[i].localPosition = p[i]; b[i].localRotation = q[i]; }
            if (mode == 6) Dust_(Mathf.Clamp01((t - 1.05f) / 1.15f)); Shine(at, dt); Blink(dt); if (act == null && mode == 0 && amp < .05f && wound < 0) { quiet += dt; if (quiet > 6.5f) { quiet = 0; Do("play"); } } else if (act == null) quiet = 0; lastRoot = root.position; lastTurn = root.rotation;
        }
        // while he walks, his feet walk, whatever the arms do
        void Feet() { if (going <= 0) return; float g = S(0, 1, going); for (int i = pL; i < pUp; i++) go_[i] = Mathf.Lerp(go_[i], way[i], g); go_[pHip + 1] = Mathf.Lerp(go_[pHip + 1], Mathf.Min(go_[pHip + 1], way[pHip + 1]), g); go_[pHip + 2] = Mathf.Lerp(go_[pHip + 2], way[pHip + 2], g); go_[pHipR + 1] = Mathf.Lerp(go_[pHipR + 1], go_[pHipR + 1] * .35f, g); }

        // ---- from the row to the bones ----
        void On(int j, int up, Quaternion turn) { p[j] = p[up] + q[up] * (J[j] - J[up]); q[j] = turn; }
        static Quaternion Along(Vector3 d, Vector3 back) { if ((-back + d * Vector3.Dot(back, d)).sqrMagnitude < 1e-8f) back = Mathf.Abs(d.y) < .9f ? Vector3.up : Vector3.forward; if (d.sqrMagnitude < 1e-8f) return Quaternion.identity; return Quaternion.LookRotation((-back + d * Vector3.Dot(back, d)).normalized, -d); }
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
            Vector3 lo = p[Hips] + q[Hips] * new Vector3(0, .02f, 0), hi = p[Chest] + q[Chest] * new Vector3(0, .12f, 0), ax = hi - lo; float worst = 0; for (int i = 0; i <= 6; i++) { var x = butt + along * (.10f * i - .02f); float k = Mathf.Clamp01(Vector3.Dot(x - lo, ax) / ax.sqrMagnitude); var o = x - (lo + ax * k); var d = Quaternion.Inverse(q[Chest]) * o; float far = Mathf.Sqrt(d.x * d.x / 1.44f + d.y * d.y + d.z * d.z), miss = .150f - far; if (miss > worst) worst = miss; }
            return worst > 0 ? q[Chest] * new Vector3(0, 0, worst) : Vector3.zero;
        }
        static bool home; static Vector3 homeP; static Quaternion homeQ; static void Home() { home = true; var h = E(stand[pHipR], stand[pHipR + 1], stand[pHipR + 2]); var l = h * E(stand[pBel], stand[pBel + 1], stand[pBel + 2]); homeP = new Vector3(stand[pHip], stand[pHip + 1], stand[pHip + 2]) + h * (J[Belly] - J[Hips]) + l * (J[Chest] - J[Belly]); homeQ = l * E(stand[pChe], stand[pChe + 1], stand[pChe + 2]); }
        // one arm: the hand closes round the haft at this place, thumb towards the blade; on 0: the wrist goes where the row says. Gives back what is missing
        Vector3 ArmTo(int k, Vector3 grip, Vector3 along, float on)
        {
            float s = k == 0 ? -1 : 1; var rest = p[Chest] + q[Chest] * (J[Arm + k] - J[Chest]); var hold = new Vector3(-s * .026f, -.076f, 0); var free = new Vector3(now[pWri], now[pWri + 1], now[pWri + 2]); Vector3 sh = rest, e = rest, w = grip; Quaternion hq = Quaternion.identity; Vector3 pole = Vector3.zero; Vector3 want = on > .5f ? grip : free; var lost = Vector3.zero;
            for (int n = 0; n < 4; n++)
            {
                var d = want - rest; sh = rest + new Vector3(0, .055f * Mathf.Clamp01(d.y / .42f), 0) + q[Chest] * new Vector3(-s * .030f * Mathf.Clamp01(d.y / .4f) - .06f * s * Mathf.Clamp01(-s * d.x / .6f) * .5f, 0, .035f * Mathf.Clamp(d.z / .45f, -.5f, 1));
                float high = S(.02f, .48f, d.y); pole = q[Chest] * Vector3.Lerp(new Vector3(s * .42f, -.55f, -.72f), new Vector3(s * 1, -.05f, .28f), high); Bend(sh, want, UpA, LoA, pole, out e, out w); lost = want - w; var fore = (w - e).normalized; var gq = Quaternion.LookRotation(along, -fore); var fwd = q[Chest] * new Vector3(-s * .35f, 0, 1); var fq = Quaternion.LookRotation((fwd - fore * Vector3.Dot(fwd, fore)).normalized, -fore); if (k == 0) { var pn = new Vector3(now[pPal], now[pPal + 1], now[pPal + 2]).normalized; var fd = new Vector3(now[pFin], now[pFin + 1], now[pFin + 2]); fd = (fd - pn * Vector3.Dot(fd, pn)).normalized; fq = Quaternion.LookRotation(Vector3.Cross(pn, -fd), -fd); } hq = Half(fq, gq, S(0, 1, on)); var g2 = Vector3.Lerp(free, grip - gq * hold, S(0, 1, on)); want = g2;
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
        readonly List<Row> rows = new List<Row>(); void MakeRows() { AddRow(Front, 4, Hips, 90, 8); AddRow(Back, 4, Hips, 70, 7); AddRow(Back + 4, 4, Hips, 70, 7); AddRow(Cape, 5, Hips, 60, 6); AddRow(Cape + 5, 5, Hips, 60, 6); AddRow(Tress, 4, Head, 120, 15); AddRow(Tail, 7, Hips, 55, 7); rows[rows.Count - 1].tail = true; }
        void AddRow(int b, int n, int on, float stiff, float damp) { var r = new Row { b = b, n = n, on = on, stiff = stiff, damp = damp, len = (J[b + 1] - J[b]).magnitude, x = new Vector3[n + 1], old = new Vector3[n + 1] }; for (int i = 0; i <= n; i++) r.x[i] = r.old[i] = i < n ? J[b + i] : J[b + n - 1] * 2 - J[b + n - 2]; rows.Add(r); }
        Vector3 Out(Vector3 a, Vector3 u, Vector3 v, float r, Vector3 lean_) { var d = v - u; float k = Mathf.Clamp01(Vector3.Dot(a - u, d) / d.sqrMagnitude); var c = u + d * k; var o = a - c; float m = o.magnitude; if (m >= r) return a; o = o + lean_ * .05f; return c + o.normalized * r; }
        void Rows(float dt)
        {
            // the points live on him; what he moved since the last picture, they have not moved yet
            var back = Quaternion.Inverse(root.rotation); var shift = lastRoot - root.position; bool far = shift.magnitude > 1.5f; var spin = back * lastTurn; float sc = root.localScale.x; int n = Mathf.Max(1, Mathf.CeilToInt(dt / .009f)); float h = dt / n;
            foreach (var r in rows)
            {
                if (!far && dt > 1e-4f) for (int i = 1; i <= r.n; i++) { var ox = r.x[i]; r.x[i] = back * shift * (.42f / sc) + spin * ox; var vel = Vector3.ClampMagnitude(spin * r.old[i], 6); r.old[i] = vel; }
                p[r.b] = p[r.on] + q[r.on] * (J[r.b] - J[r.on]); var a = p[r.b]; Vector3 hang = Vector3.down, side = q[r.on] * Vector3.forward; side.y = 0; side = side.normalized; bool front = r.b == Front, cape = r.b == Cape || r.b == Cape + 5; Vector3 away = front ? side : cape ? Vector3.Cross(Vector3.up, side) * (r.b == Cape ? -1 : 1) : -side;
                for (int s = 0; s < n; s++)
                {
                    var goal = a; var prev = a; for (int i = 1; i <= r.n; i++)
                    {
                        Vector3 d; if (r.tail) { float u = (i - 1) / 6f, w = clock * (1.3f + 2.6f * amp) - u * 2.6f; d = q[Hips] * new Vector3(0, 0, -1); d.y = 0; d = d.normalized; float dip = Mathf.Lerp(-62, 42, S(.05f, 1, u)) * Mathf.Deg2Rad; var sd = Vector3.Cross(Vector3.up, d); d = d * Mathf.Cos(dip) + Vector3.up * Mathf.Sin(dip) + sd * (Mathf.Sin(w) * (.10f + .42f * u) - .20f * u); d = d.normalized; }
                        else { float u = (i - 1) / (float)r.n; d = (hang + away * (cape ? .10f : r.b == Tress ? .10f : .07f) + side * (0) + new Vector3(Mathf.Sin(clock * 1.7f + i * .9f + r.b), 0, Mathf.Cos(clock * 1.3f + i * .7f + r.b)) * (.018f + .03f * u)).normalized; }
                        goal = prev + d * r.len; var x = r.x[i]; var v = r.old[i]; v += ((goal - x) * r.stiff - v * r.damp) * h; x += v * h;
                        if (!r.tail && r.b != Tress) for (int k = 0; k < 2; k++) { float off = cape ? .012f : 0; x = Out(x, p[Thigh + k], p[Shin + k], .092f + off, away); x = Out(x, p[Shin + k], p[Foot + k], .074f + off, away); } if (r.b == Tress) x = Out(x, p[Chest] + q[Chest] * new Vector3(0, -.08f, 0), p[Neck], .135f, away);
                        if (x.y + root.position.y < 0) { } float low = -now[pUp] + .03f; if (now[pUp] > -.01f && x.y < low) x.y = low; x = prev + (x - prev).normalized * r.len; r.old[i] = v; r.x[i] = x; prev = x;
                    }
                }
                r.x[0] = a; for (int i = 0; i < r.n; i++) { var d = (r.x[i + 1] - r.x[i]).normalized; p[r.b + i] = r.x[i]; q[r.b + i] = r.tail ? Quaternion.LookRotation(-d, q[Hips] * Vector3.up) : Along(d, (r.b == Tress ? q[Head] : q[Hips]) * new Vector3(0, 0, -1)); }
            }
        }

        // ---- beaten: he goes to dust from the horns down, and the dust is light ----
        readonly List<int> left = new List<int>(); readonly List<Color32> burn = new List<Color32>();
        void Dust_(float k)
        {
            if (k <= 0 || !skin) return; if (when == null)
            {
                torn = Fresh("cinder embers"); torn.MarkDynamic(); skin.sharedMesh = torn; when = new float[I.Count / 3]; float hi = .1f; var h = new float[P.Count]; for (int i = 0; i < h.Length; i++) { h[i] = Posed(i).y; hi = Mathf.Max(hi, h[i]); } for (int i = 0; i < when.Length; i++) { var c = P[I[i * 3]]; float n = Mathf.Sin(c.x * 41 + c.z * 23) * Mathf.Sin(c.y * 37 + c.x * 19) * .5f + .5f, m = Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.55f, 1); when[i] = (1 - h[I[i * 3]] / hi) * .70f + .20f * n + .05f * m; }
                torn2 = Bare("cinder skin, burning"); torn2.MarkDynamic(); skin2.sharedMesh = torn2; when2 = new float[I2.Count / 3]; for (int i = 0; i < when2.Length; i++) { int j = I2[i * 3]; var c = P2[j]; float n = Mathf.Sin(c.x * 41 + c.z * 23) * Mathf.Sin(c.y * 37 + c.x * 19) * .5f + .5f, m = Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.55f, 1); when2[i] = (1 - Posed(c, W2[j]).y / hi) * .70f + .20f * n + .05f * m; }
            }
            left.Clear(); burn.Clear(); burn.AddRange(C); var pink = new Color(.74f, .36f, 1); Color32 hot = pink; int sparks = 0; for (int i = 0; i < when.Length; i++) { if (when[i] < k) { if (when[i] > k - .022f && i % 61 == 0 && sparks++ < 5) Fx.Burst(World(Posed(I[i * 3])), 1, Fire, .7f, -1.6f, .9f, .05f); continue; } for (int j = 0; j < 3; j++) { left.Add(I[i * 3 + j]); if (when[i] < k + .035f) burn[I[i * 3 + j]] = hot; } } torn.SetColors(burn); torn.SetTriangles(left, 0); left.Clear(); for (int i = 0; i < when2.Length; i++) if (when2[i] >= k) for (int j = 0; j < 3; j++) left.Add(I2[i * 3 + j]); torn2.SetTriangles(left, 0);
        }
        Vector3 Posed(int i) { return Posed(P[i], W[i]); } Vector3 Posed(Vector3 v, BoneWeight w) { return (p[w.boneIndex0] + q[w.boneIndex0] * (v - J[w.boneIndex0])) * w.weight0 + (p[w.boneIndex1] + q[w.boneIndex1] * (v - J[w.boneIndex1])) * w.weight1 + (p[w.boneIndex2] + q[w.boneIndex2] * (v - J[w.boneIndex2])) * w.weight2 + (p[w.boneIndex3] + q[w.boneIndex3] * (v - J[w.boneIndex3])) * w.weight3; }

        // ---- fire: always purple for the Warlock (Owen): deep violet edge, lilac, nearly white at heart ----
        public static readonly Color Fire = new Color(.74f, .36f, 1), Heart_ = new Color(.96f, .89f, 1), Edge = new Color(.33f, .10f, .86f);
        static void Flame(Vector3 at, float s, float clock, float on = 1)
        {
            if (s <= .02f || on <= 0) return; Fx.Dot(at + Vector3.up * .02f * s, .15f * s, Fire, .34f * on); 
            // two or three tongues, each drawn in short pieces: a round belly low down, a long thin tip, and a wave that runs up through it. Purple with straight edges looks like crystal, so nothing here is straight for long
            int N = s > 1.1f ? 7 : 5, many = s > .6f ? 3 : 2; for (int c = 0; c < 3; c++) for (int i = 0; i < (c == 2 ? 1 : many); i++)
            {
                float t = clock * (7.5f + i * 1.3f) + i * 2.3f, h = (i == 0 ? .235f : i == 1 ? .150f : .115f) * (1 + .20f * Mathf.Sin(t * 1.3f)) * s, w = (i == 0 ? .042f : .017f) * s, turn = i * 3.0f + clock * .8f; var b = at + new Vector3(0, -.040f * s, 0) + (i == 0 ? Vector3.zero : new Vector3(Mathf.Sin(turn), .5f, Mathf.Cos(turn)) * .020f * s);
                {
                    // edge, flame, heart: the same tongue, each one lower and thinner than the one round it
                    float hh = h * (c == 0 ? 1 : c == 1 ? .80f : .56f), ww = w * (c == 0 ? 1 : c == 1 ? .74f : .46f), al = (c == 0 ? .62f : c == 1 ? .85f : 1) * on; var hue = c == 0 ? Edge : c == 1 ? Fire : Heart_; var was = b; float wasW = ww * .35f, wasA = al;
                    for (int k = 1; k <= N; k++) { float u = k / (float)N, v = u * hh / h, sway = .19f * h * v * (.35f + v); var q = b + new Vector3(Mathf.Sin(t - v * 3.1f) * sway, u * hh, Mathf.Cos(t * .8f - v * 2.7f) * sway); float wide = k == N ? .0006f * s : ww * Mathf.Sin(Mathf.PI * Mathf.Pow(.06f + .94f * u, .62f)) * 1.02f + .0006f * s, a = al * (1 - .75f * u * u * u); Fx.Strip(was, q, wasW, wide, hue, wasA, a, false); was = q; wasW = wide; wasA = a; }
                }
            }
            Fx.Dot(at, .060f * s, Heart_, .45f * on);
            // a spark that comes loose at the tip
            if (s > .8f) { float u = Mathf.Repeat(clock * 1.7f, 1); Fx.Dot(at + new Vector3(Mathf.Sin(clock * 5) * .022f, .15f + .13f * u, Mathf.Cos(clock * 4) * .022f) * s, .016f * s * (1 - u * .6f), Fire, .9f * (1 - u) * on, false); }
        }
        void Moment(string n)
        {
            var c = World(p[Axe]); c.y = root.position.y - lifted + .02f; if (n == "throw" || n == "triple") { Fx.Flash(Muzzle, .28f, Fire); Sfx.Play("cast", .25f, 1.35f, Muzzle); } else if (n == "wave") Sfx.Play("whoosh", .5f, .9f, CageAt); else if (n == "burst") { Fx.Dust(c, 9, 4); Fx.Shock(c, 2.2f, Fire, .45f); Fx.Shock(c, 2.5f, Edge, .55f); Fx.Burst(c + Vector3.up * .1f, 16, Fire, 5, 1); Sfx.Play("boom", .4f, 1.25f, c); } else if (n == "shield") Fx.Shock(c, 1.2f, Fire, .4f); else if (n == "call") Fx.Flash(Muzzle, .22f, Edge); else if (n == "arrive") Fx.Burst(root.position + Vector3.up * .3f, 18, Fire, 3, -2, .8f); else if (n == "leave") Fx.Flash(World(flame), .30f, Fire); else if (n == "fall") Fx.Dust(World(new Vector3(.1f, 0, 0)), 6, 2);
        }
        readonly Vector3[] trail = new Vector3[20]; readonly float[] trailA = new float[20]; int trailN;
        void Shine(Vector3 at, float dt)
        {
            float gone = mode == 6 ? Mathf.Clamp01((t - 1.0f) / 1.0f) : 0, on = 1 - gone, gl = now[pGlow]; var ring = at + Vector3.up * .05f;
            // the flame over the palm: it follows the hand a little late, and is tossed up when she plays
            float up = .105f; if (act != null && act.name == "play" && actT > .46f && actT < 1.24f) { float u = (actT - .46f) / .78f; up += .62f * 4 * u * (1 - u); } var goal = p[Hand] + q[Hand] * new Vector3(.010f, -.070f, 0) + q[Hand] * Vector3.right * .055f; if (now[pPal + 1] > .2f) goal += Vector3.up * (up - .055f); if (dt > 1e-4f) flame = begun && (flame - goal).magnitude < .9f ? Vector3.Lerp(flame, goal, 1 - Mathf.Exp(-34 * dt)) : goal; Flame(World(flame), gl * (.94f + .06f * Mathf.Sin(clock * 9)), clock, on);
            // her eyes glow
            for (int i = -1; i < 2; i += 2) Fx.Dot(World(p[Head] + q[Head] * new Vector3(.0440f * i, .0790f, .082f)), .040f, Fire, .26f * on);
            // the ember in the cage, and three sparks that rise from it
            string n = act != null ? act.name : ""; float hot = n == "wave" ? S(.1f, .45f, actT) * (1 - S(.7f, 1, actT)) : n == "burst" ? S(.1f, .4f, actT) * (1 - S(.6f, 1, actT)) : n == "shield" ? S(0, .3f, actT) * (1 - S(2.7f, 3, actT)) : n == "triple" ? S(.32f, .52f, actT) * (1 - S(.56f, .75f, actT)) : 0; var cage = CageAt; Fx.Dot(cage, .11f + .10f * hot, Edge, (.22f + .25f * hot) * on); Fx.Dot(cage, .050f + .04f * hot, Fire, .55f * on); if (hot > .05f) Flame(cage, .5f + .9f * hot, clock + 3, on); for (int i = 0; i < 2; i++) { float u = Mathf.Repeat(clock * .55f + i * .5f, 1); Fx.Dot(cage + new Vector3(Mathf.Sin(clock * 2 + i * 3) * .03f, .05f + .22f * u, Mathf.Cos(clock * 1.7f + i * 2) * .03f), .012f, Fire, (1 - u) * .9f * on); }
            // the sweep leaves fire in the air
            if (dt > 1e-4f) { for (int i = trail.Length - 1; i > 0; i--) { trail[i] = trail[i - 1]; trailA[i] = trailA[i - 1] - dt * 3.6f; } trail[0] = cage; trailA[0] = n == "wave" && actT > .34f && actT < .66f ? 1 : n == "burst" && actT > .43f && actT < .52f ? .7f : 0; trailN = Mathf.Min(trailN + 1, trail.Length); } for (int i = 0; i + 1 < trailN; i++) if (trailA[i] > 0 && trailA[i + 1] > 0) { Fx.Strip(trail[i], trail[i + 1], .115f * trailA[i], .115f * trailA[i + 1], Edge, .32f * trailA[i], .32f * trailA[i + 1], false); Fx.Strip(trail[i], trail[i + 1], .060f * trailA[i], .060f * trailA[i + 1], Fire, .75f * trailA[i], .75f * trailA[i + 1], false); }
            // the shield: two rows of small flames that go round her, one each way
            if (n == "shield") { float k = S(.12f, .40f, actT) * (1 - S(2.72f, 2.95f, actT)); if (k > 0) { for (int i = 0; i < 9; i++) { float a = clock * 2.6f + i * .698f, h = .55f + .16f * Mathf.Sin(clock * 3 + i * 2); Flame(at + new Vector3(Mathf.Sin(a) * .80f, h, Mathf.Cos(a) * .80f) * k, 1.25f * k, clock + i); a = -clock * 1.9f + i * .698f; Flame(at + new Vector3(Mathf.Sin(a) * .72f, 1.30f + .10f * Mathf.Sin(clock * 2.3f + i), Mathf.Cos(a) * .72f) * k, .85f * k, clock + i + 5); } Fx.Ring(ring, .74f * k, .86f * k, Fire, .55f * k, .1f); Fx.Ring(ring, .86f * k, 1.0f * k, Edge, .45f * k, 0); } }
            // marked: a line of sparks goes from her finger to where she points
            if (n == "call" && actT > .40f && actT < .66f) { float u = (actT - .40f) / .26f; var a = World(flame); var d = root.rotation * new Vector3(.12f, -.02f, 1); for (int i = 0; i < 5; i++) Fx.Dot(a + d * (1.5f * u - .10f * i), .035f - .005f * i, i % 2 == 0 ? Fire : Edge, 1 - u * .6f); }
            // she comes out of a ring of fire and goes back into it
            float r = n == "arrive" ? S(0, .15f, actT) * (1 - S(.95f, 1.35f, actT)) : n == "leave" || mode == 5 ? S(.30f, .52f, act != null ? actT : 1) * (1 - S(.98f, 1.10f, act != null ? actT : 1)) : 0; if (r > 0) { Fx.Ring(ring, 0, .62f * r, Fire, .20f * r, .5f * r); Fx.Ring(ring, .60f * r, .70f * r, Fire, .9f * r, .5f * r); Fx.Ring(ring, .70f * r, .84f * r, Edge, .6f * r, 0); for (int i = 0; i < 11; i++) { float a = clock * .9f + i * .571f; Flame(at + new Vector3(Mathf.Sin(a) * .62f * r, .10f, Mathf.Cos(a) * .62f * r), (1.1f + .5f * Mathf.Sin(clock * 6 + i * 2)) * r, clock + i * 2); } }
            Fx.Ring(new Vector3(at.x, at.y + .04f, at.z), 0, .36f, new Color(.12f, .06f, .16f), .45f * on * (now[pUp] < -.1f ? .3f : 1), 0, false);
        }
    }
}
