"""Generate persistent alternatives to the two 256x256 startup textures.
PNG first row is the top; Unity's original SetPixels32 used bottom first.
"""
from pathlib import Path
import numpy as np
from PIL import Image
BASE=Path('Assets/Rail/Resources')
class Random:
 def __init__(self,seed):
  self.a=[0]*56;mj=161803398-abs(seed);self.a[55]=mj;mk=1
  for i in range(1,55):
   ii=21*i%55;self.a[ii]=mk;mk=mj-mk
   if mk<0:mk+=2147483647
   mj=self.a[ii]
  for _ in range(4):
   for i in range(1,56):
    self.a[i]-=self.a[1+(i+30)%55]
    if self.a[i]<0:self.a[i]+=2147483647
  self.i,self.j=0,21
 def val(self):
  self.i=self.i%55+1;self.j=self.j%55+1
  r=self.a[self.i]-self.a[self.j]
  if r==2147483647:r-=1
  if r<0:r+=2147483647
  self.a[self.i]=r;return r/2147483647
def run():
 rng=Random(271);cloud=np.fromiter((int(rng.val()*256) for _ in range(256**2)),dtype=np.uint8,count=256**2).reshape(256,256);Image.fromarray(np.flipud(cloud)).convert('RGB').save(BASE/'CloudGrain.png')
 rng=Random(178);seeds=np.zeros((32,32,2),dtype=np.float32);tones=np.zeros((32,32),dtype=np.uint8)
 for row in range(32):
  for col in range(32):
   seeds[row,col]=rng.val(),rng.val();tones[row,col]=84+int(rng.val()*(242-84))
 y,x=np.mgrid[:256,:256];px=x.astype(np.float32)/8;py=y.astype(np.float32)/8
 closest=np.full_like(px,8);second=closest.copy();tone=np.zeros_like(x,dtype=np.uint8)
 for dy in (-1,0,1):
  for dx in (-1,0,1):
   row=y//8+dy;col=x//8+dx;cell=seeds[row%32,col%32]
   dist=(cell[:,:,0]+col.astype(np.float32)-px)**2+(cell[:,:,1]+row.astype(np.float32)-py)**2
   new=dist<closest;second=np.where(new,closest,np.minimum(second,dist));tone=np.where(new,tones[row%32,col%32],tone);closest=np.minimum(closest,dist)
 grit=np.fromiter((int(rng.val()*256) for _ in range(256**2)),dtype=np.uint8).reshape(256,256);bevel=(tone*np.clip((second-closest)*11,0,1)).astype(np.uint8)
 Image.fromarray(np.flipud(np.stack([grit,tone,bevel],axis=-1))).save(BASE/'SurfaceGrain.png')
if __name__=='__main__':run()
