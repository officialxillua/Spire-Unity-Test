// What the tracker says under the step one is at: what to do now, and why it does not count yet. One rule for each kind of step (e in the file), never a text for one quest, so that new quests get it for free. By Sadie.
// Nothing of Unity in here: QuestHints.cs looks round in the game and fills in HintS, this turns it into a line or two. The test runs through every step of every quest with it.
// Rules for the words: short, no clever words, and never a guess. What is not known is left out. What a secret asks for is not given away (the bell, the stones, the order of things, the right answer).
using System;
using System.Collections.Generic;

namespace SpireTest
{
    /// how things stand for one step just now
    public class HintS
    {
        public GoalD g; public int have; public string how = ""; /* how a step of a class quest is played (PlayD.how) */ public float every; /* and how long something lasts there */ public bool held; /* one carries the stone */
        public float far = -1; /* metres to the star, -1: the step has no place */ public bool spire, cave, indoors, lute, peace, riding, walks; public string room = ""; /* the house one is in */ public bool there; /* it is the cave that is meant */ public bool door; /* the prompt is that of the way into it */ public bool inside; /* whoever is meant lives only behind such a door */ public string here = ""; /* the prompt with the key, "" when there is none */
        public string use = "E", parry = "F", dodge = "Space", horse = "J", emote = "K", eat = "T", weapon = "H", bag = "I", walk = ".";
        public string shop = "", keeper = ""; /* the counter that is meant */ public string[] shops = new string[0]; /* and all others that count too */
        public bool night, bed; public string wait = ""; public string lacks = "", source = ""; public int marks; /* so many are missing */ public bool own, full;
        public int level, floor, wave, best = 1; public bool right, close, fights; public string wrong = ""; /* an enemy close by that does not count */ public bool wounded, noHurt, saddle, beside = true;
        public bool mount, well, food, pet, petOut, petFood, bait = true, angling, aboard; public string fish = "", water = "", when = "";
        public int mine, best_; /* the level one has, and the one a chapter is meant for */ public int time; public float clock = -1; public bool gate;
    }

    public static class QuestHintsCore
    {
        static bool At(string here, string begins) { return here != null && here.StartsWith(begins, StringComparison.Ordinal); }
        static string The(string s) { return s != null && s.StartsWith("The ", StringComparison.Ordinal) ? "the " + s.Substring(4) : s ?? ""; }
        /// metres as one says them: nobody needs 118
        public static string Metres(float m) { int n = (int)(m + .5f); n = n >= 100 ? (n + 5) / 10 * 10 : n >= 20 ? (n + 2) / 5 * 5 : n; return n + " m"; }
        static string Hour(HintS s) { var c = s.g.c; if (c != "night" && c != "day" || (c == "night") == s.night) return null; return (c == "night" ? "This counts only at night. " : "This counts only by day. ") + s.wait + (s.bed ? (s.wait == "" ? "" : " ") + "The Drowsy Lantern has a bed." : ""); }
        // somewhere else altogether
        static string Away(HintS s) { return s.spire ? "Not in here. Leave with Esc, Back to the city." : s.cave ? "Not in here. Go back outside first." : s.indoors ? "Not in here. Go out through the door first." : null; }
        static string Star(HintS s) { return "Follow the sign on the compass, about " + Metres(s.far) + "."; }
        static string Go(HintS s, string to) { var a = Away(s); if (a != null) return a; return s.far < 0 ? null : string.IsNullOrEmpty(to) ? Star(s) : "Go to " + The(to) + ", about " + Metres(s.far) + ". Follow the sign on the compass."; }
        static string Names(string[] w) { if (w == null || w.Length == 0 || w.Length > 3) return ""; return w.Length == 1 ? w[0] : w.Length == 2 ? w[0] + " or " + w[1] : w[0] + ", " + w[1] + " or " + w[2]; }
        static string Left(HintS s) { int n = s.g.n - s.have; return n + (n == 1 ? " second" : " seconds"); }

        /// the steps of this part that can be done now: the first of them, unless one stands right beside another. near, prompt: for every step
        public static int Pick(GoalD[] G, int[] have, Func<int, bool> due, Func<int, bool> at)
        {
            int first = -1; for (int i = 0; i < G.Length; i++) { if (have[i] >= G[i].n || !due(i)) continue; if (first < 0) first = i; /* what has to be done while a beast is there comes before the beast is beaten */ if (G[first].e == "kill" && !string.IsNullOrEmpty(G[i].near) && Array.IndexOf(G[first].w, G[i].near) >= 0) return i; }
            if (first < 0 || at(first)) return first; for (int i = first + 1; i < G.Length; i++) if (have[i] < G[i].n && due(i) && at(i)) return i; return first;
        }

