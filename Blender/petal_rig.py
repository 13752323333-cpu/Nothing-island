"""Build continuous skinned geometry, animation and the independent Unity payload."""
import struct
from mathutils import Matrix,Vector
from math import radians as rad
parts={}
tips={}
names=list(FAE_PARTS)
def bind():
    rig=bpy.data.objects.new("Lumen • Rig",bpy.data.armatures.new("Lumen rig"))
    scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active=rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for n,(parent,p) in FAE_PARTS.items():
        short=n[:-1];side=n[-1]
        child={'Step':'Calf','Calf':'Bare','Sleeve':'Elbow','Elbow':'Palm'}.get(short)
        if child:tail=FAE_PARTS[child+side][1]
        else:
            d={'Lumen':(0,0,175),'BreezeHead':(0,0,65),'Folded':(0,-20,-40),'Petals':(0,0,-44)}
            tail=p+Vector(d.get(n,{'Bare':(0,24,-9),'Veil':(0,-139,33),'Palm':(0,0,-22)}.get(short,(0,0,10))))*FAE_UNIT
        b=rig.data.edit_bones.new(n);b.head=p;b.tail=tail
        if parent:b.parent=rig.data.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    rig.data.display_type='STICK';rig.show_in_front=False
    rig.select_set(False)
    skin=library['Skin'][0]
    groups={n:skin.vertex_groups.new(name=n) for n in names}
    # Flood from each hand below the shoulder. The topology determines which
    # vertices move with a hand, even around the thumb and the lower ribs.
    neighbours=[[] for _ in skin.data.vertices]
    for e in skin.data.edges:
        a,b=e.vertices
        neighbours[a].append(b);neighbours[b].append(a)
    arm=set()
    for side in (-1,1):
        seed=max((v for v in skin.data.vertices if v.index not in garments),key=lambda v:side*v.co.x)
        queue=[seed.index];arm.add(seed.index)
        while queue:
            a=queue.pop()
            for ix in neighbours[a]:
                if ix in arm or skin.data.vertices[ix].co.z>=170*FAE_UNIT:continue
                arm.add(ix);queue.append(ix)
    assert all(skin.data.vertices[i].co.z>74*FAE_UNIT for i in arm)
    for v in skin.data.vertices:
        x,y,z=v.co/FAE_UNIT;k='R' if x>0 else 'L';x=abs(x)
        if v.index in garments:
            mode,side=garments[v.index]
            k='R' if side==1 else 'L'
            if mode=='sleeve':
                n,m,t='Sleeve'+k,'Elbow'+k,blend01((160-z)/24)
            else:
                n,m,t='Calf'+k,'Bare'+k,blend01((17-z+.19*max(0,y))/11)
        elif z>=197:
            n,m,t='Lumen','BreezeHead',blend01((z-199)/18)
        elif v.index in arm or (z>=170 and x>10):
            if z>161:
                n,m,t='Lumen','Sleeve'+k,blend01((x-11.8)/12.8+(185-z)/56)
                if z<175:
                    a=blend01((175-z)/5)
                    t=t*(1-a)+a*(1 if v.index in arm or x>18 else 0)
            elif z>123:n,m,t='Sleeve'+k,'Elbow'+k,blend01((157-z)/18)
            else:n,m,t='Elbow'+k,'Palm'+k,blend01((113-z)/12)
        elif z>87:
            n,m,t='Lumen','Step'+k,blend01((133-z)/24)
        elif z>25:
            n,m,t='Step'+k,'Calf'+k,blend01((75-z)/22)
        else:
            n,m,t='Calf'+k,'Bare'+k,blend01((15-z+.43*max(0,y))/14)
        if t<1:groups[n].add([v.index],1-t,'REPLACE')
        if t>0:groups[m].add([v.index],t,'REPLACE')
    # Preserve the label hierarchy independently of Blender parenting conventions.
    for n,(parent,p) in FAE_PARTS.items():
        b=rig.pose.bones[n]
        b.rotation_mode='QUATERNION'
        parts[n]=b
    for name,(ob,_) in library.items():
        if name!='Skin':
            p=FAE_PARTS[name][1]
            ob.data.transform(Matrix.Translation(p));ob.location=(0,0,0)
            ob.vertex_groups.new(name=name).add(list(range(len(ob.data.vertices))),1,'REPLACE')
        ob.parent=rig
        mod=ob.modifiers.new('Petal skin','ARMATURE');mod.object=rig
        ob.data.update()
    # The toe bounds come from the actual deformed foot, for both mirrored sides.
    for k in 'LR':
        tips[k]=[v.co.copy() for v in skin.data.vertices if v.co.z<.035 and (v.co.x>0)==(k=='R')]
    return rig

