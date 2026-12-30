# Base and kit

What makes an ordinary 3D scene look HD-2D, with the values the kit (`package/com.hd2dfield.kit`) uses. They come from a finished harbour town in Unity 6 with URP 17. Read only the part you need: [compatibility](#updating-the-kit) for an existing work, camera to rendering for a difference in colour, scale and import for sizes. Installing: [setup](setup.md).

## What is missing when it does not look like HD-2D

| Missing | What happens | In the kit |
|---|---|---|
| camera from above (28 degrees of view, 30 m) | an ordinary 3D picture, wrong proportions | `DioramaCamera` |
| sun, ambient light, fog, volumes, overlay camera | flat colour, or like a photo | menu 2, `FxOverlay` |
| depth of field in front and behind | no miniature | base volume |
| patterns at 32 px/m (Point, on their dots) | smooth 3D faces | `Ground`, `Box`, import settings |
| water with depth, reflection, glitter, foam | a sea like a photo | `Water`, `Foam` |
| cliffs from a height map, rock blended by direction | boards in a row | `FieldHeightTerrain` and `Ground` |

## Camera

| Item | Value |
|---|---|
| Vertical field of view | 28 degrees |
| Pitch | 18 degrees in the sample. Use 25 to 32 when the ground matters more than the distance |
| Yaw | 0, the camera does not turn |
| Distance to the focus | 30 m |
| Height of the focus | feet of the hero + 1.1 m (chest) |
| Following | exponential, `followSharpness` 6. `Snap()` after moving the hero to another place |
| Near and far | 1 m and 700 m |
| Background | one colour (0.62, 0.78, 0.92), no sky picture |
| HDR on, anti-aliasing none | bloom above 1; dots stay sharp |
| Other view at a place | `CameraZone`. Example for a lighthouse: inside 13 m, outside 24 m, pitch 2, focus 9 m, distance 42 m, view 36 |
| Things in front | `SeeThrough` cuts them out in a pattern of dots around the hero (radius 0.10, window 0.11, 0.25 s); buildings with `_Peek` in `Box` |
| Focus of the depth of field | give the base volume to `DioramaCamera.focusVolume`: in Play it follows the distance to the chest |

## Sun, ambient light, fog

| Item | Value |
|---|---|
| Direction of the sun | (42, 60, 0), from the upper left like the light painted into the art |
| Sun | (1.00, 0.85, 0.64) at 2.0; soft shadows, strength 1, bias 0.05, normal bias 0.4 |
| Ambient (Trilight) | sky (0.50, 0.57, 0.82), side (0.54, 0.50, 0.52), ground (0.36, 0.32, 0.30) |
| Fog | linear, (0.66, 0.80, 0.92), 140 to 620 m |
| Time of day (F6) | `TimeOfDay`: morning, day, evening, night. Values: `TimeOfDaySetup` in `HD2DKitSample.cs`. At night: windows and lamps (pictures of the glass only, `lit_mask.py`), point lights, cones, lens glow |

## Finishing

The look consists of **two volumes and an overlay camera for effects**. The overlay grades the picture **once more** after the game camera. Without it colours change by about dE 10, without the volumes by about 9. Keep both to get this look. In another work, first find out if grading twice is intended ([comparing colours](field-checks.md#comparing-colours)). The template does without the overlay.

**Base volume (priority 0)**: Bokeh, focus 30 m, f/4.8, 300 mm. Bloom threshold 1.05, intensity 0.5, high quality. Contrast -10, saturation +36. Split toning: shadows (0.30, 0.58, 0.58), highlights (0.66, 0.56, 0.46), balance 0. Vignette 0.35, smoothness 0.4. Grain Thin1 0.15, response 0.8. Tone mapping Neutral, written in the volume so that nothing depends on defaults of the project.

**Field volume (priority 10)**: exposure +0.1, contrast +42, saturation +28, filter (1, 0.99, 0.97), temperature -14. Bloom threshold 0.95, intensity 0.36, scatter 0.5, tint (1, 0.9, 0.72). Vignette (0.18, 0.14, 0.22) at 0.24. `TimeOfDay` changes exposure, contrast, saturation, filter and temperature by the hour.

**Overlay camera (`FxOverlay`)**: child of the game camera, draws and reads volumes on layer 29 only, same field of view. Its volume (priority 100): bloom threshold 1.1, intensity 0.9, scatter 0.65, white, high quality; Neutral; vignette 0.2 and 0.2. The game camera ignores that layer. Effects on layer 29 are not blurred by the depth of field.

## Rendering

**HD2D Kit > 1 Check project** prints a table, **2 Apply settings** sets it.

| Item | Value |
|---|---|
| Colour space, HDR | Linear, on |
| Depth and opaque texture | on (depth and refraction of water, shafts, depth of field) |
| Shadows | 50 m, 4 cascades, soft. In Play `ShadowRange` extends them to 120 m by changing the value in memory and puts it back. **Do not swap the asset for a copy**: URP then rebuilds itself, and stopping Play took about 3 s |
| Additional lights | per pixel; renderer Forward+ |
| SSAO | depth normals, intensity 1.2, radius 0.5, direct 0.5, medium samples, high blur, falloff 100 |
| Input | Input System or Both |

## Scale

The kit has always had **32 dots = 1 m**; do not change that for it or for fields that use it. Its parts (ground and cliffs that blend colours, for example) have not passed the check for fake pixel art. A field that is built or changed with it still has to meet the [condition](dots.md#when-it-is-finished). For the fineness of a new work see [by count](dots.md) and derive it from the camera.

| Thing | Value |
|---|---|
| everything | 32 px/m. No odd scaling |
| hero | about 52 dots (1.7 m). Walk 3 m/s, run 5.5 m/s, radius 0.25 m, steps up to 0.6 m |
| house | 4.6 to 6 m, about three heroes. Door 67 dots, 2.1 m |
| shadow under the feet | ellipse of 16x8 dots, 0.02 m above the ground, black at 45% |
| slope | up to 0.16; steeper needs steps or a cliff |

## Import (`HD2DPixelImport.cs`)

| Kind | Settings |
|---|---|
| boards (people, plants, props) | Sprite, 32 px per unit, Point, uncompressed, no mips, NPOT kept, Clamp, pivot at the feet |
| tiles (ground, wall, roof, sky in water) | Default, Point, uncompressed, no mips, Repeat; laid in world space |
| automatic | PNG below `/HD2DArt/Sprites/` and `/HD2DArt/Textures/`. Others: select them and use **HD2D Kit > Import** |

## Boards

| Item | Value |
|---|---|
| Facing | the camera, turning only around the vertical; they never lean (`PixelBillboard`, `PixelSpriteLit`) |
| Light | normal between camera and up, rounded to the sides, `_Wrap` 0.5 so that they are not black against the light |
| Shadow | cast by an invisible board that faces the sun. Received at one point a little above the feet towards the sun (`_ShadowSampleToLight` 0.3), the same for the whole board |
| Cut-out | `_Cutoff` 0.5, no transparency. No SSAO, or edges turn black |
| Wind | `PixelBillboard.wind` for single ones; for meadows see [wind](nature.md#wind-on-a-meadow) |

## How the parts are made

**Ground (`HD2DKit/Ground`)**
- Tiles in world space, 32 dots a metre, kept on their dots.
- Vertex colour chooses: r street, g grass, b deck, the rest quay, a wet at the shore.
- Variation in three sizes: bands of light over ten metres, patches of sand and moss, single stones and blades. The repeat of the tile should not show.
- Grass tint in the sun (0.90, 0.92, 0.82), deep (0.62, 0.74, 0.58), saturation 0.8.
- Where the normal's y is below `_WallSlope` (0.6 in the shader, 0.85 in the sample, whose cliffs take up to two metres to rise) it becomes masonry or rock. **Front and side projections blend by the smooth normal**; switching gives vertical seams, a cliff like boards.

**Cliffs (`FieldHeightTerrain`)**
- A function of x and z gives the height. Cliffs are steep parts of the mesh that face the camera.
- Edges of terraces wind, for example `17 + 2.2 sin(0.17x + 0.4) + 0.7 sin(0.41x)`, rounded with `SmoothStep`.
- **A cliff of 3 m or more is never one band.** Two ledges or more, with edge, width and height on different waves; grass on them, tufts hanging over, rubble at the foot (`E1`, `E2`, `Ledge` in the sample).
- Steps above 0.6 m cannot be climbed (`HD2DHero.maxStep`). Sliding: [collision](collision.md).

**Water (`HD2DKit/Water`, `HD2DKit/Foam`)**: shallow (0.30, 0.80, 0.76) to deep (0.04, 0.34, 0.48) over 5.5 m, clear down to 5.0 m. Sky (0.72, 0.87, 0.96) with clouds and a reflection probe over the harbour, 0.45. Waves 0.35, refraction 0.012, glitter 2.2 (above 1, so it blooms), current (0.35, 0.12) m/s. Foam in a band of 0.9 m just above the surface, cut on dots, coming and going. High edges at the sea are **vertical** quay walls down to 2.6 m below the surface, with foam 1.4 m out, spray 1.5 m high and a dark reflection (0.42 to 0). A slanting wall shows as a pale green band through the water.

**Plants and props**: in groups, not evenly. Five or more shapes of trees. Where paving meets a wall, the band of `foot_shade.py` and clumps of grass. Match props with `harmonize_props.py`.

**Buildings (`HD2DKit/Box`)**: walls, roofs and masonry with `_UseUV` 0, `_TileM` 4, `_Lift` 0.3 (quay 0.45). Orange roofs `_Sat` 0.72, `_Vary` 1. Crates and barrels `_Sat` 0.86. Doors and windows `_UseUV` 1, one picture on a face. Glass at night on a quad of the same size. Point lights reach ground and buildings through `HD2DAddLights.hlsl` (Forward+).

## What is in the kit

| Place | Content |
|---|---|
| `Editor/HD2DKitSetup.cs` | menus 1 and 2; volumes go to `Assets/HD2DKit/Settings/` |
| `Editor/HD2DKitSample.cs` | menu 3. Read it as an example: harbour, quay, town, rocky hill, sea, props, lamps, times of day |
| `Editor/HD2DPixelImport.cs` | import at 32 px/m |
| `Runtime/` | `DioramaCamera CameraZone FxOverlay SeeThrough PeekOccluder ShadowRange PixelBillboard BillboardDriver FieldHeightTerrain HD2DHero SlideMove TimeOfDay Townsfolk Critter Gull Bob Spin FaceSun`; for nature `StreamBed QuarryLibrary FieldContact`; `Find` |
| `Shaders/` | `PixelSpriteLit PixelSpriteFx Ground Box Water Foam BeamCone FxUnlit`, `HD2DAddLights.hlsl HD2DPeek.hlsl FieldWind.hlsl`; for nature Meadow, Quarry, Stream, WindGrass, WindLeaves |
| `Art/` | plain samples, all drawn by [`sample_art.py`](../scripts/dots/sample_art.py); rock shapes in `Nature/Quarry.json` |

## State of checking

- An earlier version of the kit was checked in Unity 6000.6 and 6000.7: compile, settings and sample in an empty project; `ShadowRange` puts its value back; `SlideMove` goes around round things and along walls and stops in corners; `BillboardDriver` keeps 310 boards at 0 degrees off.
- **Version 0.3.0** has new pictures, English texts and `Find.cs`. It draws the scenery in even dots. Tried in an empty URP project with Unity 6000.7: no compile or shader errors, settings applied twice without doubling, the sample built, and bare stills of its five views at 1920x1080 and one at 2560x1440 pass `dot_check.py` (colours not checked). Not tried: 6000.0 itself, the oldest version it names, a build for a player, a phone, slow movement, a walk through the whole sample, and the time of a frame.

## Updating the kit

- Start with `Packages/manifest.json` and the place Unity resolved the package to. After an update, wait for the compile and look for errors. A reference to Git is locked to a commit: compare the versions.
- A project with its own base can still use single parts. Add the dependency, compile, and leave its settings alone: no menu 2, no sample, no rebuilding of scenes. Take a still of a typical scene before and after.
- Existing sections keep their materials, shaders, collision and camera. New sections get their own materials and folders.
- Improvements to the kit keep GUIDs, shader names, defaults and behaviour. Anything that changes the look or behaviour becomes a new part, or a setting that is off. Compare the same camera, time and settings before and after, and measure the speed.
- To compare exactly, fix `_Time` in the shaders of both copies, draw the same camera and compare every pixel. That proves a still, not motion or speed.
