// The glowing seal of the great gate. By Hugo, for Owen (30 December): "Bug when the main gate opens".
// Its thin lines lie a metre before the hinges of the leaves. They were cut in two and turned with the leaves, so that they hung in the air a metre beside them. Now the seal is a thing of its own that does not turn:
// it lights up and goes out from the middle to the sides as the gate begins to open (0.6 seconds), is not drawn at all while the gate is open, and comes back when the gate has fallen shut.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public partial class Isle
    {
        MeshRenderer seal; Material sealMat; float sealOut; static readonly int SealOut = Shader.PropertyToID("_Out");
        /// a corner of the seal: all that lies before the leaves and their bands (asked only for what lies in the gateway, In_)
        static bool Sealed(Vector3 p) { return p.z > -63.1f; }
        /// the raised portcullis, by its two greys: it stays where it is. What else lies as deep (the white towers of the two crests) belongs to the leaves
        static bool Grille(Color32 c) { return Near_(c, 201, 210, 216) || Near_(c, 77, 90, 99); }
        static bool Near_(Color32 c, int r, int g, int b) { return Mathf.Abs(c.r - r) < 7 && Mathf.Abs(c.g - g) < 7 && Mathf.Abs(c.b - b) < 7; }
        void Seal(List<int> T, Vector3[] P, Vector3[] N, Color32[] C, Transform up, Material paint)
        {
            if (T.Count == 0) return; var id = new Dictionary<int, int>(); var p = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>(); foreach (int i in T) { int k; if (!id.TryGetValue(i, out k)) { id[i] = k = p.Count; p.Add(P[i]); n.Add(N[i]); c.Add(C[i]); } t.Add(k); }
            var m = new Mesh { name = "Seal of the gate" }; m.SetVertices(p); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); made.Add(m); var g = new GameObject("Seal of the gate"); g.transform.SetParent(up, false); g.AddComponent<MeshFilter>().sharedMesh = m; seal = g.AddComponent<MeshRenderer>(); seal.shadowCastingMode = ShadowCastingMode.Off; seal.receiveShadows = false;
            var s = Resources.Load<Shader>("SpireShaders/SpireSeal"); if (s && s.isSupported) { sealMat = new Material(s) { name = "Seal of the gate" }; made.Add(sealMat); } seal.sharedMaterial = sealMat ? sealMat : paint; sealOut = 0;
        }
        /// moving: the gate is open, or on its way
        void SealTick(bool moving, float dt)
        {
            if (!seal) return; float was = sealOut; sealOut = Mathf.MoveTowards(sealOut, moving ? 1 : 0, dt / .6f); if (was == sealOut) return; seal.enabled = sealMat ? sealOut < 1 : sealOut <= 0; if (sealMat) sealMat.SetFloat(SealOut, sealOut);
        }
    }
}
