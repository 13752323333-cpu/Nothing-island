"""Neutral-light turntable stills. Run on Petal.blend in a background session.
blender -b Blender/Player/Petal.blend -P Blender/neutral_portraits.py -- Build/Portrait 1800
The studio override is transient. It never writes back to the character file.
"""
import bpy,sys,math
from pathlib import Path
from mathutils import Vector,Matrix
args=sys.argv[sys.argv.index('--')+1:]
dest=Path(args[0]).resolve()
dest.mkdir(parents=True,exist_ok=True)
pixels=int(args[1]) if len(args)>1 else 1800
scene=bpy.context.scene
scene.frame_set(1)
scene.render.engine='CYCLES'
scene.view_settings.view_transform='Standard'
scene.view_settings.look='None'
scene.view_settings.exposure=0
scene.view_settings.gamma=1
scene.render.use_compositing=False
scene.render.use_sequencer=False
scene.render.resolution_percentage=100
scene.render.resolution_x=scene.render.resolution_y=pixels
scene.render.image_settings.file_format='PNG'
scene.render.image_settings.color_mode='RGB'
scene.render.film_transparent=False
scene.render.use_persistent_data=True
scene.cycles.use_denoising=False
scene.cycles.samples=6 if pixels<1000 else 160
scene.cycles.max_bounces=2
scene.cycles.diffuse_bounces=1
scene.cycles.transparent_max_bounces=12
scene.cycles.use_adaptive_sampling=False
for ob in scene.objects:
    if ob.type=='LIGHT':ob.hide_render=True

# Use the mesh's original albedos without the art-directed bands or rim.
for m in bpy.data.materials:
    if not m.name.startswith('ink.'):continue
    code=m.name[4:]
    if code in ('77A9BC','689FAE','FFFFFD'):continue
    nt=m.node_tree
    nt.nodes.clear()
    surface=nt.nodes.new('ShaderNodeBsdfDiffuse')
    if code in ('FFFEFD','FFFEFC'):
        tint=nt.nodes.new('ShaderNodeVertexColor')
        tint.layer_name='Opal'
        nt.links.new(tint.outputs['Color'],surface.inputs['Color'])
    else:surface.inputs['Color'].default_value=m.diffuse_color
    nt.links.new(surface.outputs[0],nt.nodes.new('ShaderNodeOutputMaterial').inputs[0])

world=scene.world.node_tree
world.nodes.clear()
def node(kind):return world.nodes.new('ShaderNode'+kind)
mix=node('MixShader')
world.links.new(node('LightPath').outputs['Is Camera Ray'],mix.inputs[0])
for i,value in enumerate((.56,.205)):
    bg=node('Background')
    bg.inputs[0].default_value=(value,value,value,1)
    world.links.new(bg.outputs[0],mix.inputs[i+1])
world.links.new(mix.outputs[0],node('OutputWorld').inputs[0])

light=bpy.data.lights.new('Softbox','AREA')
light.energy=48
light.shape='DISK'
light.size=3.25
light.color=(1,1,1)
key=bpy.data.objects.new('Neutral white',light)
scene.collection.objects.link(key)
cam=scene.camera
cam.data.type='ORTHO'
rig=next(o for o in scene.objects if o.type=='ARMATURE')
head=rig.pose.bones['BreezeHead']
pose=rig.matrix_world@head.matrix@head.bone.matrix_local.inverted()
for label,degrees,span,offset in [('Front',0,.655,-.005),('Angle',45,.797,-.190),('Side',90,.752,-.099)]:
    # Head local +Y points towards the camera in the frontal view.
    frame=pose.to_3x3()@Matrix.Rotation(-math.radians(degrees),3,'Z')
    forward=frame@Vector((0,1,0))
    left=frame@Vector((1,0,0))
    up=frame@Vector((0,0,1))
    focus=pose@Vector((0,offset,1.463))
    cam.location=focus+forward*4
    cam.rotation_euler=Matrix((-left,up,forward)).transposed().to_euler()
    cam.data.ortho_scale=span
    key.location=focus+forward*1.92+left*1.48+up*1.32
    key.rotation_euler=(focus-key.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(dest/(label+'.png'))
    bpy.ops.render.render(write_still=True)
