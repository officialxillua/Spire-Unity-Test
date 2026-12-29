// What Cairn, Hush and Grudge (by Terry) need besides what every pet does (WarlockPets.cs). Their bodies and moves are in WarlockBodies2.cs. By Jimmy.
// Only the least of it is here: they come, walk, strike as the others do, and Cairn falls to pieces instead of going away. What their moves do to enemies is Abel's to write: Do("taunt") and so on gives back when the moment comes.
using UnityEngine;

namespace SpireTest
{
    public static partial class WarlockWays
    {
        // true while the hero himself says who comes and who goes: only then do they come and go in their own slow way, and not after every closed window
        static bool called;
        static FiendBody BodyOf(int k) { PetNames(); return k == 1 && CinderOn ? new CinderBody(!called) : k == 2 ? new DemonBody(!called) : k == 3 ? new GolemBody(!called) : k == 4 ? new PhantomBody(!called) : new FiendBody(k); }
        public static string KeyName(int k) { return "R " + k; }
        // Grudge's axe is long: he stands this much further off and still hits
        static float Arm_(Fiend w) { return w.kind == 2 ? .45f : 0; }
        // his one short taunt, after the leap of the party piece: for a moment all who are near forget the hero
        static void Roar(Fiend w) { L(.60f, () => { if (!fiends.Contains(w) || w.leaping || !w.body.Ready) return; w.cool = Mathf.Max(w.cool, 1.5f); w.wind = -1; float s = w.body.Do("taunt", 1.25f); L(s, () => { if (!fiends.Contains(w)) return; w.brag = Fight.T + 2; Sfx.Play("roar", .7f, .75f, w.p); Boom(.25f); }); }); }
        // where they walk: the giant and the demon at his side, out of the way of the eye, the phantom at the other
        // ---- when there is nobody to fight: a pet is free (Owen, 29 December). It stands where it likes, looks where it likes, strolls about now and then, and comes along when its master goes too far away. Turning round no longer pulls it about.
        // Called to heel it stays near and does not stroll. Those who come for a few seconds only keep their places at his side
        const float Leash = 6, LeashHeel = 3;
        static Vector3 FreePlace(Fiend w, float big, float T, out bool strolls)
        {
            bool close = heel; float far = Far(w.p, me.pos), leash = (close ? LeashHeel : Leash) + big, near = (close ? 1.7f : 3) + big; strolls = false; if (w.strollAt == 0) { w.spot = w.p; w.strollAt = T + 3; w.gaze = w.a; }
            if (far > leash) w.follows = true; else if (w.follows && far < near + .5f && me.speed < .5f) { w.follows = false; w.spot = w.p; w.strollAt = T + R(2.5f, 6); w.gaze = w.a; }
            if (w.follows) { var d = w.p - me.pos; d.y = 0; return me.pos + (d.sqrMagnitude > .01f ? d.normalized : -me.Fwd) * near; }
            if (Far(w.spot, me.pos) > leash) w.spot = w.p; if (T > w.strollAt) { w.strollAt = T + R(4, 10); w.gaze = R(0, 6.283f); if (!close && me.speed < 1 && R(0, 1) < .55f) w.spot = On(me.Inside(me.pos + Dir(R(0, 6.283f), R(near - .8f, leash - .8f)))); }
            // a wall is in between: then it stays where it is
            if (T > w.stuckAt) { if (Far(w.p, w.was) < .15f && Far(w.p, w.spot) > .5f) w.spot = w.p; w.was = w.p; w.stuckAt = T + .5f; }
            // not in his master's way
            if (far < .9f + big) { var d = w.p - me.pos; d.y = 0; w.spot = On(me.Inside(me.pos + (d.sqrMagnitude > .01f ? d.normalized : -me.Fwd) * (1.7f + big))); return w.spot; } strolls = true; return w.spot;
        }
        static void Gaze(Fiend w, float dt) { w.a += Mathf.DeltaAngle(w.a * Mathf.Rad2Deg, w.gaze * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-2.2f * dt)); }
        static float Place_(Fiend w, int i, int n) { return w.kind == 3 || w.kind == 2 ? 1.9f : w.kind == 4 ? -2.1f : Mathf.PI + (i - (n - 1) / 2f) * .9f + .5f; }

