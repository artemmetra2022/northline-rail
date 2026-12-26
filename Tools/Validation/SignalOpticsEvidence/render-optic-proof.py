#!/usr/bin/env python3
"""Offline technical projection only. Reads actual C# triangle exports and
approximate URP signal aperture coverage; not a Unity or Android screenshot."""
import csv, math
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont
COLORS={'Stop':(255,35,19),'Caution':(255,194,15),'Clear':(12,255,90)}
FONT='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
font=lambda sz:ImageFont.truetype(FONT,sz)
size=80;scale=8;N=size*scale
def find(tag,chain,dist):
    with open(tag+'.csv') as f:
        return next(x for x in csv.DictReader(f) if x['journey']=='SignalHold' and x['red']=='True' and int(x['signal'])==chain and float(x['distance'])==dist)
def render(tag,chain,dist,night,weather="Clear",blocked=False):
    row=find(tag,chain,dist)
    fogrow=next(r for r in csv.reader(open(tag+'.csv.fog')) if r[0]=='True' and r[1]==('Night' if night else 'Day') and r[2]==weather)
    near,far=map(float,fogrow[3:])
    cx,cy,width=map(float,(row['x'],row['y'],row['assistedWidth']))
    ox=math.floor(cx-size/2);oy=math.floor(cy-size/2)
    bg=np.array((32,41,57) if night else (164,187,198),dtype=float)
    rgb=np.zeros((N,N,3),float)+bg;depth=np.full((N,N),np.inf)
    optical=[]
    f=Path(f'{tag}.csv-{chain}-{dist}.tsv')
    def triangle(v,col,optic=False):
        x=v[:,0];y=v[:,1];z=v[:,2]
        x=(x-ox)*scale;y=(y-oy)*scale
        l=max(0,math.floor(min(x)));r=min(N,math.ceil(max(x)));t=max(0,math.floor(min(y)));b=min(N,math.ceil(max(y)))
        if l>=r or t>=b:return
        yy,xx=np.mgrid[t:b,l:r];xx=xx+.5;yy=yy+.5
        denom=(y[1]-y[2])*(x[0]-x[2])+(x[2]-x[1])*(y[0]-y[2])
        if abs(denom)<1e-8:return
        w0=((y[1]-y[2])*(xx-x[2])+(x[2]-x[1])*(yy-y[2]))/denom
        w1=((y[2]-y[0])*(xx-x[2])+(x[0]-x[2])*(yy-y[2]))/denom;w2=1-w0-w1
        zp=w0*z[0]+w1*z[1]+w2*z[2]
        zbuf=depth[t:b,l:r];mask=(w0>=-1e-5)&(w1>=-1e-5)&(w2>=-1e-5)&(zp<=zbuf+.0001)
        if not mask.any():return
        fog=np.clip((zp-near)/(far-near),0,1)
        clr=np.asarray(col,float)*(1 if optic else (.28 if night else .85))
        clr=clr*(1-fog[...,None])+bg*fog[...,None]
        pix=rgb[t:b,l:r]
        if optic and tag=='after':
            rr=np.sqrt((xx/scale+ox-cx)**2+(yy/scale+oy-cy)**2)/(width*.5)
            a=1-np.clip((rr-.70)/.29,0,1)**2*(3-2*np.clip((rr-.70)/.29,0,1));pix[mask]=pix[mask]*(1-a[mask,None])+clr[mask]*a[mask,None]
        else:
            pix[mask]=clr[mask];zbuf[mask]=zp[mask]
    for line in f.read_text().splitlines():
        c,*xyz=line.split('\t');v=np.asarray(list(map(float,xyz))).reshape(3,3)
        if c in COLORS:optical.append((v,COLORS[c]))
        else:triangle(v,tuple(map(int,c.split(':'))))
    if blocked:
        for line in Path(tag+'.csv.occlusion').read_text().splitlines():
            c,*xyz=line.split('\t');triangle(np.asarray(list(map(float,xyz))).reshape(3,3),tuple(map(int,c.split(':'))))
    for v,c in optical:triangle(v,c,True)
    im=Image.fromarray(np.uint8(np.clip(rgb,0,255))).resize((size,size),Image.Resampling.BOX)
    return im,row
for chain,aspect in [(1940,'STOP'),(1250,'CAUTION')]:
    out=Image.new('RGB',(1260,1325),(239,241,245));draw=ImageDraw.Draw(out)
    draw.text((22,15),f'{aspect} | actual C# signal geometry: 0.3.3 baseline vs private draft',font=font(31),fill=(15,35,53))
    draw.text((22,60),'Offline 480p projection, 80×80 pixel crops enlarged 3.25×. Approximate optical coverage/fog; not Unity capture.',font=font(18),fill=(36,50,68))
    for ri,(tag,night) in enumerate([('before',False),('after',False),('before',True),('after',True)]):
        y=105+ri*300
        draw.text((16,y+5),f'{tag.upper()}\n{"NIGHT" if night else "DAY"}',font=font(20),fill=(30,42,58),spacing=5)
        for ci,dist in enumerate([25,300,500]):
            im,row=render(tag,chain,dist,night)
            x=142+ci*367
            out.paste(im.resize((260,260),Image.Resampling.NEAREST),(x,y))
            draw.rectangle((x,y,x+260,y+260),outline=(106,128,140),width=1)
            draw.text((x,y+263),f'{dist} m | diameter {float(row["assistedWidth"]):.2f}px',font=font(17),fill=(35,49,66))
    out.save(f'optic-proof-{chain}.png')
a=Image.open('optic-proof-1940.png');b=Image.open('optic-proof-1250.png')
combined=Image.new('RGB',(a.width+b.width,max(a.height,b.height)),(239,241,245))
combined.paste(a,(0,0));combined.paste(b,(a.width,0));combined.save('optic-proof-combined.png')
out=Image.new('RGB',(1350,700),(239,241,245));draw=ImageDraw.Draw(out)
draw.text((18,10),'Private 0.3.3 | STOP optical occlusion and weather (Ultra, 300 m)',font=font(30),fill=(15,35,53))
draw.text((18,50),'Modeled native pixel coverage / C# FogNear/FogFar; physical blocker at 20 m in front of lens; not device capture.',font=font(19),fill=(36,50,68))
def reds(im):
    x=np.asarray(im).astype(int);return int(((x[:,:,0]-x[:,:,1]>30)&(x[:,:,0]-x[:,:,2]>30)).sum())
for ri,night in enumerate([False,True]):
    for ci,(weather,blocked,label) in enumerate([('Clear',False,'Clear sky'),('Rain',False,'Rain'),('Clear',True,'Opaque obstruction')]):
        x=24+ci*442;y=90+ri*300;im,row=render('after',1940,300,night,weather,blocked)
        n=reds(im)
        if blocked:assert n==0,(night,weather,n)
        if not blocked and weather=='Clear':assert n>0,(night,weather,n)
        out.paste(im.resize((238,238),Image.Resampling.NEAREST),(x,y))
        draw.text((x,y+242),f'{"Night" if night else "Day"} / {label}: {n} red pixels',font=font(18),fill=(30,42,58))
        print(('Night' if night else 'Day'),weather,'blocked',blocked,'red pixels',n)
out.save('optic-proof-weather-occlusion.png')
