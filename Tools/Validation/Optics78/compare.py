"""Generate full-resolution paired test reports, without retouching either panel.
python compare.py BEFORE AFTER OUTPUT"""
from pathlib import Path
import sys,json,hashlib
from PIL import Image,ImageDraw,ImageFont
import numpy as np

before,after,out=[Path(x).resolve() for x in sys.argv[1:]]
out.mkdir(exist_ok=True,parents=True)
font=Path(__file__).resolve().parents[3]/'Assets/Rail/Resources'
a,b=[json.loads((d/'render.json').read_text()) for d in (before,after)]
for k in ('width','msaa','renderer'): assert a[k]==b[k]
assert a['views'].keys()==b['views'].keys()
panels={
    'day':('Рельсы и балласт','Полоса наката, ржавчина и тени в местах контакта'),
    'train':('ЭД4М-0431','Краска на кузове, стёкла, тень под головным вагоном'),
    'vl10':('ВЛ10-1773','Одна секция на стенде. Свет на металле и колёсных парах'),
    'rain':('ЭД4М  /  Осень','Влажные поверхности и рассеянный свет, без частиц дождя'),
    'night':('Ночь  /  Луч прожектора','Шпалы и стальные головки рельсов по ходу движения'),
    'winter':('ЭД4М  /  Зима','Снежный покров и скользящий свет, без частиц снега'),
    'lake':('Берег озера','Цвет неба в отражении, рябь и воздушная перспектива'),
    'desk':('Пульт ЭД4М','Подсветка, шкалы и окраска. Экраны и игровые надписи не выводятся'),
    'dusk':('Сумерки','Боковой свет и облака, без игровых световых эффектов'),
}
def report(name,left,right):
    width,height=left.size
    i=list(panels).index(name)+1
    title,note=panels[name]
    def scale(p):return round(p*width/1600)
    pad,space,head,tail=map(scale,(44,20,190,102))
    W,H=2*width+2*pad+space,head+height+tail
    page=Image.new('RGB',(W,H),'#101d27')
    draw=ImageDraw.Draw(page)
    def label(x,y,s,size=36,bold=False,tint='#f2f4f4',anchor='lm'):
        face=ImageFont.truetype(str(font/('Russo.ttf' if bold else 'PTS.ttf')),scale(size))
        draw.text((x,y),s,font=face,fill=tint,anchor=anchor)
    label(pad,scale(56),f'{i:02}   /   '+title,49,True)
    label(W-pad,scale(56),'СЕВЕРНАЯ ЛИНИЯ     /     ВНЕШНИЙ СТЕНД МАТЕРИАЛОВ',34,True,'#9ccfc8','rm')
    for j,(im,description,color) in enumerate([(left,'ИСХОДНЫЙ ВАРИАНТ   /   №77','#bbcad1'),(right,'НОВЫЕ МАТЕРИАЛЫ И СВЕТ','#68e4c9')]):
        x=pad+j*(width+space)
        y=head-scale(73)
        draw.rectangle((x,y,x+scale(8),y+scale(42)),fill=color)
        label(x+scale(30),y+scale(21),description,34,True,color)
        page.paste(im,(x,head))
    label(pad,H-tail//2,note,36)
    label(W-pad,H-tail//2,'HLSL  /  SPIR-V  /  Mesa      •      Не кадры Unity или Android',36,False,'#aac1cc','rm')
    dest=out/(f'{i:02}-'+name+'.png')
    page.save(dest)
    # Verify that both rectangles contain the exact external renderer output.
    with Image.open(dest) as proof:
        for j,im in enumerate((left,right)):
            x=pad+j*(width+space)
            assert proof.crop((x,head,x+width,head+height)).tobytes()==im.tobytes()
metrics={k:b[k] for k in ('renderer','width','msaa')}
metrics['views']={}
for name in b['views']:
    left,right=[Image.open(d/(name+'.png')).convert('RGB') for d in (before,after)]
    assert left.size==right.size and left.width==b['width']
    change=np.abs(np.asarray(left).astype('i2')-np.asarray(right).astype('i2'))
    delta=float((change.max(axis=2)>=5).mean())*100
    details={}
    for key,stats,img in [('before',a,left),('after',b,right)]:
        row=stats['views'][name]
        assert abs(float(np.asarray(img).mean()/255)-row['mean_srgb'])<1/255
        details[key]=dict(row,rgb_sha256=hashlib.sha256(img.tobytes()).hexdigest())
    details.update(changed_at_least_5_of_255_pct=delta,mean_abs_rgb_delta=float(change.mean()))
    metrics['views'][name]=details
    if name in panels: report(name,left,right)
    print(f'{name:>8}   Δ≥5/255 {delta:6.2f}%   mean abs Δ {change.mean():5.2f}',flush=True)
(out/'metrics.json').write_text(json.dumps(metrics,indent=2))
