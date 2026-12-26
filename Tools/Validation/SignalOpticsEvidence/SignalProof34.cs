using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
namespace RailSim
{
    internal static class SignalProof34
    {
        static void Q(bool ok,string s){if(!ok)throw new InvalidOperationException(s);}
        static IEnumerable<Transform> Tree(Transform n){yield return n;foreach(var c in n.children)foreach(var x in Tree(c))yield return x;}
        static string Num(float x)=>x.ToString("R",CultureInfo.InvariantCulture);
        static void Main(string[] args)
        {
            Resources.Directory=Path.Combine(args[0],"Assets/Rail/World/Resources");
            bool changed=args[1]=="after";
            var rail=new RailRoute();var scene=new GameObject("world");var world=scene.AddComponent<RailWorld>();world.Initialize(rail);
            var cab=new GameObject("cab").AddComponent<DriverCab>();cab.Initialize();
            var shell=new List<(Vector3 a,Vector3 b,Vector3 c)>();
            foreach(var t in Tree(cab.transform))if(t.gameObject.activeInHierarchy && t.GetComponent<MeshFilter>()!=null && !t.gameObject.name.Contains("Wiper"))
            {
                var m=t.GetComponent<MeshFilter>().sharedMesh;var v=m.vertices.Select(t.TransformPoint).ToArray();
                for(int i=0;i<m.triangles.Length;i+=3)shell.Add((v[m.triangles[i]],v[m.triangles[i+1]],v[m.triangles[i+2]]));
            }
            int tests=0,rays=0,neg=0;float minWidth=1e9f;
            using var f=File.CreateText(args[2]);
            f.WriteLine("journey,red,signal,aspect,distance,depth,x,y,width,assistedWidth,cabClear,frontFacing");
            foreach(JourneyId j in Enum.GetValues(typeof(JourneyId)))
            foreach(bool red in new[]{false,true})
            {
                bool coast=CapePlan.Coastal(j);
                world.SelectService(j);
                foreach(int d in new[]{Line.Departure,Line.Distant,Line.Signal,Line.Exit,CapePlan.Distant,CapePlan.Signal,CapePlan.Exit})
                {
                    if(!coast&&d>Line.Exit)continue;
                    var expected=d==Line.Departure?Aspect.Clear:d==Line.Exit?(coast?Aspect.Clear:Aspect.Stop):d==CapePlan.Exit?Aspect.Stop:
                         ((d==CapePlan.Distant||d==CapePlan.Signal)?coast&&red:!coast&&red)?(d==Line.Distant||d==CapePlan.Distant?Aspect.Caution:Aspect.Stop):Aspect.Clear;
                    foreach(float dist in new[]{25,45,65,90,120,150,180,300,500})
                    {
                        float pos=d-dist;var eyePose=rail.At(pos);
                        world.UpdateView(pos,true,red);
                        var root=Tree(scene.transform).Single(t=>t.gameObject.name=="Signal "+d);
                        var all=Tree(root).Where(t=>t.gameObject.name=="Lens").ToArray();
                        var active=all.Where(t=>t.gameObject.activeInHierarchy&&t.GetComponent<MeshRenderer>().enabled).ToArray();
                        Q(active.Length==1,$"{j}:{d}:{red}: expected exactly one physical lens, got {active.Length}");
                        if(world.HasStation37){
                            var glasses=Tree(root).Where(o=>o.gameObject.name.StartsWith("Светофор · ")&&o.gameObject.name!="Светофор · Mast").Select(v=>v.GetComponent<MeshRenderer>()).ToArray();
                            var physical=glasses.Where(g=>g.sharedMaterial.name.EndsWith(" · вкл")).ToArray();string name=expected==Aspect.Clear?"Green":expected==Aspect.Caution?"Yellow":"Red";
                            Q(glasses.Length==4&&physical.Length==1&&physical[0].sharedMaterial.name.Contains(name),"physical original glass incorrect");
                        }
                        var live=active[0];var mr=live.GetComponent<MeshRenderer>();Q(mr.sharedMaterial.name.EndsWith(expected.ToString()),$"wrong aspect {mr.sharedMaterial.name} != {expected}");
                        var m=live.GetComponent<MeshFilter>().sharedMesh;
                        Vector3[] v=m.vertices.Select(live.TransformPoint).ToArray();
                        var center=v.Aggregate(Vector3.zero,(a,b)=>a+b)/v.Length;
                        var eye=eyePose.Position+eyePose.Rotation*new Vector3(.75f,3.59f,9.35f);
                        var eyeRotation=eyePose.Rotation*Quaternion.Euler(8,0,0);
                        var inverse=Quaternion.Inverse(eyeRotation);var local=inverse*(center-eye);
                        float project=480f/(float)Math.Tan(Math.PI/6)*.5f;
                        float ScreenX(Vector3 p)=>640+(inverse*(p-eye)).x/(inverse*(p-eye)).z*project;
                        float ScreenY(Vector3 p)=>240-(inverse*(p-eye)).y/(inverse*(p-eye)).z*project;
                        float width=v.Max(ScreenX)-v.Min(ScreenX);
                        float sourceRadius=world.HasStation37?.235f*.454f:.235f;float r=changed?Math.Max(sourceRadius,Math.Min(3.2f,3.2f*local.z/(480*1.7320508f))):.194f;
                        float assisted=changed?width*r/sourceRadius:width;
                        var cabDirection=Quaternion.Inverse(eyePose.Rotation)*(center-eye);bool clear=!shell.Any(t=>HaltChecks.Ray(Vector3.zero,cabDirection.normalized,t.a,t.b,t.c,out float at)&&at<cabDirection.magnitude);
                        var tri=m.triangles;var normal=Vector3.Cross(v[tri[1]]-v[tri[0]],v[tri[2]]-v[tri[0]]);
                        bool facing=Vector3.Dot(normal,eye-center)>0;
                        Q(clear&&facing,$"{j}:{d}:{dist}: cab LOS or wrong-facing optical plane");
                        if(dist<=180)rays++;
                        minWidth=Math.Min(minWidth,assisted);tests++;
                        if(dist==500&&d==Line.Signal&&j==JourneyId.SignalHold&&red)
                        {
                            mr.enabled=false;Q(!all.Any(t=>t.GetComponent<MeshRenderer>().enabled),"negative test should have no indication");
                            mr.enabled=true;neg++;
                        }
                        f.WriteLine(string.Join(",",j,red,d,expected,dist,Num(local.z),Num(ScreenX(center)),Num(ScreenY(center)),Num(width),Num(assisted),clear,facing));
                        if(j==JourneyId.SignalHold&&red&&(d==Line.Signal||d==Line.Distant)&& (dist==25||dist==300||dist==500))
                        {
                            using var meshfile=File.CreateText(args[2]+"-"+d+"-"+dist+".tsv");
                            if(dist==300&&d==Line.Signal)
                            {
                                var p=center+(eye-center).normalized*20f;
                                var a=eyeRotation*new Vector3(-2,-2,0);var b=eyeRotation*new Vector3(2,-2,0);
                                var c=eyeRotation*new Vector3(2,2,0);var z=eyeRotation*new Vector3(-2,2,0);
                                using var blocker=File.CreateText(args[2]+".occlusion");
                                foreach(var vs in new[]{new[]{p+a,p+z,p+c},new[]{p+a,p+c,p+b}})
                                    blocker.WriteLine("55:60:63\t"+string.Join("\t",vs.SelectMany(q=>new[]{Num(ScreenX(q)),Num(ScreenY(q)),Num((inverse*(q-eye)).z)})));
                            }
                            foreach(var tr in Tree(root).Where(t=>t.GetComponent<MeshRenderer>()!=null&&t.GetComponent<MeshRenderer>().enabled))
                            {
                                var mesh=tr.GetComponent<MeshFilter>().sharedMesh;
                                for(int i=0;i<mesh.triangles.Length;i+=3)
                                {
                                    var p=Enumerable.Range(i,3).Select(k=>mesh.triangles[k]).ToArray();
                                    Vector3[] verts=p.Select(k=>tr.TransformPoint(mesh.vertices[k])).ToArray();
                                    if(tr.gameObject.name=="Lens"&&changed)
                                        verts=verts.Select(a=>center+(a-center)*r/sourceRadius).ToArray();
                                    var col=mesh.colors.Length>p[0]?mesh.colors[p[0]]:new Color32(255,255,255,0);
                                    string color=tr.gameObject.name=="Lens"?expected.ToString():$"{col.r}:{col.g}:{col.b}";
                                    meshfile.WriteLine(color+"\t"+string.Join("\t",verts.SelectMany(a=>new[]{Num(ScreenX(a)),Num(ScreenY(a)),Num((inverse*(a-eye)).z)})));
                                }
                            }
                        }
                    }
                }
            }
            Q(neg==1,"negative no indication was not executed");
#if SIGNAL_AFTER
            Resources.MissingShaders.Add("SignalOptic34");
            var fallback=new SignalOptics34.Palette(new Material(Resources.Load<Shader>("Corridor")));
            foreach(Aspect a in Enum.GetValues(typeof(Aspect)))
            {
                var m=fallback.For(a);
                Q(m.shader.name=="Universal Render Pipeline/Lit"&&m.color.a==1&&m.emission!=Color.black,"Lit fallback missing base/emission "+a);
            }
            fallback.Dispose();
            Shader.Missing.Add("Universal Render Pipeline/Lit");
            fallback=new SignalOptics34.Palette(new Material(Resources.Load<Shader>("Corridor")));
            foreach(Aspect a in Enum.GetValues(typeof(Aspect)))Q(fallback.For(a).shader.name=="Corridor","vertex pigment fallback "+a);
            fallback.Dispose();Resources.MissingShaders.Clear();Shader.Missing.Clear();
            Console.WriteLine("PASS: missing optics shader -> seeded Lit, and missing Lit -> Corridor, with no throw; all three fallback materials have type-safe colors");
#endif
            using(var fog=File.CreateText(args[2]+".fog"))
            foreach(bool ultra in new[]{false,true}) foreach(DayPart hour in Enum.GetValues(typeof(DayPart))) foreach(WeatherKind sky in Enum.GetValues(typeof(WeatherKind)))
            {
                var frame=Atmosphere.Target(new WeatherChoice{Hour=hour,Sky=sky});
                fog.WriteLine(string.Join(",",ultra,hour,sky,Num(frame.FogNear(ultra)),Num(frame.FogFar(ultra))));
            }
            Console.WriteLine($"PASS {args[1]}: {tests} live-aspect and cab LOS samples, {rays} near rays; one intentionally disabled indication detected; minimum projected horizontal diameter {minWidth:F3}px at 480p. No Unity rendering claim.");
        }
    }
}
