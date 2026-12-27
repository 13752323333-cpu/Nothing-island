"""Deformation weights, world placement and skeleton for the two travelers."""
from collections import defaultdict

import bpy
from mathutils import Matrix, Vector as V

import muguet as m
from muguet import vec, unit
from traveler_body import design, side, hand_point, foot_point, torso_weights, GROUND, SOLE, ANKLE, scale_body
from traveler_wings import point, wing_bone


def assign(body):
    head = {'Head':1.}
    for k,parts in enumerate(m.B):
        for part in parts:
            obj = part.o
            if part is body.base:
                attr = obj.data.attributes.new('Skin region','FLOAT','POINT')
                attr.data.foreach_set('value', part.skin)
                core = obj.data.attributes.new('Dressed surface','FLOAT','POINT')
                core.data.foreach_set('value', [1.]*len(part.v))
            groups = defaultdict(list)
            for j,v in enumerate(part.v):
                z = design(v).z
                if hasattr(part,'influences'):
                    influence = part.influences[j]
                elif hasattr(part,'follows'):
                    influence = part.follows
                elif k < 2 or (k==3 and z < 325):
                    influence = head
                elif k == 2 or part.name.startswith('Silk bow') or part.name=='Knot':
                    influence = head
                else:
                    influence = torso_weights(z)
                total = sum(influence.values())
                assert total>0 and len(influence)<=4, part.name
                for bone,weight in influence.items():
                    if weight > 1.e-6:
                        groups[bone,round(weight/total,6)].append(j)
            for (bone,weight),ids in groups.items():
                group = obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)
                group.add(ids,weight,'REPLACE')


def bind(body,tag):
    data = bpy.data.armatures.new(tag)
    rig = m.obj(tag,data,m.game)
    rig.show_in_front = True
    data.display_type = 'OCTAHEDRAL'
    data.pose_position = 'POSE'
    m.select(rig)
    bpy.ops.object.mode_set(mode='EDIT')
    def bone(label,parent,start,end,wing=False):
        b = data.edit_bones.new(label)
        arm = label.startswith(('UpperArm','Forearm','Hand','Index','Thumb','Ring','Middle','Little'))
        b.head = vec(start if wing else scale_body(start,arm))
        b.tail = vec(end if wing else scale_body(end,arm))
        if parent:
            b.parent = data.edit_bones[parent]
            b.use_connect = (b.head-b.parent.tail).length<1e-6
        return b
    bone('Root',None,(0,632,GROUND),(0,632,1030)).use_deform = False
    bone('Hips','Root',(0,637,620),(0,634,558))
    bone('Spine','Hips',(0,634,558),(0,635,490))
    bone('Chest','Spine',(0,635,490),(0,629,384))
    bone('Neck','Chest',(0,629,384),(0,624,323))
    bone('Head','Neck',(0,624,323),(0,632,170))
    for s in (1,-1):
        t = side(s)
        shoulder, elbow, wrist = (s*84,637,408),(s*137,632,555),(s*187,610,668)
        bone('Clavicle'+t,'Chest',(s*17,632,389),shoulder)
        bone('UpperArm'+t,'Clavicle'+t,shoulder,elbow)
        bone('Forearm'+t,'UpperArm'+t,elbow,wrist)
        bone('Hand'+t,'Forearm'+t,wrist,hand_point(s,1,0,710))
        hip,knee,ankle = (s*41,637,622),(s*52,622,830),foot_point(s,*ANKLE)
        bone('Thigh'+t,'Hips',hip,knee)
        bone('Shin'+t,'Thigh'+t,knee,ankle)
        bone('Foot'+t,'Shin'+t,ankle,foot_point(s,0,578,1091))
        bone('Toes'+t,'Foot'+t,foot_point(s,0,578,1091),foot_point(s,0,540,1096))
        bone('Petal'+t,'Hips',(s*39,632,537),(s*93,634,706))
        for upper in (True,False):
            bone(wing_bone(s,upper),'Chest',point(s,upper,0,0),point(s,upper,.81,0),wing=True)
    for label,spec in body.joints.items():
        bone(label,*spec)
    bpy.ops.object.mode_set(mode='OBJECT')
    for obj in m.low:
        assert all(group.name in data.bones for group in obj.vertex_groups), obj.name
        obj.parent = rig
        deform = obj.modifiers.new('Skeleton','ARMATURE')
        deform.object = rig
        deform.use_deform_preserve_volume = True
        obj.modifiers.move(len(obj.modifiers)-1,0)
    return rig


def translate(rig):
    # Set the soles on Z=0 in mesh and rest-bone coordinates, preserving all morphs.
    offset = V((0,0,(SOLE-473)*unit))
    shift = Matrix.Translation(offset)
    rig.data.transform(shift)
    rig.data.update_tag()
    for o in m.low:
        o.data.transform(shift,shape_keys=True)
        o.data.update()
    for collection in (m.clay,m.paths):
        for o in collection.objects:
            if not o.name.startswith('Section'):
                o.location += offset
    bpy.context.view_layer.update()
    # Hair curves are expressed in portrait coordinates. Use the actual
    # rest bone tail as the attachment frame, even if Blender has not yet
    # evaluated the new armature location after lifting the rig.
    head = rig.data.bones['Head']
    attach = head.matrix_local @ Matrix.Translation((0, head.length, 0))
    for o in m.scene.objects:
        if o.type != 'CURVES':
            continue
        o.parent = rig
        o.parent_type = 'BONE'
        o.parent_bone = 'Head'
        o.matrix_parent_inverse = attach.inverted()
        o.matrix_basis = shift
    bpy.context.view_layer.update()
