"""Check exported *actual* UGUI-rect typography and draw the optional engineering touch-zone plate.
Usage: python Checks/CabLayout30.py /tmp/desk-layout [--reference 10-new-centre-reference.jpg --out ...]
First export: python Tools/Validation/run_offline.py --dotnet /opt/dotnet/dotnet --desk30-layout /tmp/desk-layout
Checks only projected UI design, not actual Unity/Android rasterization or physical touch accuracy."""
import argparse,csv,math,itertools
from PIL import Image,ImageFont,ImageDraw
from pathlib import Path
arg=argparse.ArgumentParser();arg.add_argument('layout',type=Path);arg.add_argument('--reference',type=Path);arg.add_argument('--out',type=Path);args=arg.parse_args()
p=Path(__file__).resolve().parents[1]
def font(size,b=False):return ImageFont.truetype(str(p/'Assets/Rail/Resources'/('Russo.ttf' if b else 'PTS.ttf')),size)
font0=font(1000)
ink=list(csv.DictReader((args.layout/'ink.tsv').open(),delimiter='\t'))
def lin(v):return v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4
def lum(rgb):return sum(lin(x)*w for x,w in zip(rgb,[.2126,.7152,.0722]))
contrast=lambda a,b:(max(a,b)+.05)/(min(a,b)+.05)
bg=lum([11/255,28/255,40/255]);tot=0;least=1e9;night=1e9;warn=99;intersections=[]
for state in range(8):
 rows=[r for r in ink if int(r['state'])==state];rects=[]
 for r in rows:
  x,y,w,em=[float(r[k]) for k in ('x','y','w','em')];a=r['align'];text=r['ink']
  if not (-.625<x<.191 and -.084<y<.113):continue # only the two actual digital panes
  pane=(-.619,-.241) if x<-.216 else (-.189,.189)
  # Ink extents in metres, not just the possibly larger UGUI box. Explicit
  # edges are reconstructed from the real centre pivot and real TextAnchor.
  length=font0.getlength(text)/1000*em
  xx=x-w/2 if a=='L' else x+w/2-length if a=='R' else x-length/2
  bb=font0.getbbox(text,anchor='lm')
  x0=xx+bb[0]*em/1000;x1=xx+bb[2]*em/1000;y0=y-bb[3]*em/1000;y1=y-bb[1]*em/1000
  spare=min(x0-pane[0],pane[1]-x1);least=min(least,spare)
  if spare<-.001 or y0<-.087 or y1>.115:raise AssertionError(('ink escaped its glass',r['role'],text,spare,y0,y1))
  rects.append((text,x0,y0,x1,y1,r['role']));tot+=1
  if state>=5:
   c=contrast(lum([float(r[k]) for k in 'rgb']),bg);night=min(night,c)
   if r['role'] in ('speed','limit','traction','braking','doors30','aspect30','target30','remaining','reverser'):warn=min(warn,c)
 for a,b in itertools.combinations(rects,2):
  dx=min(a[3],b[3])-max(a[1],b[1]);dy=min(a[4],b[4])-max(a[2],b[2])
  if dx>.001 and dy>.001:intersections.append((state,a[0],b[0],round(dx*1000,1),round(dy*1000,1)))
