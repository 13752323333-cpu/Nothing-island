"""Render real quad cages and a posed two-character studio from the packed sources."""
from math import radians, sin, cos, pi
from pathlib import Path
import random
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector as V
from mathutils.bvhtree import BVHTree

sys.dont_write_bytecode = True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from verify_muguet import coordinates

NAMES = ('Muguet', 'Rowan')


def renderer(scene, gpu, width, height, samples):
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    if gpu:
        pref = bpy.context.preferences.addons['cycles'].preferences
        devices = [d for d in pref.get_devices_for_type('OPTIX') if d.type=='OPTIX']
        if devices:
            pref.compute_device_type = 'OPTIX'
            for d in pref.devices:
                d.use = d.type=='OPTIX'
            scene.cycles.device = 'GPU'
            print('Studio on', devices[0].name, flush=True)
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 5
    scene.cycles.transparent_max_bounces = 12
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGB'
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.look = 'AgX - Medium High Contrast'
    scene.view_settings.exposure = .07


def material(name, colour, rough=.58, metal=0.):
    ma = bpy.data.materials.new(name)
    ma.use_nodes = True
    ma.diffuse_color = (*colour,1)
    bs = ma.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value = (*colour,1.)
    bs.inputs['Roughness'].default_value = rough
    bs.inputs['Metallic'].default_value = metal
    return ma,bs


def eyes(scene, path, draft, gpu, wireframe):
    """Match the portrait perspective while resolving the eyelid contours."""
    lens = scene.camera.data
    original = lens.lens, lens.shift_y
    try:
        # The front camera fits vertically. Reframe optically to leave the
        # glints, face normals and eyelids at exactly the same viewing angle.
        lens.lens *= 7.
        lens.shift_y = .482 if path.stem.startswith('Rowan') else .452
        renderer(scene,gpu,656 if draft else 1312,320 if draft else 640,6 if draft else 28)
        scene.render.filepath = str(path.parent/('EyesWire.png' if wireframe else 'EyesFront.png'))
        bpy.ops.render.render(write_still=True)
    finally:
        lens.lens,lens.shift_y = original


def wire(path, draft, gpu):
    bpy.ops.wm.open_mainfile(filepath=str(path))
    scene = bpy.context.scene
    models = next(c for c in scene.collection.children if c.name.startswith('01 |'))
    mesh = sorted([o for o in models.objects if o.type=='MESH'],key=lambda o:o.name)
    scene.camera = scene.objects['StudyFront']
    mesh[4].hide_render = True
    mesh[0].data.shape_keys.key_blocks['Open smile'].value = .94
    eyes(scene,path,draft,gpu,False)
    for obj in scene.objects:
        if obj.type=='CURVES':
            obj.hide_render = True
    clay,_ = material('Porcelain',(.472,.458,.425))
    ink,_ = material('Ink',(.009,.011,.013))
    for i,ob in enumerate(mesh[:4]+mesh[5:]):
        ob.data.materials.clear()
        ob.data.materials.append(clay)
        ob.data.materials.append(ink)
        for mod in ob.modifiers:
            if mod.type=='SUBSURF':
                mod.show_render = False
        cage = ob.modifiers.new('Original control edges','WIREFRAME')
        cage.use_replace = False
        cage.use_even_offset = False
        cage.material_offset = 1
        cage.thickness = (.00051,.00036,.000375,.00049)[min(i,3)]
        cage.offset = 1.
        cage.use_boundary = True
    eyes(scene,path,draft,gpu,True)
    renderer(scene,gpu,476 if draft else 928,820 if draft else 1600,5 if draft else 21)
    scene.render.filepath = str(path.parent/'StudyWire.png')
    bpy.ops.render.render(write_still=True)
    mesh[0].data.shape_keys.key_blocks['Open smile'].value = 0.
    mesh[5].hide_render = mesh[6].hide_render = True
    scene.camera = scene.objects['FullFront']
    height = 1240 if draft else 2472
    # Match the solid frame exactly for the interactive wipe.
    width = int(height*728/(scene['Design sole']-46))//2*2
    renderer(scene,gpu,width,height,5 if draft else 24)
    scene.render.filepath = str(path.parent/'BaseWire.png')
    bpy.ops.render.render(write_still=True)
    (path.parent/'Triangles.txt').write_text(str(scene['Low triangles']),encoding='ascii')


def pose(rig, bone, x=0., y=0., z=0.):
    item = rig.pose.bones[bone]
    axes = item.bone.matrix_local.to_3x3()
    rot = (Matrix.Rotation(radians(z),3,'Z') @ Matrix.Rotation(radians(y),3,'Y')
           @ Matrix.Rotation(radians(x),3,'X'))
    item.rotation_mode = 'QUATERNION'
    item.rotation_quaternion = (axes.inverted() @ rot @ axes).to_quaternion()


