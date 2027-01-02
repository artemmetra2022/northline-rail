#!/usr/bin/env python3
"""Compare a clean baseline, just the render window, and the complete scene."""
import subprocess,sys,tempfile,shutil
from pathlib import Path
here=Path(__file__).resolve().parent
repo=here.parents[2]
exe,base=map(lambda x:Path(x).resolve(),sys.argv[1:])
def run(tree):
    output=subprocess.check_output([sys.executable,here/'run.py',exe,'--tree',tree],text=True)
    views={};tracks={}
    for line in output.splitlines():
        p=line.split()
        if line.startswith("PASS"):print(line,flush=True)
        if p[0]=='forest' and p[1]!='view':views[p[1],int(p[2])]=p[3:]
        if len(p[0])==3 and p[0][1] in '+-':tracks[p[0],int(p[1])]=p[2:]
    if len(views)!=100 or len(tracks)!=3128:raise AssertionError((len(views),len(tracks)))
    return views,tracks
with tempfile.TemporaryDirectory() as d:
    # Produce a transient build of the candidate without the three new site hooks.
    isolated=Path(d)
    source=repo/'Assets/Rail'
    copy=isolated/'Assets/Rail'
    for f in source.rglob('*.cs'):
        if f.name=='Klyuchevoy78.cs':continue
        dst=copy/f.relative_to(source)
        dst.parent.mkdir(exist_ok=True,parents=True)
        shutil.copyfile(f,dst)
    (copy/'World/Resources').symlink_to(source/'World/Resources',target_is_directory=True)
    for name in ['NetworkWorld45','GrassVerge']:
        f=Path('Assets/Rail/World')/(name+'.cs')
        shutil.copyfile(base/f,isolated/f)
    v=copy/'World/VegRender.cs'
    v.write_text(''.join(line for line in v.read_text().splitlines(True) if 'Klyuchevoy78.ClearLot' not in line))
    a,old=run(base)
    b,opt=run(isolated)
    c,new=run(repo)
    if old!=opt or a.keys()!=b.keys() or b.keys()!=c.keys():raise AssertionError('route sweep mismatch')
    for key,u in a.items():
        v=b[key]
        if u[:3]+u[4:]!=v[:3]+v[4:] or int(u[3])<int(v[3]):raise AssertionError(key)
    for key,u in old.items():
        v=new[key]
        if u[:3]+u[4:6]!=v[:3]+v[4:6] or int(v[6])>int(u[6]):raise AssertionError(key)
    print("PASS 100 forest views, 3128 route samples: same non-village candidates and shadows; no changed branch, lining or verge admission.")
    print("m | submissions: old / window / village | detail, caster, meadow triangles: old / village")
    for s in [5900,5950,7048,7100,7150,7200,7250]:
        k='K0',s
        print(s,a[k][3],b[k][3],c[k][3],a[k][7],c[k][7],a[k][8],c[k][8],old['K+C',s][6] if s%5==0 else '-',new['K+C',s][6] if s%5==0 else '-')
    check=subprocess.check_output([sys.executable,here.parent/'Canopy78/run.py',exe,base,'0','--candidate',isolated],text=True)
    print(check.splitlines()[-1])
