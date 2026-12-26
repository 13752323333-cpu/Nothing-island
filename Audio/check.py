"""Offline checks for the shipped bank. Run from the Unity project root."""
from collections import Counter
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys
import wave

import numpy as np

from prepare import cuts, ff, loops, rate, root, score, stereo


def verify(filename, channels, is_loop):
    blob = filename.read_bytes()
    if is_loop:
        start = blob.index(b'\x01vorbis')
        assert blob[start+11] == channels, filename
        assert int.from_bytes(blob[start+12:start+16], 'little') == rate, filename
        raw = subprocess.check_output([ff, '-v', 'error', '-i', str(filename),
                                       '-f', 'f32le', '-'])
        samples = np.frombuffer(raw, '<f4').reshape(-1, channels)
    else:
        with wave.open(str(filename)) as w:
            assert (w.getframerate(), w.getnchannels(), w.getsampwidth()) == (rate, 1, 2), filename
            samples = np.frombuffer(w.readframes(w.getnframes()), '<i2').astype('f')/32768
        assert abs(samples[0])+abs(samples[-1]) < .001, filename
    assert len(samples) > .05*rate, filename
    peak = np.max(np.abs(samples))
    assert .005 < peak < .99 and np.mean(samples**2) > 1e-5, filename
    if is_loop:
        # The wrap should sound like an ordinary sample interval, not a click.
        steps = np.max(abs(np.diff(samples, axis=0)), axis=1)
        assert np.max(abs(samples[0]-samples[-1])) <= np.percentile(steps, 99.9), filename
        silence = 0
        for t in range(0, len(samples), rate//4):
            silence = silence+1 if np.max(abs(samples[t:t+rate//4])) < .0008 else 0
            assert silence <= 10, (filename, 'long pause', t/rate)
    return len(samples)/rate, hashlib.sha256(blob).digest()


def main():
    assert __debug__, 'Run with assertions enabled'
    expected = {root/'Score'/(k+'.ogg'): 2 for k in score}
    expected.update({root/'World'/(k+'.ogg'): 2 if k in stereo else 1 for k in loops})
    expected.update({root/'Foley'/(k+str(i)+'.wav'): 1 for k in cuts for i in range(len(cuts[k]))})
    actual = {p for p in root.rglob('*') if p.is_file() and p.suffix != '.meta'}
    assert actual == expected.keys(), expected.keys() ^ actual
    runtime = Path('Assets/Scripts/IslandSound.cs').read_text(encoding='utf8')
    titles = re.search(r'Titles\s*=\s*\{([^}]+)\}', runtime)[1]
    assert re.findall(r'"(\w+)"', titles) == score, 'Score routing order'
    for enum, ids in [('Fx', cuts), ('Bed', set(loops)-{'Shower'})]:
        body = re.search(r'enum\s+'+enum+r'\s*\{([^}]+)\}', runtime)[1]
        assert set(re.findall(r'\w+', body)) == set(ids), enum
    durations = {}
    hashes = set()
    for p, n in expected.items():
        assert Path(str(p)+'.meta').exists(), p
        seconds, digest = verify(p, n, p.suffix == '.ogg')
        assert digest not in hashes, p
        hashes.add(digest)
        durations[p.stem] = seconds
    print(Counter(p.parent.name for p in expected))
    print('Music %.2fs' % sum(durations[k] for k in score))
    if len(sys.argv) > 1:
        folder = Path(sys.argv[1])
        page = (folder/'index.html').read_text(encoding='utf8')
        album = json.loads(re.search(r'const \{names,tracks\}=(.*);', page)[1])
        assert len(album['tracks']) == len(durations)
        assert {t[3] for t in album['tracks']} == durations.keys()
        for _, _, _, k, sec in album['tracks']:
            assert abs(durations[k]-sec) < .01, k
            for ext in ['wav', 'mp3']:
                assert (folder/(k+'.'+ext)).stat().st_size > 100, k
        print('Album OK')


if __name__ == '__main__':
    main()
