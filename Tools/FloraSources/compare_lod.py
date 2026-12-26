#!/usr/bin/env python3
"""Measure static impostor silhouette overlap against authored mesh for six azimuths.
This is a CPU geometry/alpha comparison at a common orthographic physical scale."""
from pathlib import Path
import math,json,numpy as np
from PIL import Image
root=Path(__file__).resolve().parent
code=(root/'convert.py').read_text().split('spec=')[0]
code=code.replace('def raster(parts,angle):','def raster(parts,angle,fixed=None,save=True):')
code=code.replace("y0=-.02;y1=1.02;S=384","r=r if fixed is None else fixed\n    y0=-.02;y1=1.02;S=384")
code=code.replace('i=tile(image)','i=tile(image) if save else -1')
g={'__file__':str(root/'convert.py')};exec(code,g)
spec=[('pineA',0),('pineC',0),('pineD',0),('birch',2),('birch',3),('bush',0)]
proof=[]
for source,i in spec:
    p,name=g['read'](root/(source+'.glb'),i)
    views=[g['raster'](p,a) for a in [0,math.pi/3,2*math.pi/3,math.pi/2]]
    mid=[g['card'](v) for v in views[:3]];far=[g['card'](views[0]),g['card'](views[3])]
    allpts=np.concatenate([q[0] for q in p+mid+far])
    fixed=float(np.max(np.linalg.norm(allpts[:,[0,2]],axis=1))*1.05)
    vals=[]
    for deg in [0,30,60,90,120,150]:
        a=math.radians(deg); near=np.asarray(g['raster'](p,a,fixed,False)[-1])[:,:,3]>127
        row={'degrees':deg}
        for key,model in [('mid',mid),('far',far)]:
            alpha=np.asarray(g['raster'](model,a,fixed,False)[-1])[:,:,3]>127
            row[key+'_iou']=round(np.count_nonzero(alpha&near)/max(1,np.count_nonzero(alpha|near)),4)
            row[key+'_coverage_ratio']=round(np.count_nonzero(alpha)/max(1,np.count_nonzero(near)),4)
        vals.append(row)
    proof.append({'model':name,'same_unit_scale':fixed,'angles':vals})
    print(name, min(a['mid_iou'] for a in vals),min(a['far_iou'] for a in vals),flush=True)
(root/'lod-silhouette.json').write_text(json.dumps(proof,indent=2))

