"""Materialize a pristine 0.2.8 production source tree, adding only proof harness pieces.
The user-provided release ZIP itself remains immutable. No Assets/* files changed.
"""
from pathlib import Path
import argparse,zipfile,hashlib,shutil
p=argparse.ArgumentParser()
p.add_argument('archive',type=Path);p.add_argument('destination',type=Path)
a=p.parse_args()
root=Path(__file__).resolve().parents[1]
a.destination.mkdir(exist_ok=True,parents=True)
with zipfile.ZipFile(a.archive) as z:
 assert z.testzip() is None
 for name in z.namelist():
  q=(a.destination/name).resolve();assert q.is_relative_to(a.destination.resolve()),name
 z.extractall(a.destination)
g=a.destination/'Tools/Validation/GeometryChecks'
shutil.copy2(root/'GeometryChecks/SceneryFrames29.cs',g/'SceneryFrames29.cs')
h=g/'HaltChecks.cs';source=h.read_text()
needle='            var rail=new RailRoute();var owned='
assert needle in source
h.write_text(source.replace(needle,'            if(args.Length==2){SceneryFrames29.Run(new RailRoute(),args[0],args[1]);return 0;}\n'+needle,1))
d=g/'EngineGeometryDoubles.cs';s=d.read_text()
# Unity MeshRenderer receives shadows by default. Legacy doubles omitted that default.
assert 'enabled=true,receiveShadows;' in s
d.write_text(s.replace('enabled=true,receiveShadows;','enabled=true,receiveShadows=true;',1))
print('Extracted immutable ZIP production sources, two proof-only adapter edits:',hashlib.sha256(a.archive.read_bytes()).hexdigest())