        /// what to do now, or "" when there is nothing sure to say
        public static string Say(HintS s)
        {
            var g = s.g; if (g == null) return ""; string t; if (s.time > 0 && s.gate && s.clock < 0) return Away(s) ?? "Go out through the great gate. The clock starts there, and nothing counts before.";
            if (s.saddle && !s.riding && !s.spire && !s.cave && !s.indoors) return s.mount ? "This counts only on horseback. Press " + s.horse + " for your horse." : "This counts only on horseback. Longstride Mounts sells horses.";
            switch (g.e)
            {
                case "talk": t = At(s.here, "Speak to ") && Array.IndexOf(g.w, s.here.Substring(9)) >= 0 ? "Press " + s.use + " to speak." : Away(s) ?? (s.far >= 0 && s.far < 6 ? "Step closer, until " + s.use + " shows." : Go(s, g.w.Length > 0 ? g.w[0] : g.at)); if (s.best_ > s.mine && t != null) t += " Best from level " + s.best_ + " on."; break;
                case "level": t = "You are level " + s.mine + ". Until then beat beasts, or do the jobs of Pim of the notices."; break;
                case "visit": t = Hour(s) ?? Away(s) ?? (s.far > (g.r > 0 ? g.r : 9) ? Go(s, g.at) + (s.far < 40 ? " It counts by itself." : "") : "You are there. It counts in a moment."); break;
                case "hold": t = Hour(s) ?? Away(s) ?? (s.far > (g.r > 0 ? g.r : 9) ? Go(s, g.at) : s.riding ? "Get off your horse first (" + s.horse + ")." : s.walks ? "Stand still here, then it counts." : "Stay like this, " + Left(s) + " more. If you leave, nothing is lost."); break;
                case "bring": t = s.lacks != "" ? Lacks(s) : Hour(s) ?? Away(s) ?? (s.far > (g.r > 0 ? g.r : 9) ? "You have all you need. " + Go(s, g.at) : "You are there. It counts in a moment."); break;
                case "siege": t = s.fights ? "Fight! They come down from the crystal." : Away(s) ?? (s.far > 26 ? Go(s, g.at) : "Stay in the square. They are coming."); break;
                case "cleanse": t = At(s.here, "Purify ") || At(s.here, "Go on pur") ? "Press " + s.use + "." : s.fights ? "Stay close to the crystal, and drive them away from it." : Away(s) ?? (s.far > 9 ? Go(s, g.at) : s.riding ? "Get off your horse first (" + s.horse + ")." : "Stay close to the crystal."); break;
                case "shop": t = Counter(s, false); break;
                case "craft": case "craft5": t = Craft(s); break;
                case "gather": t = Gather(s); break;
                case "kill": t = Kill(s); break;
                case "free": t = At(s.here, "Free ") ? "Press " + s.use + "." : At(s.here, "Not while ") ? "Beat everyone around first. Then press " + s.use + "." : Away(s) ?? (s.far < 15 ? s.riding ? "Get off your horse first (" + s.horse + ")." : s.fights ? "Beat everyone around first." : "Go right up, until " + s.use + " shows." : Star(s)); break;
                case "lead": t = Away(s) ?? "Walk ahead to " + The(g.at) + ", about " + Metres(s.far) + ". You are being followed, so do not run off."; break;
                case "fish": t = Fish(s); break;
                case "wave": t = s.spire ? s.peace ? "Nobody fights on a level in peace. Pick one with waves." : s.wave > 3 ? "This one is no wave. Waves are the three fights before it." : "Beat everybody in this wave. It counts when the next one begins." : Spire(s, 0); break;
                case "parry": case "perfect": case "dodge": case "block": t = Blow(s); break;
                case "win": t = s.spire ? "Beat the lord of this level. That counts as a win." : "Win a duel, a free for all, or a level of the Spire."; break;
                case "sell": t = At(s.here, "Talk to ") || At(s.here, "Trade") ? "Press " + s.use + ", then open Sell. The marks you get are counted." : At(s.here, "Enter ") ? "Press " + s.use + " to go in. Sell at the counter." : s.room != "" && !s.lute ? "Go to the counter, until " + s.use + " shows. Then open Sell." : "Sell things from your bag at a counter. " + (Away(s) ?? Star(s)); break;
                case "eat": t = !s.food ? "You have nothing to eat or drink. Taverns sell food." : s.well ? "Food works only when you have lost health. An ember draught or a salve always works." : "Press " + s.eat + " to eat or drink."; break;
                case "emote": t = s.far > 14 ? Go(s, g.at) : Away(s) != null && s.far >= 0 ? Away(s) : s.spire ? Away(s) : s.fights ? "Not in a fight. Shake them off first." : s.riding ? "Get off your horse first (" + s.horse + ")." : "Press " + s.emote + " and choose: " + Names(g.w) + "."; break;
                case "ride": t = s.riding ? "Keep riding. Every metre counts, wherever you go." : !s.mount ? "You need a horse. Longstride Mounts sells them." : s.spire || s.cave || s.indoors ? Away(s) : "Press " + s.horse + " to call your horse. Press it again beside the horse."; break;
                case "sail": t = s.aboard ? "Keep going. Every metre on the water counts." : At(s.here, "Take the ") ? "Press " + s.use + " to get in." : s.far > 25 ? Go(s, g.at) : Away(s) ?? "Go right up to a boat, until " + s.use + " shows."; break;
                case "feed": t = !s.pet ? "You need a pet first." : !s.petFood ? "You have no food your pet likes. Look under Tab, Pets." : "Press Tab, open Pets, and choose Feed it."; break;
                case "stroll": t = !s.pet ? "You need a pet first." : !s.petOut ? "Press Tab, open Pets, and choose Take it along." : s.spire || s.cave || s.indoors ? Away(s) : s.riding ? "Walk, do not ride. Your pet has to follow you." : "Walk on. Your pet follows, and its steps are counted."; break;
                case "catch": t = At(s.here, "Lift it") ? "Press " + s.use + " to take it along." : At(s.here, "Put down") ? "Press " + s.use + " to feed it. It needs four bites." : At(s.here, "It would like") ? "You have nothing it eats. " + s.here + "." : Away(s) ?? (s.far > 25 ? Star(s) : "Walk up slowly to a piglet or fawn (" + s.walk + " to walk). Never hit it."); break;
                case "cave": t = s.door ? "Press " + s.use + " to go in." : s.cave ? "Not this one. Go back outside first." : s.spire || s.indoors ? Away(s) : s.riding && s.far < 12 ? "Get off your horse first (" + s.horse + ")." : s.far < 8 ? "Look for the way in, until " + s.use + " shows." : Go(s, g.at); break;
                // in the caves: where one has to go, but not how it is done
                case "read": case "ring": case "tea": case "tune": t = s.door ? "Press " + s.use + " to go in. It is inside." : s.cave ? s.there ? "It is in here. Look round, and press " + s.use + " where it shows." : "Not this one. Go back outside first." : s.spire || s.indoors ? Away(s) : s.far < 8 ? "Go in first. It is inside." : Go(s, g.at); break;
                case "struck": t = s.spire ? s.floor > 4 ? "Let them hit you. Do not dodge." : "This counts only on level 5 or higher." : Spire(s, 5); break;
                case "lv": t = s.peace ? "It is on this level. Look round, and press " + s.use + " where it shows." : "Visit level " + (g.w[0].IndexOf('.') > 0 ? g.w[0].Substring(0, g.w[0].IndexOf('.')) : "") + " of the Spire in peace."; break;
                case "cq": t = Play(s); break;
                default: t = s.far > 9 ? Go(s, g.at) : null; break;
            }
            return t ?? "";
        }
        static string Lacks(HintS s) { return "You still need: " + s.lacks + "." + (s.source != "" ? " " + s.source : ""); }
        static bool Counts(HintS s, string shop) { return shop != "" && (shop == s.shop || Array.IndexOf(s.shops, shop) >= 0); }
        // from the street to the counter: null when one stands at it and the key shows
        static string ToCounter(HintS s)
        {
            if (s.room != "" && !s.lute && Counts(s, s.room)) return At(s.here, "Talk to ") || At(s.here, "Trade") ? null : "You are in the right place. Go to the counter, until " + s.use + " shows.";
            if (At(s.here, "Enter ") && Counts(s, s.here.Substring(6))) return "Press " + s.use + " to go in. The counter is inside."; if (At(s.here, "Trade at ") && Counts(s, s.here.Substring(9)) || At(s.here, "Trade with ") && (Counts(s, s.here.Substring(11)) || s.keeper != "" && s.here.Substring(11) == s.keeper)) return null;
            if (s.lute) return "This tavern does not count. Go to " + (s.shop != "" ? The(s.shop) : "another one") + "."; var a = Away(s); if (a != null) return a; return s.far < 0 ? "Go to " + The(s.shop) + "." : s.far < 7 ? "Look for the door or the keeper, until " + s.use + " shows." : Go(s, s.shop != "" ? s.shop : s.g.at);
        }
        static string Counter(HintS s, bool make) { var t = ToCounter(s); return t ?? "Press " + s.use + (make ? ", then open Make." : " to open the counter. Then it counts."); }
        static string Craft(HintS s)
        {
            bool gear = s.g.e == "craft5" || Array.IndexOf(s.g.w, "gear") >= 0; if (!gear && s.lacks != "") return Lacks(s); if (gear && s.full) return "Your bag is full. Sell something first."; if (s.marks > 0) return "You need " + s.marks + " more mark" + (s.marks == 1 ? "" : "s") + " to have it made."; var t = ToCounter(s);
            if (t == null) return "Press " + s.use + ", then open Make. " + (s.g.e == "craft5" ? "It has to be rank 5 or higher." : gear ? "Bought gear does not count." : s.own ? "What you already have does not count." : "Bought ones do not count."); return gear ? t : s.room == "" && !s.cave && !s.spire && s.far > 7 && !s.lute ? "You have all you need. " + t : t;
        }
        static string Gather(HintS s)
        {
            var h = Hour(s); if (h != null) return h; if (At(s.here, "Pick the ") || At(s.here, "Break off ") || At(s.here, "Gather the ")) { string k = s.here.Contains("moonwort") ? "moonwort" : s.here.Contains("ironstone") ? "iron" : "wood"; if (Array.IndexOf(s.g.w, k) >= 0) return s.full ? "Your bag is full. Sell or use something first." : "Press " + s.use + "."; }
            var a = Away(s); if (a != null) return a; if (s.full) return "Your bag is full. Sell or use something first."; if (s.riding && s.far < 12) return "Get off your horse first (" + s.horse + ")."; return (s.own && s.have == 0 ? "What is in your bag does not count, pick new. " : "") + (s.far < 3 ? "Go right up, until " + s.use + " shows." : Star(s));
        }
        static string Spire(HintS s, int level)
        {
            if (level > s.best) return "Level " + level + " is still locked. Win level " + s.best + " first."; string pick = level > 0 ? "pick level " + level : "pick a level"; if (s.here == "Climb the Spire") return "Press " + s.use + ", then " + pick + (level == 5 && s.g.e == "struck" ? " or higher." : "."); return Away(s) ?? (s.far < 7 ? "Go right up to the gate, until " + s.use + " shows." : "Go to the Spire gate, about " + Metres(s.far) + ". Then " + pick + ".");
        }
        static string Kill(HintS s)
        {
            var g = s.g; var h = Hour(s); if (h != null) return h; if (s.noHurt && s.wounded) return "You are wounded, so nothing counts yet. Get away, and put your weapon away (" + s.weapon + ")."; string no = s.noHurt ? " If you are hit, this step starts again." : "";
            // in the Spire: a lord, or those who come before him
            if (g.at == "Spire gate")
            {
                if (!s.spire) return Spire(s, s.level); if (s.peace) return "Nobody fights on a level in peace. Climb again for a fight."; if (s.level > 0 && s.floor != s.level) return "Wrong level. This one is on level " + s.level + "."; if (s.level == 0) return "Beat anybody who comes. Each one counts." + no;
                return s.wave < 4 ? "First three waves. The lord comes after them." : "This is the one. Now win." + no;
            }
            if (s.right) return (s.how == "far" ? "Nobody may stand right beside you when they fall. Step back first." : s.how == "nododge" ? "Beat them without dodging. A dodge starts this step again." : g.soft > 0 ? "Fight until it gives up. It will not die." : "There: " + (Names(g.w) != "" ? Names(g.w) : "one that counts") + ". Beat it.") + no;
            if (s.wrong != "") return s.wrong + " does not count here. " + (Names(g.w) != "" ? "Look for: " + Names(g.w) + "." : "Follow the gold star."); if (s.cave) return s.there ? "Look further in." : Away(s); var a = Away(s); if (a != null) return a;
            if (s.inside) return s.door ? "Press " + s.use + " to go in. Look inside." : s.far < 12 ? "Look for the way in, until " + s.use + " shows." : Star(s); if (s.far < 20) return "Nobody is here just now. Wait a little, they come back."; return Star(s) + no;
        }
        static string Blow(HintS s)
        {
            var g = s.g; if (!s.beside) return g.near == "worn 5" ? "Put on the gear you made: press " + s.bag + " and click it." : "This counts only close to: " + g.near + (s.far > 16 ? ", about " + Metres(s.far) + " away." : "."); if (s.how == "nododge" && g.e == "parry") return "Press " + s.parry + " just before a blow lands. A dodge starts this step again.";
            string t = g.e == "parry" ? "Press " + s.parry + " just before a blow lands." : g.e == "block" ? "Hold up your shield when a blow comes." : g.e == "perfect" ? "Press " + s.dodge + " at the very last moment, as the blow lands." : "Press " + s.dodge + " when it strikes at you.";
            return s.fights || s.spire && !s.peace ? t : s.far > 25 && Away(s) == null ? t + " " + Star(s) : t + " Any enemy that hits back will do.";
        }
        static string Fish(HintS s)
        {
            if (s.when == "day" && s.night || s.when == "night" && !s.night || Hour(s) != null) return (s.fish != "" ? s.fish + ": " : "") + (s.when == "day" || s.g.c == "day" ? "only by day." : "only at night.") + (s.wait != "" ? " " + s.wait : "") + (s.bed ? " The Drowsy Lantern has a bed." : ""); if (!s.bait) return "You have no bait. Old Wen at Clover pond sells it.";
            if (s.angling) return "Press " + s.use + " when the float goes down. Then hold " + s.use + ", and let go when it pulls."; if (s.here == "Fish here") return "Press " + s.use + " to fish." + (s.fish != "" ? " Only this counts: " + s.fish + "." : ""); var a = Away(s); if (a != null) return a; if (s.riding && s.far < 30) return "Get off your horse first (" + s.horse + ").";
            return s.far > 30 ? Go(s, s.g.at) + (s.fish != "" ? " Only this counts: " + s.fish + "." : "") : "Look for rings on the water. Go there, until " + s.use + " shows.";
        }
        // the steps that only the class quests have (ClassPlay.cs, PetQuests.cs). A puzzle stays one
        static string Play(HintS s)
        {
            var g = s.g; var h = Hour(s); if (h != null) return h; if (s.lacks != "") return Lacks(s); var a = Away(s); if (a != null) return a; bool prompt = s.here != "" && s.close; if (s.far > 40) return Go(s, g.at);
            switch (s.how)
            {
                case "use": return prompt ? "Press " + s.use + "." + (s.every > 0 ? " It lasts " + (int)s.every + " seconds, so do the others soon." : "") : s.riding ? "Get off your horse first (" + s.horse + ")." : s.far < 7 ? "Look for the spot, until " + s.use + " shows." : Star(s);
                case "ask": return prompt ? "Press " + s.use + ". Answer with Y for yes, N for no." : s.far < 7 ? "Look for the spot, until " + s.use + " shows." : Star(s);
                case "still": return s.far > 9 ? Star(s) : s.walks || s.riding ? "Stand still here, then it counts." : "Keep still, " + Left(s) + " more. Do not press " + s.use + ".";
                case "slow": return s.far > 14 ? Star(s) : "Press " + s.emote + " and choose the emote. Wait " + (int)Math.Ceiling(s.every) + " seconds before the next.";
                case "copy": return s.far > 13 ? Star(s) : "Watch closely. Then answer with an emote (" + s.emote + ").";
                case "ring": return "Run until you touch it.";
                case "run": return s.riding ? "Get off your horse first (" + s.horse + ")." : "Run to the glimmer, about " + Metres(s.far) + ". The gold star shows it.";
                case "back": return s.far > 9 ? Star(s) : "Look ahead and keep still. Do not turn round.";
                case "load": return s.held ? "Carry it to the gold star, about " + Metres(s.far) + ". No dodging, and no blow may hit you." : prompt ? "Press " + s.use + " to lift it." : s.riding ? "Get off your horse first (" + s.horse + ")." : Star(s);
                case "blows": return s.far > 5.5f ? Star(s) : "Take turns. Press " + s.use + " when the light is at the edge. Then stand still.";
            }
            return s.far > 9 ? Star(s) : "";
        }

        /// the clock of a part, "" when it has none
        public static string Clock(HintS s)
        {
            if (s.time <= 0) return ""; string t = s.time >= 120 && s.time % 60 == 0 ? s.time / 60 + " minutes" : s.time + " seconds"; if (s.clock < 0) return s.gate ? "You have " + t + " from the gate." : "You have " + t + ". The clock starts with the first thing you do.";
            return "The clock is running. At 0 you start this part again" + (s.gate ? ", from the gate." : ".");
        }
    }
}
