# Buildings and props

## Shapes the camera sees

- See which of front, roof and side are visible at the real view. Replace grey boxes before the end. Houses and towers that need depth get walls, roof, eaves, openings or cylinders, with a picture on each face.
- With gables, a ridge across the screen works well. Doors, windows, chimneys, awnings, signs and flower boxes in other combinations (five parts or more) avoid rows of equal houses.
- A boat painted flat on the water looks like paper. Build hull, inside, rim, bench and oars, with UV so that the pattern does not swim, and let the solid cast the shadow.
- Tombs, gravestones and trees as single pictures were called cardboard even from the battle camera. Chamfered stone, a door set back, pillars that stand out and ground in steps helped, with the sun on the front from the left. Thin things such as gravestones also work as a pixel art outline about 30 cm thick.
- Roof tiles large, with little difference between them. Ridge and eaves draw the shape. Outlines and beams dark brown, not black. Two or three signs of life for a house: flowers, a sign, an open shutter, a light ([density](density.md)).

## Faces and contact

- Walls and roofs: a seamless square from the front. Doors and signs: one picture straight from the front or the side. Props: front, side and back one by one; barrels wrap their side. All in the [density and colours](art-direction.md#art-and-scale-stage-3) of the work, [by count](dots.md) or by hand.
- Check thickness and UV in a [slanting view](field-craft.md#sides-scale-contact-stage-5), and foot of walls and stairs. If wall and ground meet like a cut, add the [band of shade](../scripts/foot_shade.py) and grass or moss. Sink bases a little; do not block the entrance.
- If one can go behind a house, let the border of walking follow the visible foot. Limit `_Peek` to that building, not to trees, props or others with the same material.
