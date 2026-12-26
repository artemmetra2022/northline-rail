from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import sys
r=Path(sys.argv[1]);out=Path(sys.argv[2]);font='/usr/share/fonts/truetype/dejavu/DejaVuSans'
def ft(s,b=False):return ImageFont.truetype(font+('-Bold' if b else '')+'.ttf',s)
im=Image.new('RGB',(1740,1550),'#101e24');d=ImageDraw.Draw(im)
def text(p,s,z=21,c='#dce6e5',b=False):d.text(p,s,font=ft(z,b),fill=c)
text((26,20),'NORTHLINE RAIL    /    ГРУЗОВОЙ ПАРК 0.3.5',20,'#72c6bc',True);text((26,54),'Цистерна и полувагон',42,'#e4efee',True)
panels=[('Tank-profile.jpg','01   ЦИСТЕРНА','White Dude / Skibididobdob899 · CC BY 4.0'),('Gondola-profile.jpg','02   ПОЛУВАГОН','Rogaliks · CC BY 4.0'),('Gondola-upper.jpg','03   ГРУЖЁНЫЙ','Настоящий отдельный меш угля'),('Gondola-empty.jpg','04   ПОРОЖНИЙ','Тот же кузов, груз скрыт'),('Tank-runninggear.jpg','05   ТЕЛЕЖКА ЦИСТЕРНЫ','Колёсные пары и видимые метки вращения'),('Gondola-runninggear.jpg','06   ТЕЛЕЖКА ПОЛУВАГОНА','Колёсные пары отделены от рамы')]
for j,(n,label,cap) in enumerate(panels):
 x=26+(j%2)*850;y=125+(j//2)*460
 text((x,y),label,25,'#72c6bc',True);pic=Image.open(r/n).resize((825,396),Image.Resampling.LANCZOS);im.paste(pic,(x,y+34));text((x,y+435),cap,19,'#c7ddd9')
text((26,1521),'Технический Blender-рендер точных игровых .railmesh и атласов. Не скриншоты Unity/APK; свет и стенд демонстрационные.',18,'#afc2c2')
im.save(out,quality=95)
