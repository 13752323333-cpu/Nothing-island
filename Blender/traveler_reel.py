"""Assemble the 24 fps side-by-side Unity motion review. Blender 5.3."""
import struct
import sys
from pathlib import Path

import bpy


def encode(folder, output):
    # A parent Orbit directory means the three consecutive turns. Hold
    # separate strips so the identical frame names resolve in each folder.
    if (folder / 'Face' / 'Orbit0001.png').is_file():
        sources = [(folder / part,'Orbit',288) for part in ('Face','Hand','Foot')]
    else:
        # The client and the editor both use Glide####. The 12 s
        # selection capture must never shorten an incomplete 18 s glide.
        glide_count = 288 if output.stem == 'Entrance' else 432
        sources = [(folder,label,n) for label,n in (
            ('Orbit',288),('Gesture',1152),('Detail',384),('Glide',glide_count))
            if (folder / (label+'0001.png')).is_file()]
        if len(sources)!=1:
            raise ValueError(f'Expected a single sequence in {folder}')
    for source,prefix,count in sources:
        if (source / f'{prefix}{count+1:04d}.png').exists():
            raise ValueError(f'Unexpected frames after {prefix}{count:04d} in {source}')
    frames = [source / f'{prefix}{i:04d}.png' for source,prefix,count in sources
              for i in range(1, count+1)]
    for path in frames:
        with path.open('rb') as src:
            header = src.read(24)
        if header[:8] != b'\x89PNG\r\n\x1a\n' or struct.unpack('>II', header[16:]) != (1920, 1080):
            raise ValueError(f'Invalid frame {path}')
        if path.stat().st_size < 100000:
            raise ValueError(f'Blank frame {path}')
    output.parent.mkdir(exist_ok=True, parents=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.frame_start, scene.frame_end = 1, len(frames)
    render = scene.render
    render.resolution_x, render.resolution_y = 1920, 1080
    render.resolution_percentage = 100
    render.fps = 24
    render.use_sequencer = True
    scene.view_settings.view_transform = 'Standard'
    scene.sequencer_colorspace_settings.name = 'sRGB'
    editor = scene.sequence_editor_create()
    start = 0
    for source,prefix,count in sources:
        strip = editor.strips.new_image('Unity • '+source.name, str(frames[start]), 1, start+1)
        for path in frames[start+1:start+count]:
            strip.elements.append(path.name)
        strip.frame_final_duration = count
        start += count
    render.image_settings.media_type = 'VIDEO'
    render.image_settings.file_format = 'FFMPEG'
    render.ffmpeg.format = 'MPEG4'
    render.ffmpeg.codec = 'H264'
    render.ffmpeg.constant_rate_factor = 'PERC_LOSSLESS'
    render.ffmpeg.audio_codec = 'NONE'
    render.filepath = str(output)
    bpy.ops.render.render(animation=True)
    movie = bpy.data.movieclips.load(str(output))
    assert tuple(movie.size) == (1920, 1080) and movie.frame_duration == len(frames)
    assert abs(movie.fps - 24) < .01
    print('Verified', output.name, tuple(movie.size), movie.frame_duration, 'frames at', movie.fps, 'fps')


if __name__ == '__main__':
    source, target = sys.argv[sys.argv.index('--') + 1:]
    encode(Path(source).resolve(), Path(target).resolve())
