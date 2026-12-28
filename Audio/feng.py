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
# Lower both pitch and vocal resonances by a little over one semitone.
# Keep the opening on its fixed clock; timing is adjusted per cut below.
VOICE_RATE = 29440
FF = get_ffmpeg_exe()


def decode(*args):
    raw = subprocess.check_output([FF, '-v', 'error', '-nostdin', *args,
                                   '-ac', '1', '-ar', str(RATE), '-f', 'f32le', '-'])
    return np.frombuffer(raw, dtype='<f4')


def opening():
    # The film has burned-in subtitles. Leave breathing room at both edges.
    script = Path('Cinema/RainPrologue.js').read_text(encoding='utf8')
    rows = re.findall(r'\[([\d.]+),([\d.]+),"([^"]+)"\]', script)
    limits = {}
    for i, (a, b, text) in enumerate(rows):
        duration = float(b) - float(a)
        slot = float(rows[i+1][0]) - float(a) if i+1 < len(rows) else duration + .8
        limits[text] = duration, slot
    return limits


REST = '嗯，就坐在这儿吧。我也把声音放轻些。'
ASK = '我能在你旁边坐一会儿吗？'
COMPANY = '这次换我陪你。什么时候想走了，碰一下铃就好。'

# Extra time in seconds for specific breaths, after a spoken fragment.
# Locate pauses from the audio rather than assuming a fixed word clock.
HOLDS = {
    REST: (.04, .17),
    COMPANY: (.19, .13),
    '喂……听得见吗？': (.06, .10, .20, .12),
    '到了枯海岛': (.14, .09, .16),
    '搬家前那晚': (.09, .08, .07, .11, .31),
    '铃兰。好，': (.24, .08, .16, .24),
    '轻些。候潮海': (.22, .10),
    '门边开了一枝小白花': (.15, .07, .18),
    '那扇门还在。': (.19, .11),
    '我叫风。你听见了吗？': (.17, .11, .06, .18),
    '在空灵岛，': (.08, .18),
}


def retime(dry, clock, gain):
    """Time-domain overlap-add. Match waveform cycles at each splice."""
    step, search = 384, 224  # 12 ms stride, up to 7 ms either side
    length = round(clock[-1])
    dry = dry * np.interp(np.arange(len(dry)), np.linspace(0, len(dry), len(gain)), gain)
    if length == len(dry):
        return dry
    frames = np.arange(0, length, step)
    targets = np.interp(frames, clock, np.linspace(0, len(dry), len(clock))).round().astype(int)
    src = np.pad(dry, (search, 2 * step + search))
    energy = np.r_[0., np.cumsum(src * src)]
    out = np.zeros(length + 2 * step)
    out[:step * 2] = src[search:search + 2 * step]
    blend = .5 - .5 * np.cos(np.linspace(0, np.pi, step))
    penalty = .12 * np.linspace(-1, 1, 2 * search + 1) ** 2
    for start, pos in zip(frames[1:], targets[1:]):
        prev = out[start:start + step]
        region = src[pos:pos + 2 * search + step]
        # Prefer a similar level as well as phase. On silence the penalty
        # alone selects the intended time, avoiding cumulative drift.
        norm = energy[pos+step:pos+step+2*search+1] - energy[pos:pos+2*search+1]
        score = 2 * np.correlate(region, prev) / (norm + prev @ prev + 1e-8)
        best = pos + np.argmax(score - penalty)
        prev += (src[best:best + step] - prev) * blend
        out[start+step:start+2*step] = src[best+step:best+2*step]
    return out[:length]


def breaths(line, ranges, count):
    # Short closures inside a word can look like pauses. Match punctuation
    # to existing gaps using speech time, excluding the rests themselves.
    anchors = []
    available = 0
    for char in line.replace('……', '…'):
        if char in '，。？！、；…':
            anchors.append(available)
        elif char.isalnum():
            available += 1
    if anchors and anchors[-1] == available:
        anchors.pop()
    gaps = [(a, b) for a, b in ranges if b-a >= 9 and a > 0 and b < count]
    spoken = np.ones(count)
    for a, b in ranges:
        if b-a >= 9:
            spoken[a:b] = 0
    pos = np.cumsum(spoken) * available / max(1, spoken.sum())
    pauses = []
    for a, b in sorted(gaps, key=lambda pair: pair[0]-pair[1]):
        if not anchors:
            break
        nearest = min(anchors, key=lambda p: abs(p - pos[a]))
        if abs(nearest - pos[a]) < 1.6 or b-a >= 24:
            anchors.remove(nearest)
            pauses.append((a, b))
    return sorted(pauses), spoken.sum() * .01