def palm_axes(rig, tag):
    """Return the flexion axis, fan axis and wrist-to-knuckle direction in rig space."""
    side = 1 if tag=='.L' else -1
    def root(bone):
        return rig.data.bones[bone+tag].head_local
    down = (root('Middle')-root('Hand')).normalized()
    across = root('Little')-root('Index')
    hinge = side*(across-down*across.dot(down)).normalized()
    fan = side*down.cross(hinge).normalized()
    return hinge,fan,down


def guest(scene, path, man):
    name = NAMES[int(man)]
    with bpy.data.libraries.load(str(path),link=False) as (src,dest):
        dest.collections = [n for n in src.collections if n.startswith(('01 |','06 '))]
    assert len(dest.collections)==2
    for c in dest.collections:
        c.name = name + (' • figure' if c.name.startswith('01 |') else ' • hair wisps')
        scene.collection.children.link(c)
    items = [o for c in dest.collections for o in c.objects]
    rig = next(o for o in items if o.type=='ARMATURE')
    body = sorted([o for o in items if o.type=='MESH'],key=lambda o:o.name)
    direction = -1 if man else 1
    rig.location = (.486,.032,.154) if man else (-.486,-.032,.232)
    rig.rotation_euler.z = radians(direction*(18 if man else 16))
    pose(rig,'Chest',x=1.5,y=direction*2.4)
    pose(rig,'Head',x=-1.7 if man else 1.,y=direction*4.9,z=direction*(-7.5 if man else -9.2))
    body[0].data.shape_keys.key_blocks['Open smile'].value = .94
    body[1].data.shape_keys.key_blocks['Side glance'].value = .31 if man else 0.
    for side,suffix in ((1,'.L'),(-1,'.R')):
        inside = side==direction
        wing = -5. if inside else -2.
        pose(rig,'Forewing'+suffix,y=-side*(8.5 if man else 7),z=side*wing)
        pose(rig,'Hindwing'+suffix,y=side*.8,z=side*wing)
        pose(rig,'Clavicle'+suffix,y=-side*(2. if inside else .5))
        pose(rig,'UpperArm'+suffix,x=-14 if inside else 7,
             y=-side*((21 if inside else 10) if man else (16 if inside else 22)))
        pose(rig,'Forearm'+suffix,x=-26 if inside else -14,y=-side*(6 if inside else 2.),
             z=side*(17 if inside else 3))
        pose(rig,'Hand'+suffix,x=6,y=-side*(29 if inside else 14),
             z=side*(11 if inside else -5))
        # Curl about the oblique palm plane, letting the last two fingers
        # trail. Leave the inner hand slightly more open than the outer.
        hinge,fan,_ = palm_axes(rig,suffix)
        def bend(digit,curl,spread=0):
            item=rig.pose.bones[digit+suffix]
            axes=item.bone.matrix_local.to_3x3()
            roll=Matrix.Rotation(radians(curl),3,hinge)
            tilt=Matrix.Rotation(radians(spread),3,fan)
            item.rotation_mode='QUATERNION'
            item.rotation_quaternion=(axes.inverted() @ tilt @ roll @ axes).to_quaternion()
        close = .26 if inside else .51
        for i,digit in enumerate(('Index','Middle','Ring','Little')):
            bend(digit,close*(4.+1.25*i),close*(2.7,.41,-1.95,-5.8)[i])
            bend(digit+'Mid',close*(6.+1.48*i))
            bend(digit+'Tip',close*(3.4+.85*i))
        bend('Thumb',-1.55,close*5.4)
        bend('ThumbTip',3.3)
        lift = inside
        pose(rig,'Thigh'+suffix,x=(-11 if man else -10) if lift else 2,y=side*(3.55 if lift else 4.85))
        pose(rig,'Shin'+suffix,x=12 if lift else (34 if man else 38),y=side*(1.3 if lift else 2.95))
        pose(rig,'Foot'+suffix,x=47 if lift else 35,z=-side*6)
        pose(rig,'Toes'+suffix,x=5 if lift else 3)
        for j,digit in enumerate(('Hallux','Second','Third','Fourth','Fifth')):
            pose(rig,digit+suffix,x=(1.3+.28*j)*(1.45 if lift else .84))
        pose(rig,'Petal'+suffix,x=-13 if lift else 8)
    bpy.context.view_layer.update()
    return rig,body


