// The Enchantress's little fox: a cub the colour of milk and moss, ears too large for it, a sprig behind one of them, and nine tails that end like nine flowers. By Abel.
// Turned shapes without bones, like the small models of the wild. Every tail is two pieces that swing after each other.
using UnityEngine;

namespace SpireTest
{
    public class FoxBody
    {
        static Mesh trunk, face, leg, tail; static readonly Mesh[] tip = new Mesh[9]; static readonly string[] Bloom = { "#ff9fb4", "#ffb48f", "#ffd07a", "#f3e58a", "#bfe58f", "#8fe0bd", "#93d2f0", "#b3b6f5", "#e2a6ea" };
        const float Size = 1.25f; readonly Transform root, body, head; readonly Transform[] legs = new Transform[4], tails = new Transform[9], ends = new Transform[9]; float step, sit, turnWas, sway, blink = 2, clock = Random.value * 9; Vector3 last; bool begun;

        static Matrix4x4 At(float x, float y, float z, float rx = 0, float ry = 0, float rz = 0, float sx = 1, float sy = 1, float sz = 1) { return Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz), new Vector3(sx, sy, sz)); }
        static void Make()
        {
            const string milk = "#fff6e6", cream = "#f6dcc0", moss = "#5fae8b", deep = "#2f6b58", dark = "#2b2438"; var c = new Wild.Clay();
            c.Ball(new Vector3(0, 0, 0), new Vector3(.105f, .10f, .165f), milk, cream, .015f, 3, 14); c.Ball(new Vector3(0, .015f, .115f), new Vector3(.088f, .095f, .075f), "#fffdf6", milk, .05f, 5, 12); trunk = c.Made("little fox");
            c = new Wild.Clay(); c.Ball(new Vector3(0, .02f, 0), new Vector3(.140f, .118f, .125f), milk, cream, 0, 1, 16); c.Turn(new[] { .062f, 0, .050f, .035f, .026f, .075f, .001f, .088f }, 10, At(0, -.022f, .095f, 90, 0, 0, 1, 1, .8f), "#fffdf6", milk); c.Ball(new Vector3(0, -.012f, .182f), new Vector3(.015f, .012f, .012f), dark, null, 0, 1, 8);
            foreach (int s in new[] { -1, 1 })
            {
                c.Ball(new Vector3(s * .092f, -.012f, .060f), new Vector3(.055f, .048f, .048f), "#fffdf6", milk, 0, 1, 10); c.Ball(new Vector3(s * .060f, .030f, .108f), new Vector3(.027f, .036f, .018f), dark, "#4b3d63", 0, 1, 12); c.Ball(new Vector3(s * .060f + .009f, .045f, .124f), Vector3.one * .009f, "#ffffff", null, 0, 1, 7); c.Ball(new Vector3(s * .102f, .000f, .098f), new Vector3(.018f, .010f, .008f), "#ffb3b8", null, 0, 1, 8);
                c.Turn(new[] { .066f, 0, .062f, .06f, .040f, .135f, .001f, .215f }, 9, At(s * .078f, .095f, -.015f, -8, s * 14, -s * 24, 1, 1, .42f), cream, moss); c.Turn(new[] { .044f, 0, .040f, .05f, .024f, .11f, .001f, .165f }, 8, At(s * .080f, .100f, .008f, -6, s * 14, -s * 24, 1, 1, .30f), "#ffc4c4", "#ffdcd0");
            }
            // three small leaves of moss on the brow, and the sprig behind the left ear
            for (int i = 0; i < 3; i++) c.Turn(new[] { .004f, 0, .017f, .022f, .013f, .042f, .001f, .062f }, 7, At((i - 1) * .020f, .122f - .006f * Mathf.Abs(i - 1), .068f, 38, 0, -(i - 1) * 42, 1, 1, .4f), moss, "#a8dcae"); for (int i = 0; i < 2; i++) c.Turn(new[] { .005f, 0, .022f, .035f, .016f, .062f, .001f, .092f }, 7, At(-.118f, .112f, -.035f, -30 + 34 * i, 0, 66 - 30 * i, 1, 1, .4f), deep, "#7fc79a"); c.Ball(new Vector3(-.118f, .118f, -.028f), Vector3.one * .020f, "#ff9fb4", "#ffd7c9", 0, 1, 8); face = c.Made("little fox head");
            c = new Wild.Clay(); c.Turn(new[] { .034f, .02f, .030f, -.05f, .026f, -.10f }, 8, Matrix4x4.identity, cream, milk); c.Turn(new[] { .028f, -.085f, .027f, -.12f, .024f, -.135f }, 8, Matrix4x4.identity, deep, moss); c.Ball(new Vector3(0, -.138f, .010f), new Vector3(.032f, .018f, .040f), deep, moss, 0, 1, 9); leg = c.Made("little fox leg");
            c = new Wild.Clay(); c.Turn(new[] { .010f, 0, .024f, .04f, .036f, .10f, .040f, .165f, .037f, .20f }, 9, Matrix4x4.identity, cream, milk); c.Ball(new Vector3(0, .195f, 0), new Vector3(.037f, .018f, .037f), milk, null, 0, 1, 9); tail = c.Made("little fox tail");
            for (int i = 0; i < 9; i++) { c = new Wild.Clay(); c.Turn(new[] { .038f, -.01f, .044f, .045f, .042f, .085f }, 9, Matrix4x4.identity, milk, milk); c.Turn(new[] { .042f, .085f, .036f, .13f, .021f, .175f, .001f, .215f }, 9, Matrix4x4.identity, "#fff0dc", Bloom[i]); tip[i] = c.Made("little fox tail " + i); }
        }
        static Transform Put(Mesh m, Transform up, Vector3 at) { var g = new GameObject(m.name); g.transform.SetParent(up, false); g.transform.localPosition = at; g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Mats.Actor; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g.transform; }

        public FoxBody()
        {
            if (!trunk || !tip[8]) Make(); root = new GameObject("Little fox").transform; root.localScale = Vector3.one * Size; body = Put(trunk, root, new Vector3(0, .225f, 0)); head = Put(face, body, new Vector3(0, .130f, .150f)); for (int i = 0; i < 4; i++) legs[i] = Put(leg, body, new Vector3(i % 2 == 0 ? -.058f : .058f, -.070f, i < 2 ? .095f : -.095f)); for (int i = 0; i < 9; i++) { tails[i] = Put(tail, body, new Vector3((i - 4) * .010f, .030f, -.135f)); ends[i] = Put(tip[i], tails[i], new Vector3(0, .190f, 0)); }
        }
        public Transform Root { get { return root; } }
        /// v: how fast it runs; look: where its head turns, seen from the body, -1 to 1; glow: 0 to 1, how much its light is out
        public void Set(Vector3 at, float yaw, float v, float look, float glow, float dt)
        {
            if (!root) return; clock += dt; if (!begun) { begun = true; turnWas = yaw; last = at; } bool runs = v > .25f; step += dt * (runs ? 6 + v * 1.7f : 0); sit = Mathf.MoveTowards(sit, runs ? 0 : 1, dt * (runs ? 6 : 1.1f)); float s = sit * sit * (3 - 2 * sit), w = Mathf.Sin(step), hop = runs ? Mathf.Abs(w) * Mathf.Min(.06f, .02f + v * .008f) : 0, breath = Mathf.Sin(clock * 2.6f) * .006f;
            float bend = Mathf.DeltaAngle(turnWas * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg) / Mathf.Max(dt, .001f); turnWas = yaw; sway = Mathf.Lerp(sway, Mathf.Clamp(-bend * .12f, -38, 38), 1 - Mathf.Exp(-5 * dt)); float lag = Mathf.Clamp01(v / 6);
            root.position = at; root.rotation = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); body.localPosition = new Vector3(0, .225f + hop + breath - .035f * s, -.02f * s); body.localRotation = Quaternion.Euler(-26 * s + (runs ? w * 4 : 0), 0, runs ? Mathf.Sin(step * .5f) * 2 : 0);
            blink -= dt; if (blink < -.12f) blink = Random.Range(2f, 5f); head.localRotation = Quaternion.Euler(24 * s + (runs ? -w * 3 : 3 * Mathf.Sin(clock * 1.3f)), look * 42 * (runs ? .4f : 1), (runs ? 0 : 7 * Mathf.Sin(clock * .7f)) * s); head.localScale = new Vector3(1, blink < 0 ? .97f : 1, 1);
            for (int i = 0; i < 4; i++) { float q = runs ? Mathf.Sin(step + (i == 0 || i == 3 ? 0 : Mathf.PI)) * 38 : 0; legs[i].localRotation = Quaternion.Euler(q + (i < 2 ? 26 * s : -58 * s), 0, 0); }
            // the fan: wide and slow when it sits, drawn together behind it when it runs, a little wider when it shines
            for (int i = 0; i < 9; i++) { float k = (i - 4) / 4f, open = Mathf.Lerp(1, .45f, lag) * (1 + .12f * glow), wave = Mathf.Sin(clock * (runs ? 6 : 1.9f) - Mathf.Abs(k) * 1.1f + i * .7f), late = Mathf.Sin(clock * (runs ? 6 : 1.9f) - Mathf.Abs(k) * 1.1f + i * .7f - .9f); tails[i].localRotation = Quaternion.Euler(Mathf.Lerp(-34, -76, lag) + 26 * s - 10 * k * k + wave * (runs ? 6 : 3), sway * .6f, -k * 74 * open + wave * 5 + sway * .3f); ends[i].localRotation = Quaternion.Euler(-14 + 34 * (1 - lag) + late * (runs ? 12 : 9), 0, -k * 22 * open + late * 7 + sway * .5f); }
            Fx.Ring(new Vector3(at.x, at.y + .04f, at.z), 0, .30f * Size, new Color(.10f, .10f, .14f), .38f, 0, false); if (glow > .05f) { Fx.Dot(at + Vector3.up * .32f, .55f + .05f * Mathf.Sin(clock * 3), Fx.Gold, .22f * glow); if (Random.value < dt * 5 * glow) { Color c; ColorUtility.TryParseHtmlString(Bloom[Random.Range(0, 9)], out c); Fx.Bits(at + new Vector3(Random.Range(-.2f, .2f), .45f, Random.Range(-.2f, .2f)), 1, c, .5f, -1.2f, 1.1f, .03f); } } last = at;
        }
        public void Destroy() { if (root) Object.Destroy(root.gameObject); }
    }
}
