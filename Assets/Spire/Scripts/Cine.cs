// The scenes of the story: a camera that goes its own way for a while, with a few written lines, black bars and music (Owen, 1 January: "we need more cinematics", "an intro cinematic with lore explanation").
// Each is seen once by itself: the intro when a hero first stands in the city, others at the first sight of a place, and a short one when the lord of a level comes for the first time. All but the lords can be seen again in the journal (N, Scenes).
// Holding Space ends one at any time. Nobody can be hurt or moved meanwhile (In.Chat, Hero.inv); the others in the world go on as always. Needs nothing new in the world: it is the game itself that is filmed.
// Also here: the card that names a chapter of the story, and the sign of the campaign (a lantern of violet glass with the Spire in it), over heads and on the screen.
// To change one: the list "All" below. Heights are metres over the ground. Music: Resources/SpireSound/scenes, made for this game.
using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SpireTest
{
    public class Cine : MonoBehaviour
    {
        // ---- what there is ----
        public class Shot { public Vector3 a, b, la, lb; public float s = 6, fov = 50, hour = 18.2f; public int sky; public bool hero; public float quake; public string t = "", ring; }
        public class Scene { public bool plain; /* no sign of the campaign over the title */ public string id, name, note, song = "place", title, under; public Shot[] shots; }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static Shot S(float s, Vector3 a, Vector3 b, Vector3 la, Vector3 lb, string t, float hour = 18.2f, float fov = 50, int sky = 0, string ring = null, bool hero = false, float quake = 0) { return new Shot { quake = quake, s = s, a = a, b = b, la = la, lb = lb, t = t, hour = hour, fov = fov, sky = sky, ring = ring, hero = hero }; }
        public static readonly Scene[] All =
        {
            new Scene { id = "intro", name = "The first floor", note = "How it begins", song = "intro", title = "Floor One", shots = new[] {
                S(8.5f, V(70, 60, -210), V(30, 85, -290), V(0, 190, -864), V(0, 330, -864), "They say that the world is a tower, a hundred floors high.\nThis is the first of them.", 17.6f, 58),
                S(8, V(120, 62, -130), V(78, 46, -104), V(0, 6, 10), V(0, 8, 30), "People have built a city here, and named the fields and the lake.\nHardly anybody looks up any more.", 18.0f),
                S(8, V(3, 38, -540), V(-1, 46, -612), V(0, 36, -790), V(0, 84, -820), "One stair leads on, at the foot of the great tower.\nIts gate fell shut twenty-five years ago, in a single night.", 18.6f, 56),
                S(8, V(503, 10, -1232), V(514, 7, -1216), V(533, 5, -1190), V(533, 5.5f, -1190), "In the same night the city lost its bell, in the deep of the Broadmere.\nA storm, people say.", 21.5f, 46, 3, "bell"),
                S(8, V(5, 26, -236), V(-3, 31, -300), V(0, 14, -400), V(0, 60, -560), "Nobody has mended the road to the south since.\nAsk why, and the city talks about the weather.", 19.3f, 54),
                S(8, V(-1, 17, -48), V(0, 14.5f, -37), V(0, 7, 20), V(0, 7, 40), "So the city lights its lanterns every night, and does not ask.\nNot even why the soup has begun to lean in its bowls.", 20.2f, 54),
                S(8, V(2.3f, 1.25f, 3.6f), V(.9f, 1.55f, 2.7f), V(1.05f, 1.35f, 0), V(.82f, 1.42f, 0), "Then somebody came who did.", 18.3f, 40, 0, null, true) } },
            new Scene { id = "gate", name = "Beyond the gate", note = "The first time outside the city", title = "Floor One", under = "The meadow, the wood, and the way to the great tower", shots = new[] {
                S(7, V(7, 4, -72), V(4, 11, -96), V(0, 6, -180), V(0, 60, -420), "A road, a wood, and behind it the tower that nobody looks at.", 0, 56),
                S(7, V(-60, 46, -250), V(-26, 62, -330), V(0, 120, -864), V(0, 190, -864), "", 0, 60) } },
            new Scene { id = "ascent", name = "The Ascent", note = "The foot of the great tower", title = "The Ascent", under = "A road that nobody mends, to a gate that nobody opens", shots = new[] {
                S(7, V(-2, 46, -548), V(.5f, 38, -606), V(0, 34, -790), V(0, 78, -820), "Ninety-nine floors lie above this stair.", 0, 58),
                S(7, V(6, 33, -628), V(2, 27, -648), V(0, 26, -780), V(0, 24, -780), "Somebody is knocking, from the other side.", 0, 48) } },
            new Scene { id = "lake", name = "The Broadmere", note = "Where the bell went down", title = "The Broadmere", under = "On still nights, people hear it", shots = new[] {
                S(7, V(500, 9, -1234), V(513, 6, -1217), V(533, 5, -1190), V(533, 7, -1190), "Three notes. Low, middle, high.\nThen it waits.", 0, 48, 0, "bell") } },
            new Scene { id = "night1", name = "The night the crystal turned", note = "The first night in Lantern Square", song = "lord", shots = new[] {
                S(6.2f, V(-12.5f, 2.2f, 8), V(-9.5f, 2.9f, 12), V(5, 2.3f, 15), V(6, 2.3f, 18), "First the soup moves. Then the lanterns.\nThen the ground.", 22.4f, 54, 1, null, false, .7f),
                S(6.5f, V(24, 46, -430), V(170, 2420, -420), V(0, 150, -864), V(0, 2806, -864), "", 22.5f, 58, 0),
                S(5.5f, V(86, 2850, -770), V(62, 2838, -792), V(0, 2812, -864), V(0, 2806, -860), "Far up, at the very top of the great tower,\nsomething wakes.", 22.6f, 52, 0),
                S(6.5f, V(-.6f, 1.5f, 20), V(0, 2.4f, 27), V(0, 24, 64), V(0, 29, 64), "And the crystal in the city\nis in its way.", 22.8f, 62, 0, null, false, 1) } },
            new Scene { id = "night2", name = "The second night", note = "They come back", song = "lord", shots = new[] {
                S(5.6f, V(.8f, 1.5f, 17), V(.2f, 2, 24), V(0, 14, 56), V(0, 27, 62), "It stops before it starts.\nThat is how one knows.", 23, 52, 1, null, false, .8f) } },
            new Scene { id = "night3", name = "The night the city stood", note = "Nobody goes indoors", song = "lord", shots = new[] {
                S(5.2f, V(7.5f, 2, 23.5f), V(4.5f, 1.7f, 22.5f), V(-1, 1.2f, 14), V(-1.5f, 1.2f, 14.5f), "A smith, a hunter, a gatewarden,\nand a cook with a ladle.", 23, 50, 1, null, false, .25f),
                S(5, V(-2, 1.1f, 13), V(-.6f, 1, 15.5f), V(0, 9, 40), V(0, 17, 56), "Tonight nobody goes indoors.", 23.2f, 48, 1, null, false, .9f) } },
            new Scene { id = "act1", name = "South", note = "Where the light comes from", title = "Act II", under = "Older than the roads", shots = new[] {
                S(7.5f, V(40, 120, 215), V(24, 150, 180), V(0, 70, -300), V(0, 260, -700), "The light has let go of the city.\nNow it falls on four other places.", 20.6f, 60),
                S(9.5f, V(-150, 90, -330), V(-230, 2440, -470), V(0, 200, -864), V(0, 2806, -864), "And all of it comes from one place:\nthe very top of the great tower.", 20.9f, 58) } },
            // the few side quests that have one: SideScenes.cs says when
            new Scene { id = "q_lamps", name = "The fourth lamp", note = "A side quest", shots = new[] { S(8, V(11, 5, -74), V(7, 9, -96), V(3, 2, -125), V(0, 4, -215), "One after the other, all the way to the wood.\nShe has never lost a lamp.", 20.3f, 54) } },
            new Scene { id = "q_hill", name = "The lamp under the hill", note = "A side quest", shots = new[] { S(8, V(-98, 2.2f, -376), V(-102, 3, -379), V(-111, 1.6f, -387), V(-112, 3.4f, -389), "The lamp burns.\nAnd for a moment the stones read along.", 22.5f, 48) } },
            new Scene { id = "q_plates", name = "The second plate", note = "A side quest", shots = new[] { S(8.5f, V(257.5f, 5.4f, -1267.5f), V(259.5f, 6.2f, -1265), V(251, 3.9f, -1273), V(250, 4.2f, -1275), "Forty steps apart, for all these years.\nTonight there are two plates on one jetty.", 19.6f, 50) } },
            new Scene { id = "q_mill", name = "The mill that grinds at night", note = "A side quest", shots = new[] { S(9, V(-262, 3, 62), V(-264, 5.4f, 65.5f), V(-300, 7, 56), V(-302, 9.5f, 54), "Each of them does it so that the other can sleep.\nNobody has told the ghost.", 23, 54) } },
            new Scene { id = "q_boat", name = "The boat that comes home", note = "A side quest", shots = new[] { S(9, V(643, 3, -1262), V(638, 5.5f, -1258), V(604, -1, -1250), V(570, 2, -1248), "Hundreds of small lights under the water,\nand all of them swim the same way.", 23.2f, 52) } },
            new Scene { id = "end", name = "An hour each", note = "The bell of Floor One", song = "intro", title = "An hour each", shots = new[] {
                S(8, V(514, 5, -1215), V(504, 11, -1230), V(533, 5, -1190), V(533, 8, -1190), "Low, middle, high.\nAnd this time the whole floor heard it.", 5.9f, 48, 0, "bell"),
                S(8, V(0, 14.5f, -37), V(-1, 18, -48), V(0, 7, 40), V(0, 7, 20), "Nobody in the city keeps the watch for a lifetime now.\nEverybody keeps it for an hour.", 6.6f, 54),
                S(8, V(78, 46, -104), V(120, 62, -130), V(0, 8, 30), V(0, 6, 10), "The soup stands straight in its bowls.", 7.4f),
                S(10, V(-1, 44, -620), V(3, 38, -548), V(0, 50, -800), V(0, 215, -850), "And above the great tower, something has begun to drum.", 18.8f, 58) } },
        };
        // what is said of the lords, under their names
        static readonly string[] Words = { "It stands at the door, and does not step aside", "His dead still answer when he calls", "Everything here grows towards her", "He is never late, and neither are his waves", "The smith is gone. The fire went on", "Stand still, and you are hers", "Her children are hungry", "It has never lost a second", "Many voices, and one throat", "The last post is hers" };
        // the five parts of the campaign: the chapter each begins with
        static readonly KeyValuePair<int, string>[] Acts = { new KeyValuePair<int, string>(0, "The city that leans"), new KeyValuePair<int, string>(9, "Older than the roads"), new KeyValuePair<int, string>(16, "The Gatekeeper"), new KeyValuePair<int, string>(22, "Ten faces"), new KeyValuePair<int, string>(27, "Low, middle, high") }; static readonly string[] Roman = { "I", "II", "III", "IV", "V" };
        /// the part of the campaign that a chapter belongs to
        public static string Act_(int chapter, out bool first) { int k = 0; while (k + 1 < Acts.Length && Acts[k + 1].Key <= chapter) k++; first = Acts[k].Key == chapter; return "Act " + Roman[k] + ", " + Acts[k].Value; }

        // ---- the sign and the colour of the campaign ----
        /// the light violet of everything that belongs to the campaign, on dark ground; Deep on paper; Glow in the world
        public static readonly Color Violet = new Color(.80f, .71f, 1), Deep = new Color(.40f, .22f, .74f), Glow = new Color(.58f, .36f, 1);
        public static bool Main(Quest q) { return q != null && q.head == "Story"; }
        /// the sign beside a quest: the lantern for the campaign, the star for all others. x, y: the corner
        public static void Sign(Quest q, float x, float y, float s, Color usual) { if (Main(q)) Mx.Img("campaignsmall", x - s * .1f, y - s * .1f, s * 1.2f, s * 1.2f, new Color(1, 1, 1, Mathf.Max(.45f, usual.a))); else Mx.Img("star", x, y, s, s, usual); }
        public static Color Tone(Quest q) { return Main(q) ? Violet : Mx.Gold; }
        static readonly Material[] mats = new Material[2]; static Mesh quad; static bool none;
        /// the lantern over somebody's head. waits: it is a word that is missing, not a new chapter
        public static void Over(Vector3 at, bool waits)
        {
            if (none || !Cam.C) return; int k = waits ? 1 : 0; if (!quad) { quad = new Mesh { name = "Campaign sign", vertices = new[] { V(-.5f, -.5f, 0), V(.5f, -.5f, 0), V(.5f, .5f, 0), V(-.5f, .5f, 0) }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 }, hideFlags = HideFlags.HideAndDontSave }; quad.RecalculateBounds(); }
            if (!mats[k]) { var sh = Resources.Load<Shader>("SpireShaders/SpireSign"); var b = Resources.Load<TextAsset>("SpireMenus/campaign" + (waits ? "2" : "")); if (!sh || !b) { none = true; Debug.LogWarning("Spire: the sign of the campaign is missing"); return; } var t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = "Campaign", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave }; t.LoadImage(b.bytes, true); mats[k] = new Material(sh) { hideFlags = HideFlags.HideAndDontSave }; mats[k].SetTexture("_MainTex", t); }
            at += Vector3.up * .42f; float d = (Cam.C.transform.position - at).magnitude, s = .92f * Mathf.Clamp(d / 9, .8f, 2.2f), turn = Mathf.Sin(Time.time * 1.3f) * 9; at += Vector3.up * (s - .8f) * .4f; Fx.Dot(at, s * 1.1f, Glow, .30f + .08f * Mathf.Sin(Time.time * 2.1f)); Graphics.RenderMesh(new RenderParams(mats[k]) { worldBounds = new Bounds(at, Vector3.one * 4) }, quad, 0, Matrix4x4.TRS(at, Cam.C.transform.rotation * Quaternion.Euler(0, turn, 0), Vector3.one * s));
        }

        // ---- the one that runs ----
        static Cine me; static Scene now; static int shot; static float t, left, hold, held, endT, black; static bool lord; static Foe who; static AudioSource song; static AudioClip ask; static float loud; static string wish; static float wait; static bool rung;
        static string cardA = "", cardB = "", cardC = ""; static float cardT = -1; static bool cardBig; static QuestS of; static int chapter = -1, on; static GUIStyle st;
        /// a scene runs: no key reaches the game
        public static bool On { get { return now != null; } } /// how long the shot has run
        public static float Into { get { return now != null && hold <= 0 ? t : 0; } }
        static string Key(string id) { return Who.P + "spire.scene." + id; }
        public static bool Seen(string id) { return PlayerPrefs.GetInt(Key(id), 0) > 0; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Zero() { me = null; now = null; who = null; song = null; dip = -1; dipDo = null; cardT = -1; of = null; chapter = -1; black = 0; wish = null; wait = 0; none = false; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (me || Application.isBatchMode || !Game.I) return; var g = new GameObject("Scenes"); DontDestroyOnLoad(g); me = g.AddComponent<Cine>(); me.useGUILayout = false; song = g.AddComponent<AudioSource>(); song.playOnAwake = false; song.spatialBlend = 0; song.priority = 10; song.volume = 0; }

        public static void Play(string id) { var s = Array.Find(All, q => q.id == id); if (s == null || !me || On) return; PlayerPrefs.SetInt(Key(id), 1); PlayerPrefs.Save(); Start_(s); }
        /// one that belongs to the moment: it is shown though it was seen before, and only marked for the journal
        /// which shot of the scene runs
        public static int ShotNo { get { return now != null ? shot : -1; } }
        /// this scene runs just now
        public static bool Is(string id) { return now != null && now.id == id; }
        public static float Quake { get { return now != null ? now.shots[shot].quake : 0; } }
        /// dark for a moment, something happens, and light again
        /// a scene that comes as soon as nothing is in its way
        public static void Wish(string id, float s) { if (On || wish != null) return; wish = id; wait = s; }
        public static void Blink(Action a) { if (!me || dip >= 0) { if (a != null) a(); return; } dipDo = a; dip = a == null ? 1 : 0; } static float dip = -1; static Action dipDo;
        /// a scene made for the moment, of two shots (Crystals.cs)
        public static void Film(string id, string song_, string title, string under, float s1, Vector3 a, Vector3 b, Vector3 la, Vector3 lb, string t1, float s2, Vector3 c, Vector3 d, Vector3 lc, Vector3 ld, string t2, bool plain_ = false) { if (!me) return; if (On) Stop(); wish = null; film_ = true; Start_(new Scene { id = id, song = song_, title = title, under = under, plain = plain_, shots = new[] { S(s1, a, b, la, lb, t1, 0, 56), S(s2, c, d, lc, ld, t2, 0, 58) } }); } static bool film_;
        public static void Show(string id) { if (On) Stop(); wish = null; Play(id); }
        static void Start_(Scene s) { now = s; shot = 0; t = 0; held = 0; rung = false; black = 1; hold = lord ? .05f : .7f; cardT = -1; Song(s.song); Set(); Cam.Watch = View; }
        static void Song(string n) { var old = song.clip; song.Stop(); song.clip = Resources.Load<AudioClip>("SpireSound/scenes/" + n); if (old && old != song.clip) Resources.UnloadAsset(old); loud = 1; if (song.clip) { song.volume = .5f * Sfx.Volume; song.Play(); } }
        static void Set() { var s = now.shots[shot]; if (lord) return; Weather.FixHour = s.hour > 0 ? s.hour : -1; Weather.FixKind = s.sky; rung = false; Alone(s.hero); }
        // nobody walks through the picture of the hero: whoever is close by is not drawn while it lasts
        static readonly List<GameObject> away = new List<GameObject>(); static readonly List<int> had_ = new List<int>(); public const int Nobody = 3; // a layer that nothing uses and that the eye leaves out meanwhile. Whole people go there, for their cloth, hair and far bodies are switched on and off by others (PeopleFar.cs)
        static void Alone(bool on_)
        {
            for (int i = 0; i < away.Count; i++) if (away[i]) away[i].layer = had_[i]; away.Clear(); had_.Clear(); if (Cam.C && !GateNight.On) Cam.C.cullingMask |= 1 << Nobody; if (!on_ || Game.I.hero == null) return; var mine = Game.I.hero.rig.root; Cam.C.cullingMask &= ~(1 << Nobody); var done = new HashSet<Transform>();
            foreach (var r in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude)) { if (r.transform.IsChildOf(mine) || (r.bounds.center - Game.I.hero.pos).sqrMagnitude > 18 * 18) continue; var up = r.transform.parent; while (up != null && up.name != "Person") up = up.parent; if (up == null) continue; if (up.parent != null && !mine.IsChildOf(up.parent) && up.parent.childCount < 12) up = up.parent; if (!done.Add(up)) continue; foreach (var q in up.GetComponentsInChildren<Transform>(true)) { away.Add(q.gameObject); had_.Add(q.gameObject.layer); q.gameObject.layer = Nobody; } }
        }
        static void Stop() { if (now == null) return; Alone(false); if (!lord && !GateNight.On) { Weather.FixHour = -1; Weather.FixKind = -1; } if (who != null) foreach (var f in Fight.Foes) f.passive = false; now = null; who = null; lord = false; film_ = false; Cam.Watch = null; black = 1; hold = .15f; endT = Time.unscaledTime; }
        static float Soft(float v) { v = Mathf.Clamp01(v); return v * v * (3 - 2 * v); }
        static Vector3 Real(Vector3 p, bool rel) { if (film_) return p; if (!rel) return new Vector3(p.x, (Mathf.Abs(p.x) < 90 && Mathf.Abs(p.z) < 57 ? 0 : Isle.Ground(p.x, p.z)) + p.y, p.z); if (who != null) return who.pos + Quaternion.Euler(0, who.a * Mathf.Rad2Deg, 0) * p; var h = Game.I.hero; return h.pos + Quaternion.Euler(0, h.a * Mathf.Rad2Deg, 0) * p; }
        static void View(Camera c)
        {
            if (now == null || Game.I == null || Game.I.hero == null) return; var s = now.shots[shot]; float k = Mathf.Clamp01(t / s.s), e = Mathf.Lerp(k, Soft(k), .6f); var a = Real(s.a, s.hero); var b = Real(s.b, s.hero); var at = Vector3.Lerp(a, b, e); var to = Vector3.Lerp(Real(s.la, s.hero), Real(s.lb, s.hero), e);
            if (!s.hero && Isle.I && Isle.Outside(at)) at.y = Mathf.Max(at.y, Isle.Ground(at.x, at.z) + .7f); c.fieldOfView = s.fov; c.transform.position = at; c.transform.LookAt(to); if (s.quake > 0) { float z = s.quake * (.35f + .65f * Mathf.Clamp01(t / 2)), T = Time.unscaledTime * 21; c.transform.position += new Vector3(Mathf.PerlinNoise(T, 1) - .5f, Mathf.PerlinNoise(2, T) - .5f, 0) * .16f * z * SpireTest.Set.Shake / 100; c.transform.rotation *= Quaternion.Euler((Mathf.PerlinNoise(T, 7) - .5f) * 1.5f * z * SpireTest.Set.Shake / 100, 0, (Mathf.PerlinNoise(9, T) - .5f) * 2.2f * z * SpireTest.Set.Shake / 100); }
        }

        // ---- when one begins ----
        static bool Free { get { var P = Game.I.hero; return P != null && !P.down && Game.Now == Mode.City && Isle.I && !Hud.Open && !MapView.Open && !Menus.Busy && !Inside.On && !Cave.On && !Inn.In && !Duel.On && Fight.Lock == null; } }
        static bool In_(float x, float z, float r) { var p = Game.I.hero.pos; return (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) < r * r; }
        static void Look()
        {
            if (wish != null) { wait -= Time.unscaledDeltaTime; if (wait <= 0 && Free) { var w = wish; wish = null; Play(w); } return; }
            if (Game.Now == Mode.City) { if (!Free) return; if (!Seen("intro")) Play("intro"); else if (!Seen("gate") && Game.I.hero.pos.z < -63 && In_(0, -90, 34)) Play("gate"); else if (!Seen("ascent") && In_(0, -668, 46)) Play("ascent"); else if (!Seen("lake") && In_(533, -1190, 130)) Play("lake"); return; }
            if (Game.Now != Mode.Spire || Fight.Wave != 4 || QuietLevel.On || !Fight.Active || Fight.Floor < 1 || Fight.Floor > 10 || Hud.Open) return; string id = "lord" + Fight.Floor; if (Seen(id)) return; var b = Fight.Foes.Find(f => f.boss && !f.clone && f.Alive); if (b == null) return;
            PlayerPrefs.SetInt(Key(id), 1); PlayerPrefs.Save(); who = b; lord = true; float h = 1.9f * b.d.s; var F = DB.Floors[Fight.Floor - 1];
            Start_(new Scene { id = id, song = "lord", title = F.boss, under = Words[Fight.Floor - 1], shots = new[] { S(2.3f, V(1.6f, .5f, 8.5f), V(1.2f, .7f, 6.8f), V(0, h * .55f, 0), V(0, h * .6f, 0), "", 0, 48, 0, null, true), S(3.8f, V(-1.5f, h * .55f, 3.3f), V(-.5f, h * .8f, 3.0f), V(.5f, h * .72f, 0), V(.55f, h * .76f, 0), "", 0, 44, 0, null, true) } });
        }
        // the story went on: its card, and the last scene after the last chapter
        static void Story()
        {
            if (Game.Now == Mode.Pick || Menus.Showing) return; var q = Quests.Me; if (q == null || q.story == null) return; if (q != of) { of = q; chapter = q.s; on = q.story.on; return; }
            if (q.s == chapter + 1) { if (q.s >= MD.F.story.Length && !Seen("end")) { wish = "end"; wait = 5; } else if (q.s == 9 && Quests.New && !Seen("act1")) { wish = "act1"; wait = 5; } }
            else if (q.s == chapter && on == 0 && q.story.on == 1) { bool first; string act = Act_(q.s, out first); var g = Quests.Get("s"); cardBig = first; cardA = act; cardB = g != null ? g.name : ""; cardC = "Chapter " + (q.s + 1); cardT = 0; if (!On) Song("chapter"); }
            chapter = q.s; on = q.story.on;
        }

        void Update()
        {
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime); if (Game.I == null || Game.Building) return;
            if (!test && !GateNight.Test && (In.Robot || !Menus.On || Loading.On || Game.Now == Mode.Pick)) { if (On) { Stop(); black = 0; song.Stop(); } if (song.isPlaying && Game.Now == Mode.Pick) song.Stop(); return; }
            try { if (!On && !test && !GateNight.Test) { Story(); Look(); } } catch (Exception e) { Debug.LogException(e); wish = null; enabled = false; if (On) Stop(); black = 0; return; }
            if (cardT >= 0 && !Hud.Open && !Menus.Busy && !On) { cardT += dt; if (cardT > 5.2f) cardT = -1; }
            if (!On && dip >= 0) { dip += dt / .6f; black = Mathf.Min(1, dip); if (dip >= 1) { dip = -1; black = 1; hold = .35f; var a = dipDo; dipDo = null; if (a != null) a(); } return; }
            if (!On) { if (hold > 0) hold -= dt; else black = Mathf.MoveTowards(black, 0, dt / .55f); if (endT > 0 && song.isPlaying && cardT < 0 && !test) { loud = Mathf.MoveTowards(loud, 0, dt / 3); song.volume = .5f * Sfx.Volume * loud; if (loud <= 0) { song.Stop(); endT = 0; } } return; }
            if (Game.I.hero == null || Game.I.hero.down || lord && (who == null || !who.Alive || Game.Now != Mode.Spire) || !lord && Game.Now != Mode.City) { Stop(); return; }
            Game.I.hero.inv = Mathf.Max(Game.I.hero.inv, .8f); Hero.Calmly = Time.unscaledTime + 1.1f; if (lord) foreach (var f in Fight.Foes) f.passive = true;
            var s = now.shots[shot]; if (hold > 0) { hold -= dt; black = 1; return; }
            t += dt; float cut = lord ? .18f : .5f; bool last = shot + 1 >= now.shots.Length; black = Mathf.Max(1 - t / cut, 1 - (s.s - t) / cut); if (s.ring != null && !rung && t > 1.2f) { rung = true; Sfx.Play(s.ring, .5f); } if (s.quake > 0 && !rung && t > .25f) { rung = true; Sfx.Play("boom", .6f, .55f); }
            held = Holds && !test ? held + dt : Mathf.Max(0, held - dt * 2); if (held > .6f) { Stop(); return; }
            if (t < s.s) return; if (last) { Stop(); return; } shot++; t = 0; hold = lord ? 0 : .3f; Set();
        }
        static bool Holds
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.spaceKey.isPressed || Gamepad.current != null && Gamepad.current.buttonEast.isPressed;
#else
                return Input.GetKey(KeyCode.Space);
