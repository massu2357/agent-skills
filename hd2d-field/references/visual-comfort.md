# Visual comfort

## In the key section, the walk-through and repairs

1. In the normal view, look for outline of the subject, landmarks and quiet space. In stills compare density, light and dark, colour, and how details hold together.
2. Where grass, water or particles move, record short clips at normal speed: camera at rest, moving, stopping. Same resolution, view, exposure, route, length and frame rate before and after. At rest, cover a full period of the wind.
3. At rest, tell local blinking from the large flow of the wind. Moving, look for flicker in thin patterns; on stopping, for jumps and sliding roots. If the subject gets lost, see [changing one part](field-craft.md#changing-one-part).
4. Put both clips side by side at the same size. If the number fell but the wind can no longer be read, bring back the [movement of the group](nature.md#wind-on-a-meadow). Note conditions, numbers and what you saw.

## Numbers for the part at rest

Needs numpy, and ffmpeg to get frames. Input: 8 bit PNG frames from 0000.png. The box is x, y, width, height from the upper left; keep it off subject, UI and other moving things.

```sh
python3 -I scripts/frame_changes.py "$FRAMES" --start 0 --count 60 --roi 170 310 300 123
```

On weighted brightness (0.2126, 0.7152, 0.0722; 0 to 255), `temporal` is the mean absolute difference of a pixel between frames, `horizontal` that between neighbours in a frame. Do not mix in frames with a moving camera.

An example at 864x486 and 30 fps, first two seconds:

| Meadow | temporal | horizontal |
|---|---:|---:|
| at first | 7.93 | 30.21 |
| wind adjusted | 1.11 | 13.80 |
| chosen | 1.87 | 13.75 |

The quietest was not the best. Changes of light that are intended count as well, so this is neither a pass mark nor a test for motion sickness.
