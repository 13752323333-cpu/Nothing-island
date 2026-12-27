"""Render four independent orthographic cameras per study from the actual game source.
No change to UVs, materials, weights or shape keys is saved to either .blend file.
"""
import sys
from pathlib import Path
from math import cos, radians, sin

import bpy
from mathutils import Matrix, Vector as V

sys.dont_write_bytecode = True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from traveler_studio import light, palm_axes, renderer, stage
from traveler_details import isolate


def study(root,name,region,gpu,draft=False):
    assert region in ('Head','Hand','Foot','Front') and name in ('Muguet','Rowan')
    bpy.ops.wm.open_mainfile(filepath=str(root/name/(name+'-Full.blend')))
    scene = bpy.context.scene
    samples = 5 if draft else 32
    width,height = (432,486) if draft else (1792,2016)
    if region=='Front':
        width,height = (544,928) if draft else (1680,2880)
    renderer(scene,gpu,width,height,samples)
    dest = root/('TrialViews' if draft else 'Views')/name
    dest.mkdir(exist_ok=True,parents=True)
    group = next(c for c in scene.collection.children if c.name.startswith('01 |'))
    rig = next(o for o in group.objects if o.type=='ARMATURE')
    parts = sorted((o for o in group.objects if o.type=='MESH'),key=lambda o:o.name)
    assert len(parts)==7
    # Use the exported cage for silhouette checks. Do not smooth away
    # differences the player can actually see at the wrist or lips.
    for mesh in parts:
        for mod in mesh.modifiers:
            if mod.type=='SUBSURF':
                mod.show_render=False
    lens = bpy.data.cameras.new('Orthographic study')
    lens.type='ORTHO'
    lens.sensor_fit='VERTICAL'
    lens.clip_start=.01
    camera=stage(scene,'Detail',lens,(0,0,0))
    scene.camera=camera
    vertical=V((0,0,1))
    lamps=[]

    def snap(index,center,normal,up,height,far=5.):
        z=normal.normalized()
        x=up.cross(z).normalized()
        y=z.cross(x).normalized()
        basis=Matrix([x,y,z]).transposed()
        camera.location=center+z
        camera.rotation_euler=basis.to_euler()
        lens.ortho_scale=height
        lens.clip_end=1+far
        for lamp in lamps:
            lamp.hide_render=True
        if region in ('Hand','Foot'):
            for nm,p,color,power,size in (
                ('Softbox',(-.275,.245,.324),(1.,.887,.825),2.55,.227),
                ('Fill',(.311,.041,.219),(.865,.931,1.),.32,.29),
                ('Edge',(.264,.181,-.212),(1.,.972,.919),1.46,.164)):
                lamps.append(light(scene,nm,center+basis@V(p),color,power,size,center))
        scene.render.filepath=str(dest/(region+str(index)+'.png'))
        bpy.ops.render.render(write_still=True)
        print('Independent view',name,region,index,flush=True)

    if region in ('Head','Front'):
        parts[4].hide_render=True
        # Keep the saved smile identical through the whole turn.
        for part in parts[:2]:
            for key in part.data.shape_keys.key_blocks[1:]:
                if key.name!='Open smile':
                    key.value=0.
        if region=='Front':
            # Height and baseline are shared. The opaque base layer stays
            # visible when the outer wardrobe slots and wings are turned off.
            parts[5].hide_render=parts[6].hide_render=True
            snap('',vertical*.745,V((0,-1,0)),vertical,1.602)
            return
        center=V((0,0,(scene['Design sole']-258)*.0015))
        for index,angle in enumerate((0,17,90,180),1):
            a=radians(angle)
            # Centre the visible extent, including both ear tips.
            target=center+V((.024,0,0)) if index==2 else center
            snap(index,target,V((sin(a),-cos(a),0)),vertical,.487)
        # A separate comparison with the closed-lip profile. The four
        # standard views and the saved scene retain the live expression.
        key=parts[0].data.shape_keys.key_blocks['Open smile']
        smile=key.value
        try:
            key.value=0.
            snap('Rest',center,V((1,0,0)),vertical,.487)
        finally:
            key.value=smile
        return

    for ob in scene.objects:
        if ob.type in ('MESH','CURVES','LIGHT'):
            ob.hide_render=True
    scene.view_settings.exposure=-.14
    hand=region=='Hand'
    tag='.L' if hand else '.R'
    part=isolate(group,parts[3],tag,hand)
    def joint(label):
        return rig.data.bones[label+tag].head_local
    if hand:
        wrist=joint('Hand')
        _,front,up=palm_axes(rig,tag)
        points=[v.co-wrist for v in part.data.vertices if (v.co-wrist).dot(up)>=0]
        reach=max(v.dot(up) for v in points)
        height=reach*1.42
        # First show the hand hanging from the forearm in the neutral pose.
        # The other cameras use the wrist axis for unambiguous nail/palm views.
        end=wrist+up*(reach*.5)
        snap(1,end+vertical*(height*.073),V((-.18,-1,.095)),vertical,height*1.06)
        for index,angle in enumerate((0,-72,-180),2):
            normal=Matrix.Rotation(radians(angle),3,up)@front
            side=up.cross(normal).normalized()
            spread=[v.dot(side) for v in points]
            center=wrist+side*((min(spread)+max(spread))*.5)+up*(reach-.42*height)
            snap(index,center,normal,up,height)
    else:
        ankle=joint('Foot')
        fore=joint('Third')-ankle
        fore.z=0
        fore.normalize()
        inside=vertical.cross(fore).normalized()
        vertices=[v.co for v in part.data.vertices if v.co.z<ankle.z+.034]
        along=[v.dot(fore) for v in vertices]
        span=[v.dot(inside) for v in vertices]
        length=max(along)-min(along)
        center=fore*((max(along)+min(along))*.5)+inside*((min(span)+max(span))*.5)
        # Both soles are level in the first view. A separate copy keeps
        # the opposite foot out of the arch and sole detail cameras.
        opposite=isolate(group,parts[3],'.L',False)
        plinth=next(ob for ob in scene.objects if ob.name.startswith('Plinth'))
        plinth.hide_render=False
        plinth.scale=(2.8,2.8,1.)
        paired=V((0,center.y,length*.39))
        snap(1,paired,V((.39,-1,.41)),vertical,length*2.17)
        plinth.hide_render=True
        opposite.hide_render=True
        snap(2,center+vertical*length*.29,fore*.69+inside*.65+vertical*.46,vertical,length*1.33)
        snap(3,center+vertical*length*.281,inside+vertical*.052,vertical,length*1.32)
        snap(4,center,-vertical,fore,length*1.32,ankle.z+.011)


if __name__=='__main__':
    args=sys.argv[sys.argv.index('--')+1:]
    root=Path(args[0]).resolve()
    names=[v for v in args[1:] if v in ('Muguet','Rowan')] or ['Muguet','Rowan']
    regions=[v for v in args[1:] if v in ('Head','Hand','Foot','Front')] or ['Head','Hand','Foot']
    for region in regions:
        for name in names:
            study(root,name,region,'--optix' in args,'--draft' in args)
