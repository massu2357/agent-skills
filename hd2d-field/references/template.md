# Template and plan file

`template/` is a working field reduced to what does not depend on its subject. One list of ways in `plan.json` decides where one can walk, heights, ground, cliffs, plants, rocks, water, fog, resting place and map.

## Conditions and state

- Needs an URP project with the [kit](setup.md) (`com.hd2dfield.kit`). In an empty scene the field gets a plain stage: sample hero, camera, sun, volumes, one time of day (`Editor/Stage.cs`). With `--source SceneName`, `new_field.py` takes hero, camera and light from a scene of yours instead. That scene needs `HD2DHero`, `TimeOfDay` and `DioramaCamera`, and is only read.
- **What was tried:** the sample plan, in an empty URP project with Unity 6000.7: compiled, baked in about 10 s without errors, and bare stills of its four places at 1920x1080 pass `dot_check.py --dot 2` (colours not checked). An earlier version was walked through. **What was not:** walking this version from end to end, slow movement, other versions of Unity, a build for a player, a phone. Tell the user when you report.
- **Baked is not finished.** The template lays tiles of 32 px/m in world space, and the kit draws the scenery in even dots ([`OneDotScenery`](dots.md#the-pass-of-the-kit-onedotscenery)) once its settings are applied. The [check for fake pixel art](dots.md#when-it-is-finished) decides, at every place, also in motion.
- Outdoors only. No dungeon, no enemies and no areas for them. `Passages` holds the mechanism for doors but is not used in the sample. For interiors see [building a dungeon](areas.md#building-a-dungeon).
- Trees are bare. For trees with leaves use the ways of [nature](nature.md).

## plan.json

Metres; x is east, z is north. Colours are `[red, green, blue]` from 0 to 1. Example: `template/plan.json`.

| Key | Meaning |
|---|---|
| `title` | name on the map |
| `bounds` | `[west, south, east, north]`, about 25 m beyond the outermost way |
| `start`, `hearth` | where the hero starts; the fire. With a hearth there is a resting place, without it none |
| `kinds` | kinds of ground. `ground`: `path` (soil), `grass`, `rock` (with cliffs around), `camp` (resting place). `water`: `around` (marsh with board walks) or `over` (a shallowly flooded floor). `ember`: glow in cracks |
| amounts in `kinds` | `grass flowers bushes reeds trees boulders litter`, 0 to 1. `flowers` and `bushes`: the share of possible spots that get a group (no bushes on rock). `stained`: the share of **groups** in the accent colour; one group, one colour. `grassColour flowerColour stainColour` |
| `ways` | ways and places. `from`, `to`: ends; `half`: half width at both ends; `height`: height at both ends. A place is a short way with a large half width |
| `pools` | `at`, `rx`, `rz` |
| `areas` | names on the map and air. `at radius label` (where the name goes), `arena` (for a large enemy), `theme`, `landmark`, colours `fog sun ambient shaft mote`, `fogStart fogEnd sunlight motes` |
| `light` | sun, ambient light, fog and ground colours for the whole |

- `theme`: `ruin battle forest crystal graves`. `landmark`: `colossus rosewall gate crystals skull`.
- A landmark stands at the back (north) of a place. If the whole north side is an exit, there is no room and the bake reports an error. Put exits east, west and south.
- The way under the resting place runs 7 m west and 7 m east of the fire with half width 13; `Camp.cs` relies on it. A warm spring rises on the east side, so move the eastern exit about 3 m south.
- Ways that meet share position and height. Away from water use 0.28 or higher; lower ground turns into a pale shore.

## Where to change what

| To change | File |
|---|---|
| ways, sizes, amount of plants, colours, fog | `plan.json` |
| landmarks, things, sights | `Editor/Places.cs`. Parts are in `Things.cs` (pillars, statues, swords, barrels) and `Rest.cs` (tents, kitchen) |
| layout of the resting place | `Editor/Camp.cs` |
| relief, depth of water | `Height` and `Wet` in `Editor/Ways.cs` |
| how grass, flowers, rocks and trees stand | `Editor/Dress.cs`; size and distance of groups, light and dark of bushes in `Editor/Drifts.cs` |
| hero, camera and light without `--source` | `Editor/Stage.cs` |
| pictures | `Art/*.png`, same name and size. Where the plants sit in their picture: `Lily` in `Parts.cs`. [`sample_art.py`](../scripts/dots/sample_art.py) draws the samples and is a start for your own |

Do not write coordinates of things directly. Use `Rim` (edge of a place), `Far` (landmark at the back), `Aside` (pushes a thing off the ways) and `Inside` (small things without collision, inside a place). Then nothing ends up on a way that is changed later.

`Baked/` is made again at every bake; do not edit it. When you repair the template itself, bake the sample plan to test it.
