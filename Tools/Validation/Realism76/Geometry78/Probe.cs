using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using N=System.Numerics;
namespace UnityEngine.Rendering { public sealed class Tag {} }
namespace UnityEngine {
    sealed class Mesh {}
    public struct Color32 {public byte r,g,b,a; public Color32(byte r,byte g,byte b,byte a){this.r=r;this.g=g;this.b=b;this.a=a;}}
    static class Mathf {
        internal const float PI=MathF.PI,Rad2Deg=180/MathF.PI;
        internal static float Min(float a,float b)=>Math.Min(a,b);
        internal static int Min(int a,int b)=>Math.Min(a,b);
        internal static int Max(int a,int b)=>Math.Max(a,b);
        internal static float Abs(float x)=>Math.Abs(x);
        internal static float Sin(float x)=>MathF.Sin(x);
        internal static float Cos(float x)=>MathF.Cos(x);
        internal static float Asin(float x)=>MathF.Asin(x);
        internal static float Atan(float x)=>MathF.Atan(x);
        internal static float Clamp(float x,float a,float b)=>Math.Min(b,Math.Max(x,a));
        internal static float Clamp01(float x)=>Clamp(x,0,1);
        internal static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
    }
    public struct Vector3 {
        N.Vector3 v;
        public float x=>v.X; public float y=>v.Y; public float z=>v.Z;
        public Vector3(float a,float b,float c){v=new N.Vector3(a,b,c);}
        public Vector3(N.Vector3 p){v=p;}
        internal static Vector3 zero=>default;
        internal static Vector3 up=>new Vector3(0,1,0);
        internal static Vector3 right=>new Vector3(1,0,0);
        internal static Vector3 forward=>new Vector3(0,0,1);
        internal static Vector3 back=>new Vector3(0,0,-1);
        public static implicit operator N.Vector3(Vector3 p)=>p.v;
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new Vector3(a.v+b.v);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.v-b.v);
        public static Vector3 operator *(Vector3 a,float b)=>new Vector3(a.v*b);
        public static Vector3 operator *(float b,Vector3 a)=>a*b;
        public Vector3 normalized=>v.LengthSquared()>1e-12f?new Vector3(N.Vector3.Normalize(v)):zero;
        public float sqrMagnitude=>v.LengthSquared();
        public float magnitude=>v.Length();
        public static Vector3 Cross(Vector3 a,Vector3 b)=>new Vector3(N.Vector3.Cross(a.v,b.v));
        public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>new Vector3(N.Vector3.Lerp(a.v,b.v,t));
    }
    public struct Quaternion {
        N.Quaternion q;
        public static Quaternion identity=>new Quaternion{q=N.Quaternion.Identity};
        public static Quaternion Euler(float x,float y,float z)=>new Quaternion{q=N.Quaternion.CreateFromYawPitchRoll(y/Mathf.Rad2Deg,x/Mathf.Rad2Deg,z/Mathf.Rad2Deg)};
        public static Quaternion Lerp(Quaternion a,Quaternion b,float t)=>new Quaternion{q=N.Quaternion.Lerp(a.q,b.q,t)};
        public static Vector3 operator *(Quaternion a,Vector3 b)=>new Vector3(N.Vector3.Transform(b,a.q));
        public static Quaternion operator *(Quaternion a,Quaternion b)=>new Quaternion{q=a.q*b.q};
    }
}
namespace RailSim {
    static class Probe78 {
        static RailRoute line;
        static int[] count=new int[7];
        static int peak,sets,total,clear;
        static BinaryWriter output;
        static void Require(bool ok,string why){if(!ok)throw new Exception(why);}
        static float Near(Vector3 point){
            float lo=3100,hi=5250;
            for(int i=0;i<17;i++){
                float s=(lo+hi)/2;
                var p=line.At(s);
                if(N.Vector3.Dot(point-p.Position,p.Rotation*Vector3.forward)>0)lo=s;else hi=s;
            }
            return (lo+hi)/2;
        }
        public static void Check(int zone,List<Vector3> pts,List<int> ix,List<Color32> cols){
            if(pts.Count==0)return;
            sets++;total+=pts.Count;
            peak=Math.Max(peak,pts.Count);
            count[zone]+=ix.Count/3;
            Require(pts.Count<65536&&ix.Count%3==0&&pts.Count==cols.Count,"mesh bounds");
            bool write=output!=null&&zone!=1&&zone!=4;
            if(write){output.Write(zone);output.Write(pts.Count);output.Write(ix.Count);}
            for(int i=0;i<pts.Count;i++){
                var a=pts[i];
                Require(float.IsFinite(a.sqrMagnitude),"bad point");
                if(zone==2){
                    float s=Near(a);
                    var pose=line.At(s);
                    float x=N.Vector3.Dot(a-pose.Position,pose.Rotation*Vector3.right);
                    float y=N.Vector3.Dot(a-pose.Position,pose.Rotation*Vector3.up);
                    if(y>=0&&y<5.5f){
                        clear++;
                        for(int j=0;j<=14;j++)Require(Math.Abs(SortPlan78.X(s,j)-x)>1.98f,
                            "obstruction "+j+" "+x+" "+y+" at "+s);
                    }
                }
                if(write){
                    output.Write(a.x);output.Write(a.y);output.Write(a.z);
                    var c=cols[i];output.Write(c.r);output.Write(c.g);output.Write(c.b);output.Write(c.a);
                }
            }
            for(int i=0;i<ix.Count;i+=3){
                int a=ix[i],b=ix[i+1],c=ix[i+2];
                Require(Vector3.Cross(pts[b]-pts[a],pts[c]-pts[a]).sqrMagnitude>1e-15,"zero area");
                if(write){output.Write(a);output.Write(b);output.Write(c);}
            }
        }
        public static void Main(string[] args){
            line=new RailRoute();
            var m=new SceneryMesh(new List<Mesh>());
            if(args.Length>0)output=new BinaryWriter(File.Create(args[0]));
            for(int start=3180;start<5180;start+=100){
                SortFabric78.Tracks(m,line,start,true);m.Capture(0);
                SortFabric78.Tracks(m,line,start,false);m.Capture(1);
                SortFabric78.Buildings(m,line,start);m.Capture(2);
            }
            float worst=0;
            for(int lane=1;lane<=14;lane++){
                double length=3180;
                var prev=SortTrack78.Pose(line,3180,lane);
                for(int j=3181;j<=5180;j++){
                    var next=SortTrack78.Pose(line,j,lane);
                    length+=(next.Position-prev.Position).magnitude;
                    prev=next;
                    worst=Math.Max(worst,Math.Abs((float)length-SortPlan78.Arc(lane,j)));
                }
                for(int i=0;i<SortPlan78.Stored(lane);i+=6){
                    int n=Math.Min(6,SortPlan78.Stored(lane)-i);
                    SortFabric78.Stack(m,line,lane,i,n,true);m.Capture(3);
                    SortFabric78.Stack(m,line,lane,i,n,false);m.Capture(4);
                }
            }
            for(int i=0;i<4;i++){
                m.Frame(SortTrack78.Pose(line,4420-i*15.2f,10));
                if(i==0)SortFabric78.Engine(m);else SortFabric78.Car(m,'P',i,true);
                m.Capture(5);
            }
            Console.WriteLine($"PASS {sets} geometry batches / {total} vertices; peak {peak} vertices per mesh, no invalid triangles");
            Console.WriteLine($"PASS near/far triangles: tracks {count[0]}/{count[1]}, static stock {count[3]}/{count[4]}; infrastructure {count[2]}, east crew {count[5]}");
            Console.WriteLine($"PASS {clear} infrastructure vertices in clearance height range, gap over 1.98 m from all axes, worst arc error vs integrated RailRoute {worst:0.000} m");
            Require(worst<.04f,"length");
            if(output!=null){
                output.Write(-1);
                for(int i=2980;i<=5360;i++){
                    var a=line.At(i);var o=a.Position;var v=a.Rotation*Vector3.right;
                    output.Write(o.x);output.Write(o.y);output.Write(o.z);
                    output.Write(v.x);output.Write(v.y);output.Write(v.z);output.Write(MeetPlan.Offset(i));
                }
                output.Dispose();
            }
        }
    }
}
