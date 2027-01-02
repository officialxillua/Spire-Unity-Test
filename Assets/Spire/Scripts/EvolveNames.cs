// THE NAMES OF THE EVOLVED ABILITIES, in one place: two for each ability of every weapon's first way. Change a name or a text here and it is changed everywhere.
// One line each: weapon, way, movement of the ability, 1 (A) or 2 (B), name, what is different. The id is the movement and the letter: "S0-A". The movement and the number stay as they are: saves and EvolvePlays.cs know them.
// A line here alone is "Being made" in the game: one can read it, nobody can choose it. It gets its play in EvolvePlays.cs.
// The twenty of the Hex rod have their play already and their names beside it: EvolveWarlock.cs. Summon fiend (xk2) has none yet, and neither have the second and third ways.
namespace SpireTest
{
    public static class EvolveNames
    {
        static void N(string weapon, string way, string move, int n, string name, string text) { Evolved.Name(weapon, way, move, n, name, text); }
        public static void Fill()
        {
            // ================ Longsword (blade), Vanguard ================
            N("blade", "Vanguard", "S0", 1, "Long crescent", "One narrow sweep that leaves the blade and flies on as an arc."); // Crescent, A
            N("blade", "Vanguard", "S0", 2, "Closing crescent", "Both sweeps pull enemies in toward you instead of throwing them away."); // Crescent, B
            N("blade", "Vanguard", "S1", 1, "Lunge and return", "Press again within two seconds and you dash back along the same line, cutting once more."); // Lunge, A
            N("blade", "Vanguard", "S1", 2, "Pinning lunge", "One single thrust that carries the first enemy along and pins them at the end."); // Lunge, B
            N("blade", "Vanguard", "S2", 1, "Hanging star", "You hang in the air for a moment and choose where to come down."); // Starfall, A
            N("blade", "Vanguard", "S2", 2, "Three falling stars", "Three short leaps from enemy to enemy instead of one high one."); // Starfall, B
            N("blade", "Vanguard", "bT3", 1, "Split in four", "The four waves leave in four directions round you."); // Skysplitter, A
            N("blade", "Vanguard", "bT3", 2, "Patient steel", "The wave stays as an upright edge where you aim and cuts whoever walks through it."); // Skysplitter, B
            N("blade", "Vanguard", "bT4", 1, "Thrown tempest", "Press again and the three blades fly off one by one at what you look at."); // Iron tempest, A
            N("blade", "Vanguard", "bT4", 2, "Standing tempest", "The blades circle a spot on the ground, not you."); // Iron tempest, B
            N("blade", "Vanguard", "bT5", 1, "Widening ring", "The answer is a wave that runs out on all sides and pushes."); // Still water, A
            N("blade", "Vanguard", "bT5", 2, "Deep water", "It takes up to three blows, and you answer once at the end, harder for each."); // Still water, B
            N("blade", "Vanguard", "bT6", 1, "One true cut", "You walk past the enemy, and all the cuts open at once a second later."); // Thousand cuts, A
            N("blade", "Vanguard", "bT6", 2, "Scattered cuts", "The cuts are shared among everyone near."); // Thousand cuts, B
            N("blade", "Vanguard", "bT7", 1, "Challenge", "One enemy has to fight you, and both of you hit harder."); // War shout, A
            N("blade", "Vanguard", "bT7", 2, "Marching song", "The strength goes to your friends nearby, and you keep only the speed."); // War shout, B
            N("blade", "Vanguard", "bT8", 1, "Ring of blades", "Blades break out in a ring round you instead of in a line."); // Grounded blade, A
            N("blade", "Vanguard", "bT8", 2, "Blade gate", "The crack stays shut until an enemy steps on it."); // Grounded blade, B
            N("blade", "Vanguard", "bT9", 1, "Standing edge", "The giant sword stays in the ground for some seconds and can be hidden behind."); // Heaven's edge, A
            N("blade", "Vanguard", "bT9", 2, "Sweeping edge", "It lies down and sweeps once over the field."); // Heaven's edge, B
            // ================ Mace and shield (shield), Lightkeeper ================
            N("shield", "Lightkeeper", "sk0", 1, "Ram", "You push everyone ahead of you, and it hurts when they meet a wall or each other."); // Holy charge, A
            N("shield", "Lightkeeper", "sk0", 2, "Rescue", "Charge to a friend instead and take the next blow for both."); // Holy charge, B
            N("shield", "Lightkeeper", "sk1", 1, "Walking light", "The blessed ground goes where you go but is smaller."); // Holy ground, A
            N("shield", "Lightkeeper", "sk1", 2, "Kept light", "It heals nobody at once; it saves up and gives all of it at the end."); // Holy ground, B
            N("shield", "Lightkeeper", "sk2", 1, "Three small lights", "Three shafts that you place one after another."); // Holy smite, A
            N("shield", "Lightkeeper", "sk2", 2, "Searching light", "One shaft that follows an enemy slowly and strikes when it has caught up."); // Holy smite, B
            N("shield", "Lightkeeper", "sT3", 1, "Hovering shield", "The shield stays spinning where it landed until you call it."); // Returning shield, A
            N("shield", "Lightkeeper", "sT3", 2, "Ringing shield", "It leaps from enemy to enemy and does not go through them."); // Returning shield, B
            N("shield", "Lightkeeper", "sT4", 1, "Chain to the lantern", "The chain pulls you to the enemy."); // Lantern chain, A
            N("shield", "Lightkeeper", "sT4", 2, "Shared chain", "Two enemies are tied, and a blow on one is half felt by the other."); // Lantern chain, B
            N("shield", "Lightkeeper", "sT5", 1, "Dawn at your back", "A half circle that goes with you and covers your back."); // Wall of dawn, A
            N("shield", "Lightkeeper", "sT5", 2, "Falling wall", "The wall tips forward when you strike it and lands on whoever is there."); // Wall of dawn, B
            N("shield", "Lightkeeper", "sT6", 1, "Carried banner", "It is on your back, weaker, but goes with the group."); // Banner of courage, A
            N("shield", "Lightkeeper", "sT6", 2, "Banner of defiance", "It draws enemies to itself, and falls when they have struck it enough."); // Banner of courage, B
            N("shield", "Lightkeeper", "sT7", 1, "Scales", "One blow that hits harder the more enemies stand round you."); // Judgement, A
            N("shield", "Lightkeeper", "sT7", 2, "Sentence", "The first blow marks an enemy, the second falls by itself when they strike a friend."); // Judgement, B
            N("shield", "Lightkeeper", "sT8", 1, "Oath for a friend", "What you give goes to one friend, who heals as you fight."); // Martyr's oath, A
            N("shield", "Lightkeeper", "sT8", 2, "Oath of patience", "You hit softer for six seconds, and every blow you take heals your friends."); // Martyr's oath, B
            N("shield", "Lightkeeper", "sT9", 1, "Climbing sun", "The light comes up from below in growing rings, from you outward."); // Sunfall, A
            N("shield", "Lightkeeper", "sT9", 2, "One noon", "All the light falls on one spot where you aim, after a long breath."); // Sunfall, B
            // ================ Bow (archer), Marksman ================
            N("archer", "Marksman", "ak0", 1, "Following rain", "A small cloud of arrows that goes where you look."); // Arrow rain, A
            N("archer", "Marksman", "ak0", 2, "Held rain", "The arrows hang in the air, and fall when you press again."); // Arrow rain, B
            N("archer", "Marksman", "ak1", 1, "Nailing shot", "It carries the first enemy along and pins them to the wall."); // Piercing shot, A
            N("archer", "Marksman", "ak1", 2, "Curving shot", "The arrow turns once toward where you look."); // Piercing shot, B
            N("archer", "Marksman", "ak2", 1, "Side step", "You leap sideways and shoot a tight bundle at one enemy."); // Backstep volley, A
            N("archer", "Marksman", "ak2", 2, "Parting gift", "You leap back and leave a bundle of arrows that bursts where you stood."); // Backstep volley, B
            N("archer", "Marksman", "aT3", 1, "Trip line", "A thread between two points; whoever crosses it falls."); // Snare trap, A
            N("archer", "Marksman", "aT3", 2, "Thrown snare", "You shoot the trap to where you aim, but it holds more briefly."); // Snare trap, B
            N("archer", "Marksman", "aT4", 1, "Circling hawk", "The hawk stays above you and dives at whoever strikes you."); // Hawk strike, A
            N("archer", "Marksman", "aT4", 2, "Stolen wind", "The hawk snatches one enemy up and drops them where you aim."); // Hawk strike, B
            N("archer", "Marksman", "aT5", 1, "Arrow tree", "It does not burst by itself; press again in flight and it splits there."); // Splitting arrow, A
            N("archer", "Marksman", "aT5", 2, "Homing six", "The six come back to one enemy from all sides."); // Splitting arrow, B
            N("archer", "Marksman", "aT6", 1, "Wind at your arrows", "The wind goes into your arrows, which fly faster and push."); // Wind walk, A
            N("archer", "Marksman", "aT6", 2, "Wind trail", "You leave a path of wind on which friends run faster."); // Wind walk, B
            N("archer", "Marksman", "aT7", 1, "Patient volley", "You choose up to five enemies with your look, then all arrows leave at once."); // Pinning volley, A
            N("archer", "Marksman", "aT7", 2, "Running volley", "You shoot while running, one arrow with every step."); // Pinning volley, B
            N("archer", "Marksman", "aT8", 1, "Thorn path", "The thorns grow in a line from you to where you aim."); // Thorn field, A
            N("archer", "Marksman", "aT8", 2, "Sleeping thorns", "A few hidden seeds, each of which grows only when stepped on."); // Thorn field, B
            N("archer", "Marksman", "aT9", 1, "Comet tail", "The comet comes in flat and draws a burning line over the field."); // Comet arrow, A
            N("archer", "Marksman", "aT9", 2, "Falling sparks", "Many small ones on enemies near the spot, no great one."); // Comet arrow, B
            // ================ Staff (wizard), Elementalist ================
            N("wizard", "Elementalist", "wk0", 1, "Frost step", "The ice bursts out where you aim, and you stay where you are."); // Frost nova, A
            N("wizard", "Elementalist", "wk0", 2, "Slow frost", "A wall of cold walks outward slowly, and freezes late but longer."); // Frost nova, B
            N("wizard", "Elementalist", "wk1", 1, "Loose end", "It stays on one enemy and strikes them five times."); // Chain lightning, A
            N("wizard", "Elementalist", "wk1", 2, "Lightning rod", "You put up a rod, and the lightning goes from it to whoever is near, every second."); // Chain lightning, B
            N("wizard", "Elementalist", "wk2", 1, "Steered meteor", "It falls slowly, and you move the spot while it falls."); // Meteor, A
            N("wizard", "Elementalist", "wk2", 2, "Buried meteor", "It lies glowing in the ground and bursts when you press again."); // Meteor, B
            N("wizard", "Elementalist", "wT3", 1, "Flame walls", "Two lines of fire on your left and right make a lane."); // Flame wave, A
            N("wizard", "Elementalist", "wT3", 2, "Breath in, breath out", "The longer you hold, the further and narrower the wave."); // Flame wave, B
            N("wizard", "Elementalist", "wT4", 1, "Ring of lances", "They hang round you and each one stops one blow or flies."); // Ice lances, A
            N("wizard", "Elementalist", "wT4", 2, "Ice bridge", "One great lance that leaves a strip of ice on which enemies slide."); // Ice lances, B
            N("wizard", "Elementalist", "wT5", 1, "Own cloud", "The cloud goes above your head and strikes who comes near."); // Storm cloud, A
            N("wizard", "Elementalist", "wT5", 2, "Gathering storm", "It does nothing for four seconds, then strikes everyone under it once, hard."); // Storm cloud, B
            N("wizard", "Elementalist", "wT6", 1, "Star shield", "The stars stay with you and meet blows."); // Orbiting stars, A
            N("wizard", "Elementalist", "wT6", 2, "Star sign", "You place the four, and lines of light burn between them."); // Orbiting stars, B
            N("wizard", "Elementalist", "wT7", 1, "Turned well", "It pushes outward and keeps a place free."); // Gravity well, A
            N("wizard", "Elementalist", "wT7", 2, "Thrown well", "Enemies caught in it are carried to where you look and dropped."); // Gravity well, B
            N("wizard", "Elementalist", "wT8", 1, "Living mirror", "The image copies your next two spells, weaker."); // Mirror of frost, A
            N("wizard", "Elementalist", "wT8", 2, "Trading mirror", "Press again and you change places with it."); // Mirror of frost, B
            N("wizard", "Elementalist", "wT9", 1, "Path of fire", "The meteors fall one behind another away from you."); // Cataclysm, A
            N("wizard", "Elementalist", "wT9", 2, "The ninth", "Small stones first, and with each one you hold out a larger last one."); // Cataclysm, B
            N("wizard", "Elementalist", "w3", 1, "Rolling sun", "It rolls slowly over the ground and grows."); // Great fireball, A
            N("wizard", "Elementalist", "w3", 2, "Tossed ball", "It bounces three times and bursts a little each time."); // Great fireball, B
            // ================ Scythe (necro), Reaper ================
            N("necro", "Reaper", "gk0", 1, "One old guard", "A single large hooded guard who stays by you and takes blows."); // Raise dead, A
            N("necro", "Reaper", "gk0", 2, "Restless crowd", "Many small souls that rush off at once and are gone."); // Raise dead, B
            N("necro", "Reaper", "gk1", 1, "Drag below", "One enemy sinks to the waist and cannot leave, but still strikes."); // Grave grasp, A
            N("necro", "Reaper", "gk1", 2, "Passing hands", "The hands go along the ground and hand enemies on toward you."); // Grave grasp, B
            N("necro", "Reaper", "gk2", 1, "Reap and sow", "What you win does not heal you, it hangs as little lights for your friends."); // Soul harvest, A
            N("necro", "Reaper", "gk2", 2, "Late harvest", "One slow turn; the lower their health, the more it takes."); // Soul harvest, B
            N("necro", "Reaper", "gT3", 1, "Spear of dusk", "It stays standing in the last enemy and darkens those around."); // Bone spear, A
            N("necro", "Reaper", "gT3", 2, "Called spear", "It comes from behind the enemy toward you."); // Bone spear, B
            N("necro", "Reaper", "gT4", 1, "Hand lantern", "You carry it; only enemies in front of you wither."); // Corpse lantern, A
            N("necro", "Reaper", "gT4", 2, "Luring lantern", "Enemies go to it, and it bursts at the end."); // Corpse lantern, B
            N("necro", "Reaper", "gT5", 1, "Borrowed shroud", "A cloak of souls; each blow costs one soul, and it flies at the striker."); // Bone armour, A
            N("necro", "Reaper", "gT5", 2, "Empty cloak", "The first blow meets only the cloak, and you stand behind them."); // Bone armour, B
            N("necro", "Reaper", "gT6", 1, "Long orbit", "The scythe flies round you in a wide ring until you catch it."); // Scythe toss, A
            N("necro", "Reaper", "gT6", 2, "Hooked toss", "It sticks in the far enemy and pulls them in on its way back."); // Scythe toss, B
            N("necro", "Reaper", "gT7", 1, "Spreading mark", "When it bursts, everyone hit gets a small mark."); // Death mark, A
            N("necro", "Reaper", "gT7", 2, "Shared mark", "You are marked too; whoever is hurt more when it ends, pays."); // Death mark, B
            N("necro", "Reaper", "gT8", 1, "Open hand", "The hand rises under you and lifts you out of reach."); // Giant's hand, A
            N("necro", "Reaper", "gT8", 2, "Flicking hand", "It sweeps sideways and throws a row of enemies."); // Giant's hand, B
            N("necro", "Reaper", "gT9", 1, "Parade home", "The souls come from afar and run to you, bringing enemies along."); // Night parade, A
            N("necro", "Reaper", "gT9", 2, "Slow procession", "One soul after another for eight seconds, always the way you look."); // Night parade, B
            // ================ Twin blades (dance), Sabre waltz ================
            N("dance", "Sabre waltz", "nk0", 1, "Waltz for two", "You circle one enemy and cut from all sides."); // Blade waltz, A
            N("dance", "Sabre waltz", "nk0", 2, "Open waltz", "You choose each of the three steps with your look."); // Blade waltz, B
            N("dance", "Sabre waltz", "nk1", 1, "Travelling whirl", "You can walk while spinning, and it lasts longer."); // Whirling silk, A
            N("dance", "Sabre waltz", "nk1", 2, "Silk knot", "The silk winds round those you hit and ties them together."); // Whirling silk, B
            N("dance", "Sabre waltz", "nk2", 1, "Crossing crescents", "They leave to the left and right and meet where you aim."); // Twin crescents, A
            N("dance", "Sabre waltz", "nk2", 2, "Waiting crescents", "They stand in the air and fly when you dash through them."); // Twin crescents, B
            N("dance", "Sabre waltz", "nT3", 1, "Ribbon throw", "You pull the enemy over your head and set them down behind you."); // Ribbon catch, A
            N("dance", "Sabre waltz", "nT3", 2, "Ribbon swing", "You fly round the enemy in a half circle and cut all on the way."); // Ribbon catch, B
            N("dance", "Sabre waltz", "nT4", 1, "Closed fan", "All nine in one line, for one far enemy."); // Fan of petals, A
            N("dance", "Sabre waltz", "nT4", 2, "Falling petals", "They stay in the air and sink slowly, cutting whoever walks through."); // Fan of petals, B
            N("dance", "Sabre waltz", "nT5", 1, "Moon's shadow", "You leave an image that takes the blows while you walk on."); // Moonlit guard, A
            N("dance", "Sabre waltz", "nT5", 2, "Full moon", "You save the blows up and give them back as one circle."); // Moonlit guard, B
            N("dance", "Sabre waltz", "nT6", 1, "Scattered trio", "Each image looks for an enemy of its own."); // Mirage trio, A
            N("dance", "Sabre waltz", "nT6", 2, "Hidden fourth", "You are one of them, and enemies go for the wrong one."); // Mirage trio, B
            N("dance", "Sabre waltz", "nT7", 1, "Shared beat", "Friends near you strike faster, you only keep the step."); // Tempo, A
            N("dance", "Sabre waltz", "nT7", 2, "On the beat", "Every third blow on the beat strikes twice; miss it and it starts again."); // Tempo, B
            N("dance", "Sabre waltz", "nT8", 1, "Butterfly chain", "Each leap that hits lets you leap again, up to three times."); // Butterfly leap, A
            N("dance", "Sabre waltz", "nT8", 2, "Butterfly rest", "You stay on the enemy's shoulders for a moment and jump off where you like."); // Butterfly leap, B
            N("dance", "Sabre waltz", "nT9", 1, "Quiet finale", "No whirl; you hold still, and then one cut goes through everyone."); // Grand finale, A
            N("dance", "Sabre waltz", "nT9", 2, "Long applause", "Short cuts go on as long as you keep finding new enemies."); // Grand finale, B
            // ================ Crook (healer), Dawnsinger ================
            N("healer", "Dawnsinger", "hk0", 1, "Mend over time", "A small light stays with the friend and heals whenever they are hurt."); // Mend, A
            N("healer", "Dawnsinger", "hk0", 2, "Shared mend", "You give of your own health, much more at once."); // Mend, B
            N("healer", "Dawnsinger", "hk1", 1, "Seeds of light", "Three small flowers where you aim; each heals the first who steps in."); // Sanctuary, A
            N("healer", "Dawnsinger", "hk1", 2, "Moving sanctuary", "The flower opens under a friend and goes with them."); // Sanctuary, B
            N("healer", "Dawnsinger", "hk2", 1, "One guardian", "All petals go to one friend and stop three whole blows."); // Guardian light, A
            N("healer", "Dawnsinger", "hk2", 2, "Thorned light", "It heals nobody, but whoever strikes your friends is hurt."); // Guardian light, B
            N("healer", "Dawnsinger", "hT3", 1, "Evening ray", "The beam turns slowly through a half circle."); // Ray of morning, A
            N("healer", "Dawnsinger", "hT3", 2, "Broken ray", "It meets the first friend and goes on from there to three enemies."); // Ray of morning, B
            N("healer", "Dawnsinger", "hT4", 1, "Hand bell", "You ring it yourself; every press is one stroke."); // Blessed bell, A
            N("healer", "Dawnsinger", "hT4", 2, "Warning bell", "It is silent until a friend falls low, then rings once for everyone."); // Blessed bell, B
            N("healer", "Dawnsinger", "hT5", 1, "Chain of friends", "It goes from friend to friend and burns enemies between them."); // Chain of light, A
            N("healer", "Dawnsinger", "hT5", 2, "Closed chain", "It comes back to the first enemy and holds them."); // Chain of light, B
            N("healer", "Dawnsinger", "hT6", 1, "Clear water", "A wave goes forward and takes slowness and fire off friends."); // Purify, A
            N("healer", "Dawnsinger", "hT6", 2, "Take it on", "You draw the bad things from friends to yourself and throw them at an enemy."); // Purify, B
            N("healer", "Dawnsinger", "hT7", 1, "Trail of grace", "You leave light footprints that friends can pick up."); // Swift grace, A
            N("healer", "Dawnsinger", "hT7", 2, "Lent wings", "One friend gets all of the speed and comes to you."); // Swift grace, B
            N("healer", "Dawnsinger", "hT8", 1, "Climbing vines", "They start at one enemy and go over to whoever comes near."); // Rooting vines, A
            N("healer", "Dawnsinger", "hT8", 2, "Vine bridge", "A line of vines that stops enemies and that friends can walk through."); // Rooting vines, B
            N("healer", "Dawnsinger", "hT9", 1, "Second dawn", "It is for a friend, not for you."); // Rebirth, A
            N("healer", "Dawnsinger", "hT9", 2, "Early dawn", "You do not fall first; at very low health it opens by itself and throws everyone back."); // Rebirth, B
            N("healer", "Dawnsinger", "h3", 1, "Three bells", "Three small ones in a row, ringing one after another."); // Tolling bell, A
            N("healer", "Dawnsinger", "h3", 2, "Falling bell", "The bell comes down over one enemy and holds them inside."); // Tolling bell, B
            // ================ Fist wraps (brawl), House brawler ================
            N("brawl", "House brawler", "dk0", 1, "Smoke rings", "Single rings of fire that fly slowly and far."); // Fire breath, A
            N("brawl", "House brawler", "dk0", 2, "Spit and spark", "You wet the ground first, and it catches fire on the next breath."); // Fire breath, B
            N("brawl", "House brawler", "dk1", 1, "Jug for a friend", "Thrown to friends, it is a sip that heals."); // Jug bomb, A
            N("brawl", "House brawler", "dk1", 2, "Rolling jug", "It does not break; it bounces about and bursts at the third enemy."); // Jug bomb, B
            N("brawl", "House brawler", "dk2", 1, "Dizzy spell", "You go where it takes you, faster and wider, and can only lean."); // Tipsy cyclone, A
            N("brawl", "House brawler", "dk2", 2, "Dancing partner", "You grab one enemy and use them to hit the others."); // Tipsy cyclone, B
            N("brawl", "House brawler", "dT3", 1, "Barrel walk", "You stand on it and jump off when you like."); // Barrel roll, A
            N("brawl", "House brawler", "dT3", 2, "Barrel stop", "It stays standing as cover and bursts when struck."); // Barrel roll, B
            N("brawl", "House brawler", "dT4", 1, "Zigzag", "You bounce from enemy to enemy."); // Headlong charge, A
            N("brawl", "House brawler", "dT4", 2, "Wrong way", "You stagger back first, then charge; a blow in that moment makes it stronger."); // Headlong charge, B
            N("brawl", "House brawler", "dT5", 1, "Catching laugh", "One enemy laughs, and it goes round to the others."); // Belly laugh, A
            N("brawl", "House brawler", "dT5", 2, "Last laugh", "You laugh when you are hit, and the blow is halved."); // Belly laugh, B
            N("brawl", "House brawler", "dT6", 1, "Feint", "Let go early and it is a quick jab that breaks a guard."); // Haymaker, A
            N("brawl", "House brawler", "dT6", 2, "Spinning wind-up", "You can walk while winding up, and everyone near is pulled along."); // Haymaker, B
            N("brawl", "House brawler", "dT7", 1, "Long trail", "You pour while walking, a line instead of a puddle."); // Spill the drink, A
            N("brawl", "House brawler", "dT7", 2, "Flaming round", "It does nothing until fire touches it."); // Spill the drink, B
            N("brawl", "House brawler", "dT8", 1, "One for each", "The punches are shared among everyone in front."); // Fists of many, A
            N("brawl", "House brawler", "dT8", 2, "Rolling fists", "You go forward with every punch and push the enemy along."); // Fists of many, B
            N("brawl", "House brawler", "dT9", 1, "Round for all", "Friends near you get a part of it, and you get less."); // Last call, A
            N("brawl", "House brawler", "dT9", 2, "Hangover", "Twice as strong for four seconds, then you are slow for a while."); // Last call, B
            // ================ Gauntlets (ironfist), Anvil ================
            N("ironfist", "Anvil", "ik0", 1, "Anvil rhythm", "Fewer blows, but each pressed in time is heavier."); // Hammer Rain, A
            N("ironfist", "Anvil", "ik0", 2, "Long-range rain", "Each blow sends a small fist of fire ahead."); // Hammer Rain, B
            N("ironfist", "Anvil", "ik1", 1, "Heel drop", "The second kick comes from above and nails one enemy down."); // Wheel Kick, A
            N("ironfist", "Anvil", "ik1", 2, "Travelling wheel", "You roll forward through them kicking."); // Wheel Kick, B
            N("ironfist", "Anvil", "ik2", 1, "Quake line", "The shock runs away from you in a strip."); // Quake Slam, A
            N("ironfist", "Anvil", "ik2", 2, "Aftershock", "A weak first slam, and the ground answers twice on its own."); // Quake Slam, B
            N("ironfist", "Anvil", "iT3", 1, "Burning lane", "The way you took stays on fire for a few seconds."); // Flame Dash, A
            N("ironfist", "Anvil", "iT3", 2, "Caught in the tail", "You carry the first enemy along and punch them off at the end."); // Flame Dash, B
            N("ironfist", "Anvil", "iT4", 1, "Bounce", "You spring up from the first enemy and land on a second."); // Comet Fall, A
            N("ironfist", "Anvil", "iT4", 2, "Deep impact", "You stay in the crater for a moment and nothing moves you."); // Comet Fall, B
            N("ironfist", "Anvil", "iT5", 1, "Three small vents", "They open one after another where you look."); // Eruption, A
            N("ironfist", "Anvil", "iT5", 2, "Held pressure", "You seal the ground, and it breaks open when an enemy stands on it."); // Eruption, B
            N("ironfist", "Anvil", "iT6", 1, "Iron throw", "You hold one enemy and throw them where you look."); // Iron Embrace, A
            N("ironfist", "Anvil", "iT6", 2, "Bear the weight", "While you hold them, they take the blows meant for you."); // Iron Embrace, B
            N("ironfist", "Anvil", "iT7", 1, "One glowing fist", "All the fire goes into your next single blow."); // Kindled Iron, A
            N("ironfist", "Anvil", "iT7", 2, "Shared embers", "Each blow leaves embers on the enemy, which burst together at the end."); // Kindled Iron, B
            N("ironfist", "Anvil", "iT8", 1, "Closed furnace", "You take in fire and blows for two seconds, then give it all back."); // Furnace Blast, A
            N("ironfist", "Anvil", "iT8", 2, "Two furnaces", "Fire to the left and right, for when you are surrounded."); // Furnace Blast, B
            N("ironfist", "Anvil", "iT9", 1, "Small suns", "Three quick ones, each in another direction."); // Sunfist, A
            N("ironfist", "Anvil", "iT9", 2, "Setting sun", "The sun leaves your hand, moves on slowly and sinks at the end."); // Sunfist, B
            // ================ Lamp mace (cleric), Lightwarden ================
            N("cleric", "Lightwarden", "cl0_0", 1, "Lamp on a friend", "It hangs on a friend's back and goes along."); // Hang a lamp, A
            N("cleric", "Lightwarden", "cl0_0", 2, "Cold lamp", "It heals nobody, and slows enemies in its light."); // Hang a lamp, B
            N("cleric", "Lightwarden", "cl0_1", 1, "Lamp to lamp light", "The pulse runs from lamp to lamp and grows with each."); // Lamplight, A
            N("cleric", "Lightwarden", "cl0_1", 2, "Gathered light", "All lamps send their light to you, and only you are healed."); // Lamplight, B
            N("cleric", "Lightwarden", "cl0_2", 1, "Slow shutter", "A narrow beam that stays open as long as you hold it."); // Shutter, A
            N("cleric", "Lightwarden", "cl0_2", 2, "Dark shutter", "For a moment all light goes out, and enemies lose sight of you."); // Shutter, B
            N("cleric", "Lightwarden", "cl0_3", 1, "Coloured glass", "One large pane stands in front of you and lets friends' shots through."); // Glass ward, A
            N("cleric", "Lightwarden", "cl0_3", 2, "Lens", "Blows are not halved, they are turned into light for your lamps."); // Glass ward, B
            N("cleric", "Lightwarden", "cl0_4", 1, "Bring them along", "Whoever stands by you comes too."); // Lamp to lamp, A
            N("cleric", "Lightwarden", "cl0_4", 2, "Swap lamps", "You stay, and the lamp comes to you."); // Lamp to lamp, B
            N("cleric", "Lightwarden", "cl0_5", 1, "Tripwires", "Dark until someone touches one, then it holds them."); // Bright wires, A
            N("cleric", "Lightwarden", "cl0_5", 2, "Warm wires", "They heal friends who pass and do nothing to enemies."); // Bright wires, B
            N("cleric", "Lightwarden", "cl0_6", 1, "One by one", "Each press bursts the lamp you look at."); // Put them out, A
            N("cleric", "Lightwarden", "cl0_6", 2, "Falling stars", "The lamps fly to one enemy before they burst."); // Put them out, B
            N("cleric", "Lightwarden", "cl0_7", 1, "Inner watch", "The ring keeps enemies in, not out."); // Night watch, A
            N("cleric", "Lightwarden", "cl0_7", 2, "Watchman", "The lights walk round you and go with you."); // Night watch, B
            N("cleric", "Lightwarden", "cl0_8", 1, "Short wick", "Lamps burn out in three seconds and heal all of it at once."); // Long wick, A
            N("cleric", "Lightwarden", "cl0_8", 2, "Second wick", "Each lamp lights one more beside it."); // Long wick, B
            N("cleric", "Lightwarden", "cl0_9", 1, "Steered beam", "You turn the beam with your look."); // Lighthouse, A
            N("cleric", "Lightwarden", "cl0_9", 2, "Harbour light", "No beam; friends who touch the tower are brought back to it once."); // Lighthouse, B
            // ================ Sickle staff (druid), Bear ================
            N("druid", "Bear", "dr0_0", 1, "Long claws, long roots", "One far blow instead of two wide ones."); // Paw and root, A
            N("druid", "Bear", "dr0_0", 2, "Shedding bark", "It lays no bark on you, it throws what you have at the enemy."); // Paw and root, B
            N("druid", "Bear", "dr0_1", 1, "Turning charge", "You can steer it in a curve."); // Shoulder charge, A
            N("druid", "Bear", "dr0_1", 2, "Friend's shoulder", "You run to a friend and push everyone away from them."); // Shoulder charge, B
            N("druid", "Bear", "dr0_2", 1, "Splinters", "Each layer that breaks flies at the striker."); // Bark skin, A
            N("druid", "Bear", "dr0_2", 2, "Given bark", "All layers go to one friend."); // Bark skin, B
            N("druid", "Bear", "dr0_3", 1, "Calling roar", "Enemies come to you instead of being stunned."); // Stand and roar, A
            N("druid", "Bear", "dr0_3", 2, "Low growl", "A quiet one that goes on for four seconds and slows more and more."); // Stand and roar, B
            N("druid", "Bear", "dr0_4", 1, "Rolling trunk", "A trunk rolls away from you and takes enemies along."); // Fallen trunk, A
            N("druid", "Bear", "dr0_4", 2, "Standing trunk", "It stays as a wall for some seconds."); // Fallen trunk, B
            N("druid", "Bear", "dr0_5", 1, "Honey pot", "You leave it on the ground, and whoever comes first eats."); // Honey, A
            N("druid", "Bear", "dr0_5", 2, "Sticky honey", "You throw it, and enemies are caught in it."); // Honey, B
            N("druid", "Bear", "dr0_6", 1, "Tear the bark", "Each blow costs a layer and hits harder for it."); // Maul, A
            N("druid", "Bear", "dr0_6", 2, "Shake off", "Three blows all round you, not at one enemy."); // Maul, B
            N("druid", "Bear", "dr0_7", 1, "Winter den", "Nobody gets in or out for four seconds, friend or enemy."); // Den, A
            N("druid", "Bear", "dr0_7", 2, "Two dens", "Two small ones, and you can slip from one to the other."); // Den, B
            N("druid", "Bear", "dr0_8", 1, "Rolling thunder", "All three go forward in a line."); // Thunder paws, A
            N("druid", "Bear", "dr0_8", 2, "Far thunder", "The third comes down where you aim."); // Thunder paws, B
            N("druid", "Bear", "dr0_9", 1, "Grandfather beside you", "He fights next to you for a short while, and you stay as you are."); // Grandfather bear, A
            N("druid", "Bear", "dr0_9", 2, "Sleeping grandfather", "You grow slowly with every blow you take."); // Grandfather bear, B
        }
    }
}
