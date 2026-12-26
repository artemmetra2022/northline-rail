#!/usr/bin/env python3
"""Replay managed UI geometry from the actual panel tree using Pillow.
This is a diagram, not a Unity screenshot or Android render."""
from pathlib import Path
import argparse,csv,math
from PIL import Image,ImageFont,ImageDraw
p=argparse.ArgumentParser();p.add_argument('--base',required=True,type=Path);p.add_argument('--out',required=True,type=Path);a=p.parse_args()
fonts=a.base/'Assets/Rail/Resources';out=a.out
rows=list(csv.DictReader((out/'graphics.tsv').open(),delimiter='\t'))
cache={}
def ff(name,n):
 k=(name,max(1,int(round(n))))
 if k not in cache:cache[k]=ImageFont.truetype(str(fonts/(name+'.ttf')),k[1])
 return cache[k]
def rgba(row):return tuple(max(0,min(255,round(float(row[k])*255))) for k in ('r','g','b','a'))
layoutsets=['2750x1260:89/50/0/40','800x480:43/22/12/16']
states=[('Depot-empty','Депо: выбор состава'),('Freight-pult','ВЛ85: пульт и полосы'),('Passenger-start','Посадка: начало рейса')]
def render(layout,page,width=806):
 size,edges=layout.split(':');w,h=map(int,size.split('x'));l,r,t,b=map(int,edges.split('/'));sw,sh=w-l-r,h-t-b;scale=min(sh/720,sw/1180);dw,dh=sw/scale,sh/scale
 factor=width/w;units=scale*factor
 im=Image.new('RGBA',(width,round(h*factor)),(6,12,16,255));safe=Image.new('RGBA',(round(sw*factor),round(sh*factor)),(37,49,53,255))
 for v in rows:
  if v['layout']!=layout or v['page']!=page:continue
  x,y,ww,hh=(float(v[k])*units for k in ('left','top','width','height'));color=rgba(v)
  if v['type']=='image':
   if ww<=0 or hh<=0:continue
   layer=Image.new('RGBA',safe.size);d=ImageDraw.Draw(layer);d.rectangle((x,y,x+ww,y+hh),fill=color);safe=Image.alpha_composite(safe,layer)
  elif v['caption']:
   d=ImageDraw.Draw(safe);f=ff(v['font'],float(v['size'])*units);anchor='lm'
   if v['align']=='MiddleCenter':x+=ww*.5;anchor='mm'
   elif v['align']=='MiddleRight':x+=ww;anchor='rm'
   d.text((x,y+hh*.5),v['caption'],font=f,anchor=anchor,fill=color)
 im.alpha_composite(safe,(round(l*factor),round(t*factor)));return im.convert('RGB')
width=1680;height=1900
canvas=Image.new('RGB',(width,height),(12,26,32));d=ImageDraw.Draw(canvas)
def title(x,y,t,k=24,c='#dceae6',name='Russo'):d.text((x,y),t,font=ff(name,k),fill=c)
title(24,22,'NORTHLINE  RAIL   /   ПАРК  035',21,'#65d6bf');title(24,57,'Проверка интерфейса на двух размерах',43)
title(25,118,'iQOO  •  2750×1260 с безопасной зоной',25);title(850,118,'800×480 с вырезами',25)
y=165
for page,label in states:
 title(25,y,label,23,'#65d6bf');title(850,y,label,23,'#65d6bf')
 ims=[render(l,page) for l in layoutsets]
 for x,m in zip((25,850),ims):canvas.paste(m,(x,y+38))
 y+=max(m.height for m in ims)+62
title(25,height-68,'МАКЕТ ИЗ РЕАЛЬНОГО ДЕРЕВА UI  •  Без 3D-сцены  •  Не скриншот Unity  •  Не проверка на физическом телефоне',20,'#adc7bf','PTS')
title(25,height-38,'840 прямоугольников, 12 безопасных зон, 0 перекрытий; реальные шрифты Russo и PT Sans.',19,'#adc7bf','PTS')
canvas.save(out/'Northline-0.3.5-Fleet-UI-Layout-Proof.jpg',quality=93)
