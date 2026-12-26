"""Original modelled fittings in Unity right/up/forward metres. Negative cross matches source."""
import numpy as np,math
import atlas as A
def uv(rect,s,t):
 x,y,X,Y=rect;return np.stack(((x+(X-x)*s)/2048,1-(y+(Y-y)*t)/2048),-1)
def wax(y):
 return np.interp(y,np.arange(.95,3.86,.1),[1.3398,1.3398,1.3463,1.3613,1.3718,1.3823,1.3901,1.3973,1.4039,1.4078,1.4090,1.4102,1.4083,1.4054,1.4013,1.3973,1.3932,1.3892,1.3839,1.3778,1.3728,1.366,1.3595,1.3525,1.345,1.3371,1.3279,1.2934,1.2216,1.0814])
def unit(a):return a/max(np.linalg.norm(a),1e-12)
class Detail:
 def __init__(self):self.v=[];self.t=[]
 def face(self,p,n,k,st=None):
  p=np.asarray(p);n=unit(np.asarray(n));u=uv(A.sw[k] if k in A.sw else getattr(A,k),*(np.array(st if st else [(.09,.09),(.91,.09),(.91,.91),(.09,.91)][:len(p)]).T));dot=np.dot(np.cross(p[1]-p[0],p[2]-p[0]),n);assert abs(dot)>1e-12
  b=len(self.v);self.v.extend(np.column_stack([p,np.tile(n,(len(p),1)),u]))
  for j in range(1,len(p)-1):self.t.append([b,b+j+1,b+j] if dot>0 else [b,b+j,b+j+1])
 def side(self,s,z,y,w,h,dx,k,st=None):
  zs=[z+s*w/2,z-s*w/2,z-s*w/2,z+s*w/2];ys=[y+h/2,y+h/2,y-h/2,y-h/2];self.face([[s*(wax(b)+dx),b,a] for a,b in zip(zs,ys)],[s,0,0],k,st)
 def box(self,c,size,k):
  c=np.array(c,float);b=np.array(size)*.5
  for i in range(3):
   for s in [-1,1]:
    p=[];n=np.zeros(3);n[i]=s
    for j,l in [(-1,-1),(1,-1),(1,1),(-1,1)]:
     a=c.copy();a[i]+=b[i]*s;a[(i+1)%3]+=b[(i+1)%3]*j;a[(i+2)%3]+=b[(i+2)%3]*l;p.append(a)
    self.face(p,n,k)
 def rod(self,a,b,r,k,ns=6,cap=True):
  a,b=np.array(a,float),np.array(b,float);ax=unit(b-a);e=unit(np.cross(ax,[1,0,0] if abs(ax[0])<.9 else [0,1,0]));f=np.cross(ax,e);circ=[np.cos(i*np.pi*2/ns)*e+np.sin(i*np.pi*2/ns)*f for i in range(ns)]
  for i,g in enumerate(circ):
   h=circ[(i+1)%ns];self.face([a+r*g,a+r*h,b+r*h,b+r*g],g+h,k)
   if cap:
    for c,n in [(a,-ax),(b,ax)]:self.face([c,c+r*g,c+r*h],n,k)
 def frame(self,s,z,y,w,h,door,lod):
  def ring(W,H,R,dx):
   out=[]
   for cz,cy,a0 in [(W/2-R,H/2-R,0),(-W/2+R,H/2-R,90),(-W/2+R,-H/2+R,180),(W/2-R,-H/2+R,270)]:
    for a in np.deg2rad(np.linspace(a0,a0+90,(4,2,2)[lod])):
     yy=y+cy+R*np.sin(a);out.append([s*(wax(yy)+dx),yy,z+cz+R*np.cos(a)])
   return np.array(out)
  prof=[(w+.048,h+.042,.032,.006),(w+.030,h+.027,.045,.022),(w-.052,h-.065,.094,.023),(w-.072,h-.085,.101,.010)]
  if lod==1:prof=[prof[0],prof[2],prof[3]]
  if lod==2:prof=[prof[0],prof[-1]]
  rings=[ring(*q) for q in prof]
  for i,(a,b) in enumerate(zip(rings,rings[1:])):
   for j in range(len(a)):
    m=(j+1)%len(a);p=[a[j],a[m],b[m],b[j]];n=unit(np.cross(p[1]-p[0],p[2]-p[0]));self.face(p,n if n[0]*s>0 else -n,'rim' if i==2 or (lod==1 and i==1) else 'rubber')
  if not door:self.side(s,z,y+h*.235,w-.07,.031,.008,'glassline')
