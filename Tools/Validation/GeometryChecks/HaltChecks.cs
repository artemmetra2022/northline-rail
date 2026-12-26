using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;

namespace RailSim
{
    internal static class HaltChecks
    {
        static int assertions;
        static void Check(bool v,string reason){++assertions;if(!v)throw new InvalidOperationException(reason);}
        internal struct Frame
        {
            public Vector3 o,x,y,z;
            public Vector3 Apply(Vector3 local)=>o+x*local.x+y*local.y+z*local.z;
        }
        internal static Frame Body(RailRoute r,float s)
        {
            var a=r.At(s+9.5f);var b=r.At(s-9.5f);var f=(a.Position-b.Position).normalized;
            var up=a.Rotation*Vector3.up+b.Rotation*Vector3.up;var right=Vector3.Cross(up,f).normalized;
            return new Frame{o=(a.Position+b.Position)*.5f,x=right,y=Vector3.Cross(f,right).normalized,z=f};
        }
        internal static bool Ray(Vector3 o,Vector3 dir,Vector3 a,Vector3 b,Vector3 c,out float distance)
        {
            Vector3 e1=b-a,e2=c-a,h=Vector3.Cross(dir,e2);float det=Vector3.Dot(e1,h);distance=0;if(Math.Abs(det)<1e-8f)return false;
            float inv=1/det;Vector3 v=o-a;float u=inv*Vector3.Dot(v,h);if(u<-.00001f||u>1.00001f)return false;
            var q=Vector3.Cross(v,e1);float w=inv*Vector3.Dot(dir,q);if(w<-.00001f||u+w>1.00002f)return false;
            distance=inv*Vector3.Dot(e2,q);return distance>=0;
        }
        internal static float DistanceSquared(Vector3 p,Vector3 a,Vector3 b,Vector3 c)
        {
            var ab=b-a;var ac=c-a;var ap=p-a;float d1=Vector3.Dot(ab,ap),d2=Vector3.Dot(ac,ap);
            if(d1<=0&&d2<=0)return ap.sqrMagnitude;
            var bp=p-b;float d3=Vector3.Dot(ab,bp),d4=Vector3.Dot(ac,bp);if(d3>=0&&d4<=d3)return bp.sqrMagnitude;
            float vc=d1*d4-d3*d2;if(vc<=0 && d1>=0&&d3<=0)return (p-(a+ab*(d1/(d1-d3)))).sqrMagnitude;
            var cp=p-c;float d5=Vector3.Dot(ab,cp),d6=Vector3.Dot(ac,cp);if(d6>=0&&d5<=d6)return cp.sqrMagnitude;
            float vb=d5*d2-d1*d6;if(vb<=0&&d2>=0&&d6<=0)return(p-(a+ac*(d2/(d2-d6)))).sqrMagnitude;
            float va=d3*d6-d5*d4;if(va<=0&&(d4-d3)>=0&&(d5-d6)>=0)return(p-(b+(c-b)*((d4-d3)/((d4-d3)+(d5-d6))))).sqrMagnitude;
            float inv=1f/(va+vb+vc);return(p-(a+ab*(vb*inv)+ac*(vc*inv))).sqrMagnitude;
        }