#endif
            }
        }

        // ---- what is drawn ----
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !On && black <= 0 && cardT < 0 || Loading.Hides) return; GUI.depth = -1500; Mx.Begin(); float W = Mx.W, H = Mx.H, c = W / 2;
            if (On)
            {
                float into = shot == 0 ? Soft(t / .8f) : 1, bar = H * .115f * into; if (black > 0) Mx.Box(0, 0, W, H, new Color(.01f, .01f, .025f, black)); Mx.Box(0, 0, W, bar, Color.black); Mx.Box(0, H - bar, W, bar, Color.black);
                var s = now.shots[shot]; bool last = shot + 1 >= now.shots.Length; float a = Mathf.Clamp01((t - .7f) / .8f) * Mathf.Clamp01((s.s - .35f - t) / .6f);
                if (s.t != "" && a > 0) { var l = s.t.Split('\n'); float y = H - bar - 46 - l.Length * 44; Mx.A = a; for (int i = 0; i < l.Length; i++) Words_(c, y + i * 46, l[i], 31, Mx.Cream, null); }
                float b = Mathf.Clamp01((t - (lord ? .5f : Mathf.Max(1, s.s - 4.6f))) / .8f) * Mathf.Clamp01((s.s - t) / .5f); if (last && now.title != null && b > 0) { Mx.A = b; float y = lord ? H * .60f : H * .30f; if (lord) { Words_(c, y, now.title, 74, Mx.Cream, Mx.Title); Line(c, y + 104, 300 * Soft(b), Mx.Rose); Words_(c, y + 116, now.under, 27, Mx.Cream, null); } else { if (s.hero) c = W * .27f; if (!now.plain) Mx.Img("campaign", c - 60, y - 128, 120, 120); else y = H * .17f; Words_(c, y, now.title, 90, Mx.Cream, Mx.Title); Line(c, y + 126, 300 * Soft(b), now.plain ? Mx.Gold : Violet); if (now.under != null) Words_(c, y + 138, now.under, 27, Mx.Cream, null); } }
                Mx.A = into * .8f; if (!lord || t > .5f || shot > 0) { Mx.Text(W - 420, H - bar, 380, bar, "Hold Space to skip", 18, Mx.Soft, TextAnchor.MiddleRight); if (held > 0) Mx.Box(W - 200, H - bar / 2 + 18, 160 * Mathf.Clamp01(held / .6f), 3, Violet, 1.5f); } Mx.A = 1;
            }
            else
            {
                if (cardT >= 0 && Cam.Watch == null && !Hud.Open && !Menus.Busy) { float a = Mathf.Clamp01(cardT / .6f) * Mathf.Clamp01((5.2f - cardT) / .9f), y = H * .20f, w = 380 * Soft(cardT / 1.1f); Mx.A = a; Mx.Veil(c - 420, y - 30, 840, 230, .9f); float z = cardBig ? 128 : 96; Mx.Img("campaign", c - z / 2, y - z + 14, z, z); Mx.Text(c - 600, y + 18, 1200, 34, cardBig ? cardA : cardC, cardBig ? 27 : 21, Violet, TextAnchor.MiddleCenter, Mx.Bold); Line(c, y + 62, w, Violet); Mx.Head(c - 700, y + 72, 1400, cardB, 58, Mx.Cream, TextAnchor.UpperCenter); Mx.Text(c - 600, y + 156, 1200, 32, cardBig ? cardC : cardA, 20, Mx.Soft, TextAnchor.MiddleCenter); Mx.A = 1; }
                if (black > 0) Mx.Box(0, 0, W, H, new Color(.01f, .01f, .025f, black));
            }
            Mx.A = 1; GUI.color = Color.white; GUI.matrix = Matrix4x4.identity;
        }
        static void Words_(float c, float y, string s, int size, Color k, Font f) { float h = size * 1.5f, o = size > 40 ? 2.6f : 1.7f; var dark = new Color(.02f, .01f, .06f, .55f); for (int i = 0; i < 8; i++) { float g = i * Mathf.PI / 4; Mx.Text(c - 900 + Mathf.Cos(g) * o, y + Mathf.Sin(g) * o + 1, 1800, h, s, size, dark, TextAnchor.MiddleCenter, f ?? Mx.Bold); } Mx.Text(c - 900, y, 1800, h, s, size, k, TextAnchor.MiddleCenter, f ?? Mx.Bold); }
        static void Line(float c, float y, float w, Color k) { Mx.Box(c - w, y, w * 2, 2, Mx.Of(k, .8f), 1); Mx.Spin(c, y + 1, 45); Mx.Box(c - 5, y - 4, 10, 10, k, 1); Mx.Even(); }

