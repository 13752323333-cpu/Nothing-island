"""Rebuild the seven villagers from the Unity bind poses.

From Kongling, run Unity in batch mode with -executeMethod VillagerExport.Models.
Then run blender -b --factory-startup --python-exit-code 1 -P Blender/villagers.py
-- Build/Villagers. Use --verify to re-import and check the GLBs separately.
"""
import struct
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Quaternion, Vector

FORMAT = np.dtype([
    ("pos", "<f4", (3,)), ("normal", "<f4", (3,)), ("color", "u1", (3,)),
    ("material", "u1"), ("uv", "<f4", (2,)), ("bones", "<i4", (2,)), ("mix", "<f4")
])
FINISH = [
    ("棉麻", .78, 0), ("头发", .51, 0), ("肤色", .68, 0), ("黄铜", .38, .48),
    ("釉面", .28, .1), ("灯芯", .43, 0), ("眼睛", .4, 0), ("木料", .71, 0),
    ("丝", .55, 0), ("皮革", .65, 0), ("面部叠彩", .68, 0),
]


def integer(f):
    return struct.unpack("<i", f.read(4))[0]


def label(f):
    return f.read(integer(f)).decode("utf8")


def points(xyz):
    # Unity faces +Z. Blender front is -Y. Reflect X and reverse winding.
    return np.ascontiguousarray(xyz[..., [0, 2, 1]] * np.array([-1, -1, 1], "f"))


def pigment(name, roughness, metal, portrait):
    mat = bpy.data.materials.new(name)
    if not mat.node_tree:
        mat.use_nodes = True
    mat.use_backface_culling = False
    tree = mat.node_tree
    tint = tree.nodes.new("ShaderNodeVertexColor")
    tint.layer_name = "Tint"
    tint.location = (-480, 260)
    shader = tree.nodes.get("Principled BSDF")
    if name == "面部叠彩":
        tree.nodes.remove(tint)
        tint = tree.nodes.new('ShaderNodeTexImage')
        tint.image = bpy.data.images.load(str(portrait))
        tint.image.pack()
        tint.image.filepath = '//Textures/' + portrait.name
        tint.extension = 'EXTEND'
        tint.location = (-480, 260)
    tree.links.new(tint.outputs["Color"], shader.inputs["Base Color"])
    shader.inputs["Metallic"].default_value = metal
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Specular IOR Level"].default_value = .23
    if name == "灯芯":
        shader.inputs["Emission Color"].default_value = (1, .61, .17, 1)
        shader.inputs["Emission Strength"].default_value = .51
    return mat


def skeleton(title, nodes):
    data = bpy.data.armatures.new(title)
    rig = bpy.data.objects.new(title, data)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    bones = []
    for name, parent, head in nodes:
        bone = data.edit_bones.new(name)
        bone.head = Vector(head)
        bone.tail = bone.head + Vector((0, 0, .086))
        if parent >= 0:
            bone.parent = bones[parent]
        bones.append(bone)
    bpy.ops.object.mode_set(mode='OBJECT')
    data.display_type = "STICK"
    return rig


def weights(obj, nodes, verts):
    # All moving panels are rigid or have one blended hinge. Quantizing the
    # secondary weight lets groups be populated in batches, with a unit sum.
    second = np.rint(verts["mix"] * 1024).astype(np.int32)
    for joint in np.unique(verts["bones"]):
        group = obj.vertex_groups.new(name=nodes[joint][0])
        amount = (verts["bones"][:, 0] == joint) * (1024-second)
        amount += (verts["bones"][:, 1] == joint) * second
        for value in np.unique(amount):
            if value:
                group.add(np.flatnonzero(amount == value).tolist(), float(value)/1024, 'REPLACE')


def part(f, nodes, index, rig, palette):
    n = integer(f)
    if n == 0:
        return 0
    verts = np.frombuffer(f.read(n * FORMAT.itemsize), FORMAT)
    count = integer(f)
    faces = np.frombuffer(f.read(4*count), "<i4").reshape((-1, 3))[:, ::-1].copy()
    pos = points(verts["pos"])
    if not np.isfinite(pos).all() or faces.min() < 0 or faces.max() >= n:
        raise ValueError(nodes[index][0])
    geom = bpy.data.meshes.new(nodes[index][0])
    geom.vertices.add(n)
    geom.vertices.foreach_set("co", pos.ravel())
    geom.loops.add(count)
    geom.loops.foreach_set("vertex_index", faces.ravel())
    geom.polygons.add(len(faces))
    geom.polygons.foreach_set("loop_start", np.arange(0, count, 3, dtype=np.int32))
    geom.update(calc_edges=True)
    obj = bpy.data.objects.new(geom.name, geom)
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = rig
    for slot in palette:
        geom.materials.append(slot)
    if np.any(verts["material"] >= len(palette)):
        raise ValueError("Invalid material slot on " + nodes[index][0])
    types = verts["material"][faces[:, 0]].astype(np.int32)
    geom.polygons.foreach_set("material_index", types)
    geom.polygons.foreach_set("use_smooth", np.ones(len(faces), dtype=bool))
    tex = geom.uv_layers.new(name="织纹")
    tex.uv.foreach_set("vector", verts["uv"][faces.ravel()].ravel())
    tint = geom.color_attributes.new(name="Tint", type='FLOAT_COLOR', domain='POINT')
    rgb = verts["color"].astype(np.float32)/255
    linear = np.where(rgb <= .04045, rgb/12.92, ((rgb+.055)/1.055)**2.4)
    color = np.column_stack((linear, np.ones(n, dtype=np.float32)))
    tint.data.foreach_set("color", color.ravel())
    geom.color_attributes.active_color = tint
    geom.normals_split_custom_set_from_vertices(points(verts['normal']))
    weights(obj, nodes, verts)
    mod = obj.modifiers.new("岛民骨架", "ARMATURE")
    mod.object = rig
    shapes = integer(f)
    if shapes:
        obj.shape_key_add(name="静止")
        for _ in range(shapes):
            key = obj.shape_key_add(name=label(f))
            delta = np.frombuffer(f.read(n*12), "<f4").reshape((n, 3))
            key.data.foreach_set("co", (pos + points(delta)).ravel())
    return n


