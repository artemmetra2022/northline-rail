using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace RailSim
{
    internal static class SceneryFrames29
    {
        static void V(BinaryWriter f,Vector3 p){f.Write(p.x);f.Write(p.y);f.Write(p.z);}
        static void V4(BinaryWriter f,Vector4 p){f.Write(p.x);f.Write(p.y);f.Write(p.z);f.Write(p.w);}
        static void C(BinaryWriter f,Color p){f.Write(p.r);f.Write(p.g);f.Write(p.b);f.Write(p.a);}
        static object Field(object obj,string field)=>obj?.GetType().GetField(field)?.GetValue(obj);
        static string ResourceName(object obj)=>Field(obj,"name") as string??"";
        static string ShaderName(Material m)=>ResourceName(Field(m,"shader"));
        static Type CaptureType=>typeof(SceneryFrames29).Assembly.GetTypes().FirstOrDefault(t=>t.Name=="SceneryInstances29");
        static System.Reflection.MethodInfo Capture(string name)=>CaptureType?.GetMethod(name,System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);
        static string WorldPath(Transform t)=>t.parent==null?t.gameObject.name:WorldPath(t.parent)+"/"+t.gameObject.name;
        static Vector3 Point(RailRoute rail,float s,float x,float y){var p=rail.At(s);return p.Position+p.Rotation*new Vector3(x,y,0);}
        internal static void Run(RailRoute rail,string project,string outputDirectory)
        {
            Directory.CreateDirectory(outputDirectory);
            Resources.Directory=Path.Combine(project,"Assets/Rail/World/Resources");
            var world=new GameObject("Scenery proof").AddComponent<RailWorld>();world.Initialize(rail);
            var daylight=new GameObject("Scenery daylight").AddComponent<Daylight>();
            var camera=new GameObject("Scenery camera").AddComponent<Camera>();daylight.Initialize(camera);daylight.Apply(true);
            var rainRoot=new GameObject("Rain proof");
            var effects=new WeatherEffects(rainRoot.transform,new GameObject("Cab proof").transform,rail);
            void Scene(string name,float metres,float es,float ex,float ey,float ts,float tx,float ty,float fov,JourneyId journey,WeatherKind sky,DayPart day)
            {
                var eye=Point(rail,es,ex,ey);var target=Point(rail,ts,tx,ty);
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
                var atmosphere=new Atmosphere();atmosphere.Set(new WeatherChoice{Sky=sky,Hour=day},true);
                atmosphere.Step(8,8,0,false);daylight.Weather(atmosphere.Frame,atmosphere.Choice,metres);
                var trip=new Trip(journey);
                effects.Present(atmosphere,trip,metres,eye,true,false,200);
                using(var f=new BinaryWriter(File.Create(Path.Combine(outputDirectory,name+".bin"))))
                {
                    f.Write(0x394C4E43);f.Write(name);f.Write(metres);f.Write(fov);V(f,eye);V(f,target);
                    V(f,-RenderSettings.sun.transform.forward);C(f,RenderSettings.sun.color);f.Write(RenderSettings.sun.intensity);f.Write(RenderSettings.sun.shadowStrength);
                    C(f,RenderSettings.fogColor);C(f,RenderSettings.ambientSkyColor);C(f,RenderSettings.ambientEquatorColor);C(f,RenderSettings.ambientGroundColor);f.Write(RenderSettings.fogStartDistance);f.Write(RenderSettings.fogEndDistance);
                    f.Write(Shader.G.Count);foreach(var p in Shader.G.OrderBy(x=>x.Key)){f.Write(p.Key);V4(f,p.Value);}
                    var nodes=MeetSceneChecks.Tree(world.transform).Concat(MeetSceneChecks.Tree(rainRoot.transform)).Where(t=>t.gameObject.activeInHierarchy).ToArray();
                    var surfaces=nodes.Where(t=>t.GetComponent<MeshRenderer>()?.enabled==true&&t.GetComponent<MeshFilter>()?.sharedMesh?.positions?.Length>0).ToArray();
                    f.Write(surfaces.Length);int count=0;
                    foreach(var t in surfaces)
                    {
                        var r=t.GetComponent<MeshRenderer>();var m=t.GetComponent<MeshFilter>().sharedMesh;var mat=r.sharedMaterial;
                        f.Write(WorldPath(t));f.Write(m.name??"");f.Write(mat?.name??"");f.Write(ShaderName(mat));f.Write(r.receiveShadows);f.Write(r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.Off);
                        C(f,mat?.color??Color.white);C(f,mat?.emission??Color.black);
                        var vec=mat?.vec??new Dictionary<string,Vector4>();f.Write(vec.Count);foreach(var p in vec){f.Write(p.Key);V4(f,p.Value);}
                        var nums=mat?.numbers??new Dictionary<string,float>();f.Write(nums.Count);foreach(var p in nums){f.Write(p.Key);f.Write(p.Value);}
                        var tex=mat?.tex??new Dictionary<string,Texture2D>();f.Write(tex.Count);foreach(var p in tex){f.Write(p.Key);f.Write(ResourceName(p.Value));}
                        var a=t.TransformPoint(Vector3.right)-t.position;var b=t.TransformPoint(Vector3.up)-t.position;var c=t.TransformPoint(Vector3.forward)-t.position;
                        var nA=Vector3.Cross(b,c);var nB=Vector3.Cross(c,a);var nC=Vector3.Cross(a,b);
                        f.Write(m.positions.Length);f.Write(m.triangles.Length);count+=m.triangles.Length/3;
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
                        foreach(int j in m.triangles)f.Write(j);
                    }
                    var labels=nodes.Where(t=>t.GetComponent<TextMesh>()!=null).ToArray();f.Write(labels.Length);
                    foreach(var t in labels){var label=t.GetComponent<TextMesh>();f.Write(label.text);f.Write(label.characterSize);C(f,label.color);V(f,t.position);V(f,t.TransformPoint(Vector3.right)-t.position);V(f,t.TransformPoint(Vector3.up)-t.position);}
                    var writeInstances=Capture("Write");if(writeInstances==null)f.Write(0);else writeInstances.Invoke(null,new object[]{f});
                    Console.WriteLine($"SCENERY29 {name} {surfaces.Length} active objects, {count} triangles; day={day} weather={sky} eye={eye.x:F3},{eye.y:F3},{eye.z:F3}");
                }
            }
            Scene("01-sosnovaya",0,-103,-1.7f,3.8f,-64,12,4.1f,49,JourneyId.Clear,WeatherKind.Clear,DayPart.Day);
            Scene("02-polyana",1500,1437,-1.5f,3.2f,1403,4.6f,2.4f,48,JourneyId.Local703,WeatherKind.Clear,DayPart.Dusk);
            Scene("03-forest",1900,1900,-2.8f,1.35f,1930,1.5f,3.2f,58,JourneyId.Local703,WeatherKind.Rain,DayPart.Day);
            Scene("04-lake",2500,2490,24,4.6f,2525,11,0,58,JourneyId.Local703,WeatherKind.Clear,DayPart.Day);
            Scene("05-shore",5000,4990,38,5.1f,5035,20,0,57,JourneyId.Coast705,WeatherKind.Clear,DayPart.Day);
            Scene("06-forest-detail",1900,1914,-2.25f,1.4f,1920,-6.5f,.15f,53,JourneyId.Local703,WeatherKind.Clear,DayPart.Day);
            Scene("07-station-detail",0,-94,3.8f,2.7f,-84,8.1f,1.9f,58,JourneyId.Clear,WeatherKind.Clear,DayPart.Day);
            effects.Dispose();
        }
    }
}