#if UNITY_EDITOR
        // ---- pictures of all scenes, for the workshop: menu Spire > Pictures of the scenes. It never touches saved progress ----
        static bool test; const string Flag = "Temp/spire-scenes", Dir = "Self-test/scenes";
        [UnityEditor.MenuItem("Spire/Pictures of the scenes", priority = 31)] static void Run() { if (Application.isPlaying) return; System.IO.File.WriteAllText(Flag, ""); UnityEditor.EditorApplication.ExecuteMenuItem("Spire/Open the test"); UnityEditor.EditorApplication.isPlaying = true; }
        [UnityEditor.MenuItem("Spire/Pictures of the side scenes", priority = 35)] static void RunSide() { if (Application.isPlaying) return; System.IO.File.WriteAllText(Flag, "side"); UnityEditor.EditorApplication.ExecuteMenuItem("Spire/Open the test"); UnityEditor.EditorApplication.isPlaying = true; }
        [UnityEditor.MenuItem("Spire/Watch the intro", priority = 32)] static void Watch_() { if (Application.isPlaying) { if (Game.I != null && Game.Now == Mode.City && !In.Robot) Play("intro"); return; } System.IO.File.WriteAllText(Flag, "watch"); UnityEditor.EditorApplication.ExecuteMenuItem("Spire/Open the test"); UnityEditor.EditorApplication.isPlaying = true; }
        System.Collections.IEnumerator Start()
        {
            test = false; if (!System.IO.File.Exists(Flag)) yield break; bool only = System.IO.File.ReadAllText(Flag) == "watch", side_ = System.IO.File.ReadAllText(Flag) == "side"; System.IO.File.Delete(Flag);
            if (only) { Application.runInBackground = true; In.Robot = true; while (Game.Building) yield return null; var l = Heroes.Last; if (l != null) Game.I.Choose(l.i, l.fem); else Game.I.Choose(0, true); Game.I.ToCity(true); for (int i = 0; i < 120; i++) yield return null; Menus.Force = true; test = true; Start_(All[0]); while (On) yield return null; for (float w = 0; w < 1.5f; w += Time.unscaledDeltaTime) yield return null; test = false; Menus.Force = false; In.Robot = false; UnityEditor.EditorApplication.isPlaying = false; yield break; }
             System.IO.Directory.CreateDirectory(Dir); System.IO.File.WriteAllText(Dir + "/report.txt", ""); Application.runInBackground = true; In.Robot = true; var G = Game.I; while (Game.Building) yield return null; G.Choose(Array.FindIndex(DB.Classes, c => c.id == "dance"), true); G.ToCity(true); for (int i = 0; i < 60; i++) yield return null; Menus.Force = true; test = true;
            if (System.IO.File.Exists(Dir + "/record")) { int was = Dlss.Mode; foreach (int m in new[] { was }) { Dlss.Mode = m; for (int i = 0; i < 40; i++) yield return null; yield return Film("film-" + m); } Dlss.Mode = was; }
            foreach (var s in All)
            { if (side_ && !s.id.StartsWith("q_")) continue;
                Start_(s); int had = -1; float next = 0; while (On) { if (shot != had) { had = shot; next = 2.2f; } if (t > next && hold <= 0) { string n = s.id + "-" + (shot + 1) + (next > 3 ? "b" : "a"); next = next < 3 && now.shots[shot].s > 6 ? now.shots[shot].s - 1.4f : 99; yield return new WaitForEndOfFrame(); var p = ScreenCapture.CaptureScreenshotAsTexture(1); System.IO.File.WriteAllBytes(Dir + "/" + n + ".jpg", p.EncodeToJPG(85)); Destroy(p); System.IO.File.AppendAllText(Dir + "/report.txt", n + " " + Cam.C.transform.position + "\n"); } yield return null; } yield return null;
            }
            cardBig = true; cardA = Act_(0, out cardBig); cardB = "Lantern Square"; cardC = "Chapter 1"; cardT = 0; black = 0; for (float w = 0; w < 2.2f; w += Time.unscaledDeltaTime) yield return null; yield return new WaitForEndOfFrame(); var q = ScreenCapture.CaptureScreenshotAsTexture(1); System.IO.File.WriteAllBytes(Dir + "/card.jpg", q.EncodeToJPG(85)); Destroy(q);
            // the sign over somebody, on the screen and in the journal
            { var al = Array.Find(MD.F.givers, v => v.n == "Steward Alwin"); var p = Giver.Place(al); G.hero.pos = p + V(1.2f, 0, -5.5f); Cam.Yaw = -.22f; Cam.Pitch = .08f; cardT = -1; Cam.Dist = 4; for (float w = 0; w < 4; w += Time.unscaledDeltaTime) yield return null; yield return Snap_("sign"); System.IO.File.AppendAllText(Dir + "/report.txt", "mark of Alwin " + Quests.Mark(al) + " campaign " + Quests.MarkMain(al) + "\n"); foreach (int k in new[] { 0, 3 }) { Menus.Peek(k); for (int i = 0; i < 40; i++) yield return null; yield return Snap_("journal" + k); } Menus.Peek(-1); Menus.Main_ = true; Menus.Finished("Lantern Square", 29, 22, new string[0]); for (float w = 0; w < 1.5f; w += Time.unscaledDeltaTime) yield return null; yield return Snap_("ribbon"); }
            G.Enter(1); for (int i = 0; i < 30; i++) yield return null; foreach (var f in Fight.Foes) f.Remove(); Fight.Foes.Clear(); Fight.StartWave(4); yield return null; who = Fight.Foes.Find(f => f.boss); lord = true; test = true; { float h = 1.9f * who.d.s; Start_(new Scene { id = "x", song = "lord", title = DB.Floors[0].boss, under = Words[0], shots = new[] { S(2.3f, V(1.6f, .5f, 8.5f), V(1.2f, .7f, 6.8f), V(0, h * .55f, 0), V(0, h * .6f, 0), "", 0, 48, 0, null, true), S(3.8f, V(-1.5f, h * .55f, 3.3f), V(-.5f, h * .8f, 3.0f), V(.5f, h * .72f, 0), V(.55f, h * .76f, 0), "", 0, 44, 0, null, true) } }); int had = -1; while (On) { if (shot != had && t > 1.5f) { had = shot; yield return new WaitForEndOfFrame(); var p = ScreenCapture.CaptureScreenshotAsTexture(1); System.IO.File.WriteAllBytes(Dir + "/lord-" + shot + ".jpg", p.EncodeToJPG(85)); Destroy(p); } yield return null; } }
            System.IO.File.AppendAllText(Dir + "/report.txt", "finished\n"); test = false; Menus.Force = false; In.Robot = false; UnityEditor.EditorApplication.isPlaying = false;
        }
        static System.Collections.IEnumerator Snap_(string n) { yield return new WaitForEndOfFrame(); var q = ScreenCapture.CaptureScreenshotAsTexture(1); System.IO.File.WriteAllBytes(Dir + "/" + n + ".jpg", q.EncodeToJPG(88)); Destroy(q); }
        // every picture of the shot with the hero, small and grey, one after the other, to measure what flickers
        System.Collections.IEnumerator Film(string n)
        {
            var b = new RenderTexture(Screen.width, Screen.height, 0) { useMipMap = true, autoGenerateMips = false }; var q = new RenderTexture(960, 440, 0, RenderTextureFormat.R8); var all = new List<byte[]>(); var said = new System.Text.StringBuilder(); int asked = 0;
            Start_(new Scene { id = "film", song = "intro", title = "Floor One", shots = new[] { All[0].shots[6] } }); while (On && all.Count < 400) { yield return new WaitForEndOfFrame(); if (hold > 0 || t < .6f) continue; ScreenCapture.CaptureScreenshotIntoRenderTexture(b); b.GenerateMips(); Graphics.Blit(b, q); asked++; said.Append(t.ToString("0.000") + " " + (Time.unscaledDeltaTime * 1000).ToString("0.0") + " " + Cam.C.transform.position.ToString("F4") + " " + Game.I.hero.pos.ToString("F3") + "\n"); UnityEngine.Rendering.AsyncGPUReadback.Request(q, 0, TextureFormat.R8, r => { all.Add(r.hasError ? new byte[960 * 440] : r.GetData<byte>().ToArray()); }); }
            for (int i = 0; i < 20; i++) yield return null; using (var f = System.IO.File.Create(Dir + "/" + n + ".bin")) foreach (var a in all) f.Write(a, 0, a.Length); System.IO.File.WriteAllText(Dir + "/" + n + ".txt", said.ToString()); b.Release(); q.Release();
        }
