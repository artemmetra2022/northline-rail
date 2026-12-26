#!/usr/bin/env python3
"""Compile the production Android/JNI controller on a simulated window. No native Android here."""
import argparse,json,pathlib,subprocess,tempfile
p=argparse.ArgumentParser();p.add_argument('--dotnet',required=True,type=pathlib.Path);a=p.parse_args()
here=pathlib.Path(__file__).resolve().parent;root=here.parents[1];sdk=a.dotnet.resolve().parent
with tempfile.TemporaryDirectory(prefix='northline-display-') as f:
 out=pathlib.Path(f)/'Display34.dll';refs=list(sdk.glob('packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll'));assert refs
 rail=root/'Assets/Rail'
 src=[*sorted(here.glob('*.cs')),rail/'MobileDisplay.cs',*[rail/'Drive'/n for n in ('DisplayModePolicy34.cs','MobileDisplayState34.cs','RenderBudget.cs')]]
 subprocess.run([str(a.dotnet),str(next(sdk.glob('sdk/8.*/Roslyn/bincore/csc.dll'))),'-nologo','-nostdlib+','-warnaserror+','-optimize+','-define:UNITY_ANDROID','-target:exe','-out:'+str(out),*['-r:'+str(r) for r in refs],*map(str,src)],check=True)
 out.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}))
 subprocess.run([str(a.dotnet),str(out)],check=True)
