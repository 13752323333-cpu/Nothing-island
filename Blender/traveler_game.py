"""Make the Unity version of each traveler from the packed character and GLB.

blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_game.py -- Build/Travelers Assets/Resources/Travelers
"""
import json
from pathlib import Path
import sys

import bpy
from mathutils import Vector
from mathutils.kdtree import KDTree

MAPS = ('Face', 'Iris', 'Hair', 'Body', 'Wing')
NAMES = ('Muguet','Rowan')


def pigment_maps(path, target):
    # The GLB already contains the correctly packed RGBA hair and membrane.
    raw = path.read_bytes()
    length = int.from_bytes(raw[12:16],'little')
    meta = json.loads(raw[20:20+length])
    for name, material in zip(MAPS,meta['materials']):
        slot = material['pbrMetallicRoughness']['baseColorTexture']['index']
        image = meta['images'][meta['textures'][slot]['source']]
        assert image['mimeType']=='image/png'
        view = meta['bufferViews'][image['bufferView']]
        offset = 28+length+view.get('byteOffset',0)
        png = raw[offset:offset+view['byteLength']]
        assert png.startswith(b'\x89PNG\r\n\x1a\n')
        if name in ('Hair','Wing'):
            assert png[25]==6, name
        (target/(name+'.png')).write_bytes(png)


def components(obj):
    adj = [[] for _ in obj.data.vertices]
    for edge in obj.data.edges:
        a,b = edge.vertices
        adj[a].append(b)
        adj[b].append(a)
    done = set()
    for i in range(len(adj)):
        if i in done:
            continue
        queue = [i]
        done.add(i)
        for j in queue:
            for k in adj[j]:
                if k not in done:
                    queue.append(k)
                    done.add(k)
        yield queue


def expressions(face,eyes,male):
    # The modeled brows are separate islands of the continuous head object.
    # Keep their endpoints quiet and let the inner arch lift first.
    unit = .0015
    ground = 1105-(.284 if male else .336)*(1105-342)
    brows = face.shape_key_add(name='Curious',from_mix=False)
    count = 0
    for ids in components(face):
        if len(ids)>250:
            continue
        rows = [ground-brows.data[i].co.z/unit for i in ids]
        if min(rows)>234 and max(rows)<254:
            count+=1
            for i in ids:
                p = brows.data[i].co
                u = min(1.,max(0.,(abs(p.x)/unit-13)/37))
                p.z+=unit*(3.3-2.5*u*u)
                p.y+=unit*(.16-.27*u)
    assert count==2, count
    # Mirror the shaped glints and iris along the cornea. Simply negating
    # the first target would also reverse the convergence and depth offsets.
    right = eyes.data.shape_keys.key_blocks['Side glance']
    left = eyes.shape_key_add(name='Other glance',from_mix=False)
    tree = KDTree(len(eyes.data.vertices))
    moving = []
    for i,v in enumerate(eyes.data.vertices):
        if abs(right.data[i].co.x-v.co.x)>1.e-6:
            tree.insert(v.co,i)
            moving.append(i)
    tree.balance()
    for i in moving:
        v = eyes.data.vertices[i].co
        _,j,_ = tree.find(Vector((-v.x,v.y,v.z)))
        d = right.data[j].co-eyes.data.vertices[j].co
        left.data[i].co += Vector((-d.x,d.y,d.z))
    assert len(moving)>500


def export(name,root,dest):
    source = root/name/(name+'-Full.blend')
    target = dest/name
    target.mkdir(exist_ok=True,parents=True)
    bpy.ops.wm.open_mainfile(filepath=str(source))
    group = next(c for c in bpy.context.scene.collection.children if c.name.startswith('01 |'))
    meshes = sorted((o for o in group.objects if o.type=='MESH'),key=lambda o:o.name)
    rig = next(o for o in group.objects if o.type=='ARMATURE')
    assert len(meshes)==5 and len(rig.data.bones)==48
    bpy.ops.object.select_all(action='DESELECT')
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    # Supply only the texture-free mesh and material slots to Unity's FBX
    # importer. Unity compresses the five imported pigments for each platform.
    for obj,tag in zip(meshes,('Face','Iris','Hair','Body','Wings')):
        obj.name = obj.data.name = tag
        obj.select_set(True)
        if obj.data.shape_keys:
            for key in obj.data.shape_keys.key_blocks[1:]:
                key.value = 0
        for mod in list(obj.modifiers):
            if mod.type!='ARMATURE':
                obj.modifiers.remove(mod)
        for ma in obj.data.materials:
            ma.node_tree.nodes.clear()
    expressions(meshes[0],meshes[1],name=='Rowan')
    rig.name = 'Traveler'
    rig.data.name = 'TravelRig'
    out = target/'Figure.fbx'
    result = bpy.ops.export_scene.fbx(filepath=str(out),use_selection=True,
        object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,
        global_scale=1,apply_scale_options='FBX_SCALE_UNITS',use_mesh_modifiers=False,
        add_leaf_bones=False,mesh_smooth_type='FACE',colors_type='NONE',bake_anim=False,
        path_mode='STRIP',use_custom_props=False,embed_textures=False)
    assert 'FINISHED' in result
    # The exporter records the source scene's machine-local document URL.
    # Keep all FBX offsets unchanged and strip that metadata.
    raw = out.read_bytes()
    for label in (str(source).encode(),source.as_posix().encode()):
        raw = raw.replace(label,source.name.encode().rjust(len(label),b' '))
    out.write_bytes(raw)
    raw = raw.lower().replace(b'\\',b'/')
    assert not any(p in raw for p in (b':/users/',b'appdata/',b'/home/',b'file://',b'.png'))
    pigment_maps(source.with_suffix('.glb'),target)
    print('Game model',name,out.stat().st_size,'bytes',flush=True)


if __name__=='__main__':
    args = sys.argv[sys.argv.index('--')+1:]
    root,dest = [Path(arg).resolve() for arg in args]
    for name in NAMES:
        export(name,root,dest)
