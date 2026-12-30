# Dense, beautiful, comfortable

A picture with more things in it is not dense, it is noisy. **Add shapes of middle size, gather the fine grain, and leave places with nothing.** The method comes from measuring several fields and a before-and-after of another work in the same way.

What such a comparison shows:

| Part | Weak | Strong | Idea |
|---|---|---|---|
| Flowers | red, white and yellow mixed everywhere | a group of red, a group of white, short lawn between | one group, one colour; leave space |
| Paving | small stones that glitter | larger stones in two or three colours, dark joints, laid in rings on a square | shape through arrangement |
| River and fall | straight bank, fall like a square curtain | winding bank, edge hidden by rock and grass, fall split by rocks | break straight borders with things |
| Trees | round balls of leaves | trunk and branches show, gaps in the leaves, several kinds | tell them apart by outline and gaps |
| Buildings | hard black lines, dark windows | brown lines, bay windows, pots, flags | no black; signs of life |
| Dark parts | crushed to black | shadows with colour | keep colour in the shade |

## Order of work

Small things first will bury the subject. Go from large to small, and take away at the end.

1. **Large** (trees, cliffs, buildings, water, big shadows): two to four in view. Light and dark in areas that can still be told apart when blurred.
2. **Middle** (bushes, groups of flowers, sets of rocks, fallen pillars, 0.5 to 1.5 m high): sets of three to five, one large with two to four small. Along ways, at the foot of trees and cliffs, at corners. **If this is missing, no amount of grass and pebbles helps.**
3. **Small** (grass, petals, pebbles): only gathered around things of middle size, never evenly over everything.
4. **Joins**: dark grass and shade at the foot of things. Let grass, stones and rocks cross the borders between way and lawn, water and bank, wall and floor.
5. **Take away**: half close your eyes and remove grain that is louder than the hero. Between groups leave about as much space as a group takes.

## Rules by thing

Starting points for a camera 18 to 25 degrees down. Sizes are in metres; the number of dots follows from the [fineness](dots.md) of the work. Correct on screen.

- **Flowers**: groups 1.5 to 4 m wide, half to 80% as deep. One kind and colour in a group, three colours in view. In arenas nothing near the colour of warnings (often red-orange).
- **Grass**: two levels, short and bright, tall and dark. At one height, bushes and flowers drown.
- **Bushes**: higher than the grass (0.9 to 1.4 m). Dark foot, bright head, at least three times as bright. Without the dark foot they look like stains in the meadow.
- **Soil**: only in the middle of ways. Soil beyond the way looks unfinished. Let the lawn reach in irregularly.
- **Paving, masonry, tiles**: 0.4 to 0.8 m each. Little difference between stones, dark joints, no grain on their faces.
- **Water**: bends, and a rock or reeds every 2 to 4 m. Split a fall into three or more strands of different width. Few lines on the surface, all along the current.
- **Trees**: show trunk and main branches, three to six clumps of leaves with gaps. No two equal outlines side by side.
- **Colour**: [colours of the area](colour.md) first: two for the ground, up to three accents. Dark green, blue-violet and dark brown instead of black.
- **In front**: blurred leaves or a roof only in the lower corners, never over hero, enemies or ways.

## Arenas

Movement and warnings have to be read here, so density moves to the edge.

- In the middle only the pattern of the floor and large shadows. Bushes and flowers at least 1 m outside the fighting circle.
- Make the pattern from large shapes such as rows of stones, not from dirt and cracks.
- Take a still with a warning on the floor. Warning, enemy and hero should be the first things to see.

## Checking

1. Before and after side by side, same place, same camera, normal size.
2. Shrink to a width of 160 px. Ways, subject and groups have to remain. If it turns grey or one-coloured, large and middle shapes are missing.
3. Measure with [density_bands.py](../scripts/density_bands.py):
   ```sh
   uv run --no-project --with numpy python scripts/density_bands.py before.png after.png
   ```
4. Walk, and look for [flicker](visual-comfort.md) in tips and stones. Bushes and flowers add quads: measure the [cost](performance.md) too.

Examples (five views each, middle 768x512):

| Picture | fine | middle | fine/mid | dark |
|---|---|---|---|---|
| a rich field before rework | 6.0 to 7.0 | 8.4 to 9.1 | 0.69 to 0.77 | 4 to 16 |
| the same after rework | 5.2 to 6.1 | 7.6 to 8.8 | 0.63 to 0.81 | 11 to 22 |
| fields that felt empty | 3.2 to 5.3 | 4.2 to 5.8 | 0.67 to 1.05 | 15 to 43 |

The rework took away grain and opened the black parts. The empty fields had only about 60% of the middle: they lacked shape and light and dark, not detail. Cameras and works differ, so **these are a guide, never a pass mark**. In your own views, middle should rise and fine/mid should not.

## In the template

`template/Editor/Drifts.cs` places groups of flowers, two levels of grass and sets of bushes; `flowers` and `bushes` in `plan.json` set the amount. In a drawing outside Unity, groups and bushes alone did not raise "middle". Rocks, shadows of trees and edges of ways are needed as well.
