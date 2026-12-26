using System;
using System.IO;
using System.Linq;
using UnityEngine;
namespace RailSim
{
    internal static class WeatherPresentationChecks
    {
        static void Q(bool ok,string s){if(!ok)throw new InvalidOperationException("Environment view: "+s);}
        static float Channel(Color c)=>c.r*.2126f+c.g*.7152f+c.b*.0722f;
        internal static void Run(RailRoute rail,string dump)
        {
            var top=new GameObject("Atmosphere test");var view=new GameObject("Driver view").AddComponent<Camera>();
            var sky=new GameObject("Sky").AddComponent<Daylight>();sky.Initialize(view);sky.Apply(true);
            var cab=new GameObject("Cab");var fx=new WeatherEffects(top.transform,cab.transform,rail);
            var wind=cab.transform.children.Single().gameObject;var rain=top.transform.children.Single().gameObject;
            var m=wind.GetComponent<MeshFilter>().sharedMesh;Q(m.positions.Length==8&&m.triangles.Length==12,"windshield geometry budget");
            var normal=Quaternion.Euler(-GlassKinematics.Tilt,0,0)*Vector3.forward;float biggest=0;
            for(int i=0;i<2;i++)
            {
                var origin=new Vector3(-.75f+(i==0?-.666f:.666f),-.228f,1.236f);
                for(int k=0;k<4;k++){var v=m.positions[i*4+k];biggest=Math.Max(biggest,Math.Abs(Vector3.Dot(v-origin,normal)-.012f));}
            }
            Q(biggest<.00001f,"clearing field does not lie on inclined glass");
            var a=new Atmosphere();var trip=new Trip(JourneyId.Coast705);var choice=new WeatherChoice();float pos=ServicePlan.Halt;
            var eye=rail.At(pos-48).Position+new Vector3(3,3,0);
            void Show(bool ultra,bool interior)
            {Time.unscaledTime+=.02f;sky.Weather(a.Frame,a.Choice,pos);fx.Present(a,trip,pos,eye,ultra,interior,Time.unscaledTime);}
            a.Set(choice,true);Show(true,true);Q(!wind.activeSelf&&!rain.activeSelf,"clear day draws rain");
            float dayFog=RenderSettings.fogEndDistance,daySun=RenderSettings.sun.intensity,dayLum=Channel(RenderSettings.ambientSkyColor);
            Q(Shader.G["_NLWet"].z>0 && Shader.G["_NLWet"].y==0,"default switches");
            choice.Sky=WeatherKind.Rain;choice.Hour=DayPart.Night;a.Set(choice,true);sky.Apply(false);a.Step(6,6,0,false);Show(false,true);
            var field=rain.GetComponent<MeshFilter>();var tex=wind.GetComponent<MeshRenderer>().sharedMaterial.tex["_Map"];
            Q(wind.activeSelf&&rain.activeSelf&&field.sharedMesh.triangles.Length/3==176,"standard precipitation/tiers");
            Q(RenderSettings.fogEndDistance<dayFog && RenderSettings.sun.intensity<daySun*.25f && Channel(RenderSettings.ambientSkyColor)<dayLum*.3f,"night/fog not applied");
            Q(Shader.G["_NLWet"].x>.99f && Shader.G["_NLWet"].y>.98f,"wet/auto lighting absent");
            Q(tex.width==32&&tex.height==12&&tex.pixels.All(v=>v.r==255),"wet map upload");
            float phase=0;int initialUploads=tex.updates;
            for(int i=0;i<100;i++){a.Step(.02f,.02f,phase,true);phase=GlassKinematics.PhaseAfter(phase,true,.02f);Show(false,true);}
            Q(tex.updates-initialUploads<=42&&tex.pixels.Any(v=>v.r<50)&&tex.pixels.Any(v=>v.r>240),"wiper texture or upload cap");
            Show(true,false);Q(!wind.activeSelf&&rain.activeSelf&&field.sharedMesh.triangles.Length/3==384,"exterior draws glass / missing ultra streaks");
            choice.HeadOff=true;choice.CabOn=true;choice.Stations=LampMode.Off;a.Set(choice);Show(true,true);
            Q(Shader.G["_NLWet"].z==0&&Shader.G["_NLWet"].y==0,"switch ignored");
            choice.Stations=LampMode.On;choice.HeadOff=false;a.Set(choice);Show(true,true);
            var station=rail.At(ServicePlan.Halt);foreach(var key in new[]{"_NLStationLamp0","_NLStationLamp1","_NLStationLamp2"})
            {
                var g=Shader.G[key];float d=999;for(int j=0;j<SceneLamps.Count(PlatformStop.ForestHalt);j++)
                {var off=SceneLamps.Lamp(PlatformStop.ForestHalt,j);var frame=rail.At(ServicePlan.Halt+off.z);var v=frame.Position+frame.Rotation*new Vector3(off.x,off.y,0);d=Math.Min(d,(new Vector3(g.x,g.y,g.z)-v).magnitude);}
                Q(d<.0001f,"light pool not on a real lamp");
            }
            trip=new Trip(JourneyId.Clear);Show(true,true);Q(Shader.G["_NLStationLamp0"].y<-9000,"old service gained Forest lamp");
            pos=0;eye=rail.At(0).Position;sky.Apply(true);Time.unscaledTime+=15;int probe=ReflectionProbe.Calls;Show(true,true);
            for(int i=0;i<600;i++)Show(true,true);Q(ReflectionProbe.Calls-probe==1,"continuous reflection refresh");
            if(dump!=null)
            {
                using(var b=new BinaryWriter(File.Create(dump)))
                {
                    void Vec(Vector4 v){b.Write(v.x);b.Write(v.y);b.Write(v.z);b.Write(v.w);}
                    void RGB(Color c){b.Write(c.r);b.Write(c.g);b.Write(c.b);}
                    pos=ServicePlan.Halt+.4f;eye=rail.At(pos-24).Position+new Vector3(4,3,0);trip=new Trip(JourneyId.Coast705);
                    foreach(var c in new[]{new WeatherChoice(),new WeatherChoice{Sky=WeatherKind.Cloud,Hour=DayPart.Dusk},new WeatherChoice{Sky=WeatherKind.Rain,Hour=DayPart.Night}})
                    {
                        a.Set(c,true);Show(true,true);Vec(Shader.G["_NLAtmo"]);Vec(Shader.G["_NLWet"]);Vec(Shader.G["_NLHeadOrigin"]);Vec(Shader.G["_NLHeadDir"]);
                        foreach(var k in new[]{"_NLStationLamp0","_NLStationLamp1","_NLStationLamp2"})Vec(Shader.G[k]);
                        RGB(RenderSettings.fogColor);RGB(RenderSettings.ambientSkyColor);RGB(RenderSettings.ambientEquatorColor);RGB(RenderSettings.sun.color);
                        Vec(-RenderSettings.sun.transform.forward);b.Write(RenderSettings.sun.intensity);b.Write(RenderSettings.fogStartDistance);b.Write(RenderSettings.fogEndDistance);
                    }
                    var aw=new Atmosphere();aw.Set(new WeatherChoice{Sky=WeatherKind.Rain,Hour=DayPart.Night},true);aw.Step(7,7,0,false);
                    for(int i=0;i<2;i++){if(i==1){float ph=0;for(int k=0;k<33;k++){aw.Step(.02f,.02f,ph,true);ph=GlassKinematics.PhaseAfter(ph,true,.02f);}}
                        for(int y=0;y<GlassKinematics.Rows;y++)for(int x=0;x<GlassKinematics.Cols;x++)b.Write(aw.Glass.Cell(x,y));}
                }
            }
            fx.Dispose();Console.WriteLine($"PASS: actual Daylight, SceneLamps and WeatherEffects C#: 2 raked panes / 4 triangles, standard/ultra 88/192 pooled rain streaks; {tex.updates-initialUploads} glass uploads during 100 wipe frames + endpoint checks; working auto/on/off, no lamps at legacy Forest, one deferred probe capture.");
        }
    }
}
