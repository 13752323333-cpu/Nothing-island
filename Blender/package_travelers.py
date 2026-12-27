"""Copy the portable figures or build the private handoff archive from a fixed list.

Run after verify_travelers.py. Source photos, caches, and unrelated files in
the output folders never enter either set of deliverables.
"""
import argparse
from pathlib import Path
from shutil import copyfile
from zipfile import ZipFile, ZIP_STORED

NAMES = ('Muguet', 'Rowan')


def check_file(path, game=False):
    if not path.is_file() or path.stat().st_size < 1000:
        raise ValueError(f'Missing or incomplete deliverable {path}')
    if path.suffix=='.png':
        with path.open('rb') as source:
            if source.read(8)!=b'\x89PNG\r\n\x1a\n':
                raise ValueError(f'Invalid PNG in {path}')
    if path.suffix == '.mp4':
        # Blender can leave a partial file during rendering. A complete movie
        # must have both the sample index and the video data.
        size = path.stat().st_size
        missing = {b'ftyp', b'moov', b'mdat'}
        with path.open('rb') as source:
            while source.tell() < size:
                start = source.tell()
                length = int.from_bytes(source.read(4), 'big')
                kind = source.read(4)
                if length == 1:
                    length = int.from_bytes(source.read(8), 'big')
                elif length == 0:
                    length = size - start
                if len(kind) != 4 or not source.tell() <= start + length <= size:
                    raise ValueError(f'Incomplete MP4 in {path}')
                if start + length > source.tell():
                    missing.discard(kind)
                source.seek(start + length)
        if missing:
            raise ValueError(f'Missing MP4 boxes {missing} in {path}')
        return
    if path.suffix not in ('.fbx', '.glb'):
        return
    b = path.read_bytes()
    if path.suffix == '.fbx':
        if not b.startswith(b'Kaydara FBX Binary') or b.count(b'\x89PNG\r\n\x1a\n') != (0 if game else 11):
            raise ValueError(f'Unexpected embedded texture count or invalid FBX in {path}')
    elif not b.startswith(b'glTF') or int.from_bytes(b[8:12], 'little') != len(b):
        raise ValueError(f'Invalid GLB in {path}')
    lowered = b.lower().replace(b'\\', b'/')
    for text in (b':/users/', b'/home/', b'appdata/', b'file://', b'reference.png'):
        if text in lowered:
            raise ValueError(f'Local file reference in {path}')


def distribute(root, target):
    models = [root / n / (n+'-Full.fbx') for n in NAMES]
    for model in models:
        check_file(model)
    target.mkdir(exist_ok=True, parents=True)
    for model in models:
        result = target / model.name
        copyfile(model, result)
        if result.read_bytes() != model.read_bytes():
            raise ValueError(f'Different data in {result}')
        print(result.name, result.stat().st_size, 'bytes')


def studies(root):
    """Include standalone native-resolution passes as well as their four-view strips."""
    paths = [root / 'Orbit.html', root / 'Views/index.html', root / 'Views/Front.png']
    paths.extend(root / 'Views' / name / 'Front.png' for name in NAMES)
    paths.extend(root / 'Orbit' / (part+'.mp4') for part in ('Face','Hand','Foot','All'))
    for name in NAMES:
        for region in ('Head','Hand','Foot'):
            group = [root / 'Views' / name / (region+s+'.png') for s in ('','1','2','3','4')]
            for index,path in enumerate(group):
                with path.open('rb') as f:
                    f.seek(16)
                    dimensions = tuple(int.from_bytes(f.read(4),'big') for _ in range(2))
                expected = (7360,2349) if not index else (1792,2016)
                if dimensions != expected:
                    raise ValueError(f'Unexpected camera size {path} {dimensions}')
            paths.extend(group)
    return paths


def study_archive(root):
    paths = studies(root)
    for path in paths:
        check_file(path)
    target = root / 'FourViews.zip'
    with ZipFile(target,'w',compression=ZIP_STORED) as z:
        for path in paths:
            z.write(path,path.relative_to(root).as_posix())
    with ZipFile(target) as z:
        if len(z.namelist())!=len(paths) or z.testzip():
            raise ValueError('Incomplete four-view archive')
        print(target.name,len(paths),'files, CRC verified')


def review_page(root, island=False, four_views=False, profiles=False):
    # The in-game clip is optional, even when a client contact sheet is present.
    template = Path(__file__).with_name('traveler_review.html').read_text(encoding='utf8')
    clip = '<button data-file="Island">岛上实拍</button>' if island else ''
    if four_views:
        template = template.replace('<body>', '<body data-studies>').replace('Comparison.png','Views/index.html')
        shot = 'Jaw' if profiles else 'Portrait'
        title = '侧脸' if profiles else '实拍'
        template = template.replace('GameDetail.png',f'Game/Muguet/{shot}.png').replace('局内特写','铃兰'+title)
        template = template.replace('Game.png',f'Game/Rowan/{shot}.png').replace('进岛对照','花楸'+title)
        template = template.replace('Wardrobe.png','Orbit.html').replace('服装分件','360° 特写')
    target = root / 'Review.html'
    target.write_text(template.replace('<!--ISLAND_FILM-->', clip), encoding='utf8')
    return target


