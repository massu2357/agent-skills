# agent-skills

Skills for AI coding agents such as Claude Code. Each folder is one skill: instructions the agent reads, with the tools and files it needs.

> [!NOTE]
> These skills are under development and will change. Each skill's README says what has been tried and what has not.

## Skills

| Skill | What it does | Works with |
|---|---|---|
| [hd2d-field](hd2d-field/README.md) | Builds and checks HD-2D game fields, real pixel art in a 3D world: terrain, water, buildings, light, camera and routes to walk | Unity 6 (URP) |

## Install

With the [skills](https://github.com/vercel-labs/skills) tool (Node.js 22.20 or later), in the folder of your project:

```sh
npx skills add massu2357/agent-skills --skill hd2d-field
```

It asks which agent to install for. Add `-g` to install for all your projects.

By hand: clone this repository and copy the folder of the skill to where your agent looks for skills. For Claude Code that is `~/.claude/skills/` (all projects) or `.claude/skills/` (one project).

What else a skill needs is in its README.

## License

Each skill has its own license file. hd2d-field: [MIT](hd2d-field/LICENSE).

## Trademark

HD-2D is a trademark of Square Enix. This project is not affiliated with or endorsed by Square Enix.
