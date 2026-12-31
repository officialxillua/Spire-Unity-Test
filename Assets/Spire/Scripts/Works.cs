// What moves in the rooms people work in: the shafts, wheels and stones of the windmill of Barleymoor, flour in the air, the smoke of the smokehouse of Pikeholt. By Terry, for Owen (30 December).
// The moving parts lie in SpireRooms/w<room>.bytes (ready/terry/27/mill.py): one mesh for each axis, so they cost one drawing each. All of it hangs on the room and is switched off with it: nothing turns while nobody is inside.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace SpireTest
{
    public class Works : MonoBehaviour
    {
        /// w: how far a part turns in a second. at, ax: a place on its axis and the way of it. dust, smoke: x, y, z and how wide
        [Serializable] class Head { public double[] w; public float[] at, ax, dust, smoke; }
        class Part { public Vector3[] p, n; public Color32[] c; public List<Vector4> l; public List<Vector2> g; public int[] i; } class Raw { public Head h; public Part[] m; }
        Task<Raw> reading; Head h; Transform[] turn; Vector3[] axis; readonly List<Mesh> made = new List<Mesh>(); float next;

        /// called when a room is set behind its door. Rooms without such a file have nothing that moves
        public static void Open(int number, GameObject room) { var t = Resources.Load<TextAsset>("SpireRooms/w" + number); if (!t) return; var b = t.bytes; Resources.UnloadAsset(t); room.AddComponent<Works>().reading = Task.Run(() => Read(b)); }
        static Raw Read(byte[] z)
        {
            byte[] b; using (var o = new MemoryStream(z.Length * 3)) { using (var g = new GZipStream(new MemoryStream(z), CompressionMode.Decompress)) g.CopyTo(o); b = o.ToArray(); }
            int hl = BitConverter.ToInt32(b, 0), at = 8 + hl; var r = new Raw { m = new Part[BitConverter.ToInt32(b, 4)], h = JsonUtility.FromJson<Head>(Encoding.UTF8.GetString(b, 8, hl)) };
            for (int k = 0; k < r.m.Length; k++)
            {
                int n = BitConverter.ToInt32(b, at), ni = BitConverter.ToInt32(b, at + 4), P = at + 8, N = P + n * 12, C = N + n * 4, L = C + n * 4, G = L + n * 4, X = G + (n + 3) / 4 * 4; var q = new Part { p = new Vector3[n], n = new Vector3[n], c = new Color32[n], l = new List<Vector4>(n), g = new List<Vector2>(n), i = new int[ni] };
                for (int i = 0; i < n; i++)
                {
                    q.p[i] = new Vector3(BitConverter.ToSingle(b, P + i * 12), BitConverter.ToSingle(b, P + i * 12 + 4), BitConverter.ToSingle(b, P + i * 12 + 8)); int e = N + i * 4; q.n[i] = new Vector3((sbyte)b[e] / 127f, (sbyte)b[e + 1] / 127f, (sbyte)b[e + 2] / 127f);
                    e = C + i * 4; q.c[i] = new Color32(b[e], b[e + 1], b[e + 2], b[e + 3]); e = L + i * 4; q.l.Add(new Vector4(b[e], b[e + 1], b[e + 2], b[e + 3]) / 255f); q.g.Add(new Vector2(b[G + i] / 255f, 0));
                }
                Buffer.BlockCopy(b, X, q.i, 0, ni * 4); at = X + ni * 4; r.m[k] = q;
            }
            return r;
        }
        void Stand(Raw r)
        {
            h = r.h; int n = h.w == null ? 0 : Mathf.Min(h.w.Length, r.m.Length); turn = new Transform[n]; axis = new Vector3[n];
            for (int k = 0; k < n; k++)
            {
                var q = r.m[k]; var m = new Mesh { name = "Works", vertices = q.p, normals = q.n, colors32 = q.c }; m.SetUVs(0, q.l); m.SetUVs(1, q.g); m.triangles = q.i; m.RecalculateBounds(); m.UploadMeshData(true); made.Add(m);
                var g = new GameObject("Works " + k); g.transform.SetParent(transform, false); g.transform.localPosition = new Vector3(h.at[k * 3], h.at[k * 3 + 1], h.at[k * 3 + 2]); axis[k] = new Vector3(h.ax[k * 3], h.ax[k * 3 + 1], h.ax[k * 3 + 2]); g.AddComponent<MeshFilter>().sharedMesh = m; var d = g.AddComponent<MeshRenderer>(); d.sharedMaterial = Mats.Get("SpireRoom"); d.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; d.receiveShadows = false; turn[k] = g.transform;
            }
        }
        // the room is switched off while its door is shut and nobody is inside; then this is not called
        void Update()
        {
            if (reading != null) { if (!reading.IsCompleted) return; var r = reading; reading = null; if (r.IsFaulted) { Debug.LogException(r.Exception); enabled = false; return; } Stand(r.Result); }
            if (h == null) return; double T = Time.timeAsDouble; for (int k = 0; k < turn.Length; k++) turn[k].localRotation = Quaternion.AngleAxis((float)(h.w[k] * T % (Math.PI * 2)) * Mathf.Rad2Deg, axis[k]);
            next -= Time.deltaTime; if (next > 0) return; next = .16f; if (h.smoke != null && h.smoke.Length > 3) Smoke(h.smoke); if (h.dust != null && h.dust.Length > 3 && UnityEngine.Random.value < .5f) Dust(h.dust);
        }
        // a grain of flour that hangs in the light for a moment
        void Dust(float[] d) { var p = transform.TransformPoint(new Vector3(-d[0] + UnityEngine.Random.Range(-1f, 1f) * d[3], d[1], d[2] + UnityEngine.Random.Range(-1f, 1f) * d[3] * .5f)); var v = new Vector3(UnityEngine.Random.Range(-.10f, .10f), UnityEngine.Random.Range(.10f, .30f), UnityEngine.Random.Range(-.10f, .10f)); float s = UnityEngine.Random.Range(.012f, .028f); Fx.Add(2.4f, k => Fx.Dot(p + v * (k * 2.4f * (1 - k * .35f)), s, new Color(1, .97f, .88f), .34f * Mathf.Sin(k * Mathf.PI), false)); }
        // smoke climbs slowly from the embers to the roof, wider and thinner on its way; now and then an ember glows up
        void Smoke(float[] d)
        {
            var p = transform.TransformPoint(new Vector3(-d[0] + UnityEngine.Random.Range(-1f, 1f) * d[3], d[1], d[2] + UnityEngine.Random.Range(-1f, 1f) * d[3])); float up = UnityEngine.Random.Range(2.6f, 3.9f), lean = UnityEngine.Random.Range(-.25f, .25f), w = UnityEngine.Random.value * 6.28f, s = UnityEngine.Random.Range(.16f, .26f); float g = UnityEngine.Random.Range(.62f, .78f); var c = new Color(g, g * .97f, g * .95f);
            Fx.Add(5, k => Fx.Dot(p + new Vector3(Mathf.Sin(w + k * 3) * .10f + lean * k, up * k * (1.25f - .25f * k), Mathf.Cos(w + k * 2.6f) * .10f), s * (1 + 2.1f * k), c, .13f * Mathf.Min(1, k * 6) * (1 - k), false));
            if (UnityEngine.Random.value < .10f) Fx.Burst(p, 1, new Color(1, .55f, .2f), .5f, -.5f, .9f, .02f);
        }
        void OnDestroy() { foreach (var m in made) if (m) Destroy(m); made.Clear(); }

        // ---- who works there has a word for whoever comes in ----
        class Word { public float x, z; public string who; public string[] say; } static int said;
        static readonly Dictionary<int, Word> words = new Dictionary<int, Word> {
            { 91, new Word { x = 2.44f, z = 3.40f, who = "whoever lives here", say = new[] { "Come in, come in. We were only arguing about the ending of a book.", "That clock was a wedding present. It has been five minutes late ever since, and so have we.", "Take a seat on the settle. The left cushion is the good one.", "Forty years in this house, and I still find books I have not read." } } },
            { 92, new Word { x = -2.44f, z = 3.40f, who = "whoever lives here", say = new[] { "A guest! Wonderful. Now somebody has to eat the last piece of cake.", "My grandmother sailed on the ship in that picture. She was seasick the whole way.", "Wipe your boots, dear. Thank you, dear.", "You look like somebody who climbs towers. Eat something first." } } },
            { 93, new Word { x = -3.18f, z = 3.46f, who = "whoever lives here", say = new[] { "Do not mind the wool. It is on everything, and by tonight also on you.", "I made that tapestry in one winter. It was a long winter.", "Red today, blue tomorrow. My hands are never the same colour twice.", "Sit by the fire, your gloves look cold." } } },
            { 94, new Word { x = 3.15f, z = 3.46f, who = "whoever lives here", say = new[] { "Hello! You came just in time to hold this yarn. No? Then sit down.", "The sheep are outside the walls, the wool is in here. A fair arrangement.", "The tree on the wall is the one we planted. The real one is less straight.", "Supper is at bell time. There is always one plate too many, so there is one for you." } } },
            { 95, new Word { x = -2.56f, z = 3.62f, who = "whoever lives here", say = new[] { "Come in! We play after supper. Before supper we only hum.", "That lute has four strings and five opinions.", "The neighbours never complain. They bring a drum.", "Do you sing? Everybody sings. Some of us only do it in the bath." } } },
            { 90, new Word { x = -2.99f, z = 4.50f, who = "whoever lives here", say = new[] { "Oh, a visitor! Come in, mind the blocks on the floor.", "The soup is not ready, but the bread is. Sit down!", "The beans grow faster than the children. Barely.", "If the little one offers you a wooden duck, you have to take it. House rule." } } },
            { 62, new Word { x = -0.95f, z = 3.7f, who = "the map maker", say = new[] { "Every map is wrong somewhere. I sign mine there.", "You are here. That is the only thing I am always sure of.", "The blank spots are the expensive part.", "Hold it the other way round. Yes. Now you are no longer in the sea.", "I sell nothing until the coastline holds still." } } },
            { 63, new Word { x = 0.95f, z = 3.7f, who = "the clock maker", say = new[] { "They all say the same time. It took me eleven years.", "At noon you should cover your ears. And hold on to something.", "That one runs backwards. A very popular model with older ladies.", "Do not touch the small wheel. I have been looking for it since spring.", "No sales today. I have no time, as you can see." } } },
            { 64, new Word { x = 1.06f, z = 3.7f, who = "the map maker", say = new[] { "Every map is wrong somewhere. I sign mine there.", "You are here. That is the only thing I am always sure of.", "The blank spots are the expensive part.", "Hold it the other way round. Yes. Now you are no longer in the sea.", "I sell nothing until the coastline holds still." } } },
            { 65, new Word { x = -1.06f, z = 3.7f, who = "the clock maker", say = new[] { "They all say the same time. It took me eleven years.", "At noon you should cover your ears. And hold on to something.", "That one runs backwards. A very popular model with older ladies.", "Do not touch the small wheel. I have been looking for it since spring.", "No sales today. I have no time, as you can see." } } },
            { 66, new Word { x = 1.06f, z = 3.7f, who = "the hatter", say = new[] { "A hat does not make the head. It only makes it easier to find.", "The red one looked at you first, not the other way round.", "Feathers are found, never plucked. The geese and I have an agreement.", "Do sit still in front of the mirror. It is shy.", "Nothing is for sale today, I am still finding out which hat belongs to whom." } } },
            { 67, new Word { x = -1.06f, z = 3.7f, who = "the tea merchant", say = new[] { "Smell that one! No, not so close.", "Three minutes. Not two, not four. I have lost friends over this.", "The top drawer on the left is a secret. The others are only mint.", "I am still sorting. Come back when the kettle sings and I will sell.", "Saffron is worth more than I am, so please do not sneeze." } } },
            { 60, new Word { x = -0.82f, z = 3.7f, who = "the hatter", say = new[] { "A hat does not make the head. It only makes it easier to find.", "The red one looked at you first, not the other way round.", "Feathers are found, never plucked. The geese and I have an agreement.", "Do sit still in front of the mirror. It is shy.", "Nothing is for sale today, I am still finding out which hat belongs to whom." } } },
            { 61, new Word { x = 0.82f, z = 3.7f, who = "the tea merchant", say = new[] { "Smell that one! No, not so close.", "Three minutes. Not two, not four. I have lost friends over this.", "The top drawer on the left is a secret. The others are only mint.", "I am still sorting. Come back when the kettle sings and I will sell.", "Saffron is worth more than I am, so please do not sneeze." } } },
            { 51, new Word { x = .5f, z = 2.78f, who = "the miller", say = new[] { "Mind the big wheel. It has taken three hats already, all of them mine.", "The wind does the work. I only tell it where to go.", "Barley in at the top, flour out at the bottom, and dust on everything between.", "Go on up, the stairs hold! The gears look best from the platform.", "The cat is paid in mice, and wants more of them." } } },
            { 52, new Word { x = .72f, z = 1.95f, who = "the smoker", say = new[] { "Three days over alder wood. After two it is a wet fish, after four it is a shoe.", "Shut the door, the smoke is not for the street!", "You get used to the smell. Everybody else does not.", "The big ones hang on top. They need the most patience, and so do I.", "No flames in here, only embers. A fish wants to be talked to, not shouted at." } } } };
        /// a word with the miller or the smoker, offered beside them
        public static void Talk(int number, List<Spot> L, Func<float, float, Vector3> place) { Word w; if (!words.TryGetValue(number, out w)) return; L.Add(new Spot { p = place(w.x, w.z), r = 1.35f, say = "Talk to " + w.who, go = () => Menus.Say(char.ToUpper(w.who[0]) + w.who.Substring(1) + ": \"" + w.say[said++ % w.say.Length] + "\"") }); }
    }
}