if intersections:raise AssertionError(('overlapping ink [mm]',intersections[:8]))
if night<4.5 or warn<4.5:raise AssertionError(('night palette nominal ratio',night,warn))
new=[('Центр',93,17),('Метки',110,17),('Приборы',136,18),('Весь пульт',136,18),('Рычаг ↑↓ · сброс ЭКСТР. 0,6 с',258,15),('Зоны: 11/11  ·  мин. 44 ед.',258,17)]
for s,w,n in new:assert font(n,s!='Рычаг ↑↓ · сброс ЭКСТР. 0,6 с').getlength(s)<w-3,(s,w,n)
safe=[(2750,1260,0,0,0,0),(2750,1260,89,50,0,40),(1920,1080,75,0,0,32),(2340,1080,48,48,0,0),(1600,900,0,0,0,0),(1280,960,0,0,0,0),(1280,1024,0,0,0,0),(1280,800,0,0,0,16),(1180,720,0,0,0,0)]
for w,h,l,r,t,b in safe:
 sc=min((h-t-b)/720,(w-l-r)/1180);W,H=(w-l-r)/sc,(h-t-b)/sc
 rects=[(20,20,262,93),(W/2-237,20,474,151),(W/2-273,184,546,47),(W-350,20,93,68),(W-248,20,142,68),(W-90,20,70,68),(W-248,98,107,48),(W-132,98,112,48),(W-248,153,228,45),(W-350,98,93,48),(164,123,110,49),(20,123,136,49),(20,H-159,276,59)]
 for x,y,ww,hh in rects:assert min(x,y,W-x-ww,H-y-hh)>=-1e-4
 for (ax,ay,aw,ah),(bx,by,bw,bh) in itertools.combinations(rects,2):assert ax+aw<=bx or bx+bw<=ax or ay+ah<=by or by+bh<=ay
print(f'PASS: {tot} rendered-font ink bounds across eight instrument stress states, no escaped or intersecting digital text, minimum pane edge gap {least*1000:.2f} mm. Dimmed palette nominal contrast vs design inset: minimum all {night:.2f}:1, primary {warn:.2f}:1; not a device luminance measurement. New controls fit {len(safe)} safe areas.')
if args.reference and args.out:
 im=Image.open(args.reference).convert('RGB');assert im.size==(1600,900);out=Image.new('RGB',(1656,1220),(13,26,34));d=ImageDraw.Draw(out)
 d.text((28,20),'РАБОЧИЙ ПУЛЬТ  /  ПРОЕКЦИЯ КАСАНИЙ',font=font(39,True),fill=(234,244,240))
 d.text((30,77),'0.3.0 · центр пульта · 1600 × 900 · инженерная проверка внешнего OpenGL, НЕ Unity / Android',font=font(24),fill=(164,193,194))
 ox,oy=28,136;out.paste(im,(ox,oy));rows=list(csv.DictReader((args.layout/'zones.tsv').open(),delimiter='\t'));assert len(rows) in (10,11)
 names={'Power':'Тяга','Brake':'Тормоз','DoorOpen':'Открыть двери','DoorClose':'Закрыть двери','Horn':'Гудок','Wipers':'Щётки','Headlamps':'Фары','CabLamp':'Свет кабины','Direction':'Реверс','Emergency':'Экстренный / сброс','Pantograph':'Токоприёмник'}
 for rr in rows:
  i=int(rr['slot']);x,y,hx,hy,vx,vy=[float(rr[k]) for k in ('cx','cy','hx','hy','vx','vy')]
  colour=(255,199,100) if rr['kind'] in ('Brake','Emergency') else (93,239,206)
  pts=[(ox+x+sx*hx+sy*vx,oy+900-y-sx*hy-sy*vy) for sx,sy in [(-1,-1),(-1,1),(1,1),(1,-1)]]
  for j,P in enumerate(pts):
   for j2 in [(j+3)%4,(j+1)%4]:
    ddx=pts[j2][0]-P[0];ddy=pts[j2][1]-P[1];mag=math.hypot(ddx,ddy);d.line([P,(P[0]+ddx*12/mag,P[1]+ddy*12/mag)],fill=colour,width=3)
  htx=pts[1][0];hty=pts[1][1]-18;d.ellipse((htx-13,hty-13,htx+13,hty+13),fill=(14,31,40),outline=colour,width=2)
  d.text((htx,hty),str(i+1),font=font(17,True),fill=colour,anchor='mm')
  xx=28+(i%5)*322;yy=1064+(i//5)*46;d.text((xx,yy),str(i+1).zfill(2)+'  '+names[rr['kind']],font=font(23,True),fill=colour)
 d.text((28,1170),'Скобки рассчитаны той же матрицей, что и выбор в игре. Минимальный размер 44 ед. интерфейса; хронология удержания проверена отдельно.',font=font(20),fill=(166,192,194));out.save(args.out,quality=91,subsampling=0)

