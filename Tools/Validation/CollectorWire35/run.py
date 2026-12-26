#!/usr/bin/env python3
"""Managed actual TrackWorks/RailRoute/collector geometry proof. No native Unity."""
import argparse,pathlib,tempfile,subprocess,json
a=argparse.ArgumentParser();a.add_argument('--dotnet',required=True,type=pathlib.Path);args=a.parse_args()
here=pathlib.Path(__file__).resolve().parent;p=here.parents[2];sdk=args.dotnet.resolve().parent
with tempfile.TemporaryDirectory(prefix='nl-wire35-') as name:
 out=pathlib.Path(name);dll=out/'WireProof.dll';refs=sorted(sdk.glob('packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll'));assert refs
 rail=p/'Assets/Rail'
 sources=[here/'WireProof35.cs',*sorted((rail/'Drive').glob('*.cs')),rail/'Stock/Ep20Collector35.cs',rail/'Stock/StockModel.cs',*[rail/'World'/f'{k}.cs' for k in ('TrackWorks','SceneryMesh','PassingAlignment')],p/'Tools/Validation/GeometryChecks/EngineGeometryDoubles.cs']
 subprocess.run([str(sdk/'dotnet'),str(next(sdk.glob('sdk/8.*/Roslyn/bincore/csc.dll'))),'-nologo','-nostdlib+','-target:exe','-langversion:9','-warn:4','-warnaserror+','-optimize+','-deterministic+','-out:'+str(dll),*['-r:'+str(x) for x in refs],*map(str,sources)],check=True)
 dll.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}))
 subprocess.run([str(sdk/'dotnet'),str(dll)],check=True)
