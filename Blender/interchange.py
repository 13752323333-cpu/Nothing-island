"""Run on the saved Petal.blend in a background session. Export the seamless hover cycle, excluding the still pose library."""
import bpy
from pathlib import Path
scene=bpy.context.scene
scene.frame_end=97  # include the closing key
scene.frame_set(1)
for m in bpy.data.materials:
    if not m.name.startswith('ink.'):continue
    m.use_nodes=True
    nt=m.node_tree;nt.nodes.clear()
    output=nt.nodes.new('ShaderNodeOutputMaterial')
    p=nt.nodes.new('ShaderNodeBsdfPrincipled')
    nt.links.new(p.outputs[0],output.inputs[0])
    p.inputs['Base Color'].default_value=(.68,.92,.96,1)
    p.inputs['Roughness'].default_value=1
    p.inputs['Specular IOR Level'].default_value=0
    if m.name not in ('ink.77A9BC','ink.689FAE','ink.FFFFFD'):
        p.inputs['Base Color'].default_value=m.diffuse_color
        m.use_backface_culling=False
        continue
    if m.name=='ink.FFFFFD':
        p.inputs['Emission Color'].default_value=(1,.97,.87,1)
        p.inputs['Emission Strength'].default_value=1.1
    else:
        p.inputs['Alpha'].default_value=.18
        m.surface_render_method='BLENDED'
    m.use_backface_culling=False
# Bake the blush coefficient into a per-corner colour multiplier for glTF.
for obj in scene.objects:
    if obj.type!='MESH':continue
    me=obj.data;bloom=me.color_attributes.get('Bloom')
    if not bloom:continue
    coeff=[d.color[0] for d in bloom.data]
    me.color_attributes.remove(bloom)
    tint=me.color_attributes.new(name='Tint',type='FLOAT_COLOR',domain='CORNER')
    me.color_attributes.active_color=tint
    for f in me.polygons:
        paint=me.materials[f.material_index].name[4:] in ('FFF2DF','FFF6ED','FFF1DA','E7B89A','FFF4DC')
        for i in f.loop_indices:
            k=coeff[me.loops[i].vertex_index] if paint else 0
            tint.data[i].color=(1,1-.45*k,1-.41*k,1)
out=Path(bpy.data.filepath).with_suffix('.glb')
result=bpy.ops.export_scene.gltf(filepath=str(out),export_format='GLB',export_cameras=False,export_lights=False,
    export_vertex_color='ACTIVE',export_all_vertex_colors=False,export_animation_mode='SCENE',export_frame_range=True,export_anim_slide_to_zero=True,export_force_sampling=True,export_all_influences=False,
    export_animations=True,export_yup=True,export_current_frame=True)
if 'FINISHED' not in result:raise RuntimeError('glTF export did not complete')
print('Exported',out)

# Blender can export SCENE as a separate animation per animated object.
# Combine disjoint channel lists so a single timeline poses the whole body.
import json,struct
data=out.read_bytes()
size=struct.unpack_from('<I',data,12)[0]
asset=json.loads(data[20:20+size])
merged={'name':'Lumen • Hover','samplers':[],'channels':[]}
for anim in asset['animations']:
    offset=len(merged['samplers'])
    for channel in anim['channels']:
        channel['sampler']+=offset
        merged['channels'].append(channel)
    for sampler in anim['samplers']:
        sampler['interpolation']='LINEAR'
        merged['samplers'].append(sampler)
asset['animations']=[merged]
# Use normalized bytes for rigid joint weights. Keep the original float
# accessors for every blended joint so no deformation data is rounded.
payload=data[28+size:]
views=asset['bufferViews']
accessors=asset['accessors']
rigid={}
for mesh in asset['meshes']:
    for primitive in mesh['primitives']:
        slot=primitive['attributes'].get('WEIGHTS_0')
        if slot is None:continue
        a=accessors[slot]
        if a['componentType']!=5126 or a['type']!='VEC4':continue
        index=a['bufferView'];v=views[index]
        if 'byteStride' in v or a.get('byteOffset',0) or 'sparse' in a:continue
        if v['byteLength']!=a['count']*16:continue
        if sum(x.get('bufferView')==index for x in accessors)!=1:continue
        offset=v.get('byteOffset',0)
        values=struct.unpack_from('<%df'%(4*a['count']),payload,offset)
        if all(x in (0.,1.) for x in values):
            rigid[index]=bytes(255 if x else 0 for x in values)
            a.update(componentType=5121,normalized=True)
binary=bytearray()
for i,v in enumerate(views):
    binary.extend(bytes(-len(binary)%4))
    start=v.get('byteOffset',0)
    block=rigid.get(i,payload[start:start+v['byteLength']])
    v.update(byteOffset=len(binary),byteLength=len(block))
    binary.extend(block)
binary.extend(bytes(-len(binary)%4))
asset['buffers'][0]['byteLength']=len(binary)
header=json.dumps(asset,ensure_ascii=True,separators=(',',':')).encode()
header+=b' '*(-len(header)%4)
chunks=struct.pack('<I4s',len(header),b'JSON')+header+struct.pack('<I4s',len(binary),b'BIN\0')+binary
out.write_bytes(struct.pack('<4sII',b'glTF',2,12+len(chunks))+chunks)
