"""Verify retained #77 train surfaces + Optics78, no rewrite of historical tests.
python -B Tools/Validation/Optics78/verify.py PROJECT BASE77 [--urp DXC_OUTPUT]
"""
import argparse,hashlib,json,re,subprocess,sys
from pathlib import Path
import numpy as np
from PIL import Image
from patina import bake
p=argparse.ArgumentParser(description=__doc__)
p.add_argument('project',type=Path)
p.add_argument('base',type=Path)
p.add_argument('--urp',type=Path)
a=p.parse_args()
root=a.project.resolve()/'Assets/Rail'
base=a.base.resolve()/'Assets/Rail'
assert root!=base
sys.path.insert(0,str(a.project.resolve()/'Tools'))
from stock_lod import read

def metadata(path):
    return Path(str(path)+'.meta').read_text()
def sig(path):
    return hashlib.sha256(path.read_bytes()).digest()

# Do not change any original livery, roughness map, door, lamp, compass,
# source normals or pressure-key geometry in order to change the lighting.
preserved=[]
for family in ('Stock/Resources/RollingStock','Resources/Ed431','Resources/VL10',
               'Resources/Chs4T','Resources/WagonMobile','World/Resources/Track71'):
    preserved.extend(p.relative_to(base) for p in (base/family).rglob('*')
                     if p.suffix in ('.png','.jpg','.bytes','.railmesh','.meta'))
preserved.extend([Path('Resources/Ed301.bytes'),Path('World/Resources/Traffic/DispatchProxy.bytes')])
assert len(preserved)>160
for f in preserved:
    assert sig(base/f)==sig(root/f),f
print('PASS',len(preserved),'stock and track assets/import settings retained byte-for-byte')

stock=root/'Stock/Resources/RollingStock'
paint=np.asarray(Image.open(stock/'rough0.png'))
assert paint.shape==(1024,1024,4) and not paint[:,:,:3].any()
rough=paint[:,:,3]
# CoachArt34 matte contract, compared byte-for-byte with the supplied release.
assert 5<=rough.min()<rough.max()<=77
for name,space,normal in [('rough0',0,0),('body_color',1,0),('nrm0',0,1)]:
    path=stock/(name+'.png')
    meta=metadata(path)
    assert 'enableMipMap: 1' in meta and f'sRGBTexture: {space}' in meta and f'textureType: {normal}' in meta
    assert np.asarray(Image.open(path)).std()>0
binding=(root/'Stock/RollingStock.cs').read_text()
for code in ['_NORMALMAP','_METALLICSPECGLOSSMAP','_SURFACE_TYPE_TRANSPARENT',
             'coach.SetTexture("_MetallicGlossMap", Resources.Load<Texture2D>(ModelPath + "rough0"))',
             'glass.SetShaderPassEnabled("ShadowCaster", false)']:
    assert code in binding,code
print('PASS nonmetal coach, alpha',rough.min(),rough.max(),'sha256',hashlib.sha256(rough.tobytes()).hexdigest())

# The EP20 importer's legacy axis correction is different from the other
# trains. Measure area-weighted alignment, including derived coach LODs.
assert 'new Vector3(-normal.y, normal.z, normal.x)' in (root/'Stock/Editor/StockImporter.cs').read_text()
for family in ('EP20','Coach','Tank35','Gondola35'):
    totals=[]
    scores=[]
    for suffix in ('','Mid','Far'):
        total=0
        area=alignment=0.
        for part,v,groups in read(stock/(family+suffix+'.railmesh')):
            assert np.isfinite(v).all() and (np.linalg.norm(v[:,3:6],axis=1)>.01).all()
            for mat,ix in groups:
                assert ix.min()>=0 and ix.max()<len(v)
                total+=len(ix)
                xyz=v[ix,:3]
                normals=v[ix,3:6].mean(1)
                if family=='EP20': normals=normals[:,[1,2,0]]*[-1,1,1]
                face=np.cross(xyz[:,2]-xyz[:,0],xyz[:,1]-xyz[:,0])
                n=np.linalg.norm(normals,axis=1)
                valid=n>1e-8
                alignment+=np.sum(face[valid]*normals[valid]/n[valid,None],dtype='f8')
                area+=np.linalg.norm(face[valid],axis=1).sum(dtype='f8')
        totals.append(total)
        scores.append(alignment/area)
    assert totals[0]>totals[1]>totals[2]>0
    assert scores[0]>.98 and min(scores)>(.98 if family=='Coach' else .92 if family=='EP20' else .85)
    print('PASS',family,'triangles',totals,'normal alignment',*[round(s,4) for s in scores])

data=root/'Resources/Patina78.png'
table=np.asarray(Image.open(data))
assert table.shape==(512,512,4) and np.array_equal(table,bake())
for k in ('sRGBTexture: 0','enableMipMap: 1','wrapU: 0','wrapV: 0','alphaUsage: 1','alphaIsTransparency: 0','isReadable: 0'):
    assert k in metadata(data),k
assert (np.percentile(table,90,axis=(0,1))-np.percentile(table,10,axis=(0,1))>65).all()
for axis in (0,1):
    values=np.moveaxis(table.astype(float),axis,0)
    gradient=np.mean(abs(np.diff(values,axis=0)),axis=(0,1))
    seam=abs(values[0]-values[-1]).mean(axis=0)
    assert (seam<gradient*1.6).all(),(seam,gradient)
print('PASS deterministic 512x512 linear RGBA, channel range, tiling, mip chain; PNG',data.stat().st_size,'bytes')

def missing(directory):
    return {f.relative_to(directory) for f in directory.rglob('*') if f.suffix!='.meta' and not Path(str(f)+'.meta').exists()}
old=missing(base.parent)
current=missing(root.parent)
assert not current-old,current-old
guids=set()
for path in root.parent.rglob('*.meta'):
    guid=re.search('^guid: ([a-f0-9]{32})$',path.read_text(),re.M)[1]
    assert guid not in guids and path.with_suffix('').exists(),path
    guids.add(guid)
print('PASS',len(guids),'unique GUIDs; no new missing metadata. Inherited gaps:',len(old),'remaining:',len(current))

if a.urp:
    summary=json.loads((a.urp/'sizes.json').read_text())
    maximum=0
    for prog,stages in summary.items():
        for key in stages:
            path=a.urp/(prog+'.'+key+'.spv')
            info=json.loads(subprocess.check_output(['spirv-cross',path,'--reflect']))
            samplers=len(info.get('separate_samplers',[]))
            maximum=max(maximum,samplers)
            assert samplers<=12,path
            if key.endswith('.vs'):assert not samplers,path
            if key=='soft.ps' and prog=='Corridor':
                assert '_NLPatina78' in [t['name'] for t in info['separate_images']]
    print('PASS DXC reflection: peak',maximum,'samplers; no vertex samples in tested variants')
