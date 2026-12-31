// The creatures of the caves that have no skeleton of fur and flesh: crabs, rootlings, cap walkers and hollow guards. A body is a few stiff pieces that move against each other.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class Stiff
    {
        [Serializable] class BitsD { public string[] names; public WildK[] kinds; } static BitsD D; static readonly Dictionary<string, Mesh> parts = new Dictionary<string, Mesh>(); static Mesh one;
        static void Load() { if (D != null && one) return; parts.Clear(); var t = Resources.Load<TextAsset>("SpireCaves/bits"); var j = Resources.Load<TextAsset>("SpireCaves/bitsj"); D = j ? JsonUtility.FromJson<BitsD>(j.text) : new BitsD { names = new string[0], kinds = new WildK[0] }; if (!t) return; var d = t.bytes; int o = 4; foreach (var n in D.names) one = parts[n] = Geo.Read(d, ref o, n, true); }
        public static Mesh Part(string n) { Load(); Mesh m; parts.TryGetValue(n, out m); return m; } public static WildK[] Kinds { get { Load(); return D.kinds; } }

        public readonly Transform root; readonly List<Transform> bits = new List<Transform>(); readonly List<Renderer> looks = new List<Renderer>(); readonly WildK k; readonly char rg; readonly string id; readonly MaterialPropertyBlock mb = new MaterialPropertyBlock(); bool lit;
        float T = UnityEngine.Random.value * 30, ph = UnityEngine.Random.value * 6, w, a, g, stun, hid, sag; public bool Hid, Sag; int at;
        public Stiff(WildK k)
        {
            Load(); this.k = k; id = k.id; rg = id.StartsWith("K_CR") || id == "K_TOL" ? 'c' : id == "K_CAP" ? 'm' : id == "K_RTL" || id == "K_KNU" ? 'r' : 'a'; root = new GameObject(k.n).transform; root.localScale = Vector3.one * k.s;
            int[] use = rg == 'c' ? new[] { 0, 1, 3, 3, 3, 2, 4, 4, 4 } : rg == 'r' ? new[] { 0, 1, 2, 3, 3, 3, 3, 3, 3 } : rg == 'm' ? new[] { 0, 1, 2, 2 } : new[] { 0, 1, 2, 4, 3, 5, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6 }; foreach (int i in use) { var q = Geo.Put(Part("r_" + id + "_" + i), root, Vector3.zero); bits.Add(q.transform); looks.Add(q.GetComponent<Renderer>()); }
        }
        public void Destroy() { if (root) UnityEngine.Object.Destroy(root.gameObject); }
        public void Flash(float x, Color c) { if (x <= 0 && !lit) return; lit = x > 0; if (!lit) { foreach (var r in looks) r.SetPropertyBlock(null); return; } /* Otto 4/05: the block comes off when the flash is over, as in Rig.Flash */ mb.SetColor(Mats.Flash, new Color(c.r, c.g, c.b, x)); foreach (var r in looks) r.SetPropertyBlock(mb); }
        static float S(float a, float b, float x) { return Rig.Smooth(a, b, x); }
        // place, turns (pitch, yaw, roll) and size, written as the browser game writes them; left and right are changed over here
        static Matrix4x4 X(float x, float y, float z, float rx = 0, float ry = 0, float rz = 0, float sx = 1, float sy = -1, float sz = -1) { return Matrix4x4.TRS(new Vector3(-x, y, z), Quaternion.Euler(rx * Mathf.Rad2Deg, -ry * Mathf.Rad2Deg, -rz * Mathf.Rad2Deg), new Vector3(sx, sy < 0 ? sx : sy, sz < 0 ? sx : sz)); }
        void Put(Matrix4x4 m) { var t = bits[at++]; Vector3 f = m.GetColumn(2), u = m.GetColumn(1), r = m.GetColumn(0); t.localPosition = m.GetColumn(3); if (f.sqrMagnitude > 1e-10f && u.sqrMagnitude > 1e-10f) t.localRotation = Quaternion.LookRotation(f, u); t.localScale = new Vector3(r.magnitude, u.magnitude, f.magnitude); }

        /// where it stands, how fast it goes, what it does: st as in Animal, the blow, how long
        public void Tick(Vector3 p, float yaw, float sp, float dt, string st, WildAt A, float t)
        {
            T += dt; string n = A != null && (st == "wind" || st == "swing" || st == "rec") ? A.n : ""; float wi = 0, s = 0; if (n != "")
            {
                if (st == "wind") wi = S(0, A.w * .7f, t); else { float u = st == "swing" ? t : A.d + t; if (A.ln > 0 && A.hi <= 0) { wi = st == "swing" ? .35f : 0; s = S(0, .1f, u) * (1 - S(A.d - .2f, A.d, u)); } else { float h0 = A.h != null && A.h.Length > 1 ? A.h[0] : A.h0 > 0 ? A.h0 : .2f, h1 = A.h != null && A.h.Length > 1 ? A.h[1] : h0 + .15f; wi = 1 - S(h0 - .10f, h0, u); s = S(h0 - .12f, h0 + .03f, u) * (1 - S(h1 + .08f, h1 + .42f, u)); if (A.h != null && A.h.Length > 3 && u > A.h[2] - .14f) s = Mathf.Max(s, S(A.h[2] - .12f, A.h[2] + .03f, u) * (1 - S(A.h[3] + .08f, A.h[3] + .4f, u))); } }
            }
            float to(float v, float x, float r) { return Mathf.Lerp(v, x, 1 - Mathf.Exp(-r * dt)); } /* Otto 4/09: a helper of the method, not an object made for every creature in every picture */ w = to(w, wi, 20); a = to(a, s, 34); g = to(g, S(.1f, 1.2f, sp), 8); stun = to(stun, st == "stun" ? 1 : 0, 8); hid = to(hid, Hid ? 1 : 0, 6); sag = to(sag, Sag ? 1 : 0, 5); float die = st == "die" ? Mathf.Pow(S(.05f, .75f, t), 1.5f) : 0, d2 = st == "die" ? S(.7f, 2, t) : 0; ph += dt * (sp * 3.4f / k.s + (n == "charge" && sp < .4f ? 2 : 0)); float j = st == "hurt" ? .14f * Mathf.Exp(-t * 7) : 0;
            root.SetPositionAndRotation(p, Quaternion.Euler(-j * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, j * .6f * Mathf.Rad2Deg)); at = 0; if (rg == 'c') Crab(n, die, d2); else if (rg == 'r') Root(n, die); else if (rg == 'm') Cap(die); else Armour(n, die);
        }
        static float Sin(float x) { return Mathf.Sin(x); } static float Cos(float x) { return Mathf.Cos(x); }
        void Crab(string n, float die, float d2)
        {
            bool sl = n == "slam", sw = n == "swipe"; var B = X(0, (sl ? .34f * w - .10f * a : .03f * Sin(T * 2.1f)) - .20f * hid - .02f * g * Sin(ph * 2) + die * .30f, 0, -.30f * (sl ? w : 0) + .10f * a + .05f * stun * Sin(T * 6), 0, die * Mathf.PI * .92f + .04f * g * Sin(ph) + .10f * stun * Sin(T * 5)); Put(B); float q = 1 - hid * .75f;
            foreach (int s in new[] { -1, 1 }) { float c = n == "bite" && s < 0 ? 0 : 1, up = (w * .9f * c + .10f * Sin(T * 1.3f + s)) * (1 - hid); Put(B * X(s * .40f * q, .42f, .22f * q, -up + .55f * a * c, -s * (.35f - .55f * a * c) + s * .25f * w * (sw ? 1 : 0), 0, q, q, q + .35f * a * c)); for (int i = 0; i < 3; i++) { float f = ph + i * 2.1f + (s < 0 ? Mathf.PI : 0), lf = Mathf.Max(0, Sin(f)) * .20f * g; Put(B * X(s * .44f * q, .40f + lf * .3f, (.16f - .24f * i) * q, 0, -s * (i - 1) * .42f + .34f * Cos(f) * g, s * (lf + die * (1.1f + .2f * Sin(T * 7 + i) * (1 - d2))), q)); } }
        }
        void Root(string n, float die)
        {
            bool sl = n == "slam"; float sw = n == "swipe" ? 1 : 0; var B = X(0, .05f + .02f * Sin(T * 1.8f) - 1.25f * hid - .10f * die + .03f * Mathf.Abs(Sin(ph)) * g, 0, (sl ? -.22f * w + .34f * a : .10f * a - .08f * w) + 1.35f * die, sw * (-.55f * w + .75f * a), .05f * Sin(ph) * g + .09f * stun * Sin(T * 5) + .02f * Sin(T * .9f)); Put(B);
            foreach (int s in new[] { -1, 1 }) { float c = sl || s > 0 || sw < 1 ? 1 : .4f, up = c * (sl ? 2.5f : n == "charge" ? .8f : 1.5f) * w * (1 - a), dn = c * a; Put(B * X(s * .40f, .92f, .05f, -up - .35f * dn + .10f * Sin(T * 1.5f + s * 2), s * (sw > 0 ? -.4f * w + .2f * a : .15f * w), s * .12f * Sin(T * 1.1f), 1 + .28f * dn)); }
            for (int i = 0; i < 6; i++) { float f = ph + i * Mathf.PI * (i % 2 == 1 ? 1 : .98f) + i, e = i / 6f * Mathf.PI * 2 + .5f; Put(X(0, -1.0f * hid, 0) * (X(Sin(e) * .28f, .05f * g * Mathf.Max(0, Sin(f)), Cos(e) * .28f, 0, e + .25f * Cos(f) * g) * X(0, 0, 0, -.35f * g * Mathf.Max(0, Sin(f)) - .6f * die))); }
        }
        void Cap(float die)
        {
            float hp = Mathf.Abs(Sin(ph)) * g; var B = X(0, .10f * hp + .02f * Sin(T * 2.3f), 0, -.55f * w + .95f * a + 1.45f * die, 0, .10f * Sin(ph) * g + .14f * stun * Sin(T * 6), 1 + .05f * w, 1 - .18f * w + .12f * a - .05f * hp, 1 + .05f * w); Put(B); Put(B * X(0, .74f, 0, -.12f * w + .2f * a, .25f * Sin(T * .8f), .05f * Sin(T * 1.7f), 1, 1 + .06f * Sin(T * 2.3f + 1), 1)); foreach (int s in new[] { -1, 1 }) Put(X(s * .15f, Mathf.Max(0, s * Sin(ph)) * .14f * g, .05f + .16f * s * Cos(ph) * g, 0, 0, 0, Mathf.Max(.01f, 1 - die), Mathf.Max(.01f, 1 - die * .7f), Mathf.Max(.01f, 1 - die)));
        }
        void Armour(string n, float die)
        {
            float z = Mathf.Max(sag, die), q = 1 - z, f = die, y = .80f + .06f * Sin(T * 1.7f); bool sl = n == "slam", ln = n == "charge" || n == "pounce"; var B = X(0, Mathf.Lerp(y, .02f, Mathf.Max(z * .72f, f)), 0, -.12f * w + .22f * a + .5f * z + .12f * g, sl || ln ? 0 : -.7f * w + .9f * a, .35f * z * Sin(T * 1.3f) * (1 - f) + .05f * Sin(T * 1.1f) + .5f * f); Put(B);
            Put(X(.35f * f, -.5f * f, .25f * f) * (B * X(0, .64f + .03f * Sin(T * 2) * q - .06f * z, .01f + .12f * z, .55f * z, .2f * Sin(T * .7f) * q)));
            foreach (int s in new[] { -1, 1 }) { Put(B * X(s * (.40f + .02f * Sin(T * 1.9f + s)) + s * .2f * f, .50f - .16f * z - .3f * f, 0, 0, 0, -s * .6f * z)); float up = sl ? 1.25f * w : ln ? .1f * w : .35f * w, x = s * (.52f - .20f * (s < 0 ? 1 : 0) * w), hy = Mathf.Lerp(.10f + .55f * up * (1 - a) - .12f * a, -.42f, z), hz = Mathf.Lerp(.20f + (ln ? .45f * a - .25f * w : .30f * a), .05f, z), pt = s > 0 ? Mathf.Lerp(sl ? -1.5f * w + 1.0f * a : .15f, 1.2f, z) : 0; Put(B * X(x, hy, hz) * X(0, 0, 0, pt, s > 0 && !sl && !ln ? -.9f * w + 1.2f * a : 0)); }
            for (int i = 0; i < 5; i++) { float e = (i - 2) * .62f + Mathf.PI; var M = B * X(Sin(e) * .24f, .05f, Cos(e) * .18f, .10f, e); for (int j = 0; j < 2; j++) { M = M * X(0, j > 0 ? -.29f : 0, 0, (j > 0 ? .35f : .28f) * (1 - z) * (.5f + .5f * Sin(T * (2.4f + g * 3) - j * 1.1f + i)) + .3f * g); Put(M); } }
        }
    }
}
