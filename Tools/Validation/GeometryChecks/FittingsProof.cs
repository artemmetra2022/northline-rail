using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace RailSim
{
    // Tests exported vertices/triangles from the actual procedural factory,
    // not hand-maintained proxy sizes. Unity's renderer is not emulated.
    internal static class FittingsProof
    {
        static void Check(bool value,string label){if(!value)throw new InvalidOperationException("Fittings: "+label);}
        internal static void Run(RailRoute route,string dump=null)
        {
            var meshes=new List<Mesh>();
            foreach(PlatformStop station in new[]{PlatformStop.Sosnovaya,PlatformStop.ForestHalt,PlatformStop.Ozyornaya,PlatformStop.Cape})
            {
                var m=new SceneryMesh(meshes);StationFittings.Build(m,route,station);
                m.Flush(new Transform(),station+" fittings",new Material());
                var mesh=meshes[meshes.Count-1];var ids=mesh.triangles;var p=mesh.positions;
                int mark=CapePlan.MarkOf(station),low=-186,
                    high=station==PlatformStop.Cape?21:18;
                float minX=99,solid=99,maxY=-99,minZ=999,maxZ=-999;
                var origin=route.At(mark);
                var localX=new float[p.Length];var localY=new float[p.Length];var localZ=new float[p.Length];
                for(int i=0;i<p.Length;i++)
                {
                    var v=p[i];Check(!float.IsNaN(v.x+v.y+v.z)&&!float.IsInfinity(v.x+v.y+v.z),"nonfinite vertex");
                    float s=mark+Vector3.Dot(v-origin.Position,origin.Rotation*Vector3.forward);
                    for(int j=0;j<3;j++)
                    {var a=route.At(s);s+=Vector3.Dot(v-a.Position,a.Rotation*Vector3.forward);}
                    var basis=route.At(s);var diff=v-basis.Position;
                    float x=Vector3.Dot(diff,basis.Rotation*Vector3.right),y=Vector3.Dot(diff,basis.Rotation*Vector3.up);
                    localX[i]=x;localY[i]=y;localZ[i]=s-mark;
                    minX=Math.Min(minX,x);maxY=Math.Max(maxY,y);minZ=Math.Min(minZ,s-mark);maxZ=Math.Max(maxZ,s-mark);
                    if(y>1.085f)solid=Math.Min(solid,x);
                }
                Check(minX>2.14f,"inner edge/vehicle sweep");
                Check(solid>4.49f,"2.78m boarding queue, 3.92m waiting actor plus .57m body envelope");
                Check(minZ>low-.03f&&maxZ<high+.03f,"out of platform structure");
                Check(ids.Length>0&&p.Length<18000,"batch budget");
                var near=new List<int>();int lowTriangles=0;
                for(int j=0;j<ids.Length;j+=3)
                {
                    int a=ids[j],b=ids[j+1],c=ids[j+2];
                    Check(Vector3.Cross(p[b]-p[a],p[c]-p[a]).sqrMagnitude>1e-14f,"degenerate triangle");
                    float xa=Math.Min(localX[a],Math.Min(localX[b],localX[c]));
                    float yy=Math.Max(localY[a],Math.Max(localY[b],localY[c]));
                    if(xa<4.49f)
                    {
                        Check(yy<1.0705f,"surface relief exceeds 20.5 mm above deck");
                        lowTriangles++;
                    }
                    if(Math.Max(localZ[a],Math.Max(localZ[b],localZ[c]))>-34&&Math.Min(localZ[a],Math.Min(localZ[b],localZ[c]))<5)near.Add(j);
                }
                float cam2=100;int poses=0;
                for(float err=-8;err<=8;err+=1)for(float yaw=-54;yaw<=54;yaw+=6)for(float pitch=-10;pitch<=36;pitch+=2)
                {
                    float a=(22+yaw)*Mathf.Deg2Rad,e=(9+pitch)*Mathf.Deg2Rad;
                    var frame=HaltChecks.Body(route,mark+err-24.55f);
                    var centre=frame.Apply(new Vector3(1.38f,2.03f,11.95f)+new Vector3(Mathf.Cos(a)*Mathf.Cos(e),Mathf.Sin(e),Mathf.Sin(a)*Mathf.Cos(e))*4.2f);
                    foreach(int j in near)cam2=Math.Min(cam2,HaltChecks.DistanceSquared(centre,p[ids[j]],p[ids[j+1]],p[ids[j+2]]));
                    poses++;
                }
                float clear=(float)Math.Sqrt(cam2);Check(clear>.34f,"door-camera swept clearance "+clear);
                // Cab eye and existing driving targets: signal mast lens or
                // stop board, including side-to-side and vertical jitter.
                int rays=0;
                var target=route.At(mark+(station==PlatformStop.Sosnovaya?Line.Departure:Line.LocoLength/2));
                float targetX=station==PlatformStop.Sosnovaya?3.2f:2.93f,targetY=station==PlatformStop.Sosnovaya?5.45f:2.4f;
                foreach(float d in new[]{-140f,-110f,-80f,-50f,-20f,-5f})
                foreach(float jitterX in new[]{-.02f,0f,.02f})
                foreach(float jitterY in new[]{-.02f,0f,.02f})
                {
                    var a=route.At(mark+d);var eye=a.Position+a.Rotation*new Vector3(.75f+jitterX,3.59f+jitterY,9.35f);
                    var top=target.Position+target.Rotation*new Vector3(targetX,targetY,-.1f);
                    var delta=top-eye;var dir=delta.normalized;
                    for(int j=0;j<ids.Length;j+=3)
                        Check(!HaltChecks.Ray(eye,dir,p[ids[j]],p[ids[j+1]],p[ids[j+2]],out float distance)||distance>=delta.magnitude,
                            "driving target occlusion");
                    rays++;
                }
                Console.WriteLine($"PASS fittings {station}: {p.Length} vertices / {ids.Length/3} triangles, minimum x {minX:F3}m, obstruction x {solid:F3}m, z [{minZ:F2},{maxZ:F2}], high {maxY:F2} m; {lowTriangles} low surface triangles; {poses} camera poses, clearance {clear:F3} m; {rays} cab target rays clear.");
            }
            if(dump!=null)
            {
                using(var f=new BinaryWriter(File.Create(dump)))
                {
                    f.Write(meshes.Count);
                    foreach(var m in meshes){f.Write(m.name??"");f.Write(m.positions.Length);f.Write(m.triangles.Length);
                        for(int i=0;i<m.positions.Length;i++){var v=m.positions[i];var n=m.normals[i];var c=m.colors[i];f.Write(v.x);f.Write(v.y);f.Write(v.z);f.Write(n.x);f.Write(n.y);f.Write(n.z);f.Write(c.r);f.Write(c.g);f.Write(c.b);f.Write(c.a);}
                        foreach(int j in m.triangles)f.Write(j);}
                }
            }
        }
        public static int Main(string[] args){Run(new RailRoute(),args.Length>0?args[0]:null);return 0;}
    }
}

