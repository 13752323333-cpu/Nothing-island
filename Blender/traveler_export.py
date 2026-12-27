"""Export portable skinned FBX files from a saved Muguet-Full or Rowan-Full scene.

blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_export.py -- Build/Travelers/Muguet/Muguet-Full.blend
"""
import sys
from pathlib import Path

import bpy


def export(path,compress=None,glb=False):
    path = Path(path).resolve()
    bpy.ops.wm.open_mainfile(filepath=str(path))
    scene = bpy.context.scene
    group = next(c for c in scene.collection.children if c.name.startswith('01 |'))
    meshes = sorted((o for o in group.objects if o.type=='MESH'),key=lambda o:o.name)
    rig = next(o for o in group.objects if o.type=='ARMATURE')
    assert len(meshes)==7 and len(rig.data.bones)==66
    # Armatures and shape keys are exported on the original control surfaces.
    # Shader edits below apply only to this disposable copy of the scene.
    processed = set()
    for o in meshes:
        for kb in o.data.shape_keys.key_blocks[1:] if o.data.shape_keys else ():
            if kb.name!='Open smile':
                kb.value = 0
        for mod in list(o.modifiers):
            if mod.type!='ARMATURE':
                o.modifiers.remove(mod)
        for ma in o.data.materials:
            if ma in processed:
                continue
            processed.add(ma)
            tr = ma.node_tree
            bs = tr.nodes.get('Principled BSDF')
            # The portable material exposes its own PBR maps. Leave
            # the studio's soft jaw fill with the Blender cameras.
            tr.links.new(bs.outputs[0],tr.nodes['Material Output'].inputs['Surface'])
            albedo = next((n for n in tr.nodes if n.label=='Albedo'),None)
            if albedo:
                tr.links.new(albedo.outputs[0],bs.inputs['Base Color'])
            normal = next((n for n in tr.nodes if n.type=='NORMAL_MAP'),None)
            if normal:
                tr.links.new(normal.outputs[0],bs.inputs['Normal'])
            # Interchange files preserve albedo, normal, and hair/wing opacity.
            # Other PBR channels remain in the packed source and Maps folder.
            for pin in ('Metallic','Roughness','Emission Strength','Emission Color','Subsurface Weight',
                        'Sheen Weight','Transmission Weight','Coat Weight','Tangent'):
                for link in list(bs.inputs[pin].links):
                    tr.links.remove(link)
            if normal:
                bs.inputs['Roughness'].default_value = (.49,.24,.33,.59)[min(3,meshes.index(o))]
            for n in tr.nodes:
                if n.type!='TEX_IMAGE' or not n.image:
                    continue
                if n.label in ('Albedo','Tangent normals','Fringe opacity','Wing opacity'):
                    assert n.image.packed_file, n.image.name
                    if compress:
                        compress(n.image)
                    n.image.filepath = str(path.parent/'Maps'/(n.image.name+'.png'))
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = rig
    for o in [rig,*meshes]:
        o.select_set(True)
    target = path.with_suffix('.fbx')
    result = bpy.ops.export_scene.fbx(filepath=str(target),use_selection=True,object_types={'MESH','ARMATURE'},
        axis_forward='-Z',axis_up='Y',apply_unit_scale=True,global_scale=1,apply_scale_options='FBX_SCALE_UNITS',
        add_leaf_bones=False,use_mesh_modifiers=False,bake_anim=False,path_mode='COPY',embed_textures=True,
        use_custom_props=False,mesh_smooth_type='FACE',colors_type='NONE')
    assert 'FINISHED' in result
    # FBX stores a redundant absolute path beside the portable paths. Preserve
    # binary offsets and the latter while removing all machine-specific text.
    data = target.read_bytes()
    for prefix in (str(path.parent).encode(),path.parent.as_posix().encode()):
        data = data.replace(prefix,b'Character'.ljust(len(prefix),b'_')[:len(prefix)])
    assert not any(x in data.lower().replace(b'\\',b'/') for x in (b':/users/',b'/home/',b'appdata/',b'reference.png'))
    target.write_bytes(data)
    count = data.count(b'\x89PNG\r\n\x1a\n')
    print('FBX',target.name,len(data),'bytes,',count,'embedded maps',flush=True)
    assert count == 11, count
    if glb:
        # The WebGL turntable uses the same mouth and neck lighting
        # as the two Unity figures. Leave FBX's single PBR atlas intact.
        from traveler_game import preview_light
        preview_light(meshes[0],meshes[3],scene['Design sole'],path.stem.startswith('Rowan'))
        for i in (2,4):
            ma = meshes[i].data.materials[0]
            ma.surface_render_method = 'DITHERED' if i==2 else 'BLENDED'
            ma.use_backface_culling = False
        result = bpy.ops.export_scene.gltf(filepath=str(path.with_suffix('.glb')),use_selection=True,
                      export_format='GLB',export_animations=False,export_apply=False,export_skins=True,
                      export_vertex_color='NONE',export_all_vertex_colors=False,
                      export_active_vertex_color_when_no_material=False,
                      export_morph=True,export_yup=True,export_cameras=False,export_lights=False)
        assert 'FINISHED' in result


if __name__ == '__main__':
    argv = sys.argv[sys.argv.index('--')+1:]
    export(argv[0],glb='--glb' in argv)
