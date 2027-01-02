// The shine of a refined weapon (Dalton, 1 January): from +5 on, dim, up to +10, as bright as it gets, in the colour of the effects of the class (Hero.col, which goes with the chosen path). From to Full say where it begins and ends; the refinement itself is in Refine.cs.
// It used to be one straight beam at a fixed place for each class (Rig.Edge), which hung in the air beside every bent or short weapon.
// Now it is made from the model of the weapon itself: a soft skin of light round it (SpireGlow.shader), and from +8 on sparks that come off its surface. Loot.Glow calls Lit in every picture in which it is to shine.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class WeaponGlow : MonoBehaviour
    {
        static readonly Dictionary<Mesh, Mesh> round = new Dictionary<Mesh, Mesh>(); static readonly Dictionary<Mesh, Vector3[]> skin = new Dictionary<Mesh, Vector3[]>(); static Material mat; public const int From = 5, Full = 10, Sparks = 8; static readonly List<WeaponGlow> on = new List<WeaponGlow>(); static Transform of; static int code; static float look;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Anew() { foreach (var m in round.Values) if (m) Destroy(m); round.Clear(); skin.Clear(); on.Clear(); mat = null; of = null; code = 0; look = 0; }
        Renderer from, me; int lit;
        public static int Parts { get { int n = 0; foreach (var g in on) if (g && g.me.enabled) n++; return n; } }

        /// the switch on the page of the weapon (MenusGear.cs). Kept with the bag of the class, beside the hidden pieces: BagS.hd, place 7
        public static bool Hidden { get { return (Bag.Me.hd >> 7 & 1) == 1; } set { if (value != Hidden) { Bag.Me.hd ^= 1 << 7; Bag.Save(); } } }
        /// the colour of the class as light: its own hue, never darker than light is
        static Color Light(Color c) { float h, a, v; Color.RGBToHSV(c, out h, out a, out v); return Color.HSVToRGB(h, Mathf.Min(a, .82f), 1); }
        /// called in every picture in which the weapon is in hand
        public static void Lit(Hero P, int weapon, float dt)
        {
            int plus = Gear.Plus(weapon); if (plus < From || Hidden) return; float x = Mathf.Clamp01((plus - From) / (float)(Full - From)), k = Mathf.Lerp(.32f, 1.05f, x) * (1 + (.06f + .08f * x) * Mathf.Sin(Time.time * 2.2f)); var c = Light(P.col);
            var root = P.rig.root; if (of != root || code != weapon || on.Count == 0 || on.Exists(g => !g || !g.from)) { if (of == root && code == weapon && Time.unscaledTime < look) return; look = Time.unscaledTime + .3f; of = root; code = weapon; Put(P, weapon); }
            var m = mat; if (!m) { var s = Resources.Load<Shader>("SpireShaders/SpireGlow"); if (!s || !s.isSupported) return; m = mat = new Material(s) { name = "Weapon glow" }; } m.SetFloat("_Wide", Mathf.Lerp(.018f, .036f, x)); var q = c.linear * k; m.SetVector("_Tone", new Vector4(q.r, q.g, q.b, 1));
            foreach (var g in on) { if (!g) continue; g.lit = Time.frameCount; if (g.me.sharedMaterial != m) g.me.sharedMaterial = m; if (plus >= Sparks && g.from && g.from.enabled && Random.value < dt * (plus - Sparks + 1) * 4 / on.Count) { Mesh w = g.Shape; Vector3[] v; if (w && skin.TryGetValue(w, out v) && v.Length > 0 && g.from is MeshRenderer) Fx.Bits(g.transform.TransformPoint(v[Random.Range(0, v.Length)]), 1, c, .35f, -.6f, .8f, .028f); } }
        }
        Mesh Shape { get { var s = from as SkinnedMeshRenderer; if (s) return s.sharedMesh; var f = from.GetComponent<MeshFilter>(); return f ? f.sharedMesh : null; } }
        static void Put(Hero P, int weapon)
        {
            foreach (var g in on) if (g) Destroy(g.gameObject); on.Clear(); int rank; var set = Arms.Find(Arms.Model(P.c.id, weapon, out rank)); if (set == null) return; var ours = new HashSet<Mesh>(); foreach (var b in set.bits) if (!(b.bone == 6 && P.c.id == "shield" || b.bone == 15 && P.c.id == "cleric")) ours.Add(b.mesh); // what is in the other hand has its own worth
            foreach (var r in of.GetComponentsInChildren<Renderer>(true))
            {
                var s = r as SkinnedMeshRenderer; var f = s ? null : r.GetComponent<MeshFilter>(); var m = s ? s.sharedMesh : f ? f.sharedMesh : null; if (!m || !ours.Contains(m) || r.GetComponent<WeaponGlow>()) continue; var o = new GameObject("glow"); o.layer = r.gameObject.layer; o.transform.SetParent(r.transform, false); Renderer n;
                if (s) { var t = o.AddComponent<SkinnedMeshRenderer>(); t.sharedMesh = Round(m); t.bones = s.bones; t.rootBone = s.rootBone; t.localBounds = s.localBounds; t.updateWhenOffscreen = s.updateWhenOffscreen; n = t; } else { o.AddComponent<MeshFilter>().sharedMesh = Round(m); n = o.AddComponent<MeshRenderer>(); }
                n.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; n.receiveShadows = false; n.enabled = false; var w = o.AddComponent<WeaponGlow>(); w.from = r; w.me = n; on.Add(w);
            }
        }
        // the same shape with one way outwards at every point, so that the light has no gaps at hard edges
        static Mesh Round(Mesh m)
        {
            Mesh o; if (round.TryGetValue(m, out o) && o) return o; o = Instantiate(m); o.name = m.name + " round"; var P = m.vertices; var N = m.normals; var sum = new Dictionary<Vector3Int, Vector3>(); System.Func<Vector3, Vector3Int> key = p => Vector3Int.RoundToInt(p * 4000); for (int i = 0; i < P.Length; i++) { var k = key(P[i]); Vector3 v; sum.TryGetValue(k, out v); sum[k] = v + N[i]; }
            for (int i = 0; i < P.Length; i++) { var v = sum[key(P[i])]; if (v.sqrMagnitude > 1e-4f) N[i] = v.normalized; } o.normals = N; round[m] = o; skin[m] = P; return o;
        }
        void LateUpdate() { bool b = from && from.enabled && (Time.frameCount - lit <= 1 || Hud.Paused && me.enabled); if (me.enabled != b) me.enabled = b; }
    }

