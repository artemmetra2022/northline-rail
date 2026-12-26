"""Public-facing comparison sheet; equal lighting, framing and crop for both revisions."""
from PIL import Image,ImageFont,ImageDraw
from pathlib import Path
import json
r=Path(__file__).resolve().parents[2];d=r/'Docs/Coaches-0.3.4';bg='#0e1b21';ink='#eff3ee';sub='#adc1c1';orange='#e29a68';teal='#68c7b7'
def f(s,b=False):return ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans'+('-Bold' if b else '')+'.ttf',s)
def text(draw,x,y,v,size=20,color=ink,b=False):draw.text((x,y),v,font=f(size,b),fill=color)
im=Image.new('RGB',(1280,950),bg);dr=ImageDraw.Draw(im);text(dr,24,16,'NORTHLINE RAIL   /   ПОДВИЖНОЙ СОСТАВ',18,teal,True);text(dr,24,43,'Пассажирский вагон',40,ink,True)
for i,(k,lbl) in enumerate([('before','0.3.3  /  ДО'),('after','0.3.4  /  ПОСЛЕ')]):
 y=102+i*382; text(dr,24,y,lbl,20,orange if i==0 else teal,True)
 pic=Image.open(d/(k+'-profile.jpg')); im.paste(pic.crop((0,160,1280,500)),(0,y+34))
text(dr,24,875,'4 вагона за ЭП20   •   3 уровня детализации   •   Матовая окрашенная сталь',20,ink)
text(dr,24,909,'Технический рендер игровых моделей в Blender. Камера и свет одинаковые. Не кадр из APK.',17,sub)
im.save(d/'Northline-0.3.4-Вагоны-до-и-после.jpg',quality=94)
w=800;mh=400;im=Image.new('RGB',(1648,1509),bg);dr=ImageDraw.Draw(im);text(dr,20,18,'NORTHLINE RAIL   /   ВНЕШНЯЯ ДЕТАЛИЗАЦИЯ',18,teal,True);text(dr,20,48,'От входной двери до колёсной пары',36,ink,True);text(dr,20,103,'0.3.3  /  ДО',22,orange,True);text(dr,828,103,'0.3.4  /  ПОСЛЕ',22,teal,True)
for j,(n,label) in enumerate([('vestibule','01   ОКОННЫЕ РАМЫ И ВХОДНАЯ ДВЕРЬ'),('runninggear','02   ТЕЛЕЖКА И КОЛЁСНАЯ ПАРА'),('boarding','03   ТАМБУР С ОТКРЫТОЙ СТВОРКОЙ')]):
 y=142+445*j;text(dr,20,y,label,18,sub,True)
 for i,k in enumerate(['before','after']):
  pic=Image.open(d/(k+'-'+n+'.jpg')).resize((w,mh),Image.Resampling.LANCZOS);im.paste(pic,(20+808*i,y+30))
text(dr,20,1480,'Исходные меши и карты материалов игры, позы дверей из симулятора. Внешний Blender-рендер, не Unity Player.',17,sub)
im.save(d/'Northline-0.3.4-Детали-вагона.jpg',quality=94)
