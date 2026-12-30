# Rocks and banks

## Shape first

1. Draw the large bends of the bank and its layers: where bedrock shows, where clefts run, where fallen stones gather and where there are none. A bank is one mesh from top to side. Do not hide it behind evenly spaced rocks.
2. [quarry.py](../scripts/quarry.py) for Blender makes six families with two shapes each: ledge, cleft, thin layers, ridge, block, rubble. It varies outline, pieces, faults and slope of the top. Compare silhouettes in one colour, and vary height, long axis and how deep they sit.
3. Twelve shapes are in `Art/Nature/Quarry.json` of the kit. For more, run at the root of this skill, with an empty output folder. The last argument is optional; without it the rock of the kit is used.

```sh
blender --background --factory-startup --python-exit-code 1 --python scripts/quarry.py -- /tmp/new-quarry /absolute/path/stone.png
```

4. Load it with `JsonUtility.FromJson` into [QuarryLibrary](../package/com.hd2dfield.kit/Runtime/QuarryLibrary.cs). `Model.Build` scales horizontal radius X, height, horizontal radius Z. Axes and winding are already turned for Unity. Keep the flat normals and UV2 (brightness, mineral layer). `HD2D/Nature/Basalt` takes a seamless rock of 128x128 in `_Map` (Point, Repeat), 4 m wide from three sides; `_WaterLevel` only at water. Combine drawing by material and section, but keep single shapes for collision.

If vertical seams line up on a cliff, blend front and side projection by the smooth normal and vary the upper outline.

## Joining with the ground

- Turn, scale and move the `outline` like the rock. [FieldContact.Overlap](../package/com.hd2dfield.kit/Runtime/FieldContact.cs) tests a simple polygon against a circle. Keep plants out, including width of leaves and largest sway. Bake the dark foot into vertex colour A of the ground from the same outline. On slopes, see that the underside does not show from below.
- To walk on low rocks, split connected pieces by the shared vertices of the JSON, not by the doubled ones for drawing. Compare all vertices of a piece with the ground below. High pieces block with their base; for low ones take the height from `FieldContact.Support`. Radius of the body, highest step, support on both sides of a gap and slope are decided by the game.
- An example: steps up to 30 cm, gaps with 5.5 cm of support on each side. Everybody who walks uses the same surface. The camera should not bob over every rock.
