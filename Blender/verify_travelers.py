"""Check the two editable fairy figures and portable skin/shape-key exports.

blender -b --factory-startup --python-exit-code 1 -P Blender/verify_travelers.py -- Build/Travelers/Muguet/Muguet-Full.blend Build/Travelers/Rowan/Rowan-Full.blend
"""
from collections import Counter
from pathlib import Path
import json
import math
import sys

import bpy
import numpy as np
from mathutils import Matrix
from mathutils.bvhtree import BVHTree

sys.dont_write_bytecode = True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from verify_muguet import coordinates, check_face


def turn(rig,label,axis,degrees):
    bone = rig.pose.bones[label]
    rest = bone.bone.matrix_local.to_3x3()
    bone.rotation_mode = 'QUATERNION'
    bone.rotation_quaternion = (rest.inverted() @ Matrix.Rotation(math.radians(degrees),3,axis) @ rest).to_quaternion()


def moving_parts(rig,step):
    for suffix,s in (('.L',1),('.R',-1)):
        turn(rig,'UpperArm'+suffix,'Y',-22*s*max(step,0))
        turn(rig,'Forearm'+suffix,'X',-27*abs(step))
        turn(rig,'Thigh'+suffix,'X',-20*s*step)
        turn(rig,'Shin'+suffix,'X',26*max(step*s,0))
        turn(rig,'Foot'+suffix,'X',-11*step)
        turn(rig,'Forewing'+suffix,'Z',s*18*step)
        turn(rig,'Hindwing'+suffix,'Z',s*18*step)
    bpy.context.view_layer.update()


def test_deformation(meshes,rig):
    # Inspect the actual continuous neck-to-toes topology. Deliberate overlaps
    # of flower petals, clothing hems, nails and wing sockets are excluded.
    face,eyes,hair,body,wings = meshes
    core = body.data.attributes['Dressed surface'].data
    faces = [tuple(p.vertices) for p in body.data.polygons if core[p.vertices[0]].value>.5]
    edges = Counter(tuple(sorted((u,v))) for f in faces for u,v in zip(f,f[1:]+f[:1]))
    ids = sorted({x for f in faces for x in f})
    assert len(ids)>6000 and len(ids)-len(edges)+len(faces)==2
    assert set(edges.values())=={2}, 'Open or non-manifold body seam'
    # Exhaustively walk the designated core, not just the joined object.
    connected = {ids[0]}
    adj = {i:set() for i in ids}
    for i,j in edges:
        adj[i].add(j)
        adj[j].add(i)
    queue = [ids[0]]
    while queue:
        neighbors = adj[queue.pop()] - connected
        queue.extend(neighbors)
        connected.update(neighbors)
    assert len(ids)==len(connected), 'Disconnected body parts'
    coords = coordinates(body.data.vertices)
    assert abs(coords[ids,2].min())<1e-5
    for sign in (-1,1):
        side = coords[ids]
        sole = side[side[:,0]*sign>0,2]
        assert (sole<.0006).sum()>=8
    for o in meshes:
        for mod in o.modifiers:
            if mod.type!='ARMATURE':
                mod.show_viewport=False
    hair_bvh = BVHTree.FromPolygons((coordinates(hair.data.vertices)*1000).tolist(),
                                     [tuple(p.vertices) for p in hair.data.polygons])
    wing_faces = [tuple(p.vertices) for p in wings.data.polygons]
    steps = [0,.1,.2,.3,.4,.5,.6,.7,.8,.9,1.,1.3,1.6,2.,2.5,-1.]
    first = None
    for step in steps:
        moving_parts(rig,step)
        graph = bpy.context.evaluated_depsgraph_get()
        xyz = coordinates(body.evaluated_get(graph).data.vertices)*1000
        wing_coords = coordinates(wings.evaluated_get(graph).data.vertices)*1000
        if first is None:
            first = xyz.copy()
        elif step==1.:
            assert (np.linalg.norm(first[ids]-xyz[ids],axis=1)>20).sum()>500
        skin_bvh = BVHTree.FromPolygons(xyz.tolist(),faces)
        hits = [(i,j) for i,j in skin_bvh.overlap(skin_bvh) if i<j and set(faces[i]).isdisjoint(faces[j])]
        assert not hits, ('Body intersection',step,hits[:3])
        wing_bvh = BVHTree.FromPolygons(wing_coords.tolist(),wing_faces)
        assert not wing_bvh.overlap(hair_bvh), ('Wings touch hair',step)
        assert not wing_bvh.overlap(skin_bvh), ('Wings intersect limbs',step)
    print('Closed body:',len(connected),'vertices,',len(faces),'quads,',len(steps),'poses verified',flush=True)


