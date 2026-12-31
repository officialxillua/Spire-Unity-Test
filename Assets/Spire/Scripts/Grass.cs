// Thick grass on the lawns of the town: the ring round the square, the two gardens of the palace, the small park. Nowhere else.
// Resources/SpirePlants/grass.bytes lists every tuft in squares of 6 metres. Each frame the squares near the camera are drawn, one call each: close by with full tufts,
// further off with fewer and simpler ones, past Far not at all. It casts no shadows. Grass.Amount (0 to 1) thins it for slow machines, Grass.Far sets how far it reaches.
using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public class Grass : MonoBehaviour
    {
        public static float Amount = 1, Far = 46, Tall = .40f;
        class Square { public int first, count; public Bounds box; public MaterialPropertyBlock block; }
        Square[] squares; GraphicsBuffer tufts; Material mat; Mesh near, mid, far; Transform eye;

        static string next = "SpirePlants/grass"; string file; // another lawn with a file of its own
        public static void Lawn(GameObject g, string file) { next = file; g.AddComponent<Grass>(); next = "SpirePlants/grass"; }
        public static void City(Transform city) { if (city && !city.GetComponent<Grass>()) city.gameObject.AddComponent<Grass>(); }

        void OnEnable()
        {
            if (file == null) file = next; var t = Resources.Load<TextAsset>(file); var s = Resources.Load<Shader>("SpireShaders/SpireGrass"); if (!t || !s || !s.isSupported || !SystemInfo.supportsComputeShaders) { Debug.LogWarning("Spire: no thick grass here, " + (!t || !s ? "a file is missing" : "this graphics card cannot draw it")); return; }
            var d = t.bytes; if (BitConverter.ToInt32(d, 0) != 0x53415247) { Debug.LogError("Spire: grass.bytes is damaged"); return; } int n = BitConverter.ToInt32(d, 4), all = BitConverter.ToInt32(d, 8), o = 12;
            mat = new Material(s) { name = "Grass" }; tufts = new GraphicsBuffer(GraphicsBuffer.Target.Structured, all, 16); squares = new Square[n];
            for (int i = 0; i < n; i++, o += 32)
            {
                var q = squares[i] = new Square { first = BitConverter.ToInt32(d, o), count = BitConverter.ToInt32(d, o + 4), block = new MaterialPropertyBlock() }; Func<int, float> f = k => BitConverter.ToSingle(d, o + 8 + k * 4);
                q.box.SetMinMax(new Vector3(f(0) - .4f, f(1) - .1f, f(2) - .4f), new Vector3(f(3) + .4f, f(4) + .9f, f(5) + .4f)); q.block.SetBuffer("_Tufts", tufts); q.block.SetInt("_First", q.first); q.block.SetInt("_Count", q.count);
            }
            var raw = new uint[all * 4]; Buffer.BlockCopy(d, o, raw, 0, all * 16); /* none where a house has grown into the lawn */ if (Grow.Any) { uint deep = BitConverter.ToUInt32(BitConverter.GetBytes(-60f), 0); for (int i = 0; i < all; i++) if (Grow.On(BitConverter.ToSingle(d, o + i * 16), BitConverter.ToSingle(d, o + i * 16 + 8), .34f)) raw[i * 4 + 1] = deep; } if (Palace.On && file == "SpirePlants/grass") { uint deep = BitConverter.ToUInt32(BitConverter.GetBytes(-60f), 0); for (int i = 0; i < all; i++) if (Palace.Bald(BitConverter.ToSingle(d, o + i * 16), BitConverter.ToSingle(d, o + i * 16 + 8))) raw[i * 4 + 1] = deep; } if (StonePaths.On && file == "SpirePlants/grass") { uint deep = BitConverter.ToUInt32(BitConverter.GetBytes(-60f), 0); for (int i = 0; i < all; i++) if (StonePaths.Hit(BitConverter.ToSingle(d, o + i * 16), BitConverter.ToSingle(d, o + i * 16 + 8), .14f)) raw[i * 4 + 1] = deep; } if (BigHouses.On && file == "SpirePlants/grass") for (int i = 0; i < all; i++) { float x = BitConverter.ToSingle(d, o + i * 16), z = BitConverter.ToSingle(d, o + i * 16 + 8); if (BigHouses.Foot(x, z)) raw[i * 4 + 1] = BitConverter.ToUInt32(BitConverter.GetBytes(-60f), 0); else if (BigHouses.Tuft(ref x, ref z)) { raw[i * 4] = BitConverter.ToUInt32(BitConverter.GetBytes(x), 0); raw[i * 4 + 2] = BitConverter.ToUInt32(BitConverter.GetBytes(z), 0); } } tufts.SetData(raw); near = Tuft(12, 2, 3); mid = Tuft(7, 1, 5); far = Tuft(4, 1, 8);
        }
        void OnDisable() { tufts?.Dispose(); tufts = null; squares = null; foreach (var u in new UnityEngine.Object[] { mat, near, mid, far }) if (u) Destroy(u); }

        // a handful of blades. A corner carries: root and yaw of its blade; how far up, which side, chance, lean
        static Mesh Tuft(int blades, int parts, int seed)
        {
            var r = new System.Random(seed); int v = parts * 2 + 1, k = 0; var P = new Vector3[blades * v]; var U = new Vector4[blades * v]; var I = new int[blades * (parts * 2 - 1) * 3];
            for (int b = 0; b < blades; b++)
            {
                float a = b * 2.4f, q = .15f * Mathf.Sqrt((b + .5f) / blades), c = (float)r.NextDouble(), lean = (float)r.NextDouble(); var root = new Vector3(Mathf.Sin(a) * q, Mathf.Cos(a) * q, a + (float)(r.NextDouble() - .5) * 1.6f); int f = b * v;
                for (int i = 0; i < v; i++) { P[f + i] = root; U[f + i] = new Vector4(i == v - 1 ? 1 : (i / 2) / (float)parts, i == v - 1 ? 0 : i % 2 == 0 ? -1 : 1, c, lean); }
                for (int i = 0; i < parts; i++) { int e = f + i * 2; I[k++] = e; I[k++] = e + 1; I[k++] = e + 2; if (i < parts - 1) { I[k++] = e + 1; I[k++] = e + 3; I[k++] = e + 2; } }
            }
            var m = new Mesh { name = "Grass " + blades }; m.vertices = P; m.SetUVs(0, U); m.triangles = I; m.bounds = new Bounds(Vector3.zero, Vector3.one); m.UploadMeshData(true); return m;
        }

        void LateUpdate()
        {
            if (squares == null || Amount <= 0) return; if (!eye) { var c = Camera.main; if (!c) return; eye = c.transform; } var at = eye.position; var H = Fight.P;
            mat.SetVector("_GrassHero", H != null ? new Vector4(H.pos.x, H.pos.y + H.height, H.pos.z, .85f) : new Vector4(0, -99, 0, .1f));
            foreach (var q in squares)
            {
                float d = Mathf.Sqrt(q.box.SqrDistance(at)); if (d > Far) continue; int level = d < 11 ? 0 : d < 24 ? 1 : 2; float keep = Mathf.Lerp(1, .50f, Mathf.InverseLerp(16, Far, d)) * Amount;
                q.block.SetVector("_Grass", new Vector4(keep >= .999f ? 2 : keep, level == 0 ? .0135f : level == 1 ? .024f : .042f, Far, Tall));
                var p = new RenderParams(mat) { worldBounds = q.box, matProps = q.block, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = gameObject.layer };
                Graphics.RenderMeshPrimitives(p, level == 0 ? near : level == 1 ? mid : far, 0, Mathf.Clamp(Mathf.CeilToInt(q.count * keep), 1, q.count));
            }
        }
    }
}
