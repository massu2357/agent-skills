"""Run in an isolated Blender background process. See references/geology.md."""
import bpy, bmesh, json, math, random, sys
from pathlib import Path
from mathutils import Vector

args=sys.argv[sys.argv.index("--")+1:]
root=Path(args[0]).resolve()
root.mkdir(exist_ok=True,parents=True)
dest,source=root/"Quarry.json",root/"Quarry.blend"
if dest.exists() or source.exists():
    raise FileExistsError("Use a fresh output directory")
texture=Path(args[1]).resolve() if len(args)>1 else Path(__file__).resolve().parents[1]/"package/com.hd2dfield.kit/Art/Nature/QuarryLichen.png"
# Contact polygons in x, y. Rock pieces may retreat from, never exceed, this rim.
bases = {
 "Shelf":[(-1,-.52),(.55,-.93),(1,.05),(.61,.68),(-.85,.95)],
 "Split":[(-1,-.22),(-.48,-.94),(.95,-.45),(.7,.81),(-.27,.96)],
 "Shale":[(-1,-.94),(.81,-.56),(1,.34),(.26,.85),(-.93,.42)],
 "Spine":[(-.89,-.92),(.44,-.72),(1,-.13),(.18,.98),(-.76,.49)],
 "Block":[(-.92,-.4),(.32,-1),(.86,-.76),(.98,.73),(-.63,.87)],
 "Talus":[(-1,.1),(-.43,-.88),(.72,-.66),(1,.33),(-.53,.85)]
}
# Each fault splits one existing piece: index, plane normal xy, distance,
# two tilt components per cap and its height (relative to local centroid).
designs = {
 "ShelfA": ([(0,.32,1,-.34),(0,1,.13,.57)],[(.51,-.21,.12),(.18,.06,.06),(.24,-.1,-.09)]),
 "ShelfB": ([(0,-.22,1,-.18),(1,1,.33,-.18),(0,1,-.1,-.66)],[(.34,.08,.08),(.21,-.12,.08),(.12,.05,0),(.48,.08,.14)]),
 "SplitA": ([(0,1,-.38,-.17),(0,.2,1,-.42)],[(.68,-.38,.12),(.9,.32,.31),(.19,.1,.1)]),
 "SplitB": ([(0,.67,.79,.09)],[(.95,.26,-.39),(.48,-.29,.23)]),
 "ShaleA": ([(0,.14,1,-.41),(0,.2,1,-.09),(0,.12,1,.31)],[(.61,-.18,-.08),(.14,-.03,0),(.29,-.09,.04),(.44,-.12,.05)]),
 "ShaleB": ([(0,1,.28,-.49),(0,.29,1,-.26),(0,.21,1,.09),(1,-.1,1,-.2)],[(.56,.21,.16),(.31,-.06,.12),(.19,.05,.09),(.36,.17,.16),(.15,0,.03)]),
 "SpineA": ([(0,1,.22,-.43),(0,-1,.4,-.41),(0,-.18,1,-.42),(1,.2,1,-.31)],[(.91,-.39,.28),(.6,.42,.18),(.41,-.19,.04),(.21,-.09,.12),(.18,.04,0)]),
 "SpineB": ([(0,.77,1,-.31),(0,1,-.28,.31),(2,.2,1,.28)],[(.45,-.21,.24),(.31,.23,.08),(.82,.26,.21),(.66,.16,-.24)]),
 "BlockA": ([],[(.78,-.29,.14)]),
 "BlockB": ([(0,-1,.23,-.61),(0,.66,1,-.74)],[(.72,.31,.19),(.27,-.23,.16),(.17,.12,.12)]),
 "TalusA": ([(0,.62,1,-.24),(0,1,-.4,.02),(1,1,.07,-.34),(0,.23,1,.41),(2,.55,1,.4)],[(.41,-.25,.16),(.17,.06,.16),(.51,.24,-.17),(.26,.12,-.14),(.28,-.11,.04),(.2,0,.09)]),
 "TalusB": ([(0,1,.1,-.35),(0,1,-.2,.29),(0,-.25,1,-.02),(2,.13,1,.17),(1,-.2,1,.15)],[(.63,.17,-.14),(.27,.05,.15),(.38,-.12,.12),(.33,.09,.12),(.18,.04,.08),(.46,.17,-.24)])
}

def split(poly, axis, c):
    out=[]
    for a,b in zip(poly,poly[1:]+poly[:1]):
        u,v=axis.dot(a)-c,axis.dot(b)-c
        if u>=0: out.append(a)
        if u*v<0: out.append(a.lerp(b,u/(u-v)))
    assert len(out)>=3
    return out

