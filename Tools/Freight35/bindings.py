from pathlib import Path
import json,re,hashlib,sys
R=Path(__file__).resolve().parents[2];B=Path(sys.argv[1]).resolve();rel=Path('Assets/Rail/Stock');rs=rel/'Resources/RollingStock';stock=R/'Assets/Rail/Fleet35/Freight';stock.mkdir(parents=True,exist_ok=True);d=R/rs
report=json.loads((R/'Tools/Freight35/geometry-report.json').read_text())
def guid(p):return hashlib.sha256(('Northline-private-world-stock-35/'+p.as_posix()).encode()).hexdigest()[:32]
def meta(path,source):
 p=path.relative_to(R);src=source.read_text();src=re.sub(r'^guid: [0-9a-f]{32}$','guid: '+guid(p),src,flags=re.M);path.with_name(path.name+'.meta').write_text(src)
for path in d.glob('*'):
 if path.suffix=='.railmesh':meta(path,B/rs/'Coach.railmesh.meta')
 if path.suffix=='.png':
  key=path.stem;typ='body_color' if key.endswith('Color') else 'nrm0' if key.endswith('Normal') else 'rough0';meta(path,B/rs/(typ+'.png.meta'))
def f(v):return ('%.8f'%v).rstrip('0').rstrip('.')+('f' if float(v)!=int(v) else '.0f')
cs='''using System;
namespace RailSim
{
    internal static class FreightDimensions35
    {
        internal readonly struct Data
        {
            public readonly float Length,Radius,HalfBase;
            public readonly float[] Offsets;
            public Data(float l,float r,float b,float[] o){Length=l;Radius=r;HalfBase=b;Offsets=o;}
        }
        internal static Data Profile(string key)
        {
'''
for name,m in report.items():cs+='            if(key=="%s")return new Data(%s,%s,%s,new[]{%s});\n'%(name,f(m['pitch']),f(m['radii']),f(m['halfbase']),','.join(f(x) for x in m['axle_local_offsets']))
cs+='''            throw new ArgumentOutOfRangeException(nameof(key),"Unknown private freight model");
        }
    }
}
'''
(stock/'FreightDimensions35.cs').write_text(cs)
meta(stock,B/'Assets/Rail/Stock.meta')
for n in ('FreightRig35','FreightDimensions35'):meta(stock/(n+'.cs'),B/rel/'RollingStock.cs.meta')
mark=d/'Freight35Ready.bytes';mark.write_bytes(b'FR35\x01\x00Tank35 Gondola35\n');meta(mark,B/'Assets/Rail/World/Resources/Traffic/DispatchProxy.bytes.meta')
