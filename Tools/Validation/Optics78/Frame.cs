using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace RailSim
{
    // Not on the test stretch. Keep the dependency boundaries explicit.
    static class Tunnel49 {
        public const int DepotIn=-480,DepotOut=-380;
        public static bool Clear(float d,float x,float r)=>true;
        public static bool Inside(int d)=>false;
        public static void Support(SceneryMesh m,TrackPose p,float x)=>throw new InvalidOperationException();
    }
    static class RailWorld {public const float Side37=-4.64f;}
    static class CapeTerminal {public const int Start=CapePlan.End-186,End=CapePlan.End+21;}
    partial class BeamProbe
    {
        // Call the production fleet bridge for each family and duty direction.
        sealed class Host {
            public bool Ed,Twin58,Chs,Ermak,RearDuty38,Diesel,Reverse,Return39;
        }
        sealed class Bodies {
            public Transform Body=new GameObject("A").transform;
            public Transform RearBody=new GameObject("B").transform;
            public Transform LitEnd(bool b)=>b?RearBody:Body;
            public Transform CoachBody(int i)=>Body;
        }
        sealed class Twin {
            public Bodies sections;
            public Transform Body(bool rear)=>sections.LitEnd(rear);
        }
        readonly Host Run=new Host();
        readonly Bodies unit301=new Bodies();
        Bodies tem=>unit301;
        Bodies head=>unit301;
        Bodies old=>unit301;
        readonly Twin ten58=new Twin();
        bool IsFreight;
        public void Test(string output){
            ten58.sections=unit301;
            var lamps=new SceneLamps();
            var route=new RailRoute();
            foreach(string family in new[]{"ED","VL10","Ermak","CHS","TEM","VL85","EP20"})
            foreach(bool back in new[]{false,true}){
                Run.Ed=family=="ED";Run.Chs=family=="CHS";Run.Ermak=family=="Ermak";
                Run.Twin58=family=="VL10"||Run.Chs||Run.Ermak;
                Run.Diesel=family=="TEM";IsFreight=family=="VL85";
                Run.RearDuty38=Run.Reverse=Run.Return39=back;
                unit301.Body.position=new Vector3(0,0,220);
                unit301.RearBody.position=new Vector3(0,0,198);
                unit301.RearBody.rotation=IsFreight?Quaternion.identity:Quaternion.Euler(0,180,0);
                var frame=BeamFrame39();
                lamps.Apply(route,PlatformStop.None,Vector3.zero,default,frame);
                var origin=Shader.G["_NLHeadOrigin"];var dir=Shader.G["_NLHeadDir"];
                var centre=back&&(Run.Ed||Run.Twin58||IsFreight)?unit301.RearBody:unit301.Body;
                float dz=origin.z-centre.position.z;
                if(dir.z*(back?-1:1)<.99f||dir.y>=0||Math.Abs(frame.Direction.magnitude-1)>.0001f||
                   dz*dir.z<7||dir.w>0 && Math.Abs(2*Math.Abs(dz)-dir.w)>.001f ||Frame.NewProtocol&&dir.w<=0)
                    throw new InvalidOperationException(family+" beam reversed/misaligned");
                if((Run.Ed||family=="VL10")&&!back){
                    using var f=new BinaryWriter(File.Create(Path.Combine(output,Run.Ed?"beam.bin":"beam-vl10.bin")));
                    foreach(var v in new[]{origin,dir}){f.Write(v.x);f.Write(v.y);f.Write(v.z);f.Write(v.w);}
                }
            }
            Console.WriteLine("PASS 7 fleet families × 2 active lens directions");
        }
    }
    partial class GraphicsProbe
    {
        sealed class Scene {
            public bool Latest;
            public void UpdateView(float s,bool ultra,bool red){Latest=ultra;}
        }
        sealed class Trip {public float Position;public bool Red;}
        enum ScreenMode {Running,Paused}
        readonly Trip Run=new Trip();
        readonly Scene world=new Scene();
        readonly PerformanceMeter meter=new PerformanceMeter();
        readonly LoadGovernor governor=new LoadGovernor();
        bool enabled=true;
        ScreenMode Page=ScreenMode.Paused;
        readonly bool Adaptive;
        int saves;
        int FrameCap=60;
        enum FleetPage35 {Driving,Pause}
        sealed class FleetStub {public FleetPage35 Page;}
        readonly FleetStub fleet35;
        bool unfocused,suspended;
        sealed class MobileDisplay {
            public int BatteryTenths=370,request;
            internal sealed class View { public double ActiveHz=120;public int ThermalStatus; }
            internal readonly View State=new View();
            public void Poll(){}
            public void Apply(int target,int rate){request=target;}
        }
        void ObserveDisplay65(){}
        bool Ultra;
        double displayHz,nextDisplayPoll;
        double ReportedCadence34()=>120;
        void SaveNow(){saves++;}
        void ClearLive34(){}
        readonly Daylight sky=new GameObject("Graphics").AddComponent<Daylight>();
        public void Test(){
            sky.Initialize(new GameObject("Camera").AddComponent<Camera>());
            void Expect(bool ultra,int samples,float detail){
                if(Ultra!=ultra||world.Latest!=ultra||PlayerPrefs.GetInt("Ultra",-1)!=(ultra?1:0)||
                   sky.Samples67!=samples||Frame.NewProtocol&&Shader.GlobalFloats39["_NLSurface78"]!=detail)
                    throw new InvalidOperationException("menu quality sequence");
            }
            ToggleQuality();Expect(true,4,1);
            ToggleEco63();Expect(true,4,.5f);
            ToggleEco63();Expect(true,4,1);
            var heat=new HeatControl64();
            heat.Select(HeatControl64.Balanced);heat.Sample(0,0,390);
            sky.ThermalAA67(heat.LightAA);Expect(true,2,.5f);
            ToggleQuality();Expect(false,2,0);
            ToggleQuality();Expect(true,2,.5f);
            sky.Apply(true,2);Expect(true,2,0);
            for(int i=1;i<=16;i++)heat.Sample(0,3*i,375);
            sky.ThermalAA67(heat.LightAA);Expect(true,4,0);
            sky.Apply(true);Expect(true,4,1);
            if(saves!=3)throw new InvalidOperationException("pause save");
            CycleFrameCap();CycleFrameCap();
            if(FrameCap!=120||PlayerPrefs.GetInt("TargetFps",-1)!=120||saves!=5)
                throw new InvalidOperationException("90/120 settings not saved");
            Page=ScreenMode.Running;
            ChooseHeat64(HeatControl64.Balanced);
            void Cadence(int expected,bool driving=true){
                Time.realtimeSinceStartup+=3;
                Energy61(driving);
                if(screenRequest34.request!=expected||Application.targetFrameRate!=expected||
                   PlayerPrefs.GetInt("TargetFps",-1)!=120)throw new InvalidOperationException("thermal request "+expected);
            }
            Cadence(120);
            screenRequest34.State.ThermalStatus=3;Cadence(90);
            screenRequest34.State.ThermalStatus=4;Cadence(30);
            screenRequest34.State.ThermalStatus=0;
            for(int i=0;i<15;i++)Cadence(30);
            Cadence(120);
            if(Frame.NewProtocol){
                enabled=false; // map editor owns the display
                Cadence(30,false);Cadence(120,true);
                enabled=true;
            }
            Console.WriteLine("PASS actual CycleFrameCap and Energy61: 120 preference, thermal 90/30, recovery after 45 s, saved target unchanged");
            Console.WriteLine("PASS graphics menu Ultra, Eco, pause preferences, battery AA and pressure recovery");
        }
    }
    static class Frame
    {
        internal static bool NewProtocol;
        static void Verify(bool ok,string detail){
            if(!ok)throw new InvalidOperationException(detail);
        }
        static void V(BinaryWriter f,Vector3 p){f.Write(p.x);f.Write(p.y);f.Write(p.z);}
        static void C(BinaryWriter f,Color c){f.Write(c.r);f.Write(c.g);f.Write(c.b);}
        static float Param(string k)=>Shader.GlobalFloats39.TryGetValue(k,out float x)?x:0;
        static void Scenery(string output)
        {
            var route=new RailRoute();
            using var veg=new VegAsset();
            using var f=new BinaryWriter(File.Create(Path.Combine(output,"land.bin")));
            for(int i=0;i<8;i++)for(int l=0;l<3;l++){
                var part=veg.Meshes[i,l];
                f.Write(part.positions.Length);f.Write(part.triangles.Length);
                for(int j=0;j<part.positions.Length;j++){
                    V(f,part.positions[j]);V(f,part.normals[j]);
                    var c=part.colors[j];f.Write(c.r);f.Write(c.g);f.Write(c.b);f.Write(c.a);
                    f.Write(part.uv[j].x);f.Write(part.uv[j].y);
                }
                foreach(int j in part.triangles)f.Write(j);
            }
            var land=new SceneryMesh(new List<Mesh>());
            int count=0;
            foreach(int start in new[]{-350,1950})
            for(int d=start;d<start+1300;d+=100){
                Countryside.Section(land,route,d,dressed:true,replaceTrees:true);
                if(d==150||d==250||d==2450){
                    TrackVerge29.Shoulder(land,route,d);
                    TrackVerge29.Section(land,route,d,null,null);
                }
                if(start>0&&d>=2250&&d<2750)TrackWorks.Line(land,route,d);
                var rays=VegPlan.SightRays(route,d);
                foreach(var p in VegPlan.Build(d)){
                    if(!VegPlan.Clear(p.D,p.X,p.Shrub,JourneyId.Clear)||!VegPlan.FootprintClear(p,JourneyId.Clear))continue;
                    var bottom=Countryside.Surface(route,p.X,p.D)-Vector3.up*(p.Shrub?.035f:.18f);
                    if(!VegPlan.Dry(route,p)||!VegPlan.SightSafe(p,bottom,rays))continue;
                    float r=p.Height*p.Width;
                    f.Write(p.Species);
                    Matrix4x4.TRS(bottom,Quaternion.Euler(0,p.Yaw,0),new Vector3(r,p.Height,r)).Write(f);
                    count++;
                }
            }
            f.Write(-1);
            var scene=land.Take61("line");
            f.Write(scene.positions.Length);f.Write(scene.triangles.Length);
            for(int i=0;i<scene.positions.Length;i++){
                V(f,scene.positions[i]);V(f,scene.normals[i]);
                var c=scene.colors[i];f.Write(c.r);f.Write(c.g);f.Write(c.b);f.Write(c.a);
            }
            foreach(int j in scene.triangles)f.Write(j);
            Vector3 At(float s,float x,float y){var q=route.At(s);return q.Position+q.Rotation*new Vector3(x,y,0);}
            V(f,At(2459,16,2.4f));V(f,At(2488,40,.22f));
            Console.WriteLine($"PASS landscape {scene.triangles.Length/3} triangles, {count} vegetation transforms");
        }
        static void Ground(string output,bool forest,bool far)
        {
            var route=new RailRoute();
            var m=new SceneryMesh(new List<Mesh>()){lowWire61=far};
            for(int d=100;d<700;d+=100){
                TrackWorks.Line(m,route,d,false,true,forest);
                if(d<=200&&!forest&&!far)TrackWorks.CloseDetails(m,route,d);
            }
            var part=m.Take61("Track");
            Verify(part.triangles.All(i=>i>=0 && i<part.positions.Length),"indices");
            using var f=new BinaryWriter(File.Create(Path.Combine(output,"rail.bin")));
            f.Write(part.positions.Length);f.Write(part.triangles.Length);
            for(int i=0;i<part.positions.Length;i++){
                V(f,part.positions[i]);V(f,part.normals[i]);var p=part.colors[i];
                f.Write(p.r);f.Write(p.g);f.Write(p.b);f.Write(p.a);
            }
            foreach(int i in part.triangles)f.Write(i);
            bool encoded=part.colors.Any(c=>c.a==103);
            Verify(encoded==NewProtocol,"mesh/shader version mismatch");
            if(encoded)
            {
                Verify(part.colors.Count(p=>p.a==53)==(forest?175:160)*4*6,"pitch");
                Verify(part.colors.Count(p=>p.a==154)==2*50*4*6,"crowns");
                Verify(part.colors.Count(p=>p.a==4)==2*50*4*5*6,"webs and feet");
                int step=forest?35:32;int beds=0;
                for(int i=0;i<part.colors.Length;i++)if(part.colors[i].a==103){
                    Verify(part.colors[i].g==(beds%50)*step%10&&part.colors[i+1].g==part.colors[i].g+step,"joint");
                    beds++;i+=3;
                }
                Verify(beds==300,"bed count");
            }
            Console.WriteLine($"PASS track forest={forest} far={far}: {part.positions.Length} vertices {part.triangles.Length/3} triangles, encoded={encoded}");
        }
        static void Atmos(string output,string name,DayPart hour,WeatherKind sky,Season season,bool ultra=true,int pressure=0)
        {
            Shader.GlobalFloats39.Clear();
            Shader.texture=null;
            var camera=new GameObject("Camera").AddComponent<Camera>();
            var day=new GameObject("Light").AddComponent<Daylight>();
            day.Initialize(camera);
            day.Apply(ultra,pressure);
            if(!ultra||pressure>=2)Verify(!Shader.texture,"lean start loaded detail map");
            var choice=new WeatherChoice{Sky=sky,Hour=hour};
            var frame=Atmosphere.Target(choice);
            day.SeasonLight(season,new RailClimate(season,choice,frame),.1f);
            day.Weather(frame,choice,220);
            using var f=new BinaryWriter(File.Create(Path.Combine(output,name+".bin")));
            var sun=RenderSettings.sun;
            V(f,-sun.transform.forward);C(f,sun.color);f.Write(sun.intensity);f.Write(sun.shadowStrength);
            C(f,RenderSettings.fogColor);C(f,RenderSettings.ambientSkyColor);C(f,RenderSettings.ambientEquatorColor);
            C(f,RenderSettings.ambientGroundColor);f.Write(RenderSettings.fogStartDistance);f.Write(RenderSettings.fogEndDistance);
            f.Write(frame.Wet);f.Write(frame.LampPower(choice.Stations));f.Write(.18f+1.23f*frame.Darkness+.27f*frame.Rain);
            f.Write(8f);
            foreach(string k in new[]{"_NLSeason","_NLAtmo"}){
                var p=Shader.G[k];f.Write(p.x);f.Write(p.y);f.Write(p.z);f.Write(p.w);
            }
            foreach(string k in new[]{"_NLSnowCover","_NLFogDensity","_NLUltraLighting","_NLSurface78"})f.Write(Param(k));
            var pipeline=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
            foreach(bool quality in new[]{true,false,true}){
                foreach(int p in new[]{0,1,2,1,0}){
                    day.Apply(quality,p);
                    Verify(pipeline.shadowCascadeCount==(quality?2:1),"cascades");
                    Verify(pipeline.mainLightShadowmapResolution==(quality?2048:1024),"shadow atlas");
                    Verify(pipeline.msaaSampleCount==(quality?4:2),"MSAA");
                    Verify(sun.shadows==(p==2?LightShadows.Hard:LightShadows.Soft),"pressure");
                    if(NewProtocol){
                        Verify(Shader.GlobalFloats39.ContainsKey("_NLSurface78"),"missing detail quality");
                        Verify(!quality||pipeline.cascade2Split==.205f,"cascade split");
                        Verify(pipeline.shadowDepthBias==(quality?.38f:.52f),"depth bias");
                        Verify(pipeline.shadowNormalBias==(quality?.31f:.48f),"normal bias");
                        float expected=quality?(p==0?1f:p==1?.5f:0):0;
                        Verify(Param("_NLSurface78")==expected,"detail pressure gate");
                        Verify(expected==0 || Shader.texture?.name=="Patina78","texture binding");
                    }
                }
            }
        }
        public static void Main(string[] args)
        {
            Resources.Directory=args[0];
            var d=args[1];
            NewProtocol=File.Exists(Path.Combine(args[0],"NorthSurface78.hlsl"));
            new GraphicsProbe().Test();
            new BeamProbe().Test(d);
            Scenery(d);
            using(var f=new BinaryWriter(File.Create(Path.Combine(d,"environment.bin"))))EdMap.Dump(f);
            using(var f=new BinaryWriter(File.Create(Path.Combine(d,"keys.bin")))){
                foreach(var k in Ed301.Keys){
                    f.Write((float)k.Mesh);f.Write(k.X);f.Write(k.Y);f.Write(k.Z);
                }
            }
            foreach(bool forest in new[]{true,false})foreach(bool low in new[]{true,false})Ground(d,forest,low);
            Atmos(d,"day",DayPart.Day,WeatherKind.Clear,Season.Summer);
            Atmos(d,"rain",DayPart.Day,WeatherKind.Rain,Season.Autumn);
            Atmos(d,"night",DayPart.Night,WeatherKind.Clear,Season.Summer);
            Atmos(d,"snow",DayPart.Day,WeatherKind.Snow,Season.Winter);
            Atmos(d,"dusk",DayPart.Dusk,WeatherKind.Clear,Season.Autumn);
            Atmos(d,"spring",DayPart.Day,WeatherKind.Clear,Season.Spring);
            Atmos(d,"fog",DayPart.Day,WeatherKind.Fog,Season.Spring);
            Atmos(d,"lean",DayPart.Day,WeatherKind.Clear,Season.Summer,false);
            Atmos(d,"warm",DayPart.Day,WeatherKind.Clear,Season.Summer,true,1);
            Atmos(d,"hot",DayPart.Day,WeatherKind.Clear,Season.Summer,true,2);
            Console.WriteLine("PASS 10 lighting states × 15 dynamic quality changes");
            if(NewProtocol){
                Resources.NoPatina=true;
                Shader.texture=null;
                var day=new GameObject("Light").AddComponent<Daylight>();
                day.Initialize(new GameObject("Camera").AddComponent<Camera>());
                day.Apply(true);
                Verify(!Shader.texture && Param("_NLSurface78")==0,"missing texture fallback");
                Console.WriteLine("PASS missing map fallback");
            }
        }
    }
}
namespace UnityEngine.Rendering{public enum LightProbeUsage{Off}}
