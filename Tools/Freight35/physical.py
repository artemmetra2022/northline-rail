"""Numerical gauge/contact envelope with actual baked triangles. No physical train claims."""
from pathlib import Path
import numpy as np,sys,json
from PIL import Image
root=Path(__file__).resolve().parents[2];stock=root/'Assets/Rail/Stock/Resources/RollingStock';sys.path.insert(0,str(Path(sys.argv[1]).resolve()/'Tools'));from stock_lod import read
report=json.loads((root/'Tools/Freight35/geometry-report.json').read_text());result={};total=0
for kind,d in report.items():
 r=d['radii'];levels={}
 for suffix in ('','Mid','Far'):
  vlist=read(stock/(kind+'35'+suffix+'.railmesh'));vals=[];worst=0.;marks=[]
  for n,v,g in vlist:
   if not n.startswith('Axle'):continue
   p=v[g[0][1],:3];sidepoints=[]
   for sign in (-1,1):
    q=p.copy();q[:,:,0]*=sign
    # actual width intersection rail head [0.760,0.834], sample both blade edges plus all source vertices inside.
    uv=q[:,:,0];mask=(uv>=.760)&(uv<=.834);eligible=[q[mask]]
    for x in (.760,.834):
     for a,b in [(0,1),(1,2),(2,0)]:
      A=q[:,a];B=q[:,b];av=A[:,0];bv=B[:,0];m=(np.minimum(av,bv)<=x)&(np.maximum(av,bv)>=x)&(abs(bv-av)>1e-10)
      s=(x-av[m])/(bv[m]-av[m]);eligible.append(A[m]*(1-s[:,None])+B[m]*s[:,None])
    pts=np.vstack(eligible);assert len(pts)>0
    samples=[]
    for a in np.deg2rad(np.arange(0,360,5)):
     # rail-plane lower envelope, source pitch radius in exact world metre.
     y=pts[:,1]*np.cos(a)-pts[:,2]*np.sin(a);samples.append(float(y.min()+r));total+=1
    vals.extend(samples)
   marks.append(v[g[0][1][-1],:3].mean(0).tolist())
  levels[suffix or 'Near']={'min_mm':float(min(vals)*1000),'max_mm':float(max(vals)*1000),'p95_abs_mm':float(np.percentile(abs(np.array(vals))*1000,95)),'sample_count':len(vals),'mark_centroids':marks}
  assert max(abs(min(vals)),abs(max(vals)))<.040,(kind,suffix,min(vals),max(vals))
 for nt in ['Color','Metal','Normal']:
  f=stock/(kind+'35'+nt+'.png')
  if not f.exists():continue
  im=Image.open(f);assert im.size==(2048,2048)
  a=np.array(im)
  if nt=='Metal':assert a[:,:,0].max()<=48 and a[:,:,3].max()<=72 and a[:,:,3].min()>=14
 result[kind]=levels
print('PASS',total,'actual railhead lower-envelope samples at 5 degree wheel increments. Signed gaps are approximate display mesh, not a simulator collision measurement.')
print(json.dumps(result,indent=2));(root/'Tools/Freight35/gauge-report.json').write_text(json.dumps(result,indent=2))
