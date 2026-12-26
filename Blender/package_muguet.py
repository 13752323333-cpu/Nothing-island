"""Publish Muguet's FBX with full-size hair and mantle normals alongside it.

Run from Kongling after Blender/muguet.py --final. Native FBX importers
resolve these two images through Video.RelativeFilename in Muguet.fbm.
"""
import argparse
from pathlib import Path
import struct


NORMALS = ('Silk_Normal.png', 'Mantle_Normal.png')


def normal_map(path):
    """Keep Blender's 2K pixels and color chunks, omit exporter metadata."""
    data = path.read_bytes()
    if data[:8] != b'\x89PNG\r\n\x1a\n' or struct.unpack_from('>II', data, 16) != (2048, 2048):
        raise ValueError(f'Expected full-resolution normal map at {path}')
    image = bytearray(data[:8])
    i = 8
    while i < len(data):
        size, kind = struct.unpack_from('>I4s', data, i)
        end = i + 12 + size
        if kind in (b'IHDR', b'gAMA', b'sRGB', b'cHRM', b'IDAT', b'IEND'):
            image.extend(data[i:end])
        i = end
    if i != len(data) or kind != b'IEND':
        raise ValueError(f'Truncated PNG at {path}')
    return image


def externalize(data):
    """Copy FBX 7.4 records verbatim except offsets and two Video.Content leaves."""
    if not data.startswith(b'Kaydara FBX Binary  \0\x1a\0' + struct.pack('<I', 7400)):
        raise ValueError('Expected binary FBX 7.4 from Blender')
    out = bytearray(data[:27])
    header = struct.Struct('<IIIB')
    refs = {b'Muguet.fbm\\' + name.encode() for name in NORMALS}
    removed = set()

    def copy_node(start, external=False):
        end, _, length, size = header.unpack_from(data, start)
        if not end:
            out.extend(data[start:start + header.size])
            return start + header.size
        name_at = start + header.size
        name = data[name_at:name_at + size]
        props = name_at + size
        pos = props + length
        if not pos <= end <= len(data):
            raise ValueError('Invalid FBX record size')
        if external and name == b'Content':
            if end != pos or data[props:props + 1] != b'R':
                raise ValueError('Expected a raw embedded image')
            removed.add(external)
            return end
        dest = len(out)
        out.extend(data[start:pos])
        image = None
        while pos < end:
            if name == b'Video':
                child = pos + header.size
                key = b'RelativeFilename'
                if data[child:child + len(key)] == key:
                    field = child + len(key)
                    size = struct.unpack_from('<I', data, field + 1)[0]
                    value = data[field + 5:field + 5 + size].replace(b'/', b'\\')
                    image = value if value in refs else None
            pos = copy_node(pos, image)
        if pos != end:
            raise ValueError('FBX child crosses the parent boundary')
        struct.pack_into('<I', out, dest, len(out))
        return end

    pos = len(out)
    while header.unpack_from(data, pos)[0]:
        pos = copy_node(pos)
    if removed != refs:
        raise ValueError('Missing embedded silk or mantle normal')
    # Keep the top-level sentinel and footer magic, then realign the version block.
    out.extend(data[pos:pos + header.size + 20])
    out.extend(bytes(16 - len(out) % 16))
    out.extend(data[-140:])
    return out


def package(source, target):
    fbx = externalize((source / 'Muguet.fbx').read_bytes())
    maps = {name: normal_map(source / 'Maps' / name) for name in NORMALS}
    folder = target / 'Muguet.fbm'
    folder.mkdir(parents=True, exist_ok=True)
    for name, image in maps.items():
        (folder / name).write_bytes(image)
    (target / 'Muguet.fbx').write_bytes(fbx)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source', type=Path, nargs='?', default=Path('Build/MuguetLily'))
    parser.add_argument('target', type=Path, nargs='?', default=Path('Blender/Player'))
    args = parser.parse_args()
    package(args.source, args.target)
