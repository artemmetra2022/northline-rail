from pathlib import Path
import sys,json
from PIL import Image,ImageDraw,ImageFont
p,o,target=map(Path,sys.argv[1:]); ff=p/'Assets/Rail/Resources'; font=lambda heavy,sz:ImageFont.truetype(str(ff/('Russo.ttf' if heavy else 'PTS.ttf')),sz)
data=json.loads((o/'layout/camera039-menu.json').read_text())
ui=Image.new('RGB',(1180,720),'#20343e');d=ImageDraw.Draw(ui)
for r in data['records']:
 x,y,w,h=[r[k] for k in ('x','y','w','h')];rgb=tuple(int(255*r[k]) for k in ('r','g','b'))
 if r['type']=='box':d.rounded_rectangle((x,y,x+w,y+h),radius=10 if r['shape']=='Rounded' else 0,fill=rgb)
 else:
  align=r['align'];d.text((x+(w*.5 if align=='MiddleCenter' else w if align=='MiddleRight' else 0),y+h*.5),r['text'],font=font(r['heavy'],r['size']),anchor='mm' if align=='MiddleCenter' else 'rm' if align=='MiddleRight' else 'lm',fill=rgb,stroke_width=0)
ui=ui.crop((290,99,890,621));ui.save(o/'settings-panel.png')
W=1432;card=(682,335);im=Image.new('RGB',(W,975),'#101e25');d=ImageDraw.Draw(im);d.text((28,20),'NORTHLINE     /     039',font=font(True,21),fill='#7cdbc7')
d.text((28,49),'Камеры и дальность обзора',font=font(True,39),fill='#e8f1ef')
sub=font(False,19);d.text((30,106),'ЭП20 + шесть двухэтажных вагонов, рейс №709',font=sub,fill='#afc4c6')
for (x,y),asset,caption in [((28,152),'loco','01   /   Обзор локомотива'),((722,152),'side','02   /   Сбоку состава'),((28,550),'track','03   /   У путей'),((722,550),None,'04   /   Настройки камеры')]:
 if asset:
  pic=Image.open(o/(asset+'.png')).convert('RGB');pic.thumbnail(card,Image.Resampling.LANCZOS)
  im.paste(pic,(x+(card[0]-pic.width)//2,y+(card[1]-pic.height)//2))
 else:
  d.rounded_rectangle((x,y,x+card[0],y+card[1]),radius=5,fill='#20343e');pic=ui.copy();pic.thumbnail(card,Image.Resampling.LANCZOS);im.paste(pic,(x+(card[0]-pic.width)//2,y+(card[1]-pic.height)//2))
 d.text((x,y+card[1]+10),caption,font=font(True,20),fill='#dceae8')
d.text((28,930),'Технический рендер: игровые модели, координаты камер и интерфейс из кода. Не кадры Unity Player или Android.',font=sub,fill='#a4bbbf');im.save(target,quality=92,optimize=True)