        static Dictionary<string,Vector3[]> DoorParts(string path)
        {
            var doors=new Dictionary<string,Vector3[]>();
            using(var src=File.OpenRead(path))using(var gz=new GZipStream(src,CompressionMode.Decompress))using(var r=new BinaryReader(gz))
            {
                int np=r.ReadInt32();for(int i=0;i<np;i++)
                {
                    string n=r.ReadString();int nv=r.ReadInt32();byte[] raw=r.ReadBytes(nv*32);Check(raw.Length==nv*32,"truncated vertices");
                    if(n=="DoorRF"||n=="DoorRR")
                    {
                        var v=new Vector3[nv];for(int k=0;k<nv;k++)v[k]=new Vector3(BitConverter.ToSingle(raw,k*32),BitConverter.ToSingle(raw,k*32+4),BitConverter.ToSingle(raw,k*32+8));
                        doors.Add(n,v);
                    }
                    int ng=r.ReadInt32();for(int j=0;j<ng;j++){r.ReadString();int ni=r.ReadInt32();Check(r.ReadBytes(ni*4).Length==ni*4,"truncated indices");}
                }
            }
            Check(doors.Count==2,"missing platform leaf");return doors;
        }
        static void Deck(RailRoute route,Mesh mesh,int start,int end)
        {
            var p=mesh.positions;var ids=mesh.triangles;var n=mesh.normals;int tiny=0;
            for(int i=0;i<ids.Length;i+=3)
            {
                var a=p[ids[i]];var b=p[ids[i+1]];var c=p[ids[i+2]];
                Check(!float.IsNaN(a.x+a.y+a.z+b.x+b.y+b.z+c.x+c.y+c.z),"nonfinite station vertex");
                if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-14f)tiny++;
            }
            Check(tiny==0,"degenerate station triangle");int hits=0;float worst=0;
            for(float s=start+.125f;s<end;s+=.25f)
            {
                var pose=route.At(s);var up=pose.Rotation*Vector3.up;var right=pose.Rotation*Vector3.right;
                int first=(int)((s-start)/3)*36; // 6 quads per 3 m
                foreach(float x in new[]{2.05f,2.26f,2.85f,4.35f,6.64f})
                {
                    var o=pose.Position+right*x+up*(ServicePlan.DeckHeight+1.5f);float near=99;
                    for(int i=first;i<first+36;i+=3)
                        if(Vector3.Dot(n[ids[i]],up)>.9f && Ray(o,-up,p[ids[i]],p[ids[i+1]],p[ids[i+2]],out float d))near=Math.Min(near,d);
                    Check(near<5,"platform missing top at "+s);worst=Math.Max(worst,Math.Abs(near-1.5f));hits++;
                }
            }
            Check(worst<.006f,"deck does not follow grade");
            Console.WriteLine($"PASS: station {p.Length} vertices / {ids.Length/3} triangles, no degenerate triangles; {hits} rays over {end-start} m, max height error {worst*1000:F3} mm.");
        }

