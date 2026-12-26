"""Generate original Northline coach finish. Old source retained on a guarded island.
All coordinates below in texels of the 2048-square artist atlas; alpha of rough0 is smoothness.
No third-party imagery. Sample (texture memory footprint and draw counts stay constant)."""
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
N=2048; O=1400; PAD=12
RG=(12,1512,2036,1844); RF=(12,1872,2036,2035); DO=(1460,30,1660,490)
PL=(1455,540,2020,665); ID=(1460,700,2020,816)
colors={'rubber':(38,44,46),'rim':(154,164,162),'lite':(202,204,194),'soot':(65,67,65),'cap':(132,139,135),'blue':(58,90,100),'cream':(207,200,174),'ochre':(173,112,71),'seal':(27,34,36),'iron':(89,86,78),'glassline':(78,93,94),'cloth':(213,193,157),'vent':(49,60,62),'rust':(122,97,77),'spring':(74,76,71)}
sw={k:(1455+(i%5)*112,880+(i//5)*128,1535+(i%5)*112,970+(i//5)*128) for i,k in enumerate(colors)}
def font(sz,b=False):
 try:return ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans'+('-Bold' if b else '')+'.ttf',sz)
 except OSError:return ImageFont.load_default(size=sz)
def make(old,new):
 rng=np.random.default_rng(7441); col=Image.new('RGB',(N,N),(116,119,118))
 def pasteold(dest,name,mode):
  sm=Image.open(old/name).convert(mode).resize((O,O),Image.Resampling.LANCZOS);a=np.asarray(sm);p=np.pad(a,((PAD,PAD),(PAD,PAD),(0,0)),mode='edge');dest.paste(Image.fromarray(p),(0,0))
 pasteold(col,'body_color.png','RGB')
 d=ImageDraw.Draw(col)
 x0,y0,x1,y1=RG
 def X(z):return round(x0+(z+13.55)/27.1*(x1-x0))
 def Y(y):return round(y1-(y-.88)/3.18*(y1-y0))
 def line(y,h,c):d.rectangle((x0-6,Y(y+h),x1+6,Y(y)),fill=c)
 d.rectangle((x0-8,y0-8,x1+8,y1+8),fill=(191,194,185))
 line(.88,.52,(82,98,99));line(1.40,.08,(163,169,161));line(1.50,.028,(211,204,181))
 line(1.96,1.08,(70,94,101));line(3.04,.034,(140,151,148));line(3.63,.43,(123,131,129))
 # Compound sweep in enamel (fictional operator). Maps in opposite vehicle direction on far side, reads normally from both platforms.
 for sign in (-1,1):
  def poly(pts,c):d.polygon([(X(sign*z),Y(y)) for z,y in pts],fill=c)
  poly([(13.6,1.40),(11.78,1.40),(9.47,3.54),(10.12,3.54),(12.48,1.72),(13.6,1.72)],(59,89,101))
  poly([(13.6,1.45),(12.01,1.45),(9.93,3.53),(10.11,3.53),(12.4,1.56),(13.6,1.56)],(174,100,64))
 # Subtle lower horizontal pressed courses pick up daylight, never white chrome.
 for y in [1.035,1.115,1.195,1.275,1.355]:
  line(y,.014,(70,86,87));line(y+.016,.013,(103,117,115))
 # Fine panel weld seams, subtle runoff and brake-dust wash, not random brown blobs.
 ar=np.array(col);w=x1-x0+1;h=y1-y0+1
 yy,xx=np.mgrid[0:h,0:w];zw=(xx/w-.5)*27.1;yw=.88+(1-yy/h)*3.18
 broad=np.asarray(Image.fromarray(rng.integers(30,220,(12,220),dtype='u1')).resize((w,h),Image.Resampling.BICUBIC))/255
 grime=(.4+.6*broad)*9*np.exp(-((yw-1.10)/.30)**2)
 var=2.3*(broad-.5)+.52*rng.normal(size=(h,w))
 for s in np.arange(-10.725,10.8,1.95):var-=3.5*np.exp(-abs(zw-s)/.019)
 for s in np.arange(-9.75,9.76,1.95):
  for edge in (-.70,.70):var-=3.7*np.exp(-abs(zw-s-edge)/.037)*np.exp(-abs(yw-1.97)/.38)
 ar[y0:y1+1,x0:x1+1]=np.clip(ar[y0:y1+1,x0:x1+1].astype(float)+var[:,:,None]-grime[:,:,None]*[.60,.8,1],0,255)
 col=Image.fromarray(ar);d=ImageDraw.Draw(col)
 d.text((X(0),Y(1.80)),'СЕВЕРНАЯ  ЛИНИЯ',font=font(18,True),anchor='mm',fill=(50,66,69),stroke_width=0)
 # Ribbon/route plate typography is scaled independently, not pixel lettering on body texture.
 for rect in [PL,ID]:
  xa,ya,xb,yb=rect;d.rounded_rectangle((xa-5,ya-5,xb+5,yb+5),radius=6,fill=(59,67,67))
 d.rectangle(PL,fill=(39,61,67));d.rectangle((PL[0],PL[1],PL[0]+16,PL[3]),fill=(196,119,75))
 d.text((PL[0]+38,PL[1]+13),'С Е В Е Р Н А Я   Л И Н И Я',font=font(19),fill=(172,193,191))
 d.text((PL[0]+36,PL[1]+50),'ПАССАЖИРСКИЙ   ПОЕЗД',font=font(33,True),fill=(236,232,211))
 d.rectangle(ID,fill=(196,198,187));d.text((ID[0]+10,ID[1]+6),'СЛ   /   ПАССАЖИРСКИЙ',font=font(26,True),fill=(57,68,67));d.text((ID[0]+10,ID[1]+54),'ПРИПИСКА:   ДЕПО СЕВЕРНОЕ',font=font(20),fill=(61,70,69))
 xa,ya,xb,yb=DO;d.rectangle((xa-5,ya-5,xb+5,yb+5),fill=(148,76,55));d.rectangle((xa+7,ya+8,xb-7,yb-7),outline=(192,115,82),width=2)
 d.text(((xa+xb)//2,yb-77),'ВХОД',font=font(19,True),anchor='mm',fill=(221,210,182))
 d.rectangle((xa+10,yb-27,xb-10,yb-19),fill=(219,177,106))
 # Roof: formed metal courses, hatch seam shadows, light oxidised dust, not a polished surface.
 xa,ya,xb,yb=RF;ww,hh=xb-xa+1,yb-ya+1;yy,xx=np.mgrid[0:hh,0:ww];z=xx/ww*27.1-13.55
 noise=np.asarray(Image.fromarray(rng.integers(0,255,(25,150),dtype='u1')).resize((ww,hh),Image.Resampling.BICUBIC))/255
 shade=5*(noise-.5)+2.4*np.cos(yy/hh*8*np.pi)-5*np.exp(-((z+9.9)/1.5)**2)
 seam=np.mod(z+13.1,1.83);shade+=np.where(seam<.027,-11,np.where(seam<.055,5,0))
 col.paste(Image.fromarray(np.uint8(np.clip(np.array([129,134,131])+shade[...,None],0,255))),(xa,ya))
 d=ImageDraw.Draw(col)
 for k,c in colors.items():
  xa,ya,xb,yb=sw[k];pix=np.array(c)[None,None,:]+rng.normal(0,1.3,(yb-ya+13,xb-xa+13,1));col.paste(Image.fromarray(np.uint8(np.clip(pix,0,255))),(xa-6,ya-6))
 col.save(new/'body_color.png',optimize=True)
 # Tangent normal and dielectric/smoothness remain registered to the exact same guarded islands.
 normal=Image.new('RGB',(N,N),(128,128,255));pasteold(normal,'nrm0.png','RGB');m=Image.new('RGBA',(N,N),(0,0,0,55));pasteold(m,'rough0.png','RGBA')
 d=ImageDraw.Draw(m);dn=ImageDraw.Draw(normal)
 xa,ya,xb,yb=RG;rr=np.asarray(col)[ya:yb+1,xa:xb+1,:].mean(2);alpha=(42+14*np.clip(rr/205,0,1)+2*(broad-.5)).astype('u1')
 cl=np.zeros((h,w,4),dtype='u1');cl[...,3]=alpha;m.paste(Image.fromarray(cl),(xa,ya))
 for y in [1.035,1.115,1.195,1.275,1.355]:
  dn.line((xa,Y(y+.01),xb,Y(y+.01)),fill=(128,145,254),width=1);dn.line((xa,Y(y+.027),xb,Y(y+.027)),fill=(128,112,254),width=1)
 for k,rect in sw.items():d.rectangle(tuple(rect),fill=(0,0,0,40 if k in ['rubber','seal','cloth'] else 65))
 d.rectangle(RF,fill=(0,0,0,42));d.rectangle(DO,fill=(0,0,0,68))
 normal.save(new/'nrm0.png',optimize=True);m=m.resize((1024,1024),Image.Resampling.BOX);cl=np.array(m);cl[...,3]=np.clip(cl[...,3],9,76);Image.fromarray(cl).save(new/'rough0.png',optimize=True)
