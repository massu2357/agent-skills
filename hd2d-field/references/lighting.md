# Light, shadow, camera

First bring subject and way into focus at the normal view. Adjust the blur in front and behind apart, and see that it does not reach feet, signs or UI. Then check brightness and saturation for the weather, and show distance through temperature, direction of the light and fog. If old values of sun or sky survive building, set them again where they are initialised.

## By purpose

| Purpose | Options, and what to look at |
|---|---|
| Strong light | Raise the threshold of the bloom until sunny walls and ears of grain are no longer white |
| Depth in the air | Shafts through leaves, windows or gaps, along the main light |
| Slow change | Shadows of clouds, reflections, flickering lamps; pollen, snow or spray where it fits. Nothing that blinks everywhere |
| Windows and lamps | [Only the glass](../scripts/lit_mask.py) at the same place and size. A round glowing quad looks pasted on. If needed add a cone downward and a glow of the lens |

## Depth of a miniature

Camera 25 degrees down, 28 degrees of view, 30 m, Bokeh in URP. In order of effect:

1. **Depth of field**: sharp at the hero, blurred in front and behind. At 270 mm and about f/4, the blur 30 m behind is about 30% of the maximum. At 172 mm and f/4.8 hardly anything was seen. Stop while the landmark at the back can still be recognised.
2. **Shafts of light**: three to five at the back, in the upper part. In front of the hero they cross the picture.
3. **Shadows of clouds**: a large slow variation on the sun only (0.62 to 1.1 times). Wide ground stops being dull.
4. **Net of light on a river bed**: weak where the bed has a pattern.
5. **Motes near the camera**: a few, 11 m in front of it. At opacity 0.2 they look like bubbles, at 0.085 like dust. Not in battle and not underground.

Mind:

- See on screen, by switching, that an effect works. Code that sets a volume through `TryGet` says nothing when the item is missing. A stronger blur once had no effect for a long time.
- Health bars and names drawn in the world get blurred. Draw that layer afterwards with an overlay camera without post-processing.
- In battle, focus between hero and enemy, and close the aperture until the blur of both stays under a limit.
- Transparent things write no depth; they are blurred by what is behind them.

## Clear air

When the air looks muddy:

- Search the shaders for colours written in the code. In one case the haze stayed brown whatever the fog was, because the function for the distance held an orange. Take the colour of the fog from one place.
- Distance pale like the sky, near colours unchanged. Haze, shafts and cloud shadows together whiten everything even when each is weak. Halving shafts and clouds and removing an orange cast helped; the blur stayed.
- In dark places (marsh, waste), do not let fog go towards black. Bright teal or purple stays clear and tells places apart.
- On a white floor a red warning looks pale. After changing a floor, take a still with a warning.

## A sudden large disc of light

Two causes, two repairs.

1. **A glow or mote comes between camera and hero.** Fade it near the camera.
2. **Bloom and blur spread one broken pixel into a disc.** Crushed triangles have no normal, and `normalize` divides 0 by 0.

- Do not write `normalize(i.n)`; use a function that checks the length, such as `Facing` in `Common.hlsl` of the template. Check every shader that was copied.
- As a safety net, set `stopNaN` on the camera and a limit (`clamp` 20) on the bloom.
- Stills do not find it. Repeat the same movement and count jumps of brightness by frame. In one field, 16 in 2,850 frames became 0.

## A view with sky

At 18 degrees down, 28 degrees of view and 30 m there is no sky. Do not only lower the angle: go nearer and widen the view, and the hero keeps its size while sky comes in. Example: 15.5 degrees, 17.6 m, 46 degrees. First see in a mock-up that hills do not hide the sky and near enemies are not cut off.

## When colour or cost differ

- The overlay grades twice. In some works that is the intended look, in others a mistake: [compare the same thing](field-checks.md#comparing-colours), and do not carry a setting over blindly.
- When far shadows end, compare distance and time. `ShadowRange` changes only the value during Play.
- [Additional lights](field-checks.md#additional-lights) can cause errors only in Play. For every effect compare picture and [cost](performance.md) before and after.