def read_nodes(f):
    if f.read(8) != b"ISLE-R01":
        raise ValueError("Unexpected islander format")
    return [(label(f), integer(f), points(np.frombuffer(f.read(12), "<f4"))) for _ in range(integer(f))]


def convert(src, out):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with src.open("rb") as f:
        nodes = read_nodes(f)
        rig = skeleton(src.stem, nodes)
        palette = [pigment(*spec, src.with_suffix(".png")) for spec in FINISH]
        total = sum(part(f, nodes, i, rig, palette) for i in range(len(nodes)))
        if f.read(1):
            raise ValueError("Unexpected trailing data")
    bpy.context.view_layer.update()
    bpy.context.scene.unit_settings.system = 'METRIC'
    bpy.context.scene.view_settings.view_transform = 'Standard'
    # Open the packed character facing the artist with its own materials.
    # A turntable is easy to inspect without selecting the entire armature.
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type != 'VIEW_3D':
                continue
            view = area.spaces.active
            view.overlay.show_overlays = False
            view.shading.type = 'MATERIAL'
            view.region_3d.view_rotation = Quaternion((2**-.5, 2**-.5, 0, 0))
            view.region_3d.view_perspective = 'ORTHO'
            view.region_3d.view_location = Vector((0, 0, 1.09))
            view.region_3d.view_distance = 3.65
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(out/(src.stem+".blend")), compress=True)
    result = bpy.ops.export_scene.gltf(
        filepath=str(out/(src.stem+".glb")), export_format='GLB', export_cameras=False,
        export_lights=False, export_vertex_color='ACTIVE', export_all_vertex_colors=False,
        export_normals=True, export_yup=True, export_skins=True, export_morph=True,
        export_morph_normal=False, export_animations=False)
    if 'FINISHED' not in result:
        raise RuntimeError("GLB export failed")
    print("EXPORTED", src.stem, total, "vertices", len(nodes), "bones", flush=True)


def verify(src, out):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with src.open("rb") as f:
        nodes = read_nodes(f)
        low, high = np.full(3, np.inf), np.full(3, -np.inf)
        for _ in nodes:
            n = integer(f)
            if not n:
                continue
            pos = points(np.frombuffer(f.read(n * FORMAT.itemsize), FORMAT)["pos"])
            low, high = np.minimum(low, pos.min(axis=0)), np.maximum(high, pos.max(axis=0))
            f.seek(integer(f)*4, 1)
            for _ in range(integer(f)):
                label(f)
                f.seek(12*n, 1)
    bpy.ops.import_scene.gltf(filepath=str(out/(src.stem+".glb")), disable_bone_shape=True)
    bpy.context.view_layer.update()
    graph = bpy.context.evaluated_depsgraph_get()
    bones, shapes, all_points = set(), set(), []
    for obj in bpy.context.scene.objects:
        if obj.type == 'ARMATURE':
            bones.update(bone.name for bone in obj.data.bones)
        if obj.type != 'MESH':
            continue
        if not obj.data.color_attributes or not obj.vertex_groups:
            raise ValueError("Missing color or weights on "+obj.name)
        if obj.data.shape_keys:
            shapes.update(key.name for key in obj.data.shape_keys.key_blocks)
        evaluated = obj.evaluated_get(graph)
        xyz = np.empty(3*len(evaluated.data.vertices), "f")
        evaluated.data.vertices.foreach_get("co", xyz)
        matrix = np.array(evaluated.matrix_world)
        all_points.append(xyz.reshape((-1, 3)) @ matrix[:3, :3].T + matrix[:3, 3])
    if not any(mat.node_tree and any(node.type == 'TEX_IMAGE' and node.image and
                                     tuple(node.image.size) == (512, 512) and node.outputs[0].is_linked
                                     for node in mat.node_tree.nodes)
               for mat in bpy.data.materials if mat.users and mat.name.startswith("面部叠彩")):
        raise ValueError("Missing face texture")
    actual = np.concatenate(all_points)
    if not all(name in bones for name, _, _ in nodes) or not {"开口", "微笑", "圆唇", "闭眼"} <= shapes:
        raise ValueError(("Missing rig or expression", bones, shapes))
    if not (np.isfinite(actual).all() and np.allclose(actual.min(0), low, atol=.001)
            and np.allclose(actual.max(0), high, atol=.001)):
        raise ValueError(("Changed bounds", actual.min(0), actual.max(0), low, high))
    print("VERIFIED", src.stem, len(actual), "vertices", len(bones), "bones", len(shapes)-1, "expressions", flush=True)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--")+1:]
    folder = Path(args[0]).resolve()
    files = sorted((folder/"Source").glob("*.rig"))
    if len(files) != 7:
        raise ValueError("Run VillagerExport.Models first")
    output = folder/"Models"
    output.mkdir(exist_ok=True)
    for path in files:
        (verify if "--verify" in args else convert)(path, output)
