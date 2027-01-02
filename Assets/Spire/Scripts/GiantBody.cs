// Fishing with giants: what one sees of the fish (Felix, 31 December). A fish of the game's own (SpireData/fishing.bytes), made large, stretched and dyed:
// Dame Sallow from the reed carp, Hesper the Long from the copper eel, the Mere-Bell from the bell bream. ONE stiff mesh, one object, no bones: it swims,
// rolls, rears and slides as a whole. To be modelled better later: a body of its own for each with a spine that bends, fins that move, a mouth that opens.
// The rules are in GiantCore.cs, the game around it in Giants.cs, the fish as an enemy on the bank in GiantFoe.cs.
using UnityEngine;

namespace SpireTest
{
    public class GiantBody
    {
        static readonly string[] From = { "reedcarp", "coppereel", "bellbream" }; static readonly Mesh[] made = new Mesh[3];
        // how wide, high and long it is made, in parts of the length it should have; and its colour: the back, the belly, how much of the fish's own colour stays
        static readonly Vector3[] Stretch = { new Vector3(1.05f, 1, 1), new Vector3(.62f, .7f, 1.55f), new Vector3(.95f, 1.18f, .92f) };
        static readonly Color32[] Back = { new Color32(150, 128, 62, 0), new Color32(38, 58, 52, 0), new Color32(58, 74, 104, 0) }, Belly = { new Color32(246, 226, 160, 0), new Color32(176, 120, 72, 0), new Color32(206, 216, 228, 0) };
        public static void Reset() { for (int i = 0; i < made.Length; i++) made[i] = null; }
        static Mesh Shape(int kind)
        {
            if (made[kind]) return made[kind]; var src = Angler.Shape(From[kind]); if (!src) return null; var m = Object.Instantiate(src); m.name = "giant " + From[kind]; var P = m.vertices; var C = m.colors32; float lo = 1e9f, hi = -1e9f; foreach (var p in P) { if (p.y < lo) lo = p.y; if (p.y > hi) hi = p.y; }
            for (int i = 0; i < C.Length && i < P.Length; i++) { float k = Mathf.InverseLerp(lo, hi, P[i].y); k = k * k * (3 - 2 * k); var dye = Color32.Lerp(Belly[kind], Back[kind], k); C[i] = Color32.Lerp(C[i], dye, .72f); C[i].a = 0; } m.colors32 = C; return made[kind] = m;
        }

        readonly GameObject g; readonly Transform t; public readonly int Kind; public readonly float Long, High, Wide; /// in metres
        public Vector3 Pos; public float Yaw; /// radians, where the head points
        float side, swell, spray; Vector3 was; bool has;
        public GiantBody(int kind, int cm)
        {
            Kind = Mathf.Clamp(kind, 0, 2); var m = Shape(Kind); g = new GameObject("Giant fish"); t = g.transform; g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Actor;
            var b = m ? m.bounds.size : new Vector3(.45f, .6f, 1.1f); float z = cm / 100f / Mathf.Max(.2f, b.z) / Stretch[Kind].z; var s = new Vector3(z * Stretch[Kind].x, z * Stretch[Kind].y, z * Stretch[Kind].z); t.localScale = s; Long = b.z * s.z; High = b.y * s.y; Wide = b.x * s.x; side = Random.value * 6.28f;
        }
        public bool Gone { get { return !g; } }
        public void Destroy() { if (g) Object.Destroy(g); }
        public Vector3 Head { get { return Pos + new Vector3(Mathf.Sin(Yaw), 0, Mathf.Cos(Yaw)) * Long * .45f; } }
        /// as it is: the middle, where the head points, head up (degrees, minus is up), rolled on its side (degrees)
        public void Place(Vector3 mid, float yaw, float pitch, float roll) { Pos = mid; Yaw = yaw; if (!g) return; t.SetPositionAndRotation(mid, Quaternion.Euler(pitch, yaw * Mathf.Rad2Deg, roll)); }

        /// on the line: spot is where it was hooked, shore where the angler stands, line 0 at the bank to 1 far out. surge: it pulls just now
        public void Swim(Vector3 spot, Vector3 shore, float line, bool surge, float dt)
        {
            var to = shore - spot; to.y = 0; float D = to.magnitude; if (D < .1f) { to = Vector3.forward; D = 1; } to /= D; var across = new Vector3(to.z, 0, -to.x); side += dt * (surge ? 1.5f : .75f); swell = Mathf.MoveTowards(swell, surge ? 1 : 0, dt * 2.2f);
            float near = Mathf.Clamp01(1 - line) * Mathf.Max(0, D - Mathf.Max(4.5f, Long * .6f + 2)), wide = Mathf.Min(3.2f, 1.2f + Long * .3f); var p = spot + to * (near - 3 * line) + across * Mathf.Sin(side) * wide; p.y = spot.y - High * (.30f - .16f * swell) + .05f * Mathf.Sin(side * 2.3f);
            float yaw = Yaw; if (has) { var v = p - was; v.y = 0; if (v.sqrMagnitude > 1e-6f) { float want = Mathf.Atan2(v.x, v.z); if (surge) want = Mathf.Atan2(-to.x, -to.z) + .5f * Mathf.Cos(side); yaw += Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, want * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-2.5f * dt)); } } else yaw = Mathf.Atan2(across.x, across.z);
            was = p; has = true; Place(p, yaw, surge ? 4 : 0, 7 * Mathf.Sin(side * 1.7f));
            // the water it throws up: a few drops where the back cuts the surface
            spray -= dt; if (spray <= 0) { spray = surge ? .09f : .3f; var q = Pos + new Vector3(Random.Range(-.5f, .5f) * Long * .5f, 0, Random.Range(-.5f, .5f) * Long * .5f); q.y = spot.y + .05f; Fx.Bits(q, surge ? 3 : 1, new Color(.8f, .95f, 1), surge ? 3.2f : 1.4f, 8, .5f, .05f); }
        }
        /// the water swells over it: once at every beat
        public void Swell(Vector3 spot, float k) { var p = new Vector3(Pos.x, spot.y + .05f, Pos.z); float R = Mathf.Max(1.5f, Long * .45f) * k; Fx.Add(.9f, u => Fx.Ring(p, R * u, R * u + .08f, new Color(.8f, .97f, 1), .08f * (1 - u), .7f * (1 - u))); Fx.Bits(p, 6, new Color(.75f, .95f, 1), 2.8f * k, 9, .5f, .05f); }
        /// it goes down: k 0 as it was to 1 gone
        public void Sink(float waterY, float k, float dt) { var p = Pos; p.y = Mathf.Lerp(p.y, waterY - High * 1.3f, 1 - Mathf.Exp(-2 * dt)); Place(p, Yaw + dt * .6f, 18 * k, 0); if (k > .98f && g && g.activeSelf) g.SetActive(false); }
    }
}