def phrasing(dry, line, window):
    # Measure how periodic each 10 ms slice is. Extend sustained vowels and
    # phrase endings, leaving breath noise, sibilants and stops close to 1:1.
    hop = RATE // 100
    size = len(dry)
    blocks = np.lib.stride_tricks.sliding_window_view(
        np.pad(dry, (hop, 2 * hop - 1)), 3 * hop)[::hop]
    count = len(blocks)
    rms = np.sqrt(np.mean(blocks[:, hop:2*hop] ** 2, axis=1))
    power = np.abs(np.fft.rfft(blocks * np.hanning(3 * hop), 2048)) ** 2
    ac = np.fft.irfft(power, 2048)
    periodic = ac[:, RATE//380:RATE//118].max(axis=1) / (ac[:, 0] + 1e-10)
    voice = np.clip((periodic - .24) / .49, 0, 1) * np.clip(rms / .018, 0, 1)
    # De-emphasise bright fricatives without suppressing the quiet intake of air.
    hiss = power[:, round(4800 * 2048 / RATE):].sum(axis=1) / (power.sum(axis=1) + 1e-10)
    gain = 1 - .19 * np.clip((hiss - .23) * 2, 0, 1) * np.clip(rms / .055, 0, 1)

    quiet = rms < np.clip(np.percentile(rms, 80) * .058, .002, .006)
    transitions = np.diff(np.r_[0, quiet.astype(int), 0])
    ranges = list(zip(np.flatnonzero(transitions == 1), np.flatnonzero(transitions == -1)))
    gaps, voiced_time = breaths(line, ranges, count)
    breaks = next((v for key, v in HOLDS.items() if line.startswith(key)), ())
    rate = sum(c.isalnum() for c in line) / max(.2, voiced_time)
    depth = np.clip(.205 + .081 * (rate - 4.25), .15, .39)
    extra = depth * voice
    frames = np.arange(count)
    # The second sentence of the seated take came in 6 dB louder than
    # the whispered opening. Ride the level down during the breath.
    if line == REST and gaps:
        a, b = gaps[-1]
        gain *= np.interp(frames, [a, b, count], [1., .46, .36])
    # Allow the listener to hear the last vowel release before the silence.
    end = np.flatnonzero(~quiet)[-1] + 1 if not quiet.all() else count
    for n, (a, b) in enumerate(gaps + [(end, end)]):
        final = a == b
        release = np.exp(-.5 * ((frames - a + 12) / (14 if final else 10))**2)
        extra += voice * release * (.29 if final else .135)
        gain *= 1 - release * (.18 if final else .085)
        if not final:
            hold = np.clip(.218 - .0025*(b-a), .06, .19)
            if len(breaks) == len(gaps):
                hold = breaks[n]
            # Concentrate silence in the quietest part of this gap.
            weights = np.hanning(b-a) / (rms[a:b]**2 + 1e-7)
            extra[a:b] += hold * 100 * weights / weights.sum()

    # Limit the added time to the remaining subtitle interval.
    scale = 1.
    if window:
        budget = (window - .06) * RATE - size
        scale = np.clip(budget / max(1, extra.sum()*hop), 0, 1)
    clock = np.linspace(0, size, count+1) + np.r_[0., np.cumsum(extra * scale * hop)]
    gain = np.convolve(np.pad(gain, 3, mode='edge'), np.hanning(7)/3, mode='valid')
    return retime(dry, clock, gain)


def space():
    # Diffuse, low-level reflection behind the dry voice.
    rng = np.random.default_rng(203)
    t = np.arange(round(1.44 * RATE)) / RATE
    noise = rng.normal(size=t.size)
    early = np.maximum(0, np.minimum(1, (t - .055) * 24))
    room = noise * early * np.exp(-t * 4.12)
    room = np.convolve(room, np.hanning(11), mode='same')
    room -= np.convolve(room, np.hanning(73) / 36, mode='same')
    return room / np.linalg.norm(room)


def mix(samples, room, timing, line):
    window, slot = timing or (None, None)
    active = np.flatnonzero(np.abs(samples) > .004)
    if not active.size:
        raise ValueError('Empty recording')
    samples = samples[max(0, active[0] - int(.095 * RATE)):active[-1] + int(.13 * RATE)]
    # Short film slots cannot absorb much more duration.
    if window and len(samples) > (window - .1) * RATE:
        speed = len(samples) / ((window - .1) * RATE)
        if speed > 1.15:
            raise ValueError('Review the opening timing')
        samples = np.frombuffer(subprocess.check_output(
            [FF, '-v', 'error', '-f', 'f32le', '-ar', str(RATE), '-ac', '1',
             '-i', '-', '-af', f'atempo={speed}', '-f', 'f32le', '-'],
            input=samples.astype('<f4').tobytes()), dtype='<f4')
    dry = phrasing(samples, line, window)
    ramp = np.linspace(0, 1, round(.01 * RATE))
    dry[:len(ramp)] *= ramp
    dry[-len(ramp):] *= ramp[::-1]
    size = 1 << (len(dry) + len(room) - 1).bit_length()
    echo = np.fft.irfft(np.fft.rfft(dry, size) * np.fft.rfft(room, size), size)
    stop = len(dry) + round(1.07 * RATE)
    if slot:
        if len(dry) > round(window * RATE):
            raise ValueError(f'Review the film cue for {line}')
        stop = min(stop, round((slot - .02) * RATE))
    wet = echo[:stop]
    wet *= .149 * np.linalg.norm(dry) / max(1e-8, np.linalg.norm(wet))
    wet[:len(dry)] += dry
    fade = min(round(.19 * RATE), len(wet) - len(dry))
    if fade > 0:
        wet[-fade:] *= np.linspace(1, 0, fade)
    gain = min(.86 / np.max(abs(wet)), .079 * math.sqrt(len(dry)) / np.linalg.norm(wet))
    if line in (REST, ASK, COMPANY):
        gain *= .78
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
                        'highpass=f=76,equalizer=f=310:t=q:w=0.81:g=1.8,'
                        'equalizer=f=3500:t=q:w=1.05:g=-1.8,'
                        f'aresample={RATE},asetrate={VOICE_RATE},aresample={RATE}')
        # The reviewed times are in the original file, before the pitch shift.
        clock = RATE * RATE / VOICE_RATE
        end = 0
        for a, b, text in cuts:
            line = text.replace('\n', ' ')
            if not (end <= a < b <= len(source) / clock + .02 and b - a > .24):
                raise ValueError((path, a, b))
            end = b
            if not line or '\t' in line or '\r' in line or line in cues:
                raise ValueError(line)
            cues.append(line)
            data = mix(source[round(a*clock):round(b*clock)], room, limits.get(line), line)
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
