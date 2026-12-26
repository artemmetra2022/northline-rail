using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace RailSim
{
    internal static class CabFrames30
    {
        static void V(BinaryWriter f,Vector3 p){f.Write(p.x);f.Write(p.y);f.Write(p.z);}
        static void V4(BinaryWriter f,Vector4 p){f.Write(p.x);f.Write(p.y);f.Write(p.z);f.Write(p.w);}
        static void C(BinaryWriter f,Color p){f.Write(p.r);f.Write(p.g);f.Write(p.b);f.Write(p.a);}
        static object Field(object obj,string field)=>obj?.GetType().GetField(field)?.GetValue(obj);
        static string ResourceName(object obj)=>Field(obj,"name") as string??"";
        static string ShaderName(Material m)=>ResourceName(Field(m,"shader"));
        static Type CaptureType=>typeof(CabFrames30).Assembly.GetTypes().FirstOrDefault(t=>t.Name=="SceneryInstances29");
        static System.Reflection.MethodInfo Capture(string name)=>CaptureType?.GetMethod(name,System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);
        static IEnumerable<Transform> Tree(Transform t){yield return t;foreach(var c in t.children)foreach(var x in Tree(c))yield return x;}
        public static int Main(string[] args){if(args.Length!=2)return 2;Run(new RailRoute(),args[0],args[1]);return 0;}
        static string WorldPath(Transform t)=>t.parent==null?t.gameObject.name:WorldPath(t.parent)+"/"+t.gameObject.name;
        
        internal static void Run(RailRoute rail,string project,string outputDirectory)
        {
            Directory.CreateDirectory(outputDirectory);
            Resources.Directory=Path.Combine(project,"Assets/Rail/World/Resources");
            var world=new GameObject("Scenery proof").AddComponent<RailWorld>();world.Initialize(rail);
            var daylight=new GameObject("Scenery daylight").AddComponent<Daylight>();
            var camera=new GameObject("Scenery camera").AddComponent<Camera>();daylight.Initialize(camera);daylight.Apply(true);
            var rainRoot=new GameObject("Rain proof");
            var cab=new GameObject("Cab proof").AddComponent<DriverCab>();cab.Initialize();
            var effects=new WeatherEffects(rainRoot.transform,cab.transform,rail);
            void Scene(string name,float metres,int mode,JourneyId journey,WeatherKind sky,DayPart day,float speed,float power,float brake,float phase,bool light)
            {
                if(Environment.GetEnvironmentVariable("NORTHLINE_CAB_ONLY") is string only && name!=only)return;
                var pose=rail.At(metres);float sway=.006f*Mathf.Clamp01(speed/55);
                var offset=new Vector3(.75f+sway*Mathf.Sin(metres*.43f),3.59f+sway*Mathf.Cos(metres*.61f),9.35f);
                var position=pose.Position+pose.Rotation*offset;
                cab.transform.SetPositionAndRotation(position,pose.Rotation);
                // modes 0 and 1 are production default cab / desk cameras; 2 and 3 are close inspection cameras.
                var head=mode==0?Vector3.zero:mode==1?new Vector3(.18f,.14f,-.07f):mode==2?new Vector3(.31f,-.09f,.16f):mode==4?new Vector3(-.02f,.10f,-.20f):mode==5?new Vector3(-.09f,.025f,-.075f):new Vector3(-.03f,.12f,-.02f);
                float pitch=mode==0?8:mode==1?32:mode==2?20:mode==4?27:mode==5?23:52;float yaw=mode==1?-14:mode==2?4:mode==3?-8:mode==4?-5:mode==5?-7:0;
                float fov=mode==0?60:mode==1?70:mode==2?43:mode==4?70:mode==5?52:48;
                var eye=position+pose.Rotation*head;
                var target=eye+pose.Rotation*Quaternion.Euler(pitch,yaw,0)*Vector3.forward;
                camera.transform.position=eye;camera.transform.rotation=Quaternion.LookRotation(target-eye);
                Time.unscaledTime=200f;
                world.SelectService(journey);
                // Repeated production updates settle the ordinary streamed geometry.
                for(int i=0;i<32;i++){
                    Time.unscaledTime=200f+i/30f;
                    world.UpdateView(metres,true,false);
                    Capture("Reset")?.Invoke(null,null);
                    world.GetType().GetMethod("UpdateEnvironment")?.Invoke(world,new object[]{metres,eye,true,0});
                }
                var atmosphere=new Atmosphere();atmosphere.Set(new WeatherChoice{Sky=sky,Hour=day,CabOn=light},true);
                atmosphere.Step(8,8,0,false);daylight.Weather(atmosphere.Frame,atmosphere.Choice,metres);
                var trip=new Trip(journey);
                atmosphere.Step(.25f,.25f,Math.Max(0,phase-.25f*GlassKinematics.Rate),sky==WeatherKind.Rain);
                var state=trip.Snapshot();state.Position=metres;state.Speed=speed/3.6f;state.Power=power;state.Brake=brake;state.Cylinder=brake*.75f;
                state.OriginServed=true;state.MidServed=true;state.MidArrival=114;state.MidDeparture=129;state.Elapsed=165;state.Peak=Math.Max(70,speed);
                if(!Trip.TryRestore(state,out trip))throw new InvalidOperationException("Invalid cab frame trip");
                trip.NextTarget(out float targetDistance,out int targetLimit);
                // Both release generations share the nine original fields, while candidate may offer additional readouts.
                var set=typeof(DriverCab).GetMethods().Where(m=>m.Name=="SetInstruments").OrderByDescending(m=>m.GetParameters().Length).First();
                object[] values={trip.Kmh,trip.Power,trip.Brake,trip.Direction,trip.Limit,trip.Emergency,trip.ToGoal,trip.NextAspect,trip.Cylinder,trip.Doors,day==DayPart.Night,targetDistance,targetLimit};
                set.Invoke(cab,values.Take(set.GetParameters().Length).ToArray());
                cab.SetLighting(light,true);cab.RestoreWipers(sky==WeatherKind.Rain,phase);cab.AdvancePanel(trip,0);
                effects.Present(atmosphere,trip,metres,eye,true,true,205+mode);
                // Supplemental data retains Cab portal, actual text size and world axes; not a composited panel.
                using(var extra=new BinaryWriter(File.Create(Path.Combine(outputDirectory,name+".cab")))){
                    V(extra,position);extra.Write(.052f);
                    var lnodes=Tree(cab.transform).Where(t=>t.gameObject.activeInHierarchy && t.GetComponent<Light>()?.enabled==true).ToArray();
                    extra.Write(lnodes.Length);foreach(var ln in lnodes){var l=ln.GetComponent<Light>();V(extra,ln.position);C(extra,l.color);extra.Write(l.intensity);extra.Write(l.range);}
                    var texts=Tree(cab.transform).Where(t=>t.gameObject.activeInHierarchy&&t.GetComponent<UnityEngine.UI.Text>()!=null).ToArray();
                    extra.Write(texts.Length);
                    foreach(var t in texts){var label=t.GetComponent<UnityEngine.UI.Text>();var r=label.rectTransform;
                        if(label.font!=Art.Font)throw new InvalidOperationException("Unexpected cab font");extra.Write(label.text);extra.Write("PTS");extra.Write(label.fontSize);extra.Write((int)label.alignment);C(extra,label.color);V(extra,t.position);
                        V(extra,(t.TransformPoint(Vector3.right*1000f)-t.position)/1000f);V(extra,(t.TransformPoint(Vector3.up*1000f)-t.position)/1000f);extra.Write(r.sizeDelta.x);extra.Write(r.sizeDelta.y);}
                    var pane=Tree(cab.transform).FirstOrDefault(t=>t.gameObject.activeInHierarchy&&t.gameObject.name.StartsWith("Windshield water"));
                    var wipe=pane?.GetComponent<MeshRenderer>()?.sharedMaterial?.mainTexture;
                    var px=wipe?.pixels;extra.Write(px?.Length??0);if(px!=null){extra.Write(wipe.width);extra.Write(wipe.height);foreach(var p in px)extra.Write(p.r);}
                }
                using(var f=new BinaryWriter(File.Create(Path.Combine(outputDirectory,name+".bin"))))
                {
                    f.Write(0x394C4E43);f.Write(name);f.Write(metres);f.Write(fov);V(f,eye);V(f,target);
                    V(f,-RenderSettings.sun.transform.forward);C(f,RenderSettings.sun.color);f.Write(RenderSettings.sun.intensity);f.Write(RenderSettings.sun.shadowStrength);
                    C(f,RenderSettings.fogColor);C(f,RenderSettings.ambientSkyColor);C(f,RenderSettings.ambientEquatorColor);C(f,RenderSettings.ambientGroundColor);f.Write(RenderSettings.fogStartDistance);f.Write(RenderSettings.fogEndDistance);
                    f.Write(Shader.G.Count);foreach(var p in Shader.G.OrderBy(x=>x.Key)){f.Write(p.Key);V4(f,p.Value);}
                    var nodes=Tree(world.transform).Concat(Tree(rainRoot.transform)).Concat(Tree(cab.transform)).Where(t=>t.gameObject.activeInHierarchy).ToArray();
                    var surfaces=nodes.Where(t=>t.GetComponent<MeshRenderer>()?.enabled==true&&t.GetComponent<MeshFilter>()?.sharedMesh?.positions?.Length>0)
                        .SelectMany(t=> {var r=t.GetComponent<MeshRenderer>();var m=t.GetComponent<MeshFilter>().sharedMesh;return r.sharedMaterials?.Length>0&&m.submeshes.Count==r.sharedMaterials.Length ? Enumerable.Range(0,r.sharedMaterials.Length).Select(i=>(node:t,material:r.sharedMaterials[i],tri:m.submeshes[i])) : new[]{(node:t,material:r.sharedMaterial,tri:m.triangles)};}).ToArray();
                    f.Write(surfaces.Length);int count=0;
                    foreach(var entry in surfaces)
                    {
                        var t=entry.node;var r=t.GetComponent<MeshRenderer>();var m=t.GetComponent<MeshFilter>().sharedMesh;var mat=entry.material;
                        f.Write(WorldPath(t));f.Write(m.name??"");f.Write(mat?.name??"");f.Write(WorldPath(t).StartsWith("Cab proof/")&&!t.gameObject.name.StartsWith("Windshield water")?"CabLit30":ShaderName(mat));f.Write(r.receiveShadows);f.Write(r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.Off);
                        C(f,mat?.color??Color.white);C(f,mat?.emission??Color.black);
                        var vec=mat?.vec??new Dictionary<string,Vector4>();f.Write(vec.Count);foreach(var p in vec){f.Write(p.Key);V4(f,p.Value);}
                        var nums=mat?.numbers??new Dictionary<string,float>();f.Write(nums.Count);foreach(var p in nums){f.Write(p.Key);f.Write(p.Value);}
                        var tex=mat?.tex??new Dictionary<string,Texture2D>();f.Write(tex.Count);foreach(var p in tex){f.Write(p.Key);f.Write(ResourceName(p.Value));}
                        var a=t.TransformPoint(Vector3.right)-t.position;var b=t.TransformPoint(Vector3.up)-t.position;var c=t.TransformPoint(Vector3.forward)-t.position;
                        var nA=Vector3.Cross(b,c);var nB=Vector3.Cross(c,a);var nC=Vector3.Cross(a,b);
                        f.Write(m.positions.Length);f.Write(entry.tri.Length);count+=entry.tri.Length/3;
                        for(int i=0;i<m.positions.Length;i++)
                        {
                            V(f,t.TransformPoint(m.positions[i]));
                            var n=m.normals.Length==m.positions.Length?m.normals[i]:Vector3.up;
                            V(f,(nA*n.x+nB*n.y+nC*n.z).normalized);
                            var col=m.colors.Length==m.positions.Length?m.colors[i]:new Color32(255,255,255,255);
                            f.Write(col.r);f.Write(col.g);f.Write(col.b);f.Write(col.a);
                            var uv=m.uv!=null&&m.uv.Length==m.positions.Length?m.uv[i]:new Vector2();f.Write(uv.x);f.Write(uv.y);
                            var uv2=m.uv2!=null&&m.uv2.Length==m.positions.Length?m.uv2[i]:new Vector2();f.Write(uv2.x);f.Write(uv2.y);
                        }
                        foreach(int j in entry.tri)f.Write(j);
                    }
                    var labels=nodes.Where(t=>t.GetComponent<TextMesh>()!=null).ToArray();f.Write(labels.Length);
                    foreach(var t in labels){var label=t.GetComponent<TextMesh>();f.Write(label.text);f.Write(label.characterSize);C(f,label.color);V(f,t.position);V(f,t.TransformPoint(Vector3.right)-t.position);V(f,t.TransformPoint(Vector3.up)-t.position);}
                    var writeInstances=Capture("Write");if(writeInstances==null)f.Write(0);else writeInstances.Invoke(null,new object[]{f});
                    Console.WriteLine($"CAB30 {name} {surfaces.Length} active objects, {count} triangles; day={day} weather={sky} eye={eye.x:F3},{eye.y:F3},{eye.z:F3} fov={fov:F0} speed={trip.Kmh:F1} limit={trip.Limit} power={trip.Power:F2} brake={trip.Brake:F2} cylinder={trip.Cylinder:F3} target={targetDistance:F0}/{targetLimit} signal={trip.NextAspect} doors={trip.Doors} wipe={cab.WiperSweep:F2}");
                }
            }
            Scene("01-day-forward",1900,0,JourneyId.Local703,WeatherKind.Clear,DayPart.Day,64,.72f,.0f,0,false);
            Scene("02-day-desk",1900,1,JourneyId.Local703,WeatherKind.Clear,DayPart.Day,64,.72f,.0f,0,false);
            Scene("03-rain-forward",1900,0,JourneyId.Local703,WeatherKind.Rain,DayPart.Day,41,.0f,.65f,.38f,false);
            Scene("04-rain-desk",1900,1,JourneyId.Local703,WeatherKind.Rain,DayPart.Day,41,.0f,.65f,.38f,false);
            Scene("05-night-forward",1900,0,JourneyId.Local703,WeatherKind.Clear,DayPart.Night,54,.43f,.0f,0,true);
            Scene("06-night-desk",1900,1,JourneyId.Local703,WeatherKind.Clear,DayPart.Night,54,.43f,.0f,0,true);
            Scene("07-day-detail",1900,2,JourneyId.Local703,WeatherKind.Clear,DayPart.Day,64,.72f,.0f,0,false);
            Scene("08-power-lever-detail",1900,3,JourneyId.Local703,WeatherKind.Clear,DayPart.Day,64,.72f,.0f,0,false);
            Scene("09-brake-lever-detail",1900,3,JourneyId.Local703,WeatherKind.Clear,DayPart.Day,41,.0f,.65f,0,false);
            Scene("10-new-centre-reference",1900,4,JourneyId.Local703,WeatherKind.Clear,DayPart.Day,64,.72f,.0f,0,false);
            Scene("11-instrument-read-reference",1900,5,JourneyId.Local703,WeatherKind.Clear,DayPart.Day,64,.72f,.0f,0,false);
            effects.Dispose();
        }
    }
}

