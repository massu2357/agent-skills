# Pixel art by count (two pixels a dot, 128 colours)

A way to make the final dots of ground and things without an image generator: a program draws them from whole numbers, the same at every run. Use it when the work has decided on it, or for a new work that wants dots and colours of one kind. An existing work keeps its own scale and colours; do not mix.

## Rules

- **Fineness**: on a screen 1080 high, ground and things have dots of two pixels. People and enemies may have dots of one. With the camera of the kit a metre is 72 pixels at the distance of the hero, so ground and things have **36 dots a metre**. With another camera, measure how many pixels a metre is there, and halve it.
- **One lattice for the whole scene**: across `x*36`, up `(y*.927+z*.375)*36` (cosine and sine of a view 22 degrees down). In depth the ground has 13.5 dots a metre. No separate lattice for a thing. Another angle needs other factors. This keeps patterns equally fine; it does not yet put them on the pixels of the screen ([below](#outlines-and-the-lattice)).
- **Colour**: 16 ramps of 8 steps, 128 colours, nothing else. Light and shadow move a colour along its ramp and never mix. Start with shadow -2 to -3, slanting faces -1, lamps +1 to +2. The palette in `rule.py` is an example; put in your own.
- **Drawing**: whole-number dice only. What an image generator makes can be a goal or an idea, never the final dots, since it differs at every run. Draw twice and compare. Marks of a pattern are larger than one dot.
- **Shrinking**: by majority, not by mean. For the distance, change to a picture halved by majority.
- **Outside the rule**: effects, HUD, UI, depth of field, bloom.

## Shadows

- What never moves has its shadow baked into the ground picture as a mark "some steps darker", and casts none in real time.
- Only people cast shadows in real time. On a baked shadow they do not darken again.
- The sun has the same direction in both.

## Through the grading of the screen

Tone mapping and grading move the 128 colours away from what was meant.

1. Show swatches on screen in Play, find the values that come out as the wanted colours, and write them into a table of inks.
2. **Hide everything drawn on top while measuring.** A health bar over the swatches once spoiled just the bright colours.
3. Measure again after any change to the grading. Colours brighter than its ceiling cannot be reached; take the nearest that keeps the hue.

## Order of work

1. **Fix what the game needs**: walkable area, distances, heights, view. Work on looks does not change them.
2. **Work out shares from the angle of view**: seen from above, ground fills most of the picture. Tall things go to the back and the sides, the front stays free.
3. **Preview outside Unity** with the same shading as in the game, from three sides or more.
4. **Bring it in and check**: colours, then bare stills against [the condition](#when-it-is-finished), then whether attack warnings can be read on the floor, then the cost before and after.

For warnings take three moments: the first flash, the warning, the hit. A white flash can vanish on a pale floor while the rest reads well.

## When it is finished

Numbers and eyes both have to agree that no fake pixel art ([rules](../SKILL.md#rules-for-all-work)) is left. `check.py` for the 128 colours is not enough: colours can be right while the dots are broken.

1. **Take bare stills**: lossless PNG at the real number of pixels. No blur, fog, bloom, grading, effects, HUD, UI or people; (255,0,255) where nothing stands. Do not paint people over afterwards, leave them out. In each area: start, middle, left and right end, water, a building, the distance. One while walking.
2. **Test the tool**: `dot_check.py --self-test` says OK.
3. **Measure** everything with the palette (`--palette`), then kinds of things one by one with `--mask`. A small failure drowns in the whole.
4. **Look at the red parts** with `--out`.
5. **Repair the cause and measure every place again**, not just the repaired one.
6. **Enlarge**: cut out 48x48 pixels. Look for what numbers miss, such as steps too close together to be seen as dots.
7. **Build twice** and compare.

Never loosen a limit, shrink a mask or leave out a place to make it pass. What fails is reported as unfinished, with place and number.

| Measured | Limit | Finds |
|---|---|---|
| grid | .05% | changes of colour off the lattice: thin lines, slanting outlines, blur, odd scale |
| soft | .2% | changes of only 1 to 4: smooth light |
| mixed | 2% | dots between the colours of their neighbours: shrinking by mean, blur |
| alien | 0% | colours outside the palette: transparent layers |
| size | 1% | boxes with dots 2 to 4 times as large: stretched pictures |

- **grid 50% does not mean "half right".** At two pixels a dot, anything drawn without regard to the lattice gives about 50%. Read it as "not on the lattice at all".
- While grid fails, a 0% for mixed and size proves nothing; both assume the lattice.
- Without a palette, transparent layers can stay hidden. Make one, or report "colours not checked".
- size only finds a box of 24x24 dots that is coarse as a whole. For a stretched little thing on fine ground use `--mask`, or enlarge.
- People at one pixel a dot are not measured (`--dot 1` is refused). Check their palette, and look at them enlarged.

### Symptoms and cures

| Symptom | Cause | Cure |
|---|---|---|
| blur | bilinear filter, mip maps, anti-aliasing | Point, no mips, no anti-aliasing. For the distance, a picture halved by majority |
| smooth faces | light and shadow without steps | light as steps along the ramp |
| thin outlines, slanting dots on the ground | drawn at the resolution of the screen | [outlines and the lattice](#outlines-and-the-lattice) |
| dots of several sizes | scaled pictures | draw them again at the fineness of the scene |
| light lines on water | transparent or added light | draw them in steps of the palette |

### Outlines and the lattice

A lattice in world space alone does not pass. Perspective changes the size of a dot from place to place and tilts it, so neither outlines nor the pattern of the ground fall on the pixels.

- **What works for stills**: draw the scenery at 1/dot of the pixels in each direction (half, at two pixels a dot) without anti-aliasing, and enlarge it without blending (Point). In `demo.py` grid falls from about 50% to 0% that way, with no colour outside the palette. In a trial in Unity, where the scenery went to a half-size target and people were drawn over it at full size, 14 bare stills passed.
- **What is not solved**: slow motion. In that trial, the far part of wide views flickered clearly more than before (by half up to nearly three times), because dots beyond the hero become smaller than the lattice. Near the hero it was within about 10%. Merging distant dots and quieting the pattern there helped and was not enough.
- The kit has this pass: `OneDotScenery`. In Unity 6000.7 bare stills of the sample (1080 and 1440 high) and of a field from the template (1080) pass with it, colours not checked. How it looks in slow movement, on a phone and in a build for a player has not been tried.

### The pass of the kit: `OneDotScenery`

A renderer feature. It draws the layer `HD2D Scenery` once for every dot into a small target, enlarges that without blending, and leaves its depth for what comes later. People, effects, blur and UI follow at the full resolution of the screen. **HD2D Kit > 2 Apply settings** makes the layer and installs the feature; the sample and every field made from the template then use it. A field of your own calls `OneDotScenery.Mark(root, effects)` after building, and has `WholeDots` on its camera.

| Setting | Use |
|---|---|
| `layers` | what is drawn in blocks. People never belong here. The same layers must be missing from the opaque and transparent masks of the renderer, and stay in the prepass mask and in the culling mask of the camera |
| `dotPixels` | pixels a dot. 0 works it out from the camera and `dotsPerMetre` (32 for the pictures of the kit) |
| `lightSteps`, `tintSteps` | steps of colour, for shaders with smooth light. With a palette in the shaders set `lightSteps` to 0 |
| `stepBack` | larger if a dot of the ground cuts feet or marks on the floor, smaller if feet show through a kerb |
| `blocks` | off draws the same at full resolution, for comparing |

**Sizes of the screen.** A dot is always a whole number of pixels. `WholeDots` widens or narrows the view by at most 30% so that the pictures fit it:

| Height (view 28, distance 30 m, 32 dots a metre) | Pixels a dot |
|---|---|
| 530 | 1. There is no lattice to see; the steps of colour stay. `dot_check.py` cannot measure this: check colours and look at it enlarged |
| 720 to 1179 | 2 |
| 1290 to 1440 | 3 |
| 2160 | 4 |

Around 640 (and wherever more than 30% would be needed) the view stays as designed. Blocks are still even, but some dots of the pictures are doubled or lost.

- **Transparent scenery** (soft water, foam) is blended inside the small target, so it is on the lattice. Its colours are not from a palette; with `lightSteps` they fall in steps.
- **Haze, dust, beams, flares** are effects and stay outside.
- **The camera** turns and tilts only in jumps. The lattice follows movement, not rotation.
- **Far away** a dot of the screen covers several of the picture. Give surfaces pictures for the distance merged by majority, never merge lines the game needs, and draw joints and stones there as groups.
- **0% is not enough.** Drawing this way makes `grid` 0% whatever the picture looks like. Also move slowly, a third of a pixel a frame, and watch thin lines at the far end; stand behind a kerb and on a slope; look at 48x48 pixels enlarged, near and far.

## Mistakes on floors

- One step of difference between stones at most. Joints one or two steps below the stone.
- Large stains in another ramp look like camouflage. Make dirt from steps of the same ramp.
- Too bright a floor swallows pale characters and white flashes. One step darker solved it.
- Rings that show distance: thin and in one colour.
- Finer joints make the picture change more while walking (about twice as much as an almost plain floor). See it in motion.

## Tools

In [scripts/dots/](../scripts/dots/). They need numpy, scipy and pillow; the preview (`view.py`) also moderngl and OpenGL 4.1.

| File | Use |
|---|---|
| `demo.py` | the least there is: round floor, pillar, rock, flag, drawn twice and compared, seen from three sides. Start here |
| `rule.py` | the palette, numbers of the lattice, whole-number dice, halving by majority |
| `tiles.py`, `ground.py`, `kit.py` | patterns of surfaces; the ground picture; solids, cards and baked shadows |
| `sample_art.py` | draws every picture of the kit and the template: tiles, trees, props, icons. Copy a function and change it for art of your own. `--check` compares with the files |
| `DotCore.hlsl` | the shading. Preview and game use the same file |
| `view.py` | preview through the camera of the game |
| `dot_check.py` | the check above. Only numpy and pillow |
| `check.py` | is every pixel of a bare still one of the 128 colours? Never enough by itself |

```sh
# Run in a work folder. Results go to DOTS_OUT (or out/ where you are).
export DOTS_OUT="$WORK/out"
uv run --no-project --with numpy,scipy,pillow,moderngl python "$SKILL/scripts/dots/demo.py"
uv run --no-project --with numpy,scipy,pillow python "$SKILL/scripts/dots/check.py" "$DOTS_OUT" demo
uv run --no-project --with numpy,pillow python "$SKILL/scripts/dots/dot_check.py" --self-test
uv run --no-project --with numpy,pillow python "$SKILL/scripts/dots/dot_check.py" "$BARE"/*.png --dot 2 --palette "$INK" --out "$WORK/bad"
# One kind at a time: "$MASKS/rocks" holds pictures named like the stills, white where to measure
uv run --no-project --with numpy,pillow python "$SKILL/scripts/dots/dot_check.py" "$BARE"/*.png --palette "$INK" --mask "$MASKS/rocks"
```

`--dot` is 2 on a screen 1080 high and 4 on one of 2160. `--palette` has "R G B" (0 to 255) a line, as seen on screen; a table of linear values from 0 to 1 works too.

For another place, copy the tools and change the copy. The extent of the ground (128 m by 100 m) is written in `ground.py` (`X0 Z0 W H`), in `shade` of `kit.py` and in `DotCore.hlsl` (`AC_CORNER AC_WIDE AC_LONG`); fineness and angle in `rule.py` and `DotCore.hlsl`. Keep them equal. A Unity shader around `DotCore.hlsl` and the import into Unity are not included.
