// The Warlock learns his four companions in quests: Cinder at level 9, Hush at 16, Cairn at 28, Grudge at 40. The words stand in classquests.json ("pet_cinder" and so on), the switch is "pets" there. By Billy.
// Each quest asks for what its pet does in a fight. Four ways to play a step, beside those in ClassPlay.cs:
//   far    whoever falls counts only when nobody stood beside the hero just before (Cinder fights from a distance, and steps back)
//   back   keep still and look ahead, while somebody comes nearer from behind. Whoever turns round has to begin again with a few steps less (Hush comes from behind)
//   load   carry a heavy stone: slow, not on horseback, no dodging, and no blow may hit (Cairn)
//   blows  taking turns: strike when the light runs to the edge, and stand still for the other one's blow (Grudge)
// And three things that are only seen: see (the pet itself), bowls (purple fires), stones. learn: what is said when it is his, one line for each answer.
// Nothing holds the hero fast: whoever walks away finds everything as it was. What one sees of all this is in PetShow.cs.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public partial class ClassPlay
    {
        static string load = "", phase = ""; static float closeAt = -99, unseen, shy, turnT, nextTurn, light; static Vector3 behind, stood; static readonly int[] before = new int[6]; static string beforeOf = "";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void PetsAnew() { load = phase = beforeOf = ""; closeAt = -99; unseen = shy = turnT = nextTurn = light = 0; More = PetStep; Veto = PetVeto; Always = PetAlways; Quests.Struck = Hit; Shown = (q, m) => { if (q.id == "c3") PetShow.Do(4, m == "Wave" ? "call" : m == "Bow" ? "drift" : "hush"); }; }

        static bool Mine_(string how) { return how == "far" || how == "back" || how == "load" || how == "blows"; }
        /// why this does not count, or null
        static string PetVeto(Quest q, int i, ClassQuests.PlayD p) { return p.how == "far" && clock - closeAt < p.t ? p.no : null; }

        static bool PetStep(Quest q, int i, ClassQuests.PlayD p, Hero P, float dt, ref float best)
        {
            if (!Mine_(p.how)) return false; var o = q.goals[i]; bool done = q.have[i] >= o.n; string key = q.id + "/" + q.part + "/" + i; if (p.how == "far") { if (!done) foreach (var f in Fight.Foes) { var d = f.pos - P.pos; d.y = 0; if (f.Alive && f.Hunting && d.magnitude - f.r < p.r) closeAt = clock; } return true; }
            if (p.how == "load") Load(q, i, p, o, P, key, done, ref best); else if (!done && Hour(o) && !Hud.Open) { if (p.how == "back") Back(q, i, p, o, P, dt, key); else Blows(q, i, p, o, P, dt, key, ref best); } return true;
        }

        // ---- a stone on the shoulder. pts: where it lies, and where it has to go ----
        static void Load(Quest q, int i, ClassQuests.PlayD p, GoalD o, Hero P, string key, bool done, ref float best)
        {
            var from = On(p.pts[0], p.pts[1]); var to = On(p.pts[2], p.pts[3]); if (done) { PetShow.Stone(key, to + new Vector3(Mathf.Sin(i * 2.4f + 1) * 1.6f, .1f, Mathf.Cos(i * 2.4f + 1) * 1.6f), i); return; }
            if (load != key) { o.x = from.x; o.z = from.z; PetShow.Stone(key, from + Vector3.up * .15f, i); if (Far(o) < 45 && puff < 0) { puff = .3f; Fx.Bits(from + Vector3.up * .6f, 3, Gold, .7f, -.6f, 1.1f, .045f); } if (load == "" && !Steed.Riding) Offer(o, 3, p.press, () => { load = key; Note(p.lines[0]); Sfx.Play("strap", .6f, .7f); }, ref best); return; }
            o.x = to.x; o.z = to.z; if (Steed.Riding || P.Dashing || P.down || Far(o) > 160) { Drop(p); return; }
            P.Slow(.38f, .3f); PetShow.Stone(key, P.pos + Vector3.up * (1.35f + P.height) + new Vector3(Mathf.Sin(P.a), 0, Mathf.Cos(P.a)) * .1f, i); var h = to - P.pos; h.y = 0; if (h.magnitude > 3.2f) return; load = ""; Note(p.lines[1]); Fx.Dust(to, 14, 4); Sfx.Play("boom", .35f, 1.2f); Quests.Do(o.e, o.w[0]);
        }
        static void Drop(ClassQuests.PlayD p) { load = ""; Note(p.no); Fx.Dust(Me, 12, 4); Sfx.Play("boom", .3f, 1.3f); }
        /// a blow has hit the hero (Quests.Wounded): what he carries falls
        static void Hit() { if (load == "") return; int a = load.IndexOf('/'), b = load.LastIndexOf('/'); var q = Quests.Get(load.Substring(0, a)); int i = int.Parse(load.Substring(b + 1)); var p = q == null || i >= q.goals.Length ? null : Of(q, i); if (p != null && p.how == "load") Drop(p); else load = ""; }

        // ---- she comes from behind ----
        static void Back(Quest q, int i, ClassQuests.PlayD p, GoalD o, Hero P, float dt, string key)
        {
            if (Far(o) > 9) { phase = ""; return; } float yaw = Cam.Yaw; var look = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)); int h = q.have[i]; float near = Mathf.Lerp(8, 1.4f, h / (float)o.n); if (phase != key) { phase = key; unseen = 0; shy = 1.5f; behind = P.pos - look * near; }
            if ((shy -= dt) > 0) { behind = P.pos - look * near; return; }
            var d = behind - P.pos; d.y = 0; float D = Mathf.Max(.01f, d.magnitude); if (Vector3.Dot(d / D, look) > .25f) { PetShow.Gone(4, On(behind.x, behind.z)); q.have[i] = Mathf.Max(0, h - 2); shy = 4; unseen = 0; Note(p.no); Quests.Save(); return; }
            var v = P.velocity; v.y = 0; if (v.magnitude > .4f || Steed.Riding || P.Dashing) { unseen = 0; behind = Vector3.Lerp(behind, P.pos + d / D * near, 1 - Mathf.Exp(-2 * dt)); return; }
            behind = Vector3.Lerp(behind, P.pos + d / D * near, 1 - Mathf.Exp(-dt)); /* she is not drawn: the eye of the game stands behind the hero, and would see her */ PetShow.Ahead(P.pos, yaw, (h + unseen / p.t) / o.n); unseen += dt; if (unseen < p.t) return; unseen = 0; Note(p.lines[Mathf.Min(h, p.lines.Length - 1)]); Sfx.Play("strap", .2f, .6f); Quests.Do(o.e, o.w[0]);
        }

        // ---- three each. moves: "yours" or "his", lines: what is said after each of them ----
        static void Blows(Quest q, int i, ClassQuests.PlayD p, GoalD o, Hero P, float dt, string key, ref float best)
        {
            var at = On(o.x, o.z); var d = P.pos - at; d.y = 0; float far = d.magnitude; if (far > 30) { phase = ""; return; } if (phase != key) { phase = key; nextTurn = 1.5f; turnT = -1; }
            if (far > 5.5f || Steed.Riding) { turnT = -1; nextTurn = Mathf.Max(nextTurn, 1); return; } if ((nextTurn -= dt) > 0) return; int h = q.have[i]; bool his = p.moves[h] == "his";
            if (!his)
            {
                // the light runs along the edge once in 2.6 seconds, and is at its end for .8
                light += dt; float u = Mathf.Repeat(light, 2.6f); PetShow.Edge(at, d / Mathf.Max(.2f, far), Mathf.Clamp01(u / 1.8f)); bool now = u > 1.8f; Offer(o, 5.5f, now ? "Strike" : "Wait for the light", () => { if (now) { PetShow.Hurt(2); Fx.Flash(at + Vector3.up * 1.4f, 1.2f, Fx.Hex); Fight.Shake(.3f); Sfx.Play("metal", .8f, .8f); Turn(q, i, p, h); } else { nextTurn = 1; Note(p.no); } }, ref best); return;
            }
            if (turnT < 0) { turnT = 0; stood = P.pos; PetShow.Do(2, "guard"); Hud.Note("He lifts the axe. Stand", 2); quiet = 1.5f; return; }
            float was = turnT; turnT += dt; var m = P.pos - stood; m.y = 0; if (m.magnitude > .7f || P.Dashing || P.height > .3f) { turnT = -1; nextTurn = 2.5f; Note("He lets the axe sink. \"AGAIN. I HAVE TIME.\""); return; } bool last = h == o.n - 1; if (was < 1.6f && turnT >= 1.6f) PetShow.Do(2, "cleave"); if (turnT < 2.25f) return;
            turnT = -1; Fx.Shock(P.pos, last ? 1.2f : 3, Fx.Hex, .4f); Fx.Dust(P.pos, last ? 4 : 16, 5); Fight.Shake(last ? .1f : .6f); Sfx.Play(last ? "whoosh" : "boom", .7f, .8f); Turn(q, i, p, h);
        }
        static void Turn(Quest q, int i, ClassQuests.PlayD p, int h) { nextTurn = Mathf.Max(2.2f, Long(p.lines[h]) * .7f); light = 0; Note(p.lines[h]); var o = q.goals[i]; Quests.Do(o.e, o.w[0]); }

        // ---- every picture: who is seen where, and whoever has just been learned ----
        static void PetAlways(Hero P, float dt)
        {
            if (beforeOf != Who.P + Bag.Class) { beforeOf = Who.P + Bag.Class; load = phase = ""; for (int k = 0; k < before.Length; k++) before[k] = StateOf(k); } if (Bag.Class != "warlock") return; if (load != "") { var l = load.Split('/'); var c = Quests.Get(l[0]); if (c == null || c.on != 1 || c.part.ToString() != l[1]) load = ""; }
            for (int k = 2; k < ClassQuests.Many; k++) { int s = StateOf(k); if (s == 3 && before[k] != 3) { var e = ClassQuests.Entry("warlock", k); var L = e == null || e.play == null ? null : Array.Find(e.play, p => p.how == "learn"); int c = ClassQuests.Mine[k].choice; if (L != null && L.lines.Length > 0) Note(L.lines[Mathf.Clamp(c - 1, 0, L.lines.Length - 1)], .5f); PetShow.Learned(ClassQuests.PetOf(k)); quiet = 3.5f; } before[k] = s; }
            if (Game.Now != Mode.City || Cave.On || Inside.On || P.down) return; for (int k = 2; k < ClassQuests.Many; k++)
            {
                var q = Quests.Get("c" + k); if (q == null || q.on != 1 && q.on != 2) continue; var e = ClassQuests.Entry("warlock", k); if (e.play == null) continue; foreach (var p in e.play) if (p.part == q.part && p.goal > 98 && p.how != "learn")
                    {
                        // see: goal is 100 and the pet who stands there; he goes on standing while one decides. bowls and stones: goal 100, one after the other as the steps are done; 99, all of them done
                        Func<int, bool> did = j => p.goal == 99 || q.on == 2 || j < q.have.Length && q.have[j] >= q.goals[j].n; var at = On(p.pts[0], p.pts[1]); var d = P.pos - at; d.y = 0; if (d.magnitude > 70) continue;
                        if (p.how == "see") PetShow.Stand(p.goal - 100, at, d.magnitude > .2f ? Mathf.Atan2(d.x, d.z) : 0, dt);
                        else if (p.how == "bowls") for (int j = 0; j * 2 + 1 < p.pts.Length; j++) PetShow.Bowl(k + "/" + j, On(p.pts[j * 2], p.pts[j * 2 + 1]), did(j));
                        else if (p.how == "stones") for (int j = 1; j * 2 + 1 < p.pts.Length; j++) PetShow.Stone("s" + k + "/" + j, did(j - 1) ? at + Vector3.up * (.2f + .38f * (j - 1)) : On(p.pts[j * 2], p.pts[j * 2 + 1]) + Vector3.up * .15f, j - 1);
                    }
            }
        }
        static int StateOf(int k) { var A = ClassQuests.Mine; return Quests.Me == null || A == null || k >= A.Length || A[k] == null ? 0 : A[k].on; }
    }
}
