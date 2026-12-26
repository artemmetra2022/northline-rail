#!/usr/bin/env python3
"""Render ONLY the actual DriverUI adapter tree (no synthetic route/cab scenery).

The rectangles/text were emitted by PracticeUIProof31 with real host/Trip state.
Pillow approximates Unity's plain/rounded/circle/fade sprites and font raster
placement; it is not a Unity or Android screenshot, build or FPS measurement.
"""
import argparse,json,pathlib
from PIL import Image,ImageDraw,ImageFont

P=argparse.ArgumentParser()
P.add_argument("tree",type=pathlib.Path)
P.add_argument("--out",type=pathlib.Path,required=True)
P.add_argument("--strict-new",action="store_true",help="fail on an overflowing caption in PracticeUI-only modal screens")
args=P.parse_args()
args.out.mkdir(parents=True,exist_ok=True)
project=pathlib.Path(__file__).resolve().parents[3]
fonts=project/"Assets/Rail/Resources"
cache={}
def font(size,heavy=False):
    key=size,heavy
    if key not in cache:cache[key]=ImageFont.truetype(str(fonts/("Russo.ttf" if heavy else "PTS.ttf")),size)
    return cache[key]
def rgba(r):
    return tuple(round(max(0,min(1,r[k]))*255) for k in ("r","g","b","a"))
