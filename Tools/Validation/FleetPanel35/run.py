#!/usr/bin/env python3
"""Real panel and touch source + actual FleetDrive. Reuse 0.3.4 headless Unity input adapter."""
import argparse,pathlib,tempfile,os,subprocess,json
a=argparse.ArgumentParser();a.add_argument('--dotnet',required=True,type=pathlib.Path);a.add_argument('--base',required=True,type=pathlib.Path);a.add_argument('--panel',required=True,type=pathlib.Path);a.add_argument('--drive',required=True,type=pathlib.Path);a.add_argument('--out',required=True,type=pathlib.Path);a=a.parse_args()
# Current passenger layout uses real FleetHost rather than the pre-R4 standalone mock.
# Keep the historical horizontal-slider suite unchanged for source trees without R4.
if (a.panel.resolve().parent/'PassengerHudR4.cs').is_file():
 import sys
 sys.exit(subprocess.call([sys.executable,str(a.base.resolve()/'Tools/Validation/Passenger709R4/run.py'),str(a.dotnet.resolve().parent),str(a.out.resolve())]))
exe=a.dotnet.resolve();sdk=exe.parent;roslyn=next((sdk/'sdk').glob('*/Roslyn/bincore/csc.dll'));refs=sorted((sdk/'packs/NETStandard.Library.Ref/2.1.0/ref/netstandard2.1').glob('*.dll'));assert refs
here=pathlib.Path(__file__).resolve().parent;base=a.base.resolve();touch=base/'Tools/Validation/TouchChecks33';src=sorted(p for p in (base/'Assets/Rail/Drive').glob('*.cs') if p.name!='RailRoute.cs')+sorted(a.drive.resolve().glob('*.cs'))+[base/'Assets/Rail/UI/TouchCanvas.cs',a.panel.resolve(),touch/'TouchEngine.cs',touch/'AtmosphereDoubles.cs',touch/'EngineGeometryDoubles.cs',here/'FleetHostAdapter35.cs',here/'FleetPanelProof35.cs'];out=a.out.resolve();out.mkdir(parents=True,exist_ok=True)
with tempfile.TemporaryDirectory(prefix='fleet-ui-') as td:
 d=pathlib.Path(td);dll=d/'proof.dll';env=dict(os.environ,DOTNET_ROOT=str(sdk),DOTNET_CLI_HOME=td,DOTNET_ENABLE_DIAGNOSTICS='0',DOTNET_EnableDiagnostics='0',DOTNET_CLI_TELEMETRY_OPTOUT='1',DOTNET_NOLOGO='1')
 subprocess.run([str(exe),str(roslyn),'-nologo','-deterministic+','-optimize+','-langversion:9','-warn:4','-warnaserror+','-nowarn:0414','-nostdlib+','-target:exe','-out:'+str(dll),*['-r:'+str(p) for p in refs],*map(str,src)],env=env,check=True)
 dll.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}))
 subprocess.run([str(exe),str(dll),td,str(out/'labels.tsv'),str(out/'issues.txt')],env=env,check=True)
