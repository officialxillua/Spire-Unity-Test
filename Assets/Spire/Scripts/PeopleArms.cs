// The weapons in the hands of the people: the painted ones of floor one, the three makes that the lords of the Spire drop, and Brogmar's club (Resources/SpireWear/arms.bytes, made by armpack.py).
// Metal takes the colour of its rank. The book of the Warlock has two covers, four leaves that turn and bend, a ribbon and a stone that floats over it.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Arms
    {
        public class Bit { public int bone; public Mesh mesh; public bool soft; } public class Set { public string paint; public readonly List<Bit> bits = new List<Bit>(); }
        static byte[] all; static readonly Dictionary<string, int> at = new Dictionary<string, int>(); static readonly Dictionary<string, Set> sets = new Dictionary<string, Set>(); static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { all = null; at.Clear(); sets.Clear(); mats.Clear(); }
        // what the metal of a rank turns into, and how far: none, Ash, Iron, Tempered, Hunter's, Steel, Runed, Warden's
        static readonly Vector4[] ranks = { new Vector4(0, 0, 0, 0), new Vector4(.52f, .47f, .43f, .80f), new Vector4(.50f, .54f, .60f, .72f), new Vector4(.86f, .60f, .36f, .66f), new Vector4(.44f, .60f, .38f, .66f), new Vector4(.80f, .88f, .98f, .60f), new Vector4(.52f, .48f, .92f, .70f), new Vector4(1, .80f, .36f, .80f) };
        static string As(string id) { return id == "cleric" ? "shield" : id == "druid" ? "healer" : id; }
        /// the model and the rank that a code of the bag (Gear.Code, place 7) stands for
        public static string Model(string cls, int code, out int rank)
        {
            string of_ = cls; Wield.Open(ref of_, ref code); int n = code == 0 ? 1 : Gear.Kind(code); rank = 0; if (n == 59) return cls == "blade" ? "club" : cls; if (n > 31 && n < 59) { string k = As(cls) + (n - 32) % 3; return Find(k) != null ? k : cls; } // WEAPON
            rank = Mathf.Clamp(n < 8 ? n : Gear.Rank(cls, code), 1, 7); return cls;
        }
        public static Set Find(string name)
        {
            Set s; if (sets.TryGetValue(name, out s)) return s; if (all == null) { var t = Resources.Load<TextAsset>("SpireWear/arms"); all = t ? t.bytes : new byte[4]; int q = 4; for (int n = BitConverter.ToInt32(all, 0); n > 0; n--) { int l = all[q++]; at[System.Text.Encoding.ASCII.GetString(all, q, l)] = BitConverter.ToInt32(all, q + l); q += l + 8; } }
            int o; if (!at.TryGetValue(name, out o)) { sets[name] = null; return null; } var d = all; s = new Set(); int c = d[o++]; s.paint = System.Text.Encoding.ASCII.GetString(d, o, c); o += c; int parts = d[o++]; bool soft = d[o++] == 1;
            for (int p = 0; p < parts; p++)
            {
                int bone = BitConverter.ToInt32(d, o), n = BitConverter.ToInt32(d, o + 4), ni = BitConverter.ToInt32(d, o + 8); o += 12; var P = new Vector3[n]; var N = new Vector3[n]; var U = new List<Vector4>(n); var I = new int[ni]; int on = o + n * 6, ou = on + n * 3, om = ou + n * 4, oj = om + n;
                for (int i = 0; i < n; i++) { P[i] = new Vector3(BitConverter.ToInt16(d, o + i * 6), BitConverter.ToInt16(d, o + i * 6 + 2), BitConverter.ToInt16(d, o + i * 6 + 4)) / 8000f; N[i] = new Vector3((sbyte)d[on + i * 3], (sbyte)d[on + i * 3 + 1], (sbyte)d[on + i * 3 + 2]).normalized; U.Add(new Vector4(BitConverter.ToUInt16(d, ou + i * 4) / 65535f, 1 - BitConverter.ToUInt16(d, ou + i * 4 + 2) / 65535f, d[om + i], 0)); }
                BoneWeight[] W = null; if (soft) { W = new BoneWeight[n]; for (int i = 0; i < n; i++) { int j = oj + i * 4, w = j + n * 4; float sum = Mathf.Max(1, d[w] + d[w + 1] + d[w + 2] + d[w + 3]); W[i] = new BoneWeight { boneIndex0 = d[j], boneIndex1 = d[j + 1], boneIndex2 = d[j + 2], boneIndex3 = d[j + 3], weight0 = d[w] / sum, weight1 = d[w + 1] / sum, weight2 = d[w + 2] / sum, weight3 = d[w + 3] / sum }; W[i] = Tome.Bends(P[i], W[i]); } oj += n * 8; }
                for (int i = 0; i < ni; i++) I[i] = BitConverter.ToUInt16(d, oj + i * 2); o = oj + ni * 2;
                var m = new Mesh { name = name + " " + bone }; m.vertices = P; m.normals = N; m.SetUVs(0, U); m.triangles = I; if (soft) { m.boneWeights = W; var B = new Matrix4x4[Tome.Joints]; for (int i = 0; i < Tome.Joints; i++) B[i] = Matrix4x4.identity; m.bindposes = B; } m.RecalculateBounds(); s.bits.Add(new Bit { bone = bone, mesh = m, soft = soft });
            }
            sets[name] = s; return s;
        }
        public static Material Look(string paint, int rank)
        {
            string k = paint + rank; Material m; if (mats.TryGetValue(k, out m) && m) return m; m = new Material(Mats.Get("SpireWear")) { name = k }; m.SetTexture("_MainTex", Resources.Load<Texture2D>("SpireWear/" + paint)); m.SetVector("_Rank", ranks[rank]); m.SetVector("_Tint", new Vector4(1, 1, 1, 0)); m.SetFloat("_Line", .0022f); mats[k] = m; return m;
        }
        /// the open book: it lies on the left hand, whatever the old pose says, and its leaves turn while a spell is cast
        public class Tome
        {
            readonly Transform me; readonly Transform[] j = new Transform[Joints]; public readonly SkinnedMeshRenderer skin; float leaf, gust, stone, was, T;
            public Tome(Bit b, Transform root, Material m)
            {
                var g = new GameObject("Book"); me = g.transform; me.SetParent(root, false); for (int i = 0; i < Joints; i++) { j[i] = new GameObject("leaf" + i).transform; j[i].SetParent(me, false); } skin = g.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = b.mesh; skin.bones = j; skin.rootBone = me; skin.quality = SkinQuality.Bone4; skin.localBounds = new Bounds(new Vector3(0, .05f, 0), new Vector3(1.2f, 1.2f, 1.2f)); skin.sharedMaterial = m;
            }
            void Put(int i, float a, float hx, float hy, float tx, float ty, float k = 1, float z = 0) { float c = Mathf.Cos(a), s = Mathf.Sin(a); j[i].localRotation = Quaternion.AngleAxis(-a * Mathf.Rad2Deg, Vector3.forward); j[i].localScale = new Vector3(k, k, k); j[i].localPosition = new Vector3(tx - (c * hx + s * hy) * k, ty - (-s * hx + c * hy) * k, z); }
            // the hand, the way of its fingers, and the way up its side (from the little finger to the first one), all in the space of the figure
            public void Tick(Vector3 hand, Vector3 middle, Vector3 first, Vector3 little, float open, bool casts, float dt)
            {
                // measured on the resting body, laid over the turned one
                Grip(hand, middle, first, little); T += dt; float o = Mathf.Clamp(open, 0, 1.12f), v = dt > 0 ? Mathf.Abs(o - was) / dt : 0; was = o;
                gust += ((casts ? .9f : o > .3f ? .35f : 0) + v * .25f - gust) * (1 - Mathf.Exp(-7 * dt)); leaf += gust * dt; stone += (Mathf.Clamp01((o - .55f) * 2.5f) - stone) * (1 - Mathf.Exp(-12 * dt)); float ph = .035f + o * 1.02f, e = ph - Mathf.PI / 2; const float D = .028f; Put(0, 0, 0, 0, 0, 0); Put(1, -e, -D, 0, -D, 0); Put(2, e, D, 0, D, 0);
                for (int i = 0; i < 4; i++) { float a = leaf * .55f + i * .23f, x = a % 1, g = Mathf.Clamp01(x * 2.6f - i % 2 * .3f), t = g * g * (3 - 2 * g), flip = (int)a % 2 == 1 ? 1 - t : t, lim = (ph - .10f - .05f * (i % 2)) * Mathf.Min(1, o * 1.3f + .02f); Put(3 + i, lim * (1 - 2 * flip) - Mathf.PI / 2, 0, .012f, 0, .012f); }
                for (int i = 0; i < 4; i++) { Same(8 + i, 3 + i); Same(13 + i, 3 + i); Same(17 + i, 3 + i); } Same(12, 0); float k = Mathf.Max(.001f, stone); Put(7, T * 1.8f, 0, .17f, 0, .10f + .09f * k, k, Mathf.Sin(T * 2.7f) * .012f + .02f * k);
            }
            // ---- the book that stays open while it is drawn (PeopleBook.cs) ----
            /// 0 the spine, 1 and 2 the covers, 3 to 6 the leaves at the fold, 7 the stone, 8 to 11 the middle of the leaves, 12 the ribbon, 13 to 16 their upper outer corners, 17 to 20 the lower ones
            public const int Joints = 21; static readonly float[] Rows = { .002f, .022f, .041f, .060f, .080f, .100f, .119f, .139f, .158f }; static float Eased(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
            // the paper is a net of nine rows with nothing between its upper and its lower edge: the writing on it has to bend as the net does
            public static BoneWeight Bends(Vector3 p, BoneWeight w) { int b = w.boneIndex0; if (b == 0 && p.z < -.1445f) w.boneIndex0 = 12; if (b >= 3 && b <= 6) { int k = 0; while (k < 7 && p.x > Rows[k + 1]) k++; float x = Mathf.Clamp01((p.x - Rows[k]) / (Rows[k + 1] - Rows[k])), m = Mathf.Lerp(Eased(.015f, .070f, Rows[k]), Eased(.015f, .070f, Rows[k + 1]), x), o = Mathf.Lerp(Eased(.070f, .140f, Rows[k]), Eased(.070f, .140f, Rows[k + 1]), x), hi = Mathf.Clamp01(.5f + p.z / .256f); w = new BoneWeight { boneIndex0 = b, weight0 = 1 - m, boneIndex1 = b + 5, weight1 = m - o, boneIndex2 = b + 10, weight2 = o * hi, boneIndex3 = b + 14, weight3 = o * (1 - hi) }; } return w; }
            void Same(int i, int of) { j[i].localPosition = j[of].localPosition; j[i].localRotation = j[of].localRotation; j[i].localScale = j[of].localScale; }
            /// how far each cover leans away from the middle: shut nearly 0, open nearly flat
            public static float Spread(float open) { return .035f + Mathf.Clamp(open, 0, 1.08f) * 1.28f; }
            // the leaves: those on the right and on the left, the uppermost last. One that turns belongs to the left at once. When the right runs empty the lowest of the left, which nobody sees, goes under the one that lifts
            readonly List<int> right = new List<int> { 0, 1, 2, 3 }, left = new List<int>(); readonly float[] turn = { 1, 1, 1, 1 }, sunk = new float[4], took = { .4f, .4f, .4f, .4f }, lay = new float[4]; int due; float pace = .4f, wait;
            /// a leaf is on its way: the thumb that lies in the fold makes room
            public bool Turns { get { if (due > 0) return true; foreach (int i in left) if (turn[i] < 1 || sunk[i] < .9f) return true; foreach (int i in right) if (mode[i] == 2 && part[i * 4] > .04f) return true; return false; } }
            /// how long one leaf takes just now: the thumb is off the paper within the first quarter of it
            public float Each { get { return pace; } }
            /// so many leaves turn by themselves, each in so many seconds: the wind of a spell
            public void Turn(int n, float each) { due = Mathf.Min(4, Mathf.Max(due, n)); pace = each; }
            // ---- a page turned by hand (PeoplePages.cs). A leaf at a finger is bent as the finger wants it, one that was let go falls and flutters
            // of each leaf: 0 it lies or turns by itself, 1 at the finger, 2 falling. How far each part is over (0 right, 1 left): at the fold, in the middle, the upper corner, the lower one; and how fast it goes
            readonly int[] mode = new int[4]; readonly float[] part = new float[16], pace_ = new float[16], falls = new float[4]; readonly bool[] hand_ = new bool[4]; readonly List<int> held = new List<int>(); int touched = -1;
            /// something is at the finger; the leaf that is on its way was turned by hand
            public bool Holds { get { return held.Count > 0; } } public bool ByHand { get { foreach (int i in left) if (hand_[i] && sunk[i] < .9f) return true; return false; } }
            /// takes so many leaves from the right page, as many as there are. The lowest of the left page, which nobody sees, first go back under the right one
            public int Take(int n)
            {
                if (due > 0 || Holds) return 0; for (int i = 0; i < 4; i++) if (mode[i] != 0) return 0; while (right.Count <= n && left.Count > 0 && turn[left[0]] >= 1 && sunk[left[0]] >= 1) { int l = left[0]; left.RemoveAt(0); lay[l] = lay[right[0]] - 1; right.Insert(0, l); }
                n = Mathf.Min(n, right.Count - 1); for (int k = 0; k < n; k++) { int i = right[right.Count - 1]; right.RemoveAt(right.Count - 1); left.Add(i); held.Add(i); turn[i] = 0; sunk[i] = 0; mode[i] = 1; hand_[i] = true; touched = i; for (int q = i * 4; q < i * 4 + 4; q++) part[q] = pace_[q] = 0; } return n;
            }
            /// the finger has brought the edge so far (0 to 1). It is under the lowest leaf that it holds; those above it run ahead like a fan
            public void Carry(float u, float lead, float lag, float dt)
            {
                for (int k = 0; k < held.Count; k++) { float v = Mathf.Clamp01(u + .085f * (held.Count - 1 - k) * Mathf.Sin(Mathf.PI * Mathf.Min(1, u * 1.15f))), s = Mathf.Sin(Mathf.PI * v), a = Mathf.Clamp01(v - lead * s); int i = held[k] * 4; Bring(i, a, dt); Bring(i + 1, a + (v - a) * .42f, dt); Bring(i + 2, v, dt); Bring(i + 3, Mathf.Clamp01(v - lag * s), dt); }
            }
            void Bring(int q, float x, float dt) { if (dt > 0) pace_[q] = (x - part[q]) / dt; part[q] = x; }
            /// lets go. over: on to the left page, else to the side that is nearer
            public void Free(bool over)
            {
                for (int k = held.Count - 1; k >= 0; k--) { int i = held[k]; mode[i] = 2; falls[i] = 0; if (over || part[i * 4] + part[i * 4 + 2] > 1) continue; left.Remove(i); right.Add(i); lay[i] = right.Count - 1; hand_[i] = false; } held.Clear();
            }
            // paper falls slowly, the part at the fold first; the page under it stops it, and the corners bounce a little
            bool Fall(int i, float goal, float dt)
            {
                falls[i] += dt; int n = Mathf.Max(1, Mathf.CeilToInt(dt / .006f)); float e = dt / n; bool still = true; for (int c = 0; c < n; c++) for (int k = 0; k < 4; k++) { int q = i * 4 + k; float w = k == 0 ? 17 : k == 1 ? 16 : k == 2 ? 14.5f : 12.5f; pace_[q] += ((goal - part[q]) * w * w - 1.05f * w * pace_[q]) * e; part[q] += pace_[q] * e; if (part[q] < 0 || part[q] > 1) { part[q] = Mathf.Clamp01(part[q]); if ((part[q] > .5f) == (pace_[q] > 0)) pace_[q] *= -.30f; } if (k > 0) part[q] = Mathf.Clamp(part[q], part[i * 4] - .36f, part[i * 4] + .36f); }
                for (int q = i * 4; q < i * 4 + 4; q++) if (Mathf.Abs(part[q] - goal) > .008f || Mathf.Abs(pace_[q]) > .30f) still = false; if (still || falls[i] > .8f) { mode[i] = 0; return true; } return false;
            }
            /// where the outer edge of the leaf is that the finger holds, held last or will take next, so far up the page: in the space of the book. out: so far beyond the edge, under: so far below the leaf
            public Vector3 Edge(float z, float out_ = 0, float under = 0) { int i = touched >= 0 && left.Contains(touched) && (mode[touched] != 0 || sunk[touched] < 1) ? touched : right[right.Count - 1]; float hi = Mathf.Clamp01(.5f + z / .256f); var p = new Vector3(.158f + out_, .0316f + .0014f * i - under, z); return (j[13 + i].localPosition + j[13 + i].localRotation * p) * hi + (j[17 + i].localPosition + j[17 + i].localRotation * p) * (1 - hi); }

            public void Read(float open, Vector3 gem, float size, float dt)
            {
                wait -= dt; if (due > 0 && wait <= 0 && open > .5f) { bool room = right.Count > 1 || left.Count > 0 && turn[left[0]] >= 1; if (room && right.Count > 0 && mode[right[right.Count - 1]] == 0) { int i = right[right.Count - 1]; right.RemoveAt(right.Count - 1); if (right.Count == 0) { right.Add(left[0]); lay[left[0]] = 0; left.RemoveAt(0); } left.Add(i); turn[i] = 0; sunk[i] = 0; took[i] = pace; hand_[i] = false; due--; wait = pace * .42f; } }
                float ph = Spread(open), e = ph - Mathf.PI / 2, o = Mathf.Clamp01(open); const float D = .028f; T += dt; was = open; Put(0, 0, 0, 0, 0, 0); Put(1, -e, -D, 0, -D, 0); Put(2, e, D, 0, D, 0);
                for (int s = 0; s < 2; s++) { var l = s == 0 ? right : left; for (int r = 0; r < l.Count; r++) { int i = l[r]; bool own = mode[i] != 0; if (mode[i] == 2 && dt > 0 && Fall(i, s, dt) && s == 1) turn[i] = 1; if (s == 1 && turn[i] < 1 && !own) turn[i] = Mathf.Min(1, turn[i] + dt / took[i]); float t = s == 0 ? 0 : turn[i]; t = t * t * (3 - 2 * t); lay[i] = Mathf.Lerp(lay[i], r, dt > 0 ? 1 - Mathf.Exp(-20 * dt) : 1); if (s == 1 && turn[i] >= 1) sunk[i] = Mathf.Min(1, sunk[i] + dt / (hand_[i] ? .22f : .14f)); /* a leaf that has turned settles into the left page, so that the fold stays free for the thumb */ float up = .012f * lay[i] + .006f, a0 = -e + up, a1 = Mathf.PI + e - up, y = .012f - .0014f * i + .002f * lay[i], down = s == 1 ? .026f * sunk[i] * o : 0;
                    if (own) { int q = i * 4; Leaf(3 + i, a0 + (a1 - a0) * part[q], y + .047f * part[q] * o - down, a0 + (a1 - a0) * part[q + 1], a0 + (a1 - a0) * part[q + 2], a0 + (a1 - a0) * part[q + 3]); } else { float a = Mathf.Lerp(a0, a1, t), b = -1.15f * Mathf.Sin(Mathf.PI * t) * o; Leaf(3 + i, a, y + .047f * t * o - down, Mathf.Max(a0, a + b * .5f), Mathf.Max(a0, a + b), Mathf.Max(a0, a + b)); } } }
            // the ribbon hangs down over the lower edge, beside the wrist
                { var q = Quaternion.AngleAxis(-62, Vector3.up); var at0 = new Vector3(0, 0, -.142f); j[12].localRotation = q; j[12].localScale = Vector3.one; j[12].localPosition = at0 - q * at0 + new Vector3(.012f, 0, 0); }
                float k = Mathf.Max(.001f, size); j[7].localRotation = Quaternion.AngleAxis(T * 100, Vector3.forward); j[7].localScale = new Vector3(k, k, k); j[7].localPosition = gem - j[7].localRotation * new Vector3(0, .17f, 0) * k;
            }
            // a leaf by the angles over the right side: at the fold, in the middle, at the upper and at the lower outer corner
            void Leaf(int i, float a, float y, float m, float hi, float lo) { Vector3 h1 = new Vector3(.043f, .040f, 0), h2 = new Vector3(.105f, .038f, 0); var q = Quaternion.AngleAxis(a * Mathf.Rad2Deg, Vector3.forward); var p = new Vector3(0, y, 0) - q * new Vector3(0, .012f, 0); Bent(i, q, p); var q2 = Quaternion.AngleAxis(m * Mathf.Rad2Deg, Vector3.forward); p = p + q * h1 - q2 * h1; Bent(i + 5, q2, p); var c = p + q2 * h2; q = Quaternion.AngleAxis(hi * Mathf.Rad2Deg, Vector3.forward); Bent(i + 10, q, c - q * h2); q = Quaternion.AngleAxis(lo * Mathf.Rad2Deg, Vector3.forward); Bent(i + 14, q, c - q * h2); }
            void Bent(int i, Quaternion q, Vector3 p) { j[i].localRotation = q; j[i].localScale = Vector3.one; j[i].localPosition = p; }
            Vector3 at; Quaternion way; public void Grip(Vector3 hand, Vector3 middle, Vector3 first, Vector3 little) { var f = (middle - hand).normalized; var u = first - little; u = (u - f * Vector3.Dot(u, f)).normalized; var q = Vector3.Cross(u, f); if (q.y > 0) q = -q; at = (middle - hand) * .80f + q * .043f + u * .02f; way = Quaternion.LookRotation(u, q); } public void Held(Vector3 hand, Quaternion turn, out Vector3 p, out Quaternion q) { p = hand + turn * at; q = turn * way; } public void Put(Vector3 p, Quaternion q, float size) { me.localPosition = p * size; me.localRotation = q; me.localScale = new Vector3(size, size, size); } public void Lay(Vector3 hand, Quaternion turn, float size) { me.localPosition = (hand + turn * at) * size; me.localRotation = turn * way; me.localScale = new Vector3(size, size, size); }
        }
    }
}
