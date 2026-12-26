#!/usr/bin/env python3
"""python3 run_proof.py /absolute/path/to/dotnet-sdk"""
import tempfile,subprocess,sys,os,json
from pathlib import Path
sdk=Path(sys.argv[1]).resolve();tool=Path(__file__).resolve().parent;base=tool.parents[1];r=base/'Assets/Rail'
files=[p for p in (r/'Drive').glob('*.cs') if p.name!='RailRoute.cs']+list((r/'Fleet35/Drive').glob('*.cs'))+[r/'RailAudio.cs',r/'Audio39/RailMixCore39.cs',r/'Audio39/RailFoley39.cs',tool/'PlaybackBoundary.cs',tool/'AudioRoutes.cs']
refs=['-r:'+str(p) for p in sdk.glob('packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll')];assert len(refs)>50
with tempfile.TemporaryDirectory() as d:
 d=Path(d);exe=d/'AudioRoutes.dll';env=dict(os.environ,DOTNET_ROOT=str(sdk),DOTNET_CLI_HOME=str(d),DOTNET_EnableDiagnostics='0',DOTNET_NOLOGO='1')
 subprocess.run([str(sdk/'dotnet'),str(next(sdk.glob('sdk/*/Roslyn/bincore/csc.dll'))),'-nologo','-langversion:9','-main:RailSim.AudioRoutes','-target:exe','-warn:4','-warnaserror+','-nowarn:0414','-optimize+','-nostdlib+','-out:'+str(exe),*refs,*map(str,files)],env=env,check=True)
 exe.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}))
 subprocess.run([str(sdk/'dotnet'),str(exe),str(r/'Resources')],env=env,check=True)

