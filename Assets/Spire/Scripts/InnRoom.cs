// The inside of the Gilded Lute, as good as the rooms behind the shop doors (Owen, 30 December: "The tavern needs to be just like the other buildings"). By Terry.
// SpireRooms/lute is the same room as the city model has (city_42), every table and step in its place, but with the light of its lamps, windows and fire baked in, frames and sills at the windows, and drawn like the shops (Spire/Room).
// It is read beside the game. Until it is ready, or if the file is missing, the room of the city model stands there as before.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public static partial class Inn
    {
        class Laid { public RoomD d; public byte[] v; public int[] i; public int n; } static Task<Laid> laying; static Mesh laid; static MaterialPropertyBlock own; static RoomD room; static Renderer roomR; static bool lampsOn; static float ember;
        static readonly int Fire_ = Shader.PropertyToID("_SpireRoomFire"), Hero_ = Shader.PropertyToID("_SpireRoomHero"); static readonly Vector4[] LampP = new Vector4[8], LampC = new Vector4[8];
        static readonly VertexAttributeDescriptor[] Row = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4) };
        // the city is built anew: the old room goes with it
        static void Lay()
        {
            if (laid) UnityEngine.Object.Destroy(laid); laid = null; roomR = null; room = null; laying = null; var t = Resources.Load<TextAsset>("SpireRooms/lute"); if (!t || !Mats.Get("SpireRoom")) return; var z = t.bytes; Resources.UnloadAsset(t); laying = Task.Run(() => Read(z));
        }
        // the same file as those of the shops (Inside.cs), with one part
        static Laid Read(byte[] z)
        {
            byte[] b; using (var o = new MemoryStream(z.Length * 3)) { using (var g = new GZipStream(new MemoryStream(z), CompressionMode.Decompress)) g.CopyTo(o); b = o.ToArray(); }
            int hl = BitConverter.ToInt32(b, 0), at = 8 + hl; var q = new Laid { d = JsonUtility.FromJson<RoomD>(Encoding.UTF8.GetString(b, 8, hl)), n = BitConverter.ToInt32(b, at) }; int n = q.n, ni = BitConverter.ToInt32(b, at + 4), P = at + 8, No = P + n * 12, C = No + n * 4, L = C + n * 4, G = L + n * 4, X = G + (n + 3) / 4 * 4; q.v = new byte[n * 28]; q.i = new int[ni];
            for (int i = 0; i < n; i++) { int o = i * 28; Buffer.BlockCopy(b, P + i * 12, q.v, o, 12); Buffer.BlockCopy(b, No + i * 4, q.v, o + 12, 4); Buffer.BlockCopy(b, C + i * 4, q.v, o + 16, 4); Buffer.BlockCopy(b, L + i * 4, q.v, o + 20, 4); q.v[o + 24] = b[G + i]; } Buffer.BlockCopy(b, X, q.i, 0, ni * 4); return q;
        }
        // the plan of the room: x to the left of whoever comes in is less, z into the house from the front wall
        static Vector3 InRoom(float x, float z, float y) { return World(-x, Dz - z, y); }
        // called before the room is shown or hidden
        static void Lit(float dt)
        {
            if (laying != null && laying.IsCompleted)
            {
                var t = laying; laying = null; if (t.IsFaulted || !up) { if (t.IsFaulted) Debug.LogWarning("Spire: the room of the Gilded Lute could not be read, the one of the city stays. " + t.Exception.GetBaseException().Message); return; }
                var q = t.Result; laid = new Mesh { name = "The Gilded Lute, inside", indexFormat = IndexFormat.UInt32 }; laid.SetVertexBufferParams(q.n, Row); laid.SetVertexBufferData(q.v, 0, 0, q.v.Length, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices); laid.SetIndices(q.i, MeshTopology.Triangles, 0, true); laid.RecalculateBounds(); room = q.d;
                var g = Put("Inside of the Gilded Lute", laid, up, Mats.Get("SpireRoom")); g.transform.localPosition = new Vector3(0, 0, Far - Dz); roomR = g.GetComponent<Renderer>(); roomR.shadowCastingMode = ShadowCastingMode.TwoSided; roomR.receiveShadows = false; foreach (var r in inner) if (r) r.enabled = false; inner.Clear(); inner.Add(roomR); roomR.enabled = false;
                // what the shops tell all rooms at once is told to this one alone, so that a shop that is made ready next door does not change it
                own = new MaterialPropertyBlock(); own.SetVector("_SpireDoorS", Vector4.zero); own.SetFloat("_SpireRoomLive", 0); own.SetVector("_SpireDecorY", Vector4.zero); own.SetFloat("_SpireCaveN", 0); var f = InRoom(room.hearth[0], room.hearth[2], .5f + room.hearth[1]); own.SetVector(Fire_, f); own.SetVector(Hero_, Vector4.zero); roomR.SetPropertyBlock(own);
            }
            if (!roomR) return; bool inside = me_ && Game.Now == Mode.City; var H = Fight.P; if (H != null && roomR.enabled) { own.SetVector(Hero_, new Vector4(H.pos.x, H.pos.y, H.pos.z, inside ? 1 : 0)); roomR.SetPropertyBlock(own); }
            // the people in it stand in the light of its lamps, as in the shops
            if (inside) { var D = room; int n = 0; for (int i = 0; i + 4 < D.lamps.Length && n < 8; i += 5) { LampP[n] = InRoom(D.lamps[i], D.lamps[i + 2], D.lamps[i + 1]); LampP[n].w = D.lamps[i + 3]; LampC[n++] = D.lamps[i + 4] > 0 ? new Vector4(1.1f, .62f, .30f) : new Vector4(.95f, .74f, .48f); } Shader.SetGlobalVectorArray("_SpireLampP", LampP); Shader.SetGlobalVectorArray("_SpireLampC", LampC); Shader.SetGlobalFloat("_SpireLampN", n); lampsOn = true; } else if (lampsOn) { lampsOn = false; Shader.SetGlobalFloat("_SpireLampN", 0); }
            if (inside && (ember -= dt) <= 0) { ember = .07f; Flame(); }
        }
        // small flames over the logs, the same as in the hearths of the shops
        static void Flame()
        {
            var D = room; float a = D.hearth[4], w = D.hearth[3] * .5f, u = UnityEngine.Random.Range(-w, w) * .62f, s = 1 - Mathf.Abs(u) / w * .6f, z0 = UnityEngine.Random.Range(-.08f, .08f); var p = InRoom(D.hearth[0] + Mathf.Cos(a) * u + Mathf.Sin(a) * z0, D.hearth[2] - Mathf.Sin(a) * u + Mathf.Cos(a) * z0, .22f + D.hearth[1]); float h = UnityEngine.Random.Range(.35f, .6f) * s, lean = UnityEngine.Random.Range(-.08f, .08f), sz = .13f * s;
            var hot = new Color(1, .78f, .34f); var red = new Color(1, .40f, .12f); Fx.Add(.42f, k => { var q = p + new Vector3(lean * k, h * k, 0); Fx.Dot(q, sz * (1.15f - k), Color.Lerp(hot, red, k), .85f * Mathf.Sin(Mathf.Min(1, k * 1.25f + .1f) * Mathf.PI) + .05f); });
        }
    }
}
