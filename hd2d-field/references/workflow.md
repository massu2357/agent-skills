# Building a field

The numbers of the stages are shared by all references. The order and the values were gained in finished fields, where they first had to be corrected afterwards. Fit camera, scale and base to your work. Goal pictures, settings and maps that are already approved stay.

| Stage | Result | Go on when |
|---|---|---|
| 1 Design | short notes and `plan.json` | `plan_check.py` says OK |
| 2 Goal picture | a picture through the normal camera; the user chooses | it is chosen (choose yourself if told to) |
| 3 Art | what is missing of ground, walls, flowers, trees | colour, brightness and size of the dots agree with the goal |
| 4 Map | outline of where one can walk, and the drawn map | drawn ways lie on the real ones |
| 5 Key section | the one area to show off, built in the order [large, middle, small, joins, take away](density.md#order-of-work) | it passes the [evaluation](evaluation.md) and [`dot_check.py`](dots.md#when-it-is-finished). After spreading out, every mistake costs more |
| 6 Spreading out | the other areas, sights, resting place | stills show different places |
| 7 Walk-through | results of the checks and a report | all [numbers to pass](evaluation.md#numbers-to-pass) are met |

Show the user 2 and 5. Those are the two points where a wrong direction gets expensive. Go through the rest without stopping.

## A new field

1. **Ask and decide**: main scenery, enemies that live there, time and weather, the [four colours](colour.md#colours-of-an-area-before-placing-anything) and the number of areas. Do not ask what the request or the project already says. Offer open points as proposals.
2. **Write the plan** as described in [the template](template.md), and check it before opening Unity. Look at `plan.png` for connections and the size of places.
   ```bash
   uv run --no-project --with numpy --with pillow python scripts/plan_check.py plan.json --out work-folder
   ```
3. **Make it from the template**: `python3 -I scripts/new_field.py --project PROJECT --name Name --plan plan.json`. On macOS, `zsh scripts/compile_field.sh PROJECT PROJECT/Assets/Name` checks the compile without opening Unity.
4. **Bake and walk**: mind [using Unity](#using-unity), then **Fields > Bake Name**. Correct the ways with `field_walk.cs` and `field_width.py` before decorating. Widening a way later means moving the props again.
5. **Goal picture and art**: make a goal picture from the baked view ([style and art](art-direction.md)), then replace the files in `Art/` under the same names and sizes. The goal picture is a guide; the final dots are [drawn by count](dots.md) or by hand. The pictures of the template are plain samples: replace at least flowers, ground and rock.
6. **Sights**: fill from the middle sizes with [density](density.md). In `Places.cs`, give each area one large landmark and something of middle size to see. `theme` and `landmark` are a start; used as they are, all fields look alike.
7. **Drawn map**: hand over `underlay.png` as the picture to paint over. Correct what is off with `map_warp.py`, put it at `Art/MapLand.png` and bake again ([map](areas.md#map)). Without it a plain map in the colours of the plan is drawn.
8. **Light and depth**: blur, shafts of light, fog and brightness by area are in from the start. Put the view beside the goal and correct the colours in `plan.json` ([lighting](lighting.md)).
9. **Check and report** in the order of the [evaluation](evaluation.md). Not finished, and not committed as finished, until [the condition](dots.md#when-it-is-finished) holds everywhere.

## Existing fields

1. Before any change, take stills of fixed places (`field_shots.cs`), widths of ways (`field_width.py`) and drawing time (`field_cost.cs`). Without them nobody can say it got better. These tools need FieldMap; elsewhere note the places and use `unity_shot.sh`.
2. If ways and places are kept in one list, change it there. If not, bring only the area you change into such a list. Rebuild everything only when asked.
3. Compare with the standards below, list what is missing, and fix what was asked for. Report other problems, do not fix them.
4. After changing heights or collision, test walking, fighting and doors that already existed.
5. Take the same pictures under the same conditions and compare. If the look changed, check [the condition](dots.md#when-it-is-finished) too. Report failures in parts you did not touch, with place and number.

## Standards from the start

Each of these was once asked for afterwards. Reasons and methods: [areas](areas.md), [collision](collision.md).

| Subject | Standard |
|---|---|
| Ways | at least 8 m **really walkable**. Start with a half width of 5.2 m or more; edges and props take 1 to 3 m |
| Arenas | for a large enemy, a circle of radius 15 m fits in. Two or three among four areas. Nothing to bump into in the middle |
| Connection | two loops or more. Every area can be reached on foot from the start |
| Resting place | the start. A clearing about 26 m across with one fire, 3 m free around it, tall things behind, low things in front, warm soil |
| Different areas | neighbours differ in two or more of ground, landmark, things, colour of the light |
| Solidity | buildings, statues and tents have faces. No single flat picture (plants are fine) |
| Along walls | keep pushing and you slide on. No sticking, no trembling |
| Map | a small one and a full one. Walkable parts are bright and have a line around them |
| Depth | sharp only in the band of the hero, blurred behind and in front. Shafts of light far away, faint motes near |
| Density | things of 0.5 to 1.5 m (bushes, groups of flowers, sets of rocks) along ways and at corners. One colour in a group, free space between groups |
| Air | the distance takes a pale sky colour. No brown or grey haze over everything |
| Dots | the same fineness on ground and things, as the work decides (kit and template: 32 px/m; [by count](dots.md): two pixels a dot). No fake pixel art, checked with [`dot_check.py`](dots.md#when-it-is-finished) |

## Using Unity

- Others may use the same Editor. See that it is not playing, has no unsaved changes and is free. If work is shared, announce start and end where the others will read it. If unsure, wait.
- Keep the output of `git status --short` from before and compare it afterwards. Anything changed outside your field has to be understood and put right. `AssetDatabase.SaveAssets()` can rewrite materials of other fields: save your own files with `SaveAssetIfDirty`.
- Leave combat code, hero, render settings and kit alone. If they have to change, tell the user first what and why.
- Delete a trial field only after making sure that you made it, and open the original scene again.

## Records

Use the way of keeping records the project has. Otherwise `Docs/Fields/<Name>/` with `DESIGN.md` (design), `PROGRESS.md` (decisions, measurements) and `REPORT.md` (present state, comparison pictures, what is left). A small adjustment needs only the answer to the request.

Report in this order: what changed, what was measured, what is not right yet (place and number), what the user has to decide. Write "not checked" for what was not checked, for instance the speed on a phone. Commit and publish only as far as asked.
