# Decide the kind of water first

Seven things to choose from: colour by depth and how far one sees the bed, reflection, direction of waves, glitter, net of light in the shallows, foam and rings at contact, direction of the current. Do not carry sea waves, a number of white points or a sky colour inland.

| Water | Settle first |
|---|---|
| Sea | wind, far waves and near surf, reflection towards the horizon |
| Lake | how much of the far bank is mirrored, the shore the wind drives to. No fast current |
| Pond | depth at which the bed shows, reeds at the edge, where it stays calm |
| Stream | source, section, direction; shallows and pools, where stones part the water and it closes again |
| Fall | channel above, edge, where it lands, outlet: join them in a section drawing and a slanting view |

Shape banks and falls by the [rules of density](density.md#rules-by-thing). A straight bank and a fall like one square sheet look artificial however good the water is.

A pale green band at a sea shore is the slope showing through. Run a vertical wall below the surface, with a dark reflection and foam. When waves in several directions overlap, their glitter must not blink everywhere.

## Mirror of a calm lake

`MirrorWater.cs`, `Mere.shader` and `Image.shader` of the template do this; it is not in the kit. Seen from 25 degrees down.

- Register only what is to be mirrored, flip the camera matrix at the surface and draw into a small picture; the water reads it at the same screen position. No second camera, no shadows, no lights. Trees beyond the upper edge are mirrored too.
- With no sky in view, moon and trees can appear in the mirror.
- Do not draw distant things like the moon; compute them on the surface from the reflected direction. They stay in place while one walks.
- Distort strongly up and down, little sideways. Few white points and lines; many look like rain.
- Draw the surface opaque and put the walking height just below it: only the soles sink in. Rings show the contact.
- At 1280x720 it cost 0 to 0.3 ms in the Editor on a Mac. Not measured on a phone.

## A stream

Use [StreamBed.cs](../package/com.hd2dfield.kit/Runtime/StreamBed.cs) with [Stream.shader](../package/com.hd2dfield.kit/Shaders/Stream.shader), URP opaque and depth texture, perspective camera. Reflection of the far bank and refraction come from what is on screen; things outside it and transparent things are not mirrored correctly. Refer to the shader from a saved material so that it stays in the build.

- For level stretches that run across: +X is downstream, +Z the far bank, identity transform. A river along Z or a bend needs distance and tangent of its centre line; turning the object is not enough.
- `StreamBed.Build(start,end,level,nx,nz,center,halfWidth,ground,stones)`: range of X, level, divisions, and functions for centre Z, half width and bed. The ground has to cross the level at the edge and hide a margin of 30 cm. Divide finely enough for a few vertices in the radius of a stone. Neighbouring stretches share their section and the stones that affect both.
- `Stone(x,offset,width,depth)`: centre X, distance from the course in Z, radius along and across. Bake after the last placement of rocks and piers; turned rocks use their projected radius. Build again when one moves. With no stones pass an empty array. The wake is only painted, not simulated.
- Vertex colour: R shift of the current (128 neutral), G wake, B foam at contact, A depth. UV0 grid, UV2 distance from the eddy, UV3 centre Z and half width. Do not overwrite them with lightmap UV.
- `HD2D/Nature/Cascade`, pass Brook, queue 3008. Shallow and deep colours from the goal picture. Fewer glints in shade and on foam. Does foam stay where a pier was removed? Look against the light, in shade and from the other bank.
- A fall has its own mesh and material: Source above (V 0 at the edge, +Z upstream), Fall (V 0 top, 1 bottom, width along X), Spray, Rings (`_Pool.xy` landing point, `zw` one over the radii). Source and Fall share an edge. Build a cliff behind and a pool below, and see that no rock hangs in the water. NatureProbe has no fall.
