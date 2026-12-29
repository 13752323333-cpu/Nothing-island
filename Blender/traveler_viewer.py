"""Build the standalone, offline inspection page from the two exported GLBs.

Plain Python packages the neutral rig with expressions. Run in Blender to
include the companion studio's hovering pose and skinning weights as well.
The .glb files remain the portable source of the skins and full materials.
"""
import argparse
import base64
import json
from math import atan2, hypot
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
    skin = model['skins'][0]
    order = [model['nodes'][i]['name'] for i in skin['joints']]
    assert len(order)==66
    if pose:
        assert set(pose)==set(order)
        info['bones'] = [x for key in order for x in pose[key]]

    # Derive close-up centres from the joints in the GLB rather than pixel
    # coordinates. Index only the requested limb, using its original vertices.
    binds = model['accessors'][skin['inverseBindMatrices']]
    matrices = read(binds['bufferView'])
    def joint(name):
        i = order.index(name)
        m = struct.unpack_from('<16f',matrices,binds.get('byteOffset',0)+64*i)
        return [-sum(m[4*k+j]*m[12+j] for j in range(3)) for k in range(3)]
    def focus(first,last,fraction):
        return [a+(b-a)*fraction for a,b in zip(joint(first),joint(last))]
    info['focus'] = {}
    for label,bone,end,reach in (('hand','Hand.L','MiddleTip.L',.53),('foot','Foot.R','Third.R',.398)):
        center = focus(bone,end,reach)
        if label=='foot':
            center[1] -= .011
        else:
            # Aim at the back of the fitted hand. The two wrists have
            # different rest rolls. The studio pose is undone in the shader.
            def axis(first,last):
                return [b-a for a,b in zip(joint(first),joint(last))]
            a,b,c = axis(bone,'Middle.L')
            u,v,w = axis('Index.L','Little.L')
            x,y,z = b*w-c*v, c*u-a*w, a*v-b*u
            info['handAngles'] = [atan2(-x,z),atan2(y,hypot(x,z))]
            center[2] += .007
        info['focus'][label] = [center]
        if pose:
            from mathutils import Quaternion,Vector
            x,y,z,w,i,j,k,l = pose[bone]
            q = Quaternion((w,x,y,z))
            delta = Quaternion((l,i,j,k)) @ q.conjugated()
            moved = q @ Vector(center) + Vector((delta.x,delta.y,delta.z))*2
            info['focus'][label].extend((list(moved),[-x,-y,-z,w]))

    def cutaways(primitive):
        # Include enough forearm or shin to keep the crop outside the camera.
        # Split along triangle boundaries. The GLB remains intact.
        joints = model['accessors'][primitive['attributes']['JOINTS_0']]
        fmt = '<4'+TYPES[joints['componentType']]
        weights = read(joints['bufferView'])[joints.get('byteOffset',0):]
        names = [order[indices[0]] for indices in struct.iter_unpack(fmt,weights)]
        indices = model['accessors'][primitive['indices']]
        kind = indices['componentType']
        fmt = '<3'+TYPES[kind]
        triangles = read(indices['bufferView'])[indices.get('byteOffset',0):]
        result = {}
        for key,side,roots in [
            ('hand','.L',('Forearm','Hand','Index','Middle','Ring','Little','Thumb')),
            ('foot','.R',('Shin','Foot','Toes','Hallux','Second','Third','Fourth','Fifth'))]:
            member = [n.endswith(side) and n.startswith(roots) for n in names]
            ids = [struct.pack(fmt,a,b,c) for a,b,c in struct.iter_unpack(fmt,triangles)
                   if member[a] and member[b] and member[c]]
            assert len(ids)>2400
            result[key] = [*chunk(b''.join(ids)),kind]
        return result
    pictures = {}
    slots = {n['mesh']:n['name'][:2] for n in model['nodes'] if 'mesh' in n}
    for mesh_id,mesh in enumerate(model['meshes']):
        for p in mesh['primitives']:
            index = p['material']
            mat = model['materials'][index]
            pbr = mat['pbrMetallicRoughness']
            bounds = model['accessors'][p['attributes']['POSITION']]
            if index==1:
                info['eyes'] = .5*(bounds['min'][1]+bounds['max'][1])
            info['triangles'] += model['accessors'][p['indices']]['count']//3
            fields = [attribute(p['attributes'][field]) for field in ('POSITION','NORMAL','TEXCOORD_0')]
            if index in (0,1):
                for target in p.get('targets',[]):
                    fields.extend(attribute(target[s]) for s in ('POSITION','NORMAL'))
            part = dict(kind=index,slot=slots[mesh_id],attrs=fields,indices=attribute(p['indices']))
            # The second UV pair is oral light on the face, or a wrist
            # and ankle falloff on new bodies. Older bodies start at UV2.
            extra = (slots[mesh_id]=='04' and 'TEXCOORD_3' in p['attributes'])
            if (index==0 or extra) and 'TEXCOORD_1' in p['attributes']:
                part['detail']=attribute(p['attributes']['TEXCOORD_1'])
            start=2 if index==0 or extra else 1
            if slots[mesh_id] in ('01','04') and f'TEXCOORD_{start+1}' in p['attributes']:
                part['light']=[attribute(p['attributes'][f'TEXCOORD_{j}']) for j in (start,start+1)]
            if slots[mesh_id]=='04':
                part['details'] = cutaways(p)
            if pose:
                part['skin'] = [attribute(p['attributes'][s]) for s in ('JOINTS_0','WEIGHTS_0')]
            if 'baseColorTexture' in pbr:
                texture = model['textures'][pbr['baseColorTexture']['index']]
                image = model['images'][texture['source']]
                assert image['mimeType']=='image/png'
                view = image['bufferView']
                if view not in pictures:
                    pictures[view] = chunk(read(view))
                part['image'] = pictures[view]
            info['parts'].append(part)
    assert [p['kind'] for p in info['parts']]==[0,1,2,3,4,5,3,3]
    assert [p['slot'] for p in info['parts']]==['01','02','03','04','05','05','06','07']
    assert model['meshes'][0]['extras']['targetNames']==['Blink','Open smile']
    assert model['meshes'][1]['extras']['targetNames']==['Blink','Side glance']
    encoded = base64.b64encode(zlib.compress(buffer,5)).decode('ascii')
    return json.dumps(info,separators=(',',':')),encoded


def build(root,poses=None,orbits=False):
    source = Path(__file__).with_name('traveler_viewer.html').read_text(encoding='utf-8-sig')
    for name in ('Muguet','Rowan'):
        path = root/name/(name+'-Full.glb')
        info,data = encode(path,poses[path.stem] if poses else None)
        source = source.replace('%%INFO_'+name+'%%',info).replace('%%DATA_'+name+'%%',data)
    assert '%%' not in source
    if orbits:
        source = source.replace('<body>','<body class="orbit">')
    dest = root/('Orbit.html' if orbits else 'Viewer.html')
    dest.write_text(source,encoding='utf-8')
    print(dest.name,dest.stat().st_size,'bytes')


if __name__=='__main__':
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument('root',nargs='?',type=Path,default=Path('Build/Travelers'))
    ap.add_argument('--orbits',action='store_true',help='Open directly on a synchronized portrait turntable')
    blender = 'bpy' in sys.modules
    args = sys.argv[sys.argv.index('--')+1:] if blender else sys.argv[1:]
    options = ap.parse_args(args)
    root = options.root.resolve()
    build(root,studio_pose(root) if blender else None,options.orbits)
