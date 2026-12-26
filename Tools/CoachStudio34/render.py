"""Technical Blender Cycles image of REAL shipped meshes and maps, posed like RollingStock.cs.
No Engine screenshot, no photomontage, no external photos. Use: blender -b -t 6 -P render.py -- SOURCE OUT state"""
import bpy,sys,math,os
from pathlib import Path
from mathutils import Vector
import numpy as np
root,out,tag=sys.argv[sys.argv.index('--')+1:];root=Path(root).resolve();out=Path(out).resolve();out.mkdir(parents=True,exist_ok=True)
sys.path.insert(0,str(root/'Tools'));from stock_lod import read
asset=root/'Assets/Rail/Stock/Resources/RollingStock'
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
def mat(n,c,rough=.65,metal=0):
 m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal;return m,p
m,p=mat('Passenger',(.6,.6,.6));nt=m.node_tree;l=nt.links
def tex(name,non=False):
 t=nt.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(asset/name));t.interpolation='Linear'
 if non:t.image.colorspace_settings.name='Non-Color'
 return t
l.new(tex('body_color.png').outputs['Color'],p.inputs['Base Color']);nrm=nt.nodes.new('ShaderNodeNormalMap');l.new(tex('nrm0.png',True).outputs['Color'],nrm.inputs['Color']);l.new(nrm.outputs['Normal'],p.inputs['Normal'])
s=nt.nodes.new('ShaderNodeMath');s.operation='SUBTRACT';s.inputs[0].default_value=1;l.new(tex('rough0.png',True).outputs['Alpha'],s.inputs[1]);l.new(s.outputs[0],p.inputs['Roughness'])
mats={'Passenger':m}
g,p=mat('Glass',(.032,.070,.090),.065,.16);p.inputs['Alpha'].default_value=.62;mats['Glass']=g
for n,c in [('RubyLight',(.62,.018,.009)),('Lamp',(.80,.68,.38)),('DoorLensL',(.13,.027,.014)),('DoorLensR',(.13,.027,.014))]:
 m,p=mat(n,c,.3);p.inputs['Emission Color'].default_value=(*c,1);p.inputs['Emission Strength'].default_value=.2;mats[n]=m
def xyz(p):return np.stack([p[:,0],-p[:,2],p[:,1]],1)
doors=[]
parts=read(asset/'Coach.railmesh')
for name,v,gs in parts:
 off=np.array([0,0,0.],float)
 if name in ('Front','Rear'):off[2]=9.5 if name=='Front' else -9.5
 if name.startswith('Axle'):
  k=int(name[4:]);off=[0,.46,(9.5 if k<2 else -9.5)+(1.25 if k%2==0 else -1.25)]
 indices=np.vstack([ts[:,[0,2,1]] for _,ts in gs]).astype(np.int32)
 coords=xyz(v[:,:3]+off).astype('f')
 me=bpy.data.meshes.new(name);me.vertices.add(len(coords));me.vertices.foreach_set('co',coords.ravel())
 me.loops.add(indices.size);me.loops.foreach_set('vertex_index',indices.ravel());me.polygons.add(len(indices));me.polygons.foreach_set('loop_start',np.arange(0,indices.size,3,dtype=np.int32));me.update(calc_edges=True)
 obj=bpy.data.objects.new(name,me);sc.collection.objects.link(obj)
 if name in ('DoorRF','DoorRR'):doors.append(obj)
 for k,ts in gs:me.materials.append(mats[k])
 me.polygons.foreach_set('material_index',np.concatenate([np.full(len(ts),i,np.int32) for i,(k,ts) in enumerate(gs)]));me.polygons.foreach_set('use_smooth',np.ones(len(indices),np.bool_))
 me.normals_split_custom_set_from_vertices(xyz(v[:,3:6]).tolist());layer=me.uv_layers.new(name='Atlas');layer.data.foreach_set('uv',np.ascontiguousarray(v[indices.ravel(),6:8]).ravel());me.update()
def box(n,c,size,m):
 bpy.ops.mesh.primitive_cube_add(size=1,location=c);o=bpy.context.object;o.name=n;o.dimensions=size;o.data.materials.append(m);return o
