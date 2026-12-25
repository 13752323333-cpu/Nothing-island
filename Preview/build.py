from pathlib import Path
from base64 import b64encode
import gzip
base=Path(__file__).resolve().parent
res=base.parent/'Assets'/'Resources'
s=(base/'index.html').read_text(encoding='utf8')
data=(res/'Meadow.bytes').read_bytes()
if data[:2]!=b'\x1f\x8b':data=gzip.compress(data,compresslevel=4,mtime=0)
s=s.replace('__WORLD__',(res/'Isles.json').read_text(encoding='utf8')).replace('__DATA__',b64encode(data).decode('ascii'))
(base.parent/'Kongling-Forest.html').write_text(s,encoding='utf8')
print(len(s),'characters')
