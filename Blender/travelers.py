"""Muguet and Rowan | generate one full figure per clean Blender process.

blender -b --factory-startup -t 10 --python-exit-code 1 -P Blender/travelers.py -- Build/Travelers/Muguet [--male] [--draft | --final] [--optix]
"""
import sys
from pathlib import Path
from math import sin, cos, radians, tau

import bpy
from mathutils import Vector as V

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
import muguet as m
from traveler_body import Body, SOLE as GROUND, design, scale_body, torso_weights
from muguet import vec, unit, lin, args, scene, out, final, B
from traveler_style import tailor
from traveler_portrait import refine
from traveler_rig import bind, assign, translate
from traveler_wings import Wings
import traveler_wardrobe as wardrobe
import traveler_drape as drape

male = '--male' in args
draft = '--draft' in args
name = 'Rowan' if male else 'Muguet'
tag = name + '-Full'
if draft and final:
    raise ValueError('Choose either --draft or --final')


def sculpt():
    # The portrait's cape and shirt stop at the shoulders. Only the hairpin and
    # the small ribbon on the plait carry through to the complete figure.
    keep = ('Bent stem','Pollen','Lily lance','Convallaria','Knot')
    B[3][:] = [p for p in B[3] if p.name in keep[:4] or (not male and (p.name=='Knot' or p.name.startswith('Silk bow')))]
    if male:
        from traveler_style import rowan
        rowan()
    else:
        from traveler_style import silver_breeze
        silver_breeze()
    refine(male)
    first = len(B[3])
    body = Body(male)
    tailor(body)
    for part in B[3][first:]:
        if not (hasattr(part,'influences') or hasattr(part,'follows')):
            part.influences = [torso_weights(design(p).z) for p in part.v]
        if not getattr(part,'finished',False):
            limb = part.name=='Pearl nail'
            part.v = [vec(scale_body(design(p),limb or (part is body.base and i in body.arms)))
                      for i,p in enumerate(part.v)]
    body.shoulder_weights()
    m.game.name = '01 | '+name+' • Character'
    m.studio.name = '02 | Studio'
    m.build()
    body.seat_nails()
    body.detail_guides()
    wardrobe.fit(body)
    assign(body)
    m.low = m.finish_mesh()
    m.low[0].name = '01 | Face'
    m.low[3].name = '04 | Body'
    if not draft:
        m.high = m.prepare_sculpt(checkpoint=False)
        body.polish(m.high[3].data)
        m.bake(mantle_size=4096,checkpoint=False)
    skin_finish()
    m.prepare_pose()
    m.low[0].vertex_groups.clear()
    for o in m.low[:2]:
        g = o.vertex_groups.get('Head') or o.vertex_groups.new(name='Head')
        g.add(list(range(len(o.data.vertices))), 1., 'REPLACE')
    for o in m.low:
        missing = [v.index for v in o.data.vertices if not v.groups]
        assert not missing, (o.name, len(missing))
    m.low[3].modifiers.new('Tailoring', 'SUBSURF').levels = 1
    m.low[3].modifiers[-1].render_levels = 1
    m.low[3].modifiers[-1].uv_smooth = 'NONE'
    wings = Wings(male,not draft)
    m.low.append(wings.obj)
    m.low.extend(wardrobe.split(m.low[3]))
    rig = bind(body, tag)
    translate(rig)
    drape.bind(m.low,rig,male)
    return rig


def skin_finish():
    # A single baked atlas can serve the connected base and both independent
    # garment slots. Only the skin on the base receives subsurface scattering.
    tr = m.mats[3].node_tree
    bs = tr.nodes.get('Principled BSDF')
    skin = m.node(tr,'Attribute',-716,-2160)
    skin.attribute_name = 'Skin region'
    weight = m.node(tr,'Math',-470,-2160)
    weight.operation = 'MULTIPLY'
    weight.inputs[1].default_value = .278
    tr.links.new(skin.outputs['Fac'],weight.inputs[0])
    tr.links.new(weight.outputs[0],bs.inputs['Subsurface Weight'])
    bs.inputs['Subsurface Radius'].default_value=(1.24,.524,.342)
    bs.inputs['Subsurface Scale'].default_value=.0094
    sheer = m.node(tr,'Math',-470,-2350)
    sheer.operation='MULTIPLY_ADD'
    sheer.inputs[1].default_value = -.172
    sheer.inputs[2].default_value = .19
    tr.links.new(skin.outputs['Fac'],sheer.inputs[0])
    tr.links.new(sheer.outputs[0],bs.inputs['Sheen Weight'])


