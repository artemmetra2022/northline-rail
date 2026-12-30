#!/usr/bin/env python3
"""Compile real Fleet35+legacy managed source against .NET Standard 2.1 references; no Unity or NuGet."""
import argparse,pathlib,subprocess,tempfile,os,json
p=argparse.ArgumentParser();p.add_argument('--dotnet',required=True,type=pathlib.Path);p.add_argument('--base',required=True,type=pathlib.Path);p.add_argument('--drive',type=pathlib.Path);a=p.parse_args()
exe=a.dotnet.resolve();sdk=exe.parent;roslyn=next((sdk/'sdk').glob('*/Roslyn/bincore/csc.dll'));refs=sorted((sdk/'packs/NETStandard.Library.Ref/2.1.0/ref/netstandard2.1').glob('*.dll'));assert refs
here=pathlib.Path(__file__).resolve().parent
drive=a.drive.resolve() if a.drive else here.parents[2]/'Assets/Rail/Fleet35/Drive'
src=sorted(p for p in (a.base.resolve()/'Assets/Rail/Drive').glob('*.cs') if p.name!='RailRoute.cs')+sorted(drive.glob('*.cs'))+[here/'FleetDriveProof35.cs',here/'MissionProof40.cs',here/'EdProof301.cs',here/'TrafficProof56.cs']
assert len(src)>15 and any(p.name=='FleetDrive35.cs' for p in src) and any(p.name=='Trip.cs' for p in src)
with tempfile.TemporaryDirectory(prefix='north-fleet35-') as td:
 d=pathlib.Path(td);dll=d/'proof.dll';env=dict(os.environ,DOTNET_ROOT=str(sdk),DOTNET_CLI_HOME=td,DOTNET_ENABLE_DIAGNOSTICS='0',DOTNET_EnableDiagnostics='0',DOTNET_CLI_TELEMETRY_OPTOUT='1',DOTNET_NOLOGO='1')
 subprocess.run([str(exe),str(roslyn),'-nologo','-deterministic+','-optimize+','-langversion:9','-warn:4','-warnaserror+','-nowarn:0414','-nostdlib+','-target:exe','-out:'+str(dll),*['-r:'+str(p) for p in refs],*map(str,src)],env=env,check=True)
 dll.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}))
 subprocess.run([str(exe),str(dll),td],env=env,check=True)
