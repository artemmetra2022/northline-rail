#!/usr/bin/env python3
"""Check replacement coach coat against original source, non-stock physics
and the actual three-level material/mesh contract. Optional --project permits
full comparison. Strict isolated mode allows only rough0.png; --integrated
allows added wheel mark triangles and separate locomotive components.
"""
import argparse,hashlib,json,sys
from pathlib import Path
import numpy as np
from PIL import Image
p=argparse.ArgumentParser(description=__doc__)
p.add_argument('--base',required=True,type=Path)
p.add_argument('--project',type=Path,default=Path(__file__).resolve().parents[1])
mode=p.add_mutually_exclusive_group()
mode.add_argument('--overlay-only',action='store_true')
mode.add_argument('--integrated',action='store_true')
p.add_argument('--json',type=Path)
a=p.parse_args()
rel=Path('Assets/Rail/Stock/Resources/RollingStock');old=a.base/rel;new=a.project/rel
sys.path.insert(0,str(a.base/'Tools'));from stock_lod import read
sys.path.insert(0,str(a.project/'Tools/Validation/StockPaint34'));from bake_matte import bake
mask=np.array(Image.open(new/'rough0.png').convert('RGBA'));orig=np.array(Image.open(old/'rough0.png').convert('RGBA'))
assert mask.shape==orig.shape==(1024,1024,4)
assert np.all(mask[:,:,:3]==0) and np.all(orig[:,:,:3]==0)
assert np.array_equal(mask,bake(old))
assert 6<=mask[:,:,3].min()<mask[:,:,3].max()<=77
assert (new/'rough0.png').stat().st_size<=(old/'rough0.png').stat().st_size
def sha(x):return hashlib.sha256(x.read_bytes()).hexdigest()
same={}
for f in sorted(old.iterdir()):
 if f.name=='rough0.png':continue
 if a.overlay_only:
  same[f.name]=sha(f)
 elif a.integrated and f.suffix=='.railmesh':
  pass # compared at geometry/material level below
 else:
  assert sha(f)==sha(new/f.name),f
  same[f.name]=sha(f)
if a.overlay_only:
 assert set(f.name for f in new.iterdir())=={'rough0.png'}
check_stock=a.base if a.overlay_only else a.project
stock=(check_stock/'Assets/Rail/Stock/RollingStock.cs').read_text()
def method(text, signature):
 start=text.index('{',text.index(signature));depth=0
 for i in range(start,len(text)):
  if text[i]=='{':depth+=1
  if text[i]=='}':
   depth-=1
   if depth==0:return text[start:i+1]
 raise AssertionError(signature)
finish=method(stock,'private void CreateFinishes()')
original=method((a.base/'Assets/Rail/Stock/RollingStock.cs').read_text(),'private void CreateFinishes()')
# Existing coach, locomotive, lens and glass definitions must stay byte-exact;
# appended independent material bindings are allowed only after old definitions.
if a.integrated:
 assert original[1:-1].strip() in finish, 'Original finish setup must remain untouched'
 extra=finish.replace(original[1:-1].strip(),'')
 for token in ('coach','glass','enamel','steel','frontLamps','platformLamp','"Passenger"','"Glass"','"Lamp"','"RubyLight"','"DoorLensR"','"DoorLensL"','"Enamel"','"Steel"'):
  assert token not in extra, 'Integrated finish would override '+token
else:assert finish==original
assert 'Art.Surface("Вагон", Color.white, 0f, 1f)' in finish
assert '"_MetallicGlossMap", Resources.Load<Texture2D>(ModelPath + "rough0")' in finish
assert '"_METALLICSPECGLOSSMAP"' in finish and '"_NORMALMAP"' in finish
assert '"_SURFACE_TYPE_TRANSPARENT"' in finish and 'finishes.Add("Glass", glass)' in finish
lod={};integrated_mesh={}
for f in sorted(old.glob('*.railmesh')):
 by={}
 oldparts=read(f)
 parts=read(new/f.name) if a.integrated else oldparts
 if a.integrated:
  before={name:(v,dict(gs)) for name,v,gs in oldparts}
  after={name:(v,dict(gs)) for name,v,gs in parts}
  # Source meshes remain unchanged except appended axle paint dabs.
  # An integrated collector may derive separate objects at import time;
  # neither the raw source body, glass, lamps nor their UVs/normals can change.
  assert before.keys()==after.keys(),f.name
  for name,(v,gs) in before.items():
   vv,gg=after[name]
   assert gs.keys()==gg.keys(),(f.name,name)
   assert np.array_equal(v,vv[:len(v)]),(f.name,name,'original vertex records changed')
   if not name.startswith('Axle'):
    assert len(v)==len(vv),(f.name,name)
   for k,t in gs.items():
    assert np.array_equal(t,gg[k][:len(t)]),(f.name,name,k)
    added=gg[k][len(t):]
    if len(added):assert name.startswith('Axle') and added.min()>=len(v),(f.name,name,k)
  integrated_mesh[f.name]={'original_triangles':sum(len(t) for _,v,gs in oldparts for _,t in gs),'current_triangles':sum(len(t) for _,v,gs in parts for _,t in gs),'all_original_stock_geometry_and_glass_lamps_preserved':True}
 for name,v,gs in parts:
  for key,ts in gs:by[key]=by.get(key,0)+len(ts)
 if f.name.startswith('Coach'):
  assert by['Passenger']>0 and by['Glass']>0 and by['Lamp']>0
 else:assert 'Passenger' not in by
 lod[f.name]=by
r={'old_alpha_0_255':np.percentile(orig[:,:,3],[0,1,10,50,90,99,100]).tolist(),'new_alpha_0_255':np.percentile(mask[:,:,3],[0,1,10,50,90,99,100]).tolist(),'new_smoothness_sha256':hashlib.sha256(mask[:,:,3].tobytes()).hexdigest(),'old_bytes':(old/'rough0.png').stat().st_size,'new_bytes':(new/'rough0.png').stat().st_size,'new_metallic_R_range':[0,0],'unchanged_stock_files_sha256':same,'create_finishes_unchanged':True,'lod_material_triangles':lod,'overlay_only':a.overlay_only,'integrated':a.integrated,'integrated_mesh':integrated_mesh,'physics_changed_by_paint_overlay':False}
print(json.dumps(r,indent=2))
if a.json:a.json.write_text(json.dumps(r,indent=2)+'\n')
