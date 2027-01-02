#!/usr/bin/env python3
"""Pair runs: python run.py /path/to/dotnet /path/to/old-checkout [repeats].
The adapter records Unity calls/data, not the native cost of rendering or uploads."""
import argparse,os,pathlib,subprocess,tempfile
P=pathlib.Path
here=P(__file__).resolve().parent
repo=here.parents[2]
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument("dotnet",type=P)
parser.add_argument("baseline",type=P)
parser.add_argument("repeats",nargs="?",type=int,default=3,help="zero to run just the geometry and streaming checks")
parser.add_argument("--candidate",type=P,default=repo,help="optional checkout for a paired integration test")
args=parser.parse_args()
exe=args.dotnet.resolve(); sdk=exe.parent
def build(src,work):
    src=src/'Assets/Rail'
    world=src/'World'; fleet=src/'Fleet35'
    geom=here.parent/'GeometryChecks'
    math=(geom/'EngineGeometryDoubles.cs').read_text().split('    public class Object')[0]
    math=math.replace('struct Bounds','partial struct Bounds').replace('static class Mathf','static partial class Mathf').replace('struct Vector3','partial struct Vector3')
    math=math.replace('public struct Quaternion','public partial struct Quaternion')
    veg=(geom/'VegProofDoubles.cs').read_text().split('    public static class Graphics')[0]
    veg=veg.replace('public static bool supportsInstancing','public const int graphicsDeviceType=1;public static bool supportsInstancing').replace('struct Matrix4x4','partial struct Matrix4x4')
    (work/'Math.cs').write_text(math+'}\n')
    (work/'Matrix.cs').write_text(veg+'}\n')
    (work/'Sites.cs').write_text((world/'TrackWorkers34.cs').read_text().split('    // Two independently baked')[0]+'}\n')
    # Real streaming decisions and invalidations, with a cheap dummy mesh
    # recipe in place of each scenery asset. No APK or Unity runtime needed.
    env=(world/'RailWorld.cs').read_text()
    recipes=env[env.index('        sealed class Strip61'):env.index('        bool shedTrees72')]
    view=env[env.index('        public void UpdateView'):env.index('        void Station(')]
    (work/'Stream.cs').write_text('using UnityEngine;using System.Collections.Generic;namespace RailSim{internal partial class RailWorld{'+recipes+view+'}}')
    files=[*world.glob('Klyuchevoy78.cs'),*here.glob('*.cs'),*work.glob('*.cs'),*(src/'Drive').glob('*.cs'),*(fleet/'Drive').glob('*.cs'),
           src/'ViewSettings39.cs',src/'Stock/StockModel.cs', fleet/'Freight/FreightRig35.cs', fleet/'Freight/FreightDimensions35.cs',
           *[world/(n+'.cs') for n in ('VegRender','VegPlan','VegAsset','GrassVerge','PassingAlignment','SceneryMesh','KamenkaTunnel49','Countryside')]]
    refs=['-r:'+str(p) for p in sdk.glob('packs/Microsoft.NETCore.App.Ref/*/ref/net8.0/*.dll')]
    subprocess.run([exe,next(sdk.glob('sdk/8.*/Roslyn/bincore/csc.dll')),'-nowarn:0649','-nologo','-nostdlib+','-target:exe','-langversion:9','-optimize+','-define:UNITY_ANDROID','-out:Bench.dll',*refs,*files],cwd=work,check=True)
    (work/'Bench.runtimeconfig.json').write_text('{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}')
    return work
with tempfile.TemporaryDirectory() as td:
    old=args.baseline.resolve()
    builds=[]
    for i,src in enumerate([old,args.candidate.resolve()]):
        d=P(td)/str(i);d.mkdir()
        builds.append(build(src,d))
    def run(i,mode):
        raw=subprocess.check_output([exe,'Bench.dll',str(repo/'Assets/Rail/World/Resources'),mode],env=dict(os.environ,DOTNET_TieredCompilation="0"),cwd=builds[i],text=True)
        return raw.strip()
    a,b=[run(i,'checks') for i in [0,1]]
    for label,lines in zip(('before','after'),(a,b)):
        print(label,*(line for line in lines.splitlines() if line.startswith('bins ')))
    a,b=['\n'.join(line for line in lines.splitlines() if not line.startswith('bins ')) for lines in (a,b)]
    if a!=b:
        import difflib
        print('\n'.join(list(difflib.unified_diff(a.splitlines(),b.splitlines(),n=0))[:14]))
        raise SystemExit('geometry mismatch')
    n=sum(line[0].isdigit() for line in a.splitlines() if line)
    print('Matched vertex/UV/placement/LOD signatures:',n,'frames, plus terrain, mobile wagons and stream traces')
    for j in range(args.repeats):
        for i in ([0,1] if j%2==0 else [1,0]):
            print('pass',j+1,['before','after'][i],flush=True)
            print(run(i,'bench'),flush=True)
