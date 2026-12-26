from pathlib import Path
import hashlib,json,re
from PIL import Image
import numpy as np
p=Path(__file__).resolve().parents[1]
src=json.loads((p/'Tools/SurfaceSources/sources.json').read_text())
for name,q in src.items():
 assert q['license']=='CC0-1.0' and q['page']=='https://polyhaven.com/a/'+name and len(q['maps'])==3
 for k,v in q['maps'].items():
  assert v['url'].startswith('https://dl.polyhaven.org/file/ph-assets/') and len(v['sha256'])==64
imdir=p/'Assets/Rail/World/Resources/Surfaces29'
for n,sha in [('Ballast29','ea86542f2e51eb3c972a3c35e0cb245a59c88825a125878404648f3e3882e0e3'),('Floor29','2fc42c4ac80f972bffc2f13386dd13eef597dfdae09e1043df93088cb1e45fe6')]:
 f=imdir/(n+'.png');a=np.asarray(Image.open(f));assert a.shape==(1024,1024,4) and hashlib.sha256(f.read_bytes()).hexdigest()==sha
 q=np.percentile(a,[10,90],axis=(0,1));span=q[1]-q[0]
 assert span[0]>45 and span[1]>15 and span[2]>15
 meta=Path(str(f)+'.meta').read_text()
 for key in ['enableMipMap: 1','sRGBTexture: 0','alphaUsage: 1','isReadable: 0','filterMode: 2','aniso: 4','textureCompression: 1']:assert key in meta
 print('PASS:',n,'authentic packed map + mip/anisotropic/linear settings; P10–P90 per channel',span)

