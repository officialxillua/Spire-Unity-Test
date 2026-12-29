// The weapons in the hands of the people: the painted ones of floor one, the three makes that the lords of the Spire drop, and Brogmar's club (Resources/SpireWear/arms.bytes, made by armpack.py).
// Metal takes the colour of its rank. The book of the Warlock has two covers, four leaves that turn and a stone that floats over it.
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
            int n = code == 0 ? 1 : Gear.Kind(code); rank = 0; if (n == 59) return cls == "blade" ? "club" : cls; if (n > 31 && n < 59) { string k = As(cls) + (n - 32) % 3; return Find(k) != null ? k : cls; }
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
                BoneWeight[] W = null; if (soft) { W = new BoneWeight[n]; for (int i = 0; i < n; i++) { int j = oj + i * 4, w = j + n * 4; float sum = Mathf.Max(1, d[w] + d[w + 1] + d[w + 2] + d[w + 3]); W[i] = new BoneWeight { boneIndex0 = d[j], boneIndex1 = d[j + 1], boneIndex2 = d[j + 2], boneIndex3 = d[j + 3], weight0 = d[w] / sum, weight1 = d[w + 1] / sum, weight2 = d[w + 2] / sum, weight3 = d[w + 3] / sum }; } oj += n * 8; }
                for (int i = 0; i < ni; i++) I[i] = BitConverter.ToUInt16(d, oj + i * 2); o = oj + ni * 2;
                var m = new Mesh { name = name + " " + bone }; m.vertices = P; m.normals = N; m.SetUVs(0, U); m.triangles = I; if (soft) { m.boneWeights = W; var B = new Matrix4x4[8]; for (int i = 0; i < 8; i++) B[i] = Matrix4x4.identity; m.bindposes = B; } m.RecalculateBounds(); s.bits.Add(new Bit { bone = bone, mesh = m, soft = soft });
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
            readonly Transform me; readonly Transform[] j = new Transform[8]; public readonly SkinnedMeshRenderer skin; float leaf, gust, stone, was, T;
            public Tome(Bit b, Transform root, Material m)
            {
                var g = new GameObject("Book"); me = g.transform; me.SetParent(root, false); for (int i = 0; i < 8; i++) { j[i] = new GameObject("leaf" + i).transform; j[i].SetParent(me, false); } skin = g.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = b.mesh; skin.bones = j; skin.rootBone = me; skin.quality = SkinQuality.Bone4; skin.localBounds = new Bounds(new Vector3(0, .05f, 0), new Vector3(1.2f, 1.2f, 1.2f)); skin.sharedMaterial = m;
            }
            void Put(int i, float a, float hx, float hy, float tx, float ty, float k = 1, float z = 0) { float c = Mathf.Cos(a), s = Mathf.Sin(a); j[i].localRotation = Quaternion.AngleAxis(-a * Mathf.Rad2Deg, Vector3.forward); j[i].localScale = new Vector3(k, k, k); j[i].localPosition = new Vector3(tx - (c * hx + s * hy) * k, ty - (-s * hx + c * hy) * k, z); }
            // the hand, the way of its fingers, and the way up its side (from the little finger to the first one), all in the space of the figure
            public void Tick(Vector3 hand, Vector3 middle, Vector3 first, Vector3 little, float open, bool casts, float dt)
            {
                // measured on the resting body, laid over the turned one
                Grip(hand, middle, first, little); T += dt; float o = Mathf.Clamp(open, 0, 1.12f), v = dt > 0 ? Mathf.Abs(o - was) / dt : 0; was = o;
                gust += ((casts ? .9f : o > .3f ? .35f : 0) + v * .25f - gust) * (1 - Mathf.Exp(-7 * dt)); leaf += gust * dt; stone += (Mathf.Clamp01((o - .55f) * 2.5f) - stone) * (1 - Mathf.Exp(-12 * dt)); float ph = .035f + o * 1.02f, e = ph - Mathf.PI / 2; const float D = .028f; Put(0, 0, 0, 0, 0, 0); Put(1, -e, -D, 0, -D, 0); Put(2, e, D, 0, D, 0);
                for (int i = 0; i < 4; i++) { float a = leaf * .55f + i * .23f, x = a % 1, g = Mathf.Clamp01(x * 2.6f - i % 2 * .3f), t = g * g * (3 - 2 * g), flip = (int)a % 2 == 1 ? 1 - t : t, lim = (ph - .10f - .05f * (i % 2)) * Mathf.Min(1, o * 1.3f + .02f); Put(3 + i, lim * (1 - 2 * flip) - Mathf.PI / 2, 0, .012f, 0, .012f); }
                float k = Mathf.Max(.001f, stone); Put(7, T * 1.8f, 0, .17f, 0, .10f + .09f * k, k, Mathf.Sin(T * 2.7f) * .012f + .02f * k);
            }
            Vector3 at; Quaternion way; public void Grip(Vector3 hand, Vector3 middle, Vector3 first, Vector3 little) { var f = (middle - hand).normalized; var u = first - little; u = (u - f * Vector3.Dot(u, f)).normalized; var q = Vector3.Cross(u, f); if (q.y > 0) q = -q; at = (middle - hand) * .80f + q * .043f + u * .02f; way = Quaternion.LookRotation(u, q); } public void Held(Vector3 hand, Quaternion turn, out Vector3 p, out Quaternion q) { p = hand + turn * at; q = turn * way; } public void Put(Vector3 p, Quaternion q, float size) { me.localPosition = p * size; me.localRotation = q; me.localScale = new Vector3(size, size, size); } public void Lay(Vector3 hand, Quaternion turn, float size) { me.localPosition = (hand + turn * at) * size; me.localRotation = turn * way; me.localScale = new Vector3(size, size, size); }
        }
    }
}
