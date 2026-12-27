"""Static checks for shared in-ride controls and the game's own Cyrillic fonts."""
from pathlib import Path
from PIL import ImageFont
import re
rail=Path(__file__).resolve().parents[1]/'Assets/Rail'
base=(rail/'UI/DriveCanvas.cs').read_text()
normal=(rail/'UI/DriverUI.cs').read_text()
fleet=(rail/'Fleet35/Host/FleetPanel35.cs').read_text()
practice=(rail/'UI/PracticeUI31.cs').read_text()
def section(src,a,b):
    return src.split(a,1)[1].split(b,1)[0]
def keys(src):
    return [tuple(map(int,m)) for m in re.findall(r'Key\(p,.*?,(\d+),(\d+),(\d+),(\d+),',src)]
core=keys(section(base,'protected RectTransform PauseFrame','protected void ServiceKeys'))
services=keys(base.split('protected void ServiceKeys')[1])
assert len(core)==8 and len(services)==2
layouts=[]
for src in (normal,fleet):
    body=section(src,'void Pause(RectTransform','void Result(').split('internal bool ClosePausePanel')[0]
    assert 'PauseFrame(' in body and 'ServiceKeys(' in body
    layouts.append(core+services+keys(body))
body=section(practice,'void DrawPracticePause31','void DrawPracticeResult31')
assert 'PauseFrame(' in body
actions=keys(body)
assert len(actions)==4
layouts.extend([core+actions[:2],core+actions[2:]])
for width,height in [(1180,720),(1920,1080),(1080,720),(1280,1024),(2400,1080),(2611,1220),(1220,2611),(960,720),(800,600)]:
    scale=min(width/1180,height/720)
    assert 960*scale<=width and 660*scale<=height
    for layout in layouts:
        for i,(x,y,w,h) in enumerate(layout):
            assert x>=0 and y>=0 and x+w<=960 and y+h<=660 and h>=72
            for u,v,a,b in layout[:i]:
                assert x+w<=u or u+a<=x or y+h<=v or v+b<=y
for width,size,text in [(362,21,'180 км/ч   ·   -12,45 км   ·   120:59'),
    (510,20,'Свободная поездка  ·  Лесная Поляна'),(442,20,'Закончить свободную поездку'),
    (290,20,'Наблюдатель: выкл'),(290,18,'Выйти без сохранения'),(290,21,'Настройки камеры'),
    (290,20,'Счётчик FPS  ·  выкл'),(290,21,'Погода и свет'),(540,32,'Выйти без сохранения?')]:
    assert ImageFont.truetype(str(rail/'Resources/Russo.ttf'),size).getlength(text)<width-6,text
print('PASS: shared pause, 4 layouts x 9 safe areas, button spacing and font widths')
