// 0.3.3/code15 additions: offline geometry-double proof, not a Unity build/frame.
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
namespace RailSim
{
    internal static class WorkerGeometryChecks34
    {
        static void Check(bool v,string reason){if(!v)throw new Exception("Workers: "+reason);}
        public static int Main(string[] args)
        {
            if(args.Length<1 || args.Length>2){Console.WriteLine("Pass project root, optional dump filename.");return 2;}
            Resources.Directory=Path.Combine(args[0],"Assets/Rail/World/Resources");var route=new RailRoute();Run(route);if(args.Length==2)Dump(route,args[1]);return 0;
        }
        static void Vec(BinaryWriter w,Vector3 v){w.Write(v.x);w.Write(v.y);w.Write(v.z);}
        // Exact production spline, terrain lattice, permanent way/siding and installed posed meshes.
        // Consumed by the offline technical perspective renderer, not submitted to Unity.
        internal static void Dump(RailRoute route,string path)
        {
            using(var w=new BinaryWriter(File.Create(path)))
            {
                w.Write(2);var shader=Resources.Load<Shader>("Passenger");var clips=new[]{new WorkerClip34("VergeBrush",shader),new WorkerClip34("Inspection",shader)};
                foreach(int first in new[]{0,8})
                {
                    var site=WorkerSites34.Sites[first];w.Write(site.S);var basis=route.At(site.S);
                    var eye=route.At(site.S-(first==0?13:19));var camera=eye.Position+eye.Rotation*new Vector3(first==0?-1.35f:1.55f,first==0?2.45f:4.7f,0);var target=basis.Position+basis.Rotation*new Vector3(first==0?-2.8f:-.5f,.5f,0);Vec(w,camera);Vec(w,target);
                    var owned=new List<Mesh>();var m=new SceneryMesh(owned);
                    int start=(site.S/100)*100;TrackWorks.Line(m,route,start-100);TrackWorks.Line(m,route,start);m.Flush(new Transform(),"Track proof",new Material());
                    if(first==8){PassingWay.Section(m,route,start-100,start+100);m.Flush(new Transform(),"Siding proof",new Material());}
                    // Ground is the exact 10-m terrain lattice with the existing corridor widths.
                    float[] widths={-20,-12,-6,-2,2,6,12,20};for(int d=site.S/10*10-60;d<site.S+70;d+=10)for(int k=0;k<widths.Length-1;k++)
                    {
                        float x=widths[k],y=widths[k+1];m.Face(Countryside.Surface(route,x,d),Countryside.Surface(route,x,d+10),Countryside.Surface(route,y,d+10),Countryside.Surface(route,y,d),new Color32(106,115,75,255));
                    }
                    m.Flush(new Transform(),"Ground lattice proof",new Material());w.Write(owned.Count);
                    foreach(var mesh in owned){w.Write(mesh.positions.Length);w.Write(mesh.triangles.Length);for(int j=0;j<mesh.positions.Length;j++){Vec(w,mesh.positions[j]);Vec(w,mesh.normals[j]);var c=mesh.colors[j];w.Write(c.r);w.Write(c.g);w.Write(c.b);}foreach(int ix in mesh.triangles)w.Write(ix);}
                    for(int i=0;i<2;i++)
                    {
                        var s=WorkerSites34.Sites[first+i];var anchor=Countryside.Surface(route,s.X,s.S);var rot=route.At(s.S).Rotation*Quaternion.Euler(0,s.Yaw,0);var mesh=clips[i].Clips[0][i==0?3:5];
                        w.Write(s.S);w.Write(s.X);w.Write(mesh.positions.Length);w.Write(mesh.triangles.Length);for(int j=0;j<mesh.positions.Length;j++){Vec(w,anchor+rot*(mesh.positions[j]*s.Scale));Vec(w,rot*mesh.normals[j]);w.Write(mesh.uv[j].x);w.Write(mesh.uv[j].y);}foreach(int ix in mesh.triangles)w.Write(ix);
                    }
                }
                foreach(var c in clips)c.Dispose();
            }
        }
        internal static void Run(RailRoute route)
        {
            var shader=Resources.Load<Shader>("Passenger");var clips=new[]{new WorkerClip34("VergeBrush",shader),new WorkerClip34("Inspection",shader)};
            float mainGap=float.PositiveInfinity,oppositeGap=float.PositiveInfinity,loopGap=float.PositiveInfinity,groundGap=float.PositiveInfinity,mastGap=float.PositiveInfinity,treeGap=float.PositiveInfinity,stationMargin=float.PositiveInfinity,signalMargin=float.PositiveInfinity;
            int vertexChecks=0;
            foreach(var s in WorkerSites34.Sites)
            {
                int i=Array.IndexOf(WorkerSites34.Sites,s);var anchor=Countryside.Surface(route,s.X,s.S);var origin=route.At(s.S);var rot=origin.Rotation*Quaternion.Euler(0,s.Yaw,0);
                float[] signals={48,1250,1940,3050,3480,3540,3550,4020,5450};foreach(float signal in signals)signalMargin=Math.Min(signalMargin,Math.Abs(s.S-signal));
                foreach(var limits in new[]{new[]{-230,145},new[]{1325,1550},new[]{2760,3145},new[]{5225,5455}})
                {
                    Check(s.S<limits[0]||s.S>limits[1],"worker anchor intersects station/deck range");stationMargin=Math.Min(stationMargin,Math.Min(Math.Abs(s.S-limits[0]),Math.Abs(s.S-limits[1])));
                }
                foreach(var lod in clips[i%2].Clips)foreach(var m in lod)for(int j=0;j<m.positions.Length;j++)
                {
                    for(int step=0;step<2;step++)
                    {
                        var v=m.positions[j]+m.delta[j]*(step*.5f);var pt=anchor+rot*(v*s.Scale);
                        var ds=Vector3.Dot(pt-origin.Position,origin.Rotation*Vector3.forward);var near=route.At(s.S+ds);var x=Vector3.Dot(pt-near.Position,near.Rotation*Vector3.right);
                        mainGap=Math.Min(mainGap,-x-2.65f);treeGap=Math.Min(treeGap,x+8);var siding=PassingAlignment.At(route,s.S+ds);float sx=Vector3.Dot(pt-siding.Position,siding.Rotation*Vector3.right);oppositeGap=Math.Min(oppositeGap,-sx-2.65f);if(s.S>MeetPlan.LowJoin&&s.S<MeetPlan.HighJoin)loopGap=Math.Min(loopGap,-sx-2.65f);
                        var floor=Countryside.Surface(route,x,s.S+ds);groundGap=Math.Min(groundGap,pt.y-floor.y);
                        int nearestMast=(int)Math.Round((s.S+ds)/50f)*50;var mast=route.At(nearestMast);var pole=mast.Position+mast.Rotation*Vector3.right*-3.45f;var d=pt-pole;mastGap=Math.Min(mastGap,Mathf.Sqrt(d.x*d.x+d.z*d.z)-.32f);vertexChecks++;
                        Check(v.x>=m.bounds.center.x-m.bounds.size.x*.5f && v.x<=m.bounds.center.x+m.bounds.size.x*.5f && v.y>=m.bounds.center.y-m.bounds.size.y*.5f && v.y<=m.bounds.center.y+m.bounds.size.y*.5f && v.z>=m.bounds.center.z-m.bounds.size.z*.5f && v.z<=m.bounds.center.z+m.bounds.size.z*.5f,"interpolated tool outside conservative bounds");
                    }
                }
            }
            Check(mainGap>1f&&oppositeGap>1f&&loopGap>7f,"live-track swept clearance");Check(groundGap>-.045f,"ground penetration");Check(mastGap>5f,"catenary foundation overlap");Check(treeGap>.5f,"existing tree strip overlap");Check(stationMargin>40&&signalMargin>35,"station/signal keepout");
            var go=new GameObject("Worker proof");var crew=new TrackWorkers34(route,go.transform);var root=go.transform.children[0];var a=root.children[0].gameObject;var b=root.children[1].gameObject;
            var nearEye=route.At(320).Position;crew.Present(320,nearEye,JourneyId.Clear,true,0,.1f);
            Check(a.activeSelf&&b.activeSelf,"near crew missing");var mesh0=a.GetComponent<MeshFilter>().sharedMesh;Check(mesh0.triangles.Length/3<2100&&mesh0.name.Contains(" 0:"),"near LOD");
            crew.Present(320,nearEye,JourneyId.Clear,true,0,0);var rend=a.GetComponent<MeshRenderer>();float paused=rend.block.values[Shader.PropertyToID("_Blend")];crew.Present(320,nearEye,JourneyId.Clear,true,0,0);Check(ReferenceEquals(mesh0,a.GetComponent<MeshFilter>().sharedMesh)&&rend.block.values[Shader.PropertyToID("_Blend")]==paused,"paused animation");
            crew.Present(320,nearEye,JourneyId.Clear,true,0,.1f);Check(!ReferenceEquals(mesh0,a.GetComponent<MeshFilter>().sharedMesh)||rend.block.values[Shader.PropertyToID("_Blend")]!=paused,"animation idle");
            crew.Present(240,route.At(240).Position,JourneyId.Clear,true,0,.1f);Check(a.activeSelf&&a.GetComponent<MeshFilter>().sharedMesh.name.Contains(" 1:"),"far LOD");Check(a.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3<580,"far triangle budget");
            crew.Present(240,route.At(240).Position,JourneyId.Clear,false,2,.1f);Check(!a.activeSelf&&!b.activeSelf,"pressure cull");
            crew.Present(3780,route.At(3780).Position,JourneyId.Clear,true,0,.1f);Check(!a.activeSelf&&!b.activeSelf,"extension crew leaks into 3km route");
            crew.Present(3780,route.At(3780).Position,JourneyId.Meet707,true,0,.1f);Check(a.activeSelf&&b.activeSelf&&root.children[0].gameObject==a,"pool not reused on loop journey");
            crew.Present(4700,route.At(4700).Position,JourneyId.Coast705,true,0,.1f);Check(root.children[0].gameObject==a&&root.children.Count==3,"pool capacity changed");
            crew.Dispose();foreach(var c in clips)c.Dispose();
            Console.WriteLine($"PASS Workers: {vertexChecks} phase/interpolation transformed vertices; clearance beyond main ballast {mainGap:F3}m, opposing spline ballast {oppositeGap:F3}m (active loop {loopGap:F3}m); ground min {groundGap:F3}m, tree strip {treeGap:F3}m, mast {mastGap:F2}m, station chainage {stationMargin:F0}m, signal chainage {signalMargin:F0}m. Pool, pressure, near/far, pause and coastal gating passed.");
        }
    }
}

