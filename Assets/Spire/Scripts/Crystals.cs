// The five crystals of Floor One, and how they are purified: the thread of the whole campaign (Owen, 1 January: "You can have the main quest purifying the crystals for each floor"; "have the crystal stop the beam during the end of the shot").
// Each act ends at one of them: over Lantern Square, in Fernshade, on the hill of Ragged Tooth, above the Broadmere, and at the foot of the great stair. The light from the very top of the great tower has turned them violet.
// A step of the story with the event "cleanse" (w: the crystal) is done here: go up to it, press E, and stay close while it comes clean. The hollow guards come down to stop it, in three waves, and while one of them stands beside the crystal nothing moves. Who falls or walks away keeps what was done.
// When it is clean there is a short scene: the crystal turns green, holds the beam off, and the beam breaks. The first one is over the square, where the fight has just been fought: that one needs no waves.
// A clean crystal is a place where one wakes after a fall (Wild.Fell), and it stands on the map. The gate of the great tower stays shut until all five are clean (Cave.cs asks Shut): five small crystals over the gate show how many are.
// Each is harder than the one before, and the last three end with a warden, a small boss with a bar of its own. The beam from the top is seen only when it strikes: at a wave, in the scenes, and now and then from afar (Owen: "you dont need to have the lasers stay zapping the tower").
// To add the crystals of another floor: "All" below, and a step "cleanse" in menus.json. By Jerry Jr
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    /// a warden of the old watch: the small boss that guards a crystal. W in a wave
    public class Warden : Foe
    {
        readonly int level; public override int Lv { get { return level; } } public override bool Hunting { get { return Alive && st != "spawn"; } }
        public Warden(string name, Vector3 at, float share, float hard, int level) : base("boss", at, 1, share) { this.level = level; this.name = name; power = hard; cool = 1.4f; }
    }

    public class Crystals : MonoBehaviour
    {
        // share, hard: how much life and how hard a blow its guards have, against those of the Spire's first level. boss: the name of the warden
        class One { public string id, name, boss; public Vector3 at; public int chapter, level; public float share, hard, big; public string[] waves; public string said; }
        // chapter: counted from 0. at: where it stands (the first hangs over the tower in the square)
        static readonly One[] All = {
            new One { id = "square", name = "The crystal of Lantern Square", at = new Vector3(0, 0, 38), chapter = 8, level = 3, waves = new string[0], said = "One light goes out." },
            new One { id = "wood", name = "The crystal of Fernshade", at = new Vector3(-70, 0, -408), chapter = 15, level = 5, share = .5f, hard = .6f, waves = new[] { "gs", "gsg", "gcC" }, said = "In the wood, something takes a deep breath." },
            new One { id = "hill", name = "The crystal of Ragged Tooth", boss = "Warden of the Lamps", big = .26f, at = new Vector3(-44, 0, -655), chapter = 20, level = 9, share = .65f, hard = .75f, waves = new[] { "gsg", "gcsg", "Ws" }, said = "Three fires, and now a light that is no sign at all." },
            new One { id = "lake", name = "The crystal of the Broadmere", boss = "Warden of the Locks", big = .42f, at = new Vector3(222, 0, -1220), chapter = 24, level = 13, share = .8f, hard = .9f, waves = new[] { "gsg", "gcgs", "sscC", "Wcc" }, said = "The water lies still. Even the bell waits." },
            new One { id = "stair", name = "The crystal at the great stair", boss = "Warden of the Last Hour", big = .62f, at = new Vector3(34, 0, -636), chapter = 28, level = 18, share = .95f, hard = 1.05f, waves = new[] { "gsgs", "gcsgc", "CgC", "ssgcc", "Wgsc" }, said = "The last of the five.\nAnd the gate of the great tower is open." } };
        public static int Count { get { return All.Length; } }
        static readonly Color Green = new Color(.36f, 1, .66f); static readonly Vector3 Top = new Vector3(0, 2812, -864); const float Up = 4.2f, Reach = 15;

        static Crystals I; static int now = -1, film = -1, sent; static float charge, rest, calm, blocked, flare, shown; static readonly float[] kept = new float[8]; static readonly List<Foe> men = new List<Foe>(); static bool broken, rang; static GoalD goal; static float look, strike = 9, until = 25; static int struck = -1;
        static readonly GameObject[] stand = new GameObject[8]; static readonly MeshFilter[] body = new MeshFilter[8]; static Mesh violet, green, foot; static Material skin, stone;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Zero() { now = film = -1; sent = 0; charge = rest = calm = blocked = flare = shown = 0; strike = 9; until = 25; struck = -1; Array.Clear(kept, 0, 8); men.Clear(); broken = rang = false; goal = null; look = 0; Array.Clear(stand, 0, 8); Array.Clear(body, 0, 8); violet = green = foot = null; skin = stone = null; test = -1; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Application.isBatchMode || !Game.I) return; var g = new GameObject("Crystals"); DontDestroyOnLoad(g); I = g.AddComponent<Crystals>(); I.useGUILayout = false; }
        static int test = -1;

        // ---- the gate of the great tower, and where one wakes ----
        /// the gate is shut: the story has crystals left
        public static bool Shut { get { return Quests.New && !In.Robot && !Game.OpenAll && Cleaned < All.Length; } }
        /// of all clean crystals the nearest, if it is nearer than what was found so far
        public static bool Wake(Vector3 from, ref float best, ref Vector3 to) { bool any = false; for (int i = 1; i < All.Length; i++) { if (!Clean(i)) continue; var q = new Vector3(All[i].at.x, 0, All[i].at.z) + new Vector3(2.6f, 0, 3.4f); float d = new Vector2(from.x - q.x, from.z - q.z).magnitude; if (d < best) { best = d; to = q; any = true; } } return any; }
        public static void Pins(Action<Vector2, string, string> add) { if (!Known) return; for (int i = 1; i < All.Length; i++) add(new Vector2(All[i].at.x, All[i].at.z), All[i].name, Clean(i) ? "Clean. You wake here when you fall close by" : "It burns violet"); }
        static void Gate(Vector3 eye, float dt)
        {
            var c = new Vector3(0, 7, -697.5f); if ((eye - c).sqrMagnitude > 170 * 170) return; Meshes_(); for (int i = 0; i < All.Length; i++) { float w = (i - (All.Length - 1) * .5f) * .52f; var p = c + new Vector3(Mathf.Sin(w) * 7.5f, Mathf.Cos(w) * 7.5f + .12f * Mathf.Sin(Time.time + i), 0); bool clean = Clean(i); Graphics.RenderMesh(new RenderParams(skin) { worldBounds = new Bounds(p, Vector3.one * 3) }, clean ? green : violet, 0, Matrix4x4.TRS(p, Quaternion.Euler(0, Time.time * 20 + i * 40, 0), Vector3.one * .72f)); Fx.Dot(p, 1.1f, clean ? Green : Cine.Glow, clean ? .4f : .2f); }
        }

        // ---- how far the story is ----
        /// this crystal is clean already
        public static bool Clean(int i) { if (test >= 0) return i < test; if (!Quests.New) return false; var q = Quests.Me; if (q == null) return false; int c = All[i].chapter; if (q.s != c) return q.s > c; var P = Quests.Chapter(c).p; for (int k = 0; k < P.Length; k++) foreach (var o in P[k].o) if (o.e == "cleanse") return q.story.on > 0 && q.story.part > k; return false; }
        public static int Cleaned { get { int n = 0; for (int i = 0; i < All.Length; i++) if (Clean(i)) n++; return n; } }
        /// one can see that there are others: from the moment the first one is clean
        static bool Known { get { return test >= 0 || Quests.New && Quests.Me != null && Clean(0); } }
        static void Want() { goal = null; var q = Quests.Get("s"); if (!Quests.New || q == null || q.on != 1) return; for (int i = 0; i < q.goals.Length; i++) if (q.goals[i].e == "cleanse" && q.have[i] < q.goals[i].n && Quests.Due(q, i)) { goal = q.goals[i]; return; } }
        static int Which(GoalD g) { return g == null || g.w.Length == 0 ? -1 : Array.FindIndex(All, a => a.id == g.w[0]); }
        static Vector3 Ground(int i) { var a = All[i].at; return i == 0 || !Isle.I ? a : new Vector3(a.x, Isle.I.Floor(a.x, a.z), a.z); }
        static Vector3 Heart(int i) { return i == 0 ? GateNight.Crystal : Ground(i) + Vector3.up * (Up + .22f * Mathf.Sin(Time.time * .9f + i * 2)); }

        // ---- the scene at the end: 0 violet and lit, 1 clean, the beam gone ----
        static float Turned { get { return film < 0 ? 0 : Cine.ShotNo > 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.9f, 2.5f, Cine.Into)); } }
        static float Broken_ { get { return film < 0 ? 0 : Cine.ShotNo > 0 ? .3f + .7f * Mathf.Clamp01(Cine.Into / 3) : .3f * Mathf.Clamp01((Cine.Into - 3.1f) / 1.6f); } }
        /// how far the crystal over the square has turned, and how much of its beam is gone, while its scene runs (GateNight.Light)
        public static float SquareTurned { get { return film == 0 ? Turned : 0; } } public static float SquareGone { get { return film == 0 ? Broken_ : 0; } }

        // ---- what one can do (Wild.Tick asks, every picture) ----
        public static void Offer()
        {
            if (broken || now >= 0 || film >= 0 || Wild.Here != null || GateNight.On || Cine.On || Steed.Riding || In.Robot && test < 0) return; if ((look -= Time.deltaTime) <= 0) { look = .3f; Want(); } int i = Which(goal); if (i < 0) return; var P = Fight.P; var at = Ground(i); if (P == null || P.down || (P.pos - at).sqrMagnitude > (i == 0 ? 81 : 42)) return;
            Wild.Here = new Spot { p = at, r = 7, say = kept[i] > .05f ? "Go on purifying the crystal" : "Purify the crystal", go = () => Open(i) };
        }
        static void Open(int i) { now = i; charge = Mathf.Min(.95f, kept[i]); sent = 0; while (sent < All[i].waves.Length && charge > At_(i, sent) + .12f) sent++; rest = .8f; calm = 0; blocked = 0; flare = .6f; Sfx.Play("bell", .35f, .8f); Hud.Note(i == 0 ? "Stay with it" : "Stay close. They will not like this", 2.6f); }
        static float At_(int i, int wave) { return .05f + .86f / All[i].waves.Length * wave; }
        static void Close() { if (now >= 0) kept[now] = charge; foreach (var m in men) if (!m.gone) { m.Remove(); Fight.Foes.Remove(m); } men.Clear(); if (Fight.Lock is Hollow || Fight.Lock is Warden) Fight.Lock = null; now = -1; look = 0; }

        void Update()
        {
            if (broken || Game.I == null || Game.Building || Game.I.hero == null) return; try { Step(Mathf.Min(Time.deltaTime, .05f)); } catch (Exception e) { broken = true; Debug.LogException(e); try { Close(); } catch (Exception) { } film = -1; }
        }
        static void Step(float dt)
        {
            bool city = Game.Now == Mode.City && Isle.I && !Inside.On && !Cave.On && !Inn.In && !Loading.Hides; flare = Mathf.MoveTowards(flare, 0, dt * .5f); Show(city); if (!city) { if (now >= 0) Close(); if (film >= 0 && !Cine.On) Done(); return; } Lights(dt); shown = Mathf.MoveTowards(shown, now >= 0 ? 1 : 0, dt * 3);
            if (film >= 0) { if (!Cine.On) { Done(); return; } if (!rang && Cine.ShotNo == 0 && Cine.Into > 3.1f) { rang = true; var h = Heart(film); flare = 1.3f; Sfx.Play("boom", .6f, .8f); Sfx.Play("bell", .5f, 1.2f); Fx.Shock(h, film == 0 ? 22 : 12, Green, 1.1f); Fx.Burst(h, 60, Green, 9, 1, 1.6f, .16f); Fx.Light(h, 24, Green, 1, .9f); } return; }
            if (now < 0 || Hud.Paused || Cine.On) return; var P = Game.I.hero; var W = All[now]; var at = Ground(now); float d = new Vector2(P.pos.x - at.x, P.pos.z - at.z).magnitude; if (P.down) { Close(); return; } if (d > 34) { Menus.Say("The crystal keeps what you have done. Come back to it"); Close(); return; }
            men.RemoveAll(m => m.gone || !Fight.Foes.Contains(m) && m.Alive); int up = 0; bool by = false; foreach (var m in men) if (m.Alive) { up++; if (new Vector2(m.pos.x - at.x, m.pos.z - at.z).magnitude < 4.6f) by = true; }
            if (sent < W.waves.Length && charge >= At_(now, sent)) { Wave(W, W.waves[sent++], at, P); return; }
            bool far = d > Reach; blocked = Mathf.MoveTowards(blocked, by || far ? 1 : 0, dt * 4); why = far ? "Too far away. Go back to the crystal" : by ? "They are at the crystal. Drive them away from it" : up > 0 ? "It is coming clean. Hold them off" : "It is coming clean"; if ((rest -= dt) > 0 || by || far) return;
            charge = Mathf.Min(1, charge + dt / (now == 0 ? 9 : up > 0 ? 34 : 17)); if (UnityEngine.Random.value < dt * 16) { var h = Heart(now); Fx.Burst(h + UnityEngine.Random.onUnitSphere * (now == 0 ? 3 : 1.6f), 1, Color.Lerp(Cine.Glow, Green, charge), 1.4f, -.6f, 1.4f, .12f); } Thread(P, Heart(now));
            if (charge < 1 || up > 0 && now > 0) return; film = now; rang = false; kept[now] = 1; Close(); Film();
        }
        static string why = "";
        // a thin light from the hero to the crystal while it works
        static void Thread(Hero P, Vector3 h) { var a = P.pos + Vector3.up * 1.15f; var k = Color.Lerp(Cine.Glow, Green, charge); float w = .05f + .015f * Mathf.Sin(Time.time * 9); var m = Vector3.Lerp(a, h, .5f) + Vector3.up * (.4f + .2f * Mathf.Sin(Time.time * 2)); Fx.Strip(a, m, w * .4f, w * 1.6f, k, .25f, .7f); Fx.Strip(m, h, w * 1.6f, w * 2.4f, k, .7f, .9f); Fx.Dot(a, .28f, k, .5f); }
        static void Wave(One W, string w, Vector3 at, Hero P)
        {
            int lv = Mathf.Max(1, Mathf.Min(P.level + 2, W.level)); float turn = UnityEngine.Random.value * 360; for (int i = 0; i < w.Length; i++) { var q = at + Quaternion.Euler(0, turn + i * 360f / w.Length, 0) * Vector3.forward * (9 + i % 2); q.y = Isle.I.Floor(q.x, q.z); if (w[i] == 'W') { int l_ = Mathf.Max(1, Mathf.Min(P.level + 2, W.level)); var b = new Warden(W.boss, q, W.big, W.hard * .8f, l_); Fight.Foes.Add(b); GateNight.Beam(q, Heart(now)); b.paid = () => Fight.P.GainXp(120 + 30 * l_, true); men.Add(b); continue; } var m = GateNight.Make(w[i], q, W.share, W.hard, lv); GateNight.Beam(q, Heart(now)); m.paid = () => Fight.P.GainXp(m.name == "Hollow captain" ? 90 : 24, true); men.Add(m); }
            rest = 1.2f; flare = .8f; Wild.Stir(); Hud.Note(w.IndexOf('W') >= 0 ? W.boss : w.IndexOf('C') >= 0 ? "Their captain" : sent == 1 ? "They come down in the light" : "More of them", 2); Sfx.Play("boom", .45f, .7f); Fight.Shake(.3f);
        }
        static void Done() { int i = film; film = -1; look = 0; if (test >= 0) { test = Mathf.Max(test, i + 1); return; } Want(); var g = goal; if (Which(g) == i) Quests.Do("cleanse", g.w[0], g.n); int n = Cleaned; Menus.Say(n >= All.Length ? "All five crystals are clean. The great tower is open" : "Crystal " + n + " of " + All.Length + " is clean"); }
        static void Film()
        {
            int i = film; var h = Heart(i); Vector3 a, b; if (i == 0) { a = new Vector3(-.5f, 2.2f, 21); b = new Vector3(0, 3.6f, 30); /* in the middle of the street: beside it hang awnings and roofs */ } else { var g = Ground(i); var s = new Vector3(-g.x, 0, -864 - g.z).normalized; /* so that the beam runs away from the eye */ var r = new Vector3(s.z, 0, -s.x); a = g - s * 9.5f + r * 3.5f + Vector3.up * 1.5f; b = g - s * 8 + r * 1.6f + Vector3.up * 2.1f; float y = Isle.Ground(a.x, a.z); a.y = Mathf.Max(a.y, y + 1.2f); b.y = Mathf.Max(b.y, Isle.Ground(b.x, b.z) + 1.2f); }
            var way = (Top - h).normalized; /* the second shot: the end of the beam runs back up to the top of the great tower */ var side = Quaternion.Euler(0, 32, 0) * new Vector3(-way.x, 0, -way.z).normalized; var far = Top + side * 330 + Vector3.up * -70;
            Cine.Film("crystal", "place", All[i].name, (i + 1) + " of " + All.Length + " crystals of Floor One", 5.2f, a, b, h + way * 1.2f, h + way * (i == 0 ? 5 : 2.6f), "", 5.4f, far, Top + side * 230 + Vector3.up * -20, Top + Vector3.up * -60, Top, All[i].said);
        }

        // ---- what one sees ----
        static void Lights(float dt)
        {
            if (!Known && film < 0) return; var eye = Cam.C.transform.position; float T = Time.time, beat = .5f + .5f * Mathf.Sin(T * 1.3f); if (strike < 1.7f) strike += dt; else if (!Cine.On && (until -= dt) <= 0) { until = UnityEngine.Random.Range(50f, 110f); struck = -1; int k_ = UnityEngine.Random.Range(1, All.Length); for (int j = 0; j < All.Length && struck < 0; j++) { int c_ = 1 + (k_ + j) % (All.Length - 1); if (!Clean(c_) && c_ != now) struck = c_; } if (struck > 0) { strike = 0; if ((eye - All[struck].at).magnitude < 160) Sfx.Play("boom", .16f, .8f); } } Gate(eye, dt); int dark = 0; for (int i = 1; i < All.Length; i++) if (!Clean(i)) dark++;
            for (int i = 0; i < All.Length; i++)
            {
                if (i == 0 && !Clean(0)) continue; /* that one is lit by GateNight.Light until it is clean */ bool clean = Clean(i); float turned = clean ? 1 : i == film ? Turned : i == now ? charge * .55f : 0, gone = clean ? 1 : i == film ? Broken_ : 0; var h = Heart(i); float far = (eye - h).magnitude, z = i == 0 ? 1.6f : 1; var k = Color.Lerp(Cine.Glow, Green, turned); float f = i == now || i == film ? flare : 0;
                if (far < 360) { float s = clean && i != film ? .55f : 1; Fx.Dot(h, (2.3f + .4f * beat + 2.2f * f) * z, k, (.20f + .20f * f) * s); Fx.Dot(h, .7f * z, Color.white, .10f * s + .25f * f); Fx.Star(h, (2 + .8f * beat + 2.5f * f) * z, T * .25f, k, .22f * s + .3f * f); if (far < 60 && UnityEngine.Random.value < dt * (clean ? 1.5f : 5)) Fx.Burst(h + UnityEngine.Random.onUnitSphere * 1.4f * z, 1, k, .8f, .1f, 1.8f, .11f); if (far < 60 && i > 0) Fx.Light(h, 13, k, .12f, clean ? .6f : 1); }
                float seen = i == now || i == film ? 1 : i == struck ? Mathf.Clamp01(strike / .25f) * Mathf.Clamp01((1.7f - strike) / .7f) : Cine.Is("act1") ? Cine.ShotNo == 0 ? Mathf.Clamp01((Cine.Into - .9f - i * .8f) / .3f) : 1 - Mathf.Clamp01((Cine.Into - 6) / 2) : 0; if (gone < 1 && seen > 0) Ray(h, eye, (i == now ? .2f : .13f) + .3f * f, seen * (i == now || i == film ? .62f : .5f) * (.75f + .25f * beat) * (Weather.Night > .4f ? 1 : .8f), gone, k);
            }
            if (dark > 0 || film >= 0) { float tf = (eye - Top).magnitude, big = Mathf.Max(1, tf * .0011f), w = film >= 0 && dark <= 1 ? 1 - Broken_ : 1; Fx.Dot(Top, (16 + 5 * beat) * big, Cine.Glow, .34f * w); Fx.Dot(Top, 5 * big, Color.white, .7f * w); for (int i = 0; i < 2; i++) Fx.Star(Top, (30 + 12 * beat) * big, T * (.2f - i * .5f), Cine.Glow, .42f * w); }
        }
        // the beam from the top down to a crystal. gone: so much of it has broken away already, from below
        static void Ray(Vector3 h, Vector3 eye, float w, float a, float gone, Color foot_)
        {
            var d = h - Top; const int n = 8; float came = 1 - gone; for (int i = 0; i < n; i++) { float u = 1 - Mathf.Pow(1 - i / (float)n, 2.2f), v = 1 - Mathf.Pow(1 - (i + 1f) / n, 2.2f); if (u >= came) break; v = Mathf.Min(v, came); var p = Top + d * u; var e = Top + d * v; float wa = GateNight.Wide(p, eye, w), wb = GateNight.Wide(e, eye, w); Fx.Strip(p, e, wa * 3.2f, wb * 3.2f, Cine.Glow, a * .34f, a * .34f); Fx.Strip(p, e, wa, wb, Color.Lerp(Cine.Glow, Color.white, .5f), a, a); }
            if (gone > 0) { var q = Top + d * came; float z = Mathf.Max(1.6f, (q - eye).magnitude * .022f); Fx.Dot(q, z * 2, Cine.Glow, .8f); Fx.Star(q, z * 2.6f, Time.time * 4, Color.white, .8f); }
        }
        static void Show(bool city)
        {
            bool any = city && (Known || film > 0); if (!any) { for (int i = 1; i < All.Length; i++) if (stand[i] && stand[i].activeSelf) stand[i].SetActive(false); return; } var eye = Cam.C.transform.position; var P = Game.I.hero;
            for (int i = 1; i < All.Length; i++)
            {
                float D = (eye - All[i].at).magnitude; bool on = D < 420; if (!on) { if (stand[i] && stand[i].activeSelf) stand[i].SetActive(false); continue; } if (!stand[i]) Build(i); if (!stand[i].activeSelf) stand[i].SetActive(true); var g = Ground(i); stand[i].transform.position = g; var t = body[i].transform; t.position = Heart(i); t.rotation = Quaternion.Euler(0, Time.time * 11 + i * 50, 0); bool clean = Clean(i) || i == film && Turned > .5f; var m = clean ? green : violet; if (body[i].sharedMesh != m) body[i].sharedMesh = m;
                // nobody walks through the stone it stands over
                var o = P.pos - g; if (Mathf.Abs(o.y) < 3) { o.y = 0; if (o.magnitude < 1.5f && o.magnitude > .01f) { var q = g + o.normalized * 1.5f; P.pos = new Vector3(q.x, P.pos.y, q.z); } }
            }
        }
        static void Meshes_() { if (!violet) { violet = Gem(new Color32(88, 38, 206, 158), new Color32(150, 98, 255, 190)); green = Gem(new Color32(20, 150, 96, 158), new Color32(92, 224, 160, 190)); foot = Stones(); skin = new Material(Resources.Load<Shader>("SpireShaders/SpireIsle")) { name = "Crystal", hideFlags = HideFlags.HideAndDontSave }; skin.SetFloat("_World", 1); skin.SetFloat("_Line", 0); stone = skin; } }
        static void Build(int i)
        {
            Meshes_(); var g = new GameObject("Crystal " + All[i].id); DontDestroyOnLoad(g); stand[i] = g; var b = new GameObject("stones"); b.transform.SetParent(g.transform, false); b.AddComponent<MeshFilter>().sharedMesh = foot; b.AddComponent<MeshRenderer>().sharedMaterial = stone; var c = new GameObject("crystal"); c.transform.SetParent(g.transform, false); body[i] = c.AddComponent<MeshFilter>(); body[i].sharedMesh = violet; c.AddComponent<MeshRenderer>().sharedMaterial = skin;
        }
        // a six-sided crystal, longer below than above, with four splinters that go round it
        static Mesh Gem(Color32 dark, Color32 light)
        {
            var V = new List<Vector3>(); var N = new List<Vector3>(); var C = new List<Color32>(); var dice = new System.Random(7); Action<Vector3, Vector3, Vector3, float> tri = (a, b, c, k) => { var n = Vector3.Cross(b - a, c - a).normalized; V.Add(a); V.Add(b); V.Add(c); for (int i = 0; i < 3; i++) { N.Add(n); C.Add(Color32.Lerp(dark, light, k)); } };
            Action<Vector3, float, float, float, float> gem = (o, r, y0, y1, h) => { Func<int, float, Vector3> e = (i, y) => o + new Vector3(Mathf.Sin(i * Mathf.PI / 3) * r, y, Mathf.Cos(i * Mathf.PI / 3) * r); for (int i = 0; i < 6; i++) { float k = (float)dice.NextDouble() * .7f; var a = e(i, y0); var b = e(i + 1, y0); var c = e(i, y1); var d = e(i + 1, y1); tri(a, b, d, k); tri(a, d, c, k); tri(c, d, o + Vector3.up * (y1 + h), Mathf.Min(1, k + .3f)); tri(b, a, o + Vector3.up * (y0 - h * 1.5f), k * .6f); } };
            gem(Vector3.zero, .78f, -.9f, .9f, 1.05f); for (int i = 0; i < 4; i++) { float w = i * Mathf.PI / 2 + .4f; gem(new Vector3(Mathf.Sin(w) * 1.55f, (i % 2) * .9f - .5f, Mathf.Cos(w) * 1.55f), .17f, -.18f, .18f, .28f); } return Whole("Crystal", V, N, C);
        }
        // the broken ring of old stone under it
        static Mesh Stones()
        {
            var V = new List<Vector3>(); var N = new List<Vector3>(); var C = new List<Color32>(); var dice = new System.Random(3); for (int s = 0; s < 8; s++)
            {
                float w = s * Mathf.PI / 4 + .1f, h = s % 3 == 2 ? .34f : .6f + .5f * (float)dice.NextDouble(); var M = Matrix4x4.TRS(new Vector3(Mathf.Sin(w) * 1.15f, -.25f, Mathf.Cos(w) * 1.15f), Quaternion.Euler(7 * (float)dice.NextDouble(), w * Mathf.Rad2Deg, 5 - 10 * (float)dice.NextDouble()), new Vector3(.78f, h + .25f, .46f)); byte g = (byte)(118 + dice.Next(26)); var c = new Color32(g, (byte)(g + 3), (byte)(g + 10), 0);
                Func<int, Vector3> q = i => { float tp = (i & 2) != 0 ? .86f : 1; return M.MultiplyPoint3x4(new Vector3(((i & 1) != 0 ? .5f : -.5f) * tp, (i & 2) != 0 ? 1 : 0, ((i & 4) != 0 ? .5f : -.5f) * tp)); }; var F = new[] { 0, 2, 3, 1, 5, 7, 6, 4, 4, 6, 2, 0, 1, 3, 7, 5, 2, 6, 7, 3 }; for (int f = 0; f < 20; f += 4) { Vector3 a = q(F[f]), b = q(F[f + 1]), d = q(F[f + 2]), e = q(F[f + 3]), n = Vector3.Cross(b - a, d - a).normalized; foreach (var p in new[] { a, b, d, a, d, e }) { V.Add(p); N.Add(n); C.Add(c); } }
            }
            return Whole("Stones of the crystal", V, N, C);
        }
        static Mesh Whole(string n, List<Vector3> V, List<Vector3> N, List<Color32> C) { var m = new Mesh { name = n, hideFlags = HideFlags.HideAndDontSave }; m.SetVertices(V); m.SetNormals(N); m.SetColors(C); var T = new int[V.Count]; for (int i = 0; i < T.Length; i++) T[i] = i; m.SetTriangles(T, 0); m.RecalculateBounds(); return m; }

        // ---- the bar while it comes clean, and the five signs ----
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || shown <= 0 || Cine.On || Loading.Hides || Hud.Open || Menus.Busy || MapView.Open) return; int i = now >= 0 ? now : last; last = i; Mx.Begin(); float W = Mx.W, H = Mx.H, c = W / 2, y = H * .262f, w = 460; /* under the bar of a warden, the notes and the news */ Mx.A = shown; Mx.Veil(c - w / 2 - 20, y - 8, w + 40, 112, .85f); Mx.Text(c - 400, y, 800, 30, All[i].name, 22, Cine.Violet, TextAnchor.MiddleCenter, Mx.Bold);
            float v = now >= 0 ? charge : kept[i]; Mx.Box(c - w / 2, y + 38, w, 12, new Color(1, 1, 1, .16f), 6); Mx.Box(c - w / 2, y + 38, Mathf.Max(12, w * v), 12, Color.Lerp(Color.Lerp(Cine.Glow, Green, v), Mx.Rose, blocked * .8f), 6); Mx.Text(c - 400, y + 56, 800, 26, why, 18, blocked > .5f ? Mx.Rose : Mx.Cream, TextAnchor.MiddleCenter);
            Signs(c, y + 96, 9, i); Mx.A = 1; GUI.color = Color.white; GUI.matrix = Matrix4x4.identity;
        }
        static int last;
        /// one small sign for each crystal of the floor: green when it is clean
        public static void Signs(float c, float y, float s, int at = -1) { for (int i = 0; i < All.Length; i++) { float x = c + (i - (All.Length - 1) * .5f) * s * 3.4f, z = i == at ? s * 1.25f : s; Mx.Spin(x, y, 45); Mx.Box(x - z / 2, y - z / 2, z, z, Clean(i) ? Green : i == at ? Cine.Violet : new Color(.55f, .45f, .8f, .55f), 1.5f); Mx.Even(); } }

