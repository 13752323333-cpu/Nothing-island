"""Generate the animated copy of the portrait. Never write into the static asset.
blender -b --factory-startup --python-exit-code 1 -P Blender/muguet_motion.py -- Build/MuguetPearl --optix --review --movie
"""
import bpy, sys, math
from math import sin, cos, radians, tau
from pathlib import Path

args=sys.argv[sys.argv.index('--')+1:]
out=Path(args[0]).resolve()
bpy.ops.wm.open_mainfile(filepath=str(out/'Muguet.blend'))
scene=bpy.context.scene
stem=f"Muguet-{scene.get('Edition',7):02d}-Motion"
bpy.context.preferences.filepaths.save_version=0
group=next(c for c in scene.collection.children if c.name.startswith('01 '))
face,eyes,hair,dress=sorted(group.objects,key=lambda o:o.name)
assert scene['Low triangles']==sum(2*len(o.data.polygons) for o in group.objects)
unit=.0015
studio=next(c for c in scene.collection.children if c.name.startswith('02 '))
rig=bpy.data.objects.new('Muguet | Motion',bpy.data.armatures.new('Breath and turn'))
studio.objects.link(rig)
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.object.mode_set(mode='EDIT')
bones=rig.data.edit_bones

def hinge(label,base,parent=None):
    b=bones.new(label)
    b.head=(0,0,(473-base)*unit);b.tail=(0,.036,(473-base)*unit)
    b.parent=parent
    return b

chest=hinge('Chest',446)
hinge('Nape',339,chest)
bpy.ops.object.mode_set(mode='OBJECT')
rig.hide_render=True
rig.data.display_type='STICK'
# Root the short accents at the neck hinge in its rest pose. The longer
# portrait-only curves follow neither the shoulder blend nor Wind, so leave
# those out of motion renders. The animated mesh includes its own wisps.
bpy.context.view_layer.update()
for strand in scene.objects:
    if strand.type!='CURVES' or not strand.name.startswith('Flyaways • '):continue
    if strand.name.endswith('Back'):
        strand.hide_render=strand.hide_viewport=True
        continue
    strand.parent=rig
    strand.parent_type='BONE'
    strand.parent_bone='Nape'
    bpy.context.view_layer.update()
    strand.matrix_parent_inverse=strand.matrix_world.inverted()
def smooth(x):
    x=min(1.,max(0.,x))
    return x*x*(3-2*x)

for obj in (face,eyes,hair,dress):
    chest=obj.vertex_groups.new(name='Chest')
    head=obj.vertex_groups.new(name='Nape')
    for v in obj.data.vertices:
        z=473-v.co.z/unit
        # The lily goes with the skull. Fade the plait to the cape at the shoulder.
        if obj==dress:f=float(z<288)
        elif obj==face:f=smooth((371-z)/28)
        elif obj==eyes:f=1.
        else:f=smooth((383-z)/84)
        if f>0:head.add([v.index],f,'REPLACE')
        if f<1:chest.add([v.index],1-f,'REPLACE')
    mod=obj.modifiers.new("Portrait hinges",'ARMATURE');mod.object=rig
    mod.use_deform_preserve_volume=True

# A travelling wave crosses the free ends. Preserve the front plait, clasp
# and ribbon knot. The shoulder roots share the same neck weights as the face.
hair.shape_key_add(name='Basis')
sway=hair.shape_key_add(name='Wind')
sway.slider_min=-1.
for v in sway.data:
    x,y,z=v.co/unit
    s=smooth((178-z)/136)*smooth((y-8)/55)
    v.co.x+=unit*10.8*s
    v.co.y+=unit*1.76*s*cos(x*.065)
    v.co.z+=unit*1.41*s*sin(x*.047)

body=rig.pose.bones['Chest'];neck=rig.pose.bones['Nape']
body.rotation_mode=neck.rotation_mode='XYZ'
fps=20
scene.render.fps=fps;scene.render.fps_base=1
scene.frame_start=1;scene.frame_end=12*fps
scene.timeline_markers.clear()
for fr,title in [(1,'01 | Breathe'),(22,'Blink'),(39,'Listen'),(81,'02 | Push off'),(103,'Glide'),(124,'Bank'),(143,'Settle'),(161,'03 | Look back'),(195,'Nod'),(219,'Smile')]:
    scene.timeline_markers.new(title,frame=fr)
