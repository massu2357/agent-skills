# Cost of drawing

## Order of judgement

1. From the goal picture or the view before the change, note what has to stay: light, depth, density of the art, motion of water and plants. Find out target devices and frame rate. 60 fps moving and 30 fps idle is an example, not a rule.
2. Is the interval between frames steady, and does it hitch when starting to move or crossing into a section? Load of CPU and GPU is a hint for finding causes. No fixed limit such as 40%. High load alone is no reason to cut; low load with hitches is a reason to look.
3. Narrow down what is heavy. First reduce drawing outside the view, layers of transparency, repeated calculation, needless work per frame and allocations. Then try baking fixed patterns and batching, as long as motion and shadows stay.
4. Only if the target is still missed on the target device, try resolution, shadows, density of plants, water, particles, depth of field and bloom one at a time. Compare detail and distance at normal size, and flicker on the same route. What looks worse does not become the default; report the gain and leave the choice.

## Conditions

Measure at the key section and the heaviest place, or where the problem appears; idle and moving apart. Note device, Editor or build, resolution, quality, VSync, frame limit, duration. Finish loading, and stop recording and series of screenshots.

- Idle, starting to move, moving. Make sure through positions that the hero really moved. With frame intervals, give 95th percentile, maximum and places of delay besides the mean.
- Times of CPU and GPU come from the Profiler. 60 fps is about 16.7 ms between frames, 30 fps 33.3 ms. Processing time and interval are different things. With a load, say what it is a share of.
- The Editor serves for comparison. Judge with a build on the device, and play for a while if heat or battery matter. Write "not checked" instead of deducing from load or mean fps.

## Quick measurement in the Editor

In Play, steady, with an active MainCamera of URP. The script changes no setting and measures for about 4 s.

```sh
unity command script eval --caller plugin --skill hd2d-field --project-path "$UNITY_PROJECT" --code "$(cat "$SKILL/scripts/frame-load.cs")" --timeout 90 --result-only
```

- `fps`: pictures of the main camera a second. `updates`: frame numbers a second. `cpuCores`: CPU seconds of the whole Editor by elapsed seconds, which is not the load of the computer. `draws`: the last count of draw calls. Leave out results without a camera or values.
- Without a frame limit, does idling draw more pictures than needed? One field went from 313 to 30 pictures a second at rest (1.85 to 0.39 cores), and back to 60 on input. That is a matter for the project, not for the kit.
- It gives no single intervals, no GPU time and no load.

## Many boards

Do boards for camera and shadow turn in a LateUpdate of their own? With 10,000 of them this took over 2 ms a frame. `BillboardDriver` updates them together, only when camera or sun turned or a thing moved: a town at night went from 9.0 to 6.6 ms.
