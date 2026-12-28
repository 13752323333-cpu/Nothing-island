"""Suggest cuts for a private Mandarin take. Review the draft before mixing."""
import argparse
import difflib
import json
from pathlib import Path
import re

import numpy as np
from pypinyin import lazy_pinyin
import sherpa_onnx

import feng


def phones(text):
    han = ''.join(re.findall('[一-龥A-Za-z]', text.lower()))
    return lazy_pinyin(han, errors=list)


def recognize(path, model):
    # Use the same decoding clock as the mixer, then downsample to 16 kHz.
    samples = feng.decode('-i', str(path), '-af', 'lowpass=f=7600')[::2].copy()
    frames = samples[:len(samples) // 160 * 160].reshape(-1, 160)
    rms = np.sqrt(np.mean(frames ** 2, axis=1))
    edges = np.diff(np.r_[0, (rms < .004).astype(int), 0])
    gaps = [(int(i), int(j)) for i, j in zip(np.where(edges > 0)[0], np.where(edges < 0)[0])
            if j - i > 7]
    # Short recognition windows, preferably separated at a breath. Keep
    # timestamps on the original timeline, including the leading silence.
    start = 0
    tokens = []
    while start < len(rms):
        options = [(i, j) for i, j in gaps if start + 520 < i < start + 1510]
        if len(rms) - start < 1820:
            end = len(rms)
        elif not options:
            end = start + 1300
        else:
            i, j = max(options, key=lambda g: min(65, g[1]-g[0]) - .044 * abs(start+1220-g[0]))
            end = (i+j) // 2
        stream = model.create_stream()
        stream.accept_waveform(16000, samples[start*160:end*160])
        model.decode_stream(stream)
        result = stream.result
        for token, offset in zip(result.tokens, result.timestamps, strict=True):
            tokens.extend((ph, start/100 + float(offset)) for ph in phones(token))
        start = end
    return tokens, [((i+j)/200, (j-i)/100) for i, j in gaps], len(samples)/16000


def align(lines, tokens, gaps, duration):
    target = [phones(line) for line in lines]
    if not tokens or not target or not all(target):
        raise ValueError('Empty speech or subtitle')
    heard, times = zip(*tokens)
    wanted = [ph for line in target for ph in line]
    # Align the full batch first. Repeated phrases are common in the letters.
    positions = []
    matcher = difflib.SequenceMatcher(None, wanted, heard, autojunk=False)
    for _, i, j, a, b in matcher.get_opcodes():
        positions.extend(a + round((n-i)*(b-a)/(j-i)) for n in range(i, j))
    positions.append(len(heard))
    points = [0]
    notes = []
    cursor = 0
    for number, phrase in enumerate(target, 1):
        left = positions[cursor]
        cursor += len(phrase)
        right = positions[cursor]
        if right <= left:
            raise ValueError(f'No matching speech at line {number}')
        actual = heard[left:right]
        match = difflib.SequenceMatcher(None, phrase, actual, autojunk=False)
        for tag, i, j, a, b in match.get_opcodes():
            if tag != 'equal':
                notes.append([number, ' '.join(phrase[i:j]), ' '.join(actual[a:b])])
        if number == len(lines):
            break
        if right >= len(times):
            raise ValueError(f'Audio ends after line {number}')
        s, e = times[right-1], times[right]
        center = (s + e + .10) / 2
        candidates = [(abs(c-center) - .3*min(d, .5), c, d)
                      for c, d in gaps if s-.015 < c < e+.07]
        _, cut, silence = min(candidates, default=(0, center, 0))
        if silence < .13:
            notes.append([number, 'check boundary', round(cut, 3)])
        points.append(round(cut, 3))
    points.append(round(duration, 3))
    cuts = [[a, b, line] for a, b, line in zip(points[:-1], points[1:], lines, strict=True)]
    for number, (a, b, _) in enumerate(cuts, 1):
        if b-a <= .45:
            raise ValueError(f'Review timing at line {number}')
    return cuts, notes


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('take', type=Path)
    parser.add_argument('lines', type=Path, help='JSON array of subtitles in recording order')
    parser.add_argument('model', type=Path, help='SenseVoice directory')
    args = parser.parse_args()
    lines = json.loads(args.lines.read_text(encoding='utf8'))
    if not isinstance(lines, list) or not all(isinstance(s, str) for s in lines):
        parser.error('Expected a JSON list of strings')
    model = sherpa_onnx.OfflineRecognizer.from_sense_voice(
        str(args.model / 'model.int8.onnx'), str(args.model / 'tokens.txt'),
        num_threads=3, language='zh', use_itn=False)
    cuts, notes = align(lines, *recognize(args.take, model))
    for note in notes:
        print(*note, sep='\t')
    # Never overwrite reviewed timing files or let the mixer pick up a draft.
    draft = args.take.with_suffix('.draft.json')
    with draft.open('x', encoding='utf8') as output:
        json.dump(cuts, output, ensure_ascii=False, indent=2)
    print(f'{len(cuts)} lines, {len(notes)} checks. Review {draft}')


if __name__ == '__main__':
    main()
