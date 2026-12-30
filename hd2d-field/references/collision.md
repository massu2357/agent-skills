# Collision and moving along walls

Follow the way of moving the game already has. Block at the visible foot of a thing; do not block grass, low bushes or the space under a bridge. Stairs may look one way and be walked on as a slope. Where paths lie above each other, see [routes by height](field-routes.md).

## The way of the kit

- Buildings and fences are boxes, barrels and trunks circles, rocks their [outline on the ground](geology.md). Moving things update their circle. Compare the distance to the centre with the radius of the body. Testing eight points around it makes round things bumpy, and one gets caught.
- [SlideMove.Move](../package/com.hd2dfield.kit/Runtime/SlideMove.cs) goes up to the contact, removes the part of the rest that points into the wall and goes on along it (`keepSpeed` 0.35). Trying X and Z apart sticks on slants and circles.
- For circles and boxes get the normal from the shape (`AddCircleNormal`, `AddBoxNormal`). Estimate it from the surroundings only at steps and shores. A few degrees off can point into the circle.

## Edges of a walkable grid

Flags on a grid of 1 m make a slanting edge a staircase, and even SlideMove stops at its corners: 37% of the tries in one field. Rebuilding the edge at the end of the bake helped, without changing the kit:

1. Refine the flags to 0.25 m, blur them (sigma 0.5 m) and turn them into a distance to the edge. Straight walls stay, stairs become slopes.
2. Combine this with the distance to things, draw a line at a margin of 0.3 m, and set circles along it, each as large as fits without reaching the other side.
3. Extend the flags beyond the circles, so that only circles decide about the edge.

Stops away from head-on contact fell from 15% to 6%, nearly all of them at the bottom of a hollow. Compare the area reachable from the start and the area outside before and after. Everything that reads only the flags (path search, enemies) has to look at the circles too.

### Trembling against a wall

With a fixed share of speed along the wall, pushing almost head-on flips the direction every frame. The template has `WallGlide` for this:

- the nearer to head-on, the slower: stop below a slant of .10, full speed at .42;
- before stopping, look for a free way within 1 m to the side and go around in one direction, or stop quietly;
- blend starting and stopping over about 0.045 s.

At the same 38 places, sharp reversals went from 193 to 3 and changes of direction from 220 to 29.

## Tests

Use real input. At contact head-on, slanting and at corners, record the distance to the wall, movement along it and the reason for a stop. Tries without contact do not count. If one sticks, follow position, normal and blocker frame by frame.

- Walls, corners, trees, fences, cliffs: ten places or more, 45 degrees, one second. No sinking in, no sudden stop.
- 5 cm off the centre of a circle one goes around it. Head-on at a flat wall, or in a hollow between things, one stops. That is intended; getting caught is not.
