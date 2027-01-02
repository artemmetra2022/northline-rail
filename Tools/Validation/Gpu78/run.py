#!/usr/bin/env python3
"""Measure conservative geometry submissions for the two branches. No native renderer."""
from pathlib import Path
import os,subprocess,tempfile,argparse
here=Path(__file__).resolve().parent
geom=here.parent/'GeometryChecks'
can=here.parent/'Canopy78'
ap=argparse.ArgumentParser(description=__doc__)
ap.add_argument("dotnet",type=Path)
ap.add_argument("--tree",type=Path,default=here.parents[2])
ap.add_argument("--trees81",type=Path,help="export the tree A/B fixture")
args=ap.parse_args()
extra=[]
if args.trees81:
    args.trees81.mkdir(exist_ok=True,parents=True)
    extra=[args.trees81.resolve()]
exe=args.dotnet.resolve()
sdk=exe.parent
src=args.tree.resolve()/'Assets/Rail'
world=src/'World'
fleet=src/'Fleet35'
switches='UNITY_ANDROID'
if (world/'Resources/Flora29/Timber81.shader').exists():switches+=',TIMBER81'
if (world/'Klyuchevoy78.cs').exists():switches+=',VILLAGE78'
if 'FullWidth78' in (world/'VegRender.cs').read_text():switches+=',WINDOW78'
def cut(code,start,end):
    a=code.index(start)
    return code[a:code.index(end,a)]
def build(name,work,files):
    refs=['-r:'+str(p) for p in sdk.glob('packs/Microsoft.NETCore.App.Ref/*/ref/net8.0/*.dll')]
    cp=[exe,next(sdk.glob('sdk/8.*/Roslyn/bincore/csc.dll')),'-nowarn:0649,0414,0028','-nologo','-nostdlib+','-target:exe','-langversion:9','-optimize+','-define:'+switches,'-out:'+name+'.dll',*refs,*files]
    if subprocess.run(cp,cwd=work).returncode:raise SystemExit(1)
    (work/(name+'.runtimeconfig.json')).write_text('{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}')
    subprocess.run([exe,name+'.dll',world/'Resources',*extra],cwd=work,check=True,env=dict(os.environ,DOTNET_TieredCompilation="0"))
with tempfile.TemporaryDirectory() as td:
    work=Path(td)
    math=(geom/'EngineGeometryDoubles.cs').read_text().split('    public class Object')[0]
    math=math.replace('struct Bounds','partial struct Bounds').replace('static class Mathf','static partial class Mathf').replace('struct Vector3','partial struct Vector3')
    math=math.replace('public struct Quaternion','public partial struct Quaternion')
    veg=(geom/'VegProofDoubles.cs').read_text().split('    public static class Graphics')[0]
    veg=veg.replace('public static bool supportsInstancing','public const int graphicsDeviceType=1;public static bool supportsInstancing').replace('struct Matrix4x4','partial struct Matrix4x4')
    (work/'Math.cs').write_text(math+'}\n')
    (work/'Matrix.cs').write_text(veg+'}\n')
    (work/'Sites.cs').write_text((world/'TrackWorkers34.cs').read_text().split('    // Two independently baked')[0]+'}\n')
    (work/'Passing.cs').write_text((world/'PassingWay.cs').read_text().split('    internal sealed class PointBlades')[0]+'}\n')
    env=(world/'RailWorld.cs').read_text()
    recipes=cut(env,'        sealed class Strip61','        bool shedTrees72')
    view=cut(env,'        Transform Area(','        void Station(')
    wide=cut(env,'        void WideLand68(','        void BuildChunk(')
    station=(world/'StationModels45.cs').read_text()
    decode=cut(station,'        sealed class StationData67','        sealed class StationJob67')+cut(station,'        static StationData67 Decode67','        void Model45')
    (work/'Stream.cs').write_text('using UnityEngine;using System.Collections.Generic;using System.IO;using System.IO.Compression;namespace RailSim{public sealed partial class RailWorld{'+recipes+view+decode+wide+'}}')
    host=(can/'Host.cs').read_text()
    # Module normals aren't used for visibility. Keep real point transforms, indices and renderer bounds.
    host=host.replace('internal partial class RailWorld','public sealed partial class RailWorld').replace('=>throw new NotSupportedException();','=>this;',2)
    host=host.replace('MultiplyVector(Vector3 v)=>throw new NotSupportedException();','MultiplyVector(Vector3 v)=>v;')
    host=host.replace('public class MeshRenderer:Component {','public class MeshRenderer:Component {public static readonly List<MeshRenderer> all=new();public MeshRenderer(){all.Add(this);}public Bounds bounds=>GetComponent<MeshFilter>().peek?.bounds??default;')
    host=host.replace('public int cullingMask','public bool orthographic; public int cullingMask')
    host=host.replace('if(uv==null){','triangles=t.ToArray(); if(uv==null){RecalculateBounds();')
    host=host.replace('public static int Abs(int a)', 'public static float Sign(float v)=>v<0?-1:1; public static int Abs(int a)')
    host=host.replace('Meter.submitted+=batch.Count;', 'RailSim.RailWorld.Capture(rp,mesh,batch); Meter.submitted+=batch.Count;')
    host=host.replace(cut(host,'            var a=camera.forward','        }\n        public static bool TestPlanesAABB'),'            RailSim.RailWorld.CameraPlanes.CopyTo(planes,0);\n')
    (work/'Adapter.cs').write_text(host)
    files=[*world.glob('Klyuchevoy78.cs'),here/'Sweep.cs',here/'Forest.cs',here/'Timber81.cs',*work.glob('*.cs'),*(src/'Drive').glob('*.cs'),*(fleet/'Drive').glob('*.cs'),
           src/'ViewSettings39.cs',src/'Stock/StockModel.cs',
           *[world/(n+'.cs') for n in ('VegRender','VegPlan','VegAsset','GrassVerge','PassingAlignment','SceneryMesh','KamenkaTunnel49','Countryside','TrackWorks','TrackFinish71','NetworkWorld45','TrackVerge29','Catenary')]]
    build('Sweep',work,files)
