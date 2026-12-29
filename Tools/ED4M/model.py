"""Original ED4M 62-301 mesh kit. metres, X right Y up Z forward, rail = 0.
Run python3 Tools/ED4M/model.py (stdlib only). Single vertex colour atlas.
"""
from math import cos,sin,pi,sqrt
from pathlib import Path
import struct,gzip
parts={}
steel=0x808584; iron=0x353f42; rubber=0x182328; black=0x0c191e
green=0x188565; mint=0x62c692; pale=0xd0e5cd; silver=0xb1baba
cream=0xe7e4ca; orange=0xff662e; teal=0x69acaf; blue=0x235163
red=0xc72f26; yellow=0xf8d272; seat=0x416e86; glass=0x537a84
def group(name):
 global g
 g=parts.setdefault(name,[])
def add(a,b):return tuple(x+y for x,y in zip(a,b))
def sub(a,b):return tuple(x-y for x,y in zip(a,b))
def mul(a,k):return tuple(x*k for x in a)
def cross(a,b):return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def unit(v):return mul(v,1/sqrt(sum(x*x for x in v)))
def face(c,*v):g.append((c,v))
def prism(c,a,b,n=0):
 if not n:face(c,*a);face(c,*b[::-1])
 for i in range(len(a)):face(c,a[i-1],b[i-1],b[i],a[i])
def box(c,x,y,z,w,h,l):
 def ring(t):return [(x+i*w/2,y+j*h/2,t) for i,j in [(-1,-1),(-1,1),(1,1),(1,-1)]]
 prism(c,ring(z-l/2),ring(z+l/2))
def rod(c,a,b,r,n=8,r2=None):
 u=unit(sub(b,a));v=unit(cross(u,(0,1,0) if abs(u[1])<.95 else (1,0,0)));w=cross(v,u)
 circle=[add(mul(v,cos(i*2*pi/n)),mul(w,sin(i*2*pi/n))) for i in range(n)]
 prism(c,[add(a,mul(t,r)) for t in circle],[add(b,mul(t,r if r2 is None else r2)) for t in circle])
def tube(c,x,y,z,w,r,n=16):rod(c,(x-w/2,y,z),(x+w/2,y,z),r,n)
def front(c,x,y,z,r,d=.02,n=16):rod(c,(x,y,z-d/2),(x,y,z+d/2),r,n)
def section(c,y,z,w,d,x=0):
 box(c,x,y,z,w,.04,d)
def slopes(c,x,y,z,w,h,d):
 a=[(x+i*w/2,y+j*h/2,z-j*d/2) for i,j in [(-1,-1),(-1,1),(1,1),(1,-1)]]
 face(c,*a[::-1])
def label(s,x,y,z,h,c):
 # Hand-drawn five by seven stencil, faces forward.
 glyphs={'0':'0e11131519110e','2':'0e11010204081f','4':'02060a121f0202','Э':'0e11010f01110e','Д':'060a0a0a0a1f11','М':'111b1515111111','С':'0e11101010110e','Е':'1f10101e10101f','В':'1e11111e11111e','Р':'1e11111e101010','Н':'1111111f111111','Ы':'1111111d15151d','Й':'0a041113151911',' ':'00000000000000'}
 k=h/7
 for u,ch in enumerate(s):
  for j,bits in enumerate(bytes.fromhex(glyphs[ch])):
   for i in range(5):
    if bits&(16>>i):slopes(c,x-(6*(u-len(s)/2)+i+1)*k,y+(3-j)*k,z,k*1.008,k*1.008,0)
def bogie(motor):
 key='M' if motor else 'P';a=1.3 if motor else 1.2;r=.525 if motor else .4785
 group(key+'frame')
 box(iron,0,.82,0,1.94,.32,1.1)
 for side in [-1,1]:
  x=side*1.08
  box(iron,x,.79,0,.21,.29,2*a+.67)
  box(steel,x,.942,0,.23,.035,2*a+.55)
  box(rubber,x,.606,0,.25,.13,1.56)
  for end in [-1,1]:
   z=end*a
   box(iron,x,r,z,.27,.36,.53)
   tube(steel,x*1.13,r,z,.14,.142)
   tube(iron,x*1.21,r,z,.05,.108)
   for i in range(5):
    t=i*2*pi/5;tube(silver,x*1.24,r+.074*cos(t),z+.074*sin(t),.02,.012,6)
   for dz in [-.37,.37]:
    for j in range(6):rod(steel,(x,.59+j*.049,z+dz),(x,.623+j*.049,z+dz),.097,8)
   rod(steel,(x*1.18,.54,z*.29),(x*1.18,.94,z*.66),.044)
   for j in range(5):rod(steel,(x,.65+j*.085,.29*end),(x,.704+j*.085,.29*end),.188)
   box(rubber,x,.86,z+end*.41,.09,.19,.1)
   if motor:tube(iron,side*.37,.55,z*.42,.68,.295)
 group(key+'wheel')
 tube(iron,0,0,0,2.36,.089)
 for side in [-1,1]:
  tube(steel,side*.807,0,0,.135,r,32)
  tube(iron,side*.735,0,0,.023,r+.029,32)
  tube(iron,side*.877,0,0,.019,r-.05,28)
  tube(steel,side*.899,0,0,.058,.17)
  box(cream,side*.89,.295,0,.012,.16,.029)
 group(key+'far')
 box(iron,0,.73,0,2.35,.49,3.4)
 for z in [-a,a]:tube(rubber,0,r,z,2.05,r,12)
