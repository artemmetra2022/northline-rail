"""Bake EP20-Duo2.glb with numpy and fast-simplification from project root."""
import sys, json, struct, pathlib
from collections import defaultdict
import numpy as np
import fast_simplification
from stock_lod import read, write

with open(sys.argv[1],'rb') as f:
    f.seek(12)
    j=json.loads(f.read(struct.unpack('<I4x',f.read(8))[0]))
    f.read(8)
    data=f.read()

def array(index):
    a=j['accessors'][index]
    v=j['bufferViews'][a['bufferView']]
    return np.frombuffer(data, {5123:'<u2',5126:'<f4'}[a['componentType']],
                         a['count']*(3 if a['type']=='VEC3' else 1),
                         v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,3)

# First node in each group defines its pivot. Needles start upright.
groups={'Power':[883,884,885,911,912], 'Brake':[923,924,925,951,952],
        'Horn':[829],'Whistle':[833],'Dome':[837],'Head':[841],'Emergency':[1018,1017]}
for i,name in enumerate(['Open','Close','Sweep','Panto']):
    groups[name]=[1020+i*4,1021+i*4,1022+i*4]
for i,k in enumerate([437,273,438,535,823]):
    groups['Pointer'+str(i)]=[k]
roles={k:name for name,ids in groups.items() for k in ids}
# Baked display values and toggle legends replaced by live UI.
skip={78,80,84,108,274,275,276,540,555,664,678,1023,1027,1031,1035}
world={}
def visit(i,parent):
    n=j['nodes'][i]
    assert 'matrix' not in n and 'scale' not in n
    x,y,z,w=n.get('rotation',[0,0,0,1])
    cross=np.array([[0,-z,y],[z,0,-x],[-y,x,0]])
    m=np.eye(4)
    if not roles.get(i,'').startswith('Pointer'):
        m[:3,:3]+=2*(w*cross+cross@cross)
    m[:3,3]=n.get('translation',[0]*3)
    world[i]=parent@m
    for child in n.get('children',[]): visit(child,world[i])
for root in j['scenes'][0]['nodes']: visit(root,np.diag([1,1,-1,1]))
assert len(world)==1082
pivots={'Shell':np.zeros(3),**{r:world[g[0]][:3,3] for r,g in groups.items()}}
base=pathlib.Path('Assets/Rail/Stock')
for mobile in (False,True):
    parts=[]
    for role,origin in pivots.items():
        vertices=[]
        slots=defaultdict(list)
        count=0
        for i,m in world.items():
            n=j['nodes'][i]
            if i in skip or 'mesh' not in n or roles.get(i,'Shell')!=role: continue
            for p in j['meshes'][n['mesh']]['primitives']:
                xyz=array(p['attributes']['POSITION'])@m[:3,:3].T+m[:3,3]-origin
                normals=array(p['attributes']['NORMAL'])@m[:3,:3].T
                tri=array(p['indices'])[:,::-1].astype(np.int32)
                if mobile and len(tri)>50:
                    # Reduce each object separately so small controls survive.
                    a,t=fast_simplification.simplify(xyz,tri,target_reduction=.67)
                    if len(t)>=12 and np.allclose(np.ptp(a,axis=0),np.ptp(xyz,axis=0),rtol=.1,atol=.0004):
                        lookup={tuple(q):v for q,v in zip(xyz,normals)}
                        normals=np.array([lookup[tuple(q)] if tuple(q) in lookup else normals[np.argmin(np.sum((xyz-q)**2,axis=1))] for q in a])
                        xyz,tri=a,t
                vertices.append(np.column_stack((xyz,normals,np.zeros((len(xyz),2)))))
                slots[p['material']].append(tri+count)
                count+=len(xyz)
        parts.append((role,np.concatenate(vertices),[('E39_'+str(k),np.concatenate(v)) for k,v in sorted(slots.items())]))
    dest=base/'Resources/Ep20Cab39'/('InteriorMobile.railmesh' if mobile else 'Interior.railmesh')
    write(dest,parts)
    baked=read(dest)
    assert len(baked)==17
    for name,v,slots in baked:
        assert np.isfinite(v).all()
        for mat,t in slots: assert 0<=t.min()<=t.max()<len(v)
    print(dest,sum(len(s) for _,_,s in baked),sum(len(t) for _,_,s in baked for _,t in s),flush=True)

catalog=base/'Ep20Catalog39.cs'
old=catalog.read_text(encoding='utf-8')
def floats(v): return ','.join(f'{x:.8g}f' for x in v)
lines=[old.split('switch(role){')[0]+'switch(role){']
for role,v in pivots.items():
    lines.append(f'    case "{role}": return new Vector3({floats(v)});')
lines.append('    default:throw new System.ArgumentException(role);}}')
lines.append('internal static Material[] Palette(){return new Material[]{')
for mat in j['materials']:
    p=mat['pbrMetallicRoughness']
    c=np.array(p['baseColorFactor'][:3])
    rgb=np.where(c<=.0031308,12.92*c,1.055*c**(1/2.4)-.055)
    lit=str('emissiveFactor' in mat).lower()
    lines.append(f'Finish("{mat["name"]}",new Color({floats(rgb)}),{floats([p.get("metallicFactor",1),1-p.get("roughnessFactor",1)])},{lit}),')
lines.append('};}static Material Finish'+old.split('};}static Material Finish')[1])
catalog.write_text('\n'.join(lines),encoding='utf-8',newline='\n')