def inventory(objects,gltf=False):
    meshes = sorted([o for o in objects if o.type=='MESH'],key=lambda o:o.name)
    rigs = [o for o in objects if o.type=='ARMATURE']
    assert len(rigs)==1 and len(meshes)==5, [o.name for o in objects]
    rig = rigs[0]
    assert len(rig.data.bones)==48
    bones = set(rig.data.bones.keys())
    for suffix in ('.L','.R'):
        for name in ('Foot','Toes','Hand','Index','Middle','Ring','Little','Thumb','Hallux','Second',
                     'Third','Fourth','Fifth','Forewing','Hindwing','Petal'):
            assert name+suffix in bones
    slots = {ma.name for obj in meshes for ma in obj.data.materials}
    assert len(slots)==6,slots
    summary = {}
    for obj in meshes:
        mesh = obj.data
        if '--draft' not in sys.argv:
            assert len(mesh.uv_layers)==1, (obj.name,len(mesh.uv_layers))
        assert all(len(p.vertices)==(3 if gltf else 4) for p in mesh.polygons)
        assert any(mod.type=='ARMATURE' and mod.object==rig for mod in obj.modifiers)
        groups = [g.name for g in obj.vertex_groups]
        assert all(g in bones for g in groups), (obj.name,groups)
        count = Counter()
        for v in mesh.vertices:
            assert 1<=len(v.groups)<=4 and abs(sum(g.weight for g in v.groups)-1)<1.e-4, (obj.name,v.index)
            count.update(groups[g.group] for g in v.groups if g.weight>.01)
        vertices = coordinates(mesh.vertices)
        if mesh.uv_layers.active:
            uv = coordinates(mesh.uv_layers.active.data,'uv',2)
            assert uv.min()>=-.002 and uv.max()<=1.002,(obj.name,uv.min(),uv.max())
        keys = []
        if mesh.shape_keys:
            for key in mesh.shape_keys.key_blocks[1:]:
                assert key.value==0, (key.name,key.value)
                co = coordinates(key.data)
                assert np.linalg.norm(co-vertices,axis=1).max()>1.e-6,key.name
                keys.append(key.name)
        if obj==meshes[3]:
            for suffix in ('.L','.R'):
                for part in ('Hand','Foot','Thumb','Little','Hallux','Fifth','Thigh','Shin','Forearm','Petal'):
                    assert count[part+suffix]>25, (part,suffix)
        if obj==meshes[4]:
            assert len(count)==4
        mat = mesh.materials[0]
        bs = next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
        if obj in (meshes[2],meshes[4]):
            assert bs.inputs['Alpha'].is_linked, obj.name
        # Homogeneous coordinate transform includes any importer unit conversion.
        world = vertices @ np.array(obj.matrix_world.to_3x3()).T + np.array(obj.matrix_world.translation)
        summary[obj.name[:2]] = (len(vertices),len(mesh.polygons),set(keys),set(count.keys()),
                                 np.array([world.min(axis=0),world.max(axis=0)]))
    assert {'Open smile','Blink'}<=summary['01'][2]
    assert {'Blink','Side glance'}<=summary['02'][2]
    print('Rig',len(bones),'bones,',len(slots),'materials,',sum((1 if gltf else 2)*r[1] for r in summary.values()),'tris',flush=True)
    return meshes,rig,summary


def controls(meshes,rig):
    face,eyes,hair,body,wings = meshes
    for ob in meshes:
        for m in ob.modifiers:
            if m.type!='ARMATURE':
                m.show_viewport = False
    def position(ob):
        bpy.context.view_layer.update()
        target = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
        return coordinates(target.data.vertices) @ np.array(target.matrix_world.to_3x3()).T
    start = position(wings)
    for name in ('Forewing.L','Hindwing.L','Forewing.R','Hindwing.R'):
        g = wings.vertex_groups[name].index
        subset = np.array([any(u.group==g and u.weight>.99 for u in v.groups)
                           for v in wings.data.vertices])
        turn(rig,name,'Z',13.)
        delta = np.linalg.norm(position(wings)-start,axis=1)
        assert np.max(delta[~subset])<1e-5 and np.median(delta[subset])>.02, (name,delta.max())
        turn(rig,name,'Z',0.)
    for ob in (face,eyes):
        start = position(ob)
        sliders = ob.data.shape_keys.key_blocks[1:]
        for s in sliders:
            s.value = .78
        delta = np.linalg.norm(position(ob)-start,axis=1)
        assert (delta>1.e-4).sum()>100, ob.name
        for s in sliders:
            s.value = 0
        assert np.allclose(position(ob),start,atol=2.e-6)
    start = position(body)
    moving_parts(rig,.91)
    assert (np.linalg.norm(position(body)-start,axis=1)>.01).sum()>500
    moving_parts(rig,0.)
    assert np.allclose(position(body),start,atol=2.e-6)


