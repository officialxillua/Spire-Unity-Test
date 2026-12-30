// The Warlock turns a page by hand: the right hand comes to the book, a fingertip catches the outer edge of the right page, carries it over in an arc, presses it down on the left with a light stroke and goes back.
// The leaf leads and the finger follows it: first the leaf is bent (Arms.Tome), then the fingertip is set exactly on its edge. So the two never part, however few pictures there are in a second.
// Any spell, dodge, blow, guard, jump or run ends it in the same picture: the hand flows into the new pose, and the leaf falls to the nearer side. It changes no time and no place of a spell.
using UnityEngine;

namespace SpireTest
{
    public partial class Reading
    {
        // ---- numbers to tune (seconds; lengths in metres on the body's own scale) ----
        /// the pause between two flips at ease, from the end of one to the reach of the next, the shortest and the longest (so a flip comes every 10 to 21 seconds; Owen, 29 December: only now and then). Two pauses in a row differ by at least Unlike
        static readonly float[] Gap = { 9.0f, 20.0f }; const float Unlike = .8f;
        /// after the last spell, blow or dodge: this long nothing happens, then a quick flick may come; so long it still counts as a fight
        const float Pause = 1.1f, Fighting = 7;
        /// how fast the hand is out of the way when something cuts in. In a spell it is also gone long before the hit
        const float Away = .12f;
        /// of a hundred flips at ease so many are quick ones, and so many leaf through several pages
        const float QuickOnes = 30, ManyOnes = 14;
        // reach: the way to the edge; carry: with the leaf; press: the stroke on the left page; back: the way home. upTo: how far over the finger takes it (1: all the way). lead: how far the held corner runs ahead of the fold; lag: how far the free corner stays behind
        struct Kind { public float reach, carry, press, back, upTo, lead, lag, eyes; public int leaves; }
        static readonly Kind[] Kinds =
        {
            new Kind { reach = .38f, carry = .58f, press = .26f, back = .44f, upTo = 1, lead = .27f, lag = .13f, eyes = 1, leaves = 1 },     // calm
            new Kind { reach = .30f, carry = .36f, press = 0, back = .42f, upTo = .64f, lead = .30f, lag = .17f, eyes = .9f, leaves = 1 },   // quick: the finger lets go past the middle, the leaf falls by itself
            new Kind { reach = .40f, carry = .66f, press = .26f, back = .44f, upTo = 1, lead = .24f, lag = .10f, eyes = 1, leaves = 3 },     // a few leaves at once
            new Kind { reach = .20f, carry = .26f, press = 0, back = .28f, upTo = .62f, lead = .30f, lag = .17f, eyes = .35f, leaves = 1 },  // a flick between two spells
        };
        // where on the edge the finger takes hold (up the page from its middle), the least and the most
        static readonly float[] Take = { .030f, .062f };
        // the way the finger points and the way the palm looks: at the right edge, upright, on the left page. In the space of the book: x to the reader's right, y out of the pages, z up the page
        static readonly Vector3[] Points = { new Vector3(-.62f, -.50f, .60f), new Vector3(-.80f, -.28f, .53f), new Vector3(-.47f, -.55f, .69f) }, Palms = { new Vector3(-.55f, -.83f, 0), new Vector3(-.80f, -.60f, 0), new Vector3(-.30f, -.95f, 0) };
        // so much the left hand holds the book away while the leaf stands up, so that its lower corner clears the chest and the collar
        static readonly Vector3 Off = new Vector3(0, -.04f, .085f);
        // how far a hand that hangs low keeps off the book on its way up and down: to the side, up, ahead
        static readonly Vector3 Around = new Vector3(.24f, 0, .03f);
        // how much the joints of the fingers are bent: the first finger, the others, and the others while they press the page down
        static readonly float[] Pointing = { .30f, .34f, .20f }, Loose = { -.14f, .50f, .36f }, Flat = { .16f, .26f, .18f }; const float TipLong = .027f;
        // the flesh of the fingertip: so far beyond the edge, and so far under the leaf, is the middle of it while it holds
        static readonly float[] Skin = { .0035f, .0030f };
        // how high the elbow is held, woman and man: high enough that a wide sleeve clears the right page
        static readonly float[] Elbow = { -.05f, -.70f };

