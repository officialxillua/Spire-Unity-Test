// How somebody looks: colours, hair, eyes and the build of the body. The creator changes these; every class keeps its own, for a man and for a woman.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    [Serializable] public class LookD { public string id, skin, hair, eye; public int style, hat; }
    [Serializable] public class LookFile { public LookD[] looks; }

    [Serializable]
    public class Look
    {
        public Color skin, hair, eye, tip; public int style, hat, eyes, brows; public bool fade;
        // build: fat, muscle (the triangle), strong, shapely (the square), then single measures, all -1..1
        public float fat, muscle, strong, curve, height, head, shoulders, chest, waist, hips, arms, legs, thighs, eyeSize, browHeight, browTilt, mouth;
        public Look Copy() { return (Look)MemberwiseClone(); }
        public string Save() { return JsonUtility.ToJson(this); }
    }

    public static class Looks
    {
        public static readonly string[] Styles = { "layer", "short", "bob", "long", "wavy", "pony", "side", "braid", "knot", "rule", "oneside", "twoplait", "broad", "steps", "plumb", "swallow", "drill", "strands", "fan", "wavy2", "forelocks", "twins", "bunfall", "bobtail", "mbun", "mback", "crest", "meye", "mop", "mband", "mbowl", "mwave", "mpart", "mcurt", "mlong1", "mlion", "mtail", "mknot", "mwind", "mside", "mullet", "mflat" }, StyleNames = { "Swept layers", "Short and choppy", "Full bob", "Long and flowing", "Face-framing", "High ponytail", "Side ponytail", "Braid", "Topknot", "Ruler fringe", "Long, to one side", "Two small plaits", "Long and level", "Three lengths", "Straight down", "Bob with swallowtail", "Drill curls", "Loose strands", "Fanned out", "Every end curls", "Two forelocks", "Curled twin tails", "Buns, rest down", "Bob with a long secret", "Bun and one lock", "Thrown back", "Tall crest", "One eye off duty", "Curly mop", "Headband", "Bowl, no patience", "Side wave", "Long parting", "Wavy parting", "Long on one side", "Up front, down behind", "High tail", "Strict topknot", "Always windy", "Combed over", "Mullet, in earnest", "Flat top" };
        // the first nine are for everybody, then fifteen for women and eighteen for men
        const int Both = 9, Women = 24; public static bool Fits(int style, bool fem) { return style >= 0 && style < Styles.Length && (style < Both || fem == style < Women); }
        public static string Cut(int style, bool fem) { return Styles[Fits(style, fem) ? style : 0]; }
        /// the same by name. No hair stays no hair. Everything that puts hair on somebody asks here, so that nobody wears a cut made for the other head
        public static string Cut(string hair, bool fem) { int i = string.IsNullOrEmpty(hair) ? -1 : Array.IndexOf(Styles, hair); return i < 0 ? "" : Cut(i, fem); }
        /// the picture of a head of hair in SpireMenus/hairs
        public static int Shot(int style, bool fem) { return fem ? style : style < Both ? 24 + style : 9 + style; }
        /// the same when everybody may wear everything: a cut made for the others keeps its own picture
        public static int Own(int style, bool fem) { return Shot(style, style < Both ? fem : style < Women); }
        public static readonly string[] EyeNames = { "Clear", "Keen", "Gentle", "Calm" }, BrowNames = { "Even", "Fierce", "Soft", "Strong" };
        public static readonly string[] Skins = { "#fbe3d4", "#f6d3bb", "#f0c8aa", "#dba57e", "#b98258", "#8f5d3c", "#6d432c", "#e4e0d2" }, Hairs = { "#2c3050", "#231c2a", "#7a4a28", "#b8432c", "#e8894a", "#f3d98a", "#f3ecdc", "#4a3a86", "#3d7fb8", "#2f8f7a", "#d86a98", "#6d2036" }, Eyes = { "#e0982f", "#35a7c9", "#3f7fe0", "#4aa36a", "#8a5be0", "#c93b52", "#8c93a8", "#4be07a" };
        public static Texture2D FaceA, FaceB, Icons, Logo; static Dictionary<string, LookD> given; static readonly Dictionary<string, Look> kept = new Dictionary<string, Look>();
        public static void Reset() { kept.Clear(); given = null; FaceA = FaceB = Icons = null; }
        static Texture2D Pic(string n, bool mip, bool linear, bool own = false) { var t = Resources.Load<TextAsset>("SpireData/" + n); if (!t) return null; var p = new Texture2D(2, 2, TextureFormat.RGBA32, mip, linear); p.LoadImage(t.bytes, !own); Resources.UnloadAsset(t); p.wrapMode = TextureWrapMode.Clamp; p.filterMode = FilterMode.Trilinear; return p; }
        public static void Init()
        {
            if (given != null && Icons) return; given = new Dictionary<string, LookD>(); var f = JsonUtility.FromJson<LookFile>(Resources.Load<TextAsset>("SpireData/looks").text); foreach (var l in f.looks) given[l.id] = l;
            Icons = Pic("icons", true, false, true); /* read again when a skill picture is cut out */ Logo = Pic("logo", true, false);
        }
        // the sheets with the drawn faces of the old figures: 60 MB. No model has such a face any more (corners numbered 5 to 7), so they are only read when somebody is dressed the old way
        static void Faces(Material m) { if (!FaceA) { FaceA = Pic("faceA", false, true); FaceB = Pic("faceB", false, true); } if (FaceA) { m.SetTexture("_FaceA", FaceA); m.SetTexture("_FaceB", FaceB); } }
        public static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }
        public static Look Fresh(string cls, bool fem) { Init(); var d = given[cls + (fem ? "_f" : "_m")]; var h = Hex(d.hair); return new Look { skin = Hex(d.skin), hair = h, tip = h, eye = Hex(d.eye), style = d.style, hat = d.hat, eyes = cls == "blade" || cls == "shield" || cls == "necro" || cls == "ironfist" || cls == "dance" ? 1 : cls == "healer" || cls == "druid" ? 2 : 0, brows = cls == "ironfist" || cls == "brawl" ? 3 : 0 }; }
        public static Look Of(string cls, bool fem)
        {
            string k = Wield.One(cls) + (fem ? "_f" : "_m"); Look l; if (kept.TryGetValue(k, out l)) return l; l = Fresh(cls, fem); var s = PlayerPrefs.GetString(Who.P + "spire.look." + k, ""); if (s != "" && !In.Robot) { int hat = l.hat; try { l = JsonUtility.FromJson<Look>(s); l.hat = hat; } catch (Exception) { } } kept[k] = l; return l; // WEAPON
        }
        public static void Forget(string cls) { kept.Remove(cls + "_f"); kept.Remove(cls + "_m"); }
        public static void Put(string cls, bool fem, Look l, bool save) { string k = Wield.One(cls) + (fem ? "_f" : "_m"); kept[k] = l; if (save && !In.Robot) { PlayerPrefs.SetString(Who.P + "spire.look." + k, l.Save()); PlayerPrefs.Save(); } } // WEAPON

        // ---- colours ----
        static Color Mul(Color a, float r, float g, float b) { return new Color(Mathf.Clamp01(a.r * r), Mathf.Clamp01(a.g * g), Mathf.Clamp01(a.b * b)); }
        static Color Add(Color a, float r, float g, float b) { return new Color(Mathf.Clamp01(a.r + r), Mathf.Clamp01(a.g + g), Mathf.Clamp01(a.b + b)); }
        public static Color SkinOf(Look l) { return Add(Mul(l.skin, .94f, .94f, .94f), .055f, .055f, .055f); }
        static void Paint(Color32[] C, Vector4[] U, Look l)
        {
            Color sk = SkinOf(l), h = Add(Mul(l.hair, .94f, .94f, .94f), .05f, .05f, .05f), d, t, s, e = Add(Mul(l.tip, .94f, .94f, .94f), .05f, .05f, .05f); float lum = h.r * .3f + h.g * .59f + h.b * .11f;
            if (lum <= .7f) { d = Add(Mul(h, .60f, .60f, .74f), 0, .015f * (.6f + lum), .045f * (.6f + lum)); t = Add(Mul(h, 1.16f, 1.16f, 1.16f), .075f, .07f, .075f); s = Add(Mul(h, .55f, .55f, .55f), .46f, .50f, .49f); } else { d = Mul(h, .78f, .80f, .92f); t = Mul(h, .93f, .97f, 1.02f); s = new Color(1, 1, .965f); } if (l.fade) t = e;
            for (int i = 0; i < C.Length; i++)
            {
                int m = (int)(U[i].x + .5f); var c = C[i];
                if (m == 1) C[i] = new Color(c.r / 204f * sk.r, c.g / 204f * sk.g, c.b / 204f * sk.b, 0);
                else if (m == 2) { float a = c.r / 255f, b = c.g / 255f, w = c.b / 255f, k = c.a / 153f, r = Mathf.Max(0, 1 - a - b); if (l.fade) { b = Mathf.Clamp01(b * 1.5f); r = Mathf.Max(0, 1 - a - b); } var q = new Color((d.r * a + t.r * b + h.r * r) * k, (d.g * a + t.g * b + h.g * r) * k, (d.b * a + t.b * b + h.b * r) * k); q = Color.Lerp(q, s, w); q.a = 0; C[i] = q; }
                else if (m > 4) C[i] = new Color(sk.r, sk.g, sk.b, 0);
            }
        }
        public static void Dress(Material m, Look l, bool fem)
        {
            Faces(m); var sk = SkinOf(l); m.SetColor("_Skin", sk.linear.gamma); m.SetColor("_Eye", l.eye); m.SetColor("_Brow", new Color(l.hair.r * .62f + .02f, l.hair.g * .62f + .02f, l.hair.b * .62f + .02f)); m.SetColor("_Lip", new Color(sk.r * .62f, sk.g * .33f, sk.b * .33f)); m.SetVector("_FaceS", new Vector4(1 + .16f * l.eyeSize, l.browHeight * .16f, l.browTilt * .18f, 1 + .25f * l.mouth));
        }

        // ---- the build ----
        static float Bell(float x, float w) { x /= w; return Mathf.Exp(-x * x); }
        const float WaistY = .185f;
        // the chest of a woman grows from the ribs outwards, each side round its own middle; what is worn over it goes along
        static Vector3 Bust(Vector3 p, float h0, float k)
        {
            float sd = p.x < 0 ? -1 : 1, ax = Mathf.Abs(p.x), dx = (ax - .074f) / .080f, dy = (p.y - h0 - .298f) / .085f, dz = (p.z - .090f) / .085f, w = Mathf.Exp(-dx * dx - dy * dy - dz * dz) * k * Mathf.SmoothStep(0, 1, (p.y - h0 - .222f) / .055f);
            return new Vector3(sd * (ax - .062f) * Mathf.SmoothStep(0, 1, ax / .04f), p.y - h0 - .312f, p.z - .045f) * w;
        }
        public static Mesh Build(Geo.Skin s, Look l, string name, out Vector3[] J, bool fem)
        {
            J = (Vector3[])s.J.Clone(); int nb = J.Length, n = s.P.Length; var part = new int[nb]; for (int i = 0; i < nb; i++) { int k = i; while (k > 12) k = s.up[k]; part[i] = k <= 1 ? 0 : k == 2 ? 1 : k <= 6 ? 2 : 3; }   // trunk, head, arms, legs
            float h0 = s.J[0].y, fat = l.fat < 0 ? l.fat * .62f : l.fat, mus = l.muscle;
            float shw = 1 + .17f * l.shoulders + .11f * l.strong + .09f * mus + .03f * fat, che = (fem ? .05f : .16f) * l.chest + .06f * l.strong + .08f * mus + .06f * fat + (fem ? .03f : .08f) * l.curve, bust = fem ? .50f * l.chest + .16f * l.curve + .20f * fat - .10f * mus : 0, wai = Mathf.Max(-.32f, .20f * l.waist + .30f * fat - .04f * mus - .10f * l.curve + .07f * l.strong), hip = Mathf.Max(-.26f, .21f * l.hips + .20f * fat + .16f * l.curve + .03f * mus);
            float arm = Mathf.Max(.68f, 1 + .28f * l.arms + .26f * fat + .30f * mus + .12f * l.strong), thi = Mathf.Max(.70f, 1 + .26f * l.thighs + .22f * fat + .18f * mus + .12f * l.curve + .05f * l.strong), apart = hip * .5f + (thi - 1) * .32f, leg = 1 + .10f * l.legs, up = h0 * (leg - 1);
            var P = new Vector3[n]; for (int i = 0; i < n; i++)
            {
                var w = s.W[i]; float t = 0, a = 0, g = 0, hd = 0; for (int k = 0; k < 4; k++) { float q = k == 0 ? w.weight0 : k == 1 ? w.weight1 : k == 2 ? w.weight2 : w.weight3; if (q <= 0) continue; int b = part[k == 0 ? w.boneIndex0 : k == 1 ? w.boneIndex1 : k == 2 ? w.boneIndex2 : w.boneIndex3]; if (b == 0) t += q; else if (b == 1) hd += q; else if (b == 2) a += q; else g += q; }
                var p = s.P[i]; float y = p.y - h0; Vector3 o = p;
                if (t > 0) { float f = 1 + wai * Bell(y - WaistY, .105f) + (y < 0 ? hip * Mathf.Exp(y * 2.2f) : hip * Bell(y, .10f)); float c = Bell(y - .36f, .13f); float u = Mathf.SmoothStep(0, 1, (y - .22f) / .20f); o += new Vector3(p.x * (f - 1 + che * .45f * c) + p.x * (shw - 1) * u, 0, p.z * (f - 1 + che * (p.z > 0 ? 1.1f : .5f) * c)) * t; if (bust != 0 && p.z > -.02f) o += Bust(p, h0, bust) * t; }
                if (a > 0) { int sd = p.x > 0 ? 3 : 5; if (Mathf.Sign(s.J[3].x) != Mathf.Sign(p.x)) sd = 5; var j = s.J[sd]; float ak = (arm - 1) * Mathf.Lerp(1, .15f, Mathf.SmoothStep(0, 1, (s.J[4].y - .05f - p.y) / .16f)); o += new Vector3((p.x - j.x) * ak + j.x * (shw - 1), 0, (p.z - j.z) * ak) * a; }
                if (g > 0) { float j = s.J[p.x * s.J[7].x > 0 ? 7 : 9].x, k = 1 + (thi - 1) * (.35f + .65f * Mathf.SmoothStep(0, 1, (p.y - .1f) / (h0 * .8f))); o += new Vector3((p.x - j) * (k - 1) + j * apart, 0, p.z * (k - 1)) * g; }
                bool low = p.y < h0 && a < .5f; o.y = low ? o.y * leg : o.y + up; P[i] = o;
            }
            for (int i = 0; i < nb; i++)
            {
                var j = J[i]; int q = part[i]; bool body = i <= 12; float y = j.y - h0; if (body && (i == 3 || i == 4 || i == 5 || i == 6)) j.x *= shw; if (body && i > 6) j.x *= 1 + apart; if (!body && q == 0) { float f = y < 0 ? 1 + hip * Mathf.Exp(y * 2.2f) : 1 + hip * Bell(y, .10f) + wai * Bell(y - WaistY, .105f); j.x *= f; j.z *= f; }
                j.y = s.J[i].y < h0 && q != 2 ? j.y * leg : j.y + up; J[i] = j;
            }
            var C = (Color32[])s.C.Clone(); Paint(C, s.U, l);
            // under the hair the skull takes the colour of the roots, so that no skin shows between the locks
            float hs = fem ? .905f : 1; Color root = Mul(l.hair, .56f, .56f, .68f); root.a = 0; hs *= 1.10f; var hc = s.J[2] + new Vector3(0, .119f, .014f) * hs;
            for (int i = 0; i < n; i++)
            {
                if ((int)(s.U[i].x + .5f) != 1 || part[s.W[i].boneIndex0] != 1) continue; var q = s.P[i] - hc; q = new Vector3(q.x / .083f, q.y / .119f, q.z / .105f) / hs; float r = q.magnitude; if (r > 1.13f || r < .5f || s.U[i].x > 1.5f) continue;
                float f = (q.z / Mathf.Max(1e-4f, Mathf.Sqrt(q.x * q.x + q.z * q.z)) + 1) / 2, u = Mathf.Clamp01((f - .32f) / .48f); u = u * u * (3 - 2 * u); if (Mathf.Asin(Mathf.Clamp(q.y / r, -1, 1)) * Mathf.Rad2Deg > -34 + 70 * u) C[i] = root;
            }
            return Skinned(name, s, P, C, J);
        }
        // the nets of the cloth follow the hips and the length of the legs
        public static Vector3[] Shape(Geo.Skin s, Look l, Vector3[] at)
        {
            float h0 = s.J[0].y, fat = l.fat < 0 ? l.fat * .62f : l.fat, mus = l.muscle, wai = Mathf.Max(-.32f, .20f * l.waist + .30f * fat - .04f * mus - .10f * l.curve + .07f * l.strong), hip = Mathf.Max(-.26f, .21f * l.hips + .20f * fat + .16f * l.curve + .03f * mus), more = Mathf.Max(0, .26f * l.thighs + .22f * fat + .18f * mus + .12f * l.curve) * .55f, leg = 1 + .10f * l.legs, up = h0 * (leg - 1); var o = new Vector3[at.Length];
            for (int i = 0; i < o.Length; i++) { var p = at[i]; float y = p.y - h0, f = 1 + wai * Bell(y - WaistY, .105f) + (y < 0 ? hip * Mathf.Exp(y * 2.2f) + more * Mathf.Clamp01(-y / .12f) * Mathf.Exp(y * 1.2f) : hip * Bell(y, .10f)); o[i] = new Vector3(p.x * f, y < 0 ? p.y * leg : p.y + up, p.z * f); } return o;
        }
        public static Mesh Hair(Geo.Skin s, Look l, string name) { var C = (Color32[])s.C.Clone(); Paint(C, s.U, l); return Skinned(name, s, s.P, C, s.J); }
        static Mesh Skinned(string name, Geo.Skin s, Vector3[] P, Color32[] C, Vector3[] J)
        {
            var m = new Mesh { name = name, indexFormat = P.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; m.vertices = P; m.normals = s.N; m.tangents = s.T; m.colors32 = C; m.SetUVs(0, s.U); m.SetUVs(1, s.P); m.SetUVs(2, s.N); m.boneWeights = s.W; m.triangles = s.I; var B = new Matrix4x4[J.Length]; for (int i = 0; i < J.Length; i++) B[i] = Matrix4x4.Translate(-J[i]); m.bindposes = B; m.RecalculateBounds(); return m;
        }
        public static float Height(Look l) { return 1 + .085f * l.height; }
        public static float HeadSize(Look l) { return (1 + .10f * l.head) / Mathf.Lerp(1, Height(l), .5f); }
    }
}
