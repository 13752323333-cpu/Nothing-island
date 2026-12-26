from pathlib import Path
from base64 import b64encode
import gzip, json
base=Path(__file__).resolve().parent
res=base.parent/'Assets'/'Resources'
s=(base/'index.html').read_text(encoding='utf8')
data=(res/'Meadow.bytes').read_bytes()
if data[:2]!=b'\x1f\x8b':data=gzip.compress(data,compresslevel=4,mtime=0)
s=s.replace('__WORLD__',(res/'Isles.json').read_text(encoding='utf8')).replace('__DATA__',b64encode(data).decode('ascii'))
# Pack the same authored clips used by the Unity scenes visible in the preview.
# No server, extra codec tools or network access are needed to build the page.
bank=res/'Sound'
scores='Fir Birch Banyan Cherry Redwood Mirage Drift'.split()
scores+=['Rim'+str(i) for i in range(18)]
files={key:[bank/'Score'/(key+'.ogg')] for key in scores}
for key in 'Thermal Boughs Lapping Cascade Crickets'.split():
    files[key]=[bank/'World'/(key+'.ogg')]
for key in 'Swift Flap Frog Nose Wings Splash Drops Ripple Chimes Leaves Grass Litter Bark Rock Axle Cloth String'.split():
    files[key]=sorted((bank/'Foley').glob(key+'[0-9]*.wav'))[:3]
    if not files[key]:raise FileNotFoundError(key)
audio={k:[b64encode(p.read_bytes()).decode('ascii') for p in paths] for k,paths in files.items()}
s=s.replace('__SOUND_BANK__',json.dumps(audio,separators=(',',':')))
s=s.replace('__SOUND_SCRIPT__',(base/'sound.js').read_text(encoding='utf8'))
(base.parent/'Kongling-Forest.html').write_text(s,encoding='utf8')
print(len(s),'characters')
