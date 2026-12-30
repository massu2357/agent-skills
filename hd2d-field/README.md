# hd2d-field

A skill for AI coding agents such as Claude Code. It builds and checks HD-2D fields (pixel art in a 3D world) in **Unity**: terrain, plants, water, buildings, light, camera and routes to walk.

> [!WARNING]
> **This skill is under development.** It works, but it is young, and things will change.
>
> - **Updates will follow, and they can break things.** File names, settings and the Unity package may change without a way to migrate. Keep the version your project was built with, and commit before you update.
> - **It changes your project.** Applying the settings rewrites the URP assets of every quality level, the renderers, the colour space and a layer. Try it in an empty project first, or commit before you start.
> - **Results vary.** An AI agent does the building, so the same request does not give the same field twice. Look at the result yourself; the checks measure dots, errors and walking, not beauty.
> - **It can take long and use many tokens.** One screen of a harbour town took about 40 minutes.

## Engines

**Unity only for now.** Unity 6000.0 or later, URP 17 or later, Input System. The aim is to make it work with other game engines too, such as Godot. There is no date for that yet.

## What has been tried, and what has not

| | |
|---|---|
| Tried | Unity 6000.7 in the Editor on a Mac: the sample, the template, and one harbour town built from a picture by an agent in a new conversation with this skill. Their stills pass the dot check |
| Not tried | this version in Unity 6000.0 to 6000.6, Windows and Linux, a build for a player, a real phone |
| Not measured | the time of a frame, and flicker in the distance while the hero walks slowly |
| Known weak points | shadows of trees and reflections on water can look coarse; a town by the sea needs many parts the agent has to write itself |

## What is inside

| Folder | What |
|---|---|
| `SKILL.md`, `references/` | what the agent reads: design, colour, density, water, light, collision, performance, checks |
| `package/com.hd2dfield.kit/` | a Unity package: shaders, camera, water, time of day, a sample harbour |
| `template/` | a field made from one plan file |
| `scripts/` | tools that draw pixel art by calculation, check a plan, measure stills and walk the field |

All sample pictures are drawn by [`scripts/dots/sample_art.py`](scripts/dots/sample_art.py). They are plain on purpose, to be replaced by yours.

## Install

In the folder of your Unity project, with Node.js 22.20 or later:

```sh
npx skills add massu2357/agent-skills --skill hd2d-field
```

Or copy this folder by hand to where your agent looks for skills. For Claude Code that is `~/.claude/skills/hd2d-field`.

Then open your Unity project and ask, in any language:

> Build a small harbour town on a sunny morning. The hero should be able to walk from one end to the other.

The agent installs the package when it is needed. By hand: copy `package/com.hd2dfield.kit` into the `Packages/` folder of your project, then use the menu **HD2D Kit** (1 Check, 2 Apply settings, 3 Build sample). **2 changes shared settings of the project**, so commit first. More in [setup](references/setup.md).

Python 3 with numpy and pillow is needed for the tools. Stills and checks from the command line use the Unity CLI with `com.unity.pipeline`.

## The one strict rule

No fake pixel art: no blur, no lines finer than a dot, no dots of different sizes. [`dot_check.py`](scripts/dots/dot_check.py) measures it, and a field is not called finished before it passes. Effects and UI are exempt.

## License

[MIT](LICENSE)

## Trademark

HD-2D is a trademark of Square Enix. This project is not affiliated with or endorsed by Square Enix.
