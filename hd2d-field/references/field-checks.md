# First frame, loading, colours

A typical fault: the picture of the hero is exchanged at the first update, so the old one shows while the game is stopped. Let the saved picture and the start at run time use one definition of clothes and direction, also where the scene is built and imported. Repairing the first picture must not remove frames of motion or other clothes.

## Limit the check

When asked only to check, do not build, import or change settings. Prefer what the open scene and saved files show. If you cannot switch scenes or play, say which states you saw and which not. In works without the types or the hero of the kit, do not run the templates below as they are.

## The first picture

With the Unity CLI connected and the saved scene open, [field_audit.cs](../scripts/field_audit.cs) reads the active scene. It does not switch, save or play. It needs the kit. Copy it to a work folder, not into Assets.

```sh
checkdir=$(mktemp -d)
cp "$SKILL/scripts/field_audit.cs" "$checkdir/field_audit.cs"
# Set heroName and expectedPath in the copy, then run this in each state.
unity command script eval --caller plugin --skill hd2d-field --project-path "$UNITY_PROJECT" --code "$(cat "$checkdir/field_audit.cs")" --timeout 90 --result-only
```

1. Expected is the path of the approved picture in the project, for the sample `Packages/com.hd2dfield.kit/Art/Sprites/HD2D_Hero.png`; for a sheet also `expectedSprite`. With an empty `expectedPath` it only explores (`portraitCompared=false`), which is no pass. Do not take what it reports for the truth.
2. Run it on the saved scene, in Play without input and after stopping, and compare with stills of the same place. If idling is animated, compare with its approved frames. Do not close unsaved scenes. Whoever started Play puts back sound, background running, input, settings and scene.
3. Read `ok` and `issues` as well as the exit code. The name of the hero has to be unique among active objects; the main camera is counted by its tag. With several pictures, another follow target or several scenes, adjust the copy.
4. `distorted` lists pictures whose proportions after import differ by more than 1 px on the short side. Find out if that is intended; repair only when asked. Atlases, UV, scale of parents, and shaders that bend need a [look at the screen](field-craft.md#sides-scale-contact-stage-5).

White faces: count the references to pictures in the saved materials. In the sample, a reload between creating the file and setting its values lost them. When repairing such code, wait for Play and import to end and save the finished object last.

## Additional lights

`CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK` of URP 17.7 refers to a variable called `lightIndex`. In your own loop over additional directional lights use that name everywhere, including the argument of `GetAdditionalLight`. The kit does. Check shaders that were copied into the project one by one.

Note where the Console stands after compiling, play and stop a scene that shows the light and a character, and look at new messages and at the result of the shader. This error can appear on Metal, in ForwardLit only.

## Comparing colours

1. Same position, resolution, time and exposure in the Game view in edit mode, in Play and after stopping. Note differences that are intended. Compare the same ground, stone and plants, moving ones at several times.
2. If they differ, look at the volumes at run time and shared profiles, order of cameras, rendering layers and post-processing of each camera. In a place where you may change settings, switch one at a time, compare, and put it back.
3. An `FxOverlay` for an unused layer once added tone mapping a second time in Play. It was removed from that scene only. Other works need theirs; do not change the kit for it.
