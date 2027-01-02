// The nights when the crystal over Lantern Square turns from green to violet: the first act of the campaign (Owen, 1 January: "the main quests need to feel better, it just feels like a side quest").
// A step of the story with the event "siege" begins by itself when the hero comes near the crystal tower: a short scene (Cine.cs), everybody runs (Towns.cs), then it is night, the street is empty, and hollow guards come down from the crystal in beams of light, in waves. (Not out of the portal: that is only for runs into the Spire, Owen.) Each one beaten counts for the step.
// Who falls stands up again beside the fountain, and those already beaten stay beaten. Who walks away finds the rest of them waiting when he comes back. Only this hero sees it: the others in the world go on with their day.
// Also here: the crystal at the very top of the great tower, which shoots a beam across the sky into the crystal of the city (Owen: the top of the tower shoots the enemies down into the city, in step with the crystal there), the trembling of the ground in between, and the guards that stand round Tilda on the dark road (Rescue in Wild.cs).
// To change a night: "Nights" below. What is said and done stands in Resources/SpireMenus/menus.json, storyNew, chapters 1 to 9.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    /// a guard of the old watch who has come down in the light. Inside the armour there is nobody
    public class Hollow : Foe
    {
        readonly int level; public override int Lv { get { return level; } } public override bool Hunting { get { return Alive && st != "spawn"; } }
        public Hollow(string type, Vector3 at, float share, float hard, int level, bool captain) : base(type, at, 1, share) { this.level = level; name = captain ? "Hollow captain" : "Hollow guard"; power = hard; cool = UnityEngine.Random.Range(.8f, 2.2f); }
    }

    public class GateNight : MonoBehaviour
    {
        class Night { public string id; public string[] waves; public float share, hard; public int level; public string scene, over; }
        // g: a guard, s: a quick one, c: one with a staff, C: the captain. Together as many as the step asks for
        static readonly Night[] Nights = {
            new Night { id = "night1", waves = new[] { "gg", "gsg" }, share = .42f, hard = .45f, level = 1, scene = "night1", over = "The square is quiet" },
            new Night { id = "night2", waves = new[] { "gsg", "gcs", "gC" }, share = .5f, hard = .6f, level = 2, scene = "night2", over = "The lanterns hang still" },
            new Night { id = "night3", waves = new[] { "gsgs", "gcgs", "gsgC" }, share = .6f, hard = .7f, level = 3, scene = "night3", over = "The crystal is dark" } };
        /// the middle of it: everybody runs from here
        public static readonly Vector3 Center = new Vector3(0, 0, 25); static readonly Vector3 Gate = Center;
        /// how hard the ground shakes just now, 0 to 1 (SwingLamps.cs). Panic: everybody runs
        public static float Rumble { get; private set; } public static bool Panic { get; private set; } static float beat;
        /// how far the crystal has turned in the scene, 0 to 1
        static float opened = 1;
        /// it is one of those nights: the weapon counts in the city, and the street is empty
        public static bool On { get; private set; }
        static GateNight I; static Night now; static int wave, left, got; static float wait, look, tremble = 40, shiver, after; static readonly List<Hollow> men = new List<Hollow>(); static readonly HashSet<string> shown = new HashSet<string>(); static string why = ""; static bool broken;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Zero() { On = Panic = false; Rumble = beat = 0; opened = 1; now = null; men.Clear(); shown.Clear(); broken = false; tremble = 40; shiver = 0; away.Clear(); road.Clear(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Application.isBatchMode || !Game.I) return; var g = new GameObject("Gate night"); DontDestroyOnLoad(g); I = g.AddComponent<GateNight>(); }

        static GoalD Step() { if (!Quests.New) return null; var q = Quests.Get("s"); if (q == null || q.on != 1) return null; for (int i = 0; i < q.goals.Length; i++) if (q.goals[i].e == "siege" && q.have[i] < q.goals[i].n && Quests.Due(q, i)) { got = q.have[i]; return q.goals[i]; } return null; }
        static bool Ready { get { var P = Game.I.hero; return P != null && !P.down && Game.Now == Mode.City && Isle.I && !Isle.Outside(P.pos) && !Hud.Open && !MapView.Open && !Menus.Busy && !Cine.On && !Loading.On && !Inside.On && !Cave.On && !Inn.In && !Duel.On; } }
        void Update()
        {
            if (broken || Game.I == null || Game.Building || Game.I.hero == null) return; try { Step(Mathf.Min(Time.deltaTime, .05f)); } catch (Exception e) { broken = true; Debug.LogException(e); try { End(); } catch (Exception) { } }
        }
        static void Step(float dt)
        {
            var P = Game.I.hero; beat = Mathf.Max(0, beat - dt * .55f); Rumble = Mathf.Lerp(Rumble, Mathf.Max(On && Cine.On ? Cine.Quake : 0, Mathf.Max(beat, shiver > 0 ? .5f * Mathf.Clamp01(shiver) : 0)), 1 - Mathf.Exp(-6 * dt)); if (opened < 1) { /* the square, up the tower, its top wakes and lets go, the crystal of the city stops the beam */ int n_ = Cine.ShotNo; float s_ = Cine.Into, o_ = opened; opened = !Cine.On ? 1 : n_ < 2 ? 0 : n_ == 2 ? .34f * Mathf.Clamp01(s_ / 5) : s_ < 2.6f ? .34f + .30f * Mathf.Clamp01(s_ / 2.4f) : .64f + .36f * Mathf.Clamp01((s_ - 2.6f) / 2); if (o_ < .64f && opened >= .64f && Cine.On) { flare = 1.3f; beat = 1; Sfx.Play("boom", .7f, .7f); Sfx.Play("bell", .4f, .6f); Fx.Shock(Crystal, 18, Cine.Glow, .9f); Fx.Burst(Crystal, 50, Cine.Glow, 10, 2, 1.2f, .18f); } } Light(dt, P); if (men.Count > 0) Lanterns(men, dt); if (road.Count > 0) Lanterns(road, dt); if (!On) { Empty(false, P); if ((look -= dt) > 0) return; look = .4f; if (!Ready || In.Robot && !Test) return; var g = Step(); if (g == null || (P.pos - Gate).sqrMagnitude > g.r * g.r) return; var n = Array.Find(Nights, q => g.w.Length > 0 && q.id == g.w[0]); if (n == null) return; Open(n); return; }
            if (now == null) { On = false; return; } if (Game.Now != Mode.City || Inside.On || Cave.On || Inn.In || Loading.On || Isle.Outside(P.pos) || (P.pos - Gate).sqrMagnitude > 62 * 62) { if (Game.Now == Mode.City && !Loading.On) Menus.Say("They stay under the tower. They are waiting"); End(); return; }
            Empty(true, P); if (Cine.On) { wait = 1.1f; return; } Weather.FixHour = 23.2f; Weather.FixKind = 1;
            men.RemoveAll(m => m.gone || !Fight.Foes.Contains(m) && m.Alive); int up = 0; foreach (var m in men) if (m.Alive) up++; if (Hud.Paused) return;
            if (after > 0) { after -= dt; if (after <= 0) { var s = now.over; after = -1; Cine.Blink(() => { End(); Menus.Say(s); }); } return; } if (after < 0) return;
            if (up > 0 || (wait -= dt) > 0) return; if (Step() == null) { after = 1.6f; return; }
            // the next wave: whoever was beaten before, on the last try, does not come again
            string all = string.Join("", now.waves); int from = 0; wave = 0; while (wave < now.waves.Length && from + now.waves[wave].Length <= got) from += now.waves[wave++].Length; if (wave >= now.waves.Length) { after = 1.6f; return; }
            string w = all.Substring(got, from + now.waves[wave].Length - got); for (int i = 0; i < w.Length; i++) Man(w[i], new Vector3((i - (w.Length - 1) * .5f) * 2.4f, 0, 26.5f + 1.6f * (i % 2)), now); wait = 1.5f; Wild.Stir(); Hud.Note(w.IndexOf('C') >= 0 ? "Their captain" : wave == 0 ? "They come down in the light" : "More of them", 2); Sfx.Play("boom", .5f, .7f); Fight.Shake(.35f); beat = .8f; Sfx.Play("bell", .35f, .6f);
        }
        static void Open(Night n)
        {
            var P = Game.I.hero; Steed.Drop(); now = n; On = true; wave = 0; wait = .6f; after = 0; why = n.id; men.Clear(); Panic = true; beat = 1; Sfx.Play("crowd", .5f); if (Quests.Me.s == 0) opened = 0; if (shown.Add(n.id)) Cine.Show(n.scene); else { Hud.Note("The crystal turns again", 2.4f); Cine.Blink(null); }
        }
        static void End() { foreach (var m in men) if (!m.gone) { m.Remove(); Fight.Foes.Remove(m); } men.Clear(); if (Fight.Lock is Hollow) Fight.Lock = null; if (On) { Weather.FixHour = -1; Weather.FixKind = -1; } if (Panic) { Panic = false; Towns.Calmed(); } On = false; now = null; look = 2; }
        static void Man(char k, Vector3 at, Night n) { var m = Make(k, at, n.share, n.hard, n.level); men.Add(m); m.paid = () => { Quests.Do("siege", why); Fight.P.GainXp(m.name == "Hollow captain" ? 60 : 14, true); }; }
        internal static Hollow Make(char k, Vector3 at, float share, float hard, int level) { Game.I.Keep(ref at); bool big = k == 'C'; var m = new Hollow(k == 's' ? "skirm" : k == 'c' ? "caster" : "grunt", at, big ? share * 3.4f : share, big ? hard * 1.3f : hard, level + (big ? 1 : 0), big); Fight.Foes.Add(m); Fx.Burst(at + Vector3.up * .3f, 26, Cine.Glow, 4, -2); if (level < 9 && On) Beam(at); return m; }
        // each of them carries a lantern of the old watch at the belt: so one sees them in the dark
        static float lit; static void Lanterns(List<Hollow> L, float dt) { lit -= dt; bool now_ = lit <= 0; if (now_) lit = .2f; foreach (var m in L) { if (!m.Alive || m.rig == null) continue; var q = m.pos + Vector3.up * (.95f + m.height) + Quaternion.Euler(0, m.a * Mathf.Rad2Deg, 0) * new Vector3(.34f, 0, .16f); Fx.Dot(q, .15f, new Color(1, .82f, .48f), .95f); Fx.Dot(q, .62f, new Color(1, .62f, .28f), .34f); if (now_) Fx.Light(q + Vector3.up * .5f, 4.2f, new Color(1, .66f, .34f), .26f, 1.1f); } }
        /// the hero fell in the square. True: he is helped up here (Wild.Fell)
        public static bool Fell()
        {
            if (!On) return false; Hud.Note("You fall. Somebody drags you behind the fountain", 3.2f); Fight.Later(3.2f, () => { var P = Fight.P; P.down = false; P.hp = 75; P.inv = 3; P.pos = new Vector3(-5.5f, 0, 7.5f); Game.I.Keep(ref P.pos); Fight.Lock = null; }); return true;
        }

        // ---- an empty street: everybody has run indoors. Whoever is not in sight comes back first ----
        static readonly List<KeyValuePair<GameObject, int>> away = new List<KeyValuePair<GameObject, int>>(); static float scan;
        static void Empty(bool on, Hero P)
        {
            if (!on && away.Count == 0) return; if ((scan -= Time.deltaTime) > 0) return; scan = on ? .8f : .3f; if (!on) { Cam.C.cullingMask |= 1 << Cine.Nobody; foreach (var a in away) if (a.Key) a.Key.layer = a.Value; away.Clear(); return; }
            Cam.C.cullingMask &= ~(1 << Cine.Nobody); var mine = P.rig.root; var osric = new Vector3(16.5f, 0, -19); var F = Quests.Folk; foreach (var r in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (r.gameObject.layer == Cine.Nobody || r.transform.IsChildOf(mine) || Towns.Mine(r.transform)) continue; var c = r.bounds.center; if ((c - P.pos).sqrMagnitude > 80 * 80) continue; var up = r.transform.parent; while (up != null && up.name != "Person") up = up.parent; if (up == null) continue; c = up.position; if (new Vector2(c.x - osric.x, c.z - osric.z).magnitude < 3 || F != null && Array.Exists(F, f => new Vector2(f.x - c.x, f.z - c.z).magnitude < 3) || men.Exists(m => m.rig != null && m.rig.root && r.transform.IsChildOf(m.rig.root))) continue;
                if (up.parent != null && !mine.IsChildOf(up.parent) && up.parent.childCount < 12) up = up.parent; foreach (var q in up.GetComponentsInChildren<Transform>(true)) if (q.gameObject.layer != Cine.Nobody) { away.Add(new KeyValuePair<GameObject, int>(q.gameObject, q.gameObject.layer)); q.gameObject.layer = Cine.Nobody; }
            }
        }

        // ---- those who stand round the lamp post on the dark road, and look up ----
        static readonly List<Hollow> road = new List<Hollow>();
        public static bool Near(Vector3 at, float r) { foreach (var m in road) if (m.Alive && (m.pos - at).magnitude < r) return true; return false; }
        public static void Stand(Vector3 at, int n) { Leave(); for (int i = 0; i < n; i++) { var q = at + Quaternion.Euler(0, 30 + i * 360f / n, 0) * Vector3.forward * 3.4f; var m = Make(i == 1 ? 's' : 'g', q, .45f, .5f, 1); m.paid = () => Fight.P.GainXp(14, true); road.Add(m); } }
        public static void Leave() { foreach (var m in road) if (!m.gone) { m.Remove(); Fight.Foes.Remove(m); } road.Clear(); }

        // ---- the crack, and the ground that will not keep still ----
        // how far it has come: 0 before the first night, 1 to 9 through the act, and it stays as it is until the bell rings again
        public static int Stage { get { if (!Quests.New) return 0; var q = Quests.Me; if (q == null) return 0; if (q.s > 8 || Crystals.Clean(0)) return 0; /* from then on: Crystals.cs */ return q.s > 0 ? Mathf.Min(9, q.s) : q.story.on > 0 && q.story.part > 0 || On ? 1 : 0; } }
        /// the crystal on the tower over Lantern Square, and the one at the top of the great tower that feeds it
        public static readonly Vector3 Crystal = new Vector3(0, 29, 64); static readonly Vector3 Top = new Vector3(0, 2812, -864);
        static float flare, bright;
        static void Light(float dt, Hero P)
        {
            int k = Stage; if (k == 0 || Game.Now != Mode.City || !Isle.I || Inside.On || Cave.On || Inn.In || Loading.Hides) return; var eye = Cam.C.transform.position; float T = Time.time, far = (eye - Crystal).magnitude, clean_ = Crystals.SquareTurned; var Glow = Color.Lerp(Cine.Glow, new Color(.36f, 1, .66f), clean_); flare = Mathf.MoveTowards(flare, 0, dt * .6f); float open_ = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.62f, 1, opened)), came = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.22f, .64f, opened)) * (1 - Crystals.SquareGone), woke = Mathf.Clamp01(opened * 4), beat = .5f + .5f * Mathf.Sin(T * (On ? 5.2f : 1.3f)), hard = (On ? .75f : .25f + .035f * k) * open_;
            if (far < 420)
            {
                // the crystal itself: its green drowns in violet, the harder the further the story has come
                var q = Crystal; Fx.Dot(q, 2.1f + .25f * beat, Glow, (.55f + .4f * hard) * open_); Fx.Dot(q, (5.5f + 2.5f * beat + 9 * flare) * (.6f + hard), Glow, (.16f + .26f * hard + .4f * flare) * open_); Fx.Dot(q, 1.1f, Color.white, .5f * hard + flare); for (int i = 0; i < 2; i++) Fx.Star(q, (3.4f + 1.5f * beat + 7 * flare) * (.5f + hard), T * (.25f - i * .6f), Glow, .35f * hard + .5f * flare);
                if (UnityEngine.Random.value < dt * (On ? 26 : 5)) { var o = UnityEngine.Random.onUnitSphere * (2 + 2 * hard); Fx.Burst(q + o, 1, Glow, 1.2f, On ? 1.5f : .2f, 1.8f, .16f); } if (On) Fx.Light(q, 26, Glow, .12f, 1.3f * hard);
            }
            // the one at the top of the great tower, which wakes first
            { float tf = (eye - Top).magnitude, big = Mathf.Max(1, tf * .0011f); Fx.Dot(Top, (16 + 5 * beat + 26 * flare) * big, Cine.Glow, (.34f + .3f * flare) * woke); Fx.Dot(Top, 5 * big, Color.white, .7f * woke); for (int i = 0; i < 2; i++) Fx.Star(Top, (30 + 12 * beat + 40 * flare) * big, T * (.2f - i * .5f), Cine.Glow, .42f * woke); if (tf < 400 && UnityEngine.Random.value < dt * 30 * woke) Fx.Burst(Top + UnityEngine.Random.onUnitSphere * 9, 1, Cine.Glow, 5, .5f, 1.6f, .7f); }
            // and the beam between the two: thin, straight, and there by day as well
            { bool on_ = On || Cine.On || shiver > 0 || Quests.Me.s == 1 && Quests.Me.story.part > 0 || Quests.Me.s == 8 && Quests.Me.story.part == 2; bright = Mathf.MoveTowards(bright, on_ ? 1 : 0, dt * 2.5f); } /* it strikes, and does not stay */ if (came > 0 && bright > 0) { float w = (On ? .34f : .17f) + .018f * k + .5f * flare, a = bright * ((On ? .5f : .22f) + .03f * k + .35f * flare) * (.75f + .25f * beat) * (Weather.Night > .4f ? 1 : .75f); var d = Crystal - Top; const int n = 9; for (int i = 0; i < n; i++) { float u = 1 - Mathf.Pow(1 - i / (float)n, 2.2f), v = 1 - Mathf.Pow(1 - (i + 1f) / n, 2.2f); if (u >= came) break; v = Mathf.Min(v, came); var p = Top + d * u; var e = Top + d * v; float wa = Wide(p, eye, w), wb = Wide(e, eye, w); Fx.Strip(p, e, wa * 3.4f, wb * 3.4f, Cine.Glow, a * .36f, a * .36f); Fx.Strip(p, e, wa, wb, Color.Lerp(Cine.Glow, Color.white, .5f), a, a); } if (came < 1) { var h = Top + d * came; float z = Mathf.Max(3, (h - eye).magnitude * .03f); Fx.Dot(h, z * 2.4f, Cine.Glow, .8f); Fx.Star(h, z * 3, T * 3, Color.white, .8f); } }
            // now and then the ground trembles with it
            if (shiver > 0) { shiver -= dt; Fight.Shake(.22f * Mathf.Clamp01(shiver)); if (UnityEngine.Random.value < dt * 7) { var q = P.pos + new Vector3(UnityEngine.Random.Range(-7f, 7f), 0, UnityEngine.Random.Range(-7f, 7f)); Fx.Dust(q, 3, 1.4f); } }
            if (k > 9 || On || Cine.On || Hud.Open || Menus.Busy || Isle.Outside(P.pos) || In.Robot) return; if ((tremble -= dt) > 0) return; tremble = UnityEngine.Random.Range(190f, 330f) - 9 * k; shiver = 1.9f; flare = .5f; Sfx.Play("boom", .28f, .55f); if (UnityEngine.Random.value < .5f) Hud.Note("The crystal hums, and the ground with it", 2.2f);
        }
        // never thinner than a thread, however far off
        internal static float Wide(Vector3 p, Vector3 eye, float w) { return w * Mathf.Max(1, (p - eye).magnitude / 70); }
        // a bolt that runs down the great beam, through the crystal of the city, and down to where one of them lands
        internal static void Beam(Vector3 at, Vector3? by = null) { var Crystal = by ?? GateNight.Crystal; flare = Mathf.Min(1.2f, flare + .5f); var to = at; Fx.Add(.34f, k => { var h = Vector3.Lerp(Top, Crystal, Mathf.Sqrt(k)); var b = Vector3.Lerp(Top, Crystal, Mathf.Sqrt(Mathf.Max(0, k - .25f))); var eye = Cam.C.transform.position; Fx.Strip(b, h, Wide(b, eye, .2f), Wide(h, eye, 1.1f), Color.white, .2f, 1); Fx.Dot(h, Wide(h, eye, 2.2f), Cine.Glow, 1); }); Fx.Add(.9f, k => { float w = (1 - k) * (.5f + .25f * Mathf.Sin(k * 40)); Fx.Strip(Crystal, to, w * .8f, w * 1.5f, Cine.Glow, .75f * (1 - k), .9f * (1 - k)); Fx.Strip(Crystal, to, w * .25f, w * .5f, Color.white, .9f * (1 - k), 1 - k); }); Fx.Pillar(at, 1.1f, Cine.Glow, .8f); Fx.Shock(at + Vector3.up * .05f, 3.2f, Cine.Glow, .55f); Fx.Light(at + Vector3.up * 2, 9, Cine.Glow, .5f, 1.8f); }
        public static bool Test;
