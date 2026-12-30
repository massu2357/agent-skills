# Colour, light, water, wind

A colourful world does not come from more saturation. **Divide it into warm sun and blue shade, and put a few clear colours each in its own place.**

## Why some pictures look colourful

Measured in a harbour town that people found beautiful, against fields that looked dull:

- **Sun is yellow, shade is blue.** Shadows do not sink into brown or black. In the dull fields the shade was ochre too.
- **Opposite colours meet**: orange roofs and piers, teal windows and sea. Warm and cold both appear in connected areas.
- **White walls give rest.** Beside a bright quiet face, a small red flower or a blue window is noticed.
- **Water has more than one colour**: teal in the shallows, deep blue further out, white foam at the shore, glitter only in the sun.
- **Mean chroma is low**: 28, while dull fields had 21 to 43, and the strongest ones looked most like a single colour. More saturation makes it more monotonous.

## Colours of an area, before placing anything

One line for each area in `DESIGN.md`. Neighbours differ in ground or opposite colour.

| Role | Share of the picture | Choose |
|---|---|---|
| Ground | 50 to 60% | ground and cliffs, two colours at most, low chroma |
| Bright rest | 10 to 20% | white wall, sand, pale stone, sunlit lawn |
| Opposite | 20 to 30% | of the other temperature, in **connected areas**: water, roofs, trees, sky, cloth, shade |
| Accent | up to 10% | flowers, cloth, fruit. Three colours at most, one in a place |

- A place named after a colour ("golden wood", "red waste") needs its opposite first: blue shade, a stream or violet flowers for the yellow wood; blue sky, clear pools or pale dry grass for the red waste.
- Brown soil counts as ground. If ways and clearings stay soil, there is no room for the opposite. Use paving, lawn or water.
- If warnings are red and orange, accents in arenas are violet, white or yellow-green.
- No large area in the colours of the hero right behind the hero.

## Light

1. A yellowish sun and a blue-violet sky in the ambient light. Example: sun (1.00, 0.85, 0.64) at 2.0, ambient sky (0.50, 0.57, 0.82).
2. Measure lawn and soil in the shade: bluer than in the sun? If not, look at ambient light first, then at the ground pictures and the white balance. Turning everything blue in the grading chills the sun as well.
3. Shadows of trees, buildings and clouds in large shapes. No fine dapples everywhere.
4. Two or three shafts of light at the back. Do not whiten the air ([lighting](lighting.md)).

## Water

Places without water easily get bleak. See if one of stream, channel, spring, puddles, fountain or well suits the area.

- Teal over visible stones or sand in the shallows, deep blue where it is deep, over 2 to 3 m.
- Foam only where water touches rocks, posts, banks and the foot of a fall. Glitter in the sun.
- [Water](water.md) tells how; values in [base and kit](hd2d-base.md#how-the-parts-are-made). No sea waves on rivers and ponds.

## Wind

- One direction for an area: grass, leaves, cloth, smoke, petals and the lines on water.
- **One thing that moves much, up to two that move a little**, such as waves in the wheat with a flag and petals. Everything swaying strongly causes flicker and discomfort.
- Cloth (washing, flags, the edge of a tent) shows wind in towns and ruins without grass.
- About ten particles in view, fewer during a fight.
- Judge by [wind on a meadow](nature.md#wind-on-a-meadow) and [visual comfort](visual-comfort.md), never by a still.

## Checking

```sh
uv run --no-project --with numpy python scripts/colour_split.py picture.png [picture.png ...]
```

| Picture | warm | cool | shade b* | sun b* | chroma |
|---|---|---|---|---|---|
| **colourful harbour** | 65% | 23% | 2.7 | 24.4 | 28 |
| town on a slope, no water, colourful | 83% | 9% | 13.7 | 28.6 | 30 |
| village, pale | 74% | 35% | 3.1 | 27.7 | 24 |
| golden wood, one colour | 90% | 5% | 19.7 | 56.0 | 43 |
| red waste, one colour | 91% | 1% | 15.6 | 35.5 | 40 |
| marsh | 20% | 75% | -2.1 | 10.4 | 21 |

- Shade b* below sun b* and near 0 means blue shade. Much sky or water lowers sun b*: compare the same framing.
- Up to 5% cool looked like one colour. The town had only 9% and was colourful through white walls and blue windows: look for the bright rest too.
- The village had good shares, but wide lawn and soil with nothing to see. Without [middle shapes](density.md#order-of-work) good shares do not help.
- A guide, never a pass mark. In the end: at a width of 160 px, can you still see three areas of colour or more?
