"""One-time lossless door partition. Run from 0.2.1: python Tools/split_coach_doors.py path/to/pristine-0.2.0
No triangle is cut or generated. The derived LODs keep original source vertex attributes.
"""
from pathlib import Path
import sys
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from stock_lod import read,write
REL=Path('Assets/Rail/Stock/Resources/RollingStock')
NAMES=('DoorRF','DoorRR','DoorLF','DoorLR')
def partition(source,dest):
 refs=read(source/'Coach.railmesh');name,verts,groups=next(p for p in refs if p[0]=='Body')
 t=np.vstack([tt for _,tt in groups]);weld,inv=np.unique(np.round(verts[:,:3],4),axis=0,return_inverse=True)
 wt=inv[t];graph=coo_matrix((np.ones(wt.size),(wt.ravel(),wt[:,[1,2,0]].ravel())),shape=(len(weld),)*2)
 nn,lab=connected_components(graph,directed=False);ids=lab[inv];membership=np.zeros(len(verts),dtype='u1')
 found=[0]*4
 for i in range(nn):
  points=verts[ids==i,:3];a,b=points.min(0),points.max(0);c=(a+b)/2
  if not(1.25<abs(c[0])<1.43 and abs(abs(c[2])-11.95)<.025 and .55<b[2]-a[2]<1.01 and 1<b[1]<3.14 and .9<b[1]-a[1]<2.2):continue
  index=(0 if c[0]>0 else 2)+(0 if c[2]>0 else 1);membership[ids==i]=index+1;found[index]+=1
 assert found==[2,2,2,2],found
 lut={}
 for row,k in zip(verts,membership):
  key=row.tobytes();assert key not in lut or lut[key]==k;lut[key]=k
 for suffix in ('','Mid','Far'):
  original=read(source/('Coach'+suffix+'.railmesh'));result=[];newdoors=[];expected=sum(sum(t.size for _,t in gs) for _,v,gs in original)
  for n,v,gs in original:
   if n!='Body':result.append((n,v,gs));continue
   labels=np.array([lut[row.tobytes()] for row in v])
   for j,part in enumerate(('Body',*NAMES)):
    pieces=[]
    for m,t in gs:
     assert (labels[t[:,0]]==labels[t[:,1]]).all() and (labels[t[:,0]]==labels[t[:,2]]).all(),(part,m)
     sub=t[labels[t[:,0]]==j]
     if len(sub):pieces.append((m,sub))
    assert pieces and (j==0 or [m for m,t in pieces]==['Passenger','Glass'])
    used=np.unique(np.concatenate([t.ravel() for _,t in pieces]));r=np.full(len(v),-1,dtype='i4');r[used]=np.arange(len(used))
    block=(part,v[used],[(m,r[t]) for m,t in pieces]);(result if j==0 else newdoors).append(block)
  result.extend(newdoors);assert len(result)==11 and sum(sum(t.size for _,t in gs) for _,v,gs in result)==expected
  # These four factory-model ruby lamps sit directly over the four doors. Partition
  # their material slot by side, without introducing any extra mesh renderer.
  for k,(n,v,gs) in enumerate(result):
   if n!='Body':continue
   slots=[]
   for m,t in gs:
    if m!='RubyLight':slots.append((m,t));continue
    centre=v[t,:3].mean(axis=1)
    atdoor=(np.abs(np.abs(centre[:,2])-11.95)<.075)&(centre[:,1]>3.15)
    assert np.any(atdoor) and np.any(~atdoor)
    slots.append((m,t[~atdoor]))  # vehicle-end marker lights use the unchanged material
    for side,label in [(1,'DoorLensR'),(-1,'DoorLensL')]:
     subset=t[(centre[:,0]*side>0)&atdoor];assert len(subset);slots.append((label,subset))
   result[k]=(n,v,slots)
  write(dest/('Coach'+suffix+'.railmesh'),result)
  print(suffix or 'Near',[(n,sum(len(t) for _,t in gs)) for n,_,gs in newdoors])
if __name__=='__main__':partition(Path(sys.argv[1])/REL,Path(__file__).resolve().parents[1]/REL)