        int kind = -1, before = -1; float ft, tempo = 1, takeZ, gap = -1, gapWas, since = 99, lost, pageK, from_, out_, outFor; bool cut, taken; uint dice; int spells = 2; static uint thrown; Vector3 touch, touchWas, let, letV, goalAt; Quaternion goalTurn = Quaternion.identity; float gazeK; Vector3 gaze;
        /// a flip by hand is on; how far the hand belongs to it
        public bool Paging { get { return kind >= 0; } } public float PageHand { get { return pageK; } }

        // its own dice, so that no two Warlocks turn their pages together and nobody else's chances are touched
        float Dice(float a, float b) { if (dice == 0) dice = 2463534242u + ++thrown * 7919u; dice ^= dice << 13; dice ^= dice >> 17; dice ^= dice << 5; return a + (b - a) * (dice % 100000u / 100000f); }
        void Wait() { float g = Dice(Gap[0], Gap[1]); if (Mathf.Abs(g - gapWas) < Unlike) g += g > (Gap[0] + Gap[1]) / 2 ? -2 * Unlike : 2 * Unlike; gap = gapWas = g; }

        // one picture of the clock: whether a flip begins, goes on or is cut short. raw: how fast the figure really moves in this picture
        void Pages(Doing d, bool fresh, float on, float raw, bool walk, bool run, Arms.Tome tome, float dt)
        {
            if (gap < 0) { gapWas = 0; gap = Dice(2.5f, 6); }
            bool must = !d.armed || on > 0 || d.casts || d.tuck || d.hurt || d.guard || d.air || run || raw > 2.9f; lost = d.ready || walk ? 0 : lost + dt;
            if (d.casts || d.tuck || d.hurt || d.guard) since = 0; else since += dt; if (fresh) gap = Mathf.Max(gap, Dice(3, 6)); /* a spell no longer calls for a flip after it */
            if (kind >= 0)
            {
                if (!cut && (must || lost > .15f)) { cut = true; from_ = pageK; out_ = 0; outFor = d.casts ? Mathf.Clamp(d.hit * .6f, .06f, Away) : Away; tome.Free(false); }
                if (cut) { out_ += dt; pageK = from_ * (1 - Sm(0, outFor, out_)); if (out_ >= outFor) Done(); return; }
            }
            else
            {
                if (must || lost > 0 || dt <= 0) return; gap -= dt; bool fight = since < Fighting; if (gap > 0 || still < .45f || since < Pause || open < .93f || tome.Turns) return;
                float g = Dice(0, 100); kind = fight ? 3 : g < QuickOnes ? 1 : g < QuickOnes + ManyOnes && before != 2 ? 2 : 0; before = kind; ft = 0; tempo = Dice(.93f, 1.10f); takeZ = Dice(Take[0], Take[1]); cut = taken = false; Wait();
            }
            var k = Kinds[kind]; ft += dt / tempo; float t = ft - k.reach; if (t < 0) { pageK = Sm(0, k.reach * .92f, ft); return; } pageK = 1;
            if (!taken) { taken = true; if (tome.Take(k.leaves) == 0) { cut = true; from_ = 1; out_ = 0; outFor = Away * 2; return; } }
            if (t < k.carry) { float s = t / k.carry; tome.Carry(k.upTo < 1 ? k.upTo * s * Mathf.Sqrt(s) : s * s * (3 - 2 * s), k.lead, k.lag, dt); return; }
            if (tome.Holds) { tome.Carry(k.upTo, k.lead, k.lag, dt); tome.Free(true); let = touch; letV = dt > 0 ? (touch - touchWas) / dt : Vector3.zero; if (letV.magnitude > .8f) letV = letV.normalized * .8f; page = 0; }
            t -= k.carry + k.press; if (t > 0) { pageK = 1 - Sm(0, k.back, t); if (t >= k.back) Done(); }
        }
        void Done() { kind = -1; pageK = 0; cut = false; }
        // from a moment before the hand is at the edge the left thumb is wanted out of the fold
        bool Coming { get { return kind >= 0 && !cut && ft > Kinds[kind].reach - .15f && ft < Kinds[kind].reach + Kinds[kind].carry; } }
        float offK; bool Leafs { get { return kind >= 0 && !cut && ft < Kinds[kind].reach + Kinds[kind].carry * .75f; } }
        // how much the eyes are with the page
        float Watching { get { if (kind < 0 || cut) return 0; var k = Kinds[kind]; float end = k.reach + k.carry + k.press; return k.eyes * Sm(0, k.reach * .7f, ft) * (1 - Sm(end + .10f, end + k.back + .1f, ft)); } }

