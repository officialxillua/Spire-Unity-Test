// The moving clouds of Floor One. Banks and streamers drift round the great tower and trail away down the wind, giants stand beyond the coast, and heaps with their scraps ride over the island, grow and melt away.
// Thin mist lies round the foot of the tower. Every heap is one box; the shader Spire/Heaps finds the cloud inside it. All of it follows from the time alone.
using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public class IsleHeaps : MonoBehaviour
    {
        // how many clouds there are (0 none, 1 all) and how fast they go (1 as meant, 0 still)
        public static float Amount = 1, Speed = 1;
        /// Otto 5/02, a test switch that is off: the clouds of the light quality (without the small billows) at any quality, so that "Measure the game" can say what they would save
        public static bool Light;

        // the shapes in clouds.bytes: 0, 1 towering heaps; 2, 3 great banks; 4, 5 heaps of middle size; 6, 7 streamers; 8 torn scraps. All of them trail away towards their own x
        struct Heap { public Vector3 p; public float size, yaw, melt, thick, torn, rough, seed, haze; public int shape; public bool flip; }
        // a cloud that goes round the tower: height, size in metres, where it starts, way round in a second (radians), how far out it lies, how far its tail swings out (degrees), shape
        struct Round { public float y, size, a, turn, off, swing; public int shape; public Round(float y, float size, float a, float turn, float off, float swing, int shape) { this.y = y; this.size = size; this.a = a; this.turn = turn; this.off = off; this.swing = swing; this.shape = shape; } }
        // unevenly set on purpose: a bank and its company, then clear air, then again
        static readonly Round[] rounds =
        {
            new Round(205, 120, 2.6f, .0060f, 20, 16, 6),
            new Round(335, 250, 1.1f, .0050f, 70, 24, 2), new Round(300, 150, 3.9f, .0056f, 36, 20, 7), new Round(385, 120, 5.3f, .0064f, 110, 30, 4),
            new Round(520, 135, 2.0f, -.0062f, 26, 18, 6),
            new Round(655, 225, 4.6f, -.0054f, 62, 26, 3), new Round(620, 140, 1.4f, -.0060f, 40, 18, 7), new Round(715, 105, 2.9f, -.0068f, 120, 30, 5),
            new Round(860, 125, .4f, .0066f, 24, 18, 7),
            new Round(1010, 205, 3.2f, .0060f, 54, 26, 2), new Round(1065, 125, 5.8f, .0070f, 30, 20, 6),
            new Round(1250, 110, 2.2f, -.0070f, 22, 18, 7),
            new Round(1420, 170, 5.0f, -.0064f, 40, 26, 3), new Round(1470, 110, 1.8f, -.0074f, 26, 20, 6),
            // only the new, higher tower has these four
            new Round(1760, 150, .9f, .0066f, 30, 24, 2), new Round(1890, 95, 3.9f, .0074f, 24, 20, 7), new Round(2230, 130, 2.7f, -.0070f, 30, 24, 3), new Round(2480, 90, 5.4f, .0076f, 24, 18, 6)
        };
        const float AxisX = 0, AxisZ = -864, MidZ = -661, WindX = .882f, WindZ = .471f, WindYaw = -28.1f; const int Giants = 13, Drifters = 13, Foot = 9, Max = 160;
        // the breadth of the tower every 100 m of its height
        static readonly float[] wall = { 150, 142, 124, 120, 109, 103, 95, 88, 65, 63, 66, 52, 50, 54, 42, 40, 38, 37, 41, 30 };
        const float Gone = .34f; // melted this far nothing is left of a heap

        Material behind, before, mist; Mesh box; Texture3D vol, bil; MaterialPropertyBlock[] props; float clock, lastSpeed = 1, shift; int count;
        readonly Heap[] heaps = new Heap[Max]; readonly float[] key = new float[Max]; readonly int[] order = new int[Max]; readonly Matrix4x4[] M = new Matrix4x4[Max]; readonly Vector4[] one = new Vector4[Max], two = new Vector4[Max];

        public static IsleHeaps Build(Transform up)
        {
            var s = Resources.Load<Shader>("SpireShaders/SpireHeaps"); var t = Resources.Load<TextAsset>("SpireIsle/clouds"); if (!s || !s.isSupported || !t || !SystemInfo.supports3DTextures) { Debug.LogWarning("Clouds: shader or shapes are missing"); return null; }
            var g = new GameObject("Drifting clouds"); g.transform.SetParent(up, false); var h = g.AddComponent<IsleHeaps>(); h.Read(t.bytes, s); Resources.UnloadAsset(t); return h;
        }

        // the shapes: five whole numbers (breadth, height, depth, shapes, side of the billows), then 16 bit distance and openness, then 16 bit billows
        void Read(byte[] d, Shader s)
        {
            int x = BitConverter.ToInt32(d, 0), y = BitConverter.ToInt32(d, 4), z = BitConverter.ToInt32(d, 8), k = BitConverter.ToInt32(d, 12), b = BitConverter.ToInt32(d, 16);
            var a = new ushort[x * y * z * k * 2]; Buffer.BlockCopy(d, 20, a, 0, a.Length * 2); vol = new Texture3D(x, y, z * k, TextureFormat.RG32, false) { name = "Cloud shapes", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; vol.SetPixelData(a, 0); vol.Apply(false, true);
            var c = new ushort[b * b * b]; Buffer.BlockCopy(d, 20 + a.Length * 2, c, 0, c.Length * 2); bil = new Texture3D(b, b, b, TextureFormat.R16, false) { name = "Cloud billows", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; bil.SetPixelData(c, 0); bil.Apply(false, true);
            var half = new Vector3(.5f * x / y, .5f, .5f * z / y); behind = Mat(s, half, k, z, 2999, 1); before = Mat(s, half, k, z, 3003, 1); mist = Mat(s, half, k, z, 3004, 0); props = new[] { new MaterialPropertyBlock(), new MaterialPropertyBlock(), new MaterialPropertyBlock() };
            var P = new Vector3[8]; for (int i = 0; i < 8; i++) P[i] = new Vector3((i & 1) == 0 ? -half.x : half.x, (i & 2) == 0 ? -half.y : half.y, (i & 4) == 0 ? -half.z : half.z);
            box = new Mesh { name = "Cloud box" }; box.vertices = P; box.triangles = new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7 }; box.RecalculateBounds(); box.UploadMeshData(true);
        }
        Material Mat(Shader s, Vector3 half, int k, int z, int queue, float depth)
        {
            var m = new Material(s) { name = "Clouds " + queue, enableInstancing = true, renderQueue = queue }; m.SetTexture("_Vol", vol); m.SetTexture("_Bil", bil); m.SetVector("_Box", new Vector4(half.x, half.z, k, .5f / z)); m.SetFloat("_Zw", depth); return m;
        }

        static float Rnd(float a, float b) { float s = Mathf.Sin(a * 127.1f + b * 311.7f + 1.7f) * 43758.547f; return s - Mathf.Floor(s); }
        static float Step(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static float Wall(float y) { var wall = GreatTower.On ? GreatTower.Breadth : IsleHeaps.wall; float t = Mathf.Clamp(y / 100, 0, wall.Length - 1.001f); int i = (int)t; return Mathf.Lerp(wall[i], wall[i + 1], t - i); }
        // rank: with a smaller Amount the heaps of a high rank melt first
        void Put(Heap h, float rank) { float k = Mathf.Clamp01((Amount * 1.2f - rank) / .2f); h.melt = Mathf.Lerp(Gone, h.melt, k); h.thick *= Step(Gone * .78f, Gone * .42f, h.melt); if (h.thick < .01f || count >= Max) return; heaps[count++] = h; }

        // small scraps that belong to a great cloud: they float beside and behind it, on a slow way of their own
        void Scraps(Heap h, int n, float key, float rank, float t)
        {
            float a = h.yaw * Mathf.Deg2Rad; for (int i = 0; i < n; i++)
            {
                float r1 = Rnd(key, i + 7), r2 = Rnd(key, i + 27), r3 = Rnd(key, i + 47), x = h.size * Mathf.Lerp(-.75f, 1.45f, (i + r1) / n), z = h.size * (r2 - .5f) * 1.35f, w = .5f + .5f * Mathf.Sin(t * (.012f + .010f * r3) + r1 * 6.28f), s = h.size * Mathf.Lerp(.20f, .42f, r3 * r3);
                Put(new Heap { p = h.p + new Vector3(Mathf.Cos(a) * x + Mathf.Sin(a) * z, h.size * (-.20f + .34f * r3) + Mathf.Sin(t * .02f + r2 * 6.28f) * 4, -Mathf.Sin(a) * x + Mathf.Cos(a) * z), size = s, yaw = h.yaw + (r2 - .5f) * 40, melt = Mathf.Max(h.melt, Gone * .24f * w), thick = h.thick * Step(.80f, .35f, w * w), torn = 1.35f, rough = 1.15f, seed = h.seed + i * 1.77f + 3, shape = r1 < .42f ? 8 : r1 < .72f ? 7 : 4, flip = r2 > .5f }, rank);
            }
        }

        // where every heap is at a time
        void Place(float t)
        {
            count = 0;
            for (int i = 0; i < (GreatTower.On ? rounds.Length : rounds.Length - 4); i++)
            {
                // (front: towards the gate of the city the clouds are smaller, so that the tower stays in sight) the way round is no circle: the wind carries it far out on its own side of the tower, and there the cloud is drawn out
                var B = rounds[i]; float r1 = Rnd(i, 3), a = B.a + t * B.turn, lee = .5f + .5f * (Mathf.Sin(a) * WindX + Mathf.Cos(a) * WindZ), y = B.y + Mathf.Sin(t * .019f + r1 * 6.28f) * 9, front = Step(.35f, .90f, Mathf.Cos(a)), size = B.size * (.90f + .20f * lee) * (1 - (B.size > 160 ? .42f : .15f) * front), r = Wall(y) + B.off + size * .16f + lee * lee * (40 + size * .50f);
                float w = .5f + .5f * Mathf.Sin(t * .0085f + i * 2.4f), swing = B.swing + 26 * lee, yaw = B.turn > 0 ? a * Mathf.Rad2Deg + 180 + swing : a * Mathf.Rad2Deg - swing;
                var h = new Heap { p = new Vector3(AxisX + Mathf.Sin(a) * r, y, AxisZ + Mathf.Cos(a) * r), size = size, yaw = yaw, melt = Gone * (.03f + .27f * w * w), thick = 1, torn = 1, rough = 1, seed = i * 3.7f, shape = B.shape, flip = r1 > .5f }; Put(h, r1 * .9f); if (B.size > 160) Scraps(h, 3, i + 300, r1 * .7f, t);
            }
            // the giants: they stand beyond the coast and frame the island, and wander round it once in some hours
            for (int i = 0; i < Giants; i++)
            {
                float r1 = Rnd(i, 61), r2 = Rnd(i, 62), r3 = Rnd(i, 63), a = (i + (r1 - .5f) * .7f) / Giants * 6.2832f + t * .00075f, w = .5f + .5f * Mathf.Sin(t * .0052f + r2 * 6.28f), size = Mathf.Lerp(360, 640, i % 3 == 0 ? .60f + .40f * r2 : .60f * r2), r = 1180 + size * .40f + 230 * r3;
                var h = new Heap { p = new Vector3(Mathf.Sin(a) * r * .97f, 110 + size * .34f + 170 * r3 * r1, MidZ + Mathf.Cos(a) * r * 1.08f), size = size, yaw = a * Mathf.Rad2Deg + (r1 > .5f ? 180 : 0) + (r3 - .5f) * 40, melt = Gone * (.02f + .30f * w), thick = 1, torn = .9f, rough = .92f, seed = i * 2.9f + 20, shape = i % 3 == 0 ? (i / 3) % 2 : i % 3 == 1 ? 2 + (i / 3) % 2 : 3 - (i / 3) % 2, flip = r2 > .5f }; Put(h, r3 * .6f); Scraps(h, 2, i + 400, r3 * .6f, t);
            }
            // the clouds on the wind over the island: each has a life of some minutes, in which it grows, drifts and melts; then it begins again elsewhere. Every fourth is a great bank, high up
            for (int i = 0; i < Drifters; i++)
            {
                bool great = i % 4 == 0; float life = 420 + 260 * Rnd(i, 71), l = t / life + Rnd(i, 72), turn = Mathf.Floor(l), age = l - turn; turn = Mathf.Repeat(turn, 997); float q = Rnd(i, turn + 80), size = great ? Mathf.Lerp(300, 420, q) : Mathf.Lerp(110, 230, q), y = great ? 540 + 170 * Rnd(i, turn + 81) : Mathf.Lerp(370, 600, Rnd(i, turn + 81)), fast = 3.4f + (y - 290) * .006f;
                var p = new Vector3(Mathf.Lerp(-1350, 1350, (i + Rnd(i, turn + 82)) / Drifters), y, Mathf.Lerp(-1900, 700, Rnd(i, turn + 83))) + new Vector3(WindX, 0, WindZ) * (fast * life * (age - .5f));
                // near the tower, and on the line from the gate of the city to it, the air stays clear: there they melt
                float dx = p.x - AxisX, dz = p.z - Mathf.Clamp(p.z, AxisZ, -60), d = Mathf.Sqrt(dx * dx + dz * dz), clear = Step(150 + size * .55f, 330 + size * .95f, d), melt = Gone * (1 - .97f * Step(0, .30f, age) * Step(1, .66f, age) * clear);
                var h = new Heap { p = p, size = size * (.82f + .18f * Step(0, .5f, age)), yaw = WindYaw + (q - .5f) * 36, melt = melt, thick = Step(0, .03f, age) * Step(1, .97f, age), torn = 1.1f, rough = 1, seed = i * 2.17f + turn * .73f, shape = great ? 2 + (i / 4 + (int)turn) % 2 : 4 + (i + (int)turn) % 4, flip = q > .5f }; Put(h, Rnd(i, 85) * .98f); Scraps(h, great ? 4 : 2, i * 31 + turn + 500, Rnd(i, 85) * .98f, t);
            }
            solid = count;
            // mist round the foot of the tower
            for (int i = 0; i < Foot; i++) { float r1 = Rnd(i, 91), a = (i + r1 * .5f) / Foot * 6.2832f - t * .006f, r = 196 + 34 * r1, w = .5f + .5f * Mathf.Sin(t * .031f + i * 2.4f); Put(new Heap { p = new Vector3(AxisX + Mathf.Sin(a) * r, 40 + 14 * r1, AxisZ + Mathf.Cos(a) * r), size = 74 + 26 * r1, yaw = a * Mathf.Rad2Deg, melt = Gone * .22f * w, thick = .20f + .22f * w, torn = 2.2f, rough = .7f, haze = .45f, seed = i * 1.9f + 50, shape = 7, flip = r1 > .5f }, r1); }
        }
        // seen from high up the clouds between the eye and the island thin out, so that they frame it and do not hide it
        void Open(Vector3 eye)
        {
            float far = Mathf.Sqrt(eye.x * eye.x + (eye.z - MidZ) * (eye.z - MidZ)), on = Mathf.Max(Step(110, 300, eye.y), Step(1150, 1500, far)); if (on <= 0) return; var way = new Vector3(0, 60, -700) - eye; float all = way.sqrMagnitude;
            for (int i = 0; i < solid; i++)
            {
                var h = heaps[i]; float dx = h.p.x - AxisX, dz = h.p.z - AxisZ; if (dx * dx + dz * dz < 330 * 330) continue; var to = h.p - eye; float f = Mathf.Clamp((to.x * way.x + to.y * way.y + to.z * way.z) / all, 0, 1), side = Mathf.Sqrt((to - way * f).sqrMagnitude), wide = h.size * .85f + 420 * f;
                h.melt = Mathf.Lerp(h.melt, Mathf.Max(h.melt, Gone), on * Step(1, .82f, f) * Step(wide * 1.45f, wide * .95f, side) * Step(330, 430, Mathf.Sqrt(dx * dx + dz * dz))); h.thick *= Step(Gone * .98f, Gone * .70f, h.melt); heaps[i] = h;
            }
        }
        int solid;

        void LateUpdate()
        {
            using var mark_ = Mark_.Heaps.Auto(); /* Otto 5/03: a mark for the profiler, nothing else */
            var C = Camera.main; if (!C || !box) return; float now = Time.time; if (Speed != lastSpeed) { shift += now * (lastSpeed - Speed); lastSpeed = Speed; } clock = now * Speed + shift;
            Place(clock); var eye = C.transform.position; Open(eye); float c = Mathf.Repeat(clock, 20000); behind.SetFloat("_Clock", c); before.SetFloat("_Clock", c); mist.SetFloat("_Clock", c); float few = Gfx.Slices < 2 || Light ? 1 : 0; /* the light quality: without the small billows */ behind.SetFloat("_Few", few); before.SetFloat("_Few", few); mist.SetFloat("_Few", few);
            // three groups: what stands behind the tower goes under its falls, what stands before it over them, the mist last. Each from the farthest to the nearest
            var to = new Vector2(AxisX - eye.x, AxisZ - eye.z); for (int g = 0; g < 3; g++)
            {
                int n = 0; for (int i = g == 2 ? solid : 0; i < (g == 2 ? count : solid); i++) { if (heaps[i].thick < .01f) continue; var p = heaps[i].p; bool past = (p.x - AxisX) * to.x + (p.z - AxisZ) * to.y > 0; if (g < 2 && past != (g == 0)) continue; key[n] = -(p - eye).sqrMagnitude; order[n++] = i; }
                if (n > 0) Draw(C, g == 0 ? behind : g == 1 ? before : mist, props[g], n);
            }
        }
        void Draw(Camera C, Material m, MaterialPropertyBlock pb, int n)
        {
            Array.Sort(key, order, 0, n); for (int i = 0; i < n; i++) { var h = heaps[order[i]]; M[i] = Matrix4x4.TRS(h.p, Quaternion.Euler(0, h.yaw, 0), new Vector3(h.size, h.size, h.size)); one[i] = new Vector4(h.shape, h.melt, h.seed, h.thick); two[i] = new Vector4(h.flip ? -1 : 1, h.torn, h.rough, h.haze); }
            pb.SetVectorArray("_One", one); pb.SetVectorArray("_Two", two); Graphics.RenderMeshInstanced(new RenderParams(m) { camera = C, matProps = pb, worldBounds = new Bounds(new Vector3(AxisX, 600, AxisZ), new Vector3(9000, 4000, 9000)), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }, box, 0, M, n);
        }
        void OnDestroy() { foreach (var o in new UnityEngine.Object[] { behind, before, mist, box, vol, bil }) if (o) Destroy(o); }
    }
}
