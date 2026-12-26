"""Blender background entry point. Rebuild generated assets in the one Unity project."""
from pathlib import Path
import sys,runpy,shutil,subprocess
import bpy

if not bpy.app.background:
    raise RuntimeError("Run in background with --factory-startup to avoid changing an open scene.")
base=Path(__file__).resolve().parent
project=base.parent
res=project/'Assets'/'Resources'
node=shutil.which('node')
if not node:
    raise RuntimeError("Node.js is required to generate the bark, canopy, litter and soil maps. Add node to PATH.")
sys.path.insert(0,str(base))
res.mkdir(exist_ok=True,parents=True)
bpy.context.preferences.filepaths.save_version=0
runpy.run_path(str(base/'create.py'),run_name='__main__')
runpy.run_path(str(base/'grove.py'),run_name='__main__')
subprocess.run([node,str(base/'bark.cjs')],cwd=str(project),check=True)
subprocess.run([node,str(base/'loam.cjs')],cwd=str(project),check=True)
studio=project/'Build'/'Lumen'
sys.argv=['blender','--',str(studio),'build']
runpy.run_path(str(base/'portrait.py'),run_name='__main__')
for key in ('LumenSkin.bytes','LumenMotion.bytes'):
    shutil.copyfile(studio/key,res/key)
for rel in ('Isles.json','Meadow.bytes','LumenSkin.bytes','LumenMotion.bytes','Loam.png','OldElder/Elder.bytes','OldElder/Grove.bytes',
            'OldElder/BarkColor.png','OldElder/BarkMask.png','OldElder/BarkNormal.png','OldElder/Canopy.png','OldElder/Sprigs.png','OldElder/Litter.png'):
    if (res/rel).stat().st_size==0:raise RuntimeError(rel)
print('Kongling: six islands, forest and skinned player generated.')
