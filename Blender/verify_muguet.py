"""Check an exported portrait and its optional two-map distribution folder.

blender -b --factory-startup --python-exit-code 1 -P Blender/verify_muguet.py -- Build/Muguet14 Blender/Player
"""
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils.bvhtree import BVHTree


def coordinates(points, prop="co", dims=3):
    values = np.empty(len(points) * dims, dtype=np.float32)
    points.foreach_get(prop, values)
    assert np.isfinite(values).all(), prop
    return values.reshape(-1, dims)


def face_surface(mesh):
    # The ears, neck, lashes, teeth and tongue are distinct components.
    # Isolate the continuous head by connectivity, independent of join order.
    neighbors = [set() for _ in mesh.vertices]
    for edge in mesh.edges:
        a, b = edge.vertices
        neighbors[a].add(b)
        neighbors[b].add(a)
    seed = max(mesh.vertices, key=lambda v: v.co.z).index
    connected = {seed}
    todo = [seed]
    while todo:
        more = neighbors[todo.pop()] - connected
        connected.update(more)
        todo.extend(more)
    faces = [tuple(f.vertices) for f in mesh.polygons if f.vertices[0] in connected]
    assert len(faces) > 2000
    return faces


def check_face(mesh):
    faces = face_surface(mesh)
    keys = mesh.shape_keys.key_blocks
    rest = coordinates(keys[0].data)
    blink = coordinates(keys['Blink'].data) - rest
    smile = coordinates(keys['Open smile'].data) - rest
    moved = lambda delta: np.linalg.norm(delta, axis=1) > 1e-6
    assert moved(blink).sum() > 200 and moved(smile).sum() > 200
    assert not (moved(blink) & moved(smile)).any(), 'Blink changes the mouth'
    # Test independent and simultaneous expressions on the control surface.
    for b in (0, .25, .5, .75, 1):
        for s in (0, .25, .5, .75, 1):
            pts = (rest + b * blink + s * smile) * 1000
            tree = BVHTree.FromPolygons(pts.tolist(), faces)
            for i, j in tree.overlap(tree):
                if i < j and set(faces[i]).isdisjoint(faces[j]):
                    raise ValueError(f'Head intersects at blink={b}, smile={s}, faces {i}/{j}')
    print(f'25 poses checked on {len(faces)} connected head quads', flush=True)


def read_fbx(folder, distributed, triangles):
    path = folder / 'Muguet.fbx'
    data = path.read_bytes()
    assert data.count(b'\x89PNG\r\n\x1a\n') == (7 if distributed else 9)
    lower = data.lower().replace(b'\\', b'/')
    assert not any(s in lower for s in (b':/users/', b'/home/', b'reference.png', b'appdata/'))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path), use_image_search=False)
    objects = sorted((o for o in bpy.context.scene.objects if o.type == 'MESH'), key=lambda o:o.name)
    assert len(objects) == 4 and len({o.data.materials[0] for o in objects}) == 4
    assert sum(len(o.data.polygons) * 2 for o in objects) == triangles
    textures = {n.image for o in objects for n in o.data.materials[0].node_tree.nodes
                if n.type == 'TEX_IMAGE' and n.image}
    assert len(textures) == 9
    for image in textures:
        size = 1024 if image.name.startswith('Iris_') else 2048
        assert tuple(image.size) == (size, size), (image.name, tuple(image.size))
    result = {}
    for o in objects:
        mesh = o.data
        assert mesh.uv_layers.active and all(len(f.vertices) == 4 for f in mesh.polygons)
        fields = {'vertices':coordinates(mesh.vertices), 'uv':coordinates(mesh.uv_layers.active.data, 'uv', 2),
                  'faces':np.array([tuple(f.vertices) for f in mesh.polygons])}
        if mesh.shape_keys:
            for k in mesh.shape_keys.key_blocks[1:]:
                assert k.value == 0, (k.name, k.value)
                fields[k.name] = coordinates(k.data)
        result[o.name] = fields
    assert 'Side glance' in result[objects[1].name] and 'Blink' in result[objects[1].name]
    check_face(objects[0].data)
    print(path.name, 'meshes, maps and shape keys verified', flush=True)
    return result


def verify(source, package=None):
    bpy.ops.wm.open_mainfile(filepath=str(source / 'Muguet.blend'))
    scene = bpy.context.scene
    triangles = scene['Low triangles']
    assert len([i for i in bpy.data.images if i.packed_file]) >= 21
    assert scene['Portrait strands'] == sum(len(o.data.curves) for o in scene.objects if o.type == 'CURVES')
    motion = source / f"Muguet-{scene['Edition']:02d}-Motion.blend"
    if motion.is_file():
        bpy.ops.wm.open_mainfile(filepath=str(motion))
        scene = bpy.context.scene
        face, eyes = [bpy.data.objects[name].data.shape_keys.key_blocks
                      for name in ('01 | Face & neck', '02 | Olivine eyes')]
        assert (scene.frame_start, scene.frame_end) == (1, 240)
        for frame in range(1, 241):
            scene.frame_set(frame)
            assert abs(face['Blink'].value - eyes['Blink'].value) < 1e-5
            assert 0 <= face['Open smile'].value <= 1
            if frame == 1: assert face['Open smile'].value == 0
            if frame == 22: assert face['Blink'].value > .99
            if frame == 218: assert face['Open smile'].value > .98
        print('240 motion frames checked', flush=True)
    original = read_fbx(source, False, triangles)
    if package:
        external = read_fbx(package, True, triangles)
        assert original.keys() == external.keys()
        for name, fields in original.items():
            assert fields.keys() == external[name].keys()
            for field, values in fields.items():
                assert np.array_equal(values, external[name][field]), (name, field)
        print('Packaged FBX matches all original vertices, faces, UVs and morphs', flush=True)


if __name__ == '__main__':
    verify(*(Path(s).resolve() for s in sys.argv[sys.argv.index('--')+1:]))