def check_pose(pair):
    """Test the evaluated pose, including separated hands and inner wings."""
    graph = bpy.context.evaluated_depsgraph_get()
    actors = []
    for rig,meshes in pair:
        parts = []
        for obj in meshes:
            transformed = obj.evaluated_get(graph)
            xyz = coordinates(transformed.data.vertices)
            world = xyz @ np.array(transformed.matrix_world.to_3x3()).T
            world += np.array(transformed.matrix_world.translation)
            assert world[:,2].min()>.005, (rig.name,'Floor contact',obj.name)
            points = (1000*world).tolist()
            faces = [tuple(p.vertices) for p in transformed.data.polygons]
            parts.append(BVHTree.FromPolygons(points,faces))
            if obj==meshes[3]:
                base = transformed.data.attributes['Dressed surface'].data
                core = [f for f in faces if base[f[0]].value>.5]
                tree = BVHTree.FromPolygons(points,core)
                contacts = [(i,j) for i,j in tree.overlap(tree) if i<j and set(core[i]).isdisjoint(core[j])]
                assert not contacts, (rig.name,'Body folds',contacts[:3])
        for name,surface in (('Face',parts[0]),('Hair',parts[2]),('Body',tree)):
            assert not parts[4].overlap(surface),(rig.name,'Wing collision',name)
        actors.append(parts)
    for i,left in enumerate(actors[0]):
        for j,right in enumerate(actors[1]):
            assert not left.overlap(right), ('Pair collision',i,j)
    print('Both posed figures clear each other, the floor and their wings',flush=True)


def stage(scene, name, data, p, target=None):
    o = bpy.data.objects.new(name,data)
    scene.collection.objects.link(o)
    o.location = p
    if target is not None:
        o.rotation_euler = (V(target)-o.location).to_track_quat('-Z','Y').to_euler()
    return o


def light(scene, name, p, colour, power, size, target=(0,0,1.13)):
    d = bpy.data.lights.new(name,'AREA')
    d.shape = 'DISK'
    d.energy = power
    d.color = colour
    d.size = size
    return stage(scene,name,d,p,target)


def shader(tr,kind,x,z):
    n = tr.nodes.new('ShaderNode'+kind)
    n.location = (x,z)
    return n


def mesh(scene,name,v,f,ma):
    data = bpy.data.meshes.new(name)
    data.from_pydata(v,[],f)
    data.update()
    data.materials.append(ma)
    return stage(scene,name,data,(0,0,0))


def clearing(scene):
    world = bpy.data.worlds.new('Forest sky')
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes['Background'].inputs[0].default_value = (.124,.145,.165,1)
    light(scene,'Softbox • pearl',(-.81,-1.14,2.21),(1.,.855,.738),49,1.03)
    light(scene,'Lily fill',(1.06,-.86,1.48),(.857,.937,1.),17,1.25)
    light(scene,'Canopy',(-.9,.72,2.46),(.74,.945,1.),47,.85)
    light(scene,'Dawn',(1.07,.81,1.91),(1.,.82,.611),33,.54)
    light(scene,'Petal bounce',(-.04,-.94,.409),(1.,.792,.627),5.,1.06)
    # A seamless cyclorama. The radial colour and soft pools of light are
    # expressed in world units so the editable camera can move freely.
    ma,bs = material('Twilight',(.043,.105,.116),.79)
    tr = ma.node_tree
    pos = shader(tr,'NewGeometry',-1350,10)
    dist = shader(tr,'VectorMath',-1110,20)
    dist.operation = 'DISTANCE'
    dist.inputs[1].default_value = (0,1.56,1.31)
    tr.links.new(pos.outputs['Position'],dist.inputs[0])
    scale = shader(tr,'Math',-885,26)
    scale.operation = 'MULTIPLY'
    scale.inputs[1].default_value = .643
    tr.links.new(dist.outputs['Value'],scale.inputs[0])
    falloff = shader(tr,'ValToRGB',-649,24)
    ramp = falloff.color_ramp
    ramp.elements[0].color = (.021,.078,.076,1.)
    ramp.elements[1].color = (.002,.006,.013,1.)
    ramp.elements.new(.57).color = (.006,.025,.038,1.)
    tr.links.new(scale.outputs[0],falloff.inputs[0])
    tr.links.new(falloff.outputs[0],bs.inputs['Emission Color'])
    tr.links.new(falloff.outputs[0],bs.inputs['Base Color'])
    bs.inputs['Emission Strength'].default_value = .6
    edge = [(-4.,0),(.52,0)]+[(.52+1.04*sin(pi*i/48),1.04-1.04*cos(pi*i/48)) for i in range(1,25)]+[(1.56,5)]
    v = [(x,y,z) for y,z in edge for x in (-6,6)]
    back = mesh(scene,'Cove',v,[(i,i+1,i+3,i+2) for i in range(0,len(v)-2,2)],ma)
    for p in back.data.polygons:
        p.use_smooth = True


