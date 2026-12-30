# Terrain and layout

Measure the camera, terrain and size of people of the work first.

## Density and height (stage 4)

What to place in which order: [density](density.md). This is about the plan.

- Place landmarks, middle sights and details in groups, with quiet ground and ways between. Adjust by where landmarks can be seen, time between sights and length without change. An example for a wide field: 3 to 13 sections, a sight every 10 to 15 s of walking, a discovery such as a side path every 20 to 30 s.
- Join sections through valleys, rivers, edges of woods, ridges or mist. If it looks like a row of square rooms, bend the borders. On flat land, overlap and shadows show distance.
- If height is the subject, turn cliffs to the camera and change the view with slopes, ledges, stairs, and paths over and under a bridge. Compare a map coloured by height with the view from above and the landmark from below. Three levels 1 to 4 m apart, slopes up to 0.16, are an example.
- Natural ridges have no straight joins: points, clefts, fallen rock, hanging grass. If repeats show, mix parts with different outlines (five or more).

## Routes and sight

- Mark entrance, goal, forks, joins, turns and heights. Without decoration, does the route still offer other choices and views than the last field? A mining town splits up and down and joins; a wood turns back on the far bank; a capital goes through a gate to a high garden.
- Take stills with the normal camera at entrance, bends, far bank and way back. Can one read the feet of the hero and the next direction together? Move large things from the front to the side or the back, and fill the gap with flowers and shade. Do not stack large trees for density.
- When something in front hides the hero, use placement and see-through together. If only buildings become transparent, trees and stalls have to be placed well. Apply it only to the renderers of the building one is behind, so that others with the same material do not change. Compare in front, behind, and just after.

## Sides, scale, contact (stage 5)

| Symptom | What to look at |
|---|---|
| Rich in front, thin from the side | See roof, eaves, thickness of walls, depth of windows and joints from the front and both sides. Build four faces and a roof. On rounded things, carry the pattern around. The slanting view is for diagnosis; the game camera decides |
| Stretched picture, rough details | Size of the file, size after import, UV and real size, scale with all parents, in this order. Scale single pictures equally; change the number of tiles, not their proportions. If NPOT files are rounded, set Non-Power of 2 to None |
| Thin lines flicker far away | Point is the default for dots. Compare mip maps only on the dense surface concerned. Do not change the filter of everything |
| Trees look alike | Different crowns, lean and gaps. In one wood eight different trees were used once each. Another width is not another tree |
| Angular cliffs, floating things | Treat relief of the ridge, joins of faces, and rubble and plants at the foot apart. Compare corners, pillars and roots with the walking height. Move what straddles a step, or give it a base. Do not sink doors and stairs |

## People and animals

- Put people and animals beside the hero under one camera and match height, eye level, soles and outline. Keep the [approved density](art-direction.md#art-and-scale-stage-3) and match heights in the world.
- For motion made of parts: legs swing from the hip in turn by the distance really covered; contact, push and return have different speeds; the opposite arm swings, sleeves follow a little late; head and body keep their shape.
- Look at moving, turning, pushing against a wall and stopping in consecutive frames. Sliding is the movement of a sole on the ground. Search for a flickering hip, double sleeves and both feet in the air while walking.
- Move the collision of people together with their picture. Try blocking them: do they stop, turn and start again without sliding, and does the passage not stay blocked?

## Changing one part

- At normal size, compare where the subject lies on sunny ground, in shade and in dense plants. If outline or feet get lost, adjust light, dark and density of the background there. Size and colours of the hero follow the approved art.
- Separate the dice of each thing, or restore their state, so that a change in the number of blades does not move flowers and rocks. Compare hashes of the data that should be unchanged. In one case grass went from 32,800 to 36,080 spots while flowers, heights and walking data stayed identical.
