// The fields of Floor One: wheat, barley and young green corn as real plants, thousands of them. Near ones have every grain, those far away are a few corners each.
// SpireIsle/crops.bytes: five kinds (then the stubble of a mown field and the reeds of the lake) in three grades, then where they stand.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public partial class Isle
    {
        public static float CropNear = 9, CropMid = 40, CropFar = 620; Kind[] crop, shadeOf; readonly List<Cell> fields = new List<Cell>(); Material cropMat; static readonly int cropHero = Shader.PropertyToID("_CropHero"); public int crops;
        void Crops()
        {
            var d = File("crops"); int o = 4, n = BitConverter.ToInt32(d, 0); cropMat = Mat("SpireCrop"); cropMat.enableInstancing = true; cropMat.SetFloat("_Leaf", 0); cropMat.SetFloat("_Cull", (float)CullMode.Off); cropMat.SetFloat("_Wind", .085f); cropMat.SetTexture("_MainTex", Texture2D.whiteTexture);
            crop = new Kind[n * 3]; for (int i = 0; i < crop.Length; i++) crop[i] = new Kind { mesh = TreeMesh(d, ref o), a = cropMat, shade = ShadowCastingMode.Off };
            shadeOf = new Kind[n]; for (int i = 0; i < n; i++) shadeOf[i] = new Kind { mesh = crop[i * 3 + 2].mesh, a = cropMat, shade = ShadowCastingMode.ShadowsOnly };
            crops = BitConverter.ToInt32(d, o); o += 4; var by = new Dictionary<int, List<int>>(); for (int i = 0; i < crops; i++) { int k = Mathf.FloorToInt((BitConverter.ToSingle(d, o + i * 24) - X0) / 16) + 1000 * Mathf.FloorToInt((BitConverter.ToSingle(d, o + 8 + i * 24) - Z0) / 16); List<int> l; if (!by.TryGetValue(k, out l)) by[k] = l = new List<int>(); l.Add(i); }
            foreach (var l in by.Values)
            {
                var c = new Cell { m = new Matrix4x4[l.Count], at = new Vector3[l.Count], kind = new int[l.Count] }; for (int i = 0; i < l.Count; i++) { int e = o + l[i] * 24; var p = new Vector3(BitConverter.ToSingle(d, e), BitConverter.ToSingle(d, e + 4), BitConverter.ToSingle(d, e + 8)); float h = BitConverter.ToSingle(d, e + 12); c.m[i] = Matrix4x4.TRS(p, Quaternion.Euler(0, BitConverter.ToSingle(d, e + 16) * Mathf.Rad2Deg, 0), new Vector3(1.05f, h, 1.05f)); c.at[i] = p; c.kind[i] = (int)BitConverter.ToSingle(d, e + 20); var b = new Bounds(p + Vector3.up * .7f, new Vector3(1.6f, 1.6f, 1.6f)); if (i == 0) c.box = b; else c.box.Encapsulate(b); } fields.Add(c);
            }
        }
        void DrawCrops(Camera cam)
        {
            if (crop == null) return; var eye = cam.transform.position; var H = Fight.P; cropMat.SetVector(cropHero, H != null && H.rig != null && H.rig.root ? (Vector4)H.rig.root.position : new Vector4(0, -999, 0, 0));
            foreach (var c in fields)
            {
                float cd = Mathf.Sqrt(c.box.SqrDistance(eye)); if (cd > CropFar || cd > 14 && !GeometryUtility.TestPlanesAABB(planes, c.box)) continue;
                // far off every second, then every third plant stands for its neighbours and is broader for it
                int step = cd > 230 ? 3 : cd > 105 ? 2 : 1; for (int i = 0; i < c.m.Length; i += step)
                {
                    int l = 2; if (cd < CropMid) { float D = (eye - c.at[i]).magnitude; l = D < CropNear ? 0 : D < CropMid ? 1 : 2; } if (c.kind[i] == 3 && cd > 90) continue; if (cd < CropMid) shadeOf[c.kind[i]].Add(ref c.m[i]); var q = crop[c.kind[i] * 3 + l]; if (step == 1) { q.Add(ref c.m[i]); continue; }
                    var m = c.m[i]; float g = step == 2 ? 1.45f : 1.9f; m.m00 *= g; m.m02 *= g; m.m20 *= g; m.m22 *= g; q.Add(ref m);
                }
            }
            Draw(crop, eye); Draw(shadeOf, eye);
        }
    }
}
