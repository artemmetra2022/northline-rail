# Offline diagrams from measured game UI, cab meshes and camera. Not screenshots of the APK.
from pathlib import Path
import subprocess as sp,sys,math,csv
import numpy as np
from PIL import Image,ImageDraw,ImageFont
tool=Path(__file__).resolve().parent;p=tool.parents[2];o=Path(sys.argv[1]).resolve();old=Path(sys.argv[2]).resolve()
fonts={};ff=lambda name,size:fonts.setdefault((name,max(1,round(size))),ImageFont.truetype(str(p/'Assets/Rail/Resources'/(name+'.ttf')),max(1,round(size))))
w,h=1650,756; shrink=.6;scale=min(1220/720,2611/1180)*shrink
def capture(file,page,background):
 im=background.convert('RGBA');rows=csv.DictReader(file.open(),delimiter='\t')
 for v in rows:
  if v['layout']!='2750x1260:89/50/0/40' or v['page']!=page:continue
  x,y,bw,bh=(float(v[k])*scale for k in ('left','top','width','height'));x+=89*shrink
  col=tuple(max(0,min(255,round(float(v[k])*255))) for k in ('r','g','b','a'))
  if v['type']=='image':
   if bw<=0 or bh<=0:continue
   layer=Image.new('RGBA',(w,h));d=ImageDraw.Draw(layer)
   if round(bh/scale) in (54,66) and abs(bw-bh)<.2:d.ellipse((x,y,x+bw,y+bh),fill=col)
   else:d.rounded_rectangle((x,y,x+bw,y+bh),radius=min(9,min(bw,bh)/4) if min(bw,bh)>20 else 0,fill=col)
   im=Image.alpha_composite(im,layer)
  elif v['caption']:
   d=ImageDraw.Draw(im);anchor='lm'
   if v['align']=='MiddleCenter':x+=bw*.5;anchor='mm'
   elif v['align']=='MiddleRight':x+=bw;anchor='rm'
   d.text((x,y+bh*.5),v['caption'],font=ff(v['font'],float(v['size'])*scale),anchor=anchor,fill=col)
 return im.convert('RGB')
sp.run(['g++','-O2','-std=c++17',tool/'render_mesh.cpp','-o',o/'render-mesh'],check=True)
for path in ('ordinary','desk'):
 sp.run([o/'render-mesh',o/(path+'.mesh'),o/(path+'.ppm'),o/(path+'.depth')],check=True)
 im=Image.open(o/(path+'.ppm')).convert('RGB');d=ImageDraw.Draw(im);z=np.fromfile(o/(path+'.depth'),np.float32).reshape((h,w))
 for s in (o/(path+'-3d-text.tsv')).read_text().splitlines():
  xs,ys,zs,fs,r,g,b,word=s.split('\t',7);x,y=float(xs)*shrink,float(ys)*shrink;size=float(fs)*shrink
  if 0<=x<w and 0<=y<h and size>=4 and float(zs)<z[int(y),int(x)]+.016:
   d.text((x,y),word,font=ff('PTS',size),anchor='mm',fill=tuple(max(0,min(255,int(float(i)*255))) for i in [r,g,b]))
 shot=capture(o/'graphics.tsv','Passenger-start' if path=='ordinary' else 'Desk-start',im)
 art=Image.new('RGB',(1698,880),(18,28,34));draw=ImageDraw.Draw(art);draw.text((24,16),'Northline 0.3.7 R4  /  ЭП20  №709  ·  '+('Кабина' if path=='ordinary' else 'Рабочий пульт'),font=ff('Russo',30),fill='#e8f4f3')
 art.paste(shot,(24,71));draw.text((24,840),'Проверочный рендер модели, камеры и интерфейса из кода. Окружение не показано. Не скриншот Android.',font=ff('PTS',21),fill='#b0c1c5')
 art.save(o/('EP20-R4-'+path+'.jpg'),quality=92)
blank=Image.new('RGB',(w,h),'#32454e');before=capture(old/'graphics.tsv','Passenger-start',blank);after=capture(o/'graphics.tsv','Passenger-start',blank)
board=Image.new('RGB',(1392,1470),'#101e24');d=ImageDraw.Draw(board)
d.text((24,20),'ЭП20 №709   /   Интерфейс до и после',font=ff('Russo',37),fill='#eff4f1')
for y,title,img in [(96,'До  ·  горизонтальные ползунки, общее табло',before),(755,'R4  ·  боковые рычаги и компактные приборы',after)]:
 d.text((24,y),title,font=ff('PTS',29),fill='#9de2d1');board.paste(img.resize((1344,616),Image.Resampling.LANCZOS),(24,y+40))
d.text((24,1427),'Фактические размеры и шрифты из дерева UI. Без сцены и нативного рендера Android.',font=ff('PTS',22),fill='#9fb7be');board.save(o/'EP20-R4-HUD-comparison.jpg',quality=92)
