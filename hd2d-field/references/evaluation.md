# When is it done?

For a new field, judge the key section (stage 5) and the whole (stage 7) apart. For a repair or a check, look at what was asked for and at what it may have changed. Write "not checked" for something that exists but could not be measured, and "does not apply" for what the design does not have.

## Numbers to pass

For a new field to walk in, and after changing ways or collision. Rules of the project come first. The check for fake pixel art also follows a change of looks only, and its limits are never loosened.

| Subject | Tool | Passes when |
|---|---|---|
| Design | `plan_check.py` | no BAD; a reason for every WARN |
| Compile | `compile_field.sh` (macOS) or the Console | `compiled: OK`, no errors |
| Width of ways | `field_width.py` | 8 m or more, measured. Report bridges and gates that are narrow on purpose, with place and width |
| Walk to every area | `field_walk.cs` | `OK`, off the floor 0, `next SKIP 0` (round complete) |
| Trembling at walls | `field_push.cs` | inside a wall 0. `shaky`: if way walked and distance gained are close, it went around something; if not, it trembles and needs a fix |
| No fake pixel art | [`dot_check.py`](dots.md#when-it-is-finished) | `OK` at every place. A failure, or a place that cannot be measured, means unfinished |
| Looks | `field_shots.cs` | the list below |
| Density | [`density_bands.py`](density.md#checking) | middle does not fall. If fine/mid rises, take away grain. Not a verdict by itself |
| Time to draw | `field_cost.cs` | every increase can be explained. The work sets the target |
| Errors | Console | no new ones |
| Outside your part | `git status` before and after | no difference |

- Run the `.cs` tools right after Play starts: `unity command script eval --project-path PROJECT --timeout 80 --result-only --code "$(cat tool.cs)"`. Change the settings at the top in a copy. If enemies live there, give the name in `ENEMY`.
- `field_walk` and `field_push` step through frames and leave Unity paused. Restart Play before taking stills or times.
- When a tool says `BAD`, first find out if the tool or the field is wrong. A thing in the middle of a place was once reported as "no way".
- Try a new check of your own on a fault you put in on purpose.

## Looking at each still

At normal size, not only on a contact sheet.

- Is it clearly another place than its neighbour: ground, landmark, light?
- Is the landmark visible, not buried in a cliff or pushed away by an exit?
- Do borders between kinds of ground look like straight lines or puddles?
- Does the hero stand out, and is not hidden behind rocks and trees in front?
- Is a wide space empty? Look for missing [middle shapes](density.md#order-of-work) before scattering small things. Fill arenas with the pattern of the floor.
- Is it noisy? At a width of 160 px, ways, subject and groups should remain.
- Is it stained in one colour? Is the shade bluer than the sun ([`colour_split.py`](colour.md#checking))?
- Are the colours of flowers mixed up? Three accents at most in one view.
- Do ways, water and lawn end in plain straight lines?
- Are things dark at the foot, so that they stand on the ground?
- Does any building or statue look like cardboard?
- Do names on the map overlap? Do the drawn ways fit the bright part?

## Four views on everything

| View | Compare |
|---|---|
| Beauty | with the approved picture or the state before: composition from the same eye level, light, colour, depth. Contrast on the same things |
| Naturalness | seams of the terrain, feet on the ground, what overlaps what. Moving parts: timing and speed against their surroundings |
| Comfort | subject against background at normal size, density and empty space, [flicker](visual-comfort.md) at rest, moving and stopping |
| Economy | when drawing is affected, [measurements](performance.md) under equal conditions together with the picture. Load of CPU and GPU only as a remark |

## By element

- Terrain and ways: is the relief readable, are there landmarks from the entrance, the lookout and the way back, what hides in front?
- Plants: does the wind leave the roots in place? Water: do current, reflection and contact with the bank fit the kind of water? If recording is not possible, use stills at different times.
- Buildings and props: side faces, surfaces they stand on, style. People and animals: facing, feet, stopping and starting.
- Where one can walk: collision, steps, passages and stops as intended, joins in both directions. Things that only overlap on screen are not the same as going through a wall.
- After changing light or camera: [colour in edit mode and in Play](field-checks.md#comparing-colours), first frame, settings back after stopping, new messages in the Console.

## Repeating and reporting

1. Note expectation, place and conditions, the difference found, the correction, what is left. Do not add effects nobody asked for.
2. Put only numbers of the same tool under the same conditions side by side. After repairing a tool, measure the old state again.
3. Check the corrected place and everything it can affect. When it stops getting better, do not repeat the same attempt; report the remaining difference and what has to be decided. When asked for marks, do not take off for what does not apply, and do not pass what was not checked. What fails `dot_check.py` is unfinished: place and number. Name approved assets that were made an exception.
