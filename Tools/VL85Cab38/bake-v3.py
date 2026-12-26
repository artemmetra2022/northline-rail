"""Convert authored VL85 v3 GLB into private, pivoted Unity railmesh instances. No procedural replacement models."""
from pathlib import Path
import numpy as np, struct,json,io,gzip,math,sys,re,hashlib,collections
from scipy.spatial.transform import Rotation
from PIL import Image
import vtk
from vtk.util.numpy_support import numpy_to_vtk,numpy_to_vtkIdTypeArray,vtk_to_numpy
here=Path(__file__).resolve().parent
src=Path(sys.argv[1]); project=Path(sys.argv[2]); output=Path(sys.argv[3])
P=project/'Assets/Rail/Stock/Resources/Vl85Cab38';P.mkdir(exist_ok=True,parents=True);output.mkdir(exist_ok=True,parents=True)
raw=src.read_bytes();assert hashlib.sha256(raw).hexdigest()=='5a39b920c730b4445134f494b8ce40de86727d09e2fb620158f3ea699f650a68'
jlen=struct.unpack_from('<I',raw,12)[0];g=json.loads(raw[20:20+jlen]);buf=raw[28+jlen:];assert len(g['nodes'])==2211 and len(g['scenes'][0]['nodes'])==2211
def acc(i):
 a=g['accessors'][i];v=g['bufferViews'][a['bufferView']];return np.frombuffer(buf,dtype={5126:'<f4',5123:'<u2',5125:'<u4',5121:'u1'}[a['componentType']],count=a['count']*{'VEC3':3,'VEC2':2,'SCALAR':1}[a['type']],offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(a['count'],-1)
def sfloat(v):return (format(float(v),'.7f').rstrip('0').rstrip('.') or '0')+'f'
def vec(x):return 'new Vector3('+','.join(map(sfloat,x))+')'
def meta(p,template,mod=lambda s:s):
 text=template.read_text();guid=hashlib.sha256(('Northline38/'+str(p.relative_to(project))).encode()).hexdigest()[:32]
 Path(str(p)+'.meta').write_text(mod(re.sub(r'(?m)^guid: .*','guid: '+guid,text)))
ex=project/'Assets/Rail/Stock/Resources/Vl85Private35';meta(P,Path(str(ex)+'.meta'))
materials=[]; cs=''
for i,m in enumerate(g['materials']):
 a=m['pbrMetallicRoughness'];color=a.get('baseColorFactor',[1]*4)[:3];gamma=[12.92*x if x<=.0031308 else 1.055*x**(1/2.4)-.055 for x in color]
 maps=[]
 for inp,suf in [(m.get('normalTexture'),'N'),(a.get('metallicRoughnessTexture'),'F')]:
  if inp is None:maps.append('');continue
  image=g['images'][g['textures'][inp['index']]['source']];v=g['bufferViews'][image['bufferView']];d=buf[v['byteOffset']:v['byteOffset']+v['byteLength']]
  key=image['name']+(suf if suf=='N' else 'S'+str(round(a.get('metallicFactor',1)*100)))
  pp=P/(key+'.png')
  if not pp.exists():
   b=Image.open(io.BytesIO(d)).convert('RGB');b.thumbnail((512,512),Image.Resampling.LANCZOS)
   if suf=='F':
    arr=np.array(b);R=(arr[:,:,2]*float(a.get('metallicFactor',1))).astype('uint8');alpha=255-(arr[:,:,1]*float(a.get('roughnessFactor',1))).astype('uint8');z=0*R;b=Image.fromarray(np.stack([R,z,z,alpha],-1))
   b.save(pp);meta(pp,ex/'VL85Atlas.png.meta',lambda t:t.replace('4096','512').replace('sRGBTexture: 1','sRGBTexture: 0').replace('textureType: 0','textureType: '+('1' if suf=='N' else '0')).replace('wrapU: 1','wrapU: 0').replace('wrapV: 1','wrapV: 0'))
  maps.append(key)
 materials.append({'name':m['name'],'rgb':gamma,'metal':a.get('metallicFactor',1),'smooth':1-a.get('roughnessFactor',1),'maps':maps})
 cs+='new Finish("'+m['name']+'",new Color('+','.join(map(sfloat,gamma))+'),'+sfloat(a.get('metallicFactor',1))+','+sfloat(1-a.get('roughnessFactor',1))+',"'+maps[0]+'","'+maps[1]+'"),\n'
def pt(i):return np.array(g['nodes'][i].get('translation',[0,0,0]))*[1,1,-1]
# Fixed semantic bindings for this SHA only.
group={};pivot={}
def bind(key,ids,v):
 pivot[key]=np.asarray(v,dtype=float);group.update({i:key for i in ids})
bind('Wheel',[0,1109,1110,1111,1137,1138,1139,1140,*range(1838,1844),1857,*range(1859,1865)],pt(0))
bind('Reverse',[1172,1173],pt(1141));bind('Brake',[1200,1201,*range(1883,1891)],pt(1191));bind('Aux',[1221,1222,*range(1910,1918)],pt(1212))
bind('WipeL',[22,23],[-1.28,1.14,.985]);bind('WipeR',[56,57],[1.28,1.14,.985])
needles=[279,353,427,501,566,631,696,761,827]
for k,i in enumerate(needles):bind('Gauge'+str(k),[i],pt(i))
for k,i in enumerate([87,89,91,93,95]):bind('Lamp'+str(k),[i],pt(i))
for key,i in [('PantoA',1033),('PantoB',1029),('Horn',1097),('Wiper',1037),('Light',1057),('Dome',980),('Emergency',956)]:
 bind(key,[i]+([i+2] if i>=1024 else [i+1]),pt(i))
bind('Shell',[],[0,0,0])
def st(w,s):
 d=s.encode();n=len(d)
 while n>=128:w.write(bytes([(n&127)|128]));n>>=7
 w.write(bytes([n])+d)
def dec(pos,nor,uv,tri,cap):
 if len(tri)<=cap:return pos,nor,uv,tri
 m=vtk.vtkPolyData();pts=vtk.vtkPoints();pts.SetData(numpy_to_vtk(pos,deep=True));m.SetPoints(pts);cells=vtk.vtkCellArray();cells.SetData(numpy_to_vtkIdTypeArray(np.arange(0,tri.size+1,3,dtype=np.int64),deep=True),numpy_to_vtkIdTypeArray(tri.astype('int64').ravel(),deep=True));m.SetPolys(cells)
 # Weld identical position/normal/UV vertices only; the glTF controls seam conventions.
 nt=numpy_to_vtk(nor,deep=True);nt.SetName('N');m.GetPointData().SetNormals(nt);ut=numpy_to_vtk(uv,deep=True);ut.SetName('UV');m.GetPointData().SetTCoords(ut)
 q=vtk.vtkQuadricDecimation();q.SetInputData(m);q.SetTargetReduction(1-cap/len(tri));q.SetAttributeErrorMetric(True);q.SetNormalsWeight(.06);q.SetTCoordsWeight(.015);q.MapPointDataOn();q.Update();out=q.GetOutput()
 p=vtk_to_numpy(out.GetPoints().GetData()).copy();n=vtk_to_numpy(out.GetPointData().GetNormals()).copy();v=vtk_to_numpy(out.GetPointData().GetTCoords()).copy();f=vtk_to_numpy(out.GetPolys().GetConnectivityArray()).copy().reshape(-1,3)
 if len(f)<3 or not all(np.isfinite(x).all() for x in [p,n,v]) or np.max(np.maximum(pos.min(0)-p.min(0),p.max(0)-pos.max(0)))>max(.0005,np.ptp(pos,axis=0).max()*.04):
  # Stable geometry-only vertex clustering fallback for pathological near-planar quadrics; never drop a visible node.
  step=np.maximum(np.ptp(pos,axis=0)/max(4,math.sqrt(cap/5)),.000001);key=np.c_[np.rint((pos-pos.min(0))/step),np.sign(np.round(nor,1))]
  _,w,ix=np.unique(key,axis=0,return_index=True,return_inverse=True);f=ix[tri];f=f[(f[:,0]!=f[:,1])&(f[:,0]!=f[:,2])&(f[:,1]!=f[:,2])];p,n,v=pos[w],nor[w],uv[w]
  if len(f)<3:return pos,nor,uv,tri
 return p,n,v,f
def bake(lod):
 writ=collections.defaultdict(lambda:collections.defaultdict(list));cache={};src_tri=0
 for i,node in enumerate(g['nodes']):
  idx=node['mesh'];groupname=group.get(i,'Shell');r=Rotation.from_quat(node.get('rotation',[0,0,0,1])).as_matrix();scale=np.array(node.get('scale',[1,1,1]));tr=np.array(node.get('translation',[0,0,0]));mesh=g['meshes'][idx]
  for j,prim in enumerate(mesh['primitives']):
   tag=(idx,j);a=prim['attributes'];orig=acc(prim['indices']).reshape(-1,3);src_tri+=len(orig)
   if tag not in cache:
    p,n,v=acc(a['POSITION']),acc(a['NORMAL']),acc(a['TEXCOORD_0']) if 'TEXCOORD_0'in a else np.zeros((len(acc(a['POSITION'])),2),'f4')
    size=np.max(np.ptp(p,axis=0)*np.abs(scale))
    cap=round((.14 if lod==0 else .045)*len(orig)) if len(orig)>380 else len(orig)
    if size<.04 and len(orig)>240:cap=min(cap,90 if lod==0 else 35)
    if len(orig)<230 or 'Текст' in mesh['name']:cap=len(orig)
    cache[tag]=dec(p,n,v,orig,max(18,cap))
   p,n,v,f=cache[tag];pos=(p*scale)@r.T+tr;norm=(n/scale)@r.T
   pos*=np.array([1,1,-1]);pos-=pivot[groupname];norm*=np.array([1,1,-1]);norm/=np.maximum(np.linalg.norm(norm,axis=1,keepdims=True),1e-8)
   # Neutralize the sculpted reference reading; C# animates from the calibrated scale endpoints.
   if i in needles:
    rr=Rotation.from_quat(node.get('rotation',[0,0,0,1])).as_matrix();pos=pos@rr;norm=norm@rr
   uv=v.copy();uv[:,1]=1-uv[:,1]
   writ[groupname][prim['material']].append((np.c_[pos,norm,uv].astype('<f4'),f[:,[0,2,1]] if np.prod(scale)>0 else f))
 data=io.BytesIO();data.write(struct.pack('<i',len(writ)));total=0;slots=0;parts={}
 for groupname,slotsdict in sorted(writ.items()):
  verts=[];inds=[];nv=0
  for mat,objects in sorted(slotsdict.items()):
   faces=[]
   for V,F in objects:
    verts.append(V);faces.append(F.astype('int32')+nv);nv+=len(V)
   inds.append((mat,np.vstack(faces).astype('<i4')))
  st(data,groupname);data.write(struct.pack('<i',nv));data.write(np.vstack(verts).tobytes());data.write(struct.pack('<i',len(inds)));slots+=len(inds);parts[groupname]=sum(len(F) for _,F in inds)
  for mat,F in inds:st(data,'Cab38_'+str(mat));data.write(struct.pack('<i',F.size));data.write(F.tobytes());total+=len(F)
 dst=P/('Desk'+('' if lod==0 else 'Mobile')+'.railmesh');dst.write_bytes(gzip.compress(data.getvalue(),compresslevel=5,mtime=0));meta(dst,ex/'VL85.railmesh.meta');print(lod,src_tri,total,slots,len(writ),len(dst.read_bytes()),flush=True)
 return dict(sourceTriangles=src_tri,triangles=total,renderers=len(writ),materialSlots=slots,parts=parts)
levels=[bake(0),bake(1)]
out=project/'Assets/Rail/Stock/CabCatalogue38.cs'
out.write_text('using UnityEngine;\nnamespace RailSim {internal static class CabCatalogue38{ internal struct Finish{internal string Name,Normal,Mask;internal Color Color;internal float Metal,Smooth;internal Finish(string n,Color c,float m,float s,string a,string b){Name=n;Color=c;Metal=m;Smooth=s;Normal=a;Mask=b;}}internal static readonly Finish[] Finishes={\n'+cs+'};internal static Vector3 Pivot(string role){switch(role){'+''.join('case "'+k+'": return '+vec(v)+';' for k,v in pivot.items())+'default:throw new System.ArgumentOutOfRangeException(nameof(role));}}}}')
meta(out,Path(str(project/'Assets/Rail/Stock/Vl85Cab35.cs')+'.meta'))
(output/'Geometry38.json').write_text(json.dumps({'sha256glb':hashlib.sha256(raw).hexdigest(),'sourceNodes':len(g['nodes']),'sourceMaterials':materials,'sourceImages':len(g['images']),'levels':levels,'pivots':{k:v.tolist()for k,v in pivot.items()}},indent=1,ensure_ascii=False))
