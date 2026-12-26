"""0.3.3/code15 additions: software technical projection, not Unity.
Usage: python render_workers.py PROJECT OUTPUT [exact-CSharp-dump.bin]
Numpy + Pillow; reads only the installed pose packs, atlases and optional geometry-adapter dump.
"""
import numpy as np,gzip,struct,io,sys
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
root=Path(sys.argv[1])/'Assets/Rail/World/Resources/TrackWorkers34';out=Path(sys.argv[2]);out.mkdir(parents=True,exist_ok=True)
names=['VergeBrush','Inspection']
def read(name):
 f=io.BytesIO(gzip.decompress((root/(name+'Poses.bytes')).read_bytes())); assert f.read(8)==b'NW34\x01\x00\x02\x00';arr=[]
 for l in range(2):
  nv,ni,frames=struct.unpack('<HHB',f.read(5));uv=np.frombuffer(f.read(nv*4),'<u2').reshape(nv,2)/65535;ix=np.frombuffer(f.read(ni*2),'<u2').reshape(-1,3)
  ps=[];ns=[]
  for i in range(frames):
   ps.append(np.frombuffer(f.read(nv*6),'<i2').reshape(nv,3)/10000);ns.append(np.frombuffer(f.read(nv*3),'i1').reshape(nv,3)/127)
  arr.append((uv,ix,np.array(ps),np.array(ns)))
 assert not f.read(1);return arr
def texture(name):return np.asarray(Image.open(root/(name+'.png')).convert('RGB'))
def shade(n):return np.clip(.57+.43*n@np.array([.35,.8,.48]),.33,1.05)
def raster(img,dep,xy,depth,attributes,tex=None,perspective=False):
 h,w=img.shape[:2];lo=np.maximum(0,np.floor(xy.min(0)).astype(int));hi=np.minimum([w-1,h-1],np.ceil(xy.max(0)).astype(int))
 if np.any(hi<lo):return
 m=np.column_stack([xy[1]-xy[0],xy[2]-xy[0]])
 det=m[0,0]*m[1,1]-m[1,0]*m[0,1]
 if abs(det)<1e-8:return
 xs,ys=np.meshgrid(np.arange(lo[0],hi[0]+1),np.arange(lo[1],hi[1]+1));q=np.stack([xs,ys],-1)
 bc=(q-xy[0])@np.array([[m[1,1],-m[0,1]],[-m[1,0],m[0,0]]]).T/det
 inside=(bc[:,:,0]>=-.001)&(bc[:,:,1]>=-.001)&(bc.sum(-1)<=1.001)
 if not np.any(inside):return
 bc=np.dstack([1-bc.sum(-1),bc]);zz=bc@depth;inside&=zz>dep[ys,xs]
 if not np.any(inside):return
 xi,yi=xs[inside],ys[inside];b=bc[inside];z=zz[inside]
 if perspective:b=(b*depth[None,:])/z[:,None]
 attrs=b@attributes;n=attrs[:,:3];light=shade(n)
 if tex is not None:
  uv=attrs[:,3:5];th,tw=tex.shape[:2];col=tex[np.clip(((1-uv[:,1])*(th-1)).astype(int),0,th-1),np.clip((uv[:,0]*(tw-1)).astype(int),0,tw-1),:3]
 else:col=attrs[:,3:6]
 col=col*light[:,None]
 if perspective:
  fog=np.clip((1/z-55)/120,0,.72);col=col*(1-fog[:,None])+np.array([143,161,171])*fog[:,None]
 img[yi,xi]=np.clip(col,0,255);dep[yi,xi]=z
def orthographic(name,lod,frame,angle,scale=184,wh=(330,380)):
 uv,ix,poses,norm=read(name)[lod];p=poses[frame];n=norm[frame];tex=texture(name);a=np.radians(angle);right=np.array([np.cos(a),0,np.sin(a)]);up=np.array([0,1,0]);front=np.cross(right,up);w,h=wh
 pxy=np.c_[p@right,p@up]*[scale,-scale]+[w/2+15,h-34];z=p@front
 img=np.full((h,w,3),[72,81,84],dtype='u1');img[h-34:]=[100,96,81];dep=np.full((h,w),-999.);attrs=np.column_stack([n,uv])
 for face in ix:raster(img,dep,pxy[face],z[face],attrs[face],tex)
 return Image.fromarray(img)
def fonts(size):
 for p in ['/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf','/usr/share/fonts/truetype/liberation2/LiberationSans-Regular.ttf']:
  if Path(p).exists():return ImageFont.truetype(p,size)
 return ImageFont.load_default()
