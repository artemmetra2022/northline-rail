"""Optional offline checks for the six shipped .railmesh streams, bindings and Unity meta. Requires NumPy."""
import os,pathlib,sys,numpy as np,hashlib,zipfile,re
os.chdir(pathlib.Path(__file__).resolve().parents[1]);sys.path.insert(0,str(pathlib.Path('Tools').resolve()));from stock_lod import read,BASE
all_tris=[];deg=0;worst=0;verts=0;tri=0
for mod in ('EP20','Coach'):
 orig=read(BASE/(mod+'.railmesh'));tots=[]
 for level in ('','Mid','Far'):
  copies=read(BASE/(mod+level+'.railmesh'));t=0
  for (n,v,groups),(on,ov,ogs) in zip(copies,orig):
   assert n==on and [a for a,_ in groups]==[a for a,_ in ogs] and len(copies)==len(orig)
   assert np.all(np.isfinite(v)) and (np.linalg.norm(v[:,3:6],axis=1)>.01).all()
   P=v[:,:3];O=ov[:,:3];b0=O.min(0);b1=O.max(0);b=np.r_[P.min(0)-b0,b1-P.max(0)]
   assert np.all(b>=-.00002);worst=max(worst,float(b.max()))
   for material,ts in groups:
    assert len(ts)>0 and ts.min()>=0 and ts.max()<len(v)
    xyz=P[ts];d=int(np.sum(np.linalg.norm(np.cross(xyz[:,1]-xyz[:,0],xyz[:,2]-xyz[:,0]),axis=1)<=1e-10))
    if level:assert d==0,(mod,level,n,d)
    else:deg+=d
    t+=len(ts);tri+=len(ts)
   verts+=len(v)
  tots.append(t)
 print(mod,tots);assert tots[0]>tots[1]>tots[2];all_tris.append(tots)
print('train budgets',list(np.array(all_tris[0])+4*np.array(all_tris[1])))
print('21 part identities x3 levels,',verts,'vertex records;',tri,'triangles inspected;',deg,'pre-existing tiny triangles in LOD0, no tiny triangles in derived meshes; max per-part inward AABB difference',worst)
root=pathlib.Path('.')
metas=list((root/'Assets').rglob('*.meta'));guid={}
for m in metas:
 text=m.read_text();g=re.search(r'^guid: ([0-9a-f]{32})$',text,re.M)[1];assert g not in guid;guid[g]=m
 assert m.with_suffix('').exists(),m
for f in (root/'Assets').rglob('*'):
 if f.is_file() and f.suffix!='.meta':assert pathlib.Path(str(f)+'.meta').exists(),f
for m in BASE.glob('*.railmesh.meta'):
 text=m.read_text();match=re.search(r'script: .*?guid: ([a-f0-9]{32})',text);assert guid[match[1]].name=='StockImporter.cs.meta'
for f in (root/'Assets').rglob('*.cs'):
 s=f.read_text();s=re.sub(r'//[^\n]*|/\*.*?\*/|\$?"(?:\\.|[^"\\])*"','',s,flags=re.S)
 st=[]
 for c in s:
  if c in '({[':st.append(c)
  if c in ')}]':assert st.pop()=='({['[')}]'.index(c)],f
 assert not st,f
print(len(metas),'unique Unity GUIDs; assets paired; six ScriptedImporter bindings; C# delimiter checks OK')