        // a place over the left page, and back again: x from the fold outwards, h above the paper, z up the page
        Vector3 OnLeft(Vector3 q) { var p = OnPage(q.x, q.y, q.z); p.x = -p.x; return p; }
        Vector3 FromLeft(Vector3 p) { float e = Mathf.PI / 2 - Arms.Tome.Spread(open), c = Mathf.Cos(e), s = Mathf.Sin(e), X = -p.x - .028f; return new Vector3(X * c + p.y * s, -X * s + p.y * c - .036f, p.z); }
        // where the fingertip has to be, in the space of the book
        Vector3 Tip(Arms.Tome tome)
        {
            var k = Kinds[kind]; float t = ft; if (t < k.reach) { float s = 1 - Sm(0, 1, t / k.reach); return tome.Edge(takeZ, Skin[0], 0) + new Vector3(.055f, .070f, -.030f) * s; } t -= k.reach; if (tome.Holds) return tome.Edge(takeZ, Skin[0], Skin[1] * Sm(0, .12f, t)); t -= k.carry;
            if (k.press <= 0) { float v = (1 - Mathf.Exp(-9 * t)) / 9; return let + letV * v + new Vector3(.03f, .05f, -.03f) * Sm(.05f, k.back, t); } // it swings on for a moment and is drawn back
            var q = FromLeft(let); float u = Sm(0, k.press * 1.1f, t), h = Mathf.Lerp(q.y, .002f, Sm(0, k.press * .85f, t)); return OnLeft(new Vector3(q.x - .050f * u, h, q.z - .050f * u)) + new Vector3(.12f, .10f, .07f) * Sm(k.press * .9f, k.press + k.back, t);
        }
        // the right arm: laid over whatever the pose says, as much as the hand belongs to the page
        void PageArm(Arms.Tome tome, Vector3 held, Quaternion turned, Vector3 C, Quaternion U)
        {
            if (kind < 0) return; var J = f.J; int h = hand[0]; var k = Kinds[kind]; float t = ft - k.reach, over = Mathf.Clamp01(t / k.carry) * k.upTo, press = k.press > 0 ? Sm(k.carry * .8f, k.carry + .06f, t) * (1 - Sm(k.carry + k.press, k.carry + k.press + .2f, t)) : 0;
            if (!cut)
            {
                touchWas = touch; touch = Tip(tome); int a = over < .5f ? 0 : 1; float b = Sm(0, 1, over * 2 - a); var way = Nrm(Vector3.Lerp(Points[a], Points[a + 1], b)); var pal = Vector3.Lerp(Palms[a], Palms[a + 1], b); pal = Nrm(pal - way * Vector3.Dot(pal, way));
                var R = turned * Quaternion.LookRotation(way, pal) * rrest; var p = J[index[0]] - J[h]; var g = Quaternion.identity; for (int i = 0; i < 3; i++) { g = g * About(knuckles[0], -Pointing[i]); p += g * (i < 2 ? J[index[i + 1]] - J[index[i]] : Nrm(J[index[2]] - J[index[1]]) * TipLong); }
                var W = held + turned * touch - R * p; var iu = Quaternion.Inverse(U); goalAt = iu * (W - C); goalTurn = iu * R;
            }
            // cut short, it leaves from where it was before the chest, and not from where the book has gone
            if (pageK < .002f) return; var goal = C + U * goalAt;
            // a hand that hangs beside the leg comes up outside the book, and not through it
            goal += level * Around * (4 * (1 - pageK) * Sm(-.02f, .16f, held.y - f.at[h].y)); Limb(0, goal, U * goalTurn, pageK, level * new Vector3(.80f, Elbow[f.body.female ? 0 : 1], -.20f), .35f, .28f);
            foreach (int i in tail[0])
            {
                Quaternion q; if (side[i]) q = About(knuckles[0], (part[i] == 0 ? .10f : .22f)); else { float a = digit[i] == 0 ? Pointing[part[i]] : Mathf.Lerp(Loose[part[i]] + .07f * (digit[i] - 1), Flat[part[i]], press); q = About(knuckles[0], -a); }
                f.rot[i] = Quaternion.Slerp(f.rot[i], f.rot[f.body.up[i]] * q, pageK); f.Chain(i);
            }
        }
    }
}
