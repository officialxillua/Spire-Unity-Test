// What is played on the quiet levels: the gate that has to be turned, flags, a cushion, a goodbye; and in the Frozen Court a pulse, the ice, bells, stones. By Billy. See QuietLevel.cs.
// The fights use the game's own creatures. Fight.Won is set while they run: so no wave follows, no level is won and nothing is written about the climb.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public partial class QuietLevel
    {
        static string run = ""; static float t, beat, bad; static int step; static bool fight; static Foe lord; static float lordA, lordTurn, lordV;
        static bool Fighting { get { return fight; } } static bool Busy { get { return run == "ice" || run == "stones" || run == "round" && step > 0; } }
        static void PlayReset() { run = ""; fight = false; lord = null; raised = new string[3]; stone = null; slabs = null; NestReset(); }
        static void PlayBegin() { PlayReset(); t = beat = bad = 0; step = 0; lordA = 0; lordTurn = 6; lordV = 1.7f; if (L.n == 6) { var a = Is("done:visit") ? V(0, 11.6f) : V(8.6f, 0); lord = new Foe("boss", a, 6) { passive = true, name = "Ysmera" }; } else if (L.n == 7) lord = new Foe("boss", V(0, 11.6f), 7) { passive = true, name = "Queen Silkfang" }; else if (L.n == 1) lord = new Foe("boss", V(-3.4f, 12), 1) { passive = true, name = "The Gatekeeper" }; if (lord != null) lord.a = L.n == 1 ? 0 : Mathf.PI; }
        static void PlayEnd() { if (fight) Rest(); if (lord != null) lord.Remove(); if (stone) Destroy(stone); if (slabs != null) foreach (var s in slabs) if (s) Destroy(s); PlayReset(); }
        static void Do(string key) { Quests.Do("lv", key); }
        static void Stop_(string s) { run = ""; if (fight) Rest(); if (s != "") Say(s); }

        // ---- a fight, and the peace after it ----
        static void Arm() { fight = true; Fight.Foes.Clear(); Fight.Active = true; Fight.Won = true; P.peace = false; }
        static void Rest() { fight = false; foreach (var f in Fight.Foes) f.Remove(); Fight.Foes.Clear(); Fight.Orbs.Clear(); Fight.Lock = null; Fight.Active = false; Fight.Won = false; if (P != null) { P.peace = true; P.drawn = false; if (!P.down) P.HealQuiet(100); } }
        static readonly string[] Kinds = { "grunt", "skirm", "grunt", "caster" };
        static void Come(int n) { float share = 1 + .12f * P.level, a = UnityEngine.Random.value * 6.28f; for (int i = 0; i < n; i++) { float g = a + i * 6.28f / n; Fight.Foes.Add(new Foe(Kinds[(i + step) % 4], V(Mathf.Sin(g) * 12, Mathf.Cos(g) * 12), L.n, share)); } }
        static bool Alive { get { foreach (var f in Fight.Foes) if (f.Alive) return true; return false; } }

        /// what is being played for this quest stops, because it was given up
        static void Halt(string id)
        {
            if (NestHalt(id)) return;
            if (id == "flags") { for (int i = 0; i < 3; i++) { if (cloth[i]) Destroy(cloth[i]); raised[i] = null; } answer = 0; } hear = 0; heard = false; pulse = 0; near = false; ringing.Clear();
            if (id == (run == "turn" ? "gate" : run == "bye" ? "bye" : run == "ice" ? "ice" : run == "stones" ? "stones" : run == "bells" || run == "round" ? "bells" : "")) { if (run == "ice") Melt(""); if (stone) Destroy(stone); stone = null; Stop_(""); }
        }

        // ---- something begins ----
        static void Run(string s)
        {
            if (s.StartsWith("chain_")) { Chain(s); return; } if (s.StartsWith("flag:")) { var q = s.Split(':'); Flag(int.Parse(q[1]) - 1, q[2]); return; }
            run = s; t = beat = bad = 0; step = 0; if (NestRun(s)) return;
            if (s == "turn") { Arm(); Come(3); Say("The gate groans. Here they come"); Sfx.Play("toll", .7f, .6f); Fight.Shake(.5f); }
            else if (s == "bye") { Arm(); Come(2); Say("One minute. Keep them away from the two of them"); }
            else if (s == "ice") Ice(); else if (s == "stones") { side = 0; pause = 0; near = false; Stone(); Say("Get behind it, and push with E. The line shows where it will go. Beside it, you sweep"); } else if (s == "bells") { ringing.Clear(); beat = 1.5f; Say("Go to whoever is ringing, and press E"); } else if (s == "round") { step = 0; Say("Begin with Lord Ambrose. Then on, bed by bed"); }
        }
        static void Play(float dt)
        {
            Lord(dt); if (L == null) return; t += dt;
            if (P.down) { Fight.Clear(); Fight.Floor = L.n; Fight.Wave = 0; fight = false; P.Fresh(P.pos, P.a); P.peace = true; run = ""; Say("They leave you lying there, rather embarrassed. Try again when you like"); return; }
            if (L.n == 1) { Flags_(dt); if (run == "turn") Turn(dt); else if (run == "bye") Bye(dt); else if (Is("p:cushion=0")) Cushion(dt); }
            else if (L.n == 6) { if (run == "ice") OverIce(dt); else if (run == "stones") Stones(dt); else if (run == "bells") Bells(dt); else if (run == "round") Round(dt); if (Is("p:visit=2")) Pulse(dt); }
            else if (L.n == 7) Nest(dt);
            foreach (var q in L.things) if (q.look == "glint" && Far(q.x, q.z) < 22 && UnityEngine.Random.value < dt * 3 && Is(q.when)) Fx.Bits(V(q.x, q.z, .7f), 3, Gold, .6f, -.5f, 1.1f, .045f);
        }
        static readonly Color Gold = new Color(1, .82f, .42f), Pale = new Color(.72f, .93f, 1);

        // the lord of the level, off duty. The Gatekeeper looks out over the steps; Ysmera walks her round and never stops
        static void Lord(float dt)
        {
            if (lord == null || L.n == 7) return; float v = 0, yaw;
            if (L.n == 1) { yaw = Is("mem:lampin") ? .9f : hear > 1 ? Mathf.Atan2(P.pos.x - lord.pos.x, P.pos.z - lord.pos.z) : 0; }
            else if (Is("mem:thaw")) { var d = V(0, 11.6f) - lord.pos; v = d.magnitude > .2f ? 1.6f : 0; if (v > 0) { yaw = Mathf.Atan2(d.x, d.z); lord.pos += d.normalized * v * dt; } else yaw = Mathf.PI; }
            else
            {
                bool talks = node != null && node.who == "Ysmera"; lordTurn -= dt; if (lordTurn < 0) { lordTurn = UnityEngine.Random.Range(6f, 11f); lordV = UnityEngine.Random.value < .45f ? -lordV : Mathf.Sign(lordV) * UnityEngine.Random.Range(1.4f, 2.6f); if (Is("p:visit=2") && Far(lord.pos.x, lord.pos.z) < 5) { Sfx.Play("bell", .35f, 1.3f, lord.pos); } }
                v = talks ? 0 : lordV; float r = 8.6f, a = Mathf.Atan2(lord.pos.x, lord.pos.z) + v / r * dt; lord.pos = V(Mathf.Sin(a) * r, Mathf.Cos(a) * r); yaw = talks ? Mathf.Atan2(P.pos.x - lord.pos.x, P.pos.z - lord.pos.z) : a + Mathf.PI / 2 * Mathf.Sign(lordV); v = Mathf.Abs(v);
            }
            lord.a += Mathf.DeltaAngle(lord.a * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-5 * dt)); lord.rig.Flash(Color.white, 0); lord.rig.Set(lord.pos, lord.a, v > .1f ? lord.rig.Stride(lord.d.stand, v / lord.d.s, dt) : lord.d.stand, 12, dt);
            if (L.n == 6 && node == null && !Busy && Far(lord.pos.x, lord.pos.z) < 2.6f && !Is("p:visit=2")) spot = new Spot { say = "Talk to Ysmera", go = () => { with = null; Open(Is("mem:thaw") ? "ys9" : Is("p:visit=3") || Is("dec:visit") ? "yt1" : "ys0"); } };
        }

        // ---- level 1 ----
        static void Chain(string s)
        {
            var order = new[] { "chain_low", "chain_mid", "chain_high" }; int n = 0; foreach (var o in order) if (Mem.Contains("off_" + o)) n++; Sfx.Play("metal", .8f, s == "chain_low" ? .6f : s == "chain_mid" ? .9f : 1.3f);
            if (order[n] != s) { foreach (var o in order) Mem.Remove("off_" + o); Quests.Save(); Fight.Shake(.4f); Say("It snaps back, and the others with it. Begin again"); return; }
            Remember("off_" + s); if (n < 2) { Say(n == 0 ? "It comes off, and the hum goes up a little" : "The second one. Now the gate only hangs by a whistle"); return; } Say("The last one. Somewhere, a very old wheel moves by itself"); Do("1.chains");
        }
        static void Turn(float dt)
        {
            if ((beat -= dt) < 0) { beat = 2.4f; Fight.Shake(.18f); Sfx.Play("strap", .5f, .5f); Fx.Dust(V(UnityEngine.Random.Range(-3f, 3f), 13), 5, 2); }
            if (Alive) return; if ((bad += dt) < 1.3f) return; bad = 0; step++; if (step == 1) { Say("It has gone a third of the way. More of them"); Come(4); } else if (step == 2) { Say("Nearly round. One more time"); Come(4); } else { Stop_("The gate stands still, and the right way round. It is very quiet"); Fight.Shake(.8f); Sfx.Play("toll", .8f, .8f); Do("1.turned"); }
        }
        static void Bye(float dt)
        {
            float left = 60 - t; if (left <= 0) { Stop_("She turns round once more. Then he does. Then they begin to laugh"); Do("1.bye"); return; } if ((beat += dt) > 8) { beat = 0; int n = 0; foreach (var f in Fight.Foes) if (f.Alive) n++; step++; if (n < 5) Come(2); } if (Mathf.CeilToInt(left) != Mathf.CeilToInt(left + dt) && (int)left % 15 == 0 && left > 5) Say((int)left + " seconds. He has forgotten his speech");
            bool inside = false; foreach (var f in Fight.Foes) if (f.Alive && f.st != "spawn" && new Vector2(f.pos.x, f.pos.z - 1).magnitude < 4) inside = true; Fx.Ring(V(0, 1, .12f), 3.92f, 4, inside ? new Color(1, .4f, .4f) : Gold, .7f, .7f);
            if (inside) { if (bad == 0) Now_("Too near! Get it out of the ring", 1.6f); if ((bad += dt) > 3) Stop_("\"We had not quite finished,\" says Lise. She would like to begin again"); } else bad = Mathf.Max(0, bad - dt * .5f);
        }
        // the slower, the quieter. The nearer, the better it hears. Slow walking is always quiet, however fast this hero is. Once heard, one has to go away and come again; nobody is held up
        static float hear, said; static bool heard; static void Cushion(float dt)
        {
            float d = Far(lord.pos.x, lord.pos.z), v = P.velocity.magnitude; said -= dt; if (d > 9.5f) { hear = 0; heard = false; return; } bool soft = v < 2.8f || Hero.Stroll && v < 4.6f; if (heard) { hear = Mathf.Max(0, hear - dt); return; }
            hear = soft ? Mathf.Max(0, hear - dt * .10f) : hear + dt * (v < 7 ? 1.1f : 2.6f) * (1.5f - d / 14); if (!soft && (beat -= dt) < 0) { beat = .3f; Sfx.Play("strap", .3f, 1.5f); Fx.Dust(P.pos, 3, 1.5f); } if (hear > .55f && hear < 1 && said < 0) { said = 5; Now_("The great helmet moves, just a little. Slower (Caps Lock)", 2.4f); }
            if (hear >= 1) { heard = true; hear = 3; Now_("It has heard you. You look at the view, both of you. Go away, and come back more slowly", 3.6f); return; }
            if (d < 2.7f && node == null) spot = new Spot { say = "Put the cushion down", go = () => { hear = 0; Say("It lies there. The Gatekeeper has not moved. Its breathing has"); Do("1.cushion"); } };
        }
        // three flags are three words: this gate, a question, please answer
        static string[] raised = new string[3]; static float answer; static readonly Vector3[] Poles = { V(10.69f, 6.68f), V(11.84f, 4.31f), V(12.41f, 2.19f) }; static readonly GameObject[] cloth = new GameObject[3];
        static void Flag(int i, string colour)
        {
            raised[i] = colour; Hoist(i, colour); Sfx.Play("cloth", .7f); if (raised[0] == null || raised[1] == null || raised[2] == null) return; string all = string.Join(" ", raised); answer = 4.2f; Say(all == "blue white yellow" ? "Three flags. You wait for the wind" : "Three flags. The wind takes them");
        }
        static void Flags_(float dt)
        {
            for (int i = 0; i < 3; i++) if (cloth[i]) cloth[i].transform.localRotation = Quaternion.Euler(0, 200 + 14 * Mathf.Sin(Time.time * 2.1f + i), 4 * Mathf.Sin(Time.time * 3.3f + i)); if (answer <= 0) return; if ((answer -= dt) > 0) return; bool ok = string.Join(" ", raised) == "blue white yellow", red = raised[0] == "red";
            if (ok) { Say("Far in the north, very small, three flags go up"); Say("\"Slower, please. It has been so long that we have forgotten the book.\""); Do("1.flags"); }
            else Say(red ? "On the steps, three people begin to run. You take the flags down again" : "Nobody answers. It did not say what you wanted to say. Down with them"); for (int i = 0; i < 3; i++) { if (cloth[i] && !ok) Destroy(cloth[i]); raised[i] = null; }
        }
        static void Hoist(int i, string c) { if (cloth[i]) Destroy(cloth[i]); var k = new Kit(1); Color a = Looks.Hex(c == "blue" ? "#3f78d8" : c == "white" ? "#f4f1e6" : c == "red" ? "#d8433c" : "#f0c23c"); for (int j = 0; j < 6; j++) { float x = j * .26f, y = .06f * Mathf.Sin(j * 1.1f), z = .10f * Mathf.Sin(j * 1.4f), z1 = .10f * Mathf.Sin((j + 1) * 1.4f), y1 = .06f * Mathf.Sin((j + 1) * 1.1f); Vector3 p = new Vector3(x, y, z), q = new Vector3(x + .26f, y1, z1), u = Vector3.up; var b = Color.Lerp(a, Color.black, .06f * j); k.Tri(p, q, q + u, a, b, b); k.Tri(p, q + u, p + u, a, b, a); k.Tri(p, q + u, q, a, b, b); k.Tri(p, p + u, q + u, a, a, b); } cloth[i] = k.Done("Flag", props ? props.transform : null, false); cloth[i].transform.localPosition = Poles[i] + Vector3.up * 3.3f; }

        // ---- level 6 ----
        // at her side, however she walks. Too far, and one has to begin again
        static float pulse; static bool near; static void Pulse(float dt)
        {
            float d = Far(lord.pos.x, lord.pos.z); if (d < 3) { if (!near) { near = true; Now_("You walk with her. One, two, three ...", 2.4f); } pulse += dt; if ((beat -= dt) < 0) { beat = .43f; Fx.Ring(lord.pos + Vector3.up * 1.4f, .2f, .32f, new Color(1, .5f, .4f), .6f, .1f); Sfx.Play("tick", .25f, .6f); } if (pulse > 18) { near = false; pulse = 0; Say("A hundred and forty. And warm as an oven"); Do("6.pulse"); } }
            else if (d > 4.2f && near) { near = false; if (pulse > 2) Say("She has turned on her heel, and you have lost count"); pulse = 0; }
        }
        // twelve slabs. There is only one way from the white one to the lamp
        static GameObject[] slabs; static readonly bool[] gone = new bool[12]; static int here_, count; static float off; const int First = 1, Last = 8; static Vector3 Slab(int i) { return V((i % 4 - 1.5f) * 2.1f, (i / 4 - 1) * 2.1f + .6f); }
        static void Ice() { if (slabs != null) foreach (var s in slabs) if (s) Destroy(s); slabs = new GameObject[12]; here_ = -1; count = 0; off = 0; for (int i = 0; i < 12; i++) { gone[i] = false; Lay(i); } near = false; Say("Begin at the white slab. Walk away from the ice to stop"); }
        static void Lay(int i) { if (slabs[i]) Destroy(slabs[i]); var k = new Kit(i + 3); Color a = Looks.Hex(gone[i] ? "#35507e" : i == First ? "#ffffff" : "#8fd0f4"), b = Looks.Hex(gone[i] ? "#22365c" : "#5f9fd8"); k.Turned(new float[,] { { .02f, .10f }, { .92f, .09f }, { .98f, .03f }, { .98f, -.02f } }, q => Color.Lerp(a, b, q), 8, gone[i] ? 0 : .25f, false, .04f); if (i == Last) { k.Move(V(-1.1f, .5f), Quaternion.identity, 1); k.Tube(new[] { Vector3.zero, Vector3.up * 1.2f }, q => .05f, q => b, 6); k.Move(V(-1.1f, .5f, 1.35f), Quaternion.identity, 1); k.Ball(.17f, Gold, Color.white, 1); } slabs[i] = k.Done("Slab", null, false); slabs[i].transform.position = Slab(i); }
        static void OverIce(float dt)
        {
            int on = -1; float best = 9; for (int i = 0; i < 12; i++) { var s = Slab(i); float d = Far(s.x, s.z); if (d < best) { best = d; on = i; } } if (best < 3) near = true; if (best > (near ? 6 : 9.5f)) { Melt("You leave the ice alone. It melts into the floor, and waits"); return; }
            if (count > 0) { off = best > 1.22f ? off + dt : 0; if (off > .12f) { Again("You have left the ice. It goes light again"); return; } } if (best > .95f || on == here_) return;
            if (count == 0) { if (on != First) return; } else if (gone[on]) { Again("That one has carried you already. It lets you know"); return; }
            here_ = on; gone[on] = true; count++; Lay(on); Sfx.Play("ice", .4f, .9f + count * .05f); Fx.Bits(Slab(on) + Vector3.up * .2f, 8, Pale, 1.6f, 1, .6f, .04f); if (on != Last) return; if (count < 12) { Again("The lamp goes out. There are slabs you have not been on"); return; }
            Melt("Every one of them, once. It is her round: every bed, no way back, and quickly past the tenth"); Do("6.ice");
        }
        static void Again(string s) { here_ = -1; count = 0; off = 0; for (int i = 0; i < 12; i++) if (gone[i]) { gone[i] = false; Lay(i); } Now_(s, 2.6f); Sfx.Play("cork", .5f, .7f); }
        static void Melt(string s) { run = ""; if (slabs != null) foreach (var q in slabs) if (q) Destroy(q); slabs = null; Say(s); }

        static readonly string[] Beds = { "ambrose", "perpetua", "quill", "tilman", "odile" }; static readonly Dictionary<string, float> ringing = new Dictionary<string, float>(); static int told;
        static readonly string[] Thanks = { "\"Soup? No, thank you. I only wanted to see if there was any.\"", "\"The window. Open. No, shut. No, it was fine.\"", "\"A joke, please. ... Yes. I know that one. Thank you.\"", "\"Oh. You came. I have forgotten what it was.\"", "\"The blanket has slipped. It has slipped back. Good night.\"", "\"Was that my bell? I thought it was his.\"" };
        static ManD Bed(string id) { return Array.Find(L.people, m => m.id == id); }
        static void Bells(float dt)
        {
            if (!Is("p:bells=0")) { run = ""; ringing.Clear(); return; } if ((beat -= dt) < 0) { beat = 2.6f; var free = Array.FindAll(Beds, b => !ringing.ContainsKey(b)); if (free.Length > 0) ringing[free[UnityEngine.Random.Range(0, free.Length)]] = 0; }
            foreach (var b in new List<string>(ringing.Keys)) { var m = Bed(b); float was = ringing[b], q = was + dt; ringing[b] = q; if ((int)(was / .8f) != (int)(q / .8f) || was == 0) { Sfx.Play("bell", .3f, 1.5f, V(m.x, m.z, 1)); Fx.Ring(V(m.x, m.z, 2.3f), .15f, .5f, Gold, .5f, .1f); } Fx.Dot(V(m.x, m.z, 2.4f), .3f, Gold, .8f); if (Far(m.x, m.z) < 2.4f && node == null) { var id = b; spot = new Spot { say = "What is it, " + m.n + "?", go = () => { ringing.Remove(id); Now_(Thanks[told++ % Thanks.Length], 3); Do("6.bell"); } }; } }
        }
        // from bed to bed, when one has said that one would come
        static void Round(float dt)
        {
            if (!Is("p:bells=2")) { run = ""; return; } var m = Bed(Beds[Mathf.Min(step, 4)]); if (step > 0) { float was = beat; beat += dt; if ((int)was != (int)beat) Sfx.Play("tick", .5f, 1.1f); if (beat > 9) { Late("A bell. You are late"); return; } } Fx.Dot(V(m.x, m.z, 2.4f), .28f, step == 0 || beat > 5 ? Gold : Pale, .8f);
            if (Far(m.x, m.z) < 2.6f && node == null) spot = new Spot { say = "Here I am, " + m.n, go = () => { if (step > 0 && beat < 5) { Late("\"Already? You said six or seven.\" Now nobody believes the others"); return; } step++; beat = 0; Now_(step < 5 ? "On time. Somebody lets go of a little bell" : "On time, all five. It is quiet until morning", 2.2f); if (step >= 5) run = ""; Do("6.round"); } };
        }
        static void Late(string s) { step = 0; beat = 0; var q = Tale("bells"); if (q != null && q.on == 1 && q.part == 2) q.have[0] = 0; Now_(s + ". Begin again with Lord Ambrose", 3.2f); }

        // a stone on the ice, a ring, and advice
        static GameObject stone; static Vector3 at_, vel; static bool slides; static float pause; static int side; static readonly Vector3 Goal_ = V(0, 6.6f);
        static readonly string[] Advice = { "\"Elbows!\"", "\"Too much soup in that one.\"", "\"Lovely. Wrong, but lovely.\"", "\"In my day the stones had manners.\"" };
        static void Stone() { if (!stone) { var k = new Kit(5); k.Ball(.46f, Looks.Hex("#7f8fae"), Looks.Hex("#dfe9f8"), 0, .62f); k.Move(Vector3.up * .30f, Quaternion.identity, 1); k.Tube(Kit.Bow(new Vector3(-.16f, 0, 0), new Vector3(0, .22f, 0), new Vector3(.16f, 0, 0), 7), q => .045f, q => Looks.Hex("#c9503c"), 6); stone = k.Done("Stone", null); } at_ = V(0, -6.4f); vel = Vector3.zero; slides = false; stone.transform.position = at_ + Vector3.up * .28f; }
        static void Away_(string s) { run = ""; Destroy(stone); stone = null; Say(s); }
        // where the push would send it: gold when the line runs through the ring
        static void Aim() { var o = at_ - P.pos; o.y = 0; if (o.magnitude < .05f) return; o = o.normalized; var g = Goal_ - at_; g.y = 0; bool hits = Vector3.Dot(g, o) > 0 && (g - o * Vector3.Dot(g, o)).magnitude < 1.2f; var c = hits ? Gold : Pale; var p = at_ + o * .6f + Vector3.up * .12f; Fx.Strip(p, p + o * 4, .09f, .05f, c, .95f, .25f); for (int i = 1; i < 5; i++) Fx.Dot(p + o * (3 + i * 1.5f), .09f, c, .6f); }
        static void Stones(float dt)
        {
            if (!Is("p:stones=0")) { Away_("The game is over, and nobody is quite sure of the rules. Dame Odile wants a word with you"); return; } Fx.Ring(Goal_ + Vector3.up * .1f, 1.62f, 1.75f, Gold, .8f, .8f); Fx.Ring(Goal_ + Vector3.up * .1f, 0, .3f, Pale, .5f, .5f); if ((pause -= dt) > 0) return; if (pause + dt > 0) Stone(); float d = Far(at_.x, at_.z);
            if (d < 4) near = true; if (near && !slides && d > 9 && Far(Goal_.x, Goal_.z) > 9) { Away_("You have had enough of stones. Dame Odile puts it away for you. Ask her when you want another go"); return; }
            if (!slides) { if (d < 3.2f) Aim(); if (d < 1.7f && node == null) spot = new Spot { say = "Push", go = () => { var o = at_ - P.pos; o.y = 0; if (o.magnitude < .05f) return; vel = o.normalized * Mathf.Clamp(P.velocity.magnitude * .95f + .5f, 2.2f, 8.4f); slides = true; Sfx.Play("whoosh", .5f, .6f); } }; return; }
            bool sweep = d < 2.4f; float v = Mathf.Max(0, vel.magnitude - (sweep ? .75f : 1.7f) * dt); vel = vel.normalized * v; at_ += vel * dt; stone.transform.position = at_ + Vector3.up * .28f; stone.transform.Rotate(0, v * 20 * dt, 0); if (sweep && UnityEngine.Random.value < dt * 14) Fx.Bits(at_ + vel.normalized * .7f, 3, Pale, 1.2f, 2, .5f, .035f); bool rim = new Vector2(at_.x, at_.z).magnitude > 13.4f; if (v > .05f && !rim) return;
            slides = false; pause = 1.8f; bool ok = (at_ - Goal_).magnitude < 1.75f; if (ok) { Fx.Burst(at_ + Vector3.up * .4f, 20, Gold, 4); Sfx.Play("level", .4f); Now_("In the ring! Somebody has thrown a pillow into the air", 2.4f); Do("6.stone"); } else Now_(rim ? "Over the edge. A very long silence" : Advice[side++ % Advice.Length], 2.2f);
        }

        // ---- the few things that stand there: plain shapes in the colours of the level, made when they are needed ----
        static void Box(Kit k, Vector3 p, float yaw, float w, float h, float d, string low, string high, float glow = 0) { k.Move(p, Quaternion.Euler(0, yaw, 0), 1); Color a = Looks.Hex(low), b = Looks.Hex(high); Func<float, Vector3[]> r = y => new[] { new Vector3(-w / 2, y, -d / 2), new Vector3(w / 2, y, -d / 2), new Vector3(w / 2, y, d / 2), new Vector3(-w / 2, y, d / 2) }; k.Loft(new List<Vector3[]> { r(0), r(h) }, (i, j) => i == 0 ? a : b, glow, false); }
        static void Scene()
        {
            string s = L.n == 1 ? Is("p:gate=3") + "," + Is("mem:lampin") + "," + Is("mem:lampout") + "," + Is("done:cushion !mem:seencushion") : L.n == 7 ? NestSign : Is("mem:thaw") + "," + Is("new:snow") + "," + Is("p:snow=0") + "," + Is("done:snow") + "," + Is("done:tenth"); if (s == sign && props) return; sign = s; if (props) Destroy(props); props = new GameObject("Quiet level " + L.n); var T = props.transform; var k = new Kit(L.n * 7);
            if (L.n == 1)
            {
                for (int i = 0; i < 3; i++) { k.Move(Poles[i], Quaternion.identity, 1); k.Tube(new[] { Vector3.zero, Vector3.up * 4.6f }, q => .075f - .02f * q, q => Looks.Hex("#8a6246"), 7); k.Move(Poles[i] + Vector3.up * 4.65f, Quaternion.identity, 1); k.Ball(.11f, Looks.Hex("#d99a3c"), Looks.Hex("#ffe2a0")); }
                Box(k, V(11.7f, -6.9f), -60, 1.9f, .45f, .5f, "#8d7fa6", "#d9c3a8"); Box(k, V(-1.4f, -13.6f), 6, 2.4f, .10f, .5f, "#6b4a3a", "#b98a5c"); Box(k, V(-1.4f, -13.6f, .7f), 6, 2.4f, .08f, .45f, "#6b4a3a", "#b98a5c"); for (int i = 0; i < 6; i++) Box(k, V(-2.4f + i * .4f, -13.6f, i % 2 * .68f + .12f), i * 40, .2f, .16f + .04f * (i % 3), .16f, "#7a5a66", i % 2 == 0 ? "#c98a5a" : "#7fa6b8");
                if (Is("p:gate=3")) { k.Move(V(0, 13.6f, 1.1f), Quaternion.Euler(90, 0, 0), 1); k.Gear(.8f, .16f, 9, Looks.Hex("#b98142"), Looks.Hex("#f0c268")); }
                bool a = Is("mem:lampout"), b = Is("mem:lampin"); if (a || b) { var p = a ? V(2.2f, -13.2f) : V(-1.4f, 13); k.Move(p, Quaternion.identity, 1); k.Tube(new[] { Vector3.zero, Vector3.up * 2.3f, new Vector3(.35f, 2.6f, 0) }, q => .05f, q => Looks.Hex("#5a4458"), 6); k.Move(p + new Vector3(.35f, 2.3f, 0), Quaternion.identity, 1); k.Ball(.2f, Gold, Color.white, 1, 1.2f); }
                if (Is("done:cushion !mem:seencushion")) { k.Move(V(-2.2f, -12.4f, .14f), Quaternion.identity, 1); k.Ball(.32f, Looks.Hex("#b8434a"), Looks.Hex("#e88a7a"), 0, .4f); }
            }
            else if (L.n == 7) NestThings(k); else
            {
                bool warm = Is("mem:thaw"); for (int i = 0; i < 10; i++) { float g = -135 + i * 30, r = g * Mathf.Deg2Rad; var p = V(Mathf.Sin(r) * 12.6f, Mathf.Cos(r) * 12.6f); Box(k, p, g, 1.1f, .42f, 2.1f, "#6a86c8", "#cfe8fa"); Box(k, p + Vector3.up * .42f, g, 1.0f, .12f, 1.9f, i == 9 ? "#f4f6fb" : warm ? "#d98a6a" : "#8fb4dc", i == 9 ? "#ffffff" : warm ? "#f2c09a" : "#eafcff"); var o = p + V(Mathf.Sin(r) * .72f, Mathf.Cos(r) * .72f, .5f); k.Move(o, Quaternion.Euler(0, g, 0), 1); k.Ball(.26f, Looks.Hex("#dfe9f8"), Color.white, 0, .5f); if (warm && i % 2 == 0) { k.Move(p + V(Mathf.Cos(r) * .95f, -Mathf.Sin(r) * .95f, .3f), Quaternion.identity, 1); k.Ball(.22f, Gold, Color.white, 1); } }
                Box(k, V(-9.3f, -9.3f), 45, 1.2f, .7f, .6f, "#6a86c8", "#cfe8fa"); if (!Is("new:snow") && !Is("p:snow=0")) { var h = V(4.38f, -4.38f); k.Move(h, Quaternion.identity, 1); if (Is("done:snow")) { k.Turned(new float[,] { { .5f, 0 }, { .4f, .7f }, { .3f, .8f }, { .01f, .82f } }, q => Color.white, 10); foreach (int e in new[] { -1, 1 }) { k.Move(h + new Vector3(e * .2f, 1.05f, 0), Quaternion.Euler(0, 0, e * -14), 1); k.Ball(.15f, Looks.Hex("#dfeefa"), Color.white, 0, 1.7f); } } else { k.Ball(1.0f, Looks.Hex("#c4dcf2"), Color.white, 0, .6f); k.Move(h + Vector3.up * .9f, Quaternion.identity, 1); k.Ball(.62f, Looks.Hex("#c4dcf2"), Color.white); k.Move(h + Vector3.up * 1.7f, Quaternion.identity, 1); k.Ball(.4f, Looks.Hex("#c4dcf2"), Color.white); } }
            }
            k.Done("Things", T); for (int i = 0; i < 3; i++) if (L.n == 1 && raised[i] != null) Hoist(i, raised[i]);
        }
    }
}
