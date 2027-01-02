// Parts of a boss that break off (Abel, 31 December; Owen: "Players can break off a boss's horn or arm during the fight. The boss loses the attack that belongs to it,
// and the piece can be used for crafting."). Here are the numbers, the table of the bosses, and the rules, without Unity, so that they can be tried alone (also over bad lines).
// PartsShape.cs works out what is left of a body, BossParts.cs lays both onto the game.
// With several players ONE game decides: the one that leads the enemy (NetFoes.cs). Every game counts only what its own hero did to each part and says it as a sum that never goes down,
// so a word that is lost, late or said twice changes nothing. The leader adds the sums up, says who did how much, and which parts are off. Two private words, nothing new for the server:
//   pth<den>|fight|mask|a,b,c            to the leader: so much did I do to the first, second, third part; what I have seen break
//   pts<den>|fight|mask|id,a,b,c|id,...  from the leader to all near: everybody's sums. mask: 1, 2, 4 for the parts that are off
// fight: a number the leader takes when the first blow on a part falls; another one: the boss is whole again.
// An older game reads over both. If an older game leads, nobody says pts, and then nothing breaks for anybody.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpireTest
{
    /// one place where a body is cut. All in the measure of the body's own mesh, +x its right side
    public class PartCut
    {
        /// Point: the rest is drawn together into a stump at c. Round: what stands out further than r from c is broken down to short stubs. Gone: a thing that hangs free is simply no longer there
        public enum How { Point, Round, Gone }
        public How how; /// the joints it hangs on (100: what the right hand holds, 101: the left one; none: any), or for bodies of loose pieces which piece
        public int[] bones = new int[0]; public float[] lo, hi, c, n = { 0, 1, 0 }; public float r; /// how wide the fresh break may be
        public float cap = .05f;
    }
    public class BreakD
    {
        /// say: as one reads it ("Left horn"). lost: the blows that go with it ("trick": what the lords of the Spire do beside their blows). more: what comes more often instead
        public string say; public string[] lost, more; /// 1 its right side, -1 its left, 0 in front or on the head, 2 behind
        public int side; /// where to aim: a place at this joint (or loose piece), and how wide
        public int bone; public float[] at; public float wide = .2f; public PartCut[] cuts;
        /// what it is made of, for the sound (bone, wood, stone, glass, steel), its fresh break and the cracks, as colours
        public string stuff, fresh, crack = "#17131c";
    }
    public class PartBoss
    {
        /// key: as the game finds it; item: the piece in the bag; what, text: its name there; ic: whose picture it borrows; rare; worth
        public string key, name, item, what, text; public int ic, rare, worth, place, kind; /// every blow it has, as it is picked ("a+b" is a chain); own: its blows before it is hurt (phase 1)
        public string[] blows; public BreakD[] parts;
    }

    public static class PartRules
    {
        // ==== THE NUMBERS ====
        /// so much of a boss's whole life has to land on one part. Areas, what lingers, and whoever fights for one count half
        public const float Need = .25f, Half = .5f; /// cracks show at these parts of it
        public static readonly float[] Steps = { .25f, .5f, .75f }; /// how long it staggers (seconds), and how much more often the other blows come, and how much sooner again
        public const float Stagger = 2, More = 2.2f, Sooner = .6f; /// who did at least so much of a boss's life has helped enough for a piece
        public const float Fair = .08f; /// never fewer blows than this are left
        public const int Least = 2; public const int Most = 3;
        // ==== end of the numbers ====

        static float[] V(float x, float y, float z) { return new[] { x, y, z }; }
        static PartCut Cut(PartCut.How how, int[] bones, float[] lo, float[] hi, float[] c, float[] n, float r = 0, float cap = .05f) { return new PartCut { how = how, bones = bones, lo = lo, hi = hi, c = c, n = n, r = r, cap = cap }; }
        static BreakD P(string say, int side, string lost, string more, string stuff, string fresh, int bone, float[] at, float wide, params PartCut[] cuts) { return new BreakD { say = say, side = side, lost = lost.Split(' '), more = more.Split(' '), stuff = stuff, fresh = fresh, bone = bone, at = at, wide = wide, cuts = cuts }; }
        static BreakD Crack(this BreakD p, string c) { p.crack = c; return p; }
        const PartCut.How Point = PartCut.How.Point, Round = PartCut.How.Round, Gone = PartCut.How.Gone;
        static readonly string[] Lord = { "sweep", "sweep+back", "smash", "charge", "quake", "poke+upper", "pnd1+pnd2", "stomp" };
        static PartBoss B(string key, string name, string item, string what, string text, int ic, int rare, int place, int kind, string[] blows, params BreakD[] parts) { return new PartBoss { key = key, name = name, item = item, what = what, text = text, ic = ic, rare = rare, worth = rare > 2 ? 60 : 40, place = place, kind = kind, blows = blows, parts = parts }; }

        /// every boss that can lose something. place, kind: what a smith makes of the piece (Gear.Code; place 7, kind 0 to 2: the weapon of the Spire for the own class)
        public static readonly PartBoss[] All = {
            B("gate", "The Gatekeeper", "bossgate", "Horn of the Gatekeeper", "White, and longer than an arm. It has been through a great many doors.", 3, 2, 2, 29, Lord,
                P("Right horn", 1, "charge", "poke+upper smash", "bone", "#e9dfc6", 2, V(.18f, .86f, .2f), .2f, Cut(Point, new[] { 2 }, V(.112f, .69f, .0f), V(.4f, 1.2f, .5f), V(.118f, .745f, .2f), V(.96f, .28f, 0))),
                P("Left horn", -1, "quake", "stomp pnd1+pnd2", "bone", "#e9dfc6", 2, V(-.18f, .86f, .2f), .2f, Cut(Point, new[] { 2 }, V(-.4f, .69f, .0f), V(-.112f, 1.2f, .5f), V(-.118f, .745f, .2f), V(-.96f, .28f, 0)))),
            B("bone", "Vargrim, the Bone King", "bossbone", "Crown bone of Vargrim", "Gilded, and still a little proud of it.", 3, 2, 0, 29, Lord,
                P("Crown", 0, "trick", "charge quake", "bone", "#efe3c2", 2, V(0, .9f, .25f), .28f, Cut(Round, new[] { 2 }, V(-.5f, .575f, -.3f), V(.5f, 1.2f, .5f), V(0, .64f, .14f), V(0, 1, 0), .262f)),
                P("Left arm", -1, "pnd1 pnd2 pnd3", "poke+upper stomp", "bone", "#efe3c2", 6, V(-.58f, -.08f, .05f), .22f, Cut(Point, new[] { 6, 101 }, V(-1, -.6f, -.5f), V(0, .06f, .5f), V(-.475f, .055f, .04f), V(-.5f, -.86f, 0), 0, .075f))),
            B("root", "Mother Thornroot", "bossroot", "Branch of Mother Thornroot", "It is in flower, and it does not mind the season.", 24, 2, 4, 29, Lord,
                P("Antlers", 0, "trick", "charge quake", "wood", "#d9b27c", 2, V(0, 1.0f, .1f), .3f, Cut(Point, new[] { 2 }, V(.075f, .885f, -1), V(.5f, 1.3f, .27f), V(.185f, .9f, .08f), V(.1f, .93f, -.35f), 0, .08f), Cut(Point, new[] { 2 }, V(.02f, .985f, -1), V(.5f, 1.3f, .1f), V(.185f, .9f, .08f), V(.1f, .93f, -.35f)), Cut(Point, new[] { 2 }, V(-.5f, .985f, -1), V(-.02f, 1.3f, .1f), V(-.185f, .9f, .08f), V(-.1f, .93f, -.35f)), Cut(Point, new[] { 2 }, V(-.5f, .885f, -1), V(-.075f, 1.3f, .27f), V(-.185f, .9f, .08f), V(-.1f, .93f, -.35f), 0, .08f)),
                P("Left arm", -1, "pnd1 pnd2 pnd3", "smash stomp", "wood", "#d9b27c", 6, V(-.4f, -.15f, .15f), .2f, Cut(Point, new[] { 6, 101 }, V(-1, -.7f, -.5f), V(-.2f, -.03f, .6f), V(-.335f, -.035f, .15f), V(-.45f, -.89f, 0), 0, .075f))),
            B("tide", "Tidecaller Ozmaru", "bosstide", "Crest of Ozmaru", "Thin as a sail, hard as a shell. Hold it up and it hums like the sea.", 11, 2, 3, 29, Lord,
                P("Crest", 2, "trick", "charge poke+upper", "glass", "#f0c9b0", 2, V(0, .82f, -.2f), .28f, Cut(Point, new[] { 2 }, V(-.085f, .4f, -.7f), V(.085f, 1.3f, .2f), V(0, .70f, -.07f), V(0, .53f, -.85f), 0, .11f)),
                P("Lantern", 0, "quake", "stomp sweep+back", "steel", "#ffe9a6", 2, V(0, .98f, .5f), .2f, Cut(Point, new[] { 2 }, V(-.08f, .74f, .18f), V(.08f, 1.3f, 1), V(0, .77f, .225f), V(0, .85f, .52f), 0, .02f))),
            B("ember", "Cindermaw", "bossember", "Horn of Cindermaw", "Black, and warm on the inside. Do not put it in the straw.", 11, 2, 0, 30, Lord,
                P("Right horn", 1, "charge", "smash poke+upper", "stone", "#ff9a3c", 2, V(.32f, .92f, .17f), .22f, Cut(Point, new[] { 2 }, V(.155f, .70f, -.2f), V(.6f, 1.2f, .5f), V(.19f, .765f, .17f), V(.86f, .5f, 0))).Crack("#ff8a2c"),
                P("Left horn", -1, "quake", "stomp pnd1+pnd2", "stone", "#ff9a3c", 2, V(-.32f, .92f, .17f), .22f, Cut(Point, new[] { 2 }, V(-.6f, .70f, -.2f), V(-.155f, 1.2f, .5f), V(-.19f, .765f, .17f), V(-.86f, .5f, 0))).Crack("#ff8a2c")),
            B("frost", "Frost Empress Ysmera", "bossfrost", "Ice of Ysmera", "It does not melt. It has been asked to.", 15, 2, 5, 30, Lord,
                P("Ice crown", 0, "trick", "smash sweep+back", "glass", "#eafcff", 2, V(0, .92f, .28f), .22f, Cut(Round, new[] { 2 }, V(-.5f, .62f, -.3f), V(.5f, 1.2f, .385f), V(0, .74f, .30f), V(0, 1, 0), .195f)).Crack("#2c6f9c"),
                P("Right wing", 1, "quake", "stomp sweep+back", "glass", "#eafcff", 13, V(.4f, .6f, -.1f), .3f, Cut(Point, new[] { 13, 14 }, V(.16f, -.4f, -1), V(1, 1.4f, .5f), V(.19f, .53f, .13f), V(.8f, .3f, -.5f), 0, .035f)).Crack("#2c6f9c"),
                P("Left wing", -1, "charge", "poke+upper pnd1+pnd2", "glass", "#eafcff", 15, V(-.4f, .6f, -.1f), .3f, Cut(Point, new[] { 15, 16 }, V(-1, -.4f, -1), V(-.16f, 1.4f, .5f), V(-.19f, .53f, .13f), V(-.8f, .3f, -.5f), 0, .035f)).Crack("#2c6f9c")),
            B("brood", "Queen Silkfang", "bossbrood", "Horn of Queen Silkfang", "Rose red and light as a comb. Spiders walk around it.", 14, 2, 2, 30, Lord,
                P("Right horn", 1, "charge", "poke+upper sweep+back", "bone", "#ffc4ea", 2, V(.24f, .84f, 0), .22f, Cut(Point, new[] { 2 }, V(.105f, .655f, -.5f), V(.6f, 1.3f, .4f), V(.115f, .70f, .07f), V(.86f, .5f, 0), 0, .045f), Cut(Gone, new[] { 2 }, V(.060f, .79f, -.5f), V(.6f, 1.3f, .4f), V(.115f, .70f, .07f), V(.86f, .5f, 0)), Cut(Gone, new[] { 2 }, V(.034f, .865f, -.5f), V(.6f, 1.3f, .4f), V(.115f, .70f, .07f), V(.86f, .5f, 0)), Cut(Gone, new[] { 2 }, V(.165f, .55f, -.5f), V(.6f, 1.3f, .4f), V(.115f, .70f, .07f), V(.86f, .5f, 0))),
                P("Left horn", -1, "trick", "quake smash", "bone", "#ffc4ea", 2, V(-.24f, .84f, 0), .22f, Cut(Point, new[] { 2 }, V(-.6f, .655f, -.5f), V(-.105f, 1.3f, .4f), V(-.115f, .70f, .07f), V(-.86f, .5f, 0), 0, .045f), Cut(Gone, new[] { 2 }, V(-.6f, .79f, -.5f), V(-.060f, 1.3f, .4f), V(-.115f, .70f, .07f), V(-.86f, .5f, 0)), Cut(Gone, new[] { 2 }, V(-.6f, .865f, -.5f), V(-.034f, 1.3f, .4f), V(-.115f, .70f, .07f), V(-.86f, .5f, 0)), Cut(Gone, new[] { 2 }, V(-.6f, .55f, -.5f), V(-.165f, 1.3f, .4f), V(-.115f, .70f, .07f), V(-.86f, .5f, 0)))),
            B("gear", "The Grand Regulator", "bossgear", "Wheel tooth of the Regulator", "One of eighteen. The others are still on time.", 26, 3, 1, 31, Lord,
                P("Great wheel", 2, "trick", "quake charge", "steel", "#fff0bd", 13, V(0, .25f, -.41f), .5f, Cut(Round, new[] { 13 }, null, null, V(0, .25f, -.41f), V(0, 0, -1), .15f), Cut(Gone, new[] { 14, 15 }, null, null, V(0, .25f, -.36f), V(0, 0, -1))),
                P("Left arm", -1, "pnd1 pnd2 pnd3", "stomp poke+upper", "steel", "#fff0bd", 6, V(-.62f, -.1f, .05f), .22f, Cut(Point, new[] { 6, 101 }, V(-1, -.7f, -.5f), V(-.3f, .5f, .6f), V(-.47f, .1f, .03f), V(-.5f, -.86f, .1f), 0, .075f))),
            B("hollow", "Nyx, the Hollow Choir", "bosshollow", "Mask of the Hollow Choir", "It sings very softly when nobody is listening. Do not check.", 15, 3, 5, 31, Lord,
                P("Ring of masks", 2, "trick", "charge quake", "steel", "#b98cff", 13, V(0, .75f, 0), .6f, Cut(Gone, new[] { 13 }, null, null, V(0, .35f, .12f), V(0, 1, 0))).Crack("#e0b4ff"),
                P("Black crown", 0, "smash", "poke+upper pnd1+pnd2", "steel", "#b98cff", 2, V(0, .95f, .33f), .2f, Cut(Gone, new[] { 2 }, V(.085f, .75f, .275f), V(.4f, 1.3f, .338f), V(0, .78f, .3f), V(0, 1, 0)), Cut(Gone, new[] { 2 }, V(-.4f, .75f, .275f), V(-.085f, 1.3f, .338f), V(0, .78f, .3f), V(0, 1, 0)), Cut(Gone, new[] { 2 }, V(-.085f, .87f, .2f), V(.085f, 1.3f, .4f), V(0, .78f, .3f), V(0, 1, 0))).Crack("#e0b4ff")),
            B("astral", "Solvaine, Crown of the Spire", "bossastral", "Halo of Solvaine", "A piece of it. Light falls off it even in a dark bag.", 15, 4, 7, 2, Lord,
                P("Halo", 2, "trick", "quake charge", "steel", "#fff6cf", 2, V(0, .78f, -.07f), .25f, Cut(Gone, new[] { 0, 2 }, V(-.4f, .5f, -.4f), V(.4f, 1.2f, .0f), V(0, .7f, .15f), V(0, 1, 0))),
                P("Golden crest", 0, "smash", "poke+upper stomp", "steel", "#fff6cf", 2, V(0, .84f, .34f), .16f, Cut(Point, new[] { 2 }, V(-.06f, .76f, .27f), V(.06f, 1.2f, .6f), V(0, .765f, .325f), V(0, 1, .1f), 0, .03f))),
            B("brogmar", "Brogmar the Gatebreaker", "bossbrogmar", "Horn of Brogmar", "As thick as a gatepost. He opened the gate with the other one.", 3, 3, 4, 31, Lord,
                P("Right horn", 1, "charge", "smash stomp", "bone", "#efe3c2", 2, V(.12f, .9f, .2f), .2f, Cut(Point, new[] { 2 }, V(.0f, .835f, .165f), V(.19f, 1.2f, .5f), V(.115f, .84f, .2f), V(.15f, 1, 0))),
                P("Left horn", -1, "quake", "sweep+back poke+upper", "bone", "#efe3c2", 2, V(-.12f, .9f, .2f), .2f, Cut(Point, new[] { 2 }, V(-.25f, .835f, .135f), V(-.0f, 1.2f, .5f), V(-.13f, .84f, .2f), V(-.15f, 1, 0)))),
            B("moss", "Grandfather Moss", "bossmoss", "Antler of Grandfather Moss", "A small garden grows on it. He will have a new one by spring.", 14, 3, 1, 30, new[] { "gore", "slam", "charge", "sweep", "hoof", "heave", "leap", "storm" },
                P("Right antler", 1, "sweep storm", "hoof charge", "wood", "#e6d3ab", 4, V(.45f, 1.55f, .8f), .35f, Cut(Point, new[] { 4 }, V(.10f, 1.19f, .1f), V(1, 2.3f, 1.6f), V(.145f, 1.245f, .70f), V(.8f, .6f, 0))),
                P("Left antler", -1, "gore heave", "slam leap", "wood", "#e6d3ab", 4, V(-.45f, 1.55f, .8f), .35f, Cut(Point, new[] { 4 }, V(-1, 1.19f, .1f), V(-.10f, 2.3f, 1.6f), V(-.145f, 1.245f, .70f), V(-.8f, .6f, 0)))),
            B("K_KNU", "Knurl", "bossknurl", "Arm of Knurl", "Old oak with five fingers. It waved once, or perhaps that was the cart.", 24, 2, 3, 30, new[] { "swipe", "slam", "charge" },
                P("Left arm", -1, "swipe", "slam", "wood", "#d9b27c", 2, V(-.35f, -.5f, .2f), .5f, Cut(Point, new[] { 2 }, null, null, V(-.42f, -.252f, .205f), V(-.25f, -.95f, .15f), 0, .11f))),
            B("K_TOL", "Old Toll", "bosstoll", "Claw of Old Toll", "It still closes when a bell rings.", 11, 3, 7, 1, new[] { "bite", "swipe", "slam", "charge" },
                P("Right claw", 1, "swipe", "charge", "stone", "#ffd9c2", 1, V(.2f, .07f, .5f), .35f, Cut(Point, new[] { 1 }, null, null, V(.223f, .045f, .183f), V(.3f, .05f, 1), 0, .08f)),
                P("Left claw", -1, "bite", "slam", "stone", "#ffd9c2", 5, V(-.2f, .07f, .5f), .35f, Cut(Point, new[] { 5 }, null, null, V(-.227f, .045f, .182f), V(-.3f, .05f, 1), 0, .08f))),
            B("K_WAT", "The Last Watch", "bosswatch", "Cock of the Last Watch", "Gilded, and a little bent. It still turns to the wind, even indoors.", 26, 3, 0, 31, new[] { "bite", "swipe", "slam", "pounce" },
                P("Weathercock", 0, "pounce", "slam", "steel", "#fff0bd", 1, V(0, .75f, 0), .35f, Cut(Point, new[] { 1 }, V(-1, .44f, -1), V(1, 2, 1), V(0, .45f, .0f), V(0, 1, 0))),
                P("Halberd blade", -1, "bite", "swipe", "steel", "#e8eef5", 5, V(0, -.05f, 1.7f), .45f, Cut(Point, new[] { 5 }, V(-1, -1, 1.30f), V(1, 1, 3), V(0, -.0f, 1.32f), V(0, 0, 1)))),
        };
        static Dictionary<string, PartBoss> by, items;
        static void Index() { if (by != null) return; var b = new Dictionary<string, PartBoss>(); items = new Dictionary<string, PartBoss>(); foreach (var q in All) { b[q.key] = q; items[q.item] = q; } by = b; }
        public static PartBoss Of(string key) { PartBoss b; Index(); return key != null && by.TryGetValue(key, out b) ? b : null; }
        public static PartBoss OfItem(string item) { PartBoss b; Index(); return item != null && items.TryGetValue(item, out b) ? b : null; }

        // ---- which blows are left ----
        static bool Has(string[] L, string s) { for (int i = 0; i < L.Length; i++) if (L[i] == s) return true; return false; }
        /// does this blow (or a link of this chain) go with a part that is off? Makes no garbage for a single blow
        public static bool Lost(PartBoss b, int mask, string blow)
        {
            if (mask == 0 || b == null || blow == null) return false; for (int i = 0; i < b.parts.Length; i++) if ((mask >> i & 1) != 0) foreach (var l in b.parts[i].lost) { int k = 0; while (k <= blow.Length - l.Length) { int e = k + l.Length; if (string.CompareOrdinal(blow, k, l, 0, l.Length) == 0 && (e == blow.Length || blow[e] == '+')) return true; k = blow.IndexOf('+', k); if (k < 0) break; k++; } } return false;
        }
        /// how much more often this blow comes: 0 never, 1 as ever
        public static float Weight(PartBoss b, int mask, string blow) { if (mask == 0 || b == null) return 1; if (Lost(b, mask, blow)) return 0; float w = 1; for (int i = 0; i < b.parts.Length; i++) if ((mask >> i & 1) != 0 && Has(b.parts[i].more, blow)) w = More; return w; }
        /// the blows it still has when it is whole in life (the later ones only add to them)
        public static int Left(PartBoss b, int mask) { int n = 0; foreach (var s in b.blows) if (!Lost(b, mask, s)) n++; return n; }
        /// may this part go? Never so many that fewer than two blows are left
        public static bool May(PartBoss b, int mask, int part) { return part >= 0 && part < b.parts.Length && (mask >> part & 1) == 0 && Left(b, mask | 1 << part) >= Least; }
        /// 0 whole, 1 to 3 cracked, 4 off
        public static int Step(float done) { if (done >= 1) return 4; int s = 0; while (s < Steps.Length && done >= Steps[s]) s++; return s; }

        /// what the boss can no longer do, in a few words
        public static string Says(PartBoss b, int part)
        {
            var l = b.parts[part].lost[0]; switch (l)
            {
                case "charge": return "No more charges"; case "quake": return "No more leaping slams"; case "smash": return "No more blows from overhead"; case "pnd1": return "No more pounding with both arms"; case "sweep": return "No more wide sweeps"; case "gore": return "No more goring"; case "pounce": return "No more leaps"; case "swipe": return b.key == "K_TOL" ? "No more double snaps" : "No more swipes"; case "bite": return b.key == "K_TOL" ? "No more quick pinches" : "No more thrusts";
                case "trick": switch (b.key) { case "bone": return "The dead no longer come when he calls"; case "root": return "The roots no longer listen to her"; case "tide": return "The waves no longer listen to him"; case "frost": return "The lines of ice no longer listen to her"; case "brood": return "The brood no longer hears her"; case "gear": return "The hands of the clock stand still"; case "hollow": return "No more stepping behind you, no more copies"; case "astral": return "The stars no longer listen"; } break;
            }
            return "";
        }

        // ---- which part is struck ----
        /// by the side on which somebody stands: bearing from where the boss looks, in degrees, to its right +. -1: none
        public static int BySide(PartBoss b, int mask, float bearing)
        {
            bearing %= 360; if (bearing > 180) bearing -= 360; if (bearing < -180) bearing += 360; float a = Math.Abs(bearing); int side = a >= 15 && a <= 165 ? bearing > 0 ? 1 : -1 : 0, mid = -1, back = -1;
            for (int i = 0; i < b.parts.Length; i++) { int s = b.parts[i].side; if (s == side && s != 0) return (mask >> i & 1) == 0 ? i : -1; if (s == 0) mid = i; if (s == 2) back = i; }
            int k = a <= 60 ? mid : a >= 120 ? back : -1; return k >= 0 && (mask >> k & 1) == 0 ? k : -1;
        }
        /// by the eye: eye and look (of length one), the middles of the parts in the world (x y z each) and how wide they are. The one the look goes nearest through, -1: past all of them. A part that is off is air
        public static int ByEye(float ex, float ey, float ez, float lx, float ly, float lz, float[] at, float[] wide, int n, int mask)
        {
            int best = -1; float bs = 1; for (int i = 0; i < n; i++)
            {
                if ((mask >> i & 1) != 0) continue; float x = at[i * 3] - ex, y = at[i * 3 + 1] - ey, z = at[i * 3 + 2] - ez, u = x * lx + y * ly + z * lz; if (u < .2f) continue; x -= lx * u; y -= ly * u; z -= lz * u; float d = (float)Math.Sqrt(x * x + y * y + z * z) / Math.Max(.05f, wide[i]); if (d < bs) { bs = d; best = i; }
            }
            return best;
        }

        // ---- a day, for the piece ----
        public static int Day(long unix) { return (int)(unix / 86400); }
        /// once a day for each boss. A clock that was set forward and back again does not lock it for ever
        public static bool Today(int last, int day) { return day > last || last - day > 2; }
        public static bool Helped(float did, float max) { return max > 0 && did >= Fair * max; }
    }

    /// one fight with one boss as this game knows it. For one thread. Times in milliseconds
    public class PartFight
    {
        public const double Beat = 2000, Quick = 150, Again = 400, Stale = 6500, Young = 6000; public const string His = "pts", Mine = "pth";
        public readonly PartBoss B; public int Den; public int Me { get; private set; } float need; readonly int n; int most; public int Fight { get; private set; } public int Mask { get; private set; }
        readonly Dictionary<int, int[]> by = new Dictionary<int, int[]>(); readonly float[] rest = new float[PartRules.Most]; bool lead = true, dirty, asked, met; int tries; double leadAt = -1e9, sentAt = -1e9, heardAt = -1e9; readonly Random dice;
        /// part, loud: it happened now (else one only learns of it)
        public event Action<int, bool> Broke; public event Action Whole;
        /// max: the boss's whole life. den: its number for all games (-1: this game's own)
        public PartFight(PartBoss b, int den, float max, int me, int seed) { B = b; Den = den; Me = me; n = b.parts.Length; Lives(max); dice = new Random(seed); }
        /// the boss's whole life
        public void Lives(float max) { need = Math.Max(1, max * PartRules.Need); most = (int)Math.Min(1e8f, max * 2 + 10); }
        public bool Lead { get { return lead; } }
        /// this game leads the boss now, or no longer does
        public void Leads(bool on, double now) { if (on == lead && met) return; if (!met && on) { met = true; leadAt = now; return; } met = true; lead = on; if (on) { leadAt = now; dirty = Fight != 0; sentAt = -1e9; } else { heardAt = now; asked = true; tries = 0; sentAt = -1e9; } }
        /// does somebody decide? Not while an older game leads
        public bool Live(double now) { return lead || Fight != 0 && now - heardAt < Stale; }
        int[] Of(int id) { int[] v; if (!by.TryGetValue(id, out v)) { if (by.Count > 80) return null; by[id] = v = new int[PartRules.Most]; } return v; }
        public int Sum(int part) { int s = 0; foreach (var v in by.Values) s += v[part]; return s; }
        /// 0 to 1: how far it is
        public float Done(int part) { return (Mask >> part & 1) != 0 ? 1 : Math.Min(1, Sum(part) / need); }
        public int Step(int part) { return (Mask >> part & 1) != 0 ? 4 : Math.Min(3, PartRules.Step(Done(part))); }
        public bool Off(int part) { return (Mask >> part & 1) != 0; }

        /// the room gave this game another number: what it did goes along
        public void Called(int me) { if (me == Me) return; int[] v; if (by.TryGetValue(Me, out v)) { by.Remove(Me); int[] o; if (by.TryGetValue(me, out o)) for (int i = 0; i < n; i++) o[i] = Math.Max(o[i], v[i]); else by[me] = v; dirty = true; } Me = me; }
        /// this game's hero (or whoever fights for him) landed something on a part
        public void Hit(int part, float harm, double now)
        {
            if (part < 0 || part >= n || Off(part) || !(harm > 0)) return; rest[part] += harm; int k = (int)rest[part]; if (k < 1) return; rest[part] -= k; var v = Of(Me); if (v == null) return; v[part] = Math.Min(most, v[part] + k); dirty = true; if (lead) { if (Fight == 0) Fight = New(); Judge(); }
        }
        int New() { return 1 + dice.Next(0x3fffffff); }
        // only the one who leads says what breaks
        void Judge() { for (int i = 0; i < n; i++) if (!Off(i) && Sum(i) >= need && PartRules.May(B, Mask, i)) Break(i, true); }
        void Break(int i, bool loud) { Mask |= 1 << i; dirty = true; Broke?.Invoke(i, loud); }
        /// for the developer menu: off with it
        public bool Force(int i) { if (!lead || !PartRules.May(B, Mask, i)) return false; if (Fight == 0) Fight = New(); var v = Of(Me); if (v != null) v[i] = Math.Max(v[i], (int)Math.Min(most, need + 1)); Break(i, true); return true; }
        /// the boss stands at home and is whole in life again: a new fight. Only the one who leads says so
        public void Anew() { if (!lead || Fight == 0) return; Clear(); Fight = New(); dirty = true; }
        void Clear() { by.Clear(); Array.Clear(rest, 0, rest.Length); bool had = Mask != 0; Mask = 0; if (had) Whole?.Invoke(); }

        // ---- the words ----
        static void Int(StringBuilder s, int v) { s.Append(v.ToString(CultureInfo.InvariantCulture)); }
        void Put(StringBuilder s, int[] v) { for (int i = 0; i < n; i++) { if (i > 0) s.Append(','); Int(s, v == null ? 0 : v[i]); } }
        /// what has to be said now, null: nothing. In the lead it is for all near, else for the leader alone. Asked once a picture
        public string Word(double now)
        {
            if (Den < 0 || sentAt + Quick > now) return null; if (lead) { if (Fight == 0 || !(dirty || now - sentAt > Beat)) return null; dirty = false; sentAt = now; var s = new StringBuilder(His); Int(s, Den); s.Append('|'); Int(s, Fight); s.Append('|'); Int(s, Mask); foreach (var e in by) { if (s.Length > 1500) break; s.Append('|'); Int(s, e.Key); s.Append(','); Put(s, e.Value); } return s.ToString(); }
            // not in the lead: until the leader has said my sums back to me
            if (now - sentAt < Again * Math.Min(8, 1 + tries) || !(dirty || asked)) return null; /* nobody answers: an older game leads. Asked less and less often */ int[] mine; by.TryGetValue(Me, out mine); if (mine == null && Mask == 0) { dirty = false; return null; } sentAt = now; tries++; var q = new StringBuilder(Mine); Int(q, Den); q.Append('|'); Int(q, Fight); q.Append('|'); Int(q, Mask); q.Append('|'); Put(q, mine); return q.ToString();
        }
        /// is this one of my words, and of which boss
        public static bool Is(string m, out bool his, out int den)
        {
            his = false; den = -1; if (m == null || m.Length < 6 || m.Length > 1800) return false; his = m.StartsWith(His, StringComparison.Ordinal); if (!his && !m.StartsWith(Mine, StringComparison.Ordinal)) return false; int k = m.IndexOf('|'); return k > 3 && k < 10 && int.TryParse(m.Substring(3, k - 3), NumberStyles.None, CultureInfo.InvariantCulture, out den);
        }
        static bool Num(string s, int most, out int v) { return int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out v) && v <= most; }
        // the sums of one player, read with care: from the word at place k on
        bool Read(string[] v, int k, int[] to) { if (v.Length != k + n) return false; for (int i = 0; i < n; i++) if (!Num(v[k + i], int.MaxValue, out to[i])) return false; else to[i] = Math.Min(to[i], most); return true; }
        readonly int[] tmp = new int[PartRules.Most];
        /// another game's word. leader: who leads this boss. life: how much of its life the boss has here, 0 to 1. False: not understood, or not his to say
        public bool Hear(int from, string m, int leader, float life, double now)
        {
            bool his; int den, fight, mask; if (from == Me || !Is(m, out his, out den) || den != Den) return false; var q = m.Split('|'); if (q.Length < 3 || !Num(q[1], int.MaxValue, out fight) || !Num(q[2], (1 << n) - 1, out mask)) return false;
            if (his)
            {
                if (lead || from != leader || fight == 0) return false; heardAt = now; tries = 0;
                // another fight: if the boss is hardly hurt here it is a new one. If it is in the middle of one, the leader only did not know the number (he came late, or the one before him left): what I know stays
                bool quiet = Fight == 0; if (fight != Fight) { if (Fight != 0 && life > .9f) Clear(); Fight = fight; dirty = true; }
                for (int i = 3; i < q.Length; i++) { var v = q[i].Split(','); int id; if (v.Length != n + 1 || !Num(v[0], int.MaxValue, out id) || !Read(v, 1, tmp)) continue; var o = Of(id); if (o == null) continue; bool all = true; for (int k = 0; k < n; k++) { if (o[k] > tmp[k]) all = false; o[k] = Math.Max(o[k], tmp[k]); } if (id == Me && all) { dirty = false; } }
                if ((Mask & ~mask) != 0) dirty = true; else if (!by.ContainsKey(Me)) dirty = false; asked = false; for (int i = 0; i < n; i++) if ((mask >> i & 1) != 0 && !Off(i)) { Mask |= 1 << i; Broke?.Invoke(i, !quiet); } return true;
            }
            if (!lead || q.Length != 4 || !Read(q[3].Split(','), 0, tmp)) return false; bool young = now - leadAt < Young;
            if (fight != 0 && fight != Fight) { if (Fight == 0) { if (!young) { dirty = true; Fight = New(); return true; } Fight = fight; } else if (!young || life > .9f) { dirty = true; return true; } /* of a fight that is over: he hears the new number */ }
            if (Fight == 0) Fight = New(); var w = Of(from); if (w == null) return false; for (int k = 0; k < n; k++) w[k] = Math.Max(w[k], tmp[k]); dirty = true;
            // whoever takes the lead in the middle of a fight may not have heard yet what is off already
            if (young && life < .95f) for (int i = 0; i < n; i++) if ((mask >> i & 1) != 0 && !Off(i) && PartRules.May(B, Mask, i)) Break(i, false); Judge(); return true;
        }
    }

    /// what one player has of it, for good: on which day he had the last piece of each boss, which pieces still wait for room in his bag, and (in ONE place, for a boss who comes back with a broken horn) what was broken last
    [Serializable]
    public class PartBook
    {
        public int v = 1; /// boss by boss: key, the day of the last piece, what was off when it was last beaten or left (1, 2, 4), how often something broke
        public string[] b = new string[0]; public int[] d = new int[0], m = new int[0], t = new int[0]; /// pieces that found no room
        public string[] owed = new string[0];
        public static PartBook Mend(PartBook s)
        {
            if (s == null || s.v > 9) s = new PartBook(); if (s.b == null) s.b = new string[0]; if (s.owed == null) s.owed = new string[0]; Fit(ref s.d, s.b.Length); Fit(ref s.m, s.b.Length); Fit(ref s.t, s.b.Length); s.owed = Array.FindAll(s.owed, k => PartRules.OfItem(k) != null); return s;
        }
        static void Fit(ref int[] a, int n) { if (a == null) a = new int[n]; else if (a.Length != n) Array.Resize(ref a, n); }
        int At(string key) { int i = Array.IndexOf(b, key); if (i >= 0) return i; i = b.Length; Array.Resize(ref b, i + 1); Array.Resize(ref d, i + 1); Array.Resize(ref m, i + 1); Array.Resize(ref t, i + 1); b[i] = key; d[i] = 0; return i; }
        /// which parts this boss lost in the last fight in which it lost any
        public int Last(string key) { int i = Array.IndexOf(b, key); return i < 0 ? 0 : m[i]; }
        public void Broken(string key, int mask) { int i = At(key); m[i] = mask; t[i]++; }
        /// the boss fell. null, or the piece he gets (then it is written down)
        public string Fell(PartBoss B, int mask, float did, float max, int day) { if (mask == 0 || !PartRules.Helped(did, max)) return null; int i = At(B.key); if (!PartRules.Today(d[i], day)) return null; d[i] = day; return B.item; }
        public void Owe(string item) { Array.Resize(ref owed, owed.Length + 1); owed[owed.Length - 1] = item; }
        public string Paid() { if (owed.Length == 0) return null; var k = owed[0]; owed = owed.Length == 1 ? new string[0] : new List<string>(owed).GetRange(1, owed.Length - 1).ToArray(); return k; }
    }
}