def details(part,lod):
 d=Detail()
 if part=='Body':
  for s in [-1,1]:
   for i,z in enumerate(np.arange(-9.75,9.76,1.95)):
    d.frame(s,z,2.485,1.462,.933,False,lod)
    if lod<2:
     h=[.13,.30,.08,.23,.09,.41,.19,.075,.27,.11,.21][(i+(2 if s<0 else 0))%11];a=2.92;depth=s*1.282
     d.face([[depth,a,z-.687],[depth,a,z+.687],[depth,a-h,z+.687],[depth,a-h,z-.687]],[s,0,0],'cloth');d.box([depth,a-h,z],[.017,.021,1.37],'cap')
   for e in [-1,1]:
    z=11.94*e;d.side(s,z,3.33,1.28,.283,.012,'rim');d.side(s,z,3.33,1.215,.229,.019,'vent')
    if lod<2:
     for yc in np.linspace(3.24,3.42,6 if lod==0 else 3):d.side(s,z,yc,1.197,.016,.025,'cap')
    if lod==0:
     for y,x in [(1.025,1.340),(.827,1.342),(.684,1.365)]:
      for q in range(2):d.box([s*(x-q*.045),y,z],[.021,.011,.855],'iron')
   st=[(0,0),(1,0),(1,1),(0,1)]
   d.side(s,-8.82*s,1.68,1.28,.285,.010,'PL',st)
   if lod<2:d.side(s,8.80*s,1.68,.64,.14,.012,'ID',st)
   for z in (-4.65,.85,4.35):
    d.box([s*1.056,.728,z],[.20,.43,1.92],'soot');d.box([s*1.166,.723,z],[.028,.330,1.79],'iron')
    if lod<2:
     for pos in (-.62,.62):d.box([s*1.191,.81,z+pos],[.021,.085,.067],'cap')
     for zq in (np.linspace(-.52,.52,8) if lod==0 else []):d.box([s*1.184,.685,z+zq],[.014,.078,.032],'seal')
 if part.startswith('Door'):
  e=1 if part.endswith('F') else -1;s=1 if part[4]=='R' else -1;z=e*11.95;d.frame(s,z,2.485,.64,.93,True,lod)
  if lod<2:
   hz=z+e*.36;x=s*(wax(1.77)+.030);d.box([s*(wax(1.77)+.013),1.77,hz],[.018,.203,.075],'rubber');d.rod([x,1.704,hz],[x,1.838,hz],.0125,'rim',6)
   if lod==0:
    for y in (1.704,1.838):d.rod([x-s*.021,y,hz],[x,y,hz],.012,'rim')
 if part in ('Front','Rear'):
  for s in [-1,1]:
   for e in [-1,1]:
    z=e*1.25;d.rod([s*1.072,.48,z],[s*1.157,.48,z],.141,'iron',12 if lod==0 else 8);d.rod([s*1.157,.48,z],[s*1.17,.48,z],.104,'soot',10 if lod==0 else 6)
    if lod<2:
     for k in range(4 if lod==0 else 0):
      a=(k+.5)*np.pi/2;y=.48+.095*np.sin(a);zz=z+.095*np.cos(a);d.rod([s*1.162,y,zz],[s*1.181,y,zz],.018,'cap',6,False)
     a=np.array([s*1.15,.42,e*.61]);b=np.array([s*1.17,.87,e*.23]);d.rod(a,b,.025,'rim',6,False);d.rod(a,a+(b-a)*.64,.045,'soot',8)
 return d
