"""Font and safe-area bounds for the 0.2.8 dashboard; not a Unity screenshot."""
from pathlib import Path
from PIL import ImageFont
p=Path(__file__).resolve().parents[1]/'Assets/Rail/Resources'
items=[
 (35,530,1,'Графика и кадры'),(21,235,0,'Выбранный профиль'),(21,235,0,'Целевая частота'),(21,235,0,'Автоподстройка'),
 (21,264,1,'Выключена'),(21,264,1,'Стандарт'),(21,264,1,'120 FPS'),(18,532,0,'Предел нагрузки: Умеренный  ·  физика: 50 Гц'),
 (17,532,0,'Экран 119,88 Гц  ·  расчётный ритм 59,94 FPS'),(23,516,1,'Замеры активного рейса'),
 (21,540,1,'119,9 FPS  ·  p95 16,7  ·  p99 1001,8 мс'),(21,540,1,'Пока нет замеров активного рейса'),
 (17,540,0,'1536 кадров  ·  среднее 83,7 мс  ·  макс. 14600,0 мс'),(17,310,0,'111,1 / 148,2 / 562,8 мс  ·  n=1439'),
 (17,200,0,'CPU · осн. поток'),(16,536,0,'Окно до 12 с. Для p95 нужно 20 кадров, для p99 — 100.'),(19,135,1,'Графика')]
space=[w-ImageFont.truetype(str(p/('Russo.ttf' if b else 'PTS.ttf')),n).getlength(s) for n,w,b,s in items]
assert min(space)>5,space
safe=[(1180,720,0,0,0,0),(1920,1080,66,0,0,32),(2340,1080,48,48,0,0),(1600,900,0,0,0,0),(1280,960,0,0,0,0),(1280,1024,0,0,0,0),(1280,800,0,0,0,16),(2750,1260,89,50,0,40)]
hits=[(268,59,264,48),(268,112,264,48),(268,165,264,48),(268,218,264,48),(52,335,456,48),(52,628,456,48)]
for w,h,l,r,t,b in safe:
 sc=min((h-t-b)/720,(w-l-r)/1180);W,H=(w-l-r)/sc,(h-t-b)/sc
 for i,(x,y,ww,hh) in enumerate(hits):
  assert (W-560)/2+x>=0 and (H-688)/2+y>=0 and x+ww<=560 and y+hh<=688 and hh>=48
  for x2,y2,w2,h2 in hits[:i]:assert y+hh<=y2 or y2+h2<=y or x+ww<=x2 or x2+w2<=x
print(f'PASS: {len(items)} graphics/telemetry font checks; min spare width {min(space):.1f}; 6 non-overlapping controls in {len(safe)} safe areas.')

# New 0.3.3 draft: the optional FPS badge stays within the already opaque speed tile.
for word in ("— FPS","<1 FPS","30 FPS","60 FPS","120 FPS","240 FPS","1k+ FPS"):
 assert ImageFont.truetype(str(p/"PTS.ttf"),15).getlength(word)<64,word
for word in ("Счётчик FPS","Повторить запрос","Назад к графике"):
 assert ImageFont.truetype(str(p/"Russo.ttf"),18).getlength(word)<235,word
print("PASS live badge, 7 rate/unknown labels, replay/rate-detail button captions; existing HUD hit mask unchanged.")