bogie(True);bogie(False)
def nose(low):
 # Central prow and chamfered corners. Window plane rakes back 150 mm.
 def ring(y,z,w):
  return [(x*(1-max(0,y-3.91)**2*.77),y,k) for x,k in [(-1.72,9.56),(-1.67,z-.4),(-w,z-.04),(-.4,z),(.4,z),(w,z-.04),(1.67,z-.4),(1.72,9.56)]]
 rows=[(1.27,10.45,1.29,iron),(1.54,10.61,1.33,pale),(1.85,10.71,1.39,green),(2.27,10.775,1.42,green),(2.57,10.72,1.44,green),(3.91,10.56,1.4,green),(4.14,10.48,1.27,mint),(4.34,10.17,1.16,silver),(4.405,9.62,1.1,silver)]
 for (y,z,w,c),(Y,Z,W,_) in zip(rows,rows[1:]):
  a=ring(y,z,w);b=ring(Y,Z,W)
  for i in range(7):
   if y==2.57 and 2<=i<=4:continue
   face(c,a[i],a[i+1],b[i+1],b[i])
 box(green,0,3.24,10.565,.196,1.39,.14)
 for side in (-1,1):
  box(green,side*1.41,3.24,10.505,.142,1.39,.16)
  for y,z in [(2.585,10.653),(3.87,10.505)]:
   box(green,side*.713,y,z,1.386,.149,.052)
  profile=[(1.731,3.819),(1.694,3.965),(1.57,4.104),(1.28,4.249),(.877,4.336),(0,4.405)]
  for i,((x,y),(X,Y)) in enumerate(zip(profile,profile[1:])):
   face(silver if i>1 else green,(x*side,y,9.563),(X*side,Y,9.563),(X*side,Y,9.937),(x*side,y,9.937))
 for side in (-1,1):
  x=side*.746
  # Rounded trapezoidal glazing and metal frames
  def pane(scale,off):
   return [(x+side*i*scale,3.24+j*scale,10.64-j*.12+off) for i,j in [(-.66,-.58),(-.58,-.668),(.606,-.668),(.692,-.58),(.652,.48),(.46,.668),(-.493,.668),(-.661,.487)]]
  for sc,s2,c,o in [(1,.932,black,.006),(.932,.91,silver,.013)]:
   a,b=pane(sc,o),pane(s2,o)
   for i in range(8):face(c,a[i-1],a[i],b[i],b[i-1])
  face(black if low else glass,*pane(.91,0))
  slopes(black,x,3.658,10.609,1.14,.265,.032)
  if not low:label('СЕВЕРНЫЙ МЫС',x,3.666,10.64,.096,yellow)
  box(iron,x*1.55,2.067,10.766,.488,.28,.095)
  for j in [-1,1]:
   X=x*1.55+j*.108
   front(rubber,X,2.067,10.817,.102)
   front(cream if j==side else red,X,2.067,10.835,.078)
  box(rubber,x,2.247,10.781,.48,.056,.024)
  box(green,side*1.455,.986,10.26,.47,.71,.28)
  for i in range(3):
   y=.485+i*.218
   box(green,side*.965,y,10.39,1.23,.204,.12)
   for k in range(2):rod(orange,(side*(.4+.51*k+.136*i),y-.097,10.46),(side*(.545+.51*k+.136*i),y+.098,10.46),.077,6)
  if not low:
   label('ЭД4М' if side>0 else '0200',side*.985,1.696,10.722,.143,black)
   rod(rubber,(side*.25,1.01,10.68),(side*.54,.45,10.67),.043)
   rod(orange,(side*.54,.45,10.67),(side*.61,.44,10.67),.043)
 for i in (-1,1):rod(mint,(i*.08,3.58,10.652),(i*.55,3.97,10.56),.048)
 front(iron,0,3.96,10.553,.176,.13)
 front(cream,0,3.96,10.635,.125)
 box(black,0,1.28,10.585,.79,.27,.13)
