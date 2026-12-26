#!/usr/bin/env python3
"""Actual legacy DriverUI plus FleetMenuEntry35. Uses existing CanvasDoubles and controller boundary."""
import argparse,pathlib,tempfile,os,subprocess,json
a=argparse.ArgumentParser();a.add_argument('--dotnet',required=True,type=pathlib.Path);a.add_argument('--base',required=True,type=pathlib.Path);a.add_argument('--project',required=True,type=pathlib.Path);a=a.parse_args()
exe=a.dotnet.resolve();sdk=exe.parent;roslyn=next((sdk/'sdk').glob('*/Roslyn/bincore/csc.dll'));refs=sorted((sdk/'packs/NETStandard.Library.Ref/2.1.0/ref/netstandard2.1').glob('*.dll'));assert refs
here=pathlib.Path(__file__).resolve().parent;base=a.base.resolve();root=a.project.resolve()/'Assets/Rail'
src=sorted(p for p in (base/'Assets/Rail/Drive').glob('*.cs') if p.name!='RailRoute.cs')
src += [root/name for name in ['NorthLinePersistence.cs','NorthLineWeather.cs','NorthLinePerformance.cs','NorthLineDesk.cs','NorthLinePractice31.cs']]
src += sorted(p for p in (root/'UI').glob('*.cs') if p.name!='TouchCanvas.cs')
src += sorted((base/'Tools/Validation/HostChecks').glob('*.cs'))+[root/'Fleet35/Host/FleetMenuEntry35.cs',here/'FleetLegacyMenuProof35.cs']
with tempfile.TemporaryDirectory(prefix='legacy-fleet-ui-') as td:
 d=pathlib.Path(td);dll=d/'proof.dll';env=dict(os.environ,DOTNET_ROOT=str(sdk),DOTNET_CLI_HOME=td,DOTNET_ENABLE_DIAGNOSTICS='0',DOTNET_EnableDiagnostics='0',DOTNET_CLI_TELEMETRY_OPTOUT='1',DOTNET_NOLOGO='1')
 subprocess.run([str(exe),str(roslyn),'-nologo','-deterministic+','-optimize+','-langversion:9','-warn:4','-warnaserror+','-nowarn:0414','-nostdlib+','-target:exe','-define:UNITY_ANDROID','-main:RailSim.FleetLegacyMenuProof35','-out:'+str(dll),*['-r:'+str(p) for p in refs],*map(str,src)],env=env,check=True)
 dll.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}))
 subprocess.run([str(exe),str(dll),td],env=env,check=True)
