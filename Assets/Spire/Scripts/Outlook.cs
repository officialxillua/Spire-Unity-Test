// The windows of a room show the street outside (Owen, 30 December: in every shop and every house, now and later). The street itself is not drawn while one is in a room, and would cost too much;
// so SpireOut/v<number>.bytes holds the glass of a room and small round pictures of the city, taken from just outside it (panes/outlook.py, made anew whenever a room or the city changes). Only those of the room one is in are ever loaded.
// Seen from the street a room's glass glows as the windows of the city do (SpireOut/glow.txt: their colours, made by panes/glow.py). As one walks in it turns clear, the windows nearest the door first, and before one is out again it glows (Owen, 30 December).
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public class Outlook : MonoBehaviour
    {
        /// false: the glass glows inside just as it does in the street (Owen, 30 December, 18:54: all windows the same inside and out). true: it turns clear as one walks in, and shows the street
        public static readonly bool Clear = false;
        const float In = 1.3f, Out = .9f; // seconds to turn clear, and back
        class Pane { public Material m; public float k = -1; public bool ready; } readonly List<Pane> panes = new List<Pane>();
        readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>(); Vector3 door, way; bool known, been; float deep = 9; static readonly int CLEAR = Shader.PropertyToID("_Clear");
        /// hangs the glass into a room that has just been set up: at first it only glows, the views behind it come one after the other. A room without a file keeps the glass painted in it
        public static void Open(int id, GameObject room) { var s = Resources.Load<Shader>("SpireShaders/SpireOutlook"); if (!room || !s || !s.isSupported) return; var g = new GameObject("Outside"); g.transform.SetParent(room.transform, true); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); var i = room.GetComponentInParent<Inside>(); var o = i.gameObject.AddComponent<Outlook>(); o.known = i.DoorAt(id, out o.door, out o.way); o.StartCoroutine(o.Fill(id, g.transform, s)); }
        public static void Shut(Inside i) { foreach (var o in i.GetComponents<Outlook>()) Destroy(o); }
        // how clear the glass may be now: not at all while the hero is in the street, wholly while he is in the room; on his way out no more than the steps that are left to the door allow, so that it glows before he is through
        float May(out bool leaving)
        {
            leaving = false; if (!Inside.On) { been = false; deep = 9; return 0; } if (!Inside.Auto) { been = true; return 1; } if (!known || Game.I == null || Game.I.hero == null) return 1;
            float s = Vector3.Dot(Game.I.hero.pos - door, way); deep = Mathf.Min(deep, s); leaving = been || s > deep + .2f; return leaving ? Mathf.InverseLerp(-.3f, -1.1f, s) : 1;
        }
        void Update()
        {
            if (panes.Count == 0 || !Clear) return; bool leaving; float may = May(out leaving), dt = Mathf.Min(Time.deltaTime, .05f); foreach (var p in panes)
            {
                float to = !p.ready ? 0 : leaving ? 0 : may, k = Mathf.Max(p.k, 0); if (k == to && p.k >= 0) continue; // finished: nothing more is done
                k = Mathf.MoveTowards(k, to, dt / (to > k ? In : Out)); if (leaving || !Inside.On) k = Mathf.Min(k, may); p.k = k; p.m.SetFloat(CLEAR, k);
            }
        }
        // the colours of the glass outside, for one building
        static string glows; static Color[] Glow(int id)
        {
            if (glows == null) { var t = Resources.Load<TextAsset>("SpireOut/glow"); glows = t ? "\n" + t.text.Replace("\r", "") : ""; } int a = glows.IndexOf("\n" + id + ":", StringComparison.Ordinal); if (a < 0) return new Color[0]; a = glows.IndexOf(':', a) + 1; int e = glows.IndexOf('\n', a); var q = glows.Substring(a, (e < 0 ? glows.Length : e) - a).Split(','); var r = new Color[q.Length];
            for (int i = 0; i < r.Length; i++) if (!ColorUtility.TryParseHtmlString("#" + q[i].Trim(), out r[i])) r[i] = Usual; return r;
        }
        static readonly Color Usual = new Color(1, .824f, .541f, .549f);
        static readonly VertexAttributeDescriptor[] Row = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 3) };
        IEnumerator Fill(int id, Transform up, Shader s)
        {
            var ask = Resources.LoadAsync<TextAsset>("SpireOut/v" + id); yield return ask; var a = ask.asset as TextAsset; if (!a) yield break; var b = a.bytes; Resources.UnloadAsset(a); if (b.Length < 8 || BitConverter.ToInt32(b, 0) != 1 || !up) yield break;
            // first all the glass, glowing: it is light work and stands before the door is open
            int at = 8, count = BitConverter.ToInt32(b, 4); var where = new int[count]; var big = new int[count]; var glow = Glow(id); for (int k = 0; k < count; k++)
            {
                int n = BitConverter.ToInt32(b, at), size = BitConverter.ToInt32(b, at + 4); at += 8; var v = new float[n * 15]; Buffer.BlockCopy(b, at, v, 0, v.Length * 4); at += v.Length * 4; where[k] = at; big[k] = size; at += size;
                var m = new Mesh { name = "Glass inside " + id }; made.Add(m); m.SetVertexBufferParams(n, Row); m.SetVertexBufferData(v, 0, 0, v.Length, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices); var I = new int[n]; for (int i = 0; i < n; i++) I[i] = i; m.SetIndices(I, MeshTopology.Triangles, 0, false); var B = new Bounds(new Vector3(v[0], v[1], v[2]), Vector3.zero); for (int i = 1; i < n; i++) B.Encapsulate(new Vector3(v[i * 15], v[i * 15 + 1], v[i * 15 + 2])); B.Expand(.2f); m.bounds = B; m.UploadMeshData(true);
                var mat = new Material(s) { name = "Outside" }; made.Add(mat); mat.SetVector("_Glow", k < glow.Length ? glow[k] : glow.Length > 0 ? glow[0] : Usual); mat.SetFloat(CLEAR, 0); panes.Add(new Pane { m = mat }); var g = new GameObject("Glass"); g.transform.SetParent(up, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            yield return null;
            if (!Clear) yield break;
            // then what lies behind it, one picture after the other; a pane whose picture is late glows until it is there, and then turns as softly as the others
            for (int k = 0; k < count && up; k++)
            {
                var jpg = new byte[big[k]]; Buffer.BlockCopy(b, where[k], jpg, 0, jpg.Length);
                var t = new Texture2D(2, 2, TextureFormat.RGB24, true, true) { name = "Street " + id, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; made.Add(t); if (!t.LoadImage(jpg, false)) continue; yield return null; if (!up) yield break; t.Compress(false); t.Apply(false, true); yield return null; if (!up) yield break;
                var p = panes[k]; p.m.SetTexture("_Pic", t); p.m.SetFloat("_Size", t.width); p.ready = true; yield return null;
            }
        }
        void OnDestroy() { foreach (var o in made) if (o) Destroy(o); made.Clear(); panes.Clear(); }
    }
}
