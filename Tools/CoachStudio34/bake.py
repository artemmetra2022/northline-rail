"""Reproject exterior paint and add real fittings; preserve original wheel signatures and articulated nodes.
Run once, always against the pristine verified 0.3.3 archive: python Tools/CoachStudio34/bake.py ../base"""
import sys,json,os
from pathlib import Path
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
import atlas as A
from details import details,uv
from interior import rebudget
ROOT=Path(__file__).resolve().parents[2];sys.path.insert(0,str(ROOT/'Tools'));from stock_lod import read,write
REL=Path('Assets/Rail/Stock/Resources/RollingStock');old=Path(sys.argv[1]).resolve()/REL;new=ROOT/REL
if not os.getenv("ONLY_MID"):A.make(old,new)
near=read(old/'Coach.railmesh');_,v,g=near[0];t=g[0][1]
pos,inv=np.unique(v[t,:3].reshape(-1,3).round(4),axis=0,return_inverse=True);tt=inv.reshape(-1,3)
graph=coo_matrix((np.ones(tt.size),(tt.ravel(),tt[:,[1,2,0]].ravel())),shape=(len(pos),)*2);n,l=connected_components(graph,directed=False);lab=np.zeros(len(v),np.uint8)
for k in range(n):
 xyz=pos[l==k];size=np.ptp(xyz,axis=0);mi=xyz.min(0);ma=xyz.max(0)
 code=1 if size[2]>25 and size[1]>2.5 and size[0]>2.6 else 2 if mi[1]>=3.65 else 3 if size[2]>24 and ma[1]<1.4 else 0
 if code:lab[t[l[tt[:,0]]==k].ravel()]=code
lookup={row.tobytes():int(k) for row,k in zip(v,lab)}
def wrap(pn,v,gs,lod):
 if pn=="Body":
  v,inter=rebudget(v,gs[0][1],lod);gs=[(gs[0][0],inter)]+gs[1:]
 out=v.copy();out[:,6]=(A.PAD+v[:,6]*A.O)/2048;out[:,7]=1-(A.PAD+(1-v[:,7])*A.O)/2048
 if pn.startswith('Axle'):return (pn,out,gs)
 vv=[out];total=len(v);gg=[]
 for key,t in gs:
  if key!='Passenger':gg.append((key,t));continue
  t=t.copy();xyz=v[t,:3];mid=xyz.mean(1);norm=v[t,3:6].mean(1);x,y,z=mid.T;side=np.where(x<0,-1,1);chart=np.zeros(len(t),'i')
  if pn=='Body':
   lab=np.array([lookup.get(row.tobytes(),0) for row in v]);cl=np.median(lab[t],axis=1)
   chart[(cl==1)&(abs(x)>1.11)&(y<3.65)&(np.abs(norm[:,0])>.23)]=1
   chart[(cl==1)&(y>=3.57)&(norm[:,1]>.22)]=2;chart[(cl==2)&(norm[:,1]>.2)]=2
   chart[(cl==3)&(abs(x)>1.14)]=1;chart[(cl==1)&(abs(z)>12.91)&(abs(norm[:,2])>.5)]=4
  elif pn.startswith('Door'):chart[abs(norm[:,0])>.2]=3
  for k in (1,2,3,4):
   for sn in (-1,1):
    b=(chart==k)&(side==sn)
    if not b.any():continue
    ix,inv=np.unique(t[b],return_inverse=True);w=v[ix].copy();X,Y,Z=w[:,:3].T
    if k==1:w[:,6:]=uv(A.RG,np.clip((-sn*Z+13.55)/27.1,0,1),np.clip((4.06-Y)/3.18,0,1))
    elif k==2:w[:,6:]=uv(A.RF,np.clip((Z+13.55)/27.1,0,1),np.clip((X+1.50)/3,0,1))
    elif k==3:w[:,6:]=uv(A.DO,np.clip(.5-sn*(Z-(11.95 if pn.endswith('F') else -11.95))/.96,0,1),np.clip((3.126-Y)/2.16,0,1))
    else:w[:,6:]=uv(A.sw['soot'],np.clip((X+1.45)/2.90,0,1),np.clip((4.10-Y)/3.2,0,1))
    t[b]=total+inv.reshape(-1,3);vv.append(w);total+=len(w)
  d=details(pn,lod)
  if d.v:
   vv.append(np.array(d.v,dtype='f'));t=np.vstack((t,np.array(d.t)+total));total+=len(d.v)
  gg.append((key,t))
 v=np.concatenate(vv);ts=np.concatenate([t.ravel() for _,t in gg]);idx=np.unique(ts);vv,inv=np.unique(v[idx],axis=0,return_inverse=True);rem=np.zeros(len(v),int);rem[idx]=inv
 return (pn,vv,[(name,rem[t]) for name,t in gg])
report=json.loads((ROOT/'Docs/Coaches-0.3.4/counts.json').read_text()) if os.getenv('ONLY_MID') else {}
for lod,suf in enumerate(('','Mid','Far')):
 if os.getenv('ONLY_MID') and suf!='Mid':continue
 parts=read(old/('Coach'+suf+'.railmesh'));after=[wrap(n,v,g,lod) for n,v,g in parts];write(new/('Coach'+suf+'.railmesh'),after)
 report[suf or 'Near']={p[0]:[len(p[1]),sum(len(ts) for _,ts in p[2]),len(a[1]),sum(len(ts) for _,ts in a[2])] for p,a in zip(parts,after)}
print(json.dumps(report,indent=2));(ROOT/'Docs/Coaches-0.3.4/counts.json').write_text(json.dumps(report,indent=2)+'\n')