def archive(root, motion=False, game=None, client=False, island=False, four_views=False):
    if four_views:
        paths = studies(root)
        paths.extend(root / n for n in ('Viewer.html','Travelers.blend','Turn.mp4','Turn.blend'))
    else:
        paths = [root / n for n in ('Travelers.png','Comparison.png','Foundation.png','Details.png',
                                     'Viewer.html','Travelers.blend','Turn.mp4','Turn.blend')]
    profiles = client and four_views and any((root / 'Game' / n / 'Jaw.png').is_file() for n in NAMES)
    if client:
        paths.append(root / 'Entrance.mp4')
        if not four_views:
            paths.extend(root / f for f in ('Game.png','GameDetail.png'))
        for name in NAMES:
            paths.extend(root / 'Game' / name / (key+'.png') for key in (
                'Selection','OnIsland','Portrait','Skim','Knuckles','Ground','Arch'))
            if profiles:
                # Include the full client frames alongside each strip
                # of native-resolution crops from those same frames.
                paths.extend(root / 'Game' / name / (key+'.png') for key in (
                    'Expression','ExpressionSide','JawTurn','JawProfile','JawFar','Jaw'))
    if motion:
        paths.extend(root / n for n in ('Glide.mp4','Gestures.mp4','Details.mp4'))
        if not four_views:
            paths.extend(root / n for n in ('Motion.png','Flight.png','Player.png','Wardrobe.png','Eyes.png'))
    for name in NAMES:
        suffixes = ['-Full.blend','-Full.fbx','-Full.glb']
        if not four_views:
            suffixes += ['-Views.png','-Portrait.png','-Foundation.png']
        paths.extend(root / name / (name+s) for s in suffixes)
        paths.extend(root / name / (n+'.png') for n in ('Costume','Feet','FootSide','Hand'))
        for aspect in ('Palm','Dorsal','Instep','Arch','Sole','FootTurn'):
            paths.extend(root / name / (aspect+suffix+'.png') for suffix in ('','Wire'))
        if four_views:
            paths.extend(root / name / (n+'.png') for n in (
                'FullFront','FullTurn','FullProfile','FullBack','StudySide','StudyTurn'))
    if client and motion:
        for name in NAMES:
            paths.extend(root / name / (view+suffix+'.png')
                         for view in ('Study','Eyes','Base') for suffix in ('Front','Wire'))
    if island:
        paths.append(root / 'Island.mp4')
    game_files = []
    if game:
        for name in NAMES:
            parts = ['Figure.fbx','Top.fbx','Bottom.fbx','Face.png','Iris.png','Hair.png','Body.png','Wing.png']
            game_files.extend(game / name / part for part in parts)
    for path in paths:
        check_file(path)
    for path in game_files:
        check_file(path,game=True)
    if client and motion:
        paths.append(review_page(root, island, four_views, profiles))
    target = root / 'Travelers.zip'
    # All images and packed Blender files are already compressed.
    with ZipFile(target,'w',compression=ZIP_STORED) as z:
        z.write(Path(__file__).with_name('Travelers.md'),'Travelers.md')
        for path in paths:
            z.write(path,path.relative_to(root).as_posix())
        for path in game_files:
            z.write(path,'Unity/Travelers/'+path.relative_to(game).as_posix())
    with ZipFile(target) as z:
        bad = z.testzip()
        if bad or len(z.namelist()) != 1 + len(paths) + len(game_files):
            raise ValueError(f'Invalid ZIP member {bad}')
        print(target.name, len(z.namelist()), 'files, CRC verified')


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('root',type=Path,nargs='?',default=Path('Build/Travelers'))
    p.add_argument('--players', type=Path, metavar='DESTINATION')
    p.add_argument('--zip', action='store_true')
    p.add_argument('--game', type=Path, metavar='TRAVELERS', help='Include separate Unity FBXs and maps in ZIP')
    p.add_argument('--client', action='store_true', help='Include the two Windows capture sheets, original frames and selection clip')
    p.add_argument('--motion', action='store_true', help='Include the Unity gesture, glide and flight studies')
    p.add_argument('--island', action='store_true', help='Include a 24 fps in-game Island.mp4 recording')
    p.add_argument('--four-views', action='store_true', help='Build FourViews.zip and use only the independent studies in the review package')
    opts = p.parse_args()
    if not (opts.players or opts.zip or opts.four_views):
        p.error('Pass --players, --zip or --four-views')
    if opts.game and not opts.zip:
        p.error('--game requires --zip')
    if opts.players:
        distribute(opts.root,opts.players)
    if opts.four_views:
        study_archive(opts.root)
    if opts.zip:
        archive(opts.root, opts.motion, opts.game, opts.client, opts.island, opts.four_views)
