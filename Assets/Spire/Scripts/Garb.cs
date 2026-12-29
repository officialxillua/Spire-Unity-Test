// Clothes for the people of the city: cut from the shape of the body that wears them, so they fit everybody. A shirt or a blouse, a waistcoat, trousers or a skirt, boots, a belt, an apron.
// The cutting is done beside the game; the person appears when it is dressed.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace SpireTest
{
    public class Garb
    {
        public class Plan { public Color32 shirt, trim, legs, boots, belt, vest, apron; public bool hasVest, hasApron, skirt, rolled; public float hem = .24f; }
        // what the body is made of, read before the work begins
        Vector3[] V, N, J; BoneWeight[] W; int[] I, up; Plan plan; Task work; public bool Done { get { return work.IsCompleted; } } public Exception Fault { get { return work.Exception; } }
        readonly List<Vector3> P = new List<Vector3>(), Q = new List<Vector3>(), R = new List<Vector3>(); readonly List<Vector4> U = new List<Vector4>(), T = new List<Vector4>(); readonly List<Color32> C = new List<Color32>(); readonly List<BoneWeight> B = new List<BoneWeight>(); readonly List<int> X = new List<int>(); Matrix4x4[] bind; int[] part; Vector3[] S;
        public Garb(Mesh body, int[] up, Vector3[] joints, Plan p) { V = body.vertices; N = body.normals; W = body.boneWeights; I = body.triangles; bind = body.bindposes; J = joints; this.up = up; plan = p; work = Task.Run(() => Cut()); }
        public Mesh Made() { var m = new Mesh { name = "clothes", indexFormat = P.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; m.SetVertices(P); m.SetNormals(Q); m.SetTangents(T); m.SetColors(C); m.SetUVs(0, U); m.SetUVs(1, R); m.SetUVs(2, Q); m.boneWeights = B.ToArray(); m.SetTriangles(X, 0); m.bindposes = bind; m.RecalculateBounds(); return m; }
        static float Ease(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

        public static float Took, Size; public List<int> Left;
        void Cut()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); int n = V.Length; Size = n; part = new int[n]; S = new Vector3[n]; var of = new int[J.Length]; for (int i = 0; i < J.Length; i++) { int k = i; while (k > 12) k = up[k]; of[i] = k <= 1 ? 0 : k == 2 ? 1 : k <= 6 ? 2 : 3; } var sum = new Dictionary<long, Vector3>(n); Func<Vector3, long> key = v => ((long)Mathf.RoundToInt(v.x * 2000) + 40000) * 6700417L * 1000003L + ((long)Mathf.RoundToInt(v.y * 2000) + 40000) * 6700417L + Mathf.RoundToInt(v.z * 2000);
            for (int i = 0; i < n; i++) { part[i] = of[W[i].boneIndex0]; var k = key(V[i]); Vector3 s; sum.TryGetValue(k, out s); sum[k] = s + N[i]; } for (int i = 0; i < n; i++) S[i] = sum[key(V[i])].normalized;
            float h0 = J[0].y, neck = J[2].y - .055f, elbow = J[4].y, wrist = elbow - .235f, sleeve = plan.rolled ? elbow + .015f : wrist, knee = J[8].y, waist = h0 + .085f, boot = plan.skirt ? knee - .17f : knee - .11f; const float no = -1;
            Func<int, float> shirt = i => { var p = V[i]; if (part[i] == 1) return no; if (part[i] == 2) return p.y - sleeve; if (part[i] == 3) return p.y - (h0 - .02f); float cut = p.z > 0 ? .055f * Mathf.Clamp01(1 - Mathf.Abs(p.x) / .055f) : 0; return Mathf.Min(p.y - (h0 - .02f), neck - cut - p.y); };
            Func<int, float> legs = i => { var p = V[i]; return part[i] == 1 || part[i] == 2 ? no : Mathf.Min(h0 + .09f - p.y, p.y - (boot - .03f)); }; Func<int, float> shoes = i => part[i] == 3 ? boot - V[i].y : no; Func<int, float> belt = i => part[i] == 0 || part[i] == 3 ? .024f - Mathf.Abs(V[i].y - waist) : no;
            Func<int, float> all = i => 9; var cloth = new Vector4(0, 0, 0, 0); var hide = new Vector4(4, 0, 0, 0);
            if (!plan.skirt) Piece(legs, 0, 99, .011f, .010f, plan.legs, cloth); Piece(shoes, 0, 99, .012f, 0, plan.boots, hide); Piece(shoes, 0, .035f, .019f, 0, plan.belt, hide);
            Piece(shirt, 0, 99, .010f, .009f, plan.shirt, cloth); Piece(shirt, 0, .020f, .021f, .002f, plan.trim, cloth);
            if (plan.hasVest) { Func<int, float> vest = i => { var p = V[i]; if (part[i] != 0) return no; float gap = p.z > 0 ? Mathf.Abs(p.x) - (.030f + .10f * Mathf.Max(0, p.y - (h0 + .30f))) : 1; float hole = J[3].x == 0 ? 1 : Mathf.Abs(J[3].x) * .93f - Mathf.Abs(p.x); if (p.y < J[3].y - .13f) hole = 1; return Mathf.Min(Mathf.Min(p.y - (h0 + .0f), neck - .02f - p.y), Mathf.Min(gap, hole)); }; Piece(vest, 0, 99, .020f, .006f, plan.vest, hide); Piece(vest, 0, .014f, .025f, .006f, plan.trim, hide); }
            Skirt(h0, waist, plan.skirt ? h0 - knee - .02f : plan.hem, false); if (plan.hasApron) { Func<int, float> bib = i => { var p = V[i]; return part[i] != 0 || p.z < 0 ? no : Mathf.Min(Mathf.Min(p.y - (h0 + .05f), h0 + .36f - p.y), .115f - Mathf.Abs(p.x)); }; Piece(bib, 0, 99, .027f, .004f, plan.apron, cloth); Skirt(h0, waist, plan.skirt ? h0 - knee - .10f : .40f, true); }
            Piece(belt, 0, 99, .030f, .004f, plan.belt, hide);
            // the skin that nobody sees any more is not drawn
            var hid = new bool[n]; for (int i = 0; i < n; i++) hid[i] = shirt(i) > .03f || shoes(i) > .02f || !plan.skirt && legs(i) > .03f; var keep = new List<int>(I.Length / 2); for (int t = 0; t < I.Length; t += 3) if (!(hid[I[t]] && hid[I[t + 1]] && hid[I[t + 2]])) { keep.Add(I[t]); keep.Add(I[t + 1]); keep.Add(I[t + 2]); } Left = keep;
            Took = clock.ElapsedMilliseconds; V = N = S = null; W = null; I = null; part = null;
        }
        // a piece of the skin where the field lies between two values, lifted off the body
        readonly List<float[]> poly = new List<float[]>(); 
        void Piece(Func<int, float> F, float lo, float hi, float lift, float loose, Color32 col, Vector4 kind)
        {
            int n = V.Length; var f = new float[n]; for (int i = 0; i < n; i++) f[i] = F(i); var made = new Dictionary<long, int>(); var A = new List<int>(); var Bq = new List<int>();
            // a corner of the cut: between two corners of the body, or one of them
            Func<int, int, float, int> corner = (a, b, at) =>
            {
                if (a > b) { int s = a; a = b; b = s; } float t = a == b ? 0 : Mathf.Clamp01((at - f[a]) / (f[b] - f[a])); long k = ((long)a * n + b) * 2 + (at > lo + 1e-6f ? 1 : 0); int id; if (made.TryGetValue(k, out id)) return id; var nn = (S[a] * (1 - t) + S[b] * t).normalized; var p = V[a] * (1 - t) + V[b] * t; int wv = t < .5f ? a : b; float more = loose * (part[wv] == 0 ? 1 - Ease(J[1].y + .16f, J[1].y + .36f, p.y) * .7f : 1);
                made[k] = id = P.Count; P.Add(p + nn * (lift + more)); Q.Add(nn); T.Add(new Vector4(nn.x, nn.y, nn.z, 1)); R.Add(p); U.Add(kind); var c = col; c.a = 0; C.Add(c); B.Add(W[wv]); return id;
            };
            for (int t = 0; t < I.Length; t += 3)
            {
                float a = f[I[t]], b = f[I[t + 1]], c = f[I[t + 2]]; if (a <= lo && b <= lo && c <= lo || a >= hi && b >= hi && c >= hi) continue; if (a <= -.99f || b <= -.99f || c <= -.99f) { if (hi < 90 || Mathf.Max(a, Mathf.Max(b, c)) < .03f) continue; }
                A.Clear(); for (int k = 0; k < 3; k++) { int i = I[t + k], j = I[t + (k + 1) % 3]; float x = f[i], y = f[j]; bool ii = x > lo && x < hi, jj = y > lo && y < hi; if (ii) A.Add(corner(i, i, lo)); if (x <= lo && y > lo || x > lo && y <= lo || x < hi && y >= hi || x >= hi && y < hi) { bool first = x <= lo; if ((x <= lo) != (y <= lo) && (x >= hi) != (y >= hi)) { A.Add(corner(i, j, first ? lo : hi)); A.Add(corner(i, j, first ? hi : lo)); } else A.Add(corner(i, j, (x <= lo) != (y <= lo) ? lo : hi)); } }
                for (int k = 2; k < A.Count; k++) { X.Add(A[0]); X.Add(A[k - 1]); X.Add(A[k]); }
            }
        }
        // the part that hangs from the belt: a ring round the hips that opens downwards and goes with the legs. The apron is the front of it, one finger further out
        void Skirt(float h0, float waist, float len, bool front)
        {
            const int M = 36; int rows = Mathf.Max(4, Mathf.CeilToInt(len / .06f)); var r0 = new float[M]; float mz = J[0].z; var ring = new int[(rows + 1) * M]; int thighL = J[7].x < 0 ? 7 : 9, thighR = J[7].x < 0 ? 9 : 7;
            // how far the body reaches at a height, all round
            Func<float, float[]> reach = y => { var o = new float[M]; for (int i = 0; i < V.Length; i++) { if (part[i] == 1 || part[i] == 2 || Mathf.Abs(V[i].y - y) > .05f) continue; float x = V[i].x, z = V[i].z - mz, a = Mathf.Atan2(x, z) / (Mathf.PI * 2) * M; int k = ((int)Mathf.Round(a) % M + M) % M; float r = Mathf.Sqrt(x * x + z * z); if (r > o[k]) o[k] = r; } for (int q = 0; q < 3; q++) { var s = (float[])o.Clone(); for (int k = 0; k < M; k++) o[k] = Mathf.Max(s[k], (s[(k + 1) % M] + s[(k + M - 1) % M]) * .5f); } return o; };
            int at = P.Count; float top = waist + (front ? .01f : -.005f); for (int i = 0; i <= rows; i++)
            {
                float k = i / (float)rows, y = top - (len + top - h0) * k; var o = reach(Mathf.Min(y, h0 + .06f)); for (int j = 0; j < M; j++)
                {
                    float g = j / (float)M * Mathf.PI * 2, r = o[j] + .016f + (front ? .012f : 0) + (plan.skirt ? .10f : .035f) * k * k + .010f * k * Mathf.Sin(g * 9 + 1); r0[j] = Mathf.Max(r, r0[j] - (front ? .01f : .004f)); var d = new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)); var p = new Vector3(d.x * r0[j], y, mz + d.z * r0[j]); var nn = (d + Vector3.up * (plan.skirt ? .25f : .1f) * k).normalized;
                    P.Add(p); Q.Add(nn); T.Add(new Vector4(nn.x, nn.y, nn.z, 1)); R.Add(p); U.Add(Vector4.zero); bool hem = i >= rows - 0 || front && false; Color32 c = front ? plan.apron : hem ? plan.trim : plan.skirt ? plan.legs : plan.shirt; c.a = 0; C.Add(c);
                    float leg = Mathf.Clamp01((h0 + .02f - y) / .22f); leg = leg * leg * (3 - 2 * leg) * .88f; float side = Mathf.Clamp01(p.x / .16f + .5f); B.Add(new BoneWeight { boneIndex0 = 0, weight0 = 1 - leg, boneIndex1 = thighL, weight1 = leg * (1 - side), boneIndex2 = thighR, weight2 = leg * side });
                }
            }
            for (int s = 0; s < 2; s++)
            {
                int o = at; if (s == 1) { o = P.Count; int m = (rows + 1) * M; for (int i = 0; i < m; i++) { P.Add(P[at + i] - Q[at + i] * .006f); var q = -Q[at + i]; Q.Add(q); T.Add(new Vector4(q.x, q.y, q.z, 1)); R.Add(R[at + i]); U.Add(U[at + i]); var c = C[at + i]; C.Add(new Color32((byte)(c.r * .6f), (byte)(c.g * .55f), (byte)(c.b * .65f), 0)); B.Add(B[at + i]); } }
                for (int i = 0; i < rows; i++) for (int j = 0; j < M; j++) { if (front) { int q = j < M / 2 ? j : j - M; if (q < -6 || q > 5) continue; } int a = o + i * M + j, b = o + i * M + (j + 1) % M, c = a + M, d = b + M; if (s == 0) { X.Add(a); X.Add(c); X.Add(b); X.Add(b); X.Add(c); X.Add(d); } else { X.Add(a); X.Add(b); X.Add(c); X.Add(b); X.Add(d); X.Add(c); } }
            }
        }
        // ---- wardrobes ----
        static Color32 H(string s) { Color c; ColorUtility.TryParseHtmlString(s, out c); return c; }
        static readonly string[] shirts = { "#efe3cb", "#d9c7a0", "#a9c1cf", "#c98f77", "#94ab83", "#b9a6cf", "#e2bd6b", "#8fb7b2" }, darks = { "#4c4a63", "#5b4636", "#3f5a5e", "#6b3d45", "#46573d", "#584a72", "#7a5a34", "#2f3f5c" }, trims = { "#e0ab3a", "#f3ead2", "#b5473c", "#35717c", "#6b4630" };
        public static Plan Pick(System.Random R, bool fem, string trade)
        {
            Func<string[], Color32> g = a => H(a[R.Next(a.Length)]); var p = new Plan { shirt = g(shirts), trim = g(trims), legs = g(darks), boots = H("#4f382b"), belt = H("#6e4a2e"), vest = g(darks), skirt = fem && R.NextDouble() < .65, rolled = R.NextDouble() < .45, hasVest = R.NextDouble() < .55, hem = .16f + (float)R.NextDouble() * .12f }; if (trade == null) return p; p.hasVest = false; p.hasApron = true; p.rolled = true; p.apron = H("#e8dcc0");
            switch (trade) { case "smith": case "farrier": case "weapon": case "armour": p.apron = H("#5e402c"); p.shirt = H("#c7b28d"); break; case "bank": case "auction": case "books": case "maps": case "guild": case "jewels": p.hasApron = false; p.hasVest = true; p.rolled = false; p.vest = H(trade == "bank" ? "#2f3f5c" : trade == "jewels" ? "#584a72" : "#6b3d45"); p.trim = H("#e0ab3a"); break; case "tavern": case "tavern2": case "tavern3": p.apron = H("#8a3f38"); break; case "potions": case "alchemist": case "enchant": p.apron = H("#46573d"); p.shirt = H("#b9a6cf"); break; case "tanner": case "saddler": case "mounts": case "trainer": p.apron = H("#7a5334"); break; } return p;
        }
    }
}
