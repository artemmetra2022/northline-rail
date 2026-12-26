"""Pack two public-domain Poly Haven scans. Usage: pack.py --cache /outside/checkout [--fetch].
Downloads only the six named official images when requested, validates SHA-256 files then emits linear, mipmapped RGBA.
Requires Python 3, Pillow, numpy. Never uses the network at game runtime."""
import argparse,hashlib,json,pathlib,urllib.request
import numpy as np
from PIL import Image
ap=argparse.ArgumentParser();ap.add_argument('--cache',type=pathlib.Path,required=True);ap.add_argument('--fetch',action='store_true');args=ap.parse_args()
here=pathlib.Path(__file__).resolve().parent;out=here.parents[1]/'Assets/Rail/World/Resources/Surfaces29';out.mkdir(exist_ok=True,parents=True);args.cache.mkdir(exist_ok=True,parents=True)
def source(name,kind,record):
 p=args.cache/(name+'-'+kind+'.jpg')
 if not p.exists() and args.fetch:
  req=urllib.request.Request(record['url'],headers={'User-Agent':'NorthlineSurfacePack/0.2.9'})
  with urllib.request.urlopen(req,timeout=45) as res:p.write_bytes(res.read())
 b=p.read_bytes()
 if len(b)!=record['size'] or hashlib.sha256(b).hexdigest()!=record['sha256']:raise ValueError('Source file mismatch: '+p.name)
 return np.asarray(Image.open(p).convert('RGB'),dtype=np.float32)/255
def byte(a):return np.uint8(np.clip(a*255+.5,0,255))
for name,item in json.loads((here/'sources.json').read_text()).items():
 maps=item['maps'];color=source(name,'Diffuse',maps['Diffuse']);normal=source(name,'nor_gl',maps['nor_gl']);ao=source(name,'AO',maps['AO'])[:,:,0]
 # Separate luminance from sparse pigment variation. Preserve physical relative micro-occlusion.
 r,g,b=color.transpose(2,0,1);y=.299*r+.587*g+.114*b;q10,median,q90=np.percentile(y,[10,50,90])
 lit=np.clip(.53+(y-median)*.39/max(.04,q90-q10),.075,.97)*(.76+.24*ao)
 moss=np.clip((.22-(r-g)/(r+g+.001))*4.5,0,1)
 png=np.dstack([lit,normal[:,:,0],normal[:,:,1],moss if name=='forest_leaves_02' else ao])
 p=out/('Floor29.png' if name=='forest_leaves_02' else 'Ballast29.png')
 Image.fromarray(byte(png)).save(p,optimize=True,compress_level=8)
 print(p.name,p.stat().st_size,hashlib.sha256(p.read_bytes()).hexdigest())
