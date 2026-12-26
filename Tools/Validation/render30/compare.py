"""Build labelled before/after contact sheets from actual external rendered pixels."""
import argparse
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
p=argparse.ArgumentParser()
p.add_argument('project',type=Path);p.add_argument('baseline',type=Path);p.add_argument('candidate',type=Path);p.add_argument('output',type=Path)
a=p.parse_args();a.output.mkdir(exist_ok=True,parents=True)
font_file=a.project/'Assets/Rail/Resources/PTS.ttf'
def font(n):return ImageFont.truetype(str(font_file),n)
groups=[
('Cab30-AB-overview.jpg','Кабина · обзор и рабочий пульт',[
('01-day-forward','Ясно · обзор, 8° / 60°'),
('02-day-desk','Ясно · исходный рабочий ракурс, 32° / 70°'),
('03-rain-forward','Дождь · обзор, 8° / 60°'),
('04-rain-desk','Дождь · исходный рабочий ракурс'),
('05-night-forward','Ночь · обзор / свет кабины включён'),
('06-night-desk','Ночь · исходный рабочий ракурс')]),
('Cab30-AB-detail.jpg','Кабина · приборы и независимые рукоятки',[
('07-day-detail','Приборы · инспекционный крупный план'),
('08-power-lever-detail','Тяга 72%, тормоз 0% · инспекционный ракурс'),
('09-brake-lever-detail','Тяга 0%, тормоз 65% · тот же ракурс'),
('10-new-centre-reference','Новый центральный рабочий ракурс · обе версии'),
('11-instrument-read-reference','Новый режим чтения приборов · обе версии')])]
w=1280;h=720;gap=10;margin=32;header=118;caption=43
for fname,title,rows in groups:
 width=2*w+gap+2*margin;height=header+len(rows)*(caption+h+gap)+margin
 out=Image.new('RGB',(width,height),(15,23,32));d=ImageDraw.Draw(out)
 d.text((margin,18),title,font=font(42),fill='#f0f7fa')
 d.text((margin,69),'ВНЕШНИЙ OPENGL / MESA · НЕ UNITY И НЕ ANDROID · ОДИНАКОВЫЕ РАКУРСЫ И СОСТОЯНИЯ',font=font(26),fill='#9fc2cc')
 y=header
 for key,cap in rows:
  d.text((margin,y),f'0.2.9  |  {cap}',font=font(27),fill='#a9c5d0')
  d.text((margin+w+gap,y),f'0.3.0  |  {cap}',font=font(27),fill='#a5e6d4')
  for col,folder in enumerate((a.baseline,a.candidate)):
   file=folder/(key+'.jpg');assert file.is_file(),file
   im=Image.open(file).convert('RGB');im=im.resize((w,h),Image.Resampling.LANCZOS)
   out.paste(im,(margin+col*(w+gap),y+caption))
  y+=caption+h+gap
 out.save(a.output/fname,quality=95,subsampling=0)
 print(a.output/fname)
