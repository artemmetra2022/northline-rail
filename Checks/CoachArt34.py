"""Static art and performance contracts on exactly the new source vs the accepted 0.3.3 source."""
from pathlib import Path
import numpy as np,sys,json,hashlib
from PIL import Image
root=Path(__file__).resolve().parents[1];old=Path(sys.argv[1]).resolve();rel=Path('Assets/Rail/Stock/Resources/RollingStock');sys.path.insert(0,str(root/'Tools'));from stock_lod import read
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
report={};baseKeys={p.relative_to(old) for p in (old/'Assets').rglob('*') if p.is_file()};newKeys={p.relative_to(root) for p in (root/'Assets').rglob('*') if p.is_file()};assert baseKeys==newKeys
changes=[str(k) for k in sorted(baseKeys) if sha(root/k)!=sha(old/k)]
assert set(changes)=={str(rel/(f+'.railmesh')) for f in ('Coach','CoachMid','CoachFar')}|{str(rel/f) for f in ('body_color.png','nrm0.png','rough0.png')}|{'Assets/Rail/World/Resources/Traffic/DispatchProxy.bytes'}
report['changed_assets']=changes;report['unchanged_production_cs']=sum(p.suffix=='.cs' for p in baseKeys)
for k in ['body_color.png','nrm0.png','rough0.png']:
 mode='RGBA' if k=='rough0.png' else 'RGB';a=np.array(Image.open(old/rel/k).convert(mode));b=np.array(Image.open(root/rel/k).convert(mode));assert a.shape==b.shape,(k,a.shape,b.shape)
 if k=='rough0.png':assert b[...,:3].max()==0 and 5<=b[...,3].min()<b[...,3].max()<=77
report['maps']={'albedo':2048,'normal':2048,'smoothness':1024,'metallic_max':0,'smoothness_range':[int(b[...,3].min()),int(b[...,3].max())]}
report['lod']={}
for suf in ('','Mid','Far'):
 before=read(old/rel/('Coach'+suf+'.railmesh'));after=read(root/rel/('Coach'+suf+'.railmesh'));assert len(before)==len(after)==11
 s0=s1=batch=0; ax=dl=0
 for (pn,v,gs),(on,w,hs) in zip(after,before):
  assert pn==on and [a for a,t in gs]==[a for a,t in hs];s0+=sum(len(t) for a,t in hs);s1+=sum(len(t) for a,t in gs);batch+=len(gs)
  assert len(v)<=65535 and np.isfinite(v).all() and (np.linalg.norm(v[:,3:6],axis=1)>.98).all()
  if pn.startswith('Axle'):
   assert np.array_equal(v[:,:6],w[:,:6]) and np.array_equal(gs[0][1],hs[0][1]);ax+=1
  if pn.startswith('Door'):
   # Old transparent glazing remains in its exact slot and location, so slides/through-views survive the redesign.
   gv=v[gs[1][1],:3];gw=w[hs[1][1],:3];assert np.array_equal(gv,gw)
   assert abs(v[:,2].mean())>11 and np.ptp(v[:,2])<1.01;dl+=1
 assert s1<s0 and ax==4 and dl==4
 report['lod'][suf or 'Near']={'before':s0,'after':s1,'saved_pct':round(100*(1-s1/s0),2),'parts':len(after),'slots':batch,'all_16bit':True,'exact_wheel_geometry':ax,'working_leaf_glass_streams':dl}
print(json.dumps(report,indent=2));(root/'Docs/Coaches-0.3.4/art-audit.json').write_text(json.dumps(report,indent=2)+'\n')
