using System;
using System.Numerics;
namespace RailSim {
 public static class PantographGeometry35 {
 public const float ShoeZ=8.801f,StripZ=ShoeZ+.133f,WireHeight=6.10f,WireHalfThickness=.011f,FoldedHeight=5.075f,Stroke=WireHeight-WireHalfThickness-FoldedHeight,ContactTolerance=.015f,ShoeHalfWidth=.655f;
 public const float ShedWire=-1050f;
 public const float MinWire=-350f,BaseWireEnd=3650f,CoastWireEnd=5450f,MinSpringHeight=6.03f,MaxSpringHeight=6.15f;
 const float HalfBase=6.765f; const int Origin=600; static readonly Vector3[] Points=CreatePoints();
 public static float Gap(float travel)=>(1f-Math.Min(1,Math.Max(0,travel)))*Stroke;
 public readonly struct ContactSample {
 public readonly float X,Y,Gap; public readonly bool WirePresent,InContact;
 internal ContactSample(float x,float y,float gap,bool present){X=x;Y=y;Gap=gap;WirePresent=present;InContact=present&&Math.Abs(x)<=ShoeHalfWidth&&y>=MinSpringHeight&&y<=MaxSpringHeight&&gap<=ContactTolerance;}
 }
 static bool Finite(float a)=>!float.IsNaN(a)&&!float.IsInfinity(a);
 public static bool HasContact(JourneyId j,float position,float travel)=>ContactAt(j,position,travel).InContact;
 public static ContactSample ContactAt(JourneyId j,float position,float travel,float extension=0,bool branch=false,float halfBase=HalfBase,float strip=StripZ){
 float gap=Gap(travel),s=position+strip;float last=extension>0?extension:j==JourneyId.Coast705||j==JourneyId.Meet707?CoastWireEnd:BaseWireEnd;
 float first=extension>CoastWireEnd?ShedWire:MinWire;
 if(!ServicePlan.Valid(j)||!Finite(position)||!Finite(travel)||s<first||s>last)return new ContactSample(0,0,gap,false);
 var front=At(position+halfBase,branch);var rear=At(position-halfBase,branch);var basis=Vector3.Normalize(front-rear);
 var right=Vector3.Normalize(Vector3.Cross(Up(position+halfBase)+Up(position-halfBase),basis));var up=Vector3.Cross(basis,right);var center=(front+rear)*.5f;
 int span=(int)Math.Floor(s/50)*50;float best=float.PositiveInfinity;var found=Vector3.Zero;
 for(int d=span-50;d<=span+50;d+=50){if(d<first||d+50>last)continue;float x=d%100==0?.21f:-.21f;var p=Wire(d,x,branch);var q=Wire(d+50,-x,branch);var axis=q-p;var cross=Vector3.Normalize(Vector3.Cross(Vector3.UnitY,axis));var down=-Vector3.Normalize(Vector3.Cross(axis,cross))*WireHalfThickness;p+=down-center;q+=down-center;float z0=Vector3.Dot(p,basis),z1=Vector3.Dot(q,basis);float t=(strip-z0)/(z1-z0),clamped=Math.Min(1,Math.Max(0,t)),e=Math.Abs(t-clamped);if(e<best){best=e;found=Vector3.Lerp(p,q,clamped);}}
 return new ContactSample(Vector3.Dot(found,right),Vector3.Dot(found,up),gap,best<.0002f);
 }
 static Vector3 Wire(float s,float x,bool branch){
 if(s>Junction45.Toe){
 Junction45.Offset(s,out _,out _,out float yaw,false,branch);
 return At(s,branch)+new Vector3((float)Math.Cos(yaw)*x,WireHeight,-(float)Math.Sin(yaw)*x);
 }
 return At(s)+Right(s)*x+Up(s)*WireHeight;
 }
 static Vector3 At(float s,bool branch=false){
 if(s< -Origin)return Points[0]+Forward(-Origin)*(s+Origin);
 if(s>Junction45.Toe){
 Junction45.Offset(s,out float x,out float dz,out _,false,branch);
 return Points[Origin+Junction45.Toe]+new Vector3(x,0,s-Junction45.Toe+dz);
 }
 float t=Math.Min(Points.Length-1,Math.Max(0,s+Origin));int i=Math.Min((int)t,Points.Length-2);return Vector3.Lerp(Points[i],Points[i+1],t-i);}
 static Vector3[] CreatePoints(){var p=new Vector3[6901];var v=new Vector3(0,0,-Origin);for(int i=0;i<p.Length;i++){p[i]=v;v+=Forward(i-Origin+.5f);}return p;}
 static float Heading(float s){float h=Bend(s,210,1150)*23-Bend(s,1510,1120)*21;if(s>3650)h+=Bend(s,3670,1430)*19;return h*(float)(Math.PI/180);}
 static float Bend(float s,float start,float length){if(s<=start||s>=start+length)return 0;float a=(float)Math.Sin(Math.PI*(s-start)/length);return a*a;}
 static Vector3 Right(float s){float h=Heading(s);return new Vector3((float)Math.Cos(h),0,-(float)Math.Sin(h));}
 static Vector3 Forward(float s){float h=Heading(s),g=Line.Grade(s),c=(float)Math.Sqrt(1-g*g);return new Vector3((float)Math.Sin(h)*c,g,(float)Math.Cos(h)*c);}
 static Vector3 Up(float s){float h=Heading(s),g=Line.Grade(s),c=(float)Math.Sqrt(1-g*g);return new Vector3(-(float)Math.Sin(h)*g,c,-(float)Math.Cos(h)*g);}
 }
}
