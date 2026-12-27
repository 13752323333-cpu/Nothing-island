"""Render orthographic hand and foot studies from the saved rig's real mesh."""
from math import sin,cos,radians
from pathlib import Path
import sys

import bmesh
import bpy
from mathutils import Vector as V, Matrix

sys.dont_write_bytecode = True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from traveler_studio import renderer,material,light,stage,palm_axes


def isolate(model,body,tag,hand):
    # Only the detail cameras need a cutaway at the wrist or calf. Work on
    # duplicates, preserving the uninterrupted surface in the player assets.
    part = body.copy()
    part.data = body.data.copy()
    model.objects.link(part)
    part.name = ('Palm' if hand else 'Instep')+tag
    part.hide_render = False
    names = ('Forearm','Hand','Thumb','Index','Middle','Ring','Little') if hand else (
        'Shin','Foot','Toes','Hallux','Second','Third','Fourth','Fifth')
    allowed = {g.index for g in body.vertex_groups if g.name.endswith(tag) and g.name.startswith(names)}
    assert len(allowed)==(16 if hand else 8)
    mesh = bmesh.new()
    mesh.from_mesh(part.data)
    weights = mesh.verts.layers.deform.active
    remove = [v for v in mesh.verts if not any(k in allowed for k in v[weights].keys())]
    bmesh.ops.delete(mesh,geom=remove,context='VERTS')
    assert len(mesh.verts)>900
    mesh.to_mesh(part.data)
    mesh.free()
    part.data.update()
    return part


def outline(part):
    clay,_ = material('Bone china',(.52,.51,.48))
    ink,_ = material('Graphite',(.012,.017,.018))
    part.data.materials.clear()
    part.data.materials.append(clay)
    part.data.materials.append(ink)
    for mod in part.modifiers:
        if mod.type=='SUBSURF':
            mod.show_render=False
    cage=part.modifiers.new('Cage','WIREFRAME')
    cage.use_replace = False
    cage.use_even_offset = False
    cage.material_offset = 1
    cage.thickness = .000228 if part.name.startswith('Palm') else .000298
    cage.offset = 1.
    cage.use_boundary = True


def study(path,draft,gpu):
    bpy.ops.wm.open_mainfile(filepath=str(path))
    scene = bpy.context.scene
    group = next(c for c in scene.collection.children if c.name.startswith('01 |'))
    rig = next(o for o in group.objects if o.type=='ARMATURE')
    body = next(o for o in group.objects if o.name.startswith('04 |'))
    for ob in scene.objects:
        if ob.type in ('MESH','CURVES','LIGHT'):
            ob.hide_render = True
    palm = isolate(group,body,'.L',True)
    back = isolate(group,body,'.R',True)
    foot = isolate(group,body,'.R',False)
    parts = (palm,back,foot)
    man = path.stem.startswith('Rowan')
    lens = bpy.data.cameras.new('Anatomy')
    lens.type='ORTHO'
    lens.sensor_fit='VERTICAL'
    lens.clip_start=.01
    camera = stage(scene,'Anatomy',lens,(0,0,0))
    scene.camera=camera
    lamps=[]
    def shoot(obj,title,origin,normal,up,h,aspect=.62,wire=False):
        for other in parts:
            other.hide_render = other!=obj
        z = normal.normalized()
        x = up.cross(z).normalized()
        y = z.cross(x).normalized()
        basis = Matrix([x,y,z]).transposed()
        camera.location = origin+z
        camera.rotation_euler = basis.to_euler()
        lens.ortho_scale = h
        lens.clip_end = 1.014 if title.startswith("Sole") else 10.
        for lamp in lamps:
            lamp.hide_render = True
        for nm,offset,c,p,size in (
            ('Window',(-.309,.181,.266),(1.,.874,.824),2.24,.165),
            ('Silk bounce',(.258,-.046,.226),(.9,.94,1.),.386,.317),
            ('Leaf edge',(.157,.257,-.199),(.96,1.,.984),1.99,.201)):
            pos = origin+basis@V(offset)
            lamps.append(light(scene,title+' '+nm,pos,c,p,size,origin))
        height = (820 if draft else 1840) if aspect<1.1 else (470 if draft else 1040)
        renderer(scene,gpu,int(height*aspect)//2*2,height,5 if draft else (16 if wire else 24))
        scene.view_settings.exposure=-.08
        scene.render.filepath=str(path.parent/(title+'.png'))
        bpy.ops.render.render(write_still=True)
    def hand(part,tag,title,wire=False):
        wrist = rig.data.bones['Hand'+tag].head_local
        _,fan,down = palm_axes(rig,tag)
        # Frame from the actual palm plane. Both the roll and the spread
        # differ between the two figures. Keep identical framing on the cage.
        across = down.cross(-fan).normalized()
        points = [v.co-wrist for v in part.data.vertices if (v.co-wrist).dot(down)>=0]
        span = [p.dot(across) for p in points]
        reach = max(p.dot(down) for p in points)
        h = max(reach*1.42, (max(span)-min(span))*1.84)
        center = wrist+across*((min(span)+max(span))*.5)+down*(reach-.422*h)
        shoot(part,title,center,-fan,down,h,.627,wire)
    fore = V((-sin(radians(6)),-cos(radians(6)),0))
    medial = V((cos(radians(6)),-sin(radians(6)),0))
    vertical = V((0,0,1))
    ankle = rig.data.bones['Foot.R'].head_local
    center = ankle+fore*(.041 if man else .038)
    center.z = .052
    for wire in (False,True):
        if wire:
            for part in parts:
                outline(part)
        suffix = 'Wire' if wire else ''
        hand(palm,'.L','Palm'+suffix,wire)
        hand(back,'.R','Dorsal'+suffix,wire)
        rise=vertical*.799+fore*.602
        shoot(foot,'Instep'+suffix,center-vertical*.009,rise,vertical,.247 if man else .234,.56,wire)
        # Camera faces the medial arch. The opposite foot is hidden.
        shoot(foot,'Arch'+suffix,center+vertical*.003,medial+vertical*.096,vertical,.14 if man else .133,1.628,wire)
        shoot(foot,'Sole'+suffix,center,-vertical,medial,.117 if man else .11,1.954,wire)
        shoot(foot,'FootTurn'+suffix,center,fore*.71+medial*.53+vertical*.427,
              vertical,.217 if man else .209,.906,wire)


if __name__=='__main__':
    args = sys.argv[sys.argv.index('--')+1:]
    for path in args:
        if not path.startswith('--'):
            study(Path(path).resolve(),'--draft' in args,'--optix' in args)
