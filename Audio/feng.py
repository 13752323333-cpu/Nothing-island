"""Prepare the private ElevenLabs takes for Feng. Run from the Unity root.

Each take is a numbered MP3 plus a UTF-8 JSON list of reviewed cuts:
[[start_seconds, end_seconds, exact_subtitle], ...]. No API key at runtime.
"""
import argparse
import json
import math
from pathlib import Path
import re
import subprocess
import wave

import numpy as np
from imageio_ffmpeg import get_ffmpeg_exe

RATE = 32000
FF = get_ffmpeg_exe()


def decode(*args):
    raw = subprocess.check_output([FF, '-v', 'error', '-nostdin', *args,
                                   '-ac', '1', '-ar', str(RATE), '-f', 'f32le', '-'])
    return np.frombuffer(raw, dtype='<f4')


def opening():
    # The film has burned-in subtitles. Leave breathing room at both edges.
    script = Path('Cinema/RainPrologue.js').read_text(encoding='utf8')
    rows = re.findall(r'\[([\d.]+),([\d.]+),"([^"]+)"\]', script)
    return {text: float(b) - float(a) for a, b, text in rows}


def space():
    # Short, diffuse reflection. Leave the consonants dry for the first 40 ms.
    rng = np.random.default_rng(203)
    t = np.arange(round(.93 * RATE)) / RATE
    noise = rng.normal(size=t.size)
    early = np.maximum(0, np.minimum(1, (t - .04) * 45))
    room = noise * early * np.exp(-t * 7.9)
    room = np.convolve(room, np.hanning(8), mode='same')
    room -= np.convolve(room, np.hanning(73) / 36, mode='same')
    return room / np.linalg.norm(room)


def mix(samples, room, window):
    active = np.flatnonzero(np.abs(samples) > .004)
    if not active.size:
        raise ValueError('Empty recording')
    samples = samples[max(0, active[0] - int(.095 * RATE)):active[-1] + int(.13 * RATE)]
    if window and len(samples) > (window - .1) * RATE:
        speed = len(samples) / ((window - .1) * RATE)
        if speed > 1.15:
            raise ValueError('Review the opening timing')
        samples = np.frombuffer(subprocess.check_output(
            [FF, '-v', 'error', '-f', 'f32le', '-ar', str(RATE), '-ac', '1',
             '-i', '-', '-af', f'atempo={speed}', '-f', 'f32le', '-'],
            input=samples.astype('<f4').tobytes()), dtype='<f4')
    dry = samples.copy()
    ramp = np.linspace(0, 1, round(.01 * RATE))
    dry[:len(ramp)] *= ramp
    dry[-len(ramp):] *= ramp[::-1]
    size = 1 << (len(dry) + len(room) - 1).bit_length()
    echo = np.fft.irfft(np.fft.rfft(dry, size) * np.fft.rfft(room, size), size)
    wet = echo[:len(dry) + round(.54 * RATE)]
    wet *= .14 * np.linalg.norm(dry) / max(1e-8, np.linalg.norm(wet))
    wet[:len(dry)] += dry
    wet[-len(ramp):] *= ramp[::-1]
    gain = min(.86 / np.max(abs(wet)), .084 * math.sqrt(len(dry)) / np.linalg.norm(wet))
    return np.rint(wet * gain * 32767).astype('<i2')


def render(folder, dest):
    cues = []
    limits, room = opening(), space()
    if not limits:
        raise ValueError('Missing film timecodes')
    template = Path('Assets/Resources/Sound/World/Brook.ogg.meta').read_text(encoding='utf8')
    dest.mkdir(parents=True, exist_ok=True)
    for path in sorted(folder.glob('[0-9][0-9].json')):
        cuts = json.loads(path.read_text(encoding='utf8'))
        source = decode('-i', str(path.with_suffix('.mp3')), '-af',
                        'highpass=f=86,equalizer=f=9600:t=q:w=0.9:g=1.4')
        end = 0
        for i, (a, b, text) in enumerate(cuts):
            line = text.replace('\n', ' ')
            if not (end <= a < b <= len(source) / RATE + .02 and b - a > .24):
                raise ValueError((path, a, b))
            end = b
            if not line or '\t' in line or '\r' in line or line in cues:
                raise ValueError(line)
            cues.append(line)
            data = mix(source[round(a*RATE):round(b*RATE)], room, limits.get(line))
            file = dest / f'{len(cues):04d}.wav'
            with wave.open(str(file), 'wb') as output:
                output.setparams((1, 2, RATE, 0, 'NONE', 'NONE'))
                output.writeframes(data.tobytes())
            meta = file.with_suffix('.wav.meta')
            if not meta.exists():
                # Compressed in memory, one synchronous short clip at a time.
                import uuid
                config = re.sub(r'guid: [0-9a-f]+', 'guid: ' + uuid.uuid4().hex, template)
                meta.write_text(config.replace('loadInBackground: 1', 'loadInBackground: 0'), encoding='utf8')
    if not cues:
        raise ValueError('No takes')
    (dest / 'Cues.txt').write_text('\n'.join(cues) + '\n', encoding='utf8')
    print(f'{len(cues)} voice lines prepared in {dest}')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path)
    parser.add_argument('output', type=Path, nargs='?', default=Path('Assets/Resources/FengVoice'))
    options = parser.parse_args()
    render(options.folder, options.output)
