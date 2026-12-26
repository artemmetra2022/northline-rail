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
def ep20_bands(axle):
    """Asymmetric tyre witness stripes on the two stepped outer faces of each wheel."""
    points,triangles=[],[]
    # Stagger the pairs so the bogie frame never hides every stripe simultaneously.
    phase=int(axle[4:])*2.4
    for angle,width in [(phase+.3,.075),(phase+2.35,.105),(phase+4.32,.15)]:
        for sign in (-1,1):
            for inner,outer,x in [(.470,.565,.856),(.576,.612,.835)]:
                start=len(points)
                for radius in (inner,outer):
                    for theta in (angle-width/2,angle+width/2):
                        points.append([sign*x,radius*np.cos(theta),radius*np.sin(theta),
                                       0,-sign,0,6/128,.5])
                faces=np.array([[0,1,2],[1,3,2]])+start
                triangles.extend(faces if sign>0 else faces[:,::-1])
    return np.array(points,np.float32),np.array(triangles,np.int32)

def add_bands(name,v,groups):
    # The proxy baker expects the original 18 inspection vertices at the end.
    split=len(v)-18
    points,faces=ep20_bands(name)
    if np.array_equal(v[split-len(points):split],points):
        return v,groups
    updated=[]
    for material,t in groups:
        t=np.where(t>=split,t+len(points),t)
        if material=='Enamel':
            t=np.concatenate([faces+split,t])
        updated.append((material,t))
    return np.concatenate([v[:split],points,v[split:]]),updated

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
                if model=="EP20" and n in marks:
                    v,gs=add_bands(n,v,gs)
                parts.append((n,v,gs))
            write(dest/name,parts);print(name,len(marks)*16,'new triangles')
if __name__=='__main__':run()
