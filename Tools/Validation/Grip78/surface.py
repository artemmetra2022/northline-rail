"""python3 Tools/Validation/Grip78/surface.py /path/to/dotnet
Headless surface checks using TouchChecks33's axis-aligned UI and transform
adapters. This is not a Unity render, driver/FPS benchmark or shader test.
"""
import pathlib as path,sys,tempfile,subprocess
root=path.Path(__file__).resolve().parents[3]
out=path.Path(__file__).parent.resolve()
a=root/'Assets/Rail'
dubs=root/'Tools/Validation/TouchChecks33'
sdk=path.Path(sys.argv[1]).resolve().parent
with tempfile.TemporaryDirectory() as tmp:
 d=path.Path(tmp)
 for name in ['EngineGeometryDoubles.cs','AtmosphereDoubles.cs','CameraRayDoubles33.cs','TouchEngine.cs']:
  txt=(dubs/name).read_text()
  txt=txt.replace('public struct Vector2 {','''public struct Vector2 {
 public static Vector2 zero=>new Vector2(0,0);
 public static Vector2 operator +(Vector2 a,Vector2 b)=>new Vector2(a.x+b.x,a.y+b.y);
 public static Vector2 Lerp(Vector2 a,Vector2 b,float x)=>a+(b-a)*Mathf.Clamp01(x);
 public static implicit operator Vector3(Vector2 v)=>new Vector3(v.x,v.y,0);
 ''').replace('public Vector3 center,size;', 'public Vector3 center,size;public Vector3 extents=>size*.5f;')
  txt=txt.replace('public static float Floor(float v)', '''public static float Exp(float x)=>MathF.Exp(x);
 public static float Repeat(float x,float y)=>x-y*MathF.Floor(x/y);
 public static float MoveTowards(float x,float y,float a)=>x+Mathf.Clamp(y-x,-a,a);
 public static float Floor(float v)''').replace('public static Quaternion Lerp(', 'public static Quaternion Slerp(Quaternion a,Quaternion b,float x)=>Lerp(a,b,x); public static Quaternion Lerp(')
  txt=txt.replace('public Vector3 forward=>rotation','public Vector3 InverseTransformDirection(Vector3 d)=>Quaternion.Inverse(rotation)*d;public Vector3 forward=>rotation')
  txt=txt.replace('internal static class Time{','internal static class Time{public static int frameCount=1;public static float deltaTime=.02f,unscaledDeltaTime=.02f;').replace('public static Color white=>','public Color gamma=>this;public static Color gray=>new Color(.5f,.5f,.5f);public static Color white=>')
  (d/name).write_text(txt)
 # Reuse the railmesh reader without the unrelated EP20 collector and lighting tests.
 stock=(dubs.parent/'GeometryChecks/StockFixture.cs').read_text()
 stock=stock[:stock.index('        static IEnumerable')]+'}}'
 stock=stock[:stock.index('                    if(loco&&m.name')]+stock[stock.index('                    m.RecalculateBounds();'):]
 (d/'StockFixture.cs').write_text(stock.replace('m.RecalculateBounds();', 'm.subMeshCount=names.Length;m.RecalculateBounds();'))
 src=[*sorted((a/'Drive').glob('*.cs')),*sorted((a/'Fleet35/Drive').glob('*.cs'))]
 src+=[a/n for n in ('UI/GripDesk78.cs','UI/TouchCanvas.cs','Stock/StockModel.cs','RideMotion48.cs','World/SosnovayaPack37.cs','World/SignalOptics34.cs','World/SceneryMesh.cs','World/SignalFoundation37.cs','World/PassingAlignment.cs')]
 src += [a/'MapStudio'/n for n in ('StudioLine.cs','StudioTrack.cs','StudioRun.cs','StudioTrain79.cs','StudioBlocks79.cs','StudioStore.cs')]
 wire=(a/'World/Catenary.cs').read_text()
 stagger=next(x for x in wire.splitlines() if 'static float Stagger(' in x)
 (d/'Wire.cs').write_text('namespace RailSim{internal static class Catenary{'+stagger+'}}')
 # Exercise the actual author-pack head factory and signal update, not surrounding track streaming.
 code=(a/'World/ForestStations70.cs').read_text()
 fit=code[code.index('            SignalOptics34 Head('):code.index('        // The service roads')]
 ui=(a/'UI/DriveCanvas.cs').read_text()
 colors=ui[ui.index('        protected static readonly Color Ink'):ui.index('        Text flightStatus')]
 (d/'World.cs').write_text('''using UnityEngine;
 using static RailSim.SceneryMesh;
 namespace RailSim {
 public abstract partial class DriveCanvas: TouchCanvas {'''+colors+'''}
 public partial class RailWorld {
   public void Fit(){
     var site=sites70[0];bool fir=false;
     var m=new SceneryMesh(meshes);
 '''+fit+'''}}''')
 src +=[out/'Surface78.cs',*d.glob('*.cs')]
 exe=d/'Surface78.dll'
 cmd=[sdk/'dotnet',next((sdk/'sdk').glob('*/Roslyn/bincore/csc.dll')),'-langversion:9','-nologo','-nostdlib+','-target:exe','-define:UNITY_ANDROID','-out:'+str(exe),'-nowarn:0414,0649','-optimize+',*['-r:'+str(s) for s in sdk.glob('packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll')],*src]
 if subprocess.run(cmd,cwd=d).returncode:sys.exit(1)
 (d/'Surface78.runtimeconfig.json').write_text('{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}')
 subprocess.run([sdk/'dotnet',exe,a/'World/Resources'],cwd=d,check=True)
