"""Generate two distant traffic meshes solely from the shipped Far stock and its own textures.
No external assets. Source full/Mid/Far meshes and materials are read only. Requires NumPy/Pillow.
"""
import numpy as np,sys,gzip,struct
from PIL import Image
from pathlib import Path
from stock_lod import read
ROOT=Path(__file__).resolve().parents[1];stock=ROOT/'Assets/Rail/Stock/Resources/RollingStock'
dest=ROOT/'Assets/Rail/World/Resources/Traffic/DispatchProxy.bytes';dest.parent.mkdir(parents=True,exist_ok=True)
def proxy(model, wheels=False):
    loco=model=='EP20';coords=[];tri=[];colors=[];offset=0
    size=.625 if loco else .46;base=6.765 if loco else 9.5
    pivots=[base,0,-base] if loco else [base,-base]
    mats={n:np.asarray(Image.open(stock/f).convert('RGB')) for n,f in [('Enamel','Enamel.png'),('Passenger','body_color.png')]};mats['Steel']=mats['Enamel']
    fixed={'Glass':(46,66,79),'Lamp':(243,225,164),'RubyLight':(157,27,19),'DoorLensR':(98,24,17),'DoorLensL':(98,24,17)}
    for name,v,gs in read(stock/(model+'Far.railmesh')):
        axle=name.startswith('Axle')
        if wheels and name!='Axle0':continue
        if not wheels and axle:continue
        p=v[:,:3].copy()
        if wheels:mark_pos=p[-18:].copy();mark_tri=[];mark_colors=[]

        if name in ('Front','Centre','Rear'):p[:,2]+={'Front':base,'Centre':0,'Rear':-base}[name]
        elif axle and not wheels:
            k=int(name[4:]);p[:,2]+=pivots[k//2]+(1 if k%2==0 else -1)*(1.45 if loco else 1.25);p[:,1]+=size
        coords.append(p)
        for mat,ind in gs:
            if wheels:
                mark=ind.min(axis=1)>=len(v)-18
                body=~mark
                mark_tri.extend((ind[mark]-(len(v)-18)).tolist())
            else:body=np.ones(len(ind),dtype=bool)
            tri.append(ind[body]+offset)
            if mat in mats:
                tex=mats[mat];uv=v[ind,6:8].mean(axis=1);x=np.clip((uv[:,0]*tex.shape[1]).astype(int),0,tex.shape[1]-1);y=np.clip(((1-uv[:,1])*tex.shape[0]).astype(int),0,tex.shape[0]-1)
                colors.append(tex[y[body],x[body]])
                if wheels:mark_colors.extend(tex[y[~body],x[~body]].tolist())
            else:colors.append(np.tile(fixed[mat],(len(ind),1)))
        offset+=len(p)
    pos=np.vstack(coords);tris=np.vstack(tri);col=np.vstack(colors);orig=pos[tris]
    area=np.linalg.norm(np.cross(orig[:,1]-orig[:,0],orig[:,2]-orig[:,0]),axis=1)
    if wheels:
        pos=pos[:-18]
        target=250 if loco else 200;step=np.array([.095,.095,.095])
    else:
        target=(7500-6*266) if loco else (3900-4*216);step=np.array([.14,.135,.205])
    while True:
        cell=np.floor(pos/step+.5).astype('i');keys,idx=np.unique(cell,axis=0,return_inverse=True)
        q=np.stack([np.bincount(idx,weights=pos[:,i],minlength=len(keys)) for i in range(3)],axis=1)/np.bincount(idx)[:,None]
        ti=idx[tris];ok=(ti[:,0]!=ti[:,1])&(ti[:,0]!=ti[:,2])&(ti[:,1]!=ti[:,2]);ids=np.nonzero(ok)[0]
        ids=ids[np.argsort(-area[ids],kind='stable')];_,u=np.unique(np.sort(ti[ids],axis=1),axis=0,return_index=True);ids=ids[u]
        points=q[ti[ids]];normal=np.cross(points[:,1]-points[:,0],points[:,2]-points[:,0]);good=np.linalg.norm(normal,axis=1)>1.e-7;ids=ids[good]
        if len(ids)<=target:break
        step*=1.13
    selected=ti[ids];used,remap=np.unique(selected,return_inverse=True);q=q[used].astype('<f4');indices=remap.reshape(-1,3).astype('<u2');c=col[ids].astype('u1')
    if wheels:
        indices=np.vstack([indices,np.asarray(mark_tri,dtype='<u2')+len(q)])
        q=np.vstack([q,mark_pos]);c=np.vstack([c,np.asarray(mark_colors,dtype='u1')])
    assert len(q)<65536 and len(indices)*3<65535 and np.isfinite(q).all()
    print(model,len(tris),'source triangles ->',len(indices),'traffic triangles;',len(q),'vertices; grid',step.round(3),'bounds',q.min(0).round(2),q.max(0).round(2))
    return q,indices,c
def run():
 with dest.open('wb') as raw,gzip.GzipFile(filename='',fileobj=raw,mode='wb',mtime=0,compresslevel=9) as f:
    f.write(b'NTR8');f.write(struct.pack('<HH',1,4))
    for model in ['EP20','Coach']:
        for wheel in (False,True):
         p,t,c=proxy(model,wheel);f.write(struct.pack('<HH',len(p),len(t)));f.write(p.tobytes());f.write(t.tobytes());f.write(c.tobytes())

if __name__=='__main__':run()