def keyed(control,key,val,frame):
    setattr(control,key,val)
    control.keyframe_insert(data_path=key,frame=frame)
def bell(t,c,width):
    return smooth(1-abs(t-c)/width)
def pulse(t,a,b,c,d):
    return smooth((t-a)/(b-a))-smooth((t-c)/(d-c))
def animate(fr):
    t=((fr-1)%(12*fps))/fps
    p=t*tau/4
    breath=sin(p); exhale=1-cos(p)
    hear=pulse(t,1.18,1.97,2.64,3.8)
    dart=pulse(t,4.15,4.74,6.73,7.86)
    dip=bell(t,4.29,.26)+.66*bell(t,7.4,.47)
    bank=bell(t,5.86,.99)
    return_look=pulse(t,8.12,8.91,9.43,10.71)
    nod=bell(t,9.78,.55)
    smile=bell(t,10.84,.84)
    turn=-11*hear+9*bank+12*return_look-4*smile
    keyed(body,'location',(unit*2.9*bank,0,unit*(1.62*breath+2.7*dart-2.7*dip)),fr)
    keyed(body,'rotation_euler',tuple(map(radians,(.46*breath+2.2*dart+1.53*dip,-.58*exhale+2.25*bank,.19*turn))),fr)
    keyed(neck,'rotation_euler',tuple(map(radians,(-.68*exhale-3.1*hear-3*dart+4*dip+6.7*nod-3*smile,
          .75*breath-6*hear+4.48*bank+3.2*return_look-3*smile,turn))),fr)
    shut=max(bell(t,c,w) for c,w in [(1.05,.15),(3.04,.13),(4.3,.15),(7.4,.16),(8.4,.13),(9.75,.28),(11.36,.12)])
    for o in (face,eyes):keyed(o.data.shape_keys.key_blocks['Blink'],'value',shut,fr)
    keys=face.data.shape_keys.key_blocks
    if 'Open smile' in keys:
        keyed(keys['Open smile'],'value',smile,fr)
    else:
        keyed(keys['Soft smile'],'value',.36+.48*hear+.27*dart+.47*nod-.34*smile,fr)
    keyed(sway,'value',.21*sin(2*p)+.15*sin(p)+.42*bell(t,6.13,.85)-.31*bell(t,7.48,.4)+.22*bell(t,2.45,.92),fr)

for f in range(1,scene.frame_end+2):animate(f)
scene.frame_set(1)
scene.camera=bpy.data.objects['Front']
scene.render.filepath='//Motion-'
scene['Loop ranges']='1-80 idle | 81-160 glide | 161-240 return'
scene['Profile matching']='Frame 1 is the resting pose. Use frame 218 for the open smile.'
rig.hide_set(True)
bpy.context.view_layer.objects.active=face
face.select_set(True)
dst=out/(stem+'.blend')
bpy.ops.wm.save_as_mainfile(filepath=str(dst),compress=True)
bpy.ops.wm.open_mainfile(filepath=str(dst))
scene=bpy.context.scene
if '--optix' in args:
    cycles=bpy.context.preferences.addons['cycles'].preferences
    if any(d.type=='OPTIX' for d in cycles.get_devices_for_type('OPTIX')):
        cycles.compute_device_type='OPTIX'
        for dev in cycles.devices:dev.use=dev.type=='OPTIX'
        scene.cycles.device='GPU'
if '--review' in args or '--movie' in args:
    scene.render.use_persistent_data=True
    scene.cycles.samples=7;scene.cycles.max_bounces=5
    scene.render.resolution_x=480;scene.render.resolution_y=660
    if '--review' in args:
        for f in (1,22,44,86,118,149,183,196,218):
            scene.frame_set(f);scene.render.filepath=str(out/f'Pose{f:03d}.png')
            bpy.ops.render.render(write_still=True)
    if '--movie' in args:
        r=scene.render
        r.image_settings.media_type='VIDEO';r.image_settings.file_format='FFMPEG'
        r.ffmpeg.format='MPEG4';r.ffmpeg.codec='H264';r.ffmpeg.constant_rate_factor='HIGH'
        r.ffmpeg.audio_codec='NONE'
        r.filepath=str(out/(stem+'.mp4'))
        bpy.ops.render.render(animation=True)
