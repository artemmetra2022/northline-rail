"""Managed tests with actual base C# and geometry. BASE OVERLAY DOTNET."""
import pathlib,tempfile,subprocess,json,sys,os,shutil
B=pathlib.Path(sys.argv[1]).resolve();O=pathlib.Path(sys.argv[2]).resolve();D=pathlib.Path(sys.argv[3]).resolve();Sdk=D.parent
P=B/'Assets/Rail';proof=O/'Tools/Freight35';orig=B/'Tools/Validation';r=sorted(Sdk.glob('packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll'));assert r
csc=next(Sdk.glob('sdk/8.*/Roslyn/bincore/csc.dll'));stock=P/'Stock';extra=(O/'Assets/Rail/Fleet35/Freight')
common=sorted(f for f in (P/'Drive').glob('*.cs') if f.name!='RailRoute.cs')
with tempfile.TemporaryDirectory(prefix='freight35-') as name:
 n=pathlib.Path(name);env=dict(os.environ,DOTNET_ROOT=str(Sdk),DOTNET_CLI_HOME=name,DOTNET_EnableDiagnostics='0',DOTNET_CLI_TELEMETRY_OPTOUT='1')
 def run(nm,entry,sources,target):
  dll=n/(nm+'.dll');cmd=[str(D),str(csc),'-nologo','-deterministic+','-optimize+','-langversion:9','-warn:4','-warnaserror+','-nowarn:0414','-nostdlib+','-target:exe','-main:'+entry,'-out:'+str(dll),*['-r:'+str(x) for x in r],*map(str,sources)]
  subprocess.run(cmd,env=env,check=True)
  dll.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}))
  subprocess.run([str(D),str(dll),str(target)],env=env,check=True)
 im=orig/'ImportChecks31';run('ImportFreight','FreightImportProof35',sorted(im.glob('*.cs'))+[B/'Assets/Editor/AndroidBuild.cs',stock/'Editor/StockImporter.cs',stock/'StockModel.cs',stock/'Editor/CollectorSplit35.cs',stock/'Editor/CollectorMask35.cs',*common,proof/'FreightImportProof35.cs'],O)
 geo=orig/'GeometryChecks';fixture=n/'fixture';shutil.copytree(O/'Assets',fixture/'Assets');worldres=fixture/'Assets/Rail/World/Resources';worldres.mkdir(parents=True)
 # geometry doubles resolve TextAsset relative to world Resources; mirror only the four-byte availability marker in this test fixture.
 (worldres/'RollingStock').mkdir();shutil.copyfile(O/'Assets/Rail/Stock/Resources/RollingStock/Freight35Ready.bytes',worldres/'RollingStock/Freight35Ready.bytes')
 run('RigFreight','RailSim.FreightRigProof35',common+[P/'Drive/RailRoute.cs',P/'Daylight.cs']+sorted((P/'Cab').glob('*.cs'))+sorted(stock.glob('*.cs'))+sorted((stock/'Editor').glob('Collector*.cs'))+sorted((P/'World').glob('*.cs'))+sorted(geo.glob('*.cs'))+list(extra.glob('Freight*.cs'))+[proof/'FreightRigProof35.cs'],fixture)