def car(head,low):
 group(('H' if head else 'T')+('low' if low else 'shell'))
 end=9.57 if head else 10.75;mid=(end-10.75)/2;L=end+10.75
 box(iron,0,1.216,mid,3.33,.236,L)
 box(0x787869,0,1.365,mid,3.396,.066,L)
 for dz in (-4.8,-2.75,-.6,2.1,4.2):
  box(iron,0,.84,dz,2.63,.676,1.74)
  if not low:
   for s in (-1,1):
    box(steel,s*1.327,.84,dz,.04,.57,1.48)
    for k in range(5):box(iron,s*1.356,.691+k*.072,dz,.028,.022,1.22)
 for e in (-1,1):
  if head and e==1:continue
  box(green,0,2.745,10.69*e,3.46,2.78,.12)
  box(rubber,0,2.405,10.858*e,1.405,2.18,.22)
  box(iron,0,2.405,10.977*e,1.168,2.02,.03)
  box(steel,0,1.132,10.743*e,.28,.213,.572)
  box(iron,0,1.132,10.924*e,.391,.266,.192)
  if not low:
   for s in (-1,1):
    rod(rubber,(s*.321,1.146,e*10.752),(s*.463,.765,e*11.014),.04)
    for j in range(6):box(iron,s*.691,2.423,e*(10.753+.041*j),.092,2.108,.017)
 # Smooth shoulder extrusion
 profile=[(-1.731,3.819),(-1.694,3.965),(-1.57,4.104),(-1.28,4.249),(-.877,4.336),(0,4.405)]
 profile+= [(-x,y) for x,y in profile[-2::-1]]
 for i,((x,y),(X,Y)) in enumerate(zip(profile,profile[1:])):
  face(green if i in (0,9) else silver,(x,y,-10.75),(x,y,end),(X,Y,end),(X,Y,-10.75))
 box(cream,0,3.843,mid,3.37,.046,L)
 if head:nose(low)
 for side in (-1,1):
  x=side*1.701
  def wall(c,a,b,h,H,w=.075,X=x):box(c,X,(h+H)/2,(a+b)/2,w,H-h,b-a)
  def window(a,b,cab=False):
   X=side*1.733
   wall(black if low else glass,a,b,2.228,3.399,.012,X)
   for z in [a,b]:box(rubber,X,2.814,z,.052,1.204,.058)
   for y in [2.236,3.406,3.106]:box(rubber,X,y,(a+b)/2,.051,.049,b-a)
   if not low:box(silver,X*1.006,3.136,(a+b)/2,.044,.021,b-a)
  for y,Y,c in [(3.395,3.632,green),(3.632,3.702,pale),(3.702,3.829,green)]:wall(c,-10.75,end,y,Y)
  frontDoor=5.85 if head else 9.25
  for a,b in [(-10.75,-9.94),(-8.56,frontDoor-.69),(frontDoor+.69,end)]:
   for y,Y,c in [(1.337,1.56,green),(1.56,1.829,mint),(1.829,2.11,green),(2.11,2.228,pale)]:wall(c,a,b,y,Y)
   if not low:
    for j in range(7):wall(mint if j in (2,3) else green,a,b,1.395+.102*j,1.428+.102*j,.042,side*1.74)
   if a==-8.56:
    n=8 if head else 10;pitch=(b-a)/n
    for i in range(n):
     q=a+pitch*i;wall(green,q,q+.172,2.228,3.395);window(q+.172,q+pitch-.172);wall(green,q+pitch-.172,q+pitch,2.228,3.395)
   elif head and a>0:
    wall(green,a,6.94,2.228,3.395);window(6.94,7.455);wall(green,7.455,8.052,2.228,3.395);window(8.052,9.362,True);wall(green,9.362,end,2.228,3.395)
    for z in [6.765,7.646]:box(iron,side*1.749,2.445,z,.035,2.11,.024)
    rod(silver,(side*1.778,1.937,7.84),(side*1.778,2.845,7.84),.026)
    rod(steel,(side*1.71,3.37,9.45),(side*2.004,3.3,9.33),.028)
    box(iron,side*2.004,3.115,9.33,.182,.398,.066)
   else:wall(green,a,b,2.228,3.395)
  for z in [-9.25,frontDoor]:
   for j in (-1,1):box(black,x,2.394,z+.69*j,.109,2.115,.045)
   box(silver,x,1.377,z,.223,.054,1.37)
   box(steel,side*1.664,1.1,z,.283,.079,1.3)
   if low:box(mint,x,2.395,z,.076,2,1.338);box(black,x*1.029,2.741,z,.03,.791,1.051)
 if not low:
  for j in range(-4,5):
   z=j*2.12
   box(steel,0,4.394,z,.815,.087,.919)
   for k in range(4):box(iron,0,4.45,z-.28+.19*k,.74,.034,.066)
 if head:
  box(green,0,2.591,7.945,3.384,2.394,.08)
  box(teal,0,2.591,8.001,3.384,2.394,.025)
  box(steel,0,1.33,9.877,3.272,.134,1.204)
  box(iron,0,1.060,10.713,.32,.235,.632)
  box(iron,.144,1.054,10.936,.235,.296,.217)
  box(steel,-.16,1.068,10.94,.122,.234,.22)
