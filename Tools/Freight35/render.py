"""Technical Blender rendering using *exact shipped* railmesh and texture maps.
Unity right/up/forward is reflected once when entering Blender's right-handed x/y/z.
Usage: blender -b -t 4 --python-exit-code 17 -P render.py -- BASE OUT"""
import bpy,sys,math
from pathlib import Path
from mathutils import Vector
import numpy as np,json
base=Path(sys.argv[sys.argv.index('--')+1]);out=Path(sys.argv[sys.argv.index('--')+2]);out.mkdir(parents=True,exist_ok=True)
sys.path.insert(0,str(base/'Tools'));from stock_lod import read
root=Path(__file__).resolve().parents[2];stock=root/'Assets/Rail/Stock/Resources/RollingStock';report=json.load(open(root/'Tools/Freight35/geometry-report.json'))
for kind in ['Tank','Gondola']:
 bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene
 def material(name,c,rough=.65,metal=0):
  m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal;return m,p
 mat,p=material(kind,(.5,.5,.5));nt=mat.node_tree;l=nt.links
 def tex(n,linear=False):
  o=nt.nodes.new('ShaderNodeTexImage');o.image=bpy.data.images.load(str(stock/(kind+'35'+n+'.png')));o.interpolation='Linear'
  if linear:o.image.colorspace_settings.name='Non-Color'
  return o
 l.new(tex('Color').outputs['Color'],p.inputs['Base Color']);rm=tex('Metal',True);se=nt.nodes.new('ShaderNodeSeparateColor');l.new(rm.outputs['Color'],se.inputs[0]);l.new(se.outputs['Red'],p.inputs['Metallic'])
 s=nt.nodes.new('ShaderNodeMath');s.operation='SUBTRACT';s.inputs[0].default_value=1;l.new(rm.outputs['Alpha'],s.inputs[1]);l.new(s.outputs[0],p.inputs['Roughness'])
 if kind=='Gondola':
  er=nt.nodes.new('ShaderNodeNormalMap');l.new(tex('Normal',True).outputs['Color'],er.inputs['Color']);l.new(er.outputs['Normal'],p.inputs['Normal'])
 d=report[kind];coal=None
 def xy(a):return np.stack([a[:,0],a[:,2],a[:,1]],1)
 for name,v,gs in read(stock/(kind+'35.railmesh')):
  off=np.array([0,0,0],float)
  if name in ('Front','Rear'):off[2]=d['halfbase']*(1 if name=='Front' else -1)
  elif name.startswith('Axle'):
   k=int(name[-1]);off=[0,d['radii'],d['axle_centres'][k]]
  ts=gs[0][1];co=xy(v[:,:3]+off).astype('f')
  me=bpy.data.meshes.new(name);me.vertices.add(len(co));me.vertices.foreach_set('co',co.ravel());me.loops.add(ts.size);me.loops.foreach_set('vertex_index',ts.reshape(-1));me.polygons.add(len(ts));me.polygons.foreach_set('loop_start',np.arange(0,ts.size,3,dtype=np.int32));me.update(calc_edges=True);ob=bpy.data.objects.new(name,me);sc.collection.objects.link(ob);me.materials.append(mat);me.polygons.foreach_set('use_smooth',np.ones(len(ts),np.bool_));me.normals_split_custom_set_from_vertices(xy(v[:,3:6]).tolist());layer=me.uv_layers.new(name='Atlas');layer.data.foreach_set('uv',np.ascontiguousarray(v[ts.ravel(),6:8]).ravel());me.update()
  if name=='Coal':coal=ob
 def box(name,co,size,m):
  bpy.ops.mesh.primitive_cube_add(size=1,location=co);ob=bpy.context.object;ob.name=name;ob.dimensions=size;ob.data.materials.append(m)
 ballast,_=material('Ballast',(.15,.16,.15),.95);rail,_=material('Rail',(.10,.09,.08),.75,.2);head,_=material('Head',(.3,.28,.25),.42,.3);wood,_=material('Sleeper',(.12,.10,.079),.92)
 box('Ground',(0,0,-.335),(400,400,.09),ballast)
 for x in (-.797,.797):
  box('Rail web',(x,0,-.100),(.026,22,.125),rail);box('Rail base',(x,0,-.168),(.135,22,.025),rail);box('Rail head',(x,0,-.026),(.074,22,.052),head)
 for i in range(-17,18):box('Sleeper',(0,i*.625,-.221),(2.72,.24,.108),wood)
 sc.world=bpy.data.worlds.new('Studio');sc.world.use_nodes=True;sc.world.node_tree.nodes.get('Background').inputs[0].default_value=(.69,.75,.79,1);sc.world.node_tree.nodes.get('Background').inputs[1].default_value=.82
 sun=bpy.data.lights.new('Sun','SUN');sun.energy=3;sun.angle=.14;sun.color=(1,.94,.87);ob=bpy.data.objects.new('Sun',sun);sc.collection.objects.link(ob);ob.rotation_euler=Vector((.45,.65,-1)).to_track_quat('-Z','Y').to_euler()
 cd=bpy.data.cameras.new('Preview');cam=bpy.data.objects.new('Preview',cd);sc.collection.objects.link(cam);sc.camera=cam;cd.type='ORTHO';cd.clip_end=160
 sc.render.engine='CYCLES';sc.cycles.samples=12;sc.cycles.use_denoising=False;sc.cycles.max_bounces=4;sc.render.resolution_x=1000;sc.render.resolution_y=480;sc.render.resolution_percentage=100;sc.render.image_settings.file_format='JPEG';sc.render.image_settings.quality=93
 for key,pos,target,scale,loaded in [('profile',(18,-11,7),(0,0,1.9),16,True),('upper',(14,-7,15),(0,0,1.8),16,True),('runninggear',(5,5.7,1.75),(0,4.24,.75),4.4,True),('empty',(14,-7,15),(0,0,1.8),16,False)]:
  if kind=='Tank' and key=='empty':continue
  if coal:coal.hide_render=not loaded
  cam.location=pos;cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler();cd.ortho_scale=scale;sc.render.filepath=str(out/(kind+'-'+key+'.jpg'));bpy.ops.render.render(write_still=True)