        static void Sweeps(RailRoute route,Mesh mesh,string root,int mark,int start,int end)
        {
            int vchecks=0,poses=0;float gap=100,margin=999,camMin=99;
            foreach(string suffix in new[]{"","Mid","Far"})
            {
                var doors=DoorParts(Path.Combine(root,"Assets/Rail/Stock/Resources/RollingStock/Coach"+suffix+".railmesh"));
                for(float err=-8;err<=8;err+=.5f)for(int coach=1;coach<=4;coach++)
                {
                    float centre=mark+err-(11f+27.1f*(coach-.5f));var frame=Body(route,centre);
                    foreach(var kv in doors)foreach(float t in new[]{0f,.26f,.58f,1f})
                    {
                        bool rear=kv.Key=="DoorRR";DoorMotion.Travel(t,coach,rear,out float plug,out float slide);
                        foreach(var orig in kv.Value)
                        {
                            var v=orig+new Vector3(plug,0,rear?slide:-slide);var world=frame.Apply(v);
                            float s=centre+v.z;var track=route.At(s);var delta=world-track.Position;
                            float x=Vector3.Dot(delta,track.Rotation*Vector3.right);s+=Vector3.Dot(delta,track.Rotation*Vector3.forward);
                            gap=Math.Min(gap,ServicePlan.InnerEdge-x);
                            margin=Math.Min(margin,Math.Min(s-start,end-s));++vchecks;
                        }
                    }
                }
            }
            Check(gap>.25f && margin>5,"door outside platform envelope");
            var list=new List<int>();var pos=mesh.positions;var ids=mesh.triangles;
            var station=route.At(mark);Vector3 tangent=station.Rotation*Vector3.forward;
            for(int j=0;j<ids.Length;j+=3)
            {
                float a=Vector3.Dot(pos[ids[j]]-station.Position,tangent),b=Vector3.Dot(pos[ids[j+1]]-station.Position,tangent),c=Vector3.Dot(pos[ids[j+2]]-station.Position,tangent);
                if(Math.Max(a,Math.Max(b,c))> -27 && Math.Min(a,Math.Min(b,c))<3)list.Add(j);
            }
            for(float err=-8;err<=8;err+=1)for(float yaw=-54;yaw<=54;yaw+=6)for(float pitch=-10;pitch<=36;pitch+=2)
            {
                float a=(22+yaw)*Mathf.Deg2Rad,e=(9+pitch)*Mathf.Deg2Rad;
                var frame=Body(route,mark+err-24.55f);
                var cam=frame.Apply(new Vector3(1.38f,2.03f,11.95f)+new Vector3(Mathf.Cos(a)*Mathf.Cos(e),Mathf.Sin(e),Mathf.Sin(a)*Mathf.Cos(e))*4.2f);
                foreach(int j in list)camMin=Math.Min(camMin,DistanceSquared(cam,pos[ids[j]],pos[ids[j+1]],pos[ids[j+2]]));
                poses++;
            }
            camMin=(float)Math.Sqrt(camMin);Check(camMin>.34f,"door camera intersects station");
            Console.WriteLine($"PASS: {vchecks} real leaf vertex poses, min side gap {gap:F3} m and min end margin {margin:F2} m; {poses} door-camera orbit poses, min near-station clearance {camMin:F3} m.");
        }
        internal static void Dump(string path,List<Mesh> meshes,List<TextMesh> labels,RailRoute route,int first=1250)
        {
            using(var f=new BinaryWriter(File.Create(path)))
            {
                f.Write(meshes.Count);
                foreach(var m in meshes)
                {f.Write(m.positions.Length);f.Write(m.triangles.Length);for(int i=0;i<m.positions.Length;i++){
                    var v=m.positions[i];var n=m.normals[i];var c=m.colors[i];f.Write(v.x);f.Write(v.y);f.Write(v.z);f.Write(n.x);f.Write(n.y);f.Write(n.z);f.Write(c.r);f.Write(c.g);f.Write(c.b);f.Write(c.a);}
                 foreach(int j in m.triangles)f.Write(j);}
                f.Write(labels.Count);foreach(var l in labels)
                {f.Write(l.text);f.Write(l.characterSize);foreach(var v in new[]{l.transform.position,l.transform.rotation*Vector3.right,l.transform.rotation*Vector3.up}){f.Write(v.x);f.Write(v.y);f.Write(v.z);}}
                for(float s=first;s<=first+400;s+=.25f)
                {var p=route.At(s);foreach(var v in new[]{p.Position,p.Rotation*Vector3.right,p.Rotation*Vector3.up,p.Rotation*Vector3.forward}){f.Write(v.x);f.Write(v.y);f.Write(v.z);}}
            }
        }
        public static int Main(string[] args)
        {
            if(args.Length<1){Console.WriteLine("Pass the Unity project root as the first argument.");return 2;}
            var rail=new RailRoute();Resources.Directory=Path.Combine(args[0],"Assets/Rail/World/Resources");
            if(args.Length==3 && args[1]=="--scenery-dump"){SceneryFrames29.Run(rail,args[0],args[2]);return 0;}
            if(args.Length==3 && args[1]=="--desk30-layout"){CabReadabilityProof30.Export(args[2]);return 0;}
            if(args.Length==3 && args[1]=="--cab30-dump"){CabFrames30.Run(rail,args[0],args[2]);return 0;}
            var owned=new List<Mesh>();var m=new SceneryMesh(owned);
            ForestHalt.Build(m,rail);Check(m.HasGeometry,"no station geometry");m.Flush(new Transform(),"Station",new Material());Check(!m.HasGeometry && owned.Count==1,"station not batched");
            Deck(rail,owned[0],ServicePlan.DeckStart,ServicePlan.DeckEnd);Sweeps(rail,owned[0],args[0],ServicePlan.Halt,ServicePlan.DeckStart,ServicePlan.DeckEnd);
            CapeTerminal.Build(m,rail);m.Flush(new Transform(),"Cape",new Material());
            Deck(rail,owned[1],CapeTerminal.Start,CapeTerminal.End);Sweeps(rail,owned[1],args[0],CapePlan.End,CapeTerminal.Start,CapeTerminal.End);
            PassengerGeometryChecks.Run(rail,owned[0],owned[1],args[0],args.Length>3 && args[3]!="-"?args[3]:null);
            CabWipeChecks.Run(args.Length>5&&args[5]!="-"?args[5]:null);
            WeatherPresentationChecks.Run(rail,args.Length>4 && args[4]!="-"?args[4]:null);
            PassingRailChecks.Run(rail);
            VisualProfileProof.Run(rail,args[0]);WheelGeometryProof35.Main(new[]{args[0]});
            DeskMechanicsProof30.Run();InstrumentsProof30.Run();CabTouchProof30.Run();CabRayProof33.Run();
            WorkerGeometryChecks34.Run(rail);FittingsProof.Run(rail);ShoreProof.Run(rail);SurfaceProof29.Run(rail);VegProof29.Run(rail);
            var data=WorldVariantChecks.Run(rail,args.Length>2&&args[2]!="-"?args[2]:null,args.Length>6?args[6]:null);
            if(args.Length>1 && args[1]!="-")Dump(args[1],data.meshes,data.labels,rail);
            Console.WriteLine("PASS: original procedural station/track C# executed with a headless vector+mesh adapter. Not a Unity frame.");return 0;
        }
    }
}
