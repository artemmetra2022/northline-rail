"""Reproduce the scratch baseline from the immutable 0.2.9 ZIP.
Only modifies test harness sources in the new output directory; no Assets edits."""
import argparse,zipfile,shutil,hashlib
from pathlib import Path
p=argparse.ArgumentParser()
p.add_argument('archive',type=Path);p.add_argument('candidate',type=Path);p.add_argument('output',type=Path)
a=p.parse_args()
assert a.archive.is_file() and a.candidate.is_dir()
assert hashlib.sha256(a.archive.read_bytes()).hexdigest()=="3aa0e98fe201bf6be6ef88b8efaf4f9d5ef826581efc216a4b1fa5d38e38db2e","Use the exact 0.2.9 release ZIP"
a.output.mkdir(exist_ok=True,parents=True)
assert not any(a.output.iterdir()),'Output must be an empty scratch baseline folder.'
with zipfile.ZipFile(a.archive) as z:
 assert z.testzip() is None
 z.extractall(a.output)
g=Path('Tools/Validation/GeometryChecks')
shutil.copy2(a.candidate/g/'CabFrames30.cs',a.output/g/'CabFrames30.cs')
p=a.output/g/'EngineGeometryDoubles.cs'
s=p.read_text()
old='=>new UnityEngine.Material{name=name,color=tint};'
assert old in s
s=s.replace(old,'{var mat=new UnityEngine.Material{name=name,color=tint};mat.numbers["_Metallic"]=m;mat.numbers["_Smoothness"]=s;return mat;}')
old='=>new UnityEngine.Material{name=n,color=c,emission=c.linear*strength};'
assert old in s
s=s.replace(old,'{var mat=Surface(n,c,0,.08f);mat.emission=c.linear*strength;mat.numbers["_QA_Glow"]=1;return mat;}')
p.write_text(s)
print('0.2.9 scratch test harness ready; game Assets unmodified.')
