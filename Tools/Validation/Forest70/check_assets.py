#!/usr/bin/env python3
"""Offline geometry, topology and resource checks. Requires only Python 3."""
from pathlib import Path
import io, gzip, struct, math, collections
root=Path(__file__).resolve().parents[3]/"Assets"
assets=root/"Rail/World/Resources/Forest70"
all_guids=collections.Counter()
for p in root.rglob("*.meta"):
    with p.open(errors="ignore") as stream:
        for line in stream:
            if line.startswith("guid: "):
                all_guids[line.strip()]+=1
                break
for p in [assets, *assets.iterdir(), root/"Rail/World/ForestStations70.cs"]:
    if p.suffix==".meta":continue
    m=Path(str(p)+".meta")
    guid=next(t.strip() for t in m.read_text().splitlines() if t.startswith('guid: '))
    assert all_guids[guid]==1, (m,guid)
assert (assets/"ForestSurface.shader").is_file()
if not (assets/"Oak.bytes").exists() and not (assets/"Fir.bytes").exists():
    assert not any(p.suffix in {".png",".jpg",".bytes"} for p in assets.iterdir())
    print("Public tree: GUIDs, shader and absence of private data PASS; no private geometry tested")
    raise SystemExit(0)
def close(a,b):return abs(a-b)<.00015
for name,roads,half,mid,deck,expected in [
    ("Oak",2,110,8810,204,75292),("Fir",3,162,10000,315,120261)]:
    f=io.BytesIO(gzip.decompress((assets/(name+".bytes")).read_bytes()))
    def read(fmt):return struct.unpack("<"+fmt,f.read(struct.calcsize("<"+fmt)))
    assert f.read(4)==b"NL70"
    batches,=read("B")
    triangles=0
    edge=[]; surface=[]; glow=0; tiles=0; intervals=[]
    for _ in range(batches):
        tex=f.read(read("B")[0]).decode()
        if tex:assert any((assets/(tex+ext)).exists() for ext in [".png",".jpg"])
        tint=read("6f")
        if max(tint[3:])>0:glow+=1
        k,n,count=read("BHI")
        stride=48 if k else 32
        points=list(struct.iter_unpack("<12f" if k else "<8f",f.read(n*stride)))
        assert all(math.isfinite(x) for p in points for x in p)
        assert count%3==0 and max(read(str(count)+"H"))<n
        triangles+=max(1,k)*count//3
        if k:
            tiles+=k
            assert tex=="Railway_Albedo" and close(max(p[1] for p in points),0)
            head=[abs(p[0]) for p in points if close(p[1],0)]
            assert close(min(head)*2,1.520)
            lo,hi=min(p[2] for p in points),max(p[2] for p in points)
            copies=[read("3f") for _ in range(k)]
            assert all(close(y,0) for x,y,z in copies)
            for j in range(roads):
                zs=sorted(z for x,y,z in copies if close(x,-5.30*j))
                assert close(zs[0]+lo,-half) and close(zs[-1]+hi,half)
                assert all(close(a+hi,b+lo) for a,b in zip(zs,zs[1:]))
                if j==0:intervals.extend((mid+z+lo,mid+z+hi) for z in zs)
        else:
            # The steel sill, tactile paint, and slab top are different parts.
            edge.extend(p[2] for p in points if .88<p[1]<1.06 and close(p[0],1.98))
            surface.extend(p[2] for p in points if close(p[1],1.05) and 1.9799<p[0]<2.1)
    assert f.read()==b"" and triangles==expected and glow>=4 and tiles in (22,27)
    assert close(min(edge),-deck/2) and close(max(edge),deck/2), (min(edge),max(edge))
    assert min(surface)<-deck/2+.006 and max(surface)>deck/2-.006
    # For every main-line 2m cell, exactly one source: a GLB tile or TrackWorks.
    for s in range(mid-half-1,mid+half+2,2):
        n=int(abs(s-mid)>=half)+sum(a<s<b for a,b in intervals)
        assert n==1, (s,n)
    print(name,triangles,"triangles,",tiles,"tiles,",glow,"emissive groups; deck",deck,"m; joints, gauge and resources PASS")
