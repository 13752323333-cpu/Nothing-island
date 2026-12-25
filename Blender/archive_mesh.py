from pathlib import Path
import gzip

def open_mesh(directory):
    """Read both the shipping gzip archive and original raw Meadow exports."""
    path=Path(directory)/'Meadow.bytes'
    with path.open('rb') as src:
        if src.read(2)==b'\x1f\x8b':
            return gzip.open(path,'rb')
    return path.open('rb')
