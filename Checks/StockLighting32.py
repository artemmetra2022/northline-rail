#!/usr/bin/env python3
"""Verify the released coat’s mask channels, normal-frame correspondence and distant face orientation. No native Unity call."""
import argparse,pathlib,sys,struct,gzip,json,hashlib,time
import numpy as np
from PIL import Image
P=argparse.ArgumentParser();P.add_argument('--project',type=pathlib.Path,default=pathlib.Path(__file__).resolve().parents[1]);P.add_argument('--base',type=pathlib.Path);P.add_argument('--json',type=pathlib.Path);a=P.parse_args();p=a.project.resolve();sys.path.insert(0,str(p/'Tools'));from stock_lod import read
t=time.perf_counter();folder=pathlib.Path('Assets/Rail/Stock/Resources/RollingStock');s=p/folder
rr=np.array(Image.open(s/'rough0.png').convert('RGBA'));assert rr.shape==(1024,1024,4) and np.all(rr[:,:,:3]==0)
f={'smoothness_alpha_sha256':hashlib.sha256(rr[:,:,3].tobytes()).hexdigest(),'mask_red':0,'pixel_count':int(rr.shape[0]*rr.shape[1])}
legacy_alpha='4c7ac41444985f90c5ab8cc12edb0c610ed44c430c71cc94e7426d17fff27397'
matte_alpha='19533b34e5337f99464ac074573e9c64313ec28162a28eb5570ce5c69978c162'
assert f['smoothness_alpha_sha256'] in (legacy_alpha,matte_alpha)
f['coat_version']='matte' if f['smoothness_alpha_sha256']==matte_alpha else 'original-32'
if f['coat_version']=='matte': assert rr[:,:,3].min()>=6 and rr[:,:,3].max()<=77
if a.base:
 b=a.base/folder;old=np.array(Image.open(b/'rough0.png').convert('RGBA'));assert np.all(old[:,:,0]==255) or np.all(old[:,:,0]==0)
 assert np.all(old[:,:,1:3]==0)
 assert hashlib.sha256(old[:,:,3].tobytes()).hexdigest()==legacy_alpha
 if f['coat_version']=='original-32': assert np.array_equal(old[:,:,3],rr[:,:,3])
 for x in s.glob('*'):
  if x.is_file() and x.name!='rough0.png': assert x.read_bytes()==(b/x.name).read_bytes(),x
out={}
for x in sorted(s.glob('*.railmesh')):
 areas=before=after=0.;tri=0
 for name,v,gs in read(x):
  for key,i in gs:
   xyz=v[i,:3];n=v[i,3:6].mean(axis=1);face=-np.cross(xyz[:,1]-xyz[:,0],xyz[:,2]-xyz[:,0]);ar=np.linalg.norm(face,axis=1);ln=np.linalg.norm(n,axis=1);ok=(ar>1e-8)&(ln>1e-8);n=n[ok]/ln[ok,None];face=face[ok];tri+=len(i);areas+=ar[ok].sum(dtype='f8');before+=np.sum(n*face,dtype='f8');after+=np.sum((n[:,[1,2,0]]*[-1,1,1] if x.name.startswith('EP20') else n)*face,dtype='f8')
 out[x.stem]={'triangles':tri,'old_cos':float(before/areas),'new_cos':float(after/areas)}
 if x.name.startswith('EP20'):assert abs(before/areas)<.06 and after/areas>.92
 else:assert after==before and after/areas>.98
f['raw_geometry']=out
proxy=p/'Assets/Rail/World/Resources/Traffic/DispatchProxy.bytes';proxy_results={}
with gzip.open(proxy,'rb') as z:
 header=z.read(8);assert header in (b'NTR7\x01\x00\x02\x00',b'NTR8\x01\x00\x04\x00')
 labels=('EP20','Coach') if header.startswith(b'NTR7') else ('EP20','EP20 wheel','Coach','Coach wheel')
 for name in labels:
  nv,nt=struct.unpack('<HH',z.read(4));v=np.frombuffer(z.read(nv*12),'<f4').reshape(-1,3);ix=np.frombuffer(z.read(nt*6),'<u2').reshape(-1,3);z.read(nt*3)
  assert len(ix)==nt and len(v)==nv and int(ix.max())<nv
  xyz=v[ix];mid=xyz.mean(1);cr=np.cross(xyz[:,1]-xyz[:,0],xyz[:,2]-xyz[:,0]);ar=np.linalg.norm(cr,axis=1);assert np.all(ar>0)
  n=cr/ar[:,None]
  if name.endswith(' wheel'):
   # NTR8 wheelset is a separate instanced pivot-space mesh; it does not
   # participate in the distant body side-orientation check.
   proxy_results[name]={'triangles':nt,'part':'pivot-space wheelset'}
   continue
  filter=(np.abs(mid[:,0])>1.34)&(np.abs(n[:,0])>.75);w=float(np.average(np.sign(mid[filter,0])*n[filter,0],weights=ar[filter]));assert w<-.6
  proxy_results[name]={'triangles':nt,'side_weighted_cos_before':w,'side_weighted_cos_after':-w}
 assert not z.read(1)
f['proxy_format']=header[:4].decode()
f['distant_proxy']=proxy_results
for n in ['Art.cs','Daylight.cs','NorthLine.cs','NorthLinePersistence.cs','NorthLineWeather.cs','Drive/Trip.cs','Drive/RunStore.cs','Drive/RunCodec.cs']:
 if a.base:assert (p/'Assets/Rail'/n).read_bytes()==(a.base/'Assets/Rail'/n).read_bytes(),n
f['seconds']=round(time.perf_counter()-t,3)
print(json.dumps(f,indent=2));a.json and a.json.write_text(json.dumps(f,indent=2)+'\n')

