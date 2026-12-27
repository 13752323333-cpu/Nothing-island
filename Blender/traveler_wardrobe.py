"""Tailor independent fitted surfaces, bake their atlas together and split by slot."""
from math import cos, sin
import bmesh
import numpy as np

import muguet as m
from muguet import unit, lin, mix, ease_span as ease
from traveler_body import design, CLOTH

SLOTS = ('04 | Body', '06 | Top', '07 | Bottom')


def fit(body):
    # Work on the final fitted surface so both garments keep an exact match
    # to the underlying articulation, even when body proportions change.
    base = body.base
    mesh = base.o.data
    for slot,faces in body.panels.items():
        if not faces:
            continue
        part = m.Part(3,'Leaf shirt' if slot==1 else 'Folded shorts')
        part.wardrobe = slot
        part.shell = .68
        part.influences = []
        ids = sorted({i for f in faces for i in f})
        index = {v:i for i,v in enumerate(ids)}
        for i in ids:
            v = mesh.vertices[i]
            p = design(v.co)
            x,y,z = p
            az = np.arctan2(x,632-y)
            if slot==1:
                sleeve = i in body.arms
                roll = ease((z-434)/19) if sleeve else 0.
                height = 1.85+(.84 if body.male else 0.)+roll*2.45
                col = lin('fff7e3' if body.male else 'fff9eb')*(.963+.035*cos(9*az-.007*z))
                col = mix(col,lin('acbe87'),roll)
            else:
                # Keep the two inside seams apart while giving the outside
                # and folded cuff a softer, roomier silhouette.
                line = ease((abs(x)-2)/25)
                leg = ease((z-643)/61)
                roll = ease((z-721)/11)
                ripples = cos(13*az+z*.012)+.6*sin(21*az-z*.038)
                height = (1.16+line*2.17+leg*(4.6+1.3*ripples)*line)*(1.-.21*roll)
                height += .82*ease((y-638)/14)*ease((18-abs(x))/12)
                col = mix(body.sage*(.965+.042*ripples),lin('c3d498'),.92*roll)
            point = v.co+v.normal*(height*unit)
            if slot==2:
                # Ease the rear seam over the two triangles where the
                # fabric changes direction between hip and leg. A normal
                # offset alone can cut across the diagonal of that fold.
                seat = ease((y-644)/17)*ease((31-abs(x))/17)
                point.y += unit*2.6*seat*m.G(z-638,28)
            part.pt(design(point),col,CLOTH)
            part.influences.append(base.influences[i])
        part.fs = [tuple(index[i] for i in f) for f in faces]
        part.seams = [(index[a],index[b]) for a,b in base.seams if a in index and b in index]
        part.build()
    # Carry the slot through the temporary join, UV unwrap and bake. Index
    # ranges would not survive the seam and hem operations.
    for part in m.B[3]:
        data = part.o.data
        slot = data.attributes.new('Wardrobe slot','INT','POINT')
        values = np.full(len(data.vertices),getattr(part,'wardrobe',0),dtype=np.int32)
        slot.data.foreach_set('value',values)


def split(combined):
    # No borders are cut: each component belongs to exactly one garment.
    count = len(combined.data.polygons)
    items = []
    for number,name in enumerate(SLOTS):
        ob = combined if number==0 else combined.copy()
        if number:
            ob.data = combined.data.copy()
            m.game.objects.link(ob)
        ob.name = name
        ob.data.name = name
        items.append(ob)
    for number,ob in enumerate(items):
        graph = bmesh.new()
        graph.from_mesh(ob.data)
        layer = graph.verts.layers.int['Wardrobe slot']
        assert all(e.verts[0][layer]==e.verts[1][layer] for e in graph.edges)
        remove = [v for v in graph.verts if v[layer]!=number]
        bmesh.ops.delete(graph,geom=remove,context='VERTS')
        assert len(graph.faces)>150,ob.name
        graph.to_mesh(ob.data)
        graph.free()
        ob.data.update()
        print('WARDROBE',ob.name,len(ob.data.polygons)*2,flush=True)
    assert sum(len(ob.data.polygons) for ob in items)==count
    return items[1:]
