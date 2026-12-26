"""Fresh, entirely local Git working trees: checkout as on Windows and execute the real C# pre-build verifier. Never invokes a player build."""
from pathlib import Path
import tempfile,subprocess as sp,hashlib,json,shutil,os,sys
P=Path(__file__).resolve().parents[3];H=Path(__file__).resolve().parent
SDK=Path(sys.argv[1]).resolve();out=Path(sys.argv[2]).resolve();M=Path('Assets/Rail/Resources/PrivateFleet035Ready.txt')
def h(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def git(repo,*args,quiet=False):
 cmd=['git','-c','user.name=Northline private QA','-c','user.email=qa@localhost','-c','core.hooksPath=/dev/null','-C',str(repo),*map(str,args)]
 return sp.run(cmd,check=True,stdout=sp.PIPE,stderr=sp.PIPE,text=True,env=env).stdout.strip()
with tempfile.TemporaryDirectory(prefix='northline37-checkout-') as name:
 td=Path(name);env=dict(os.environ,HOME=str(td),GIT_CONFIG_NOSYSTEM='1',GIT_TERMINAL_PROMPT='0',DOTNET_ROOT=str(SDK),DOTNET_CLI_HOME=str(td),DOTNET_NOLOGO='1')
 # Exact reference bytes come from the original checked-out source; negative control has no attributes.
 bad=td/'source-no-attributes';(bad/M.parent).mkdir(parents=True);shutil.copyfile(P/M,bad/M)
 git(bad,'init');git(bad,'-c','core.autocrlf=false','add','-f','--','.');git(bad,'commit','-m','Canonical LF reference')
 neg=td/'windows-without-fix';git(td,'clone','--local','--no-checkout',bad,neg);git(neg,'-c','core.autocrlf=true','-c','core.eol=crlf','checkout','HEAD','--','.')
 assert (neg/M).read_bytes()==(P/M).read_bytes().replace(b'\n',b'\r\n') and (neg/M).read_bytes()!=(P/M).read_bytes()
 source=td/'source';shutil.copytree(P,source,ignore=shutil.ignore_patterns('.git','__pycache__','*.pyc'))
 git(source,'init');git(source,'-c','core.autocrlf=false','add','-f','--','.');git(source,'commit','-m','Canonical private release candidate bytes')
 win=td/'windows-actual-checkout';git(td,'clone','--local','--no-checkout',source,win);git(win,'-c','core.autocrlf=true','-c','core.eol=crlf','checkout','HEAD','--','.')
 files=sorted(z for z in source.rglob('*')if z.is_file()and '.git' not in z.relative_to(source).parts)
 changed=[str(z.relative_to(source))for z in files if z.read_bytes()!=(win/z.relative_to(source)).read_bytes()];assert not changed,changed
 for x in [M,'Assets/Rail/Stock/Resources/RollingStock/Freight35Ready.bytes','Assets/Rail/World/Resources/Sosnovaya37/BridgeWalk.bytes','Assets/Rail/World/Resources/Sosnovaya37/Signal.railmesh']:
  assert 'text: unset' in git(win,'check-attr','text','--',x)
 # Compile directly from this checkout, not a copied string/pseudocode of the marker comparison.
 refs=sorted(SDK.glob('packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll'));csc=next(SDK.glob('sdk/*/Roslyn/bincore/csc.dll'))
 src=[win/'Tools/Validation/ImportChecks31/ImportAdapter31.cs',win/'Tools/Validation/WindowsCheckout37/CheckoutProof.cs',win/'Assets/Editor/AndroidBuild.cs',win/'Assets/Editor/FleetBuild35.cs',win/'Assets/Rail/Stock/Editor/StockImporter.cs',win/'Assets/Rail/Stock/StockModel.cs',*sorted((win/'Assets/Rail/Stock/Editor').glob('Collector*.cs')),*[a for a in (win/'Assets/Rail/Drive').glob('*.cs')if a.name!='RailRoute.cs']]
 dll=td/'checkout.dll';sp.run([SDK/'dotnet',csc,'-nologo','-langversion:9','-nostdlib+','-target:exe','-warn:4','-warnaserror+','-out:'+str(dll),*['-r:'+str(p) for p in refs],*src],env=env,check=True)
 dll.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}))
 run=sp.run([SDK/'dotnet',dll,win,neg/M],env=env,check=True,stdout=sp.PIPE,text=True);print(run.stdout,end='')
 r={'mechanism':'actual git clone --no-checkout then git checkout with core.autocrlf=true and core.eol=crlf in an independent local working tree','files_compared':len(files),'byte_differences':changed,'marker_canonical_sha256':h(P/M),'marker_windows_fixed_sha256':h(win/M),'marker_without_attributes_crlf_sha256':h(neg/M),'markers_verifier_code_SHA256':h(win/'Assets/Editor/FleetBuild35.cs'),'production_Csharp_guard_executed':True,'native_editor_or_APK':False,'negative_controls':['real no-attributes CRLF checkout','bad signature'],'resource_paths_read_by_guard':'private manifest + Sosnovaya assets asserted'}
 out.write_text(json.dumps(r,indent=2));print(json.dumps(r))
