"""Small inspection paint dabs on wheel web; identical all LOD. Existing slots/triangles/UV preserved. Run once on clean stock."""
import numpy as np
from pathlib import Path
from stock_lod import read,write
ROOT=Path(__file__).resolve().parents[1]
STOCK=ROOT/'Assets/Rail/Stock/Resources/RollingStock'
def outside_x(v,tri,yz,sign):
    p=v[tri,:3];q=p[:,:,1:];a=q[:,1]-q[:,0];b=q[:,2]-q[:,0];c=yz-q[:,0]
    det=a[:,0]*b[:,1]-a[:,1]*b[:,0];valid=np.abs(det)>1e-8
    u=np.divide(c[:,0]*b[:,1]-c[:,1]*b[:,0],det,out=np.zeros_like(det),where=valid)
    w=np.divide(a[:,0]*c[:,1]-a[:,1]*c[:,0],det,out=np.zeros_like(det),where=valid)
    good=valid&(u>=-1e-5)&(w>=-1e-5)&(u+w<=1.00001)
    x=p[:,0,0]+u*(p[:,1,0]-p[:,0,0])+w*(p[:,2,0]-p[:,0,0])
    x=sign*x[good];assert len(x)>0
    return sign*(x.max()+.004)
def dab(v,gs,model):
    coach=model=='Coach';material='Passenger' if coach else 'Enamel'
    points=[];tri=[];alltri=np.concatenate([t for _,t in gs])
    for sign in (-1,1):
        for j,r in enumerate((.312,.349,.386) if coach else (.39,.428,.466)):
            for k,ang in enumerate((.45,.49,.53)):
                yz=np.array([r*np.cos(ang),r*np.sin(ang)]);x=outside_x(v,alltri,yz,sign)
                normal=(sign,0,0) if coach else (0,-sign,0) # EP20 source axes; importer corrects
                uv=((568.5+k*1.1)/2048,1-(272.5+j*1.1)/2048) if coach else ((102.5+k*.15)/128,(1.5+j*.15)/4)
                points.append([x,*yz,*normal,*uv])
        off=len(points)-9
        for j in range(2):
            for k in range(2):
                a=off+3*j+k;ix=[a,a+3,a+1,a+1,a+3,a+4]
                if sign>0:ix=[ix[i] for i in [0,2,1,3,5,4]]
                tri.extend(np.array(ix).reshape(-1,3))
    return material,np.array(points,np.float32),np.array(tri,np.int32)
def run(source=STOCK,dest=STOCK):
    for model in ('Coach','EP20'):
        original={n:(v,gs) for n,v,gs in read(source/(model+'.railmesh'))}
        marks={n:dab(v,gs,model) for n,(v,gs) in original.items() if n.startswith('Axle')}
        for suffix in ('','Mid','Far'):
            name=model+suffix+'.railmesh';parts=[]
            for n,v,gs in read(source/name):
                if n in marks:
                    material,points,tri=marks[n]
                    assert not np.array_equal(v[-len(points):],points),'already marked'
                    gs=[(m,np.concatenate([t,tri+len(v)]) if m==material else t) for m,t in gs]
                    v=np.concatenate([v,points])
                parts.append((n,v,gs))
            write(dest/name,parts);print(name,len(marks)*16,'new triangles')
if __name__=='__main__':run()