for head in (True,False):
 for low in (False,True):car(head,low)

# Sliding leaves share a mesh. Their outer skins slide into the side pockets.
group('leaf')
for y,h,c in [(1.85,.94,green),(3.326,.165,green)]:
 box(c,0,y,0,.059,h,.671)
for sign in [-1,1]:box(green,0,2.776,.29*sign,.059,.966,.09)
box(glass,0,2.786,0,.017,.931,.495)
for s in (-1,1):
 for j in (-1,1):box(rubber,.031*s,2.782,j*.247,.013,.942,.028)
 for y in (2.323,3.245):box(rubber,.031*s,y,0,.013,.03,.511)
 box(mint,.034*s,1.686,0,.014,.218,.672)
group('plant')
for side in (-1,1):
 box(iron,side*.442,4.523,6.3,.1,.091,2.408)
 for z in (5.47,7.13):
  for j in range(4):rod(0x754939,(side*.44,4.33+j*.04,z),(side*.44,4.36+j*.04,z),.105)
 for z in (-5,-2,1):
  box(iron,side*.587,4.389,z,.654,.172,2.396)
  for j in range(12):box(steel,side*.587,4.506,z+.18*j-1,.644,.08,.081)
group('arm')
rod(0x824431,(0,0,0),(0,0,1.18),.032)
tube(iron,0,0,1.18,.098,.058,8)
group('shoe')
box(iron,0,-.031,0,1.48,.062,.096)
for i in (-1,1):rod(steel,(i*.74,-.034,0),(i*.929,-.225,0),.026)
group('trim')
for side in [-1,1]:
 box(steel,side*1.416,3.37,0,.48,.037,15.324)
 box(steel,side*.658,3.799,0,.25,.035,15.84)
 for j in range(8):box(0xfffac9,side*.658,3.781,(j-3.5)*1.96,.207,.018,1.77)
 for j in range(10):
  z=(j-4.5)*1.536
  box(iron,side*1.55,3.535,z,.034,.325,.042)
  box(silver,side*1.415,3.389,z,.588,.034,.053)
  rod(steel,(side*.548,1.398,z),(side*.548,1.75,z),.047)
  box(iron,side*.987,1.583,z,.084,.37,.096)
  for sign in (-1,1):
   q=z+sign*.279
   box(seat,side*.998,1.793,q,1.282,.112,.504)
   box(blue,side*.998,2.106,z+sign*.07,1.282,.73,.119)
   box(seat,side*.998,2.089,z+sign*.127,1.217,.652,.098)
   box(0x7895ad,side*.998,2.404,z+sign*.132,1.215,.069,.104)
   for n in (1,2):box(blue,side*(.36+.425*n),2.089,z+sign*.181,.008,.641,.013)
  for j2 in [-1,1]:rod(silver,(side*.357,1.776,z+.35*j2),(side*.357,2.124,z),.018)
group('vestibule')
for side in [-1,1]:
 box(cream,side*1.066,2.584,0,1.246,2.369,.065)
 box(teal,side*.937,2.782,-.04,.637,.936,.029)
 rod(silver,(side*.547,1.418,.09),(side*.547,3.649,.09),.03)
box(cream,0,3.546,0,.898,.5,.062)
for s in (-1,1):
 box(iron,s*.48,2.367,0,.036,1.933,.088)
 for j in range(6):box(steel,s*.992,1.608+j*.048,.042,.723,.022,.021)
