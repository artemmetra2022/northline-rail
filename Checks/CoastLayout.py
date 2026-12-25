"""Optional font-width and safe-area checks for the 0.2.4 selector. Requires Pillow.
Runs outside the Unity Editor; does not emulate Android input or GPU typography.
"""
import pathlib,re
from PIL import ImageFont
r=pathlib.Path(__file__).resolve().parents[1]
src=(r/'Assets/Rail/UI/DriverUI.cs').read_text(encoding='utf-8')
buttons=[]
for dx,w,caption in re.findall(r'Choice\(root,left(?:\+(\d+))?,top\+420,(\d+),"([^"]+)"',src):
    buttons.append((int(dx or 0),int(w),caption))
assert len(buttons)==4,buttons
f= lambda n,b: ImageFont.truetype(str(r/('Assets/Rail/Resources/'+('Russo.ttf' if b else 'PTS.ttf'))),n)
strings=[(18,w,True,c) for _,w,c in buttons]
strings.extend([(18,285,False,'Приб.  04:05   /   отпр.  04:22'),(21,227,True,'Северный Мыс'),
                (19,166,True,'Северный Мыс'),(17,434,False,'№705  ·  Лесная Поляна  ·  отправление +02:09'),
                (17,434,False,'№705  ·  остановка 3/3  ·  прибытие +07:57'),
                (20,560,False,'№705  ·  Озёрная +04:22  ·  Мыс +07:57'),
                (33,560,True,'Прибытие на Северный Мыс'),(33,560,True,'Пропуск Озёрной'),
                (26,382,True,'Береговой №705'),(20,600,False,'5,4 км  ·  Две стоянки, сигнал и конечная у маяка.'),
                (21,546,True,'Идёт высадка на Северном Мысе'),(21,546,True,'Посадка и высадка: Лесная Поляна')])
margins=[w-f(n,b).getlength(s) for n,w,b,s in strings];assert min(margins)>=8,min(margins)
cases=[(2750,1260,0,0,0,0),(2750,1260,89,50,0,40),(1920,1080,75,0,0,32),(2340,1080,48,48,0,0),
       (1600,900,0,0,0,0),(1280,960,0,0,0,0),(1280,1024,0,0,0,0),(1280,800,0,0,0,16),(1180,720,0,0,0,0)]
def overlap(a,b):
    return max(a[0],b[0])<min(a[0]+a[2],b[0]+b[2]) and max(a[1],b[1])<min(a[1]+a[3],b[1]+b[3])
for width,height,l,right,t,b in cases:
    scale=min((height-t-b)/720,(width-l-right)/1180)
    W,H=(width-l-right)/scale,(height-t-b)/scale;top=(H-720)/2
    rectangles=[(54+x,top+420,w,52) for x,w,_ in buttons]
    rectangles += [(W-462,top+407,424,214),(54,top+477,600,43),(54,top+540,457,76),
                   (54,top+638,135,56),(198,top+638,150,56),(357,top+638,154,56)]
    for i,rec in enumerate(rectangles):
        x,y,w,h=rec;assert x>=0 and y>=0 and x+w<=W+.01 and y+h<=H+.01 and not any(overlap(rec,q) for q in rectangles[:i])
    assert top+275+3*32+35<top+420
# Physical 3D timetable: fit the longer destination into the same sign width as №703.
ff=f(64,False);assert .0375*ff.getlength('№ 705  ·  СЕВЕРНЫЙ МЫС')<=.052*ff.getlength('№ 703  ·  ОЗЁРНАЯ')
print(f'PASS: {len(strings)} new captions, {min(margins):.1f} units minimum spare width; four route controls, card and confirmation-safe launch bounds on {len(cases)} safe areas.')
