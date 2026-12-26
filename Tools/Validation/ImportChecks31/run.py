#!/usr/bin/env python3
"""Independent managed import/preflight test. No native Editor or BuildPipeline is run."""
import argparse,pathlib,tempfile,subprocess,json,struct,zlib
a=argparse.ArgumentParser();a.add_argument('--dotnet',required=True,type=pathlib.Path);args=a.parse_args()
here=pathlib.Path(__file__).resolve().parent;p=here.parents[2];sdk=args.dotnet.resolve().parent
# Audit complete physical PNG streams independently; the test adapter imports only real headers.
for png in sorted((p/'Assets/Rail').rglob('*.png')):
 data=png.read_bytes();assert data[:8]==b'\x89PNG\r\n\x1a\n',png
 off=8;ended=False
 while off+12<=len(data):
  size,=struct.unpack_from('>I',data,off);end=off+12+size
  assert end<=len(data),png
  tag=data[off+4:off+8];crc,=struct.unpack_from('>I',data,end-4)
  assert zlib.crc32(data[off+4:end-4])==crc,png
  off=end
  if tag==b'IEND':ended=True;break
 assert ended and off==len(data),png
print('PNG full chunk CRC verification passed',flush=True)
with tempfile.TemporaryDirectory(prefix='nl-import31-') as name:
 out=pathlib.Path(name);dll=out/'ImportChecks.dll';r=sorted(sdk.glob('packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll'));assert r
 sources=[*sorted(here.glob('*.cs')),p/'Assets/Editor/AndroidBuild.cs',p/'Assets/Editor/FleetBuild35.cs',p/'Assets/Rail/Stock/Editor/StockImporter.cs',p/'Assets/Rail/Stock/StockModel.cs',p/'Assets/Rail/Stock/Editor/CollectorSplit35.cs',p/'Assets/Rail/Stock/Editor/CollectorMask35.cs',*[x for x in (p/'Assets/Rail/Drive').glob('*.cs') if x.name!='RailRoute.cs']]
 subprocess.run([str(sdk/'dotnet'),str(next(sdk.glob('sdk/8.*/Roslyn/bincore/csc.dll'))),'-nologo','-nostdlib+','-target:exe','-langversion:9','-warn:4','-warnaserror+','-optimize+','-deterministic+','-out:'+str(dll),*['-r:'+str(x) for x in r],*map(str,sources)],check=True)
 dll.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}))
 subprocess.run([str(sdk/'dotnet'),str(dll),str(p),str(out/'fixture')],cwd=p,check=True)