group('desk')
# Twin desks and raised turquoise instrument binnacle.
for side in (-1,1):
 x=side*.779
 box(teal,x,1.812,10.057,1.479,.856,.724)
 box(0x316871,x,2.252,9.864,1.506,.104,1.037)
 box(teal,x,2.319,9.842,1.526,.064,1.061)
 box(teal,x,2.544,10.122,1.532,.418,.261)
 box(teal,x,2.76,10.035,1.557,.075,.363)
 for e in (-1,1):box(0x335557,x+.733*e,2.542,9.994,.049,.419,.392)
 rod(iron,(x,1.409,8.77),(x,1.899,8.77),.09)
 box(blue,x,1.923,8.77,.575,.114,.505)
 box(blue,x,2.249,8.486,.572,.726,.112)
 box(black,x,2.521,8.478,.365,.184,.144)
 for e in (-1,1):box(iron,x+.32*e,2.129,8.693,.065,.075,.392)
 box(cream,x,3.796,8.81,.241,.029,1.115)
box(black,.773,2.547,9.978,1.335,.364,.044)
box(iron,.745,2.537,9.94,.523,.333,.067)
box(0x092a32,.745,2.545,9.899,.467,.258,.03)
for j in range(8):box(silver,.51+.064*j,2.384,9.897,.045,.018,.023)
for x,y,r in [(.285,2.544,.142),(1.138,2.55,.107),(1.342,2.55,.095)]:
 front(steel,x,y,9.932,r+.009,.045,32);front(rubber,x,y,9.901,r,.045,32);front(cream,x,y,9.871,r-.014,.016,32)
 for j in range(25):
  a=(-120+10*j)*pi/180
  def p(rr):return (x+rr*sin(a),y+rr*cos(a),9.858)
  rod(iron,p(r-.022),p(r-(.041 if j%4==0 else .032)),.0028,5)
 front(iron,x,y,9.835,.011,.028)
box(iron,.27,2.356,9.606,.276,.068,.438)
box(black,.27,2.398,9.606,.054,.019,.408)
for j in range(6):box(cream,.374,2.399,9.456+j*.055,.046,.014,.009)
rod(0x873f32,(1.301,2.351,9.595),(1.301,2.472,9.595),.114,16)
for i in range(10):
 x=.488+.072*i
 box(iron,x,2.365,9.805,.063,.025,.067)
 rod(red if i==8 else yellow if i==6 else cream,(x,2.374,9.805),(x,2.414,9.805),.021)
for i in range(7):
 x=-1.286+.146*i
 box(iron,x,2.544,9.973,.134,.057,.18)
 for j in range(3):box(red if j==0 else cream,x,2.49+.055*j,9.94,.093,.019,.012)
box(black,-.223,2.399,9.688,.282,.093,.291)
for j in range(6):box(steel,-.223,2.454,9.596+j*.033,.19,.008,.008)
group('needle')
box(red,0,.041,0,.007,.096,.006)
group('traction')
rod(steel,(0,0,0),(0,.123,0),.019)
tube(black,0,.123,0,.183,.037)
group('brake')
rod(steel,(0,0,0),(-.161,.018,0),.026)
tube(0xab492a,-.203,.02,0,.144,.043)
group('rev')
rod(steel,(0,0,0),(0,.042,-.101),.013)
tube(black,0,.042,-.101,.058,.021)
group('wipe')
rod(rubber,(0,0,0),(.066,.528,-.062),.014)
rod(rubber,(.069,.203,-.024),(.069,.936,-.113),.016)
group('beams')
front(0xfffac9,0,3.96,10.657,.118)
for side in [-1,1]:front(0xfffac9,side*1.264,2.067,10.86,.072)
group('tail')
for side in [-1,1]:front(0xff2819,side*1.048,2.067,10.86,.072)
group('Htrim')
# The leading saloon is four metres shorter.
for c,v in parts['trim']:
 if max(p[2] for p in v)<4.93:face(c,*v)
for s in [-1,1]:
 box(steel,s*1.416,3.37,-1.666,.48,.037,12.024)
 box(steel,s*.658,3.799,-1.666,.25,.035,12.324)
# Write triangles, grouping glazing independently. Mesh readers use flat normals.
def write():
 path=Path(__file__).resolve().parents[2]/'Assets/Rail/Resources/Ed301.bytes'
 data=bytearray(b'ED31')
 for name,polys in parts.items():
  for window in [False,True]:
   out=bytearray()
   for c,v in polys:
    if (c==glass)!=window:continue
    for i in range(1,len(v)-1):
     out.extend(struct.pack('<I9f',c,*v[0],*v[i],*v[i+1]))
   if not out:continue
   key=(name+('_glass' if window else '')).encode()
   data.extend(bytes([len(key)])+key+struct.pack('<i',len(out)//40)+out)
   print(key.decode(),len(out)//40)
 data.append(0)
 path.write_bytes(gzip.compress(bytes(data),mtime=0))
if __name__=='__main__':write()
