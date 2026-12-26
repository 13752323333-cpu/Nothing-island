"""Build the standalone, offline inspection page from the two exported GLBs.

Plain Python packages the neutral rig with expressions. Run in Blender to
include the companion studio's hovering pose and skinning weights as well.
The .glb files remain the portable source of the skins and full materials.
"""
import argparse
import base64
import json
from pathlib import Path
import struct
import sys
import zlib

TYPES = {5121:'B',5123:'H',5125:'I',5126:'f'}
COLUMNS = {'SCALAR':1, 'VEC2':2, 'VEC3':3, 'VEC4':4}


def studio_pose(root):
    """Read the exact two poses, without copying any studio mesh or backdrop."""
    import bpy
    from mathutils import Matrix, Quaternion

    bpy.ops.wm.open_mainfile(filepath=str((root/'Travelers.blend').resolve()))
    bpy.context.view_layer.update()
    # Change basis to glTF. Remove rest transformations in armature space,
    # leaving the turntable free to place and rotate either figure.
    basis = Matrix(((1,0,0,0),(0,0,1,0),(0,-1,0,0),(0,0,0,1)))
    result = {}
    for rig in bpy.context.scene.objects:
        if rig.type != 'ARMATURE':
            continue
        pose = {}
        for bone in rig.pose.bones:
            m = basis @ bone.matrix @ bone.bone.matrix_local.inverted() @ basis.transposed()
            q = m.to_quaternion()
            if q.w < 0:
                q.negate()
            # Both studio poses stay in a single quaternion hemisphere.
            assert q.w > .71 and all(abs(s-1)<1.e-4 for s in m.to_scale())
            d = Quaternion((0,*m.translation)) @ q
            pose[bone.name] = [q.x,q.y,q.z,q.w,d.x*.5,d.y*.5,d.z*.5,d.w*.5]
        result[rig.name] = pose
    assert set(result)=={'Muguet-Full','Rowan-Full'}, result.keys()
    return result


def encode(path,pose=None):
    data = path.read_bytes()
    length = int.from_bytes(data[12:16],'little')
    model = json.loads(data[20:20+length])
    binary = memoryview(data)[28+length:]
    buffer = bytearray()

    def chunk(raw):
        buffer.extend(bytes(-len(buffer)%4))
        start = len(buffer)
        buffer.extend(raw)
        return [start,len(raw)]

    def read(index):
        info = model['bufferViews'][index]
        if info.get('byteStride'):
            raise ValueError('Expected tightly packed Blender buffers')
        pos = info.get('byteOffset',0)
        return binary[pos:pos+info['byteLength']]

    def attribute(i):
        # Blender can store only the affected vertices of a smile or a blink.
        acc = model['accessors'][i]
        typ = acc['componentType']
        n = struct.calcsize('<'+TYPES[typ])*COLUMNS[acc['type']]
        raw = bytearray(acc['count']*n)
        if 'bufferView' in acc:
            offset = acc.get('byteOffset',0)
            raw[:] = read(acc['bufferView'])[offset:offset+len(raw)]
        if 'sparse' in acc:
            change = acc['sparse']
            indices,values = change['indices'],change['values']
            index_bytes = read(indices['bufferView'])[indices.get('byteOffset',0):]
            updates = read(values['bufferView'])[values.get('byteOffset',0):]
            item = struct.Struct('<'+TYPES[indices['componentType']])
            for j in range(change['count']):
                k, = item.unpack_from(index_bytes,j*item.size)
                assert k<acc['count']
                raw[k*n:(k+1)*n] = updates[j*n:(j+1)*n]
        assert len(raw)==acc['count']*n
        return [*chunk(raw),typ]

    info = dict(parts=[],eyes=0,triangles=0)
    if pose:
        order = [model['nodes'][i]['name'] for i in model['skins'][0]['joints']]
        assert set(pose)==set(order) and len(order)==48
        info['bones'] = [x for key in order for x in pose[key]]
    for mesh in model['meshes']:
        for p in mesh['primitives']:
            index = p['material']
            mat = model['materials'][index]
            pbr = mat['pbrMetallicRoughness']
            bounds = model['accessors'][p['attributes']['POSITION']]
            if index==1:
                info['eyes'] = .5*(bounds['min'][1]+bounds['max'][1])
            info['triangles'] += model['accessors'][p['indices']]['count']//3
            fields = [attribute(p['attributes'][field]) for field in ('POSITION','NORMAL','TEXCOORD_0')]
            for target in p.get('targets',[]):
                fields.extend(attribute(target[s]) for s in ('POSITION','NORMAL'))
            part = dict(kind=index,attrs=fields,indices=attribute(p['indices']))
            if pose:
                part['skin'] = [attribute(p['attributes'][s]) for s in ('JOINTS_0','WEIGHTS_0')]
            if 'baseColorTexture' in pbr:
                texture = model['textures'][pbr['baseColorTexture']['index']]
                image = model['images'][texture['source']]
                assert image['mimeType']=='image/png'
                part['image'] = chunk(read(image['bufferView']))
            info['parts'].append(part)
    assert [p['kind'] for p in info['parts']]==list(range(6))
    assert model['meshes'][0]['extras']['targetNames']==['Blink','Open smile']
    assert model['meshes'][1]['extras']['targetNames']==['Blink','Side glance']
    encoded = base64.b64encode(zlib.compress(buffer,5)).decode('ascii')
    return json.dumps(info,separators=(',',':')),encoded


def build(root,poses=None):
    source = Path(__file__).with_name('traveler_viewer.html').read_text(encoding='utf-8-sig')
    for name in ('Muguet','Rowan'):
        path = root/name/(name+'-Full.glb')
        info,data = encode(path,poses[path.stem] if poses else None)
        source = source.replace('%%INFO_'+name+'%%',info).replace('%%DATA_'+name+'%%',data)
    assert '%%' not in source
    dest = root/'Viewer.html'
    dest.write_text(source,encoding='utf-8')
    print(dest.name,dest.stat().st_size,'bytes')


if __name__=='__main__':
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument('root',nargs='?',type=Path,default=Path('Build/Travelers'))
    blender = 'bpy' in sys.modules
    args = sys.argv[sys.argv.index('--')+1:] if blender else sys.argv[1:]
    root = ap.parse_args(args).root.resolve()
    build(root,studio_pose(root) if blender else None)