def unity_hero(path):
    # X,Z,Y is Unity space. Normal and paint are independent so the shader can
    # light the character without using the forest's baked vertex illumination.
    with path.open('wb') as f, path.with_name('LumenMotion.bytes').open('wb') as motion:
        motion.write(struct.pack('<4sI',b'WISP',len(swings)))
        def put(fmt,*a):f.write(struct.pack('<'+fmt,*a))
        put('4sII',b'LUM2',len(names),len(library))
        for n in names:
            parent,p=FAE_PARTS[n]
            q=p-FAE_PARTS[parent][1] if parent else p
            put('16si3f',n.encode(),names.index(parent) if parent else -1,q.x,q.z,q.y)
        for name,(ob,codes) in library.items():
            me=ob.data;me.calc_loop_triangles()
            lookup={};data=bytearray();indices=[]
            bloom=me.color_attributes.get("Bloom")
            # Use a single tessellation for the two skirt shapes. Independent
            # triangulation of a bent quad could swap two exported vertices.
            topo=library['Petals'][0].data if name=='Folded' else me
            opal=me.color_attributes.get('Opal')
            for t in topo.loop_triangles:
                for ix in t.vertices:
                    key=(ix,t.material_index)
                    if key not in lookup:
                        v=me.vertices[ix];p=v.co;n=v.normal
                        if name!='Skin':p=p-FAE_PARTS[name][1]
                        c=rgb(codes[t.material_index])
                        if opal and codes[t.material_index] in ('FFFEFD','FFFEFC'):
                            c=tuple(round(255*clamp01(ch)**(1/2.2)) for ch in opal.data[ix].color[:3])
                        if bloom and codes[t.material_index] in ('FFF2DF','FFF6ED','FFF1DA','E7B89A','FFF4DC'):
                            mix=bloom.data[ix].color[0]
                            c=tuple(round(a*(1-mix)+b*mix) for a,b in zip(c,(255,189,178)))
                        # Alpha is a material selector on the opaque head.
                        # Only facial skin receives the neutral diffuse term.
                        alpha=0 if name=='BreezeHead' and codes[t.material_index]=='FFFEFD' else 255
                        data.extend(struct.pack('<6f4B',p.x,p.z,p.y,n.x,n.z,n.y,*c,alpha))
                        if name=='Skin':
                            a=[(names.index(ob.vertex_groups[g.group].name),g.weight) for g in v.groups]
                            assert 1<=len(a)<=2 and abs(sum(w for _,w in a)-1)<.0001
                            data.extend(struct.pack('<BBf',a[0][0],a[-1][0],a[0][1]))
                        lookup[key]=len(lookup)
                    indices.append(lookup[key])
            put('16sII',name.encode(),len(lookup),len(indices));f.write(data)
            put('%dI'%len(indices),*indices)
            if name in swings:
                groups=swings[name]
                motion.write(struct.pack('<16sII',name.encode(),len(lookup),len(groups)))
                tags=[0]*len(me.vertices)
                for j,(start,stop,anchor,tip) in enumerate(groups,1):
                    origin=FAE_PARTS[name][1]
                    a=anchor*FAE_UNIT-origin;b=tip*FAE_UNIT-origin
                    assert (a-b).length>.008 and max(tags[start:stop])==0
                    tags[start:stop]=[j]*(stop-start)
                    motion.write(struct.pack('<6f',a.x,a.z,a.y,b.x,b.z,b.y))
                motion.write(bytes(tags[key[0]] for key in lookup))
                print('Motion',name,len(groups),'groups',sum(x!=0 for x in tags),'painted points',flush=True)
            print('PART',name,len(lookup),len(indices)//3,flush=True)

def pose_rig(angles,index,height):
    from mathutils import Euler
    def rotation(n):
        return Euler(tuple(map(rad,angles.get(n,(0,0,0)))),'ZXY' if n.startswith('Veil') else 'XYZ').to_matrix()
    for n,b in parts.items():
        basis=b.bone.matrix_local.to_3x3()
        b.rotation_quaternion=(basis.transposed()@rotation(n)@basis).to_quaternion()
        if n in ('Petals','Folded'):b.scale=(1,)*3 if (n=='Folded')==(index==7) else (.00001,)*3
    hip=FAE_PARTS['StepL'][1].copy();hip.x=0
    delta=hip-rotation('Lumen')@hip
    if index in (5,6):delta.z+=.14 if index==6 else .07
    else:
        minz=100
        for k in 'LR':
            matrix=Matrix.Translation(delta)@rotation('Lumen').to_4x4()
            for name in ('Step','Calf','Bare'):
                p=FAE_PARTS[name+k][1]
                matrix=matrix@Matrix.Translation(p)@rotation(name+k).to_4x4()@Matrix.Translation(-p)
            minz=min(minz,min((matrix@q).z for q in tips[k]))
        delta.z+=height-minz
    b=parts['Lumen'];b.location=b.bone.matrix_local.to_3x3().transposed()@delta

def key(frame):
    for n,b in parts.items():
        b.keyframe_insert(data_path='rotation_quaternion',frame=frame)
        if n in ('Petals','Folded','Gaze','Smile','Lids'):b.keyframe_insert(data_path='scale',frame=frame)
        if n=='Lumen':b.keyframe_insert(data_path='location',frame=frame)
