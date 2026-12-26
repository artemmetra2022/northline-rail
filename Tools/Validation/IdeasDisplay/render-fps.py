"""Draw a technical sheet from the 3 actual DriverUI host trees. No Android or Unity scene rendering."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import json,sys,functools
p=Path(sys.argv[1]).resolve();root=Path(sys.argv[2]);out=Path(sys.argv[3]);out.parent.mkdir(parents=True,exist_ok=True)
@functools.lru_cache(None)
def font(n,heavy=False):return ImageFont.truetype(str(p/'Assets/Rail/Resources'/('Russo.ttf' if heavy else 'PTS.ttf')),int(n))
def frame(name):
 dat=json.loads((root/(name+'.json')).read_text());w,h=map(int,(dat['width'],dat['height']))
 img=Image.new('RGB',(w,h),(23,41,52));d=ImageDraw.Draw(img,'RGBA')
 for a in dat['records']:
  x,y,sw,sh=[a[k] for k in ('x','y','w','h')];col=tuple(round(255*max(0,min(1,a[k]))) for k in ('r','g','b','a'))
  if a['type']=='box':
   rect=(round(x),round(y),round(x+sw),round(y+sh))
   if rect[2]<=rect[0] or rect[3]<=rect[1]:continue
   if a['shape']=='Circle':d.ellipse(rect,fill=col)
   elif a['shape']=='Round':d.rounded_rectangle(rect,5,fill=col)
   else:d.rectangle(rect,fill=col)
  else:
   text=a['text'];f=font(a['size'],a['heavy']);lines=text.splitlines()
   if not lines:continue
   step=a['size']*1.11
   for k,line in enumerate(lines):
    length=f.getlength(line);lx=x+4 if a['align'] not in ('MiddleCenter','MiddleRight') else x+(sw-length)/2 if a['align']=='MiddleCenter' else x+sw-length
    bounds=f.getbbox(line);ly=y+(sh-len(lines)*step)/2+k*step+(step-(bounds[3]-bounds[1]))/2-bounds[1]
    d.text((lx,ly),line,font=f,fill=col)
 return img,dat
a,da=frame('display34-settings');b,db=frame('display34-android-fixture');c,dc=frame('display34-hud-measured')
assert any(i.get('text')=='30 FPS' for i in dc['records']);assert any('60 Гц · Android Display' in i.get('text','') for i in db['records'])
sheet=Image.new('RGB',(1370,1080),(13,30,40));d=ImageDraw.Draw(sheet);F=(227,240,240);S=(92,231,205);M=(170,200,208)
d.text((40,25),'СЕВЕРНАЯ ЛИНИЯ  /  0.3.3',font=font(26,True),fill=S)
d.text((40,69),'Кадры игры и режим дисплея',font=font(38,True),fill=F)
d.text((40,126),'Технический вид C# DriverUI. Значения Android ниже заданы тестом; не замер iQOO и не скриншот Unity.',font=font(20),fill=M)
d.text((42,184),'01  /  Графика и кадры',font=font(24,True),fill=F);d.text((705,184),'02  /  Запрошено и получено',font=font(24,True),fill=F)
for im,x in ((a,38),(b,701)):
 crop=im.crop((300,10,880,710));crop.thumbnail((626,675));sheet.paste(crop,(x+(627-crop.width)//2,222))
d.rounded_rectangle((38,922,1331,1045),10,fill=(28,49,61))
tile=c.crop((19,19,283,114));tile=tile.resize((290,104),Image.Resampling.LANCZOS);sheet.paste(tile,(52,930))
d.text((375,941),'03  /  При цели 120: подано 30 обновлений в секунду',font=font(23,True),fill=F)
d.text((375,982),'На панели виден измеренный 30 FPS. Отключение счётчика сохраняется.',font=font(19),fill=M)
sheet.save(out,quality=93,subsampling=0)