rail,_=mat('Rail web',(.10,.09,.08),.7,.3);head,_=mat('Running surface',(.33,.31,.27),.35,.4);wood,_=mat('Sleeper',(.12,.10,.079),.92);ballast,p=mat('Ballast',(.15,.16,.15),.95)
nt=ballast.node_tree;noise=nt.nodes.new('ShaderNodeTexNoise');texc=nt.nodes.new('ShaderNodeTexCoord');nt.links.new(texc.outputs['Object'],noise.inputs['Vector']);noise.inputs['Scale'].default_value=25;noise.inputs['Detail'].default_value=2.3;r=nt.nodes.new('ShaderNodeValToRGB');r.color_ramp.elements[0].color=(.055,.052,.045,1);r.color_ramp.elements[1].color=(.26,.245,.21,1)
nt.links.new(noise.outputs['Fac'],r.inputs[0]);nt.links.new(r.outputs['Color'],p.inputs['Base Color']);b=nt.nodes.new('ShaderNodeBump');b.inputs['Strength'].default_value=.28;b.inputs['Distance'].default_value=.023;nt.links.new(noise.outputs['Fac'],b.inputs['Height']);nt.links.new(b.outputs['Normal'],p.inputs['Normal'])
box('Ground',(0,0,-.335),(400,400,.10),ballast)
for x in (-.795,.795):
 box('Rail web',(x,0,-.103),(.026,42,.125),rail);box('Rail base',(x,0,-.168),(.135,42,.025),rail);box('Rail head',(x,0,-.026),(.070,42,.052),head)
for j in range(-34,35):box('Sleeper',(0,j*.60,-.221),(2.72,.235,.092),wood)
world=bpy.data.worlds.new('Overcast daylight');sc.world=world;world.use_nodes=True;w=world.node_tree.nodes.get('Background');w.inputs[0].default_value=(.68,.78,.91,1);w.inputs[1].default_value=.65
def area(n,pos,power,size,col):
 data=bpy.data.lights.new(n,'AREA');data.energy=power;data.shape='DISK';data.size=size;data.color=col;o=bpy.data.objects.new(n,data);sc.collection.objects.link(o);o.location=pos;o.rotation_euler=(Vector((0,0,1.4))-o.location).to_track_quat('-Z','Y').to_euler()
sun=bpy.data.lights.new('Sun','SUN');sun.energy=3;sun.angle=.12;sun.color=(1,.94,.84);so=bpy.data.objects.new('Sun',sun);sc.collection.objects.link(so);so.rotation_euler=Vector((-.9,.53,-1.26)).to_track_quat('-Z','Y').to_euler()
area('Sky softbox',(5,2,10),650,9,(.86,.94,1))
camera=bpy.data.cameras.new('Camera');cam=bpy.data.objects.new('Camera',camera);sc.collection.objects.link(cam);sc.camera=cam
sc.render.engine='CYCLES';sc.cycles.device='CPU';sc.cycles.samples=16;sc.cycles.use_denoising=False;sc.cycles.max_bounces=4;sc.cycles.transparent_max_bounces=5
sc.render.resolution_percentage=100;sc.render.resolution_x=1280;sc.render.resolution_y=640;sc.render.image_settings.file_format='JPEG';sc.render.image_settings.quality=93;sc.view_settings.view_transform='AgX'
for view,pos,aim,lens,ap in [('profile',(34,-14.5,7.3),(0,-1.30,1.78),40,0),('vestibule',(7,-14.5,2.4),(0,-10.65,2.13),38,0),('runninggear',(4.62,-11.6,1.42),(.10,-9.5,.87),47,0),('boarding',(4.55,-13.1,2.47),(.75,-11.7,1.98),34,1)]:
 if os.getenv("ONLY") and view not in os.getenv("ONLY").split(","):continue
 for o in doors:o.location=(ap*.24,(-1 if o.name=='DoorRR' else 1)*ap*1.075,0)
 cam.location=pos;cam.rotation_euler=(Vector(aim)-cam.location).to_track_quat('-Z','Y').to_euler();camera.lens=lens;sc.render.filepath=str(out/(tag+'-'+view+'.jpg'));bpy.ops.render.render(write_still=True)
