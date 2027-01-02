"""Run production RailRoute, TrackWorks, Catenary, SceneryMesh, Daylight on
.NET with test doubles. Usage: python capture.py PROJECT OUTPUT DOTNET"""
import sys,tempfile,subprocess
from pathlib import Path
src,out,exe=[Path(x).resolve() for x in sys.argv[1:]]
out.mkdir(exist_ok=True,parents=True)
root=Path(__file__).resolve().parent
engine=root.parent/'GeometryChecks'
rail=src/'Assets/Rail'
sdk=exe.parent
sources=[s for folder in [rail/'Drive',rail/'Fleet35/Drive'] for s in folder.glob('*.cs')]
sources.extend(rail/s for s in ['Daylight.cs','ViewSettings39.cs','World/TrackWorks.cs','World/SceneryMesh.cs',
                              'World/TrackFinish71.cs','World/Catenary.cs','World/PassingAlignment.cs','World/SceneLamps.cs'])
sources.append(root/'Frame.cs')
sources.extend(rail/'World'/s for s in ['VegPlan.cs','VegAsset.cs','Countryside.cs','TrackVerge29.cs'])
# Extend existing offline doubles only; compile production files without edits.
with tempfile.TemporaryDirectory() as td:
    d=Path(td)
    glue=(engine/'EngineGeometryDoubles.cs').read_text().split('namespace RailSim{')[0]
    glue=glue.replace('if(typeof(T)==typeof(RailSim.StockModel))return RailSim.StockFixture.Load(Directory,key) as T;','')
    glue=glue.replace('public static class Application{','public static class Application{public static int targetFrameRate;')
    glue=glue.replace('public static Vector3 right=>','public static Vector3 left=>new Vector3(-1,0,0);public static Vector3 right=>')
    glue=glue.replace('public class Resources{','public class Resources{public static bool NoPatina;')
    glue=glue.replace('if(typeof(T)==typeof(Texture2D))return new Texture2D',
                      'if(key=="Patina78"&&NoPatina)return null; if(typeof(T)==typeof(Texture2D))return new Texture2D')
    glue=glue.replace('public static float Floor(','''public static float Exp(float x)=>MathF.Exp(x);
        public static float MoveTowards(float x,float y,float step)=>x+Clamp(y-x,-step,step);
        public static float Sign(float x)=>x<0?-1:1;
        public static float Floor(''')
    glue=glue.replace('public static Vector4 zero','''public static Vector4 Lerp(Vector4 a,Vector4 b,float w){
        var c=b-a;return new Vector4(a.x+c.x*w,a.y+c.y*w,a.z+c.z*w,a.w+c.w*w);}
        public static Vector4 operator -(Vector4 a,Vector4 b)=>new Vector4(a.x-b.x,a.y-b.y,a.z-b.z,a.w-b.w);
        public static bool operator ==(Vector4 a,Vector4 b)=>(a-b).sqrMagnitude<1e-10f;
        public static bool operator !=(Vector4 a,Vector4 b)=>!(a==b);
        public override bool Equals(object obj)=>obj is Vector4 v&&this==v;
        public override int GetHashCode()=>x.GetHashCode();
        public float sqrMagnitude=>x*x+y*y+z*z+w*w;
        public static Vector4 zero''')
    glue=glue.replace('public Vector3 TransformPoint(Vector3 v)', 'public Vector3 TransformDirection(Vector3 v)=>rotation*v; public Vector3 TransformPoint(Vector3 v)')
    glue=glue.replace('public Material(){}','public void SetVectorArray(string name,Vector4[] values){} public Material(){}')
    glue=glue.replace('public static int PropertyToID(string s)=>s.GetHashCode();','''static Dictionary<int,string> keys=new Dictionary<int,string>();
        public static int PropertyToID(string s){keys[s.GetHashCode()]=s;return s.GetHashCode();}
        public static void SetGlobalFloat(int id,float x){SetGlobalFloat(keys[id],x);}
        public static Texture2D texture;
        public static void SetGlobalTexture(int id,Texture2D t){texture=t;}''')
    (d/'Engine.cs').write_text(glue)
    workers=(rail/'World/TrackWorkers34.cs').read_text()
    (d/'Sites.cs').write_text(workers[:workers.index('    // Two independently baked work clips')]+'}')
    bridge=(rail/'Fleet35/Host/FleetBridge35.cs').read_text()
    body=bridge[bridge.index('        internal HeadlightFrame39 BeamFrame39(){'):]
    (d/'Bridge.cs').write_text('using UnityEngine; namespace RailSim { partial class BeamProbe {\n'+body[:body.index('\n    }')]+'\n}}')
    # Real graphics menu callbacks, preferences and load governor. Substitute
    # only outside effects (display request, world update and saving a game).
    perf=(rail/'NorthLinePerformance.cs').read_text()
    host=(rail/'NorthLine.cs').read_text()
    def interval(s,left,right):
        first=s.index(left)
        return s[first:s.index(right,first)]
    callbacks=interval(host,'public void ToggleQuality()', 'public void ToggleSound()')
    callbacks+=interval(perf,'const string EcoKey63=', 'internal void Focus64(')
    callbacks+=interval(perf,'void ResetPerformance()', 'void StopPerformance(')
    if 'CanCompare78' in perf:
        sources.append(root.parent/'Gpu78/Diagnostics.cs')
        # Execute real Graphics keys including dimensions and callbacks.
        ui=(rail/'UI/GraphicsUI.cs').read_text()
        gpu_dialog=interval(ui,'        protected void GraphicsDialog(', '        void HeatDialog64(')
        (d/'Dialog.cs').write_text('using UnityEngine; namespace RailSim { partial class GpuTrial {'+gpu_dialog+'}}')
        pause=interval((rail/'Fleet35/Host/FleetHost35.cs').read_text(),'        internal void Pause(){','        internal void ToDepot(')
        boundary=interval(bridge,'        internal void FleetBoundary35()', '\n')
        probes=interval(perf,'        // Two separate measurements','        // Fixed-length session log')
        probes+=interval(perf,'        void Measure57(', '        public void ToggleAdaptive(')
        probes+=interval(perf,'        void StopPerformance(', '\n')
        probes+=interval((rail/'UI/GraphicsUI.cs').read_text(),'        void TestDialog57(', '        partial void SoundLevelRow39')
        world=interval((rail/'World/RailWorld.cs').read_text(),'        internal int Skipped78','        Texture2D grain')
        (d/'Gpu.cs').write_text('using System; using UnityEngine; namespace RailSim { partial class GpuTrial { '+boundary+probes+
            ' partial class Host {'+pause+'} partial class Scene {'+world+'} } }')
        sources.remove(root/'Frame.cs')
        (d/'Frame.cs').write_text((root/'Frame.cs').read_text().replace('new GraphicsProbe().Test();','new GraphicsProbe().Test(); new GpuTrial().Test();'))
    (d/'Quality.cs').write_text('using System; using UnityEngine; namespace RailSim { partial class GraphicsProbe {\n'+callbacks+'\n}}')
    atm=(engine/'AtmosphereDoubles.cs').read_text().split('namespace UnityEngine.UI')[0]
    atm=atm.replace('HorizontalWrapMode{Overflow}', 'HorizontalWrapMode{Overflow,Wrap}')
    atm=atm.replace('static class Time{','static class Time{public static float realtimeSinceStartup;')
    atm=atm.replace('public float renderScale,shadowDistance;', 'public float renderScale,shadowDistance,cascade2Split,shadowDepthBias,shadowNormalBias;')
    atm=atm.replace('class UniversalAdditionalCameraData{','class UniversalAdditionalCameraData:UnityEngine.Object{')
    atm=atm.replace('public bool renderShadows,','public CameraOverrideOption requiresDepthOption; public bool renderShadows,')
    atm=atm.replace('TonemappingMode{Neutral}','TonemappingMode{Neutral,ACES}\n public enum CameraOverrideOption{Off,On}')
    atm=atm.replace('public class ColorAdjustments{','''public class Vignette{
        public Param<float> intensity=new Param<float>(),smoothness=new Param<float>();
        public Param<bool> rounded=new Param<bool>();
    }
    public class ColorAdjustments{ public Param<float> postExposure=new Param<float>();''')
    (d/'Sky.cs').write_text(atm)
    matrix=(engine/'VegProofDoubles.cs').read_text().split('    public struct RenderParams')[0]+'}'
    matrix=matrix.replace('public Vector3 MultiplyPoint3x4','''public Matrix4x4 inverse=>this;
        public Matrix4x4 transpose=>this;
        public Vector3 MultiplyVector(Vector3 v){
            // Inverse transpose of the orthogonal (rotation * diagonal scale) frames used here.
            var x=new Vector3(m00,m10,m20);var y=new Vector3(m01,m11,m21);var z=new Vector3(m02,m12,m22);
            return x*(v.x/x.sqrMagnitude)+y*(v.y/y.sqrMagnitude)+z*(v.z/z.sqrMagnitude);
        }
        public Vector3 MultiplyPoint3x4''')
    (d/'Matrix.cs').write_text(matrix)
    # Capture the generated cubemap and etched normal from the same C# loops.
    sky=(rail/'Stock/EdRig301.cs').read_text()
    cube=sky[sky.index('for(int side=0;side<6;side++){'):sky.index('            sky.Apply(')]
    cube=cube.replace('sky.SetPixels(pixels,(CubemapFace)side);','foreach(var c in pixels){f.Write(c.r);f.Write(c.g);f.Write(c.b);}')
    rough=sky[sky.index('var buf=new Color32[128*128]'):sky.index('            normal.SetPixels32(buf);')]
    rough=rough.replace('Color32[128*128]','Color[128*128]')
    (d/'Cube.cs').write_text('''using UnityEngine;
        static class EdMap {
            public static void Dump(System.IO.BinaryWriter f){'''+cube+rough+'''
                foreach(var c in buf){f.Write(c.r);f.Write(c.g);f.Write(c.b);}
            }
        }''')
    refs=['-r:'+str(p) for p in sdk.glob('packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll')]
    subprocess.run([exe,next(sdk.glob('sdk/8.*/Roslyn/bincore/csc.dll')),'-nologo','-nostdlib+','-warnaserror+',
        '-nowarn:0414,0649','-target:exe','-main:RailSim.Frame','-out:Frame.dll','-langversion:9','-define:UNITY_ANDROID','-optimize+',
        *refs,*sources,*d.glob('*.cs')],check=True,cwd=d)
    (d/'Frame.runtimeconfig.json').write_text('{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}')
    subprocess.run([exe,'Frame.dll',rail/'World/Resources',out],check=True,cwd=d)
