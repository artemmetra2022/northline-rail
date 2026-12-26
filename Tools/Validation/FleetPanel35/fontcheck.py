#!/usr/bin/env python3
"""Measure exact bundled Russian fonts using FreeType/Pillow; not Unity native glyph layout."""
import argparse,csv,json,hashlib,collections
from pathlib import Path
from PIL import ImageFont
p=argparse.ArgumentParser();p.add_argument('--base',required=True,type=Path);p.add_argument('--out',required=True,type=Path);a=p.parse_args()
fonts=a.base/'Assets/Rail/Resources';out=a.out
rows=list(csv.DictReader((out/'labels.tsv').open(),delimiter='\t'));groups=collections.defaultdict(list);bad=[];overlap=[]
cache={}
def font(r,size=None):
 k=(r['font'],int(r['fontsize']) if size is None else size)
 if k not in cache:cache[k]=ImageFont.truetype(str(fonts/(k[0]+'.ttf')),k[1])
 return cache[k]
for r in rows:
 f=font(r);w=float(r['width']);h=float(r['height']);left=float(r['left']);top=float(r['top'])
 width=f.getlength(r['caption']);bx=f.getbbox(r['caption'],anchor='lm');height=bx[3]-bx[1]
 if width>w+1 or height>h+1:bad.append(dict(label=r['caption'],layout=r['layout'],page=r['page'],width=round(width,2),limitw=w,height=height,limith=h))
 if r['align']=='MiddleCenter':left+=(w-width)*.5
 if r['align']=='MiddleRight':left+=w-width
 box=(left,top+h*.5+bx[1],left+width,top+h*.5+bx[3]);groups[r['layout'],r['page']].append((r['caption'],box))
for key,objs in groups.items():
 for i,(na,aa) in enumerate(objs):
  for nb,bb in objs[i+1:]:
   dx=min(aa[2],bb[2])-max(aa[0],bb[0]);dy=min(aa[3],bb[3])-max(aa[1],bb[1])
   if dx>1.5 and dy>2:overlap.append(dict(layout=key[0],page=key[1],a=na,b=nb,overlapw=round(dx,2),overlaph=round(dy,2)))
# Exact source tree fingerprints for independent replay.
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
summary={'method':'Pillow FreeType actual bundled font estimate (horizontal/vertical Unity layout not exercised)','labels':len(rows),'groups':len(groups),'overflow':bad,'approximate_glyph_overlap':overlap,'raw_tree_sha256':{k:sha(out/k) for k in ('labels.tsv','actions.tsv','graphics.tsv')},'font_sha256':{n:sha(fonts/n) for n in ('Russo.ttf','PTS.ttf')}}
(out/'typography.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2))
print(f"{len(rows)} exact-font estimates across {len(groups)} UI states: {len(bad)} declared-rect overflow, {len(overlap)} approximate glyph overlaps")
for e in bad+overlap:print(e)