def sheet():
 img=Image.new('RGB',(1320,840),(26,33,38));d=ImageDraw.Draw(img);d.text((20,13),'NORTHLINE RAIL 0.3.3 / code15  •  additions',font=fonts(26),fill=(234,235,229));d.text((22,47),'Work crews — original CC0 tevy meshes, custom work poses • offline technical render, NOT Unity',font=fonts(18),fill=(176,195,198))
 for i,name in enumerate(names):
  for j,(lod,ph,angle) in enumerate([(0,0,0),(0,3,-50),(0,8,90),(1,3,35)]):
   x,y=j*330,i*380+80;img.paste(orthographic(name,lod,ph,angle),(x,y));d.text((x+7,y+352),f'{name} | LOD{lod}, phase {ph}, view {angle}°',font=fonts(14),fill='white')
 img.save(out/'workers_phases_033.png')
def unit(x):return x/np.linalg.norm(x)
def clip_polygon(poly,near=.25):
 result=[]
 for i,a in enumerate(poly):
  b=poly[(i+1)%len(poly)];inside=a[2]>=near;other=b[2]>=near
  if inside:result.append(a)
  if inside!=other:result.append(a+(b-a)*((near-a[2])/(b[2]-a[2])))
 return result
def perspective_mesh(img,dep,camera,target,p,n,attrs,ix,tex=None):
 h,w=img.shape[:2];forward=unit(target-camera);right=unit(np.cross([0,1,0],forward));up=np.cross(forward,right);coords=(p-camera)@np.column_stack([right,up,forward]);packed=np.column_stack([coords,n,attrs]);f=h/(2*np.tan(np.radians(24)))
 for face in ix:
  q=packed[face]
  if q[:,2].max()<.25:continue
  if q[:,2].max()>150 and q[:,2].min()>150:continue
  clipped=clip_polygon(q) if q[:,2].min()<.25 else q
  for i in range(1,len(clipped)-1):
   t=np.array([clipped[0],clipped[i],clipped[i+1]]);z=t[:,2];xy=t[:,:2]/z[:,None]*[f,-f]+[w/2,h*.46]
   if xy[:,0].max()<0 or xy[:,0].min()>w or xy[:,1].max()<0 or xy[:,1].min()>h:continue
   raster(img,dep,xy,1/z,t[:,3:],tex,True)
def exact_context(dump):
 f=io.BytesIO(Path(dump).read_bytes());count=struct.unpack('<i',f.read(4))[0];assert count==2
 dt=np.dtype([('pos','<f4',(3,)),('normal','<f4',(3,)),('rgb','u1',(3,))])
 for k in range(count):
  s=struct.unpack('<i',f.read(4))[0];cam,tar=np.frombuffer(f.read(24),'<f4').reshape(2,3);nm=struct.unpack('<i',f.read(4))[0]
  w,h=1300,760;img=np.empty((h,w,3),dtype='u1');img[:]=np.linspace([102,135,156],[166,185,188],h)[:,None,:].astype('u1');dep=np.zeros((h,w),float)
  for m in range(nm):
   nv,ni=struct.unpack('<ii',f.read(8));data=np.frombuffer(f.read(nv*dt.itemsize),dt);ix=np.frombuffer(f.read(ni*4),'<i4').reshape(-1,3);perspective_mesh(img,dep,cam,tar,data['pos'],data['normal'],data['rgb'],ix)
  labels=[]
  for i,name in enumerate(names):
   d,x,nv,ni=struct.unpack('<ifii',f.read(16));data=np.frombuffer(f.read(nv*32),'<f4').reshape(nv,8);ix=np.frombuffer(f.read(ni*4),'<i4').reshape(-1,3)
   perspective_mesh(img,dep,cam,tar,data[:,:3],data[:,3:6],data[:,6:],ix,texture(name));labels.append(f'{name}: S={d}m, X={x:.2f}m')
  canvas=Image.new('RGB',(1300,870),(26,33,38));canvas.paste(Image.fromarray(img),(0,69));d=ImageDraw.Draw(canvas);d.text((15,9),f'NORTHLINE RAIL 0.3.3 / code15 additions — S={s} m',font=fonts(26),fill='white');d.text((16,41),'Exact C# route/track/terrain + installed posed meshes • offline technical projection, NOT Unity',font=fonts(17),fill=(175,198,202));d.text((16,837),'   |   '.join(labels)+'   •   vegetation/materials not rendered',font=fonts(16),fill='white');canvas.save(out/f'workers_context_{s}_033.png')
 assert not f.read(1)
sheet()
if len(sys.argv)>3:exact_context(sys.argv[3])

