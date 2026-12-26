"""An eight-second, silent, side-by-side inspection turn from the baked rigs.

blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_turn.py -- Build/Travelers --optix --movie
"""
from math import sin, cos, tau
from pathlib import Path
import sys

import bpy
from mathutils import Matrix
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0,str(Path(__file__).resolve().parent))
import traveler_studio as studio
from verify_muguet import coordinates

FRAMES = 192
HEIGHT = 1.726
WIDTH = HEIGHT*16./9.


def rotate(arm, models, man):
    # Rotate about a point between the body and the swept wings. This keeps
    # the whole silhouette in its half of the image, even in full profile.
    for bone in arm.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
    for ob in models[:2]:
        for key in ob.data.shape_keys.key_blocks[1:]:
            key.value = 0.
    side = 1 if man else -1
    keys = [o.data.shape_keys.key_blocks for o in models[:2]]
    xyz = np.vstack([coordinates(o.data.vertices) for o in models])
    safe = []
    for frame in range(1,FRAMES+2):
        u = (frame-1)/FRAMES*tau
        a = -side*(u-.36*sin(u))
        offset = .25*WIDTH*side+.265*sin(a)
        arm.rotation_euler = (0,0,a)
        arm.location = (offset,0,0)
        arm.keyframe_insert(data_path='rotation_euler',frame=frame)
        arm.keyframe_insert(data_path='location',frame=frame)
        # The face and corneal cap have separate but simultaneous blink keys.
        blink = 0.
        for at in ((18,171) if man else (10,181)):
            blink = max(blink, max(0.,1-abs(frame-at)/3.)**.82)
        for block in keys:
            block['Blink'].value = blink
            block['Blink'].keyframe_insert(data_path='value',frame=frame)
        happy = (.84 if man else 1.)*max(0.,(cos(a)-.05)/.95)**1.14
        keys[0]['Open smile'].value = happy
        keys[0]['Open smile'].keyframe_insert(data_path='value',frame=frame)
        projected = (xyz[:,0]*cos(a) - xyz[:,1]*sin(a) + offset)*side
        safe.append(min(projected.min(),WIDTH/2-projected.max()))
    assert min(safe)>.025, (arm.name,min(safe))
    print(arm.name, 'complete turn, minimum horizontal clearance',round(float(min(safe)),4),flush=True)


def scene_for_turn(root, gpu):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.name = 'Turning leaves'
    studio.renderer(scene,gpu,1600,900,6)
    scene.cycles.max_bounces = 3
    scene.cycles.use_adaptive_sampling = False
    scene.render.use_persistent_data = True
    scene.render.fps = 24
    scene.frame_start = 1
    scene.frame_end = FRAMES
    for name in studio.NAMES:
        path = root/name/(name+'-Full.blend')
        man = name=='Rowan'
        arm,mesh = studio.guest(scene,path,man)
        rotate(arm,mesh,man)
    # Subpixel flyaways belong to the still camera. The turn shows the
    # character's 3D hair locks, with all seven skinned objects visible.
    for o in scene.objects:
        if o.type=='CURVES':
            o.hide_render = True
    studio.clearing(scene)
    data = bpy.data.cameras.new('Review lens')
    data.type = 'ORTHO'
    data.sensor_fit = 'VERTICAL'
    data.ortho_scale = HEIGHT
    data.clip_start = .01
    scene.camera = studio.stage(scene,'Review',data,(0,-4.,.977),(0,0,.757))
    scene.frame_set(1)
    bpy.context.view_layer.update()
    assert len([im for im in bpy.data.images if im.packed_file])==46
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            space = area.spaces.active
            space.region_3d.view_perspective = 'CAMERA'
            space.region_3d.view_camera_zoom = 6
            space.overlay.show_overlays = False
            space.shading.color_type = 'TEXTURE'
            space.shading.show_specular_highlight = False
    return scene


def video(scene):
    r = scene.render
    r.image_settings.media_type = 'VIDEO'
    r.image_settings.file_format = 'FFMPEG'
    r.ffmpeg.format = 'MPEG4'
    r.ffmpeg.codec = 'H264'
    r.ffmpeg.constant_rate_factor = 'PERC_LOSSLESS'
    r.ffmpeg.audio_codec = 'NONE'
    r.filepath = '//Turn.mp4'


def render(argv):
    root = Path(argv[0]).resolve()
    scene = scene_for_turn(root,'--optix' in argv)
    if '--review' in argv:
        for n in (1,33,58,97,139):
            scene.frame_set(n)
            scene.render.filepath = str(root/('Turn%03d.png'%n))
            bpy.ops.render.render(write_still=True)
        scene.frame_set(1)
    if '--movie' in argv or '--save' in argv:
        video(scene)
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=str(root/'Turn.blend'),compress=True)
        if '--movie' in argv:
            bpy.ops.render.render(animation=True)


if __name__=='__main__':
    render(sys.argv[sys.argv.index('--')+1:])