def world(p):
    return vec(p) + V((0,0,(GROUND-473)*unit))


def studio():
    # The small lights near the eyes retain the portrait's facial modeling.
    for o in m.studio.objects:
        if o.type in ('LIGHT','CAMERA'):
            o.location.z += (GROUND-473)*unit
        if o.type == 'LIGHT' and not o.name.startswith('Rose ear'):
            o.data.energy *= .79
    for lamp,p,r,e,col,target in [
        ('Window', (-542,-114,303),560,10.3,(1,.904,.818),(0,634,702)),
        ('Linen bounce',(451,57,847),479,6.7,(1,.831,.73),(0,623,780)),
        ('Fern rim',(389,1052,337),319,12.4,(.76,.893,1),(0,611,670)),
        ('Foot fill',(-180,203,975),253,1.76,(1,.88,.791),(0,607,1060))]:
        m.light(lamp,p,r,e,col)
        obj = bpy.data.objects[lamp]
        obj.location = world(p)
        obj.rotation_euler = (world(target)-obj.location).to_track_quat('-Z','Y').to_euler()
    # Discreet circular plinth at sole level, never part of the exported mesh.
    mat = bpy.data.materials.new('Slate')
    mat.use_nodes = True
    bs = mat.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value = (*lin('586460'),1.)
    bs.inputs['Roughness'].default_value = .77
    v,f = [],[]
    for r,d in ((235,0),(239,1),(240,3),(240,8),(239,9),(236,11)):
        for j in range(112):
            a = tau*j/112
            v.append(world((r*sin(a),632-r*cos(a),GROUND+d)))
    f.append(list(range(112)))
    for i in range(5):
        for j in range(112):
            a,b = i*112+j, i*112+(j+1)%112
            f.append((a,a+112,b+112,b))
    mesh = bpy.data.meshes.new('Dais')
    mesh.from_pydata(v, [], f)
    mesh.update()
    o = m.obj('Plinth • studio only',mesh)
    o.data.materials.append(mat)
    for p in mesh.polygons:
        p.use_smooth = p.index > 0
    cameras = {}
    def view(label, angle, elevation, target, height, ratio):
        data = bpy.data.cameras.new(label)
        data.type = 'ORTHO'
        data.sensor_fit = 'VERTICAL'
        data.ortho_scale = height*unit
        data.clip_start = .01
        theta, phi = radians(angle), radians(elevation)
        c = m.obj(label,data)
        c.location = world(target)+3*V((sin(theta)*cos(phi),-cos(theta)*cos(phi),sin(phi)))
        c.rotation_euler = (world(target)-c.location).to_track_quat('-Z','Y').to_euler()
        cameras[label] = (c,ratio)
    h = GROUND-46
    cz = (GROUND+119)*.5
    view('FullFront',0,2,(0,632,cz),h,728/h)
    view('FullTurn',22,2.6,(0,831,cz+5),h,756/h)
    view('FullProfile',90,1,(0,773,cz-3),h,695/h)
    view('FullBack',180,2,(0,632,cz),h,728/h)
    view('FullRear',144,3,(0,818,cz+1),h,756/h)
    view('Feet',35,17,scale_body((0,599,1075)),145 if male else 137,1.67)
    view('FootSide',89,6,scale_body((62,606,1076)),105,1.55)
    # Keep the other foot out of the profile. With the elevated lens
    # its big toe otherwise appears above the near foot.
    cameras['FootSide'][0].data.clip_end = 3+43*unit
    view('Hand',-4,3,scale_body((191,606,697),True),131,1.06)
    view('Costume',26,6,scale_body((0,632,565)),439,1.08)
    cameras['Portrait'] = (m.cameras[1],.728)
    cameras['HeadFront'] = (m.cameras[0],.728)
    cameras['HeadSide'] = (m.cameras[2],.728)
    for angle,label in ((0,'StudyFront'),(16,'StudyTurn'),(90,'StudySide'),(180,'StudyBack')):
        ca = bpy.data.cameras.new(label)
        ca.type = 'PERSP'
        ca.sensor_fit = 'VERTICAL'
        ca.sensor_height = 36
        ca.lens = 100
        ca.clip_start = .01
        theta = radians(angle)
        p = m.obj(label,ca)
        d = 414*100/36+48
        ca.shift_x = .031 if angle==16 else (.016 if angle==90 else 0.)
        p.location = world((d*sin(theta),632-d*cos(theta),302))
        p.rotation_euler = (world((0,632,302))-p.location).to_track_quat('-Z','Y').to_euler()
        cameras[label] = (p,.581)
    return cameras