def over(base,item):
    # Draw on a local patch rather than the whole screen; clipping is explicit.
    x,y,w,h=[round(item[q]) for q in ["x","y","w","h"]]
    if w<1 or h<1:return
    c=rgba(item);shape=item["shape"]
    patch=Image.new("RGBA",(w,h))
    p=ImageDraw.Draw(patch)
    if shape=="Circle":p.ellipse((0,0,w-1,h-1),fill=c)
    elif shape=="Rounded":p.rounded_rectangle((0,0,w-1,h-1),radius=min(w//2,h//2,12),fill=c)
    elif shape=="Fade":
        for i in range(w):
            z=max(0,min(1,(i/w-.29)/.71))
            a=round(c[3]*(1-z*z*(3-2*z)))
            p.line((i,0,i,h),fill=c[:3]+(a,))
    else:p.rectangle((0,0,w-1,h-1),fill=c)
    # All actual actions/rects are unchanged. Only visual slats/corners rotate.
    if item["angle"]:patch=patch.rotate(item["angle"],resample=Image.Resampling.BICUBIC,expand=True)
    base.alpha_composite(patch,(x,y))

modal={"03-practice-hub","05-lesson-pause","06-skip-confirmation","07-free-setup","10-free-pause","11-hub-with-two-saves",
       "12-replace-confirmation","13-free-end-confirmation","14-free-result","15-free-summary","16-free-stop-summary","18-rated-summary","19-lesson-result","20-lesson-summary","22-free-return"}
def strict_scene(scene):
    return scene in modal or scene.startswith("hint-") or any(tag in scene for tag in ("driving","desk","guard"))
def glyphs(item):
    f=font(item["size"],item["heavy"])
    lines=item["text"].splitlines()
    widths=[f.getlength(line) for line in lines]
    box=f.getbbox("ЙЦУЩФру")
    lh=max(box[3]-box[1],round(item["size"]*1.1))
    return f,lines,widths,lh
def estimate(data):
    for item in data["records"]:
        if item["type"]!="text" or not item["text"]:continue
        f,lines,widths,lh=glyphs(item)
        if max(widths,default=0)>item["w"]+1 or len(lines)*lh>item["h"]+3:
            yield f"{item['size']} pt rect {item['w']:.0f}x{item['h']:.0f}, rendered approx {max(widths):.1f}x{len(lines)*lh}: {item['text']!r}"
def render(data):
    w,h=round(data["width"]),round(data["height"])
    base=Image.new("RGBA",(w,h),(27,43,53,255))
    grid=ImageDraw.Draw(base)
    for x in range(0,w,40):grid.line((x,0,x,h),fill=(34,50,59,255))
    for y in range(0,h,40):grid.line((0,y,w,y),fill=(34,50,59,255))
    if any(tag in data["scene"] for tag in ("driving","desk","guard")):
        grid.text((w/2,h*.49),"ИГРОВАЯ СЦЕНА НЕ РЕНДЕРИЛАСЬ",font=font(19),fill=(79,102,113),anchor="mm")
    errors=[]
    for item in data["records"]:
        if item["type"]=="box":
            over(base,item)
            continue
        text=item["text"]
        if not text:continue
        f,lines,widths,lh=glyphs(item)
        x,y,w0,h0=[item[k] for k in ("x","y","w","h")]
        # Align the glyph bounding box in the real text rectangle. Use native
        # PTS/Russo assets; no hand-entered text substitutes.
        draw=ImageDraw.Draw(base)
        ty=y+(h0-len(lines)*lh)/2
        for line,width in zip(lines,widths):
            if item["align"]=="MiddleCenter":tx=x+w0/2-width/2
            elif item["align"]=="MiddleRight":tx=x+w0-width
            else:tx=x
            bbox=f.getbbox(line);draw.text((tx,ty+(lh-(bbox[3]-bbox[1]))/2-bbox[1]),line,font=f,fill=rgba(item))
            ty+=lh
    return base.convert("RGB"),list(estimate(data))

pictures={};errors=[];strict=[]
for path in sorted(args.tree.glob("*.json")):
    data=json.loads(path.read_text(encoding="utf-8"))
    img,problems=render(data)
    scene=data["scene"];pictures[scene]=img
    img.save(args.out/(scene+".png"))
    for s in problems:
        errors.append(scene+": "+s)
        if strict_scene(scene):strict.append(scene+": "+s)
all_layouts=sorted(args.tree.glob("all-layouts/*/*.json"))
for path in all_layouts:
    data=json.loads(path.read_text(encoding="utf-8"))
    for issue in estimate(data):
        desc=f"{data['scene']} / layout {data['layout']} ({data['screenWidth']}×{data['screenHeight']}): {issue}"
        errors.append(desc)
        if strict_scene(data["scene"]):strict.append(desc)
(args.out/"text-bounds-estimate.txt").write_text(
    f"Pillow glyph-bound estimates from {len(pictures)} representative trees and {len(all_layouts)} layout trees, not Unity font metrics.\n"+
    "\n".join(errors)+"\n",encoding="utf-8")
if args.strict_new and strict:
    print("\n".join(strict));raise SystemExit("new modal captions overflow estimated text rects")

# Six distinct actual states, at native design-pixel bounds, on a technical sheet.
pages=[
    ("02-menu-with-rated-save","01  ·  Пять рейсов и видимый вход в практику"),
    ("11-hub-with-two-saves","02  ·  Учебный центр / две отдельные записи"),
    ("04-lesson-driving","03  ·  Учебная цель рядом с действующим HUD"),
    ("10-free-pause","04  ·  Пауза свободной поездки"),
    ("15-free-summary","05  ·  Фактический разбор поездки"),
    ("16-free-stop-summary","06  ·  Состояние станций из записи поездки")
]
assert all(name in pictures for name,title in pages),"Missing actual host captures"
gap=38;pad=40;header=126;label=48
sw=2*1180+gap+2*pad;sh=header+3*(label+720)+2*gap+pad
sheet=Image.new("RGB",(sw,sh),(13,28,38))
d=ImageDraw.Draw(sheet)
d.text((pad,25),"СЕВЕРНАЯ ЛИНИЯ   /   0.3.1",font=font(35,True),fill=(94,235,206))
d.text((pad,76),"ТЕХНИЧЕСКАЯ РАСКЛАДКА UI — дерево DriverUI из C# host-проверки; не Unity/Android.",font=font(25),fill=(223,237,240))
for i,(scene,title) in enumerate(pages):
    x=pad+(i%2)*(1180+gap);y=header+(i//2)*(720+label+gap)
    d.text((x,y+8),title,font=font(26,True),fill=(231,239,240))
    sheet.paste(pictures[scene],(x,y+label))
sheet.save(args.out/"Northline-0.3.1-PracticeUI-Technical.jpg",quality=94,subsampling=0)
print(f"Rendered {len(pictures)} representative actual host trees; checked {len(all_layouts)} per-layout trees; {len(strict)} approximate practice text-bound issues. No Unity/Android renderer.")
