# Trees

Rule from Dalton (27 December 2026): every tree in the Unity version uses these models until he says otherwise, and trees that stand near each other must differ in shape, size and colour.

- A new tree: `Trees.Grow(parent, place, height)`. It picks a shape, colour, turn and width that differ from the neighbours. Give shape (0-19), colour (0-8), turn, wide and deep to choose them yourself.
- The city: `Resources/SpireTrees/places.json` says which corners of each city model were an old tree and what grows there now. If a city model is exported again, its corner count changes, a warning appears in the Console and its old trees stay until places.json is counted again.
- Level 3 (the Rootwood): `Trees.Wood` replaces the round trees on the floating islands.
- Credit: see `Resources/SpireTrees/CREDIT.txt`. It is required by the licence.

# Plants

The city's window boxes, pots, bushes, ivy, grass, flowers, palms and lily pads, and the mushrooms of level 3, come from Scripts/Plants.cs and Resources/SpirePlants. Keep using these for small plants until told otherwise, and mix them: different kinds, sizes, turns and flower colours side by side.

One plant anywhere: `Plants.Grow(parent, place, "bush B")`. The names stand at the top of Plants.cs.

# Surfaces

Resources/SpireMaps holds twelve painted surfaces: 0 cloth, 1 skin, 2 hair, 3 metal, 4 leather, 5 stone (small: brick), 6 wood, 7 gold engraving, 8 grass, 9 roof tiles, 10 plaster, 11 paving. Red and green are the relief, blue the tone, alpha the shine. SpirePaint.shader picks one by colour and slope (function Kind). The set from before is in the folder "Before new textures" next to Assets.

# Thick grass

Scripts/Grass.cs draws the thick grass of the town's lawns from Resources/SpirePlants/grass.bytes (23,384 tufts, only on lawns that can be reached). It is drawn in 6 m squares, simpler and thinner with distance, and casts no shadow. For slow machines: `Grass.Amount` (0 to 1) and `Grass.Far` (metres).

# Water

Rule from Dalton (27 December 2026): all water in the game uses clarity 100, foam 80 and wave size 27, and waves may never be larger than 49. The numbers stand once, at the top of Scripts/Water.cs (`Water.Clarity`, `Water.Foam`, `Water.Waves`, `Water.LargestWaves`); every piece of water reads them. They are the numbers of the sliders in the viewer.

- `Fountain.City`: the great fountain of the town, with the sheets, jets, rings and lights of the first (JavaScript) Spire.
- `Water.City`: the pools, cascades and garden fountains of the town and the palace (Resources/SpireWater/pools, pools_cut).
- `Water.Drown`: the sea round level 4, with a sandy bed under it.
- `Water.Sea(parent, place)`: open water with simulated waves anywhere else. With a fourth value for the shore line, breakers roll onto a beach. `SeaWaves.HeightAt` tells how high the water stands, for boats.

Shaders: SpireWater (pools, sheets, jets, drops) and SpireSea (open water; needs the depth and opaque pictures, which the PC settings have on). If a city model is exported again, a warning appears and its old water stays until its corners are counted again.

Credit: see Resources/SpireWater/CREDIT.txt. It is required by the licence.


# Flicker

Scripts/Lift.cs lifts surfaces of the city that lay at exactly the same depth and flickered (doors on walls, signs on boards) apart by 6 mm, at most 18 mm. Resources/SpireGeo/lift.bytes lists the corners. If a city model is exported again, a warning appears and that model stays unlifted until it is measured again. In new models, keep at least 5 mm between two surfaces that face the same way.