def pollen(scene):
    """Soft luminous dust in the air behind the two subjects."""
    rng = random.Random(5309)
    for section,colour in enumerate(((1.,.65,.23),(.57,.84,1.))):
        ma = bpy.data.materials.new('Firefly' if section==0 else 'Dew')
        ma.use_nodes = True
        tree = ma.node_tree
        tree.nodes.clear()
        uv = shader(tree,'TexCoord',-1220,80)
        radius = shader(tree,'VectorMath',-995,80)
        radius.operation = 'DISTANCE'
        radius.inputs[1].default_value = (.5,.5,0.)
        tree.links.new(uv.outputs['UV'],radius.inputs[0])
        fade = shader(tree,'ValToRGB',-807,80)
        tree.links.new(radius.outputs['Value'],fade.inputs[0])
        ramp = fade.color_ramp
        ramp.interpolation = 'EASE'
        ramp.elements[0].color = (1,1,1,1)
        ramp.elements[1].position = .48
        ramp.elements[1].color = (0,0,0,1)
        ramp.elements.new(.049).color = (.21,.21,.21,1.)
        ramp.elements.new(.085).color = (.034,.034,.034,1.)
        ramp.elements.new(.238).color = (.007,.007,.007,1.)
        power = shader(tree,'Math',-495,80)
        power.operation = 'MULTIPLY'
        power.inputs[1].default_value = 3.2 if not section else 1.6
        tree.links.new(fade.outputs[0],power.inputs[0])
        emit = shader(tree,'Emission',-257,91)
        emit.inputs[0].default_value = (*colour,1.)
        tree.links.new(power.outputs[0],emit.inputs[1])
        veil = shader(tree,'BsdfTransparent',-251,-81)
        add = shader(tree,'AddShader',-47,63)
        out = shader(tree,'OutputMaterial',143,63)
        tree.links.new(emit.outputs[0],add.inputs[0])
        tree.links.new(veil.outputs[0],add.inputs[1])
        tree.links.new(add.outputs[0],out.inputs['Surface'])
        points,faces = [],[]
        for _ in range(52 if not section else 37):
            x = rng.uniform(-1.09,1.09)
            y = rng.uniform(.73,1.31)
            z = rng.uniform(.13,1.82)
            if .27<abs(x)<.64 and 1.2<z<1.79:
                continue
            r = .007+.028*rng.random()**3
            i = len(points)
            points.extend((x+a*r,y,z+b*r) for a,b in ((-1,-1),(1,-1),(1,1),(-1,1)))
            faces.append((i,i+1,i+2,i+3))
        dust = mesh(scene,'Motes',points,faces,ma)
        dust.visible_shadow = dust.visible_glossy = dust.visible_diffuse = False
        layer = dust.data.uv_layers.new(name='Radii')
        for i,loop in enumerate(layer.data):
            loop.uv = ((0,0),(1,0),(1,1),(0,1))[i%4]


def duo(root, paths, draft, gpu):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.name = 'Muguet & Rowan'
    renderer(scene,gpu,1320 if draft else 3168,900 if draft else 2160,6 if draft else 46)
    others = [guest(scene,p,i==1) for i,p in enumerate(paths)]
    check_pose(others)
    clearing(scene)
    pollen(scene)
    data = bpy.data.cameras.new('Duet')
    data.type = 'ORTHO'
    data.sensor_fit = 'VERTICAL'
    data.ortho_scale = 1.864
    data.clip_start = .01
    scene.camera = stage(scene,'Duet',data,(0,-4,1.137),(0,0,.926))
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            sp = area.spaces.active
            sp.region_3d.view_perspective = 'CAMERA'
            sp.region_3d.view_camera_zoom = 7
            sp.region_3d.view_location = (0,0,.92)
            sp.region_3d.view_distance = 2.52
            sp.overlay.show_overlays = False
            sp.shading.color_type = 'TEXTURE'
            sp.shading.show_specular_highlight = False
            sp.shading.show_cavity = True
    bpy.context.preferences.filepaths.save_version = 0
    scene.render.filepath = '//Travelers.png'
    if not draft:
        assert len([im for im in bpy.data.images if im.packed_file])>=46
        bpy.ops.wm.save_as_mainfile(filepath=str(root/'Travelers.blend'),compress=True)
    scene.render.filepath = str(root/('DuetDraft.png' if draft else 'Travelers.png'))
    bpy.ops.render.render(write_still=True)


def main(argv):
    root = Path(argv[0]).resolve()
    paths = [root/name/(name+'-Full.blend') for name in NAMES]
    draft = '--draft' in argv
    gpu = '--optix' in argv
    if '--wire-only' not in argv:
        duo(root,paths,draft,gpu)
    if '--duo-only' not in argv:
        for name,path in zip(NAMES,paths):
            if '--name' not in argv or name==argv[argv.index('--name')+1]:
                wire(path,draft,gpu)


if __name__=='__main__':
    main(sys.argv[sys.argv.index('--')+1:])
