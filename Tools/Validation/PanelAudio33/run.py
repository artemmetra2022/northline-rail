from pathlib import Path
import sys,subprocess,tempfile,json
sdk=Path(sys.argv[1]).resolve();here=Path(__file__).resolve().parent;root=here.parents[2]
with tempfile.TemporaryDirectory(prefix='nl33-horn-') as d:
 dll=Path(d)/'Proof.dll';exe=str(sdk/'dotnet');refs=['-r:'+str(p) for p in sdk.glob('packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll')]
 subprocess.run([exe,str(next(sdk.glob('sdk/8.*/Roslyn/bincore/csc.dll'))),'-nologo','-langversion:9','-optimize+','-warnaserror+','-nostdlib+','-out:'+str(dll),*refs,str(here/'Test.cs'),str(root/'Assets/Rail/RailAudio.cs')],check=True)
 dll.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}))
 subprocess.run([exe,str(dll)],check=True)
