from pathlib import Path
import argparse,xml.etree.ElementTree as ET,subprocess,os,json,tempfile
p=argparse.ArgumentParser()
p.add_argument('project',type=Path);p.add_argument('output',type=Path)
p.add_argument('--dotnet',type=Path,required=True)
p.add_argument('--baseline',action='store_true',help='Use temporary legacy two-argument dump hook instead of --scenery-dump.')
a=p.parse_args()
P=a.project.resolve();D=a.dotnet.resolve();a.output.mkdir(exist_ok=True,parents=True)
S=D.parent;refs=sorted(S.glob('packs/NETStandard.Library.Ref/2.1.*/ref/netstandard2.1/*.dll')); assert refs
C=sorted(S.glob('sdk/8.*/Roslyn/bincore/csc.dll'))[-1]
g=P/'Tools/Validation/GeometryChecks'
files=[]
for x in ET.parse(g/'GeometryChecks.csproj').getroot().findall('.//Compile'):
 files.extend((g / x.attrib['Include']).parent.glob(Path(x.attrib['Include']).name))
assert g/'SceneryFrames29.cs' in files
with tempfile.TemporaryDirectory() as t:
 out=Path(t)/'Scenery.dll';env=dict(os.environ,DOTNET_ROOT=str(S),DOTNET_CLI_HOME=t,DOTNET_ENABLE_DIAGNOSTICS='0',DOTNET_EnableDiagnostics='0',DOTNET_TieredCompilation='0')
 subprocess.run([str(D),str(C),'-nologo','-deterministic+','-optimize+','-langversion:9','-warn:4','-warnaserror+','-nowarn:0414','-nostdlib+','-target:exe','-main:RailSim.HaltChecks','-out:'+str(out),*['-reference:'+str(r) for r in refs],*map(str,files)],env=env,check=True)
 out.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}))
 cmd=[str(D),str(out),str(P)];cmd+=([str(a.output.resolve())] if a.baseline else ['--scenery-dump',str(a.output.resolve())]);subprocess.run(cmd,env=env,check=True)

