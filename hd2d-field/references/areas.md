# Fields with several areas, and dungeons

From a field where a lake was joined with a dungeon. Numbers are for a camera 25 degrees down, 28 degrees of view, 30 m away, always facing north.

## Composition (stage 4)

- Draw the whole map first. Give each area one large landmark, something of middle size to see, a kind of ground and a colour of light. If neighbours differ in two or more, one knows at once that this is another place.
- No row of dead ends: two loops or more. A hunting ground has a middle from which wood, valley and nest can be visited in any order; a maze splits left and right at a hall and joins again. Shortcuts are darker than normal ways or lie behind a bend.
- Do not spread everything at once. Finish the one area that differs most from what exists, confirm the direction, then go on.

## Joining

- Outdoors, let the ground continue ([joining sections](field-routes.md)). Interiors lie at distant coordinates; a door darkens the screen and moves the hero. Change sky, fog and ambient light while it is dark.
- If the arrival point lies in the zone of the door back, one bounces forever. A door reacts again only after one has left it.
- When a painted door becomes an entrance, correct the height of the steps in the walking data and the collision that blocked it.

## Building an outdoor area

- List ways and places as ends, half width and height. The distance to the nearest way decides walkable area, colour of the ground, density of plants, place of trees and rocks and height of cliffs. Correct one way and all follow.
- Blend an old landscape into new terrain by the distance from its border. To remove old plants, drop them just before placing, without changing the order of the dice; the others stay where they were.
- Make cliffs of rock columns on cells one cannot walk on. If a way lies just north, keep the top at the height of that way + 0.3 m. The result is a cliff behind a low way with a high way on top.
- Keep ground and rock in front (towards the camera) below 0.42 m for each metre of distance from what has to be seen behind. A river was once completely hidden by a rise in front of it. Rivers and pools belong on the list of things not to hide.
- If the front of a rocky area is bleak, something with colour and motion in a low place (stream, lava, mist) does more than more rocks.
- Where kinds of area have different relief, blend them by weight. Switching by the nearest way makes a sheer step.
- Tall trees only where no way lies within 14 m to the north. A large tree in the middle of a place hid the hero on the way behind it.
- Let things ask an exchangeable function for the height of the ground. Pillars, statues, lamps and chests made for a dungeon then work outdoors too.
- Give each area its fog, sun and ambient light and blend over about 10 m. The same parts look like another place.
- Not the same flowers everywhere. One area belongs to the flowers, the others have few.
- Twigs and pebbles without collision help a wide way.

## Places to fight a large enemy

- For an enemy that runs in circles of about 12 m, places with half widths of 15 to 20 m (30 to 76 m across) worked, joined in a loop.
- The middle is free; landmarks, lamps and ruins stand at the edge, even the main sight.
- An empty floor gets bleak. Give the floor itself a sight: one large mosaic, cracks, glow from fissures, grass that thins out.
- A circle or rounded rectangle looks drawn. Add slow waves (about 5 m) to the distance from the way to get coves.
- Place things at the real edge, found by searching outward, not at the calculated radius. Keep exits free.

## Width of ways, resting place

- Half widths of 3 to 5 m felt too narrow: edges and things by the way left 3 to 4 m. Measure what is **really** free after hero, edge and things. With half widths of 4.6 to 6.5 m most ways reached 8 m.
- To measure: on the picture of the walkable area, take the width across the way every 0.5 m, and print the minimum and its place. There is usually a lantern or a pillar in it.
- After widening, things placed by coordinates stand on the way. Push them outward along the slope of the distance. Bridges, paving, gates and board walks often have a width of their own: list them and widen them too.
- End board walks and paving just inside a place, so that they do not cover its floor.
- The resting place has one centre of light (the fire), 3 m free around it, tents, kitchen and beds at the back edge, only low things in front. Draw the circles of collision on the plan before building and see that one gets through.
- It becomes cosy with rows of warm lamps, rugs and cloth, light in an open tent, and warm soil. On cold cracked ground no lamp helped. Keep steam thin; thick steam looks like cloth.

## Building a dungeon

- Cut rooms and corridors out of a grid of 1 m. Floor, walls and walking data come from the same plan, so look and collision agree.
- Walls in front hide the floor: a thing of height h hides about 2.1 h behind it. Keep the tops of walls and rocks below floor behind + 0.32 m + 0.44 m for each further cell. Low rims in front and high walls behind make it look like a cut model. Leave 7 cells or more between rooms, north to south.
- Outside the walls, darken over about three cells of rock instead of ending in black.
- Lamps are point lights handed to the shader. Their number is limited: take the nearest to the hero and fade a lamp before it drops out.
- If the hero's picture ignores lamps, do not lower ambient light, or the hero sinks. Darken the materials of floor and walls.
- Shafts of light drawn on quads have to fade near the camera. One once covered the whole screen.

## Map

- Make an outline of the walkable area from the walking data and have it painted over, by hand or by an image tool: "keep positions and outlines, only paint". Give it as the picture to edit, not as a reference; as a reference, places moved and connections changed.
- Expect it to be off by up to about 40 px at a width of 1658. Match some 60 landmarks and bend the picture with `map_warp.py`. That is quicker than drawing after drawing.
- Do not take the painted border for the truth. Find what can be reached from the start, put it into the alpha, darken the rest and draw a line between.
- Use one picture for the small and the full map. Marks: resting place, doors, boss, direction of the hero.

## Size of data

- Meshes saved as text took 263 MB for eight areas. A ScriptableObject with `[PreferBinarySerialization]` that holds the meshes as sub-assets is saved in binary. With normals in SNorm8, colours and UV in Float16 and 16 bit indices up to 65,000 vertices it was 81 MB and looked the same.
- One file per area, below 50 MB, is easier for Git.

## To check

- Walk every room with the real movement. Stills did not show a single rock in the entrance of a cave.
- First search a path on the grid, then walk it, staying 0.45 m inside the edge.
- One still per room with the normal camera. Does light or a wall of the next room cover the screen?
- Test walking and fighting in the areas that already existed.
