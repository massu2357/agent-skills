# Style and art

## Goal picture (stage 2)

Start from approved pictures of the work and the game camera. A side view with much sky misleads: take a mock-up of the terrain at the real angle, distance and format, with something in it for scale, without UI.

A goal picture can come from the user, from any image tool, or from painting over a view of the game. Without one, write the goal in words with the [four colours](colour.md#colours-of-an-area-before-placing-anything), and go on.

1. Build the mock-up with boxes for ground, landmark and subject, at the angle, field of view and distance of the camera (16:9). For an arena, cut boss and hero out of a real screen and put them in place.
2. See what the upper edge shows. A camera 25 degrees down with 28 degrees of view still looks about 11 degrees below the horizon there: no sky, no moon, tall buildings cut off. Show moon and sky as light on the floor and as reflections.
3. When you use an image tool, say what each picture is for: "composition and scale only" for the mock-up, "style only" for approved art. Positions and sizes then stay. Details of characters change; a goal picture is not the model for them.
4. For more richness, have a present view of the game painted over. First list what stays (camera, ways, subject, landmarks), then ask for additions in the [order of density](density.md#order-of-work).
5. State direction of light, time, air, colours and manner of ground, rock and grass, and what is in focus. To choose a direction, compare three or four variants of light and time and note the choice.

### Arenas

- Make one view from the middle of the fight as well as one from the entrance. A field can be rich at the entrance and be nothing but grass in battle. Put sights at the outer edge, close enough to be seen from the middle.
- Put the colours of boss, hero, warnings and effects side by side before choosing the floor: middle brightness and not the hue of the warnings. Keep ornaments that resemble attacks out of the fighting circle.
- List effects that depend on the floor, such as dust and footprints.

## Art and scale (stage 3)

- Measure ground, walls and hero at normal size. The kit has 32 px/m, Point, light from the upper left; [by count](dots.md) it is 36 dots a metre. Large surfaces need enough pixels for their real size; do not stretch. Where people have another resolution, keep their feet and their height in the world.
- An example of a common palette: 56 colours, only near ones moved (dE up to 10); outlines of people in a dark shade of their own colour (L* 10 to 18); 3 or 4 steps of shade on people, 3 on props, 2 or 3 in patterns; weak outlines on ground, walls and thin grass. Every work chooses for itself.
- Order ground, rock and walls "from straight above" or "from the front", square, with edges that meet. Plants and props alone on a transparent background. Draw them at the right number of dots, or shrink with [fit_dots.py](../scripts/fit_dots.py), `--tile` for what repeats. Thin stems vanish: lower `--cut`, or draw only the flower and build the stem apart. **What was shrunk has to pass the [check](dots.md#when-it-is-finished) like all the rest.**
- Where kinds of ground meet, choose one or the other for every dot, from vertex colours and noise. No transparent blending.
- Keep note of where each picture came from and whether you may publish it.

### Dots on solids

A manner for art at 32 px/m, which has not been measured against the [condition](dots.md#when-it-is-finished). New places have to pass it. Do not combine it with the 128 colours in one scene, since it mixes by a pattern of dots.

Even with pixel art on them, solids look like plain 3D when shadow and light are smooth. The shaders of the template do this:

- compute shadow and light at a position rounded to the dot, so that their edges have the steps of the art;
- divide brightness into about nine steps, mixed with a 4x4 pattern over some 40% of a step (more looks like sand);
- give a dot a light or dark rim from the difference to its upper left neighbour;
- on wide ground, use three or four flat colours for variation. Smooth variation looks blurred.

## Comparing on screen

1. [measure_lab.py](../scripts/measure_lab.py) gives L*, range, C*, b*. Upper and lower half only where ground and distance are apart; otherwise compare the same thing. Stone, grass and sand one by one show, for instance, that only the grass glows.
2. Vary ground with wide bands of colour (soil, moss), middle groups and trodden parts, then small stones and cracks. In natural patterns, let borders interlock dot by dot, without colours in between. Shifting paving or planks over each other breaks their shape: keep the shape and vary the colour.
3. If only props stand out with black outlines or strong colour, [adjust copies](../scripts/harmonize_props.py). One set of numbers for the field. See that glass and flowers keep their colour. A difference of C* above 15 is a reason to look, not a rule.

```sh
# At the root of this skill, with numpy (or: uv run --no-project --with numpy python ...). Results go to a work folder.
python3 -I scripts/fit_dots.py "$ART" "$WORK/salt.png" --size 128 --colors 24 --tile
python3 -I scripts/measure_lab.py --patch 380 520 500 700 "$REFERENCE" "$CAPTURE"
python3 -I scripts/harmonize_props.py "$PROP" --out "$WORK" --preset harbor
python3 -I scripts/side_by_side.py "$BEFORE" "$AFTER" "$WORK/compare.png"
```

`--patch` takes y start, y end, x start, x end. [frame_changes.py](visual-comfort.md) takes x, y, width, height.