def read_glb(path,summary):
    data = path.read_bytes()
    assert data[:4]==b'glTF' and int.from_bytes(data[8:12],'little')==len(data)
    assert not any(t in data.lower().replace(b'\\',b'/') for t in (b':/users/',b'appdata/',b'/home/'))
    info = json.loads(data[20:20+int.from_bytes(data[12:16],'little')])
    assert len(info['meshes'])==5 and len(info['images'])==9
    assert len(info['skins'])==1 and len(info['skins'][0]['joints'])==48
    assert all('uri' not in item for item in info['images']+info['buffers'])
    for mesh in info['meshes']:
        for p in mesh['primitives']:
            assert set(p['attributes'])=={'POSITION','NORMAL','TEXCOORD_0','JOINTS_0','WEIGHTS_0'}
    assert all(i.get('alphaMode')=='BLEND' for i in info['materials'] if 'hair' in i['name'] or 'membrane' in i['name'])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(path))
    # Ignore the display-only bone widget that Blender generates on import.
    objects = [o for o in bpy.context.scene.objects if o.type=='ARMATURE' or o.name[:2] in summary]
    meshes,rig,restored = inventory(objects,gltf=True)
    for name,record in restored.items():
        original = summary[name]
        assert record[1]==2*original[1] and record[2:4]==original[2:4],(name,record,original)
        assert np.allclose(record[4],original[4],atol=3.e-5), (name,record[4],original[4])
    textures = [i for i in bpy.data.images if i.packed_file]
    assert len(textures)==9 and all(min(i.size)>=512 for i in textures)
    wing = next(i for i in textures if 'Wing_Opacity' in i.name)
    rgba = np.empty(len(wing.pixels),'f')
    wing.pixels.foreach_get(rgba)
    alpha = rgba[3::4]
    assert .2<alpha.min()<.3 and .48<alpha.max()<.6
    controls(meshes,rig)
    print(path.name,'GLB indices, skin, motion, bounds, morphs and embedded RGBA verified',flush=True)


def verify(path):
    path = path.resolve()
    bpy.ops.wm.open_mainfile(filepath=str(path))
    scene = bpy.context.scene
    models = next(c for c in scene.collection.children if c.name.startswith('01 |'))
    meshes,rig,summary = inventory(models.objects)
    assert sum(r[1]*2 for r in summary.values())==scene['Low triangles']
    assert scene['Portrait strands']>140
    assert all(ob.parent_bone=='Head' for ob in scene.objects if ob.type=='CURVES')
    # Both toes and heels need some breathing room in the close-up.
    camera = scene.objects['Feet']
    n = camera.matrix_world.inverted()
    xyz = coordinates(meshes[3].data.vertices)
    feet = xyz[xyz[:,2]<.04]
    points = feet @ np.array(n.to_3x3()).T + np.array(n.translation)
    frame = points[:,:2]/np.array([1.67,1])/camera.data.ortho_scale+.5
    assert frame.min()>.04 and frame.max()<.96, (frame.min(axis=0),frame.max(axis=0))
    if '--draft' not in sys.argv:
        packed = [i for i in bpy.data.images if i.packed_file]
        assert len(packed)>=23, [i.name for i in packed]
        for im in packed:
            expected = {'Skin':(2048,2048),'Iris':(1024,1024),'Silk':(2048,2048),
                        'Mantle':(4096,4096),'Wing':(1024,512)}
            assert tuple(im.size)==expected[im.name.split('_')[0]],(im.name,im.size[:])
    check_face(meshes[0].data)
    controls(meshes,rig)
    test_deformation(meshes,rig)
    if '--draft' in sys.argv or '--source-only' in sys.argv:
        return
    asset = path.with_suffix('.fbx')
    data = asset.read_bytes()
    assert data.count(b'\x89PNG\r\n\x1a\n')==11
    assert not any(t in data.lower().replace(b'\\',b'/') for t in (b':/users/',b'appdata/',b'/home/',b'reference.png'))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(asset),use_image_search=False)
    meshes,rig,imported = inventory(bpy.context.scene.objects)
    images = {n.image for o in meshes for mat in o.data.materials for n in mat.node_tree.nodes
              if n.type=='TEX_IMAGE' and n.image}
    assert len(images)==11 and all(min(im.size)>=512 for im in images), [(i.name,i.size[:]) for i in images]
    check_face(meshes[0].data)
    controls(meshes,rig)
    assert summary.keys()==imported.keys()
    for name,record in imported.items():
        assert record[:4]==summary[name][:4],(name,record,summary[name])
        assert np.allclose(record[4],summary[name][4],atol=3.e-5),(name,record[4],summary[name][4])
    print(asset.name,'FBX geometry counts, bounds, deformation groups, UVs, expressions and textures verified',flush=True)
    if '--glb' in sys.argv:
        read_glb(path.with_suffix('.glb'),summary)


