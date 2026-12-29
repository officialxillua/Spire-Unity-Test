// What is played on level 7, the Brood Nest: knots that one ties by walking, a knot that wants slack, woven vows, a lullaby in bells, and the swinging post. By Billy. See QuietLevel.cs.
// Nothing here holds anybody fast: whoever walks away has stopped, and what is done stays done.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public partial class QuietLevel
    {
        // ---- the spinners are the small creatures of this level, on their best behaviour ----
        static readonly Dictionary<string, Foe> small = new Dictionary<string, Foe>(); static bool Here_(string id) { return men.ContainsKey(id) || small.ContainsKey(id); }
        static void Spinner(ManD m, float dt)
        {
            Foe f; bool there = small.TryGetValue(m.id, out f), want = Is(m.when); if (there && !want) { f.Remove(); small.Remove(m.id); return; } if (!want) return;
            if (!there) { if (next > 0) return; next = .12f; f = small[m.id] = new Foe(m.foe, V(m.x, m.z), L.n) { passive = true, name = m.n }; f.a = Mathf.Atan2(-m.x, -m.z); return; }
            float d = Far(m.x, m.z), yaw = d < 5 ? Mathf.Atan2(P.pos.x - m.x, P.pos.z - m.z) : Mathf.Atan2(-m.x, -m.z); Still(f, V(m.x, m.z, with == m && node != null ? .06f * Mathf.Abs(Mathf.Sin(Time.time * 7)) : 0), yaw, dt); if (d < .7f && d > .01f) { var o = P.pos - f.pos; o.y = 0; P.pos += o.normalized * (.7f - d); }
        }
        static void Still(Foe f, Vector3 at, float yaw, float dt) { f.pos = at; f.a += Mathf.DeltaAngle(f.a * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-4 * dt)); f.rig.Flash(Color.white, 0); f.rig.Set(f.pos, f.a, f.d.stand, 12, dt); }

        static void NestReset() { foreach (var f in small.Values) f.Remove(); small.Clear(); foreach (var f in asleep) f.Remove(); asleep.Clear(); wound = 0; peg = -1; primed = false; weave = null; picked.Clear(); flies = false; for (int i = 0; i < 4; i++) ring[i] = 0; }
        static bool NestRun(string s)
        {
            if (s == "knot") { primed = false; loose = 0; Turn_(); Say("Go to the light, then walk into the middle"); } else if (s == "weave") Weave(); else if (s == "lull") { inside_ = false; Awake(""); Say("Ring one of the four bells (E), and go in from another side while it rings"); } else if (s == "post") { swing = 0; flies = false; Say("Stand beside the post, and let go (E) at the right moment"); } else return false; return true;
        }
        static bool NestHalt(string id) { if (id == "web") { wound = 0; peg = -1; tied = 0; } else if (id == "vows" && run == "weave" || id == "lull" && run == "lull" || id == "knot" && run == "knot" || id == "post" && run == "post") { run = ""; weave = null; picked.Clear(); flies = false; primed = false; } else return false; return true; }
        static void Nest(float dt)
        {
            Silkfang(dt); if (Is("p:web=0")) Thread(dt); else if (Is("done:web") || Is("p:web=1") || Is("p:web=2")) Line_(3, Mint);
            if (run == "knot") Loops(dt); else if (run == "weave") Weaving(dt); else if (run == "post") Post(dt); Sleepers(dt); if (run == "lull") Lull(dt);
        }
        static readonly Color Mint = new Color(.55f, 1, .82f), Grey = new Color(.62f, .62f, .72f);

        static void Silkfang(float dt)
        {
            if (lord == null) return; bool rests = Is("mem:rested"); float yaw = rests || node == null || node.who != "Queen Silkfang" ? Mathf.PI + (rests ? 0 : .25f * Mathf.Sin(Time.time * .7f)) : Mathf.Atan2(P.pos.x - lord.pos.x, P.pos.z - lord.pos.z); Still(lord, V(0, 11.6f), yaw, dt * (rests ? .1f : 1));
            if (!rests && UnityEngine.Random.value < dt * 5) Fx.Bits(V(0, 10.6f, 1.2f), 2, Mint, .8f, .5f, .8f, .035f); if (node == null && Far(0, 11.6f) < 3.2f) spot = new Spot { say = rests ? "Look at Queen Silkfang" : "Talk to Queen Silkfang", go = () => { with = null; Open(Is("p:web=2") ? "sf1" : rests ? "sf9" : Is("mem:neworder") ? "sf8" : "sf0"); } };
        }

        // ---- three knots, tied by walking round a peg ----
        static readonly Vector3[] Way = { new Vector3(-2, 0, -10.2f), new Vector3(-3.6f, 0, -6.4f), new Vector3(.8f, 0, -4.4f), new Vector3(-1.6f, 0, -.6f), new Vector3(-13.2f, 0, 3.4f) }; static readonly string[] Ties = { "The Hug: once round, with the clock", "The Goodbye: once round, against the clock", "The Second Thought: once round with the clock, then all the way back" };
        static float wound, was; static int peg = -1; static bool back_; static int tied;
        static void Line_(int whole, Color c) { for (int i = 0; i < 4; i++) { bool ok = i < whole || whole == 3; float y0 = i == 0 ? .8f : 1.1f, y1 = 1.1f; Vector3 a = Way[i] + Vector3.up * y0, b = Way[i + 1] + Vector3.up * y1; if (ok) Fx.Strip(a, b, .03f, .03f, c, .7f, .7f); else for (int k = 0; k < 6; k += 2) Fx.Strip(Vector3.Lerp(a, b, k / 6f), Vector3.Lerp(a, b, (k + 1) / 6f), .02f, .02f, Grey, .5f, .5f); } }
        static void Thread(float dt)
        {
            var q = Tale("web"); tied = q.have[0]; Line_(tied, Mint); if (tied > 2) return; var c = Way[tied + 1]; Fx.Dot(c + Vector3.up * 1.9f, .3f, Gold, .8f); float d = Far(c.x, c.z); if (d > 3.4f) { if (peg >= 0 && Mathf.Abs(wound) > 1) Now_("The thread runs back. Closer to the peg", 2.2f); peg = -1; wound = 0; return; }
            float a = Mathf.Atan2(P.pos.x - c.x, P.pos.z - c.z); if (peg != tied) { if (d > 2.3f) return; peg = tied; wound = 0; back_ = false; was = a; Now_(Ties[tied], 4); return; } if (d < .35f) { was = a; return; } float step_ = Mathf.DeltaAngle(was * Mathf.Rad2Deg, a * Mathf.Rad2Deg) * Mathf.Deg2Rad; was = a; wound += step_; const float Full = 6.1f; int n = Mathf.CeilToInt(Mathf.Abs(wound) / 6.28f * 18);
            for (int k = 0; k < Mathf.Min(n, 18); k++) { float g = a - Mathf.Sign(wound) * k * .349f, h = g - Mathf.Sign(wound) * .349f; Fx.Strip(c + V(Mathf.Sin(g) * .5f, Mathf.Cos(g) * .5f, 1.1f), c + V(Mathf.Sin(h) * .5f, Mathf.Cos(h) * .5f, 1.1f), .04f, .04f, back_ ? Gold : Mint, .9f, .9f); }
            bool ok = false; if (tied == 0) { ok = wound > Full; if (wound < -2.4f) Wrong_("That is the Goodbye. The Hug goes with the clock"); } else if (tied == 1) { ok = wound < -Full; if (wound > 2.4f) Wrong_("That is the Hug. The Goodbye goes against the clock"); } else if (!back_) { if (wound > Full) { back_ = true; wound = Full; Now_("And now it changes its mind. All the way back", 2.6f); } else if (wound < -2.4f) Wrong_("Round with the clock first, and only then back"); } else { if (wound > Full + 1.6f) wound = Full + 1.6f; ok = wound < .25f; }
            if (!ok) return; string[] s = { "The Hug. It holds on", "The Goodbye. It lets the next one through", "The Second Thought. The whole thread is tight, and hums" }; Now_(s[tied], 2.8f); Sfx.Play("strap", .6f, .9f + tied * .2f); Fx.Burst(c + Vector3.up * 1.1f, 18, Mint, 3); peg = -1; wound = 0; Do("7.knots");
        }
        static void Wrong_(string s) { wound = 0; Now_(s, 2.8f); Sfx.Play("cork", .4f, .8f); }

        // ---- nine loops: from the light into the middle, and never too far out ----
        static readonly Vector3 Knot = new Vector3(-4.5f, 0, 5); static float loopA, loose; static bool primed; static Vector3 Light_ { get { return Knot + V(Mathf.Sin(loopA) * 2.7f, Mathf.Cos(loopA) * 2.7f); } }
        static void Turn_() { loopA += UnityEngine.Random.Range(1.4f, 4.6f); }
        static void Loops(float dt)
        {
            var q = Tale("knot"); if (!Is("p:knot=0")) { run = ""; Say("It falls open, all at once, and is only a rope. Thimble says nothing for the first time in years"); return; } float d = Far(Knot.x, Knot.z); if (d > 7) { run = ""; Say("You put the rope down. The knot keeps the loops that you have opened"); return; }
            var l = Light_; Fx.Dot(l + Vector3.up * .6f, primed ? .2f : .42f, Gold, primed ? .4f : .9f); Fx.Ring(Knot + Vector3.up * .1f, 4.25f, 4.32f, d > 3.8f ? new Color(1, .45f, .4f) : Grey, .5f, .5f); Fx.Strip(Knot + Vector3.up * .8f, P.pos + Vector3.up * 1.05f, .03f, .03f, d > 3.8f ? Gold : Mint, .8f, .8f); loose -= dt;
            if (d > 4.3f) { if (primed && loose < 0) { loose = 2.5f; primed = false; if (q.have[0] > 0) q.have[0]--; Quests.Save(); Now_("That was a pull. It likes that, and closes a loop", 2.4f); Sfx.Play("strap", .6f, .6f); } return; }
            if (!primed) { if (Far(l.x, l.z) < 1.1f) { primed = true; Sfx.Play("tick", .4f, 1.4f); } } else if (d < 1.15f) { primed = false; Turn_(); Sfx.Play("cloth", .5f, 1 + q.have[0] * .05f); Fx.Bits(Knot + Vector3.up * .8f, 10, Mint, 1.6f, 1, .6f, .04f); if (q.have[0] == 0) Now_("A loop opens. Thimble has sat down", 2.4f); else if (q.have[0] == 4) Now_("Five. Somebody has stopped chewing", 2.4f); Do("7.loop"); }
        }

        // ---- six threads, seen once. A wrong one is no mistake that ends anything: it is woven in ----
        static readonly string[] Names = { "red", "blue", "gold", "green" }; static readonly Color[] Dyes = { new Color(.95f, .32f, .30f), new Color(.36f, .58f, 1), new Color(1, .82f, .35f), new Color(.42f, .88f, .50f) }; static readonly Vector3[] Spools = { new Vector3(4.6f, 0, -9.6f), new Vector3(6.1f, 0, -8.2f), new Vector3(7.5f, 0, -6.6f), new Vector3(8.7f, 0, -4.9f) }, Frame = { new Vector3(5.2f, 1.1f, -5.6f), new Vector3(6.9f, 1.1f, -3.8f) };
        static int[] weave; static readonly List<int> picked = new List<int>(); static float candle;
        static void Weave() { weave = new int[6]; for (int i = 0; i < 6; i++) { weave[i] = UnityEngine.Random.Range(0, 4); if (i > 0 && weave[i] == weave[i - 1]) weave[i] = (weave[i] + 1 + UnityEngine.Random.Range(0, 2)) % 4; } picked.Clear(); var q = Tale("vows"); if (q != null && q.on == 1) q.have[0] = 0; candle = 9; Say("Look: " + string.Join(", ", Array.ConvertAll(weave, k => Names[k]))); }
        static void Weaving(float dt)
        {
            if (!Is("p:vows=0") || weave == null) { run = ""; return; } bool shows = candle > 0; if (shows && node == null) { candle -= dt; if (candle <= 0) Now_("The candle is out. Now you. Six threads, from the four spools (E)", 3.2f); }
            var side_ = Frame[1] - Frame[0]; for (int i = 0; i < 6; i++) { var p = Frame[0] + side_ * ((i + .5f) / 6); int k = shows ? weave[i] : i < picked.Count ? picked[i] : -1; if (k >= 0) Fx.Strip(p, p + Vector3.up * 1.5f, .10f, .10f, Dyes[k], .95f, .95f); } if (shows) { Fx.Dot(Frame[1] + Vector3.up * 1.9f, .22f + .03f * Mathf.Sin(Time.time * 13), Gold, .9f); return; }
            for (int i = 0; i < 4; i++) { var s = Spools[i]; if (node != null || Far(s.x, s.z) > .95f) continue; int k = i; spot = new Spot { say = "Take " + Names[i], go = () => Pick(k) }; }
        }
        static void Pick(int k)
        {
            if (weave == null || picked.Count > 5) return; picked.Add(k); Sfx.Play("cloth", .5f, .9f + picked.Count * .06f); if (picked.Count == 6) { int off_ = 0; for (int i = 0; i < 6; i++) if (picked[i] != weave[i]) off_++; Mem.Remove("vow_right"); if (off_ == 0) Remember("vow_right"); Say(off_ == 0 ? "Six threads, all of them right. They read it out loud. It is very correct" : off_ == 1 ? "One thread goes somewhere else. They read it out loud, and there the whole nest begins to cry" : "It has turned out quite differently. They read it out loud, and have to stop twice, to blow a great many noses"); Say("Speak to Bobbin, when you like"); run = ""; } Do("7.vow");
        }

        // ---- the little ones, who sleep as long as something rings, and not beside them ----
        static readonly Vector3 Cradle = new Vector3(4.8f, 0, 3.4f); static readonly Vector3[] Bell = { new Vector3(-.2f, 0, 3.2f), new Vector3(4.6f, 0, 8.4f), new Vector3(9.9f, 0, 3.2f), new Vector3(4.9f, 0, -1.6f) }, Lost = { new Vector3(3.3f, 0, 4.5f), new Vector3(6.3f, 0, 4.4f), new Vector3(4.9f, 0, 1.6f) }, Lies_ = { new Vector3(4.7f, 0, 5.4f), new Vector3(3.0f, 0, 2.6f), new Vector3(6.7f, 0, 2.5f), new Vector3(4.8f, 0, 3.5f) }; static readonly float[] ring = new float[4]; static readonly bool[] got = new bool[3]; static readonly List<Foe> asleep = new List<Foe>(); static bool inside_;
        static void Sleepers(float dt)
        {
            if (asleep.Count < 4) { if (next > 0) return; next = .12f; var f = new Foe("skirm", Lies_[asleep.Count], L.n) { passive = true, name = "" }; f.a = asleep.Count * 1.7f; asleep.Add(f); return; } bool up = woke > 0; woke -= dt; for (int i = 0; i < 4; i++) { var f = asleep[i]; Still(f, Lies_[i] + Vector3.up * (up ? .12f * Mathf.Abs(Mathf.Sin(Time.time * 9 + i)) : -.12f + .02f * Mathf.Sin(Time.time * 1.4f + i)), up ? Mathf.Atan2(P.pos.x - f.pos.x, P.pos.z - f.pos.z) : f.a, dt); }
        }
        static float woke; static void Awake(string s) { for (int i = 0; i < 3; i++) got[i] = false; for (int i = 0; i < 4; i++) ring[i] = 0; var q = Tale("lull"); if (q != null && q.on == 1) q.have[0] = 0; if (s == "") return; woke = 2.6f; Now_(s, 3.2f); Sfx.Play("crowd", .3f, 1.6f); }
        static void Lull(float dt)
        {
            if (!Is("p:lull=0")) { run = ""; Say("Three bobbins, and nobody is awake. Hush says WELL DONE, as loudly as she can"); return; } bool any = false, close = false; float d = Far(Cradle.x, Cradle.z);
            for (int i = 0; i < 4; i++) { var b = Bell[i]; float r = Far(b.x, b.z); if (ring[i] > 0) { float o = ring[i]; ring[i] -= dt; if (ring[i] > 0) { any = true; if (r < 2.7f) close = true; } if ((int)(o / .55f) != (int)(ring[i] / .55f)) { Sfx.Play("bell", .35f, 1.2f + i * .12f, b + Vector3.up); Fx.Ring(b + Vector3.up * 1.3f, .2f, .3f + .1f * ring[i], Gold, .7f, .1f); } } else Fx.Dot(b + Vector3.up * 1.3f, .16f, Grey, .6f); if (r < 1.5f && node == null && ring[i] <= 0) { int k = i; spot = new Spot { say = "Ring the bell", go = () => ring[k] = 5.5f }; } }
            if (d < 3.7f) { if (!inside_ && (!any || close)) { inside_ = true; Awake(!any ? "It is quiet. Eight eyes open. Thirty-two eyes. They put the bobbins back, and want a story" : "The bell is right beside you, and beside them. Up they get, and roll the bobbins back"); return; } } else inside_ = false;
            for (int i = 0; i < 3; i++) { if (got[i] || inside_) continue; var b = Lost[i]; Fx.Dot(b + Vector3.up * .25f, .26f, Mint, .9f); if (Far(b.x, b.z) < 1.1f && node == null) { int k = i; spot = new Spot { say = "Take the bobbin", go = () => { got[k] = true; Sfx.Play("pick", .5f); Do("7.bobbin"); } }; } }
        }

        // ---- the post swings, and lets go where one lets go ----
        static readonly Vector3 Pivot = new Vector3(-9.4f, 4.4f, -2); static readonly float[] Aims = { 2.6f, 4.4f, 6.3f }; const float Rope = 3.3f, Wide = 1.05f, Beat_ = 1.9f; static float swing, fly; static bool flies; static Vector3 letter, speed_;
        static Vector3 Basket(float g) { return Pivot + new Vector3(Mathf.Sin(g) * Rope, -Mathf.Cos(g) * Rope, 0); } static float Hang { get { return Wide * Mathf.Sin(swing * Beat_); } }
        static void Post(float dt)
        {
            var q = Tale("post"); if (!Is("p:post=0")) { if (!flies) { run = ""; Say("All three. One letter is still lying on the ledge beside the post"); } return; } swing += dt; float g = Hang; var b = flies ? letter : Basket(g); if (!flies) Fx.Strip(Pivot, b, .025f, .025f, Mint, .9f, .9f); Fx.Dot(b, .2f, Color.white, 1); int k = Mathf.Min(q.have[0], 2);
            for (int i = 0; i < 3; i++) { var a = V(Pivot.x + Aims[i], Pivot.z, .1f); Fx.Ring(a, .72f, .84f, i == k ? Gold : Grey, i < q.have[0] ? .2f : .85f, .6f); }
            if (flies) { fly += dt; speed_.y -= 9.8f * dt; letter += speed_ * dt; if (letter.y > .2f) return; flies = false; float x = letter.x - Pivot.x, e = x - Aims[k]; if (Mathf.Abs(e) < .85f) { Now_(new[] { "Right into the first basket", "Into the second. Tuck claps, with four hands", "Into the last one, at the far end" }[k], 2.2f); Sfx.Play("level", .4f, 1 + k * .15f); Do("7.letter"); } else { Now_(e < 0 ? "Too short. It comes back on its thread" : "Too far. It comes back on its thread", 1.8f); Sfx.Play("cork", .3f); } return; }
            if (Far(-10.2f, -2) < 2.2f && node == null) spot = new Spot { say = "Let go", go = Drop_ };
        }
        static void Drop_() { float g = Hang, v = Wide * Beat_ * Mathf.Cos(swing * Beat_) * Rope; letter = Basket(g); speed_ = new Vector3(Mathf.Cos(g) * v, Mathf.Sin(g) * v, 0); flies = true; fly = 0; Sfx.Play("whoosh", .4f, 1.4f); }

        // ---- what stands there ----
        static string NestSign { get { return Is("mem:neworder") + "," + Is("mem:rested") + "," + Is("done:knot") + "," + Is("done:knife") + "," + Is("done:web") + "," + Is("done:halves") + "," + Is("p:halves=0") + "," + Is("p:post=1"); } }
        static void NestThings(Kit k)
        {
            Color wood = Looks.Hex("#7f6aa8"), dark = Looks.Hex("#4a3f6e"), silk = Looks.Hex("#f0eefc"), glow = Looks.Hex("#c9ff8a"), moss = Looks.Hex("#7a9a5a");
            for (int i = 1; i < 4; i++) { k.Move(Way[i], Quaternion.identity, 1); k.Tube(new[] { Vector3.zero, Vector3.up * 1.5f }, q => .13f - .04f * q, q => Color.Lerp(dark, wood, q), 7); k.Move(Way[i] + Vector3.up * 1.1f, Quaternion.identity, 1); k.Ball(.2f, silk, silk, .2f, .6f); }
            bool open = Is("done:knot"); if (open) { k.Move(Knot, Quaternion.identity, 1); k.Turned(new float[,] { { .2f, 0 }, { .75f, .04f }, { .8f, .14f }, { .3f, .16f } }, q => silk, 14); } else for (int i = 0; i < 9; i++) { float g = i * .698f; k.Move(Knot + Vector3.up * .8f, Quaternion.Euler(i * 23, i * 40, 0), 1); k.Tube(Kit.Bow(new Vector3(-.3f, 0, 0), new Vector3(0, 1.1f + .1f * Mathf.Sin(g), .3f), new Vector3(.3f, 0, 0), 9), q => .085f, q => Color.Lerp(silk, Looks.Hex("#b9a7e0"), q), 6); } k.Move(Knot, Quaternion.identity, 1); k.Tube(new[] { Vector3.zero, Vector3.up * .7f }, q => .10f, q => dark, 6);
            for (int i = 0; i < 4; i++) { var c = Dyes[i]; k.Move(Spools[i], Quaternion.identity, 1); k.Turned(new float[,] { { .02f, .9f }, { .3f, .88f }, { .3f, .80f }, { .22f, .76f }, { .22f, .24f }, { .3f, .20f }, { .3f, .02f } }, q => q > .3f && q < .75f ? c : wood, 12); }
            foreach (var p in Frame) { k.Move(V(p.x, p.z), Quaternion.identity, 1); k.Tube(new[] { Vector3.zero, Vector3.up * 2.8f }, q => .07f, q => wood, 6); } for (int i = 0; i < 2; i++) { k.Move(Vector3.up * (1.05f + i * 1.6f), Quaternion.identity, 1); k.Tube(new[] { V(Frame[0].x, Frame[0].z), V(Frame[1].x, Frame[1].z) }, q => .05f, q => wood, 6); }
            foreach (var b in Bell) { k.Move(b, Quaternion.identity, 1); k.Tube(Kit.Bow(Vector3.zero, new Vector3(0, 2.4f, 0), new Vector3(.4f, 1.75f, 0), 9), q => .05f, q => dark, 6); k.Move(b + new Vector3(.4f, 1.35f, 0), Quaternion.identity, 1); k.Turned(new float[,] { { .02f, .36f }, { .10f, .33f }, { .13f, .12f }, { .2f, 0 } }, q => Looks.Hex("#f0c268"), 10, .2f); }
            k.Move(V(Pivot.x - .9f, Pivot.z), Quaternion.identity, 1); k.Tube(Kit.Bow(Vector3.zero, new Vector3(-.2f, 5.4f, 0), new Vector3(.9f, 4.4f, 0), 10), q => .12f - .05f * q, q => Color.Lerp(dark, wood, q), 7); Box(k, V(-12.6f, -.4f), 88, .9f, .7f, .4f, "#4a3f6e", "#7f6aa8"); if (Is("p:post=1")) Box(k, V(-12.5f, -.4f, .7f), 70, .22f, .02f, .16f, "#fff6dc", "#ffffff", .3f);
            Box(k, V(-11.0f, -6.7f, 1.35f), 40, .05f, .34f, .02f, "#8f9ab0", "#eef4ff"); Box(k, V(-11.0f, -6.7f, 1.22f), 40, .06f, .13f, .04f, "#6b4a3a", "#8a5a3c"); k.Move(V(-11.1f, -6.8f), Quaternion.identity, 1); k.Tube(new[] { Vector3.zero, Vector3.up * 1.8f }, q => .06f, q => dark, 6); if (Is("done:knife")) { Box(k, V(-9.9f, -7.0f, .75f), 48, .9f, .4f, .05f, "#b98a5c", "#e8c79a"); Box(k, V(-9.9f, -7.0f), 48, .08f, .75f, .08f, "#6b4a3a", "#8a5a3c"); }
            k.Move(V(-13.7f, 3.4f, 1.5f), Quaternion.Euler(0, 0, 90), 1); k.Turned(new float[,] { { 1.15f, 0 }, { 1.3f, .12f }, { 1.05f, .24f } }, q => wood, 14); k.Move(V(-13.75f, 3.4f, 1.5f), Quaternion.Euler(0, 0, 90), 1); k.Turned(new float[,] { { .01f, .02f }, { 1.05f, .02f } }, q => Looks.Hex("#bfe4ff"), 14, .8f);
            if (Is("done:web")) { for (int i = 0; i < 5; i++) { k.Move(V(-11.9f, 6.4f + i * .12f, .4f + i * .35f), Quaternion.identity, 1); k.Tube(Kit.Bow(new Vector3(-.5f, 0, -.7f), new Vector3(.1f, -.2f, 0), new Vector3(.2f, 0, .9f), 7), q => .02f, q => silk, 4, .3f); } if (!Is("done:halves") && !Is("p:halves=0")) { Box(k, V(-11.6f, 6.3f, .7f), 20, .16f, .22f, .34f, "#5a4a3a", "#8a6a4a"); Box(k, V(-11.5f, 6.9f, 1.0f), 60, .04f, .2f, .04f, "#c9d2e0", "#ffffff"); Box(k, V(-11.6f, 6.0f, 1.2f), 10, .06f, .16f, .06f, "#c04a5a", "#e87a7a"); } }
            bool more = Is("mem:neworder"), rest = Is("mem:rested"); for (int i = 0; i < (more ? 15 : 9); i++) { float g = (i * 47 + 20) * Mathf.Deg2Rad, r = 13.2f + .5f * Mathf.Sin(i * 2.1f); var p = V(Mathf.Sin(g) * r, Mathf.Cos(g) * r); if (p.z > 9.5f && Mathf.Abs(p.x) < 3 || p.x < -11.5f && p.z > -8 && p.z < 8) continue; k.Move(p, Quaternion.Euler(0, i * 50, i % 2 * 12), 1); k.Ball(.32f, moss, glow, rest ? .1f : .45f, 1.35f); }
        }
    }
}
