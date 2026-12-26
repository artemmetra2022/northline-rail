import bpy,numpy as np,sys,json,struct,gzip,math
from pathlib import Path
from mathutils import Vector
from mathutils import Quaternion
p,o=map(Path,sys.argv[sys.argv.index('--')+1:]);P=p/'Assets/Rail/Stock/Resources/Vl85Cab38';data=json.loads((o/'Geometry38.json').read_text())
bpy.ops.wm.read_factory_settings(use_empty=True)
mats=[]
for d in data['sourceMaterials']:
 m=bpy.data.materials.new(d['name']);m.use_nodes=True;t=m.node_tree;bs=t.nodes.get('Principled BSDF');lin=[c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4 for c in d['rgb']]
 bs.inputs['Base Color'].default_value=lin+[1];bs.inputs['Metallic'].default_value=d['metal'];bs.inputs['Roughness'].default_value=1-d['smooth']
 if d['maps'][0]:
  node=t.nodes.new('ShaderNodeTexImage');node.image=bpy.data.images.load(str(P/(d['maps'][0]+'.png')),check_existing=True);node.image.colorspace_settings.name='Non-Color';normal=t.nodes.new('ShaderNodeNormalMap');normal.inputs['Strength'].default_value=.8;t.links.new(node.outputs['Color'],normal.inputs['Color']);t.links.new(normal.outputs['Normal'],bs.inputs['Normal'])
  gloss=t.nodes.new('ShaderNodeTexImage');gloss.image=bpy.data.images.load(str(P/(d['maps'][1]+'.png')),check_existing=True);gloss.image.colorspace_settings.name='Non-Color';inv=t.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1.;t.links.new(gloss.outputs['Alpha'],inv.inputs[1]);t.links.new(inv.outputs[0],bs.inputs['Roughness'])
 mats.append(m)
def s(f):
 n=0;k=0
 while True:
  x=f.read(1)[0];n|=(x&127)<<k;k+=7
  if x<128:return f.read(n).decode()
def read4(f):return int.from_bytes(f.read(4),'little')
with gzip.open(P/'Desk.railmesh','rb') as f:
 for i in range(read4(f)):
  k=s(f);nv=read4(f);v=np.frombuffer(f.read(nv*32),'<f4').reshape(nv,8).copy();xyz=v[:,[0,2,1]];normals=v[:,[3,5,4]];faces=[];slots=[];mids=[]
  for t in range(read4(f)):
   mat=int(s(f).split('_')[1]);ids=np.frombuffer(f.read(4*read4(f)),'<i4').reshape(-1,3)[:,[0,2,1]];faces.append(ids);mids.extend([t]*len(ids));slots.append(mat)
  tri=np.concatenate(faces);mesh=bpy.data.meshes.new(k);mesh.from_pydata(xyz.tolist(),[],tri.tolist());mesh.update();obj=bpy.data.objects.new(k,mesh);bpy.context.collection.objects.link(obj)
  for mi in slots:mesh.materials.append(mats[mi])
  mesh.polygons.foreach_set('material_index',np.array(mids,'i4'));mesh.polygons.foreach_set('use_smooth',np.ones(len(tri),bool));mesh.normals_split_custom_set_from_vertices(normals.tolist())
  uv=mesh.uv_layers.new();uv.data.foreach_set('uv',v[tri.reshape(-1),6:8].ravel().copy());loc=data['pivots'][k];obj.location=(loc[0],loc[2],loc[1])
  if k.startswith('Gauge'):
   j=int(k[5:]);val=[25/30,0,0,0,0,.54,.5,0,0][j];a=64.17-128.34*val if j<4 else 130.06-260.12*val;obj.rotation_euler[1]=-math.radians(a)
scene=bpy.context.scene
world=bpy.data.worlds.new('Studio sky');scene.world=world;world.use_nodes=True;b=world.node_tree.nodes.get('Background');b.inputs[0].default_value=(.32,.42,.49,1);b.inputs[1].default_value=.68
def light(name,loc,at,power,size,col):
 a=bpy.data.lights.new(name,'AREA');a.energy=power;a.shape='DISK';a.size=size;a.color=col;obj=bpy.data.objects.new(name,a);scene.collection.objects.link(obj);obj.location=loc;obj.rotation_euler=(Vector(at)-obj.location).to_track_quat('-Z','Y').to_euler()
light('Daylight',(.35,2.1,2.1),(0,0,.7),95,2.8,(.94,.97,1));light('Soft fill',(-2.2,-.4,1.8),(.65,.5,.75),55,2,(1,.89,.73));light('Bounce',(.3,-.48,1.98),(.82,.46,.85),14,1.35,(.91,.96,1))
cam=bpy.data.cameras.new('v3 seated camera');cam.sensor_fit='VERTICAL';cam.sensor_height=24;cam.clip_start=.037;ob=bpy.data.objects.new('seat',cam);scene.collection.objects.link(ob);scene.camera=ob
scene.render.engine='CYCLES';scene.cycles.samples=18;scene.cycles.use_denoising=False;scene.render.resolution_x=1650;scene.render.resolution_y=756;scene.render.resolution_percentage=100;scene.view_settings.view_transform='AgX'
for name,loc,pitch,yaw,FOV in [('ride',(.8,-.15,1.47),7,0,61),('desk',(.90,-.26,1.38),27,0,68),('detail',(.91,-.007,1.27),26,5,51)]:
 ob.location=loc;a=math.radians(pitch);b=math.radians(yaw);ob.rotation_euler=Vector((math.sin(b)*math.cos(a),math.cos(b)*math.cos(a),-math.sin(a))).to_track_quat('-Z','Y').to_euler();cam.lens=12/math.tan(math.radians(FOV)/2);scene.render.filepath=str(o/('vl85-'+name+'.png'));bpy.ops.render.render(write_still=True)

