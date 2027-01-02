// The small tutorial inside the first chapter (Owen, 1 January: "have a small tutorial during the quest"). One short line at a time, with the real keys of this player, and it goes as soon as one has done the thing.
// Before the steward: look, walk, run, the sign on the compass, speaking. In the first night: strike, get out of the way, parry, the first ability. After it: the map and the journal.
// Nothing stops for it, and nothing has to be done: in the fight a line also goes by itself. Only for a hero in his first chapter, and each line once (kept on this computer). By Jerry Jr
using System;
using UnityEngine;

namespace SpireTest
{
    public class Tutor : MonoBehaviour
    {
        class Lesson { public string id, text; public Func<string[]> keys; public Func<bool> done; public int when; /* 0 before the fight, 1 in it, 2 after it */ public float most; }
        static Tutor I; static Lesson now; static float t, a, ok; static float sum; static Vector3 was; static int hits; static bool broken; static string seen, whose; static float scan;
        static Hero P { get { return Game.I.hero; } } static string K(Act x) { return In.Name(x); } static string M_(MKey k) { return MKeys.Names[(int)k]; }
        static readonly Lesson[] All = {
            new Lesson { id = "look", text = "Look round", keys = () => new[] { "Mouse" }, done = () => (sum += In.Look.magnitude) > 9 },
            new Lesson { id = "walk", text = "Walk", keys = () => new[] { K(Act.Fwd), K(Act.Left), K(Act.Back), K(Act.Right) }, done = () => (sum += Moved()) > 5 },
            new Lesson { id = "run", text = "Hold it to run", keys = () => new[] { K(Act.Sprint) }, done = () => { float m = Moved(); return In.Held(Act.Sprint) && (sum += m) > 9; } },
            new Lesson { id = "sign", text = "The violet lantern on the compass leads you through the campaign", keys = () => new string[0], done = () => Begun || At(), most = 7 },
            new Lesson { id = "pointer", text = "Free your mouse pointer", keys = () => new[] { M_(MKey.Pointer) }, done = () => In.Loose, most = 20 },
            new Lesson { id = "way", text = "Move it onto the quest in the corner on the right, and click Show the way", keys = () => In.Loose ? new string[0] : null, done = () => GuideLine.On, most = 25 },
            new Lesson { id = "wayoff", text = "The thin line leads you there. This key turns it off and on, and so does the button", keys = () => GuideLine.On ? new[] { GuideLine.Key } : null, done = () => !GuideLine.On, most = 10 },
            new Lesson { id = "pointer2", text = "Press it again to look round with the mouse", keys = () => In.Loose ? new[] { M_(MKey.Pointer) } : null, done = () => !In.Loose, most = 20 },
            new Lesson { id = "speak", text = "Speak to him", keys = () => new[] { K(Act.Use) }, done = () => Begun },
            new Lesson { id = "list", text = "What to do next stands here on the right", keys = () => new string[0], done = () => false, most = 7 },
            new Lesson { id = "strike", when = 1, text = "Strike", keys = () => new[] { "Left mouse" }, done = () => { if (In.FireDown) hits++; return hits >= 4; }, most = 14 },
            new Lesson { id = "dodge", when = 1, text = "Get out of the way when one of them raises its weapon", keys = () => new[] { K(Act.Dodge) }, done = () => In.Down(Act.Dodge), most = 14 },
            new Lesson { id = "parry", when = 1, text = "Parry just before the blow lands", keys = () => Combat.On ? null : new[] { K(Act.Parry) }, done = () => In.Down(Act.Parry), most = 14 },
            new Lesson { id = "skill", when = 1, text = "Your first ability. It costs energy", keys = () => Combat.On ? null : new[] { K(Act.S1) }, done = () => In.Down(Act.S1), most = 14 },
            new Lesson { id = "map", when = 2, text = "Open the map", keys = () => new[] { K(Act.Map) }, done = () => MapView.Open, most = 20 },
            new Lesson { id = "book", when = 2, text = "Your journal: the campaign, side quests and scenes you have seen", keys = () => new[] { M_(MKey.Quests) }, done = () => Hud.Open || Menus.Busy, most = 20 } };
        static bool Begun { get { var q = Quests.Me; return q.s > 0 || q.story.on > 0; } } static bool At() { var h = Wild.Here ?? Game.I.here; return h != null && h.say != null && h.say.StartsWith("Speak to "); }
        static float Moved() { var d = P.pos - was; was = P.pos; d.y = 0; return d.magnitude < 3 ? d.magnitude : 0; }
        static string Key { get { return Who.P + "spire.tutor." + Bag.Class; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Zero() { now = null; t = a = ok = sum = 0; hits = 0; broken = false; seen = whose = null; scan = 0; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Application.isBatchMode || !Game.I) return; var g = new GameObject("Tutor"); DontDestroyOnLoad(g); I = g.AddComponent<Tutor>(); I.useGUILayout = false; }
        static bool Quiet { get { return Cine.On || Loading.On || Hud.Open || Menus.Busy || MapView.Open || Menus.Showing || P == null || P.down; } }
        static int Phase { get { return GateNight.On ? 1 : Quests.Me.s > 0 || Quests.Me.story.part > 0 ? 2 : 0; } }

        void Update()
        {
            if (broken || Game.I == null || Game.Building || Game.I.hero == null || !Menus.On) return; try { Step(Mathf.Min(.1f, Time.unscaledDeltaTime)); } catch (Exception e) { broken = true; now = null; Debug.LogException(e); }
        }
        static void Step(float dt)
        {
            if (Game.Now != Mode.City || In.Robot && !GateNight.Test || !Quests.New || Quests.Me == null || Quests.Me.s > 1) { now = null; a = 0; return; } if (whose != Key) { whose = Key; seen = PlayerPrefs.GetString(whose, ","); now = null; }
            if (now != null)
            {
                if (ok > 0) { ok -= dt; a = Mathf.MoveTowards(a, ok < .4f ? 0 : 1, dt * 3.5f); if (ok <= 0) now = null; return; }
                if (now.when != Phase && !(now.id == "list" && Phase == 0)) { End(0); return; } bool finished = now.done(); if (finished) { End(1); return; } if (Quiet || now.when == 1 && !Foes()) { a = Mathf.MoveTowards(a, 0, dt * 5); return; } a = Mathf.MoveTowards(a, 1, dt * 3); t += dt; if (now.most > 0 && t > now.most) End(0); return;
            }
            if ((scan -= dt) > 0) return; scan = .35f; if (Quiet) return; int f = Phase; if (f == 1 && !Foes()) return; foreach (var l in All) if (l.when == f && seen.IndexOf("," + l.id + ",", StringComparison.Ordinal) < 0) { if (l.keys() == null) { Keep(l); continue; } now = l; t = a = ok = sum = 0; hits = 0; was = P.pos; return; }
        }
        static bool Foes() { foreach (var f in Fight.Foes) if (f.Hittable) return true; return false; }
        static void Keep(Lesson l) { seen += l.id + ","; if (!In.Robot) PlayerPrefs.SetString(whose, seen); }
        static void End(int done_) { Keep(now); well = done_ > 0; if (well) Sfx.Play("tick", .5f, 1.2f); ok = well ? .95f : .4f; } static bool well;

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || now == null || a <= 0 || Cine.On || Loading.Hides) return; var k = now.keys(); if (k == null) return; Mx.Begin(); float W = Mx.W, H = Mx.H; const float h = 62; float caps = 0; foreach (var s in k) caps += Mx.CapW(s, 34) + 6; float tw = Mx.Wide(now.text, 21), w = caps + (caps > 0 ? 12 : 0) + tw + 64, x = W / 2 - w / 2, y = H * .575f + 10 * (1 - a); /* above what E does here and the gathering */ bool got = ok > 0 && well;
            Mx.A = a; Mx.Plate(x, y, w, h, .92f); Mx.Spin(x + 2, y + h / 2, 45); Mx.Box(x - 5, y + h / 2 - 7, 14, 14, got ? new Color(.36f, 1, .66f) : Cine.Violet, 2); Mx.Even(); float q = x + 32; foreach (var s in k) { Mx.KeyCap(q, y + 14, s, 34); q += Mx.CapW(s, 34) + 6; } if (caps > 0) q += 12; Mx.Text(q, y, tw + 20, h, now.text, 21, got ? new Color(.62f, 1, .80f) : Mx.Cream, TextAnchor.MiddleLeft); Mx.A = 1; GUI.color = Color.white; GUI.matrix = Matrix4x4.identity;
        }
    }
}