#if UNITY_EDITOR
        // ---- all five, one after the other, with pictures: menu Spire > Try the crystals. Nothing is saved ----
        const string Flag = "Temp/spire-crystals", Dir = "Self-test/crystals"; static int errors;
        [UnityEditor.MenuItem("Spire/Try the crystals", priority = 34)] static void Run_() { if (Application.isPlaying) return; System.IO.File.WriteAllText(Flag, ""); UnityEditor.EditorApplication.ExecuteMenuItem("Spire/Open the test"); UnityEditor.EditorApplication.isPlaying = true; }
        static void Log_(string s) { System.IO.File.AppendAllText(Dir + "/report.txt", s + "\n"); }
        static void Heard(string s, string k, LogType t) { if (t == LogType.Exception || t == LogType.Error || t == LogType.Assert) { errors++; if (errors < 12) Log_("ERROR " + s + "\n" + k); } }
        static System.Collections.IEnumerator Snap(string n) { yield return new WaitForEndOfFrame(); var p = ScreenCapture.CaptureScreenshotAsTexture(1); System.IO.File.WriteAllBytes(Dir + "/" + n + ".jpg", p.EncodeToJPG(86)); Destroy(p); yield return null; }
        static System.Collections.IEnumerator Secs(float s) { for (float e = Time.unscaledTime + s; Time.unscaledTime < e;) yield return null; }
        // is there room here: nothing in the way, dry, and nearly level
        static string Room(Vector3 a, out bool good) { float lo = 1e9f, hi = -1e9f; int hit = 0; for (int i = 0; i < 24; i++) { float r = i < 8 ? 1.5f : i < 16 ? 5 : 9; var q = a + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * r; float y = Isle.I.Floor(q.x, q.z); if (i < 16) { lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); } q.y = y; var k = q; Game.I.Keep(ref k); if (new Vector2(k.x - q.x, k.z - q.z).magnitude > .05f) hit++; } good = hit == 0 && hi - lo < 1.3f && lo > -1.2f; return "in the way " + hit + ", slope " + (hi - lo).ToString("0.0") + ", low " + lo.ToString("0.0"); }
        System.Collections.IEnumerator Start()
        {
            if (!System.IO.File.Exists(Flag)) yield break; System.IO.File.Delete(Flag); System.IO.Directory.CreateDirectory(Dir); System.IO.File.WriteAllText(Dir + "/report.txt", ""); errors = 0; Application.logMessageReceived += Heard; Application.runInBackground = true; In.Robot = true; var G = Game.I; while (Game.Building) yield return null;
            G.Choose(Array.FindIndex(DB.Classes, c => c.id == "blade"), true); G.ToCity(true); G.hero.pos = new Vector3(0, 0, 30); yield return Secs(3); Menus.Force = true; GateNight.Test = true; var P = G.hero; P.level = Mathf.Max(P.level, 12);
            Quests.Bench(new QuestS { act = 1 }); Quests.Accept("s"); P.pos = new Vector3(-1.2f, 0, 18.5f); for (float e = Time.unscaledTime + 9; Time.unscaledTime < e && !Cine.On;) yield return null; int sh = -1, n = 0; while (Cine.On) { if (Cine.ShotNo != sh) { sh = Cine.ShotNo; n = 0; } float[] when = { 1.5f, 3.4f, 5.2f, 6.4f }; if (n < 4 && Cine.Into > when[n]) { n++; yield return Snap("night-" + sh + "-" + n); } yield return null; }
            Quests.Bench(new QuestS { act = 1, s = 9 }); yield return Secs(3);
            for (int i = 1; i < All.Length; i++) { bool good; var a = All[i].at; string s = Room(a, out good); Log_(All[i].id + " at " + a.x + " " + a.z + ": " + s + (good ? " GOOD" : "")); for (int ring = 1; ring < 14 && !good; ring++) for (int k = 0; k < 12 && !good; k++) { var q = a + Quaternion.Euler(0, k * 30, 0) * Vector3.forward * ring * 4; q.x = Mathf.Round(q.x); q.z = Mathf.Round(q.z); s = Room(q, out good); if (good) { Log_("   better " + q.x + " " + q.z + ": " + s); All[i].at = q; } } }
            test = 0; for (int i = 0; i < All.Length; i++)
            {
                test = i; if (i < 2) Quests.Bench(new QuestS { act = 1, s = 8 + i }); var g = Ground(i); P.pos = g + (i == 0 ? new Vector3(0, 0, -3) : new Vector3(3, 0, 5)); G.Keep(ref P.pos); Cam.Yaw = Mathf.Atan2(g.x - P.pos.x, g.z - P.pos.z) + .2f; Cam.Pitch = i == 0 ? -.4f : -.02f; yield return Secs(3); yield return Snap("c" + i + "-before"); P.hp = 100; Open(i); bool seenW = false; float t0 = Time.unscaledTime, shot = 0; int k = 0; while (film < 0 && Time.unscaledTime - t0 < 110) { P.hp = 100; shot += Time.unscaledDeltaTime; if (shot > 5 && k < 3) { k++; yield return Snap("c" + i + "-work" + k); } if (shot > 5.2f) { shot = 0; foreach (var f in Fight.Foes.ToArray()) if (f is Warden && f.st != "spawn" && !seenW) { seenW = true; StartCoroutine(Snap("c" + i + "-warden")); Log_("   " + f.name + " level " + f.Lv + " life " + f.max); } else if (f is Hollow || f is Warden) f.Hurt(99999, 0, 0, 0, true); } yield return null; }
                Log_(All[i].id + ": " + (Time.unscaledTime - t0).ToString("0") + " s, charge " + kept[i].ToString("0.00") + ", film " + film); int s2 = -1, m = 0; while (Cine.On) { if (Cine.ShotNo != s2) { s2 = Cine.ShotNo; m = 0; } if (m < 2 && Cine.Into > (m == 0 ? 1 : 4)) { m++; yield return Snap("c" + i + "-film" + s2 + "-" + m); } yield return null; } yield return Secs(1.5f); Log_("   clean " + Cleaned); yield return Snap("c" + i + "-after");
            }
            foreach (int ng in new[] { 2, 5 }) { test = ng; P.pos = new Vector3(0, 0, -672); G.Keep(ref P.pos); Cam.Yaw = Mathf.PI; Cam.Pitch = -.12f; yield return Secs(3); yield return Snap("gate-" + ng); } { float b_ = 9999; Vector3 w_ = Vector3.zero; bool a_ = Wake(new Vector3(-60, 0, -430), ref b_, ref w_); Log_("wakes " + a_ + " at " + w_ + ", " + b_.ToString("0") + " m"); } test = 1; yield return Secs(.5f); int sh3 = -1, n3 = 0; Cine.Show("act1"); yield return null; while (Cine.On) { if (Cine.ShotNo != sh3) { sh3 = Cine.ShotNo; n3 = 0; } if (n3 < 3 && Cine.Into > 1.2f + 3 * n3) { n3++; yield return Snap("act1-" + sh3 + "-" + n3); } yield return null; }
            Log_("errors " + errors + "\nfinished"); Application.logMessageReceived -= Heard; test = -1; GateNight.Test = false; Menus.Force = false; In.Robot = false; UnityEditor.EditorApplication.isPlaying = false;
        }
#endif
    }
}
