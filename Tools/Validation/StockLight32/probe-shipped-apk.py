"""Static evidence from the exact authorized 0.3.1 APK (UnityPy 1.23.0, no native Player execution)."""
import sys,zipfile,pathlib,re,hashlib,time,json,gc,os
import numpy as np,UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler
from UnityPy.enums import TextureFormat
q=pathlib.Path(sys.argv[1]).resolve();zpath=next((q/'inputs').glob('*.apk'));t0=time.monotonic()
facts={'apk':zpath.name,'sha256':hashlib.sha256(zpath.read_bytes()).hexdigest(),'bytes':zpath.stat().st_size,'scope':'Static Unity serialized resources from 0.3.1; model data checked, native frame not run.'}
root=q/'base/Assets/Rail/Stock/Resources/RollingStock'
def entry(z,name):
 g=re.search(r'^guid: ([0-9a-f]{32})$',(root/(name+'.meta')).read_text(),re.M)[1];return UnityPy.load(z.read('assets/bin/Data/'+g))
with zipfile.ZipFile(zpath) as z:
 env=entry(z,'rough0.png');o=next(x for x in env.objects if x.type.name=='Texture2D').read();tex=np.array(o.image.convert('RGBA'));facts['imported_mask']={'width':o.m_Width,'height':o.m_Height,'format':TextureFormat(o.m_TextureFormat).name,'mip_count':o.m_MipCount,'red_min':int(tex[:,:,0].min()),'red_max':int(tex[:,:,0].max()),'red_mean':float(tex[:,:,0].mean()),'fraction_red_at_least_250':float((tex[:,:,0]>=250).mean()),'alpha_range':[int(tex[:,:,3].min()),int(tex[:,:,3].max())]}
 out={}
 for key in ['EP20','EP20Mid','EP20Far','Coach','CoachMid','CoachFar']:
  env=entry(z,key+'.railmesh');oldsum=fixsum=area=0.;nt=nv=0;count=0;parts=[]
  for ob in env.objects:
   if ob.type.name!='Mesh':continue
   # This reader knows the vertex streams. Unity 6000.3.15f1 adds 40 tail bytes
   # to Mesh vs its available 6000.3 type tree. Validate decoded counts/indices
   # separately rather than silently treating this as a complete deserialization.
   d=ob.read(check_read=False);h=MeshHandler(d);h.process()
   v=np.array(h.m_Vertices,dtype='f4');n=np.array(h.m_Normals,dtype='f4');assert v.shape==n.shape and np.isfinite(n).all() and np.isfinite(v).all()
   cnt=0
   for mesh in h.get_triangles():
    ix=np.asarray(mesh,dtype='i4');assert ix.min()>=0 and ix.max()<len(v);cnt+=len(ix);vp=v[ix];fn=-np.cross(vp[:,1]-vp[:,0],vp[:,2]-vp[:,0]);ar=np.linalg.norm(fn,axis=1);sn=n[ix].mean(axis=1);ll=np.linalg.norm(sn,axis=1);ok=(ar>1e-9)&(ll>1e-8);sn=sn[ok]/ll[ok,None];f=fn[ok];area+=np.sum(ar[ok],dtype='f8');oldsum+=np.sum(sn*f,dtype='f8');fixsum+=np.sum((sn[:,[1,2,0]]*[-1,1,1] if key.startswith('EP20') else sn)*f,dtype='f8')
   nt+=cnt;nv+=len(v);parts.append([d.m_Name,len(v),cnt]);count+=1;del h,d,n,v;gc.collect()
  out[key]={'parts':count,'vertices':nv,'triangles':nt,'shipped_cosine':oldsum/area,'cosine_if_axis_fixed':fixsum/area,'part_counts':parts};print(key,out[key]['shipped_cosine'],out[key]['cosine_if_axis_fixed'],flush=True)
 facts['imported_meshes']=out
 assert facts['imported_mask']['fraction_red_at_least_250']>.999
 assert out['EP20']['shipped_cosine']<.05 and out['EP20']['cosine_if_axis_fixed']>.98
facts['seconds']=round(time.monotonic()-t0,3)
(q/'apk-static32/report.json').write_text(json.dumps(facts,ensure_ascii=False,indent=2)+'\n');print(json.dumps(facts['imported_mask']))

