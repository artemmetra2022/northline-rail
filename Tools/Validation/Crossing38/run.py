from pathlib import Path
import tempfile,subprocess as sp,sys,os,json
tool=Path(__file__).resolve().parent;base=tool.parents[2];sdk=Path(sys.argv[1]).resolve();s=base/'Assets/Rail'
src=[p for p in (s/'Drive').glob('*.cs') if p.name!='RailRoute.cs']+list((s/'Fleet35/Drive').glob('*.cs'))+[tool/'CrossingAdversary.cs',tool/'Restart709801A.cs',tool/'Restart709801B.cs']
with tempfile.TemporaryDirectory() as td:
 d=Path(td);dll=d/'test.dll';refs=sorted(sdk.glob('packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll'));env=dict(os.environ,DOTNET_ROOT=str(sdk),DOTNET_CLI_HOME=td)
 sp.run([sdk/'dotnet',next(sdk.glob('sdk/*/Roslyn/bincore/csc.dll')),'-nologo','-deterministic+','-langversion:9','-optimize+','-target:exe','-out:'+str(dll),*['-r:'+str(p) for p in refs],*src],env=env,check=True)
 dll.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}));sp.run([sdk/'dotnet',dll],env=env,check=True)
