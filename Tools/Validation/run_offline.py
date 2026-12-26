"""Compile and run three C# harnesses using installed .NET 8 SDK only.
Uses Roslyn directly: no NuGet restore, named compiler server, or SDK download.
Python 3.8+. Example: python Tools/Validation/run_offline.py --dotnet /opt/dotnet/dotnet
"""
import argparse,json,os,pathlib,re,shutil,subprocess,tempfile
arg=argparse.ArgumentParser();arg.add_argument('--dotnet',default=shutil.which('dotnet'));arg.add_argument('--geometry-dump',type=pathlib.Path,help='optional engineering mesh dump for the Local 703 halt');arg.add_argument('--coast-dump',type=pathlib.Path,help='optional engineering mesh dump for the 5.4 km terminal');arg.add_argument('--people-dump',type=pathlib.Path,help='optional three-snapshot dump of posed passengers and bridges at a service stop');arg.add_argument('--weather-dump',type=pathlib.Path,help='optional weather/light and windshield inspection data');arg.add_argument('--cab-dump',type=pathlib.Path,help='optional parked/swept geometry of the actual cab');arg.add_argument('--meet-dump',type=pathlib.Path,help='optional actual geometry, train transforms and authority snapshots for the passing loop');arg.add_argument('--profile-out',type=pathlib.Path,help='optional real host workload timing CSV: 3 replicates, 30/60/120, 5 routes, dry/rain');arg.add_argument('--scenery-dump',type=pathlib.Path,help='only export the 0.2.9 comparison cameras from actual C# presentation geometry');arg.add_argument('--cab30-dump',type=pathlib.Path,help='only capture actual cab and per-trip interactivity snapshots');arg.add_argument('--desk30-layout',type=pathlib.Path,help='only export actual panel typography and interactive target coordinates');arg.add_argument('--signals-proof',type=pathlib.Path,help='export the active signal optical rays, projection and aspects across five routes');arg.add_argument("--crossing38",type=pathlib.Path);arg.add_argument('--only', choices=['DriveChecks','HostChecks','GeometryChecks']);args=arg.parse_args()
if not args.dotnet:arg.error('Install Microsoft .NET 8 SDK or specify --dotnet.')
exe=pathlib.Path(args.dotnet).resolve();project=pathlib.Path(__file__).resolve().parents[2];sdkroot=exe.parent
def version_key(path):return tuple(int(i) for i in re.findall(r'\d+',path.name)[:4])
installed=sorted([p for p in (sdkroot/'sdk').glob('8.*') if (p/'Roslyn/bincore/csc.dll').is_file()],key=version_key)
if not installed:arg.error('The selected dotnet does not have a .NET 8 SDK installed.')
refroot=sdkroot/'packs/NETStandard.Library.Ref';packs=sorted([p for p in refroot.glob('2.1.*') if (p/'ref/netstandard2.1').is_dir()],key=version_key)
if not packs:arg.error('Missing .NET Standard 2.1 reference pack in the SDK.')
refs=sorted((packs[-1]/'ref/netstandard2.1').glob('*.dll'))
common=sorted(p for p in (project/'Assets/Rail/Drive').glob('*.cs') if p.name!='RailRoute.cs')
root=project/'Tools/Validation'
world=project/'Assets/Rail/World'
# Legacy geometry doubles compile the original procedural stock and EP20 collector only.
# Optional fleet rigs have their own integration/Unity API harnesses; do not silently
# bring their engine dependencies into this intentionally minimal adapter.
stock=project/'Assets/Rail/Stock'
legacy_stock=[stock/name for name in ('StockModel.cs','RollingStock.cs','Ep20Collector35.cs')]
ground=sorted(world.glob('*.cs'))
with tempfile.TemporaryDirectory(prefix='northline-csharp-') as tmp:
 out=pathlib.Path(tmp);env=dict(os.environ,DOTNET_TieredCompilation='0',DOTNET_ROOT=str(sdkroot),DOTNET_CLI_HOME=tmp,DOTNET_ENABLE_DIAGNOSTICS='0',DOTNET_EnableDiagnostics='0',DOTNET_CLI_TELEMETRY_OPTOUT='1',DOTNET_NOLOGO='1')
 for name,extra in [('DriveChecks',sorted((project/'Checks').glob('*.cs'))+[root/'DriveChecks/Entry.cs',root/'DriveChecks/TraceBench.cs']),
                    ('HostChecks',[project/'Assets/Rail/ViewSettings39.cs',project/'Assets/Rail/NorthLinePersistence.cs',project/'Assets/Rail/NorthLineWeather.cs',project/'Assets/Rail/NorthLinePerformance.cs',project/'Assets/Rail/NorthLineDesk.cs',project/'Assets/Rail/NorthLinePractice31.cs',*sorted(p for p in (project/'Assets/Rail/UI').glob('*.cs') if p.name!='TouchCanvas.cs'),*sorted((root/'HostChecks').glob('*.cs'))]),
                    ('GeometryChecks',[project/'Assets/Rail/Fleet35/Drive/FleetDrive35.cs', project/'Assets/Rail/Fleet35/Drive/FleetProfile36.cs',project/'Assets/Rail/Stock/Ep20Catalog39.cs',project/'Assets/Rail/ViewSettings39.cs',project/'Assets/Rail/Drive/RailRoute.cs',project/'Assets/Rail/Daylight.cs']+sorted((project/'Assets/Rail/Cab').glob('*.cs'))+legacy_stock+sorted((project/'Assets/Rail/Stock/Editor').glob('Collector*.cs'))+ground+sorted((root/'GeometryChecks').glob('*.cs')))]:
  if args.only and args.only!=name:continue
  if (args.scenery_dump or args.cab30_dump or args.desk30_layout or args.signals_proof or args.crossing38) and name!='GeometryChecks':continue
  dll=out/(name+'.dll')
  cmd=[str(exe),str(installed[-1]/'Roslyn/bincore/csc.dll'),'-nologo','-deterministic+','-optimize+','-langversion:9','-warn:4','-warnaserror+','-nowarn:0414','-nostdlib+','-target:exe','-out:'+str(dll),*['-reference:'+str(p) for p in refs],*map(str,common+extra)]
  if name=='GeometryChecks':
   cmd.insert(3,'-main:RailSim.CrossGeo38' if args.crossing38 else '-main:RailSim.SignalProof34' if args.signals_proof else '-main:RailSim.HaltChecks')
   if args.crossing38:cmd.append(str(root/'Crossing38/CrossGeo38.cs'))
   if args.signals_proof:cmd.append(str(root/'SignalOpticsEvidence/SignalProof34.cs'))
  if name=='HostChecks':cmd.insert(3,'-define:UNITY_ANDROID')
  subprocess.run(cmd,env=env,check=True)
  dll.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}))
  arguments=[]
  if name=='GeometryChecks':
   arguments=[str(project)];dumps=[args.geometry_dump,args.coast_dump,args.people_dump,args.weather_dump,args.cab_dump,args.meet_dump]
   while dumps and dumps[-1] is None:dumps.pop()
   arguments += [str(p.resolve()) if p else '-' for p in dumps]
  if args.crossing38:arguments=[str(project),str(args.crossing38.resolve())]
  if args.scenery_dump:arguments=[str(project),'--scenery-dump',str(args.scenery_dump.resolve())]
  if args.desk30_layout:arguments=[str(project),'--desk30-layout',str(args.desk30_layout.resolve())]
  if args.cab30_dump:arguments=[str(project),'--cab30-dump',str(args.cab30_dump.resolve())]
  if args.signals_proof:arguments=[str(project),'after',str(args.signals_proof.resolve())]
  subprocess.run([str(exe),str(dll)]+arguments,env=env,check=True)
  if name=='DriveChecks' and args.profile_out:subprocess.run([str(exe),str(dll),'--profile',str(args.profile_out.resolve())],env=env,check=True)