def sculpt(poly, cap, rng):
    # A pitched ridge, two offset shoulders and isolated chipped lips.
    # Hull construction keeps every layer watertight even on a thin splinter.
    bm=bmesh.new()
    h,slope,rake=cap
    center=sum(poly,Vector((0,0)))/len(poly)
    ridge=center.lerp(rng.choice(poly),.31)
    def point(p,z): bm.verts.new((p.x,p.y,z))
    for a,b in zip(poly,poly[1:]+poly[:1]):
        point(a,-.52)
        point(a,.084)
        for p in (a,a.lerp(b,rng.uniform(.23,.78))):
            shoulder=p.lerp(ridge,rng.uniform(.06,.21))
            crown=p.lerp(ridge,rng.uniform(.23,.55))
            z=max(.115,h+(crown.x-center.x)*slope+(crown.y-center.y)*rake)
            point(shoulder,min(h,max(.093,z*rng.uniform(.46,.85))))
            point(crown,min(h*1.12,z*rng.uniform(.86,1.06)))
    point(ridge,h*rng.uniform(1.02,1.11))
    bmesh.ops.convex_hull(bm,input=list(bm.verts),use_existing_faces=False)
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS')
    bm.normal_update()
    edges=[e for e in bm.edges if min(v.co.z for v in e.verts)>.09 and e.calc_face_angle(0)>.52 and e.calc_length()>.16]
    if edges:
        uncut=bm.copy()
        bmesh.ops.bevel(bm,geom=edges,offset=min(.032,h*.064),segments=1,affect='EDGES',clamp_overlap=True)
        # Extremely short joints can cause a bevel mitre to overshoot the
        # silhouette. Retain a clean sharp edge on those individual fragments.
        if any((b-a).cross(v.co.xy-a)<-1e-5 for a,b in zip(poly,poly[1:]+poly[:1]) for v in bm.verts):
            bm.free()
            bm=uncut
        else:
            uncut.free()
    bmesh.ops.triangulate(bm,faces=list(bm.faces))
    bm.normal_update()
    assert all(e.is_manifold for e in bm.edges)
    return bm

def build():
    if not bpy.app.background or bpy.data.filepath:
        raise RuntimeError("Use an isolated factory-startup background Blender")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.name="HD2D | Quarry"
    mat=bpy.data.materials.new("Lichen")
    if not mat.node_tree: mat.use_nodes=True
    tree=mat.node_tree
    tex=tree.nodes.new("ShaderNodeTexImage")
    tex.image=bpy.data.images.load(str(texture))
    tex.image.pack()
    tex.projection="BOX"
    tex.interpolation="Closest"
    coords=tree.nodes.new("ShaderNodeTexCoord")
    bsdf=next(n for n in tree.nodes if n.type=="BSDF_PRINCIPLED")
    tree.links.new(coords.outputs["Generated"],tex.inputs["Vector"])
    tree.links.new(tex.outputs["Color"],bsdf.inputs["Base Color"])
    tex.location=(-440,260)
    coords.location=(-680,260)
    data=[]
    for index,(name,(cuts,caps)) in enumerate(designs.items()):
        rim=bases[name[:-1]]
        pieces=[list(map(Vector,rim))]
        rng=random.Random(20261213+index)
        for i,x,y,d in cuts:
            axis=Vector((x,y)).normalized()
            p=pieces[i]
            gap=rng.uniform(.009,.026)
            pieces[i]=split(p,axis,d+gap)
            pieces.append(split(p,-axis,gap-d))
        mesh=bpy.data.meshes.new(name)
        merged=bmesh.new()
        for poly,cap in zip(pieces,caps,strict=True):
            bm=sculpt(poly,cap,rng)
            mapping={v:merged.verts.new(v.co) for v in bm.verts}
            for f in bm.faces: merged.faces.new([mapping[v] for v in f.verts])
            bm.free()
        merged.to_mesh(mesh)
        merged.free()
        mesh.update()
        mesh.materials.append(mat)
        obj=bpy.data.objects.new(name,mesh)
        scene.collection.objects.link(obj)
        obj.location=((index%4-1.5)*2.55,(index//4-1)*2.55,0)
        data.append(dict(name=name,outline=[v for p in rim for v in p],
                         xyz=[round(x,6) for v in mesh.vertices for x in v.co],
                         triangles=[i for f in mesh.polygons for i in f.vertices]))
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(source),compress=True)
    dest.write_text(json.dumps(dict(models=data),separators=(',',':')))
    print([(m['name'],len(m['triangles'])//3) for m in data])
build()
