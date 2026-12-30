# Joining sections, testing from both sides

The same test serves for passages and bridges inside a field.

## Joining (stage 6)

- On the map, lay ends of both sides, floor heights, inner side of the railings and radius of the hero over each other. If a bridge and the way under it share XZ, choose the floor by the height one came in at. Low door steps belong to the walkable height; block from the wall on. Walk edges, both sides of houses and stairs in both directions.
- From whichever side one starts, terrain, collision, steps, routes of people with their circles, circling birds and see-through objects have to be placed on the same basis. Do not apply the parent's shift and a correction in world space both. If arrays of collision are appended, shift the indices that moving people use.
- In a seamless join, keep one player and one camera; no second hero, sun or water. Surface and sea bed cover both sides, foam and rings stay with each shore. If the neighbour is a copy or a prefab, write down how to update it.
- Take stills of the bridge from both entrances and compare light, fog, sea and contact. A button that jumps there does not test the walk.

## Walking there and back (stage 7)

[walk_route.cs](../scripts/walk_route.cs) is for `HD2DHero` and `DioramaCamera`. Use a Play without autosave and rewards, and keep hands off the controls. It restores input, position and camera, but not time or people.

```sh
checkdir=$(mktemp -d)
cp "$SKILL/scripts/walk_route.cs" "$checkdir/walk_route.cs"
# Write the real waypoints into route in the copy. Then, in Play:
unity command script eval --caller plugin --skill hd2d-field --project-path "$UNITY_PROJECT" --code "$(cat "$checkdir/walk_route.cs")" --timeout 90 --result-only
```

1. As it is, it walks 1 m to the right and runs back. For a real route put start, bends, ends and middle of the bridge and goal in order, as (x, **height of the floor**, z). Choose the radius from the movement in a frame and the tightest bend. Split what takes longer than 75 s.
2. For another controller, change only the part marked "Controller adapter" in the copy. Its functions drive the character with the real collision, say if a point is supported, and let go. Do not run it on top of the normal Update, and do not write positions directly.
3. Record `ok`, `visits` both ways and `failure`. `invalid`: floor does not match. `offscreen`: the focus height left the view. `wrongFloor`: a waypoint reached at another height. Only the middle of the feet is tested; the whole circle, slanting pushes, falling from railings and things in front need their own look. Since the way back is run, start from the other side too.
4. Leave people moving. If it stops, note place and goal. A start on blocked ground or without contact is no success. Measure speed in another, normal Play.

Test the tool: with a goal height 1 m off it has to fail with `wrongFloor=1`.
