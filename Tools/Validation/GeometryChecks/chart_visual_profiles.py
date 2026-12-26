"""Render a comparison chart from the actual GeometryChecks PROFILE lines.
Run after run_offline.py: python chart_visual_profiles.py checks.log output.jpg
Requires Pillow and DejaVu Sans. No GPU timings or Unity screenshots are inferred.
"""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import argparse

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument("log",type=Path)
parser.add_argument("output",type=Path)
args=parser.parse_args()
data={}
for line in args.log.read_text().splitlines():
    if line.startswith("PROFILE,"):
        _,quality,pressure,*nums=line.split(",")
        data[quality,int(pressure)]=[int(x) for x in nums]
assert set(data)=={(q,p) for q in ("Ultra","Standard") for p in range(3)},"Require all six measured profile lines"
assert all(len(a)==5 and min(a)>0 for a in data.values())
W,H=1580,1070
im=Image.new("RGB",(W,H),"#091722")
d=ImageDraw.Draw(im)
fontdir=Path("/usr/share/fonts/truetype/dejavu")
def f(n,bold=False): return ImageFont.truetype(str(fontdir/("DejaVuSans-Bold.ttf" if bold else "DejaVuSans.ttf")),n)
colors=["#acd4df","#e8be70","#54c3ba"]
text="#f0f3f5"
muted="#b2c4cd"
def number(n):return f"{n:,}".replace(","," ")
def label(x,y,string,n=24,bold=False,fill=text,anchor=None):d.text((x,y),string,font=f(n,bold),fill=fill,anchor=anchor)
d.rounded_rectangle((36,36,W-36,H-36),24,fill="#0b202e",outline="#345161",width=2)
label(76,68,"NORTHLINE RAIL   /   0.2.8",25,True,"#54c3ba")
label(76,110,"Графические бюджеты",53,True)
label(78,180,"Треугольники исходных мешей • 11 одинаковых положений камеры • без Unity/GPU FPS",25,False,muted)
for i,(c,t) in enumerate(zip(colors,["Фиксированный профиль","Адаптив 1","Адаптив 2"])):
    x=78+[0,430,700][i]
    d.rounded_rectangle((x,235,x+27,260),5,fill=c)
    label(x+39,231,t,23,False,text)
metrics=["Состав игрока","Пассажиры","Встречный №706","Частицы дождя","Дальность теней"]
for col,q in enumerate(("Ultra","Standard")):
    x=78+col*755
    d.rounded_rectangle((x,287,x+675,913),14,fill="#112a39",outline="#3a5460")
    label(x+26,305,"УЛЬТРА" if q=="Ultra" else "СТАНДАРТ",32,True)
    base=data[q,0]
    for j,title in enumerate(metrics):
        y=357+j*109
        label(x+26,y,title,21,True,text)
        for pressure,c in enumerate(colors):
            val=data[q,pressure][j];w=round(368*val/base[j])
            by=y+36+pressure*19
            d.rounded_rectangle((x+28,by,x+28+368,by+12),4,fill="#1b4658")
            d.rounded_rectangle((x+28,by,x+28+w,by+12),4,fill=c)
            unit=(" м" if j==4 else "")
            label(x+420,by-5,number(val)+unit,16,False,c)
            pct=(val/base[j]-1)*100
            if pressure==2:label(x+645,by-5,f"{pct:+.1f}%",16,True,c,anchor="ra")
label(78,945,"Треугольники: сумма активных исходных Mesh по 11 пробам, а не фактические вызовы GPU.",22,False,muted)
label(78,978,"Дождь: число полосок в меше; тени: радиус. HDR, MSAA, видимость посадки и физика 50 Гц сохранены.",20,False,muted)
args.output.parent.mkdir(exist_ok=True,parents=True)
im.save(args.output,quality=95,subsampling=0)
print("WROTE",args.output,im.size)

