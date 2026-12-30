# Installing the kit and building the sample

For an empty URP project, or for checking the kit itself. To adjust or check an existing work, look at [compatibility](hd2d-base.md#updating-the-kit) first and neither apply shared settings nor build the sample. A project with a good base of its own does not have to move.

## What you need

| What | For |
|---|---|
| Unity 6000.0 or later, URP 17 or later, Input System 1.7 or later | everything (Active Input Handling: Input System or Both) |
| Python 3 with numpy and pillow (some tools: scipy, moderngl) | plans, pictures, measuring. The examples use `uv run`, which fetches them; any Python that has them works |
| Unity CLI and the package `com.unity.pipeline` in the project (`unity pipeline install`) | stills and the checks in Play from the command line. Without them, use the menus and take stills by hand |
| Blender | only for more rock shapes ([geology](geology.md)) |
| ffmpeg | only for comparing video ([visual comfort](visual-comfort.md)) |

## Installing

1. Look at `Packages/manifest.json`, where Unity resolved the packages, the version of Unity and the active render pipeline. Do not convert a project from another pipeline on your own.
2. If the kit is missing, copy `package/com.hd2dfield.kit` into the project's `Packages/` folder, or add it to the dependencies: `"com.hd2dfield.kit": "file:<absolute path of this skill>/package/com.hd2dfield.kit"`. An absolute path is different on every computer; the copy is easier to share. Wait for the import and see that there are no errors. Keep only one kit in a project: an older copy under another package name has the same assembly names and GUIDs, and Unity will not compile with both. Remove the old one in the same step, after a commit.
3. In an empty project that should take over the settings, choose **HD2D Kit > 1 Check project** (`kit_check`). It also returns non-zero when a value merely differs from the recommendation, so read the table. **2 Apply settings** (`kit_apply`) changes colour space, the URP asset and renderer of every quality level, SSAO and volumes, adds the layer `HD2D Scenery` and installs [the pass for even dots](dots.md#the-pass-of-the-kit-onedotscenery). Do this before building the sample or baking a field: without it both are drawn pixel by pixel and say so in the Console. Every level matters because phones start on another level (`Mobile` in Unity's template) than the Editor. If a phone is too slow, lower shadows or SSAO on its level; leave render scale, MSAA and `OneDotScenery`, which the dots need. Run it only when that is wanted, then check again.
4. **3 Build sample field** (`kit_sample`) switches the scene and rebuilds `Assets/HD2DKitSample/Generated` from nothing. Not during Play or import, not with unsaved scenes, and not where that folder holds something to keep. If white faces remain, it ran during a reload: build it again and look at the references of the materials and at the Console.

The sample shows a harbour, a town on a slope, a rocky hill, the sea, lamps and four times of day (F6). Its pictures are plain, drawn by [`scripts/dots/sample_art.py`](../scripts/dots/sample_art.py). They are there to be replaced.

## Stills

[unity_shot.sh](../scripts/unity_shot.sh) needs the Unity CLI, Python 3 and a connected Editor. Source it from a script in bash or zsh at the root of this skill. The pictures go outside the Unity project. The example is for the open scene `Assets/HD2DKitSample/HD2D_Sample.unity`. In a work without HD2DHero, FieldHeightTerrain, DioramaCamera and TimeOfDay, do not use its functions for moving and time.

```sh
UNITY_PROJECT=/absolute/path/to/test-project
SHOT_DIR=$(mktemp -d)
source scripts/unity_shot.sh || exit 1
sample_views() {
    time_of_day 1 && put_hero 0 -19 && shot harbor.png &&
    put_hero 0 -6 && shot town.png &&
    put_hero -30 16 && shot cape.png &&
    put_hero 0 -6 && time_of_day 2 && shot dusk.png &&
    time_of_day 3 && shot night.png
}
with_play sample_views
```

- `shot name.png` saves the camera at 1280x720 without the overlay UI; `shot name.png 1920 1080` at another size. It also works outside Play. For `dot_check.py` use the size of the real screen and take [bare stills](dots.md#when-it-is-finished).
- `with_play` does not take over a running Play. It waits until frames advance and tries to stop Play even after a failure. By hand, pair `play_start` and `play_stop` in the same shell.
- On a non-zero exit, stop, and look at the error, at whether Unity is playing, at the scene and at the temporary settings. Do not stop a Play if you cannot tell whose it is.

In the sample, look for: no white faces, dots of one size, a cliff that is not a row of boards, a hero about a third of a house, sea that goes from teal to deep blue with foam at the wall, warm windows at night. For a scene of your own, take over camera, light, fog, volumes and the parts you need. Do not edit the shaders of the kit for one work.