#if UNITY_EDITOR
        // ---- the whole act played by itself, with pictures: menu Spire > Try the first act. A new, empty journal that is never saved ----
        const string Flag = "Temp/spire-act", Dir = "Self-test/act"; static int errors;
        [UnityEditor.MenuItem("Spire/Try the first act", priority = 33)] static void Run_() { if (Application.isPlaying) return; System.IO.File.WriteAllText(Flag, ""); UnityEditor.EditorApplication.ExecuteMenuItem("Spire/Open the test"); UnityEditor.EditorApplication.isPlaying = true; }
        static void Log_(string s) { System.IO.File.AppendAllText(Dir + "/report.txt", s + "\n"); }
        static void Heard(string s, string k, LogType t) { if (t == LogType.Exception || t == LogType.Error || t == LogType.Assert) { errors++; if (errors < 12) Log_("ERROR " + s + "\n" + k); } }
        static System.Collections.IEnumerator Snap(string n) { yield return new WaitForEndOfFrame(); var p = ScreenCapture.CaptureScreenshotAsTexture(1); System.IO.File.WriteAllBytes(Dir + "/" + n + ".jpg", p.EncodeToJPG(86)); Destroy(p); yield return null; }
        static System.Collections.IEnumerator Secs(float s) { for (float e = Time.unscaledTime + s; Time.unscaledTime < e;) yield return null; }
        System.Collections.IEnumerator Start()
        {
            Test = false; if (!System.IO.File.Exists(Flag)) yield break; System.IO.File.Delete(Flag); System.IO.Directory.CreateDirectory(Dir); System.IO.File.WriteAllText(Dir + "/report.txt", ""); errors = 0; Application.logMessageReceived += Heard; Application.runInBackground = true; In.Robot = true; var G = Game.I; while (Game.Building) yield return null;
            G.Choose(Array.FindIndex(DB.Classes, c => c.id == "blade"), true); G.ToCity(true); G.hero.pos = new Vector3(0, 0, 11); for (float e = Time.unscaledTime + 30; Time.unscaledTime < e && Towns.There < 12;) yield return null; Log_("people of the town there: " + Towns.There); Menus.Force = true; Test = true; Quests.Bench(new QuestS { act = 1 }); var P = G.hero; int steps = 0;
            for (int c = 0; c < 9; c++)
            {
                var q = Quests.Get("s"); Log_("== " + (c + 1) + " " + q.name + ", from " + q.giver); var gv = Array.Find(MD.F.givers, v => v.n == q.giver); var gp = Giver.Place(gv); P.pos = gp + (new Vector3(0, 0, 0) - gp).normalized * 3; Cam.Yaw = Mathf.Atan2(gp.x - P.pos.x, gp.z - P.pos.z) + .5f; Cam.Pitch = .1f; yield return Secs(1.2f); Log_("   mark " + Quests.Mark(gv) + " campaign " + Quests.MarkMain(gv)); Quests.Accept("s"); int part = -1, tries = 0;
                while (Quests.Me.s == c && tries++ < 60)
                {
                    q = Quests.Get("s"); P = G.hero; if (q.on == 2) { Log_("   asks: " + q.text + " -> " + q.choices[c % q.choices.Length].l); Quests.Choose("s", c % q.choices.Length); yield return null; continue; } if (q.part != part) { part = q.part; Log_("  part " + (part + 1) + " of " + q.parts + ", " + q.goals.Length + " steps"); }
                    int i = 0; while (i < q.goals.Length && (q.have[i] >= q.goals[i].n || !Quests.Due(q, i))) i++; if (i >= q.goals.Length) { yield return Secs(.3f); continue; } var g = q.goals[i]; steps++; string tag = (c + 1) + "-" + (part + 1) + "-" + g.e;
                    if (g.e == "siege")
                    {
                        P.pos = new Vector3(-1.2f, 0, 18.5f); P.a = 0; string fled = "", lean = ""; float t0 = Time.unscaledTime, shot = 0; int n = 0; bool film = false; while (Quests.Me.s == c && Quests.Get("s").part == part && Quests.Get("s").on == 1 && Quests.Get("s").have[i] < g.n && Time.unscaledTime - t0 < 90) { if (Cine.On) { if (!film && Cine.Into > 2.4f) { film = true; fled = Towns.Fled(); lean = SwingLamps.Lean_.ToString("0"); yield return Snap(tag + "-film"); } yield return null; continue; } Cam.Yaw = .1f; Cam.Pitch = -.06f; P.hp = 100; var up = Fight.Foes.FindAll(f => f.Hittable); if (up.Count > 0) { shot += Time.unscaledDeltaTime; if (shot > 1.7f) { shot = 0; if (n < 4) yield return Snap(tag + "-" + ++n); foreach (var f in up) f.Hurt(99999, 0, 0, 0, true); } } yield return null; }
                        Log_("    siege " + g.w[0] + ": " + (Time.unscaledTime - t0).ToString("0") + " s, now part " + (Quests.Get("s") != null ? Quests.Get("s").part + 1 : 0) + ", foes left " + Fight.Foes.Count + "; in the scene: " + fled + ", lanterns lean " + lean + " degrees of " + SwingLamps.Count); yield return Secs(4.5f); Log_("    night over " + !On + ", hidden people " + away.Count + ", hour fixed " + Weather.FixHour); continue;
                    }
                    if (g.e == "free")
                    {
                        P.pos = new Vector3(g.x, 0, g.z + 9); G.Keep(ref P.pos); Cam.Yaw = Mathf.PI; Cam.Pitch = .12f; yield return Secs(2.5f); yield return Snap(tag); Log_("    guards " + Fight.Foes.FindAll(f => f is Hollow).Count); foreach (var f in Fight.Foes.ToArray()) if (f is Hollow) f.Hurt(99999, 0, 0, 0, true); yield return Secs(.6f); P.pos = new Vector3(g.x, 0, g.z + 1.5f); G.Keep(ref P.pos); yield return Secs(.5f); var h = Wild.Here; Log_("    here: " + (h != null ? h.say : "nothing")); if (h != null && h.say.StartsWith("Free")) h.go(); else Quests.Do("free", g.w[0]); yield return null; continue;
                    }
                    if (g.x != 0 || g.z != 0) { P.pos = new Vector3(g.x, 0, g.z + 2.5f); G.Keep(ref P.pos); Cam.Yaw = Mathf.PI; } yield return Secs(g.e == "hold" || g.e == "lead" ? 1.3f : .3f); if (g.e == "hold" || g.e == "lead") yield return Snap(tag + "-" + g.w[0]); if (Quests.Me.s != c || Quests.Get("s").part != part || Quests.Get("s").have[i] >= g.n) continue; if (g.nd != null) foreach (var s in g.nd) { int k; var it = MD.Key(s, out k); Bag.Put(it, k, true); } Log_("    " + g.e + " " + (g.w.Length > 0 ? g.w[0] : "") + " x" + (g.n - q.have[i])); Quests.Do(g.e, g.w.Length > 0 ? g.w[0] : "", g.n - q.have[i]); yield return null;
                }
                Log_(Quests.Me.s == c + 1 ? "   done" : "   STUCK at part " + (part + 1)); if (Quests.Me.s == c) break; yield return Secs(.5f);
            }
            P.pos = new Vector3(0, 0, 12); Cam.Yaw = .05f; Cam.Pitch = -.25f; yield return Secs(5); yield return Snap("crystal-day"); P.pos = new Vector3(0, 0, -150); G.Keep(ref P.pos); Cam.Yaw = Mathf.PI; Cam.Pitch = .02f; yield return Secs(3); yield return Snap("line-south"); P.pos = new Vector3(0, 0, 12); yield return Secs(1); Cine.Show("act1"); int shots = 0; float last = -9; while (Cine.On) { if (Cine.Into > 3 && Time.unscaledTime - last > 7) { last = Time.unscaledTime; yield return Snap("film-act1-" + ++shots); } yield return null; }
            var tl = new List<string>(); for (int i = 0; i < MD.F.tales.Length; i++) if (!string.IsNullOrEmpty(Quests.Tale(i).id) && Quests.Tale(i).id[0] == 'e') tl.Add(Quests.Tale(i).n + (Quests.Open(i) ? " open" : " closed")); Log_("errands: " + string.Join(", ", tl.ToArray())); Log_("steps " + steps + ", errors " + errors + "\nfinished"); Application.logMessageReceived -= Heard; Test = false; Menus.Force = false; In.Robot = false; UnityEditor.EditorApplication.isPlaying = false;
        }
#endif
    }
}
