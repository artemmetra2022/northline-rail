"""Compile the untouched 0.2.7 UpdateReadouts and current code against identical .NET 8 UI test adapters.
Runs exact caption/state comparison and independent Stopwatch/GC benchmarks.
No Unity Player/GPU involved. Usage: python Tools/Validation/ReadoutBench/run.py --dotnet /opt/dotnet/dotnet --output report.json
"""
import argparse, csv, io, json, os, pathlib, re, statistics, subprocess, tempfile
p=argparse.ArgumentParser();p.add_argument('--dotnet',required=True);p.add_argument('--output',type=pathlib.Path);args=p.parse_args()
here=pathlib.Path(__file__).resolve().parent
proj=here.parents[2]
exe=pathlib.Path(args.dotnet).resolve();sdk=exe.parent
def key(p):return tuple(map(int,re.findall(r'\d+',p.name)))
csc=sorted((sdk/'sdk').glob('8.*'),key=key)[-1]/'Roslyn/bincore/csc.dll'
refs=sorted(sorted((sdk/'packs/Microsoft.NETCore.App.Ref').glob('8.*'),key=key)[-1].glob('ref/net8.0/*.dll'))
assert refs
common=sorted(x for x in (proj/'Assets/Rail/Drive').glob('*.cs') if x.name!='RailRoute.cs')
common+= [proj/'Assets/Rail'/n for n in ('NorthLinePersistence.cs','NorthLineWeather.cs','NorthLinePerformance.cs','NorthLineDesk.cs','NorthLinePractice31.cs')]
common+=sorted(x for x in (proj/'Assets/Rail/UI').glob('*.cs') if x.name not in ('TouchCanvas.cs','DriverUI.cs'))
host=proj/'Tools/Validation/HostChecks'
common+= [*sorted(f for f in host.glob('*.cs') if f.name!='CanvasDoubles.cs'),here/'Bench.cs']
src=(proj/'Assets/Rail/UI/DriverUI.cs').read_text()
i=src.index('        public void UpdateReadouts()');j=src.index('        string Hint()',i)
baseline=src[:i]+(here/'BeforeReadouts.txt').read_text()+src[j:]
doubles=(host/'CanvasDoubles.cs').read_text()
# The 0.3.1 host captures actual RGBA/rects itself, so no colour replacements are needed.
assert 'public string text;' in doubles and 'void SetActive(bool a){activeSelf=a;}' in doubles
doubles=doubles.replace('public string text;','string content;public string text{get=>content;set{RailSim.ReadoutCounters.Text++;content=value;}}')
doubles=doubles.replace('void SetActive(bool a){activeSelf=a;}','void SetActive(bool a){RailSim.ReadoutCounters.Active++;activeSelf=a;}')
doubles+='\nnamespace RailSim{internal static class ReadoutCounters{public static long Text,Active;}}\n'
cols='scenario rate repeat frames active_frames allocated text_assignments set_active cpu_ms sha256'.split()
def parse(s):
 return [dict(zip(cols,(r[0],*[int(x) for x in r[1:8]],float(r[8]),r[9]))) for r in csv.reader(io.StringIO(s)) if r]
with tempfile.TemporaryDirectory(prefix='northline-readout-bench-') as td:
 out=pathlib.Path(td)
 env=dict(os.environ,DOTNET_ROOT=str(sdk),DOTNET_CLI_HOME=td,DOTNET_EnableDiagnostics='0',DOTNET_TieredCompilation='0',DOTNET_CLI_TELEMETRY_OPTOUT='1')
 (out/'Adapter.cs').write_text(doubles)
 result={}
 for name,code in [('before',baseline),('after',src)]:
  driver=out/(name+'.cs');driver.write_text(code)
  dll=out/(name+'.dll')
  subprocess.run([str(exe),str(csc),'-nologo','-deterministic+','-optimize+','-langversion:9','-warn:4','-warnaserror+','-nowarn:0414,0169,0649','-nostdlib+','-target:exe','-main:RailSim.BenchEntry','-out:'+str(dll),*['-reference:'+str(x) for x in refs],*map(str,common+[driver,out/'Adapter.cs'])],env=env,check=True)
  dll.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}))
 for mode in ('compare','measure'):
  for name in ('before','after'):
   print(f'{name} {mode}',flush=True)
   r=subprocess.run([str(exe),str(out/(name+'.dll')),mode],env=env,check=True,text=True,capture_output=True)
   rows=parse(r.stdout)
   result[name+'_'+mode]=rows
   print(len(rows),'scenarios',flush=True)
  aa=result['before_'+mode];bb=result['after_'+mode]
  assert len(aa)==len(bb)==(18 if mode=='compare' else 54)
  for a,b in zip(aa,bb):
   for k in ('scenario','rate','repeat','frames','active_frames','sha256'):
    assert a[k]==b[k],f'{k}: {a} != {b}'
  if mode=='compare':print('PASS: all per-frame caption/color/visibility/geometry SHA-256 equal',flush=True)
 summary=[]
 for rate in (30,60,120):
  for scenario in ['Clear','SignalHold','Local703','Coast705','Meet707','stress']:
   def med(name,k):
    return statistics.median([r[k] for r in result[name+'_measure'] if r['rate']==rate and r['scenario']==scenario])
   row=dict(rate=rate,scenario=scenario,frames=med('after','frames'))
   for k in ('allocated','text_assignments','set_active','cpu_ms'):
    row[k+'_before']=med('before',k);row[k+'_after']=med('after',k)
   summary.append(row);print(row,flush=True)
 result['summary']=summary
 result['scope']='Managed UpdateReadouts wall-clock duration and current-thread allocated bytes only; UI adapter properties tracked, not Unity Player rendering or Android FPS.'
 if args.output:args.output.write_text(json.dumps(result,indent=2,ensure_ascii=False)+'\n')
