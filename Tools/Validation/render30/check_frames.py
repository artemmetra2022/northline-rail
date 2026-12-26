"""Numerically inspect the before/after captured camera and label values."""
from pathlib import Path
import struct,argparse,json
p=argparse.ArgumentParser();p.add_argument('baseline',type=Path);p.add_argument('candidate',type=Path);p.add_argument('output',type=Path);a=p.parse_args()
def read_int(f):return struct.unpack('<i',f.read(4))[0]
def read_f(f,n):return struct.unpack('<'+'f'*n,f.read(n*4))
def read_s(f):
 n=0;shift=0
 while True:
  c=f.read(1)[0];n|=(c&127)<<shift;shift+=7
  if c<128:break
 return f.read(n).decode()
def read_camera(folder,key):
 with (folder/(key+'.bin')).open('rb') as f:
  assert read_int(f)==0x394C4E43
  assert read_s(f)==key
  return read_f(f,8)
def read_labels(folder,key):
 with (folder/(key+'.cab')).open('rb') as f:
  origin=read_f(f,3);near=read_f(f,1)[0];lights=[]
  for _ in range(read_int(f)):lights.append(read_f(f,9))
  labels=[]
  for _ in range(read_int(f)):
   txt,font=read_s(f),read_s(f);size,alignment=read_int(f),read_int(f);color=read_f(f,4);pos=read_f(f,3);axis=read_f(f,6);rect=read_f(f,2)
   assert font=='PTS' and size>0 and all(r>0 for r in rect)
   labels.append(dict(text=txt,font=font,font_size=size,alignment=alignment,color=color,position=pos,axes=axis,rect=rect))
 return dict(origin=origin,near=near,lights=lights,labels=labels)
out={}
for f in sorted(a.baseline.glob('*.cab')):
 k=f.stem
 b,c=read_camera(a.baseline,k),read_camera(a.candidate,k)
 assert b==c,(k,b,c)
 out[k]={'identical_camera_mileage_fov_eye_target':b,'0.2.9':read_labels(a.baseline,k),'0.3.0':read_labels(a.candidate,k)}
a.output.write_text(json.dumps(out,ensure_ascii=False,indent=2))
for k,v in out.items():print(k,'camera exact match; labels',len(v['0.2.9']['labels']),'→',len(v['0.3.0']['labels']))
