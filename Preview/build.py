from pathlib import Path
from base64 import b64encode
import gzip
base=Path(__file__).resolve().parent
res=base.parent/'Assets'/'Resources'
s=(base/'index.html').read_text(encoding='utf8')
s=s.replace('__WORLD__',(res/'Isles.json').read_text(encoding='utf8')).replace('__DATA__',b64encode(gzip.compress((res/'Meadow.bytes').read_bytes(),compresslevel=4,mtime=0)).decode('ascii'))
(base.parent/'Kongling-Forest.html').write_text(s,encoding='utf8')
print(len(s),'characters')
