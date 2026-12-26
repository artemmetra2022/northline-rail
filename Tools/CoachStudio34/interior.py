"""Preserve tables/upholstery silhouette; move detail budget from bevels on obscured seat pedestals to exterior.
Only whole welded original islands inside main saloon below window sill eligible. Never doors, exterior, wheels or backs."""
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
def rebudget(v,t,lod):
 xyz=v[t,:3];pts,inv=np.unique(xyz.reshape(-1,3).round(4),axis=0,return_inverse=True);tt=inv.reshape(-1,3);A=coo_matrix((np.ones(tt.size),(tt.ravel(),tt[:,[1,2,0]].ravel())),shape=(len(pts),)*2);n,l=connected_components(A,directed=False)
 lab=l[tt[:,0]];keep=np.ones(len(t),bool);vv=[];tri=[];count=0
 for k in range(n):
  subset=np.flatnonzero(lab==k);ids=t[subset];p=v[ids,:3];mi=p.min((0,1));ma=p.max((0,1));dx,dy,dz=ma-mi
  if not (max(abs(mi[0]),abs(ma[0]))<1.33 and mi[1]>1.21 and ma[1]<2.02 and max(abs(mi[2]),abs(ma[2]))<=10.85 and dx>.70 and dz>.08):continue
  keep[subset]=False;count+=1
  pedestal=mi[1]<1.4
  if lod==2 and pedestal:continue
  cx,cy,cz=(ma+mi)/2;bevel=min(.045,dy*.20,dz*.15);nx=dx*.5;nz=dz*.5
  outline=[(-nx,-nz+bevel),(-nx+bevel,-nz),(nx-bevel,-nz),(nx,-nz+bevel),(nx,nz-bevel),(nx-bevel,nz),(-nx+bevel,nz),(-nx,nz-bevel)] if lod==0 else [(-nx,-nz),(nx,-nz),(nx,nz),(-nx,nz)]
  lo=np.array([[cx+X,mi[1],cz+Z] for X,Z in outline]);hi=lo.copy();hi[:,1]=ma[1]
  sourcecent=p.mean(1);sn=v[ids,3:6].mean(1);ar=np.linalg.norm(np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]),axis=1);sw=v[ids,6:8]
  def face(q,no):
   no=no/np.linalg.norm(no);q=np.array(q);scores=3*np.maximum(0,sn@no)-np.linalg.norm(sourcecent-q.mean(0),axis=1)+.08*np.log(1+ar*1000)
   sel=int(scores.argmax());tc=sw[sel].mean(0);uv=tc+(sw[sel]-tc)*.30
   # tiled from inside original UV island; compact surface not running gear.
   coordinate=[uv[j%3] for j in range(len(q))];b=len(v)+len(vv);vv.extend(np.column_stack([q,np.tile(no,(len(q),1)),coordinate]))
   dot=np.dot(np.cross(q[1]-q[0],q[2]-q[0]),no)
   for j in range(1,len(q)-1):tri.append([b,b+j+1,b+j] if dot>0 else [b,b+j,b+j+1])
  face(hi.copy(),np.array([0,1,0]));face(lo.copy(),np.array([0,-1,0]))
  for j in range(len(lo)):
   m=(j+1)%len(lo);nn=(lo[j]+lo[m])/2-[cx,mi[1],cz];nn[1]=0
   # Exact outward plane normal (not radial vector) on chamfer.
   e=lo[m]-lo[j];no=np.array([e[2],0,-e[0]]);no=no if no@nn>0 else -no
   face([lo[j],lo[m],hi[m],hi[j]],no)
 assert count==132,(lod,count);return np.vstack([v,np.asarray(vv,dtype='<f4')]),np.vstack([t[keep],np.asarray(tri,dtype='i4')])