        const float Lies = 8;
        /// while a pet is still coming together, or lies in pieces, it does nothing else
        static bool Waits(Fiend w, float T, float dt)
        {
            if (w.uncle) return false;
            // Grudge, beaten, goes down on one knee and turns to dust. The body does that by itself, he is out of the fight at once
            // Cinder, beaten, goes to her knees and burns out to embers, in the same way
            if (w.body is CinderBody && w.hp <= 0) { Worn(w); goalOf.Remove(w); fiends.Remove(w); w.p = On(w.p); w.body.Set(w.p, w.a, 0, 0, 0, 1, dt); w.body.Do("fall"); w.body.Leave(); return true; }
            if (w.kind == 2 && w.hp <= 0) { Worn(w); goalOf.Remove(w); fiends.Remove(w); w.p = On(w.p); w.body.Set(w.p, w.a, 0, 0, 0, 1, dt); w.body.Do("fall"); w.body.Leave(); Sfx.Play("roar", .4f, .6f, w.p); return true; }
            if (w.kind == 3 && !w.guest && w.hp <= 0 && w.rise <= 0) { w.rise = T + Lies; w.wind = -1; w.leaping = false; w.y = 0; goalOf.Remove(w); w.land = null; w.body.Do("break"); Sfx.Play("boom", .7f, .8f, w.p); Hud.Note("Cairn falls to pieces", 1.4f); }
            if (w.rise > 0) { w.hp = w.max * .6f; w.tg = null; if (T > w.rise - GolemBody.Gathering && w.body.Doing != "gather" && !w.body.Ready) { w.body.Do("gather"); Sfx.Play("metal", .5f, .6f, w.p); } if (T >= w.rise && w.body.Ready) { w.rise = 0; w.cool = .5f; } }
            else if (w.body.Ready) return false;
            w.p = On(w.p); w.body.Set(w.p, w.a, 0, 0, 0, 1, dt); return true;
        }

        // Party piece, until Abel has written what it is for these two
        static void Trick2(Hero p, Fiend w, float part, Cast x)
        {
            if (w.kind == 3) { float s = w.body.Do("taunt"); L(s, () => { if (!fiends.Contains(w)) return; w.brag = Fight.T + 5; Sfx.Play("roar", .8f, .6f, w.p); Boom(.4f); }); }
            else { float s = w.body.Do("hush"); L(s, () => { if (fiends.Contains(w)) p.Each(w.p, 4 * p.mR, f => f.Slow(.4f, 3)); }); }
        }

#if UNITY_EDITOR
        // to look at the moves: the key = shows the next one of the pet that is out, and says its name
        static int shown = -1;
        static void TryMoves() { var w = Main; if (w == null || !In.Code(In.KeyOf("Equals")) || !w.body.Ready) return; var M = w.body.Moves; if (M.Length == 0) return; shown = (shown + 1) % M.Length; var m = M[shown]; if (m.name == "gather" || m.name == "appear") { shown = (shown + 1) % M.Length; m = M[shown]; } if (w.kind == 2 && m.name == "leave") Call(-1); else if (w.kind == 2 && m.name == "fall") w.hp = 0; else w.body.Do(m.name); if (m.name == "break") w.rise = Fight.T + 5; if (m.name == "vanish") L(.8f, () => { if (fiends.Contains(w)) w.body.Do("appear"); }); Hud.Note(m.name + ", " + m.length + " s, its moment at " + m.moment, 1.6f); }
#else
        static void TryMoves() { }
#endif
    }
}
