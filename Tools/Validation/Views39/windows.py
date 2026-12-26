"""Ray/triangle test against shipped LOD0 body, seats and glazing, not bounding boxes."""
from pathlib import Path
import sys,json,numpy as np
p=Path(__file__).resolve().parents[3];sys.path.insert(0,str(p/'Tools'));from stock_lod import read
res=p/'Assets/Rail/Stock/Resources';out=Path(sys.argv[1])
rows=[]
for file,glass,X,Y,Z in [('Double35/DoubleDeck','DoubleGlass',.80,4.14,2.60),('RollingStock/Coach','Glass',.83,2.54,1.72)]:
 parts=read(res/(file+'.railmesh'));tris=[];labels=[]
 for n,v,gs in parts:
  if n not in ['Body','Interior','UpperInterior']:continue
  for mat,t in gs:
   xyz=v[t,:3];sel=(xyz[:,:,0].max(axis=1)>X-.05)&(xyz[:,:,1].max(axis=1)>Y-.6)&(xyz[:,:,1].min(axis=1)<Y+.6)&(xyz[:,:,2].max(axis=1)>Z-2)&(xyz[:,:,2].min(axis=1)<Z+2)
   tris.append(xyz[sel]);labels += [mat]*sum(sel)
 a=np.concatenate(tris);labels=np.array(labels);v0=a[:,0,:];e1=a[:,1,:]-v0;e2=a[:,2,:]-v0
 def cast(yaw,pitch):
  alpha,beta=np.radians([yaw,pitch]);d=np.array([np.sin(alpha)*np.cos(beta),-np.sin(beta),np.cos(alpha)*np.cos(beta)])
  h=np.cross(d,e2);div=np.einsum('ij,ij->i',e1,h);det=np.divide(1,div,where=np.abs(div)>1.e-7);s=np.array([X,Y,Z])-v0;u=det*np.sum(s*h,axis=1);q=np.cross(s,e1);v=det*(q@d);t=det*np.sum(e2*q,axis=1);ix=np.nonzero((np.abs(div)>1e-7)&(u>=0)&(v>=0)&(u+v<=1)&(t>.01))[0]
  return None if len(ix)==0 else (str(labels[ix[t[ix].argmin()]]),float(t[ix].min()))
 centre=cast(72,3);rays=[cast(72+d,3+v) for d in np.arange(-12,13,3) for v in np.arange(-8,9,2)]
 print(file,centre, sum(bool(g) and g[0]==glass for g in rays),len(rays),flush=True)
 assert centre and centre[0]==glass and sum(bool(g) and g[0]==glass for g in rays)>=45
 rows.append(dict(model=file,eye=[X,Y,Z],centralHit=centre[0],distance=centre[1],glassRays=sum(bool(g) and g[0]==glass for g in rays),rays=len(rays)))
out.write_text(json.dumps(rows,ensure_ascii=False,indent=2))