def configure(cameras):
    m.configure_device()
    scene.camera = cameras['FullTurn'][0]
    scene.render.resolution_x = int(cameras['FullTurn'][1]*2320)
    scene.render.resolution_y = 2320
    scene.cycles.samples = 48
    scene.render.filepath = '//FullTurn.png'
    scene.render.image_settings.color_mode = 'RGB'
    scene['Design sole'] = GROUND
    if not draft:
        from traveler_game import studio_throat, studio_smile
        studio_throat(m.low[0],m.low[3],GROUND)
        studio_smile(m.low[0],GROUND,male)
    # Keep lip contact as the basis for morph blending. Show the same
    # open smile as the player's first frame when opening the source.
    m.low[0].data.shape_keys.key_blocks['Open smile'].value = .94
    scene['Asset'] = name+' | full character'
    scene['Low triangles'] = sum(len(p.vertices)-2 for o in m.low for p in o.data.polygons)
    print('FULL FIGURE', name, scene['Low triangles'], flush=True)
    bpy.context.preferences.filepaths.save_version = 0
    for area in bpy.context.screen.areas:
        if area.type == 'VIEW_3D':
            sp = area.spaces.active
            sp.region_3d.view_perspective = 'CAMERA'
            sp.region_3d.view_camera_zoom = 8
            sp.region_3d.view_location = world((0,632,488))
            sp.region_3d.view_distance = 2.32
            sp.overlay.show_overlays = False
            sp.shading.type = 'SOLID'
            sp.shading.color_type = 'VERTEX' if draft else 'TEXTURE'
            sp.shading.light = 'STUDIO'
            sp.shading.show_specular_highlight = False
            sp.shading.show_cavity = True
    if not draft:
        for mat in m.mats:
            tr = mat.node_tree
            tr.nodes.active = next(n for n in tr.nodes if n.label=='Albedo')
        for im in bpy.data.images:
            if im.packed_file and (out/'Maps'/(im.name+'.png')).exists():
                im.filepath = '//Maps/'+im.name+'.png'
    m.select(*m.low)
    if not draft or '--save' in args:
        bpy.ops.wm.save_as_mainfile(filepath=str(out/(tag+'.blend')),compress=True)


def review(cameras):
    if '--skip-render' in args:
        return
    smile = m.low[0].data.shape_keys.key_blocks['Open smile']
    glance = m.low[1].data.shape_keys.key_blocks['Side glance']
    default_smile = smile.value
    views = ['FullFront','FullTurn','FullProfile','FullBack','Feet','Hand','Portrait','HeadFront','HeadSide','Costume','FootSide']
    if '--views' in args:
        views = args[args.index('--views')+1].split(',')
    for label in views:
        foundation = label.startswith('Base')
        scene.camera,ratio = cameras[label.replace('Base','Full')]
        m.low[4].hide_render = foundation or label.startswith(('Study','Head','Portrait','Hand'))
        m.low[5].hide_render = m.low[6].hide_render = foundation
        if label.startswith(('Full','Base')):
            h = 2472 if final else 1240
        elif label in ('Feet','Hand','FootSide'):
            h = 1056 if final else 592
        else:
            h = 1600 if final else 820
        scene.render.resolution_x = int(h*ratio)//2*2
        scene.render.resolution_y = h
        smile.value = default_smile
        glance.value = .94 if label in ('Portrait','StudyTurn') else (.64 if label=='FullTurn' else 0.)
        scene.cycles.samples = 28 if final else 5
        scene.render.filepath = str(out/(label+'.png'))
        bpy.ops.render.render(write_still=True)
    smile.value = default_smile
    glance.value = 0
    m.low[4].hide_render = m.low[5].hide_render = m.low[6].hide_render = False


if __name__ == '__main__':
    rig = sculpt()
    cameras = studio()
    configure(cameras)
    review(cameras)
    if not draft:
        from traveler_export import export
        export(out/(tag+'.blend'),m.compress_embedded_png,'--glb' in args)