#else
        const bool test = false;
#endif
    }

    public static partial class Menus
    {
        /// some page or question of the menus is open
        public static bool Busy { get { return win != Win.None || askHead != null || Showing; } }
        /// the quest that is over just now belongs to the campaign
        public static bool Main_;
#if UNITY_EDITOR
        public static void Peek(int k) { if (k < 0) { Close(); return; } Open((Pg)3); tab = k; }
#endif
        // ---- the journal: the scenes one has seen, to see again ----
        static void Scenes_(float y)
        {
            float w = (R - L - 48) / 3, h = 104, x = L; int i = 0; foreach (var s in Cine.All) { bool seen = Cine.Seen(s.id); float X = x + i % 3 * (w + 24), Y = y + 10 + i / 3 * (h + 18); i++; bool o = seen && Mx.Point(X, Y, w, h); float e = Mx.Ease(X, Y, o); Mx.Card(X, Y, w, h, new Color(.16f, .12f, .32f, .78f + .2f * e)); if (e > 0) Mx.CardRim(X, Y, w, h, Mx.Of(Cine.Violet, e)); Mx.Img("campaign", X + 16, Y + 12, 80, 80, new Color(1, 1, 1, seen ? 1 : .25f)); Mx.Text(X + 116, Y + 20, w - 260, 36, seen ? s.name : "Not seen yet", 24, seen ? Mx.Cream : Mx.Faint, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(X + 116, Y + 56, w - 260, 30, seen ? s.note : "It comes by itself, on the way", 18, seen ? Mx.Soft : Mx.Faint, TextAnchor.MiddleLeft); if (seen) Mx.Text(X + w - 130, Y, 106, h, "Watch", 20, Cine.Violet, TextAnchor.MiddleRight, Mx.Bold); if (seen && Mx.Hit(X, Y, w, h)) { string id = s.id; if (Game.Now != Mode.City || Inside.On || Cave.On || Inn.In) Say("Outside, in the city or in the wild, you can watch it"); else { win = Win.None; Hud.Show(Panel.None); Game.Next = () => Cine.Play(id); } } }
        }
    }
}
