// What a fiend looks like: a round body that is half mouth, two stub legs, two horns, a tail. Turned shapes like the small models of the wild, no bones. By Abel.
using UnityEngine;

namespace SpireTest
{
    public partial class FiendBody
    {
        static readonly Mesh[] top = new Mesh[4], jaw = new Mesh[4]; static Mesh leg; readonly Transform root, up, low, l, r; readonly Renderer[] rs; readonly float s; float step, open, squash, hurt; bool lit; static MaterialPropertyBlock block;

        static Matrix4x4 At(float x, float y, float z, float rx = 0, float ry = 0, float rz = 0) { return Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz), Vector3.one); }
        // half a ball: the open side is where the two halves of the mouth meet
        static void Half(Wild.Clay c, bool upper, float w, float h, float d, string a, string b) { var p = new float[14]; for (int i = 0; i < 7; i++) { float g = i / 6f * Mathf.PI / 2; float x = upper ? Mathf.Cos(g) : Mathf.Sin(g), y = upper ? Mathf.Sin(g) : -Mathf.Cos(g); p[i * 2] = x + .0001f; p[i * 2 + 1] = y; } c.Turn(p, 18, Matrix4x4.Scale(new Vector3(w, h, d)), upper ? a : b, upper ? b : a, .02f, 3); }
        static void Teeth(Wild.Clay c, bool upper, float w, float d, int n, float h) { for (int i = 0; i < n; i++) { float g = ((i + .5f) / n - .5f) * 3.0f; c.Turn(new[] { .045f, 0, .032f, h * .55f, .001f, h * (i % 2 > 0 ? 1 : .72f) }, 5, At(Mathf.Sin(g) * w * .88f, 0, Mathf.Cos(g) * d * .88f, upper ? 180 : 0), "#fff3dc", "#fffaf0"); } }
        // 0 Whelp (no longer called by the Warlock; kept for the pets in houses, do not take him out): the first of them all, round and small, two horns, big eyes. 1 Nettle: narrow, spines down the back, long teeth. 2 Scruff: round, tufts for ears. 3 Gullet: mostly mouth
        static readonly string[] Dark = { "#5a1c56", "#7a1236", "#5a1c56", "#3b1442" }, Light = { "#c4479e", "#ec4a78", "#c4479e", "#8a2f7c" }; static readonly Vector3[] Size_ = { new Vector3(.30f, .30f, .29f), new Vector3(.22f, .29f, .27f), new Vector3(.30f, .30f, .29f), new Vector3(.30f, .30f, .29f) };
        static void Make(int k)
        {
            bool big = k == 3; string dark = Dark[k], light = Light[k], gum = "#e0527a"; var H = Size_[k]; float w = H.x, h = H.y, d = H.z; var c = new Wild.Clay();
            Half(c, true, w, h, d, dark, light); c.Turn(new[] { .001f, -.012f, .9f, -.004f }, 18, Matrix4x4.Scale(new Vector3(w, 1, d)), gum); Teeth(c, true, w, d, k == 1 ? 8 : big ? 9 : 7, k == 1 ? .15f : big ? .13f : .10f);
            foreach (int s in new[] { -1, 1 })
            {
                float ex = w * .39f, ey = h * .55f, ez = d * .74f, e = big ? .045f : k == 1 ? .055f : .068f; c.Ball(new Vector3(s * ex, ey, ez), Vector3.one * e, k == 1 ? "#d9ff7a" : "#ffd977", k == 1 ? "#f2ffc4" : "#fff2b8", 0, 1, 9); c.Ball(new Vector3(s * (ex + .003f), ey, ez + e * .72f), new Vector3(e * .30f, e * (k == 1 ? .8f : .62f), e * .4f), "#2a0f2c", null, 0, 1, 7);
                if (k == 0) c.Turn(new[] { .055f, 0, .045f, .06f, .024f, .13f, .001f, .20f }, 7, At(s * .15f, .23f, -.02f, -12, 0, -s * 28), "#f0d3b2", "#fff1da");
                else if (k == 1) c.Turn(new[] { .04f, 0, .032f, .10f, .016f, .20f, .001f, .30f }, 7, At(s * w * .5f, h * .78f, -.04f, -30, 0, -s * 16), "#f0d3b2", "#fff1da");
                else if (k == 2) { for (int q = 0; q < 3; q++) c.Turn(new[] { .035f, 0, .024f, .07f, .001f, .17f - .03f * q }, 6, At(s * (.16f + .045f * q), .22f - .03f * q, -.04f, -14 - 10 * q, 0, -s * (24 + 20 * q)), dark, "#e58cc6"); }
                else { c.Turn(new[] { .055f, 0, .045f, .06f, .024f, .13f, .001f, .20f }, 7, At(s * .15f, .23f, -.02f, -12, 0, -s * 28), "#f0d3b2", "#fff1da"); c.Turn(new[] { .05f, 0, .03f, .07f, .001f, .13f }, 6, At(s * .24f, .16f, -.10f, -20, 0, -s * 62), dark, light); }
            }
            if (k == 1) for (int q = 0; q < 4; q++) c.Turn(new[] { .032f, 0, .02f, .08f, .001f, .19f - .025f * q }, 5, At(0, h * (.95f - .22f * q), -.04f - .08f * q, -28 - 24 * q), "#ff9db2", "#ffe2a8");
            if (k == 2) for (int q = 0; q < 3; q++) c.Turn(new[] { .03f, 0, .02f, .06f, .001f, .13f }, 5, At((q - 1) * .045f, .28f, .05f, 10, 0, (1 - q) * 22), light, "#ffc2e4");
            float tail = k == 1 ? 1.3f : 1; c.Turn(new[] { .05f, 0, .035f, .10f * tail, .02f, .20f * tail, .035f, .24f * tail, .001f, .30f * tail }, 7, At(0, .05f, -d * .9f, -58), dark, light); string n = k == 0 ? "whelp" : k == 1 ? "nettle" : k == 2 ? "scruff" : "gullet"; top[k] = c.Made(n);
            c = new Wild.Clay(); float jw = w * .95f, jh = k == 1 ? .13f : .17f, jd = d * .95f; Half(c, false, jw, jh, jd, light, dark); c.Turn(new[] { .95f, .002f, .001f, .010f }, 18, Matrix4x4.Scale(new Vector3(jw, 1, jd)), gum); Teeth(c, false, jw, jd, big ? 8 : 6, big ? .12f : k == 1 ? .10f : .085f); c.Ball(new Vector3(0, .012f, d * .3f), new Vector3(w * .33f, .035f, d * .55f), "#ff7f9c", "#ff9db2", 0, 1, 10); jaw[k] = c.Made(n + " jaw");
        }
        static void Legs() { var c = new Wild.Clay(); c.Turn(new[] { .055f, 0, .05f, -.08f, .045f, -.15f }, 7, Matrix4x4.identity, "#5a1c56", "#3b1442"); c.Ball(new Vector3(0, -.165f, .035f), new Vector3(.07f, .035f, .10f), "#3b1442", "#5a1c56", 0, 1, 8); leg = c.Made("fiend leg"); }
        static Transform Put(Mesh m, Transform up, Vector3 at) { var g = new GameObject(m.name); g.transform.SetParent(up, false); g.transform.localPosition = at; g.AddComponent<MeshFilter>().sharedMesh = m; var q = g.AddComponent<MeshRenderer>(); q.sharedMaterial = Mats.Actor; q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g.transform; }

        /// 0 to 2 the pets, 3 Gullet
        public FiendBody(int k)
        {
            if (!top[k]) Make(k); if (!leg) Legs(); s = k == 3 ? 3.3f : WarlockWays.Pets[k].size; float wide = k == 1 ? .10f : .13f; root = new GameObject(k == 3 ? "Gullet" : WarlockWays.Pets[k].name).transform; root.localScale = Vector3.one * s;
            low = Put(jaw[k], root, new Vector3(0, .34f, 0)); up = Put(top[k], root, new Vector3(0, .34f, 0)); l = Put(leg, root, new Vector3(-wide, .19f, 0)); r = Put(leg, root, new Vector3(wide, .19f, 0)); kind = k; if (k == 1) Grow(); rs = root.GetComponentsInChildren<Renderer>();
        }
        public virtual Vector3 Place { get { return root ? root.position : Vector3.zero; } }
        /// the jaws go shut, and the body feels it
        public virtual void Snap() { open = 1.15f; squash = -.22f; } public virtual void Hurt() { hurt = .14f; squash = -.12f; }
        /// v: how fast it runs. mouth: 0 shut, 1 as far as it goes. tumble: turned over forwards, in degrees
        public virtual void Set(Vector3 at, float yaw, float v, float mouth, float tumble, float size, float dt)
        {
            if (!root) return; tumble = Pounce(tumble); step += dt * (v > .2f ? 5 + v * 1.9f / Mathf.Sqrt(s) : 0); float hop = v > .2f ? Mathf.Abs(Mathf.Sin(step)) * .13f : 0, breath = v > .2f ? 0 : .018f * Mathf.Sin(Fight.T * 3.1f + at.x); open = Mathf.Lerp(open, mouth, 1 - Mathf.Exp(-(mouth > open ? 16 : 30) * dt)); squash = Mathf.Lerp(squash, 0, 1 - Mathf.Exp(-11 * dt)); float q = squash + breath + hop * .5f;
            root.position = at + Vector3.up * hop * s; root.rotation = Quaternion.Euler(tumble, yaw * Mathf.Rad2Deg, 0); root.localScale = new Vector3(1 - q * .5f, 1 + q, 1 - q * .5f) * (s * size);
            up.localRotation = Quaternion.Euler(-34 * open, 0, v > .2f ? 5 * Mathf.Sin(step) : 0); low.localRotation = Quaternion.Euler(27 * open, 0, 0); float w = v > .2f ? Mathf.Sin(step) * 42 : 0; l.localRotation = Quaternion.Euler(w, 0, 0); r.localRotation = Quaternion.Euler(-w, 0, 0); Play(at, yaw, v, mouth, tumble, size, dt);
            hurt -= dt; bool on = hurt > 0; if (on != lit) { lit = on; if (block == null) block = new MaterialPropertyBlock(); block.SetColor(Mats.Flash, on ? new Color(1, 1, 1, .6f) : Color.clear); foreach (var o in rs) if (o) o.SetPropertyBlock(on ? block : null); }
            Fx.Ring(new Vector3(at.x, Wild.Y(at.x, at.z) + .04f, at.z), 0, .30f * s * size, new Color(.12f, .06f, .16f), .42f, 0, false);
        }
        public virtual void Destroy() { if (root) Object.Destroy(root.gameObject); }
        /// goodbye, as this body says it. The new ones (WarlockBodies2.cs) have a way of their own
        public virtual void Leave() { Destroy(); } protected FiendBody() { kind = 9; }

        // ---- the moves of a pet, by name. Who wants one says Do("taunt") once and does what belongs to it when its moment comes; the body only shows it, and never moves the pet from its place ----
        public class MoveOf { public string name; public float length, moment; public bool holds; public MoveOf(string n, float l, float m, bool h = false) { name = n; length = l; moment = m; holds = h; } }
        static readonly MoveOf[] none = new MoveOf[0]; public virtual MoveOf[] Moves { get { return Small(kind); } }
        /// the move with this name, or null: this body does not have it
        public MoveOf Move(string n) { foreach (var m in Moves) if (m.name == n) return m; return null; }
        /// begins a move and gives back how many seconds from now its moment comes, less than 0 if there is no such move. quick: 1.4 is 1.4 times as fast. A move that holds (brace) goes on until Stop, or until its length is over
        public float Do(string n, float quick = 1) { var m = Move(n); if (m == null) return -1; act = m; actT = 0; actK = Mathf.Max(.2f, quick); ending = false; Began(n); return m.moment / actK; }
        public void Stop() { if (act != null && act.holds && !ending) { ending = true; actT = Mathf.Max(actT, act.length - .35f); } }
        public string Doing { get { return act != null ? act.name : null; } }
        /// false while it is still coming together, or lies in pieces: then it can do nothing else
        public virtual bool Ready { get { return true; } }
        /// where a shot leaves it (or its light, for those who do not shoot), in the world
        public virtual Vector3 Muzzle { get { return Place + Vector3.up * .5f; } }
        protected MoveOf act; protected float actT, actK = 1; bool ending; protected virtual void Began(string n) { BeganSmall(n); }
        /// once a picture: true when the moment of the move has just come
        protected bool Acting(float dt) { if (act == null) return false; float a = actT; actT += dt * actK; bool now = a < act.moment && actT >= act.moment; if (actT >= act.length) act = null; return now; }
        // how much of a phase there is just now: in from a to b, out from c to d
        protected float Phase(string n, float a, float b, float c, float d) { if (act == null || act.name != n) return 0; float t = actT; return Ease(a, b, t) * (1 - Ease(c, d, t)); } static float Ease(float a, float b, float x) { x = Mathf.Clamp01((x - a) / Mathf.Max(.0001f, b - a)); return x * x * (3 - 2 * x); }
    }
}
