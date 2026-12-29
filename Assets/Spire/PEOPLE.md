# The people

Every hero and every NPC can be made from the same two bodies (a woman's and a man's). How somebody looks is one small piece of text, so new people cost no new models.

- **PersonLook** (`Scripts/People.cs`): all of a look. Female or male, the sliders, eye, brow and mouth style, the colours, the hairstyle. `Save()` makes text of it, `PersonLook.Load(text)` reads it.
- **Figure** (`People.cs`): that person standing in the world. `new Figure(look)`, `Wear(look)` after a change, `Destroy()` at the end. `Find("RightHand")` gives a bone to hang something on.
- **Walk** (`PeopleMove.cs`, `figure.walk`): once a frame call `Drive(direction, speed, dt)` if the figure walks by itself, or `Follow(place, yaw, height, ...)` if something else moves it. Standing, walking, running, sprinting, sideways, backwards, sharp turns, stops, jumps (`Leap`), dodges (`Dodge`). Which recorded clip is used for what stands at the top of `Walk`.
- **FigureHair** (`PeopleHair.cs`): the nine hairstyles and how they swing.
- **PeopleStage** (`PeopleStage.cs`): the figure in the creator, the pages Body, Face, Hair and Look, and the switch "New bodies in play".
- Shaders: `Resources/SpireShaders/SpirePerson.shader`, `SpirePersonHair.shader`.

The limits that keep every character an adult are in `People.Curve`, `People.Tall` and `Knobs.Fit`. They also hold for presets: a number out of range is brought back into it.

## An NPC

1. Shape the person in the creator, enter the city, open Dev mode (the key left of 1, or F1), page Hero, press **Copy look as text**.
2. Paste the text into a new file `Assets/Spire/Resources/SpirePeople/Presets/<name>.json`. There is an `example.json` to look at.
3. Put the component **PersonNpc** on an empty object in the scene and write `<name>` into its field `preset`. The person stands there when the game plays. From code, `GetComponent<PersonNpc>().Goal = somewhere` sends them walking, in a straight line.

In the text, sliders that are not named are at 0. `browColor` and `tipColor` may be empty: then they take the colour of the hair. An empty `hair` is a bald head. `makeup` (women only) goes from 0 to 5: none, Natural, Rose, Soft smoke, Golden hour, Berry; `makeupStrength` from 0 to 150, and 100 if it is not named. Hairstyles: layer, short, bob, long, wavy, pony, side, braid, knot.

## The data

`Resources/SpirePeople/*.bytes` come from the web viewer through its converter `convert.py`. They can be replaced by new ones of the same format. A changed body may bring extra weights for each corner; they arrive in `BodyData.extra`.

## Not there yet

Outfits for the new bodies, and moves for attacks. So the classes keep their old outfitted heroes in play. The switch for testing the new ones is in Dev mode, page Hero: **New bodies in play**.