def verify_studio(path):
    from traveler_studio import check_pose
    bpy.ops.wm.open_mainfile(filepath=str(path.resolve()))
    sc = bpy.context.scene
    assert len([im for im in bpy.data.images if im.packed_file])==46
    assert not len(bpy.data.libraries)
    duo = []
    for c in sc.collection.children:
        if not c.name.endswith('• figure'):
            continue
        arm = next(o for o in c.objects if o.type=='ARMATURE')
        figures = sorted((o for o in c.objects if o.type=='MESH'),key=lambda o:o.name)
        assert len(figures)==5 and all(o.parent==arm for o in figures)
        assert figures[0].data.shape_keys.key_blocks['Open smile'].value>.7
        duo.append((arm,figures))
    assert len(duo)==2
    check_pose(duo)
    print('Studio reload verified, 2 posed armatures and 46 packed images',flush=True)


def verify_turn(path):
    """Test all keys and both silhouettes, including the angle at loop closure."""
    bpy.ops.wm.open_mainfile(filepath=str(path.resolve()))
    scene = bpy.context.scene
    camera = scene.camera
    v = scene.render
    total = scene.frame_end
    assert total==192 and v.fps==24 and len([i for i in bpy.data.images if i.packed_file])==46
    assert not len(bpy.data.libraries)
    rigs = sorted([o for o in scene.objects if o.type=='ARMATURE'],key=lambda o:o.name)
    assert len(rigs)==2
    waves = []
    for rig in rigs:
        meshes = sorted((o for o in rig.children if o.type=='MESH'),key=lambda o:o.name)
        assert len(meshes)==5
        vertices = np.vstack([coordinates(o.data.vertices) for o in meshes])
        keys = [o.data.shape_keys.key_blocks for o in meshes[:2]]
        waves.append((vertices,keys))
    margin = 1.
    begin = None
    shut = [False,False]
    for frame in range(1,total+2):
        scene.frame_set(frame)
        state = []
        for i,rig in enumerate(rigs):
            points,keys = waves[i]
            assert abs(keys[0]['Blink'].value-keys[1]['Blink'].value)<1.e-5
            shut[i] |= keys[0]['Blink'].value>.99
            m = camera.matrix_world.inverted() @ rig.matrix_world
            xy = points @ np.array(m.to_3x3(),dtype='f')[:2].T + np.array(m.translation[:2],dtype='f')
            xy[:,0] *= (1 if i else -1)*v.resolution_y/v.resolution_x
            xy /= camera.data.ortho_scale
            margin = min(margin,xy[:,0].min(),.5-np.abs(xy).max())
            state.extend([*rig.location,*rig.rotation_euler.to_quaternion().to_matrix()[0],
                          keys[0]['Open smile'].value,keys[0]['Blink'].value])
        if frame==1:
            begin = state
        if frame==total+1:
            assert np.allclose(state,begin,atol=1.e-5), 'Turntable loop discontinuity'
    assert margin>.015 and all(shut), (margin,shut)
    print('192 frames, both blinks, loop and camera clearances verified',round(float(margin),4),flush=True)
    if '--movie' in sys.argv:
        clip = bpy.data.movieclips.load(str(path.resolve().with_suffix('.mp4')))
        assert clip.frame_duration==total and tuple(clip.size)==(v.resolution_x,v.resolution_y)
        assert abs(clip.fps-v.fps)<.01
        print('Turn.mp4',tuple(clip.size),clip.frame_duration,'frames at',clip.fps,'fps',flush=True)


if __name__=='__main__':
    for arg in sys.argv[sys.argv.index('--')+1:]:
        if Path(arg).name=='Travelers.blend':
            verify_studio(Path(arg))
        elif Path(arg).name=='Turn.blend':
            verify_turn(Path(arg))
        elif not arg.startswith('--'):
            verify(Path(arg))
