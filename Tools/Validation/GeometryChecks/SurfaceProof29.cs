using System;
using System.Collections.Generic;
using UnityEngine;
namespace RailSim
{
    internal static class SurfaceProof29
    {
        static readonly float[] x={-320,-205,-140,-104,-80,-60,-43,-30,-20,-12,-6,-2,2,6,12,20,30,43,60,80,104,140,205,320};
        static Vector3 Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float u,float v)
        {return u<=v?a*(1-v)+b*(v-u)+c*u:a*(1-u)+c*v+d*(u-v);}
        static void Verge(RailRoute route)
        {
            int tris=0;float clearance=99,top=0;var owned=new List<Mesh>();var grass=new SceneryMesh(owned);
            for(int start=-350;start<6050;start+=100)
            {
                TrackVerge29.Section(grass,route,start,null,null);grass.Flush(new Transform(),"Verge",new Material());var mesh=owned[0];
                for(int i=0;i<mesh.positions.Length;i+=4)
                {
                    var v=mesh.positions[i];float s=start+50f;
                    for(int j=0;j<3;j++)
                    {var f=route.At(s);s+=Vector3.Dot(v-f.Position,f.Rotation*Vector3.forward);}
                    var basis=route.At(s);float x=Vector3.Dot(v-basis.Position,basis.Rotation*Vector3.right);
                    clearance=Math.Min(clearance,Math.Abs(x));top=Math.Max(top,v.y-Countryside.Surface(route,x,s).y);
                }
                tris+=mesh.triangles.Length/3;owned.Clear();
            }
            if(clearance<2.66f||top>.62f||tris<90000)throw new InvalidOperationException("Grass envelope/cost "+clearance+" / "+top+" / "+tris);
            Console.WriteLine($"PASS: original curved track verge: {tris} triangles across 6.4 km of scenery, min sampled lateral distance {clearance:F3} m, max sampled plant height {top:F3} m. Combined with nearby track detail only, not a counted device FPS.");
        }
        internal static void Run(RailRoute route)
        {
            float worst=0,wet=0;int samples=0,water=0,quads=0,contoured=0;float biggest=0;var hues=new HashSet<int>();var jitter=new Random(409);
            var oa=new List<Mesh>();var ob=new List<Mesh>();var a=new SceneryMesh(oa);var b=new SceneryMesh(ob);
            for(int start=-350;start<6050;start+=100)
            {
                Countryside.Section(a,route,start);Countryside.Section(b,route,start,null,null,null,true,true);
                a.Flush(new Transform(),"Released geometry oracle",new Material());b.Flush(new Transform(),"Textured lattice",new Material());
                var old=oa[0];var map=ob[0];int k=0;
                for(int s=start;s<start+100;s+=10){
                    for(int i=0;i<x.Length-1;i++)
                    {
                        for(int j=0;j<4;j++)
                        {
                            float movement=(old.positions[k+j]-map.positions[k+j]).magnitude;
                            float dx=j<2?x[i]:x[i+1],ds=j==1||j==2?s+10:s;
                            if(movement>.00001f){
                                if(!(dx>12&&dx<140&&ds>=2280&&ds<=2790))throw new InvalidOperationException("Terrain moved outside the lake bank "+s);
                                if(Math.Abs(old.positions[k+j].x-map.positions[k+j].x)>.00001f||Math.Abs(old.positions[k+j].z-map.positions[k+j].z)>.00001f)throw new InvalidOperationException("Bank plan moved");
                                contoured++;biggest=Math.Max(biggest,movement);
                            }
                            if((s<2270||s>2790||x[i+1]<=12||x[i]>=140)&&(old.normals[k+j]-map.normals[k+j]).magnitude>.00001f)
                                throw new InvalidOperationException("Unrelated ground normals changed");
                            var c=map.colors[k+j];if(c.a<65||c.a>72)throw new InvalidOperationException("Scanned terrain material lost");
                            hues.Add(c.r*65536+c.g*256+c.b);
                        }
                        for(int j=0;j<3;j++)
                        {
                            float u=(float)jitter.NextDouble(),v=(float)jitter.NextDouble();
                            var want=Tri(map.positions[k],map.positions[k+1],map.positions[k+2],map.positions[k+3],u,v);
                            var got=Countryside.Surface(route,x[i]+(x[i+1]-x[i])*u,s+10*v);
                            worst=Math.Max(worst,(want-got).magnitude);samples++;
                        }
                        k+=4;quads++;
                    }
                    if(s>=4790&&s<5950 || s>=2280&&s<2790){
                        float bound=s>=4790?320:140;
                        for(int j=0;j<4;j++)
                        {
                            float u=(float)jitter.NextDouble(),v=(float)jitter.NextDouble();
                            var want=Tri(map.positions[k],map.positions[k+1],map.positions[k+2],map.positions[k+3],u,v);
                            var got=Countryside.Waterline(route,12+(bound-12)*u,s+10*v);
                            wet=Math.Max(wet,(want-got).magnitude);water++;
                        }
                        k+=4;
                    }
                }
                oa.Clear();ob.Clear();
            }
            Verge(route);
            int chips=0,ray=0;float low=999,high=-999;var sm=new List<Mesh>();var sb=new SceneryMesh(sm);
            for(int start=-350;start<CapePlan.Exit;start+=100)
            {
                TrackVerge29.Shoulder(sb,route,start);sb.Flush(new Transform(),"Close ballast",new Material());var mesh=sm[0];chips+=mesh.triangles.Length/30;
                for(int l=0;l<mesh.positions.Length;l++)
                {
                    var v=mesh.positions[l];float local=start+50;
                    for(int o=0;o<3;o++){var f=route.At(local);local+=Vector3.Dot(v-f.Position,f.Rotation*Vector3.forward);}
                    var body=route.At(local);float x=Vector3.Dot(v-body.Position,body.Rotation*Vector3.right);
                    float y=Vector3.Dot(v-body.Position,body.Rotation*Vector3.up);low=Math.Min(low,Math.Abs(x));high=Math.Max(high,y);ray++;
                }
                sm.Clear();
            }
            if(low<1.38f||high>-.16f||chips<1000)throw new InvalidOperationException("Wrong shoulder chip envelope");
            float left=999,right=0;int sample=0;for(int d=2316;d<=2740;d+=2)if(CoastDressing.FindShore(route,d,out var edge)){left=Math.Min(left,edge);right=Math.Max(right,edge);sample++;}
            if(sample<190||right-left<6)throw new InvalidOperationException("Lake edge remains rectangular");
            Console.WriteLine($"PASS: {chips} scattered shoulder fragments, {ray} real vertices outside {low:F3} m and below {high:F3} m relative to railhead; {sample} physical near-bank crossings at lateral {left:F2}…{right:F2} m.");

            if(contoured<100 || worst>.0018f||wet>.0018f||hues.Count<80)throw new InvalidOperationException("Terrain coupling error "+worst+" / "+wet+" hues "+hues.Count);
            Console.WriteLine($"PASS: {quads} ground quads, rail corridor unchanged; {contoured} intentional vertical bank corner edits wholly inside lake fence (>12 m lateral; max {biggest:F2} m); {hues.Count} vertex habitat colours; {samples} points match rendered terrain (max {1000*worst:F3} mm), {water} shoreline points match actual water triangles (max {1000*wet:F3} mm).");
        }
    }
}
