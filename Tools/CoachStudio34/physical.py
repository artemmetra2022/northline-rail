"""Independent shape envelope and door proof (real source triangles, not a Unity capture)."""
from pathlib import Path
import numpy as np,sys,json
from PIL import Image
root=Path(__file__).resolve().parents[2];stockpath='Assets/Rail/Stock/Resources/RollingStock';stock=root/stockpath
sys.path.insert(0,str(root/'Tools'));from stock_lod import read
result={'doorway':{},'finish':{}};rays=0
for suf in ('','Mid','Far'):
 mo={n:(v,groups) for n,v,groups in read(stock/('Coach'+suf+'.railmesh'))}
 for side in (-1,1):
  for end in (-1,1):
   n='Door'+('R' if side>0 else 'L')+('F' if end>0 else 'R');v,g=mo[n]
   # Both right leaves open in game, mirrored left opening is a diagnostic only.
   for o,slide,should_block in [(0,0,True),(.24,1.075,False)]:
    cnt=0
    units=[(v[:,:3]+[o*side,0,-slide*end],np.vstack([t for m,t in g]))]
    if not should_block:
     w,gg=mo['Body'];units.append((w[:,:3],np.vstack([t for m,t in gg])))
    for p,t in units:
     tr=p[t].copy();tr[:,:,0]*=side
     ck=(tr[:,:,2].max(1)>end*11.95-.34)&(tr[:,:,2].min(1)<end*11.95+.34)&(tr[:,:,0].max(1)>.91)&(tr[:,:,0].min(1)<1.9);tr=tr[ck]
     a,b,c=tr[:,0],tr[:,1],tr[:,2];by,bz=(b-a)[:,1:3].T;cy,cz=(c-a)[:,1:3].T;det=by*cz-bz*cy;ok=abs(det)>1e-8;det=np.where(ok,det,1)
     for y in np.linspace(1.269,3.005,29):
      for dz in np.linspace(-.317,.317,27):
       py=y-a[:,1];pz=end*11.95+dz-a[:,2];u=(py*cz-pz*cy)/det;w=(by*pz-bz*py)/det;x=a[:,0]+u*(b-a)[:,0]+w*(c-a)[:,0];hit=(ok&(u>=0)&(w>=0)&(u+w<=1)&(x>.95)&(x<1.90)).any();cnt+=int(hit);rays+=1
    assert cnt==((29*27) if should_block else 0),(suf,n,should_block,cnt)
    result['doorway'][(suf or 'Near')+'_'+n+('_locked' if should_block else '_clear')]=cnt
im=Image.open(stock/'rough0.png').convert('RGBA');out=[]
while True:
 a=np.array(im);out.append((im.size,int(a[...,:3].max()),int(a[...,3].max())));assert a[...,:3].max()==0 and a[...,3].max()<=76
 if im.width==1:break
 im=im.resize((im.width//2,im.height//2),Image.Resampling.BOX)
result.update({'rays':rays,'mip_levels':out,'caveat':'CPU source, not native ETC2 decode; left travel diagnostic only.'})
p=root/'Docs/Coaches-0.3.4/doorway-material.json';p.write_text(json.dumps(result,indent=2));print('PASS',rays,'door/clearance samples,',len(out),'mip levels dielectric/nonzero diffuse.')
