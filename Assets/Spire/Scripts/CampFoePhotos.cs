// A test of those who live in the camps: menu Spire > Test the camp enemies. Looks at every kind, lets them fight a hero who cannot fall, strikes them down and reports (Self-test/campfoes). With a bag of its own: it never touches saved progress.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    public class CampFoePhotos : MonoBehaviour
    {
        const string Flag = "Temp/spire-campfoes", Dir = "Self-test/campfoes"; static int errors; static readonly HashSet<string> seen = new HashSet<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (!File.Exists(Flag) || Game.I == null) return; swords = File.ReadAllText(Flag) == "swords"; File.Delete(Flag); new GameObject("Camp foe photos").AddComponent<CampFoePhotos>(); }
        static bool swords; [UnityEditor.MenuItem("Spire/Pictures of the new swords", priority = 32)] static void Run2() { if (Application.isPlaying) return; File.WriteAllText(Flag, "swords"); UnityEditor.EditorApplication.ExecuteMenuItem("Spire/Open the test"); UnityEditor.EditorApplication.isPlaying = true; }
        [UnityEditor.MenuItem("Spire/Test the camp enemies", priority = 31)] static void Run() { if (Application.isPlaying) return; File.WriteAllText(Flag, ""); UnityEditor.EditorApplication.ExecuteMenuItem("Spire/Open the test"); UnityEditor.EditorApplication.isPlaying = true; }
        static void Say(string s) { File.AppendAllText(Dir + (swords ? "/swords.txt" : "/report.txt"), s + "\n"); }
        static void Heard(string s, string stack, LogType t) { if ((t == LogType.Log || t == LogType.Warning) && !s.StartsWith("Spire")) return; if (t != LogType.Log && t != LogType.Warning) errors++; if (seen.Count < 40 && seen.Add(s)) Say(t + " " + s + "\n" + (t == LogType.Log ? "" : stack)); }
        static IEnumerator Snap(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(1); File.WriteAllBytes(Dir + "/" + n + ".jpg", t.EncodeToJPG(88)); Destroy(t); yield return null; }
        static IEnumerator Wait(float s) { float t = Time.time + s; while (Time.time < t) yield return null; }
        static List<CampFoe> Here() { var L = new List<CampFoe>(); foreach (var f in Fight.Foes) { var c = f as CampFoe; if (c != null && c.Alive) L.Add(c); } return L; }
        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir); if (!swords) foreach (var f in Directory.GetFiles(Dir, "*.jpg")) File.Delete(f); File.WriteAllText(Dir + (swords ? "/swords.txt" : "/report.txt"), ""); Application.logMessageReceived += Heard; Application.runInBackground = true; In.Robot = true; var G = Game.I; G.Choose(System.Array.FindIndex(DB.Classes, c => c.id == "dance"), true); G.ToCity(true); yield return Wait(2); Menus.Force = true; Weather.FixKind = 0; Weather.FixHour = 11; var P = G.hero;
            Wild.Loud = true; Bag.Bench(new BagS { m = 100 }, P.c.id); P.level = 6;
            if (swords)
            {
                P.pos = new Vector3(3, 0, -128); G.Keep(ref P.pos); P.a = 0; for (int k = 0; k < 3; k++)
                {
                    P.rig.Rearm(k == 1 ? Gear.Code(7, 32) : k == 2 ? Gear.Code(7, 7) : 0, 0); foreach (bool drawn in new[] { true, false })
                    {
                        if (drawn) { P.drawn = true; P.peace = false; Wild.Stir(); } else { P.drawn = false; Wild.Fought = -99; Fight.Lock = null; } for (float e = Time.time + 4; Time.time < e;) { if (drawn) Wild.Stir(); yield return null; }
                        for (int i = 0; i < 4; i++) { float turn = i * 90 + 15; Cam.Watch = c => { var m = P.pos + Vector3.up * .9f; c.transform.position = m + Quaternion.Euler(0, P.a * Mathf.Rad2Deg + turn, 0) * Vector3.forward * 3 + Vector3.up * .25f; c.transform.LookAt(m); c.fieldOfView = 42; }; yield return Wait(.3f); yield return Snap("sw" + k + (drawn ? "_hand" : "_hip") + i); }
                        Say("model " + k + " drawn " + P.drawn + " peace " + P.peace);
                    }
                }
                Say("Errors " + errors + "\nfinished"); Cam.Watch = null; Weather.FixKind = -1; Weather.FixHour = -1; Menus.Force = false; In.Robot = false; Wild.Loud = false; UnityEditor.EditorApplication.isPlaying = false; yield break;
            }
            foreach (var id in new[] { "bandit", "kob" })
            {
                var s = System.Array.Find(Camps.All, q => q.id == id); float w = s.yaw * Mathf.Deg2Rad; System.Func<float, float, Vector3> at = (x, z) => { x *= s.size; z *= -s.size; return new Vector3(s.x + x * Mathf.Cos(w) + z * Mathf.Sin(w), 0, s.z - x * Mathf.Sin(w) + z * Mathf.Cos(w)); }; // as in the 3D viewer
                P.pos = at(0, 68); G.Keep(ref P.pos); float t0 = Time.time; Cam.Watch = c => { c.transform.position = at(2, 62) + Vector3.up * (s.y + 5); c.transform.LookAt(at(0, 10) + Vector3.up * (s.y + 1)); c.fieldOfView = 60; }; while (Time.time < t0 + 40 && (Here().Count < 9 || s.state < 4)) yield return null; Say(id + ": " + Here().Count + " awake seen from the gate after " + (Time.time - t0).ToString("0.0") + " s"); yield return Snap(id + "_gate");
                // in the middle, unseen: high above, so nobody minds
                G.Keep(ref P.pos); P.pos = at(-5, 5); G.Keep(ref P.pos); P.down = true; yield return Wait(6); P.down = false; P.hp = 100; P.down = true; var L = Here(); Say(id + ": " + L.Count + " of 16 awake in the middle"); float ft = 0; int fn = 0; for (float e = Time.time + 3; Time.time < e;) { ft += Time.unscaledDeltaTime; fn++; yield return null; } Say(id + ": " + (1000 * ft / fn).ToString("0.0") + " ms a picture with all of them");
                foreach (var f in L) { float up; up = f.pos.y; Say("  " + f.name + " at " + f.pos.x.ToString("0.0") + " " + up.ToString("0.00") + " " + f.pos.z.ToString("0.0") + " floor " + Isle.I.Floor(f.pos.x, f.pos.z).ToString("0.00") + ", from his post " + (f.pos - f.K_Post).magnitude.ToString("0.0")); }
                var kinds = new HashSet<string>(); foreach (var f in L) if (kinds.Add(f.K.id)) { var o = f; float h = o.K.k.h; Cam.Watch = c => { var g = o.pos + Quaternion.Euler(0, o.a * Mathf.Rad2Deg + 24, 0) * Vector3.forward * (h * 2.1f); c.transform.position = g + Vector3.up * h * .75f; c.transform.LookAt(o.pos + Vector3.up * h * .52f); c.fieldOfView = 45; }; yield return Wait(.7f); yield return Snap(o.K.id + "_1"); }
                Cam.Watch = c => { c.transform.position = at(-2, 30) + Vector3.up * (s.y + 6); c.transform.LookAt(at(2, -8) + Vector3.up * (s.y + 1)); c.fieldOfView = 60; }; yield return Wait(.5f); yield return Snap(id + "_yard");
                // a fight with each kind: alone against a hero who does not fall
                P.down = false; P.hp = 100; foreach (var kind in kinds)
                {
                    var f = Here().Find(q => q.K.id == kind); if (f == null) continue; foreach (var o in Here()) if (o != f) o.passive = true; float far = f.K.shoots != null ? 9 : 3.5f; P.pos = f.pos + new Vector3(Mathf.Sin(f.a), 0, Mathf.Cos(f.a)) * far; G.Keep(ref P.pos); f.Anger(); int hits = 0, shots = 0; float lost = 0, e = Time.time + 13; var F = f; Cam.Watch = c => { var m = (F.pos + P.pos) * .5f; var d = P.pos - F.pos; d.y = 0; float q = Mathf.Max(4.2f, d.magnitude * .9f + 2); var side = Quaternion.Euler(0, 78, 0) * d.normalized; c.transform.position = m + side * q + Vector3.up * 1.9f; c.transform.LookAt(m + Vector3.up * .95f); c.fieldOfView = 50; };
                    int snaps = 0; string was = ""; P.inv = 0; while (Time.time < e) { if (P.hp < 99.5f) { hits++; lost += 100 - P.hp; P.hp = 100; } P.down = false; if (f.st != was) { if (f.st == "swing") { shots++; if (snaps < 3) { yield return Snap(kind + "_hit" + snaps); snaps++; } } was = f.st; } yield return null; }
                    Say("  " + f.name + ": struck " + shots + " times in 13 s, hit the hero " + hits + " times, took " + lost.ToString("0") + " health; hunting " + f.Hunting + ", " + (f.pos - P.pos).magnitude.ToString("0.0") + " m away"); foreach (var o in Here()) o.passive = false;
                }
                // all against one, seen as one plays
                P.pos = at(0, 8); G.Keep(ref P.pos); Cam.Watch = null; Cam.Yaw = Mathf.PI + w; Cam.Pitch = .18f; foreach (var f in Here()) f.Anger(); for (int i = 0; i < 5; i++) { for (float e = Time.time + 1.6f; Time.time < e;) { P.hp = 100; yield return null; } var near = Fight.Near(P.pos, 20, P.a, 4); if (near != null) { var d = near.pos - P.pos; Cam.Yaw = Mathf.Atan2(d.x, d.z); } yield return Snap(id + "_fight" + i); }
                // and down they go
                int marks = Bag.Me.m; float xp = P.xp; int n = 0; foreach (var f in Here()) if ((f.pos - P.pos).magnitude < 40) { f.Hurt(150, P.a, 3, 0, true); } yield return Wait(.25f); yield return Snap(id + "_struck"); foreach (var f in Here()) { f.Hurt(99999, P.a, 3, 0, true); n++; } yield return Wait(2.2f); yield return Snap(id + "_down"); string bag = ""; if (Bag.Me.k != null) for (int i = 0; i < Bag.Me.k.Length; i++) bag += Bag.Me.k[i] + " " + Bag.Me.n[i] + ", "; Say(id + ": " + n + " struck down, marks " + marks + " to " + Bag.Me.m + ", bag: " + bag + " level " + P.level); yield return Wait(7); Say(id + ": " + Here().Count + " left, " + CampFoes.Awake_ + " bodies");
            }
            Say("Errors " + errors + "\nfinished"); Cam.Watch = null; Weather.FixKind = -1; Weather.FixHour = -1; Menus.Force = false; In.Robot = false; Wild.Loud = false; UnityEditor.EditorApplication.isPlaying = false;
        }
    }
}
#endif