#if UNITY_EDITOR
    /// every class with the same weapon at +4, +5, +7 and +10: menu Spire > Pictures of the weapon glow, in Self-test/glow
    public class WeaponGlowPhotos : MonoBehaviour
    {
        const string Flag = "Temp/spire-glow", Dir = "Self-test/glow"; static int errors;
        [UnityEditor.MenuItem("Spire/Pictures of the weapon glow", priority = 36)] static void Run() { if (Application.isPlaying) return; System.IO.File.WriteAllText(Flag, ""); UnityEditor.EditorApplication.ExecuteMenuItem("Spire/Open the test"); UnityEditor.EditorApplication.isPlaying = true; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (!System.IO.File.Exists(Flag) || Game.I == null) return; System.IO.File.Delete(Flag); new GameObject("Weapon glow photos").AddComponent<WeaponGlowPhotos>(); }
        static void Say(string s) { System.IO.File.AppendAllText(Dir + "/report.txt", s + "\n"); } static void Heard(string s, string st, LogType t) { if (t == LogType.Log || t == LogType.Warning && !s.StartsWith("Spire")) return; errors++; if (errors < 20) Say(t + " " + s + "\n" + st); }
        static System.Collections.IEnumerator Snap(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(1); System.IO.File.WriteAllBytes(Dir + "/" + n + ".jpg", t.EncodeToJPG(90)); Destroy(t); yield return null; }
        System.Collections.IEnumerator Start()
        {
            System.IO.Directory.CreateDirectory(Dir); foreach (var f in System.IO.Directory.GetFiles(Dir)) System.IO.File.Delete(f); errors = 0; Application.logMessageReceived += Heard; Application.runInBackground = true; In.Robot = true; var G = Game.I; Menus.Force = true; Weather.FixKind = 0; Weather.FixHour = 11;
            for (int i = 0; i < DB.Classes.Length; i++)
            {
                string id = DB.Classes[i].id; G.Choose(i, true); G.ToCity(true); var P = G.hero; P.pos = new Vector3(3, 0, -128); G.Keep(ref P.pos); P.a = Mathf.PI; foreach (int v in new[] { 4, 5, 7, 10 })
                {
                    int c = Gear.With(Gear.Code(7, 4), v); var b = Bag.Fresh(id); b.w[7] = c; Bag.Bench(b, id); P.rig.Rearm(c, b.w[8]); for (float e = Time.time + (v == 4 ? 3.5f : 1.2f); Time.time < e;) { P.drawn = true; P.peace = false; Wild.Stir(); yield return null; }
                    for (int s = 0; s < 1; s++) { float turn = 30; Cam.Watch = q => { var m = P.pos + Vector3.up * 1f; q.transform.position = m + Quaternion.Euler(0, P.a * Mathf.Rad2Deg + turn, 0) * Vector3.forward * 3.5f + Vector3.up * .5f; q.transform.LookAt(m + Vector3.up * .25f); q.fieldOfView = 50; }; for (float e = Time.time + .35f; Time.time < e;) { Wild.Stir(); yield return null; } yield return Snap(id + "_" + v); }
                    Say(id + " " + Gear.Name(id, c) + ", " + Gear.Rare[Gear.Rarity(id, c)] + ": " + WeaponGlow.Parts + " parts shine, drawn " + P.drawn);
                }
                if (i != 0) continue; Cam.Watch = null; Menus.Open(Pg.Hero); for (float e = Time.time + 1.2f; Time.time < e;) yield return null; yield return Snap("page_shown"); WeaponGlow.Hidden = true; yield return null; yield return Snap("page_hidden"); Menus.Close(); for (float e = Time.time + 1; Time.time < e;) { P.drawn = true; P.peace = false; Wild.Stir(); yield return null; } Say("switched off: " + WeaponGlow.Parts + " parts shine"); WeaponGlow.Hidden = false; for (float e = Time.time + .5f; Time.time < e;) { P.drawn = true; P.peace = false; Wild.Stir(); yield return null; } Say("switched on: " + WeaponGlow.Parts + " parts shine");
            }
            Say("Errors " + errors + "\nfinished"); Application.logMessageReceived -= Heard; Cam.Watch = null; Weather.FixKind = -1; Weather.FixHour = -1; Menus.Force = false; In.Robot = false; UnityEditor.EditorApplication.isPlaying = false;
        }
    }
#endif
}
