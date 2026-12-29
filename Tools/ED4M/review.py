# blender -b -t 6 -P Tools/ED4M/review.py -- /absolute/output/folder
# Reference lighting and static sample values; no Unity pixels.
import bpy,sys,math,os
from pathlib import Path
from mathutils import Vector
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).parent))
import model as m
out=Path(sys.argv[-1]);out.mkdir(exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene;scene.render.engine='CYCLES'
scene.cycles.samples=32;scene.cycles.use_denoising=False;scene.cycles.max_bounces=5
scene.render.resolution_x=1280;scene.render.resolution_y=800;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Sky');scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.54,.703,.94,1)
scene.world.node_tree.nodes['Background'].inputs[1].default_value=1.12
scene.view_settings.view_transform='AgX'
def light(kind,p,energy,color=(1,.97,.88),size=1):
 l=bpy.data.lights.new(kind,kind);l.energy=energy;l.color=color
 t=bpy.data.objects.new(kind,l);scene.collection.objects.link(t);t.location=p
 if kind=='AREA':l.shape='DISK';l.size=size
 if kind=='SUN':t.rotation_euler=(.62,.55,.1);l.angle=.14
light('SUN',(0,0,22),3.8)
light('AREA',(0,9.05,3.72),38,size=1.63)
for i in range(-6,8,3):light('AREA',(0,i,3.74),28,size=1.87)
materials={}
def mat(c):
 if c in materials:return materials[c]
 t=bpy.data.materials.new(hex(c));t.use_nodes=True
 p=t.node_tree.nodes['Principled BSDF']
 rgb=tuple((((c>>i)&255)/255)**2.2 for i in [16,8,0])+(1,)
 p.inputs['Base Color'].default_value=rgb;p.inputs['Roughness'].default_value=.39
 if c==m.glass:
  mix=t.node_tree.nodes.new('ShaderNodeMixShader');mix.inputs[0].default_value=.21
  tr=t.node_tree.nodes.new('ShaderNodeBsdfTransparent')
  t.node_tree.links.new(tr.outputs[0],mix.inputs[1]);t.node_tree.links.new(p.outputs[0],mix.inputs[2])
  t.node_tree.links.new(mix.outputs[0],t.node_tree.nodes['Material Output'].inputs[0])
 if c in (m.steel,m.silver,m.iron):p.inputs['Metallic'].default_value=.48
 if c in (0xfffac9,m.yellow,0x84ff97):
  p.inputs['Emission Color'].default_value=rgb;p.inputs['Emission Strength'].default_value=1.35
 materials[c]=t;return t
cache={}
def put(name,x=0,y=0,z=0,rot=0,bank=0,zrot=0,flip=False):
 if name not in cache:
  data=bpy.data.meshes.new(name)
  verts=[];faces=[];colors=[]
  for c,vs in m.parts[name]:
   for k in range(1,len(vs)-1):
    i=len(verts);verts.extend((a,d,b) for a,b,d in (vs[0],vs[k],vs[k+1]));faces.append((i+2,i+1,i));colors.append(c)
  data.from_pydata(verts,[],faces);data.update()
  slots=list(dict.fromkeys(colors))
  for c in slots:data.materials.append(mat(c))
  for f,c in zip(data.polygons,colors):f.material_index=slots.index(c)
  cache[name]=data
 obj=bpy.data.objects.new(name,cache[name]);scene.collection.objects.link(obj)
 obj.location=x,z,y;obj.rotation_euler=(rot,bank,zrot+math.pi*int(flip))
 return obj
font=bpy.data.fonts.load(str(Path(__file__).resolve().parents[2]/'Assets/Rail/Resources/Russo.ttf'))
def text(txt,x,y,z,h,col=m.black,angle=90):
 f=bpy.data.curves.new('Legend','FONT');f.font=font;f.body=txt;f.size=h;f.align_x='CENTER';f.align_y='CENTER';f.materials.append(mat(col))
 o=bpy.data.objects.new('Legend',f);o.location=(x,z,y);o.rotation_euler=(math.radians(angle),0,0);scene.collection.objects.link(o)
for i,c in enumerate('HRTRRH'):
 z=0 if not i else -22.079375-(i-1)*22.05875-(.020625 if i==5 else 0)
 h=c=='H';flip=i==5;sign=-1 if flip else 1;k='M' if c=='R' else 'P'
 put('Hshell' if h else 'Tshell',z=z,flip=flip)
 put('Htrim' if h else 'trim',z=z,flip=flip)
 put('vestibule',z=z+sign*(4.92 if h else 8.23));put('vestibule',z=z-sign*8.23)
 for e in [-1,1]:
  p=z+7.5*e;put(k+'frame',z=p)
  for j in [-1,1]:
   put(k+'wheel',0,.525 if c=='R' else .4785,p+j*(1.3 if c=='R' else 1.2))
   for side in [-1,1]:put('leaf',side*1.692,0,z+sign*((5.85 if h else 9.25) if e==1 else -9.25)+j*.343)
 if c=='R':
  put('plant',z=z);put('shoe',0,6.089,z+6.3)
  for side in [-1,1]:
   for e in [-1,1]:
    for j in [-1,1]:
     angle=math.asin((6.089-4.571)/2/1.18)*j
     put('arm',.437*side,4.571 if j>0 else 6.089,z+6.3,angle if e>0 else math.pi-angle)
 if h:put('desk',z=z,flip=flip)
put('beams');put('traction',.27,2.399,9.621);put('brake',1.301,2.474,9.595,zrot=.54);put('rev',.123,2.364,9.57,zrot=-.89)
for i in [-1,1]:put('wipe',.727*i,2.658,10.759,bank=.64)
for x,y,unit,angle in [(.285,2.544,'А',.31),(1.138,2.55,'ТЦ',-1.97),(1.342,2.55,'ГР',.96)]:
 put('needle',x,y,9.842,bank=angle);text(unit,x,y-.044,9.85,.03)
 for a in range(5):
  ang=math.radians(-120+60*a)
  rad=.079 if x<1 else .054
  text(str(a*(100 if x<1 else 2)),x+rad*math.sin(ang),y+rad*math.cos(ang),9.85,.018)
text('047',.677,2.57,9.872,.117,0x84ff97)
text('60 / 50',.881,2.59,9.872,.037,m.yellow)
text('З',.874,2.537,9.872,.034,0x84ff97)
text('3 кВ    2     ЗАКР    856 м',.744,2.457,9.869,.031,m.cream)
text('КЛУБ-У',.753,2.712,9.908,.028,m.cream)
text('РЕВ     М 1 2 3 4',.238,2.364,9.386,.023,angle=18)
text('ДВЕРИ    ЗАКР     ТОК     СВЕТ     КАБ    ЩЁТ     РБ     ТИФ     ЭКСТ     II',.807,2.368,9.718,.018,angle=18)
text('КРАН',1.306,2.366,9.396,.03,angle=18)
m.group('ground');m.box(0x77766a,0,-.452,-45,800,.4,800)
m.box(0x504e4b,0,-.356,-45,4.27,.23,185)
for i in range(-245,120):m.box(0x999992,0,-.224,.625*i,2.71,.108,.25)
for x in [-.797,.797]:
 m.box(m.steel,x,-.026,-45,.074,.052,185);m.box(0x704f3f,x,-.112,-45,.052,.12,185)
for i in range(-3,3):
 z=i*50
 for y,r in [(6.1,.011),(7.35,.015)]:m.rod(m.iron,(0,y,z),(0,y,z+50),r)
 m.rod(m.steel,(-3.41,-.25,z),(-3.41,8,z),.132)
 m.rod(m.steel,(-3.41,7.42,z),(.37,7.42,z),.056)
 m.rod(m.steel,(-3.41,6.1,z),(-.3,7.42,z),.041)
 for j in range(5):m.rod(m.iron,(0,6.1,z+j*10),(0,7.35,z+j*10),.009)
put('ground')
cam=bpy.data.cameras.new('Review');ob=bpy.data.objects.new('Review',cam);scene.collection.objects.link(ob);scene.camera=ob;cam.clip_start=.02
def render(name,p,at,lens):
 ob.location=p;ob.rotation_euler=(Vector(at)-Vector(p)).to_track_quat('-Z','Y').to_euler();cam.lens=lens
 scene.render.filepath=str(out/('ED4M-'+name+'.png'));bpy.ops.render.render(write_still=True)
render('exterior',(7.21,18.54,3.08),(.14,6.28,2.41),32)
render('cab',(.737,8.833,2.997),(.703,9.932,2.458),19)
render('saloon',(0,-6.85,2.87),(0,2.3,2.35),23)
