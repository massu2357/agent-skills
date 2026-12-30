# Nature

From the approved goal picture, or from the view before a repair, note where the eye goes, main light, brightness at the feet and the border between near and far. A golden morning is an example, not a condition for other regions.

Choose what fits the terrain. For a repair, existing terrain and shaders come first.

1. With water, settle [kind and section](water.md) at stage 4 and give ground and water the same course, half width and level, from source to outlet. Then [banks, rocks and footing](geology.md). Plants come last.
2. In the key section compare contact, sun and distance. With the kit, ground, grass, leaves and river share `FieldWind(worldXZ, seconds)` from `Shaders/FieldWind.hlsl`. To adjust one of them, change the factor in the one that receives it. Wind passes from place to place, and crowns answer differently from tips of grass. See in motion that roots and trunks do not slide.
3. `HD2D/Nature/Meadow`: vertex colour R way, B bare rock, A brightness at contact (normally 1). Assign Moss, Trail, Basalt, DetailMoss and DetailTrail to `_Moss _Path _Rock _GrassDetail _TrailDetail`. The same `_WaterLevel` as the river.
4. `HD2D/Nature/Grass`: UV0 holds world X at the root and height above the root in m (0 at the root); vertex colour is the grass in sRGB. Vary height, density and tips by group, and leave gaps for ways and bare ground at the water. Make bounds include the sway. `Foliage`: `_Map` leaves with transparency, `_Rows` dots of the picture in height, `_Crown` 1 for trees whose trunk stays still. Do not hide landmarks or the end of a bridge.
5. With depth of field, check grass in front and the distance apart. First fix the focus on traveller, way and far bank. If the back is muddy, switch fog off for a moment. Cut-outs need the same movement and transparency in shadow, DepthOnly and DepthNormals.

## Checking

- Take stills at start, water's edge, far bank, high point and above and below bridge or fall: outline of the subject, foot of rocks, grass through things, seams in the fall, things in front that appear in the refraction. Compare water at several times.
- Record some seconds at rest and moving on the same route: waves against the current, foam that stands still, sliding roots, grass that cuts into things. If the walkable area changed, scan it, and note floating, sunk, unreachable and stuck places with coordinates. Approach rocks from an angle, stand on them, run down, slide along.
- Median and 95th percentile of the frame time after warming up, and draw calls, before and after, on the same machine and resolution.

## Testing the nature parts alone

[NatureProbe.cs](../scripts/NatureProbe.cs) builds a small stream in a throwaway URP project with the [kit](setup.md): Linear, URP active from the start, depth and opaque texture on. Copy it to `Assets/Editor` and run it on a closed project only. It builds in an empty scene and saves nothing.

```sh
"$UNITY_EDITOR" -batchmode -quit -projectPath "$TEST_PROJECT" -executeMethod NatureProbe.Run -logFile "$TEST_PROJECT/probe.log"
```

Expect exit code 0, `NatureProbe PASS` in the log and `NatureProbe.png` in the project folder: a winding stream at 8 m, three rocks in the water, twelve on the banks, grass and trees. `CanopyProbe.png` is for the cut-out of crowns. The plain upper edge lies outside the terrain. A GPU is needed. It checks currents, wakes, room for wind and slopes by arithmetic; falls, real movement, blur, change over time and speed belong to the key section.

## Wind on a meadow

Separate bare ground, short grass and dense ears. If white points scatter over the whole surface, lower the number of thin ears, the contrast at the tips and the moving area one by one. Then bring back the readable wind.

- Compute wind across sections from world position before movement, and the same time: position along the wind minus distance by time, with the front gently bent. No movement at the root, most at the tip.
- Tall grass that yields to the hero moves only within about 1 m of the feet. A wider circle showed the brown stems and looked broken. Lower it further only under an attack warning.
- Let the band where grass leans and the light on the ground follow one wave; a thin shadow afterwards shows the direction. The ground and ways must not blink as a whole.
- In one field, tips moved 0.075 m and the main wave took about 4.6 s. Decide speed and size at your scale and in [motion](visual-comfort.md).
