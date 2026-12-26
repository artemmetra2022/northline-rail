"""Offline studio proof with original .railmesh, texture atlases and measured production camera transforms, not Player screenshot."""
import bpy,numpy as np,sys,json,math,csv
from mathutils import Vector
from pathlib import Path
proj,out=map(lambda x:Path(x).resolve(),sys.argv[sys.argv.index('--')+1:]);sys.path.insert(0,str(proj/'Tools'))
from stock_lod import read
res=proj/'Assets/Rail/Stock/Resources';bpy.ops.wm.read_factory_settings(use_empty=True)
mats={}
def material(k):
 if k in mats:return mats[k]
 m=bpy.data.materials.new(k);mats[k]=m;m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF')
 tex={'Enamel':'RollingStock/Enamel','Steel':'RollingStock/Enamel','DoubleSkin':'Double35/Exterior','DoubleInterior':'Double35/Interior'}.get(k)
 if tex:
  n=nt.nodes.new('ShaderNodeTexImage');n.image=bpy.data.images.load(str(res/(tex+'.png')),check_existing=True);nt.links.new(n.outputs['Color'],bs.inputs['Base Color'])
 else:bs.inputs['Base Color'].default_value=({'Lamp':(.98,.9,.66,1),'RubyLight':(.75,.025,.02,1)}.get(k,(.14,.24,.31,1)))
 bs.inputs['Metallic'].default_value=.5 if k=='Steel' else .03;bs.inputs['Roughness'].default_value=.5
 if k in ['Glass','DoubleGlass']:
  bs.inputs['Alpha'].default_value=.32;bs.inputs['Metallic'].default_value=.12
 return m
def convert(pos):return pos[0],pos[2],pos[1]
def model(key,isLoco):
 root=bpy.data.objects.new(key,None);bpy.context.scene.collection.objects.link(root);children=[]
 for name,v,gs in read(res/(key+'.railmesh')):
  m=bpy.data.meshes.new(name);fac=[t[:,[0,2,1]] for _,t in gs];tri=np.concatenate(fac)
  xyz=v[:,[0,2,1]];nor=v[:,[3,5,4]];pts=xyz[tri];nc=np.cross(pts[:,1]-pts[:,0],pts[:,2]-pts[:,0]);wrong=np.einsum("ij,ij->i",nc,nor[tri].mean(axis=1))<0;tri[wrong]=tri[wrong][:,[0,2,1]];m.from_pydata(xyz.tolist(),[],tri.tolist());m.update()
  for k,_ in gs:m.materials.append(material(k))
  m.polygons.foreach_set('material_index',np.repeat(np.arange(len(gs)),[len(t) for _,t in gs]).astype('int32'))
  m.polygons.foreach_set('use_smooth',np.ones(len(tri),bool));m.normals_split_custom_set_from_vertices(v[:,[3,5,4]].tolist());uv=m.uv_layers.new();uv.data.foreach_set('uv',v[tri.reshape(-1),6:8].ravel().copy())
  o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);o.parent=root;children.append(o)
  bog=6.765 if isLoco else 9.79617;offset=1.45 if isLoco else 1.24609;rad=.625 if isLoco else .45;coords=[bog,0,-bog] if isLoco else [bog,-bog]
  if name=='Front':o.location=(0,bog,0)
  if name=='Rear':o.location=(0,-bog,0)
  if name.startswith('Axle'):
   i=int(name[4:]);o.location=(0,coords[i//2]+(offset if i%2==0 else -offset),rad)
 return root,children
loco,parts=model('RollingStock/EP20',True);coach,parts=model('Double35/DoubleDeck',False)
for i in range(6):
 z=-11-.25-27.45*(i+.5)
 if i==0:coach.location=(0,z,0);continue
 root=bpy.data.objects.new('coach'+str(i),None);bpy.context.scene.collection.objects.link(root);root.location=(0,z,0)
 for orig in parts:
  obj=orig.copy();obj.data=orig.data;bpy.context.collection.objects.link(obj);obj.parent=root
scene=bpy.context.scene;world=bpy.data.worlds.new('Studio');scene.world=world;world.use_nodes=True
bg=world.node_tree.nodes['Background'];bg.inputs[0].default_value=(.24,.32,.38,1);bg.inputs[1].default_value=.7
def lite(name,loc,at,pow,size):
 data=bpy.data.lights.new(name,'AREA');data.energy=pow;data.shape='DISK';data.size=size;l=bpy.data.objects.new(name,data);scene.collection.objects.link(l);l.location=loc;l.rotation_euler=(Vector(at)-l.location).to_track_quat('-Z','Y').to_euler()
lite('Softbox',(-12,10,19),(0,-12,1),7000,19);lite('Rim',(8,-25,19),(0,-20,2),9500,24)
sun=bpy.data.lights.new('Long fill','SUN');sun.energy=1.4;sun.angle=.3;ss=bpy.data.objects.new('Fill',sun);scene.collection.objects.link(ss);ss.rotation_euler=(.65,-.3,-.4)
cam=bpy.data.cameras.new('Northline 039');cam.sensor_fit='VERTICAL';cam.sensor_height=24;ob=bpy.data.objects.new('Game camera',cam);scene.collection.objects.link(ob);scene.camera=ob
scene.render.engine='CYCLES';scene.cycles.samples=32;scene.cycles.use_denoising=False;scene.render.resolution_x=960;scene.render.resolution_y=480;scene.render.resolution_percentage=100;scene.view_settings.view_transform='AgX'
views={'Локомотив':'loco','Сбоку':'side','У путей':'track','Платформа':'platform'};rendered=set()
for line in (out/'sim/cam39.tsv').read_text().splitlines():
 n,*vals=line.split('\t')
 if n not in views or n in rendered:continue
 rendered.add(n);a=list(map(float,vals));ob.location=convert(a[:3]);ob.rotation_euler=Vector(convert(a[3:6])).to_track_quat('-Z','Y').to_euler();cam.lens=12/math.tan(math.radians(a[-1])/2);cam.clip_start=.12;scene.render.filepath=str(out/(views[n]+'.png'));bpy.ops.render.render(write_still=True)
