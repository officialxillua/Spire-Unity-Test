// Pictures of the windows with something in them: menu Spire > Pictures of the menus. Nothing is saved meanwhile. "Self-test/menus/list.txt" may name the ones wanted
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    public class MenuPhotos : MonoBehaviour
    {
        public const string Flag = "Temp/spire-menus"; const string Dir = "Self-test/menus"; static int errors; static readonly HashSet<string> seen = new HashSet<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() { if (!File.Exists(Flag) || Game.I == null) return; File.Delete(Flag); new GameObject("Menu photos").AddComponent<MenuPhotos>(); }
        static void Say(string s) { File.AppendAllText(Dir + "/report.txt", s + "\n"); }
        static void Heard(string s, string stack, LogType t) { if (t == LogType.Log || t == LogType.Warning && !s.StartsWith("Spire")) return; errors++; if (seen.Count < 30 && seen.Add(s)) Say("ERROR " + s + "\n" + stack); }
        IEnumerator Snap(string n, int wait = 25) { for (int i = 0; i < wait; i++) yield return null; yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(1); File.WriteAllBytes(Dir + "/" + n + ".jpg", t.EncodeToJPG(92)); Destroy(t); Say(n + ": window " + Menus.win + ", panel " + Hud.Now + ", " + Game.Now + ", cursor " + Cursor.lockState + ", paused " + Hud.Paused); yield return null; }
        // heroes from the browser, taken under a name of their own and cleared away again
        static void Move()
        {
            string was = Who.Id; Who.Test("testtest0"); try
            {
                string said; bool ok = Moving.Take(File.ReadAllText(Dir + "/code.txt"), out said); Say("move: " + ok + ", " + said); foreach (var c in DB.Classes) { string k = Who.P + "spire.unity." + c.id + "."; if (!PlayerPrefs.HasKey(k + "level")) continue; Say("  " + c.id + " level " + PlayerPrefs.GetInt(k + "level") + " xp " + PlayerPrefs.GetInt(k + "xp") + " own " + PlayerPrefs.GetString(k + "own") + " slots " + PlayerPrefs.GetString(k + "slots") + "\n    " + PlayerPrefs.GetString(k + "bag") + "\n    " + PlayerPrefs.GetString(Who.P + "spire.look." + c.id + "_f", "")); }
                ok = Moving.Take(File.ReadAllText(Dir + "/code.txt"), out said); Say("again: " + ok + ", " + said); foreach (var bad in new[] { "", "hello", "SPIRE1.AAAAAAAAAAAAAAAAAAAAAAAAAAAA", null }) { ok = Moving.Take(bad, out said); Say("bad text: " + ok + ", " + said); }
            }
            catch (System.Exception e) { errors++; Say("ERROR " + e); }
            foreach (var c in DB.Classes) { foreach (var q in new[] { "made", "fem", "last", "level", "xp", "own", "slots", "ways", "bag", "bag.before", "floor", "quests" }) PlayerPrefs.DeleteKey(Who.P + "spire.unity." + c.id + "." + q); foreach (var q in new[] { "_f", "_m" }) PlayerPrefs.DeleteKey(Who.P + "spire.look." + c.id + q); } PlayerPrefs.DeleteKey(Who.P + "spire.unity.class"); PlayerPrefs.DeleteKey(Who.P + "spire.unity.female"); PlayerPrefs.Save(); Looks.Reset(); Who.Test(was);
        }
        // the way a player goes through it: the first menu, settings and back, the creator, the city, the book, a climb, the fall
        IEnumerator Flow()
        {
            var G = Game.I; Menus.Force = true; G.ToPick(); Menus.Open(Win.Main); yield return Snap("flow_01_main", 60); Menus.Open(Pg.Set); yield return Snap("flow_02_settings"); Menus.Close(); yield return Snap("flow_03_main_again"); Menus.Open(Win.Pick); Game.Next = G.ToPick; yield return Snap("flow_04_creator", 60); Game.Next = () => G.ToCity(true); yield return Snap("flow_05_city", 60); G.hero.drawn = true; yield return Snap("flow_05b_weapon", 40); G.hero.drawn = false; Menus.Open(Win.Pause); yield return Snap("flow_06_pause"); Menus.Close(); yield return Snap("flow_07_city"); Menus.Open(Pg.Hero); yield return Snap("flow_08_hero"); Menus.Close(); int seenShops = 0; string good = "", bad = ""; foreach (var q in G.AllSpots.ToArray()) { G.hero.pos = new Vector3(q.p.x, 0, q.p.z); yield return null; yield return null; q.go(); for (int i = 0; i < 3; i++) yield return null; bool open = Menus.win != Win.None || Hud.Open; if (open) seenShops++; if (open) good += " [" + q.say + " > " + Menus.win + "]"; else bad += " [" + q.say + "]"; if (seenShops == 3) yield return Snap("flow_14_spot"); Menus.Close(); Hud.Show(Panel.None); yield return null; if (Game.Now != Mode.City) { G.ToCity(true); yield return null; } }
            Say("places that open: " + seenShops + good + "\nplaces that say only something:" + bad); Hud.Show(Panel.Levels); yield return Snap("flow_09_levels"); Hud.Show(Panel.None); Game.Next = () => G.Enter(3); yield return Snap("flow_10_fight", 150);
            Game.God = true; Fight.StartWave(4); yield return Snap("flow_11_lord", 160); Hud.Show(Panel.Fell); yield return Snap("flow_12_fell"); Game.Next = () => G.ToCity(true); yield return Snap("flow_13_city", 60); Menus.Force = false;
        }
        // the selector and the making of a hero, with heroes that exist only for the pictures. No save is touched
        IEnumerator Choice()
        {
            var G = Game.I; Menus.Force = true; Heroes.Bench = new List<Made>(); G.ToPick(); Menus.EnterWorld(); yield return Snap("heroes_1_empty", 60); Menus.Create(); yield return Snap("heroes_2_class", 40); Menus.Go(Menus.Step.Looks); yield return Snap("heroes_3_looks", 60); Menus.LooksDone(); Menus.Draft("Dalton"); yield return Snap("heroes_4_name", 40);
            Say("make: " + Heroes.Make(DB.Classes[G.classI].id, "Dalton", G.female) + ", again: " + Heroes.Make(DB.Classes[G.classI].id, "Another", false) + ", short: " + (Heroes.Wrong("ab") != null) + ", same: " + (Heroes.Wrong("dalton") != null)); foreach (var q in new[] { "shield", "wizard" }) { int i = System.Array.FindIndex(DB.Classes, c => c.id == q); if (Heroes.Of(q) == null) Heroes.Bench.Add(new Made { cls = q, i = i, name = q == "shield" ? "Mira" : "Orlen", level = q == "shield" ? 12 : 5, xp = 240, marks = 1250, fem = q == "shield" }); }
            G.ToPick(); Menus.EnterWorld(); yield return Snap("heroes_5_list", 60); Menus.Doom(Heroes.List[0].cls); yield return Snap("heroes_6_delete", 30); Heroes.Delete(Heroes.List[0].cls); G.Gone(); yield return Snap("heroes_7_after", 60); Menus.Edit(); yield return Snap("heroes_8_edit", 60); Menus.StepBack(); yield return Snap("heroes_9_back", 40); Say("left: " + Heroes.List.Count);
            Heroes.Bench = null; Menus.Force = false; Menus.Close(); G.ToCity(true); for (int i = 0; i < 40; i++) yield return null;
        }
        // the ten lords cut out, with nothing behind them, for the list of the levels and the bar of a fight
        IEnumerator Lords()
        {
            var G = Game.I; Game.God = true; var o = new GameObject("Cut out").AddComponent<Camera>(); o.enabled = false; o.allowHDR = false; o.clearFlags = CameraClearFlags.SolidColor; o.backgroundColor = new Color(0, 0, 0, 0); o.cullingMask = 1 << 31; o.fieldOfView = 16; var rt = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; o.targetTexture = rt; Time.captureDeltaTime = 1 / 30f;
            for (int fl = 1; fl <= 10; fl++)
            {
                G.Enter(fl); for (int i = 0; i < 20; i++) yield return null; Fight.StartWave(4); for (int i = 0; i < 200 && Fight.Boss == null; i++) yield return null; var B = Fight.Boss; if (B == null) { Say("no lord " + fl); continue; } B.passive = true;
                for (int i = 0; i < 120; i++) { G.hero.pos = new Vector3(0, 0, -7.5f); B.trickIn = 99; B.pos = Vector3.zero; yield return null; }
                foreach (var r in B.rig.root.GetComponentsInChildren<Renderer>(true)) r.gameObject.layer = 31; foreach (var c in FindObjectsByType<Cloth>(FindObjectsSortMode.None)) if ((c.transform.position - B.pos).magnitude < 2) foreach (var r in c.GetComponentsInChildren<Renderer>(true)) r.gameObject.layer = 31;
                // once from far to see how tall he is, then close
                var to = B.rig.root.rotation * Quaternion.Euler(0, -26, 0) * Vector3.forward; float mid = 3, high = 9; Texture2D t = null; float left = 0;
                for (int go = 0; go < 2; go++)
                {
                    var at = new Vector3(B.pos.x, mid, B.pos.z) + Vector3.Cross(Vector3.up, -to) * left; o.transform.position = at + to * (high * .5f / Mathf.Tan(8 * Mathf.Deg2Rad)); o.transform.LookAt(at); o.nearClipPlane = 1; o.farClipPlane = 120; yield return new WaitForEndOfFrame(); o.Render(); var old = RenderTexture.active; RenderTexture.active = rt; if (!t) t = new Texture2D(1024, 1024, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0); RenderTexture.active = old; if (go == 1) break;
                    var px = t.GetPixels32(); int hi = 0, lo = 1023, a0 = 1023, a1 = 0; for (int y = 0; y < 1024; y++) for (int x = 0; x < 1024; x++) if (px[y * 1024 + x].a > 40) { if (y > hi) hi = y; if (y < lo) lo = y; if (x < a0) a0 = x; if (x > a1) a1 = x; } float top = mid + (hi / 1024f - .5f) * high, foot = mid + (lo / 1024f - .5f) * high, wide = (a1 - a0) / 1024f * high; left = ((a0 + a1) / 2048f - .5f) * high; high = Mathf.Max((top - foot) * .74f, wide * 1.03f); mid = top - high * .47f; Say("lord " + fl + ", " + (top - foot).ToString("0.0") + " tall, " + wide.ToString("0.0") + " wide");
                }
                File.WriteAllBytes(Dir + "/lord_" + fl.ToString("00") + ".png", t.EncodeToPNG()); Destroy(t); yield return null;
            }
            Time.captureDeltaTime = 0; Destroy(o.gameObject); G.ToCity(true); for (int i = 0; i < 40; i++) yield return null;
        }
        // the dye table: every class in a few of its outfits, in white, black and many colours, then kept and worn in the city (DyePhotos.cs)
        IEnumerator DyeTable()
        {
            var G = Game.I; int n = 0; foreach (var q in new[] { "shield_f_4", "blade_m_3", "wizard_f_10", "archer_m_6", "healer_f_0", "necro_m_9", "warlock_f_5", "brawl_f_5", "dance_f_3", "cleric_m_0", "druid_f_0", "ironfist_m_0" })
            {
                var e = q.Split('_'); G.Choose(System.Array.FindIndex(DB.Classes, c => c.id == e[0]), e[1] == "f"); G.ToCity(true); for (int i = 0; i < 40; i++) yield return null; int set = int.Parse(e[2]);
                for (int look = 0; look < 4; look++) { Say(q + " " + Menus.DyeBench(set, look)); yield return Snap("dye_" + q + "_" + look, 30); }
                Say(q + " " + Menus.DyeKeep()); yield return Snap("dye_" + q + "_hero", 40); Menus.DyeOut(); Cam.Watch = c => { var h = G.hero; var f = Quaternion.Euler(0, h.a * Mathf.Rad2Deg, 0); c.transform.position = h.pos + f * new Vector3(.9f, 1.3f, 3f); c.transform.LookAt(h.pos + new Vector3(0, .95f, 0)); c.fieldOfView = 40; }; yield return Snap("dye_" + q + "_city", 40); Cam.Watch = null; Menus.Preview(null); yield return null; n++;
            }
            Say("dye table: " + n + " classes");
        }
        string as_ = "";
        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir); File.WriteAllText(Dir + "/report.txt", ""); errors = 0; seen.Clear(); Application.logMessageReceived += Heard; Application.runInBackground = true; In.Robot = true; UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            Game.I.ToCity(true); for (int i = 0; i < 60; i++) yield return null; var f = Dir + "/list.txt"; var all = File.Exists(f) ? File.ReadAllText(f).Split(new[] { ' ', '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries) : Menus.Previews;
            foreach (var raw in all)
            {
                string n = raw; if (n.StartsWith("as_")) { Game.I.Choose(System.Array.FindIndex(DB.Classes, c => c.id == n.Substring(3)), true); Game.I.ToCity(true); for (int i = 0; i < 60; i++) yield return null; as_ = n.Substring(3) + "_"; continue; } if (n == "move") { Move(); continue; } if (n == "heroes") { yield return Choice(); continue; } if (n == "flow") { yield return Flow(); continue; } if (n == "dyes") { yield return DyeTable(); continue; } if (n == "lords") { yield return Lords(); continue; } if (n.StartsWith("grade")) { Gfx.Take(n[5] - '0'); Set.Apply(false); Menus.Preview(null); for (int i = 0; i < 200; i++) yield return null; float t0 = Time.realtimeSinceStartup; for (int i = 0; i < 90; i++) yield return null; Say(n + ": " + ((Time.realtimeSinceStartup - t0) / 90 * 1000).ToString("0.00") + " ms a picture"); } else Menus.Preview(n);
                for (int i = 0; i < 30; i++) yield return null; if (n.Contains("+")) yield return new WaitForSecondsRealtime(1.3f); yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(1); File.WriteAllBytes(Dir + "/" + as_ + n + ".jpg", t.EncodeToJPG(92)); Destroy(t); yield return null; Menus.Preview(null); yield return null;
            }
            Say("Finished. Errors: " + errors); UnityEditor.EditorApplication.isPlaying = false;
        }
    }
}
#endif
