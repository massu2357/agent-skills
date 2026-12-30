---
name: hd2d-field
license: MIT
description: >
  Builds, extends, connects, repairs, checks and optimises HD-2D fields (pixel art in a 3D world) in Unity URP.
  Covers terrain, plants and wind, water, buildings, light, camera, readability and walkable routes.
  Unity only. Not for drawing or animating a single character, for combat systems, for general Unity settings, or for other engines.
---

# HD-2D fields for Unity

**Unity only.** Needs Unity 6000.0 or later with URP 17 or later (tried with 6000.7 only). Other engines are not supported yet. If the project uses one, say so and stop. The parts that only think, draw or measure (design rules, `scripts/dots/`, `scripts/*.py`) contain nothing of Unity, but no steps for another engine have been tried.

**Answer in the language the user writes in.** These files are in English for everybody. Translate what you report, and the names of places in a field, when the user wants them in their language.

From the request and the project, find out which field is meant, what experience should change and what has to stay. When the request is "check" or "just a proposal", end there. Read only the references that apply. Relative paths in examples start at the root of this skill.

## Decide the scope first

| Request | Where to start, and when it is done |
|---|---|
| A new field | Follow the [workflow](references/workflow.md): write a plan file, check it with `scripts/plan_check.py`, make the field from the [template](references/template.md), and improve it until it meets the [numbers to pass](references/evaluation.md#numbers-to-pass). An empty URP project first needs the [kit](references/setup.md). |
| Rework, extend or connect an existing field | Measure the present state first: [existing fields](references/workflow.md#existing-fields). When joining sections, match position, height and look on [both sides](references/field-routes.md) and walk it both ways. |
| Change one part | Use [changing one part](references/field-craft.md#changing-one-part) and the reference for the subject. "Make it denser" or "it feels empty" starts at [density](references/density.md). Save a still before the change; compare the part and everything around it. |
| Check or find a cause | Use [display checks](references/field-checks.md) or the list for the subject. Report how to reproduce it, the evidence and what is unknown. Create, save, apply and fix nothing. |
| Make drawing cheaper | Take a baseline with [performance](references/performance.md), then narrow down what is heavy. Measure again under the same conditions and compare the picture too. If asked only to investigate, stop at the measurement. |

For a whole field, meet the [standards from the start](references/workflow.md#standards-from-the-start) in the design. Narrow ways, too few places to fight, a bleak resting place, sticking to walls and buildings like cardboard are the things people ask to have redone. Work on looks in the order of [density](references/density.md), and settle the [colours of each area](references/colour.md) first.

For mixed requests, combine the steps subject by subject. Fixing some grass needs no new goal picture and no sample harbour.

## Rules for all work

- **Required: no fake pixel art.** Nothing on ground, things, water, distance or outlines of solids may only pretend to be pixel art. Fake means: blur, smooth shading, blending through transparency, lines or outlines finer than a dot, dots of different sizes, stretched pictures. Effects, HUD and UI are outside this rule, as they are not pixel art on purpose; so are effects on the whole screen (depth of field, bloom, fog). Art that the user approved and wants kept is an exception: name it in the report.
- **Required: stay inside the request.** Protect approved assets, connections and compatibility. Find out who else uses a shared material or shader, and give a local change its own copy. Do not spread changes to other sections or to the kit.
- **Keep the quality of the picture.** When optimising, keep the approved scenery and motion, and look at frame intervals and response. CPU and GPU load are hints; do not pass, fail or cut quality on them alone. See [performance](references/performance.md).
- **Prefer** what looks best in the normal game camera: beauty (light, depth), naturalness (contact, motion), comfort (subject, empty space), economy (cost of drawing).
- **Numbers in the references are examples** from fields that were built and measured. The scale, style and devices of the project come first. They decide nothing about combat or controls.

## References by subject

| Purpose | Reference |
|---|---|
| Install the kit, build the sample, take stills | [Setup](references/setup.md) |
| Values and parts of the kit, compatibility | [Base and kit](references/hd2d-base.md) |
| Goal pictures, new art, dot density, matching colours | [Style and art](references/art-direction.md) |
| Drawing ground and things by count, two pixels a dot, 128 colours, baked shadows, **the check for fake pixel art and how to fix it** | [Pixel art by count](references/dots.md) |
| Empty, flat or noisy pictures; flowers, bushes, stones, shores | [Density](references/density.md) |
| Dull or one-coloured pictures; colour plan, sun and shade, showing water and wind | [Colour, light, water, wind](references/colour.md) |
| Heights, routes, scale, contact with the ground | [Terrain and layout](references/field-craft.md) |
| What the template builds, the plan file, where to change things | [Template and plan file](references/template.md) |
| Several areas, width of ways, resting place, map, doors, interiors, dungeons | [Areas and dungeons](references/areas.md) |
| Grass, trees and wind together with the ground | [Nature](references/nature.md) |
| Rocks, banks, surfaces to stand on, more rock shapes | [Geology](references/geology.md) |
| Sea, lake, river, waterfall; reflections and foam | [Water](references/water.md) |
| Faces and depth of buildings, props and boats | [Architecture and props](references/architecture.md) |
| People and animals placed in the scenery | [Inhabitants](references/inhabitants.md) |
| Where one can walk, sliding along walls, steps | [Collision](references/collision.md) |
| Light, shadow, fog, focus, finishing effects | [Lighting](references/lighting.md) |
| First frame, colours that differ in Play, shader errors | [Display checks](references/field-checks.md) |
| Flicker; comparing video at rest and in motion | [Visual comfort](references/visual-comfort.md) |

## Doing and checking

- **A field that was built or changed is not finished until [`dot_check.py`](references/dots.md#when-it-is-finished) passes at every place to check.** Do not report it as finished and do not commit it as finished. Report what is left as unfinished, with places and numbers. "Looks fine to me" does not replace the check.
- Before touching Unity, look at the project, the scene, unsaved changes and whether it is playing. When others use the same Editor, follow [using Unity](references/workflow.md#using-unity). Test where no autosave runs, stop only the Play you started, and put temporary settings back.
- Goal pictures and concept art may come from the user, from an image tool the user has, or from a mock-up. None is needed to start. Final dots of ground and things are [drawn by count](references/dots.md) or drawn by hand at the right size. The condition for finishing is the same for both.
- When a tool is missing, name it, do everything that does not need it, and say what stays unchecked.
- Compare composition and colour with stills from the same place, motion with short clips at normal speed or consecutive frames, and cost with a measurement without recording. Pick from the [evaluation](references/evaluation.md) what the change can affect, and report the results and what still differs.
