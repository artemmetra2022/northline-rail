#!/usr/bin/env python3
"""Offline deterministic release properties for Northline 0.3.5; checks files, not a Unity build."""
from pathlib import Path
import collections, json, zipfile, struct, hashlib, sys, re
p=Path(sys.argv[1]).resolve() if len(sys.argv)>1 else Path(__file__).resolve().parents[1]
a=p/'Assets';mesh=a/'Rail/Stock/Resources';complete=(a/'Rail/Resources/PrivateFleet035Ready.txt').is_file()
families={'RollingStock/Tank35':(7,[38757,13180,5860]),'RollingStock/Gondola35':(8,[60208,20468,8802]),'Double35/DoubleDeck':(11,[81022,36229,22848]),'Vl85Private35/VL85':(28,[154702,75342,25387])}
sys.path.insert(0,str(p/'Tools'));from stock_lod import read
result={}
for key,(parts,numbers) in families.items():
 fs=[mesh/(key+x+'.railmesh') for x in ('','Mid','Far')];present=[x.is_file() for x in fs]
 if not any(present):assert not complete,key;continue
 assert all(present),(key,present);actual=[]
 for f in fs:
  d=read(f);assert len(d)==parts and len({n for n,v,g in d})==parts
  actual.append(sum(t.size//3 for n,v,g in d for m,t in g))
 assert actual==numbers,(key,actual,numbers)
 result[key]=actual
if complete:
 for f in ('Exterior','Interior','VL85Atlas','TrackScanColour','TrackScanRelief','Tank35Color','Tank35Metal','Gondola35Color','Gondola35Metal','Gondola35Normal'):
  l=list(a.rglob(f+'.png'));assert len(l)==1;data=l[0].read_bytes();assert data[:8]==b'\x89PNG\r\n\x1a\n';w,h=struct.unpack('>II',data[16:24]);assert 32<=w<=4096 and 32<=h<=4096
# Earlier 0.3.4 contained separately credited CC0 vegetation, people and shore sources in Tools.
# Assert the exact pre-existing allow-list and byte digests; no donor of the FIVE new models is shipped.
base_sources=json.loads((p/'Docs/Fleet-0.3.5/Base-0.3.4-ModelSources.json').read_text())
raw={x.relative_to(p).as_posix().lower():hashlib.sha256(x.read_bytes()).hexdigest() for x in p.rglob('*') if x.is_file() and x.suffix.lower() in {'.glb','.gltf','.fbx','.blend'}}
assert raw==base_sources,('unexpected donor source/modified inherited reference',set(raw)^set(base_sources))
paths={x.relative_to(p).as_posix().lower() for x in p.rglob('*') if x.is_file()}
assert not any(x.endswith(('.apk','.aab','.zip','.dll','.pfx','.tgz','.jks')) for x in paths)
cfg=(p/'ProjectSettings/ProjectSettings.asset').read_text();assert 'bundleVersion: 0.3.7' in cfg and 'AndroidBundleVersionCode: 19' in cfg
print(json.dumps({'complete_private':complete,'real_mesh_triangles':result,'android_version_code':19,'raw_models_from_0_3_5_uploads':0,'unmodified_reference_sources_inherited_from_base':len(raw),'built_player':False},ensure_ascii=False))
