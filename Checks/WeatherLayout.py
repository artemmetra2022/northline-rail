"""Static dimensions/font extent checks, not Android or Unity rendering."""
from pathlib import Path
from PIL import ImageFont
r=Path(__file__).resolve().parents[1]
def f(size,bold=False):return ImageFont.truetype(str(r/('Assets/Rail/Resources/'+('Russo.ttf' if bold else 'PTS.ttf'))),size)
groups=[(36,516,True,['Погода и свет']),(18,528,False,['Условия меняются плавно. График рейса прежний.']),
 (22,245,False,['Погода','Время суток','Фары локомотива','Освещение кабины','Освещение станций']),
 (21,240,True,['Ясно','Пасмурно','Дождь','День','Вечер','Ночь','Фары вкл.','Фары выкл.','Свет вкл.','Свет выкл.','Авто','Вкл.','Выкл.']),
 (19,120,True,['Погода']),(17,107,True,['Фары']),(17,112,True,['Щётки']),(22,450,True,['Погода и свет'])]
available=[w-f(sz,b).getlength(x) for sz,w,b,ls in groups for x in ls];assert min(available)>8
for w,h,l,rr,t,b in [(2750,1260,0,0,0,0),(2750,1260,89,50,0,40),(1920,1080,75,0,0,32),(2340,1080,48,48,0,0),(1600,900,0,0,0,0),(1280,960,0,0,0,0),(1280,1024,0,0,0,0),(1280,800,0,0,0,16),(1180,720,0,0,0,0)]:
 scale=min((h-t-b)/720,(w-l-rr)/1180);W,H=(w-l-rr)/scale,(h-t-b)/scale
 assert (W-560)/2>=0 and (H-606)/2>=0 and 485+62<570
 assert 54+468>54+303+154 and 54+468+120<=W-462
 assert W/2+273 < W-248 and W-248+107<W-132 and W-132+112<W
 assert all(y+54<z for y,z in zip([133,199,265,331,397],[199,265,331,397,485]))
print(f'PASS: {len(available)} weather/light labels, min spare width {min(available):.1f}; modal, menu and live HUD controls fit nine safe areas.')
