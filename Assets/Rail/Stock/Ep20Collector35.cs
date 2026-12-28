using UnityEngine;
namespace RailSim {
 internal sealed class Ep20Collector35 {
 readonly Transform body,head;readonly MeshFilter headFilter;readonly Mesh[] levels;readonly Mesh links;static Material metal;bool built;
 readonly Vector3[] vertices=new Vector3[12*24],normals=new Vector3[12*24];readonly int[] indices=new int[12*36];
 int box,detail=-1;float lastTop=float.NaN;public float CurrentGap{get;private set;}
 internal Ep20Collector35(Transform body,StockModel[] models,Material[] headMaterials){
 this.body=body;levels=new Mesh[3];for(int i=0;i<3;i++)levels[i]=models[i].PlayerCollectorHead;
 head=Node(body,"EP20 movable original collector head");headFilter=head.gameObject.AddComponent<MeshFilter>();headFilter.sharedMesh=levels[0];
 head.gameObject.AddComponent<MeshRenderer>().sharedMaterials=headMaterials;
 Transform linksNode=Node(body,"EP20 articulated collector links");links=new Mesh{name="EP20 articulated collector links"};links.MarkDynamic();
 linksNode.gameObject.AddComponent<MeshFilter>().sharedMesh=links;
 if(!metal)metal=Art.Surface("Токоприёмник • рама",new Color(.31f,.32f,.32f),.68f,.42f);linksNode.gameObject.AddComponent<MeshRenderer>().sharedMaterial=metal;
 for(int b=0;b<12;b++)for(int face=0;face<6;face++){int v=b*24+face*4,t=b*36+face*6;indices[t]=v;indices[t+1]=v+1;indices[t+2]=v+2;indices[t+3]=v;indices[t+4]=v+2;indices[t+5]=v+3;}
 SetHeight(PantographGeometry35.WireHeight-PantographGeometry35.WireHalfThickness);
 }
 internal void Dispose(){if(links)Object.Destroy(links); /* Art owns the shared finish. */}
 static Transform Node(Transform p,string name){var t=new GameObject(name).transform;t.SetParent(p,false);return t;}
 internal void SetDetail(int lod){if(lod==detail)return;detail=lod;headFilter.sharedMesh=levels[lod];}
 internal static Vector3 WireBelow(RailRoute route,Transform body,float chainage){
 float s=chainage+PantographGeometry35.StripZ;int span=Mathf.FloorToInt(s/50f)*50;float strip=PantographGeometry35.StripZ;Vector3 result=Vector3.zero;float best=float.PositiveInfinity;
 for(int d=span-50;d<=span+50;d+=50){float x=d%100==0?.21f:-.21f;var a=route.At(d);var b=route.At(d+50);Vector3 p=a.Position+a.Rotation*new Vector3(x,PantographGeometry35.WireHeight,0);Vector3 q=b.Position+b.Rotation*new Vector3(-x,PantographGeometry35.WireHeight,0);Vector3 cross=Vector3.Cross(Vector3.up,q-p).normalized;Vector3 down=-Vector3.Cross(q-p,cross).normalized*PantographGeometry35.WireHalfThickness;p=body.InverseTransformPoint(p+down);q=body.InverseTransformPoint(q+down);float t=(strip-p.z)/(q.z-p.z);float e=Mathf.Abs(t-Mathf.Clamp01(t));if(e<best){best=e;result=Vector3.Lerp(p,q,Mathf.Clamp01(t));}}
 return result;}
 internal Vector3 ContactPoint{get;private set;}
 internal bool Touching{get;private set;}
 internal void Present(RailRoute route,float chainage,float travel,JourneyId journey=JourneyId.Clear){
 float along=chainage+PantographGeometry35.StripZ;
 bool wire=along>=PantographGeometry35.MinWire&&along<=(CapePlan.Coastal(journey)?PantographGeometry35.CoastWireEnd:PantographGeometry35.BaseWireEnd);
 float stroke=PantographGeometry35.Gap(travel);CurrentGap=wire?stroke:float.PositiveInfinity;
 Vector3 local=wire?WireBelow(route,body,chainage):Vector3.zero;
 ContactPoint=body.TransformPoint(local);
 Touching=wire&&Mathf.Abs(local.x)<=PantographGeometry35.ShoeHalfWidth&&stroke<=PantographGeometry35.ContactTolerance
     &&local.y>=PantographGeometry35.MinSpringHeight&&local.y<=PantographGeometry35.MaxSpringHeight;
 float top=wire?Mathf.Clamp(local.y,PantographGeometry35.MinSpringHeight,PantographGeometry35.MaxSpringHeight):PantographGeometry35.MaxSpringHeight;
 SetHeight(top-stroke);
 }
 void SetHeight(float top){if(!float.IsNaN(lastTop)&&Mathf.Abs(top-lastTop)<.00025f)return;lastTop=top;head.localPosition=new Vector3(0,top,PantographGeometry35.ShoeZ);
 Vector2 a=new Vector2(8.932f,4.875f),b=new Vector2(8.932f,top-.10f);float distance=Mathf.Abs(b.y-a.y);const float length=1.67f;
 Vector2 k=new Vector2((a.x+b.x)*.5f-Mathf.Sqrt(Mathf.Max(0,length*length-distance*distance*.25f)),(a.y+b.y)*.5f);
 box=0;for(int side=-1;side<=1;side+=2){Vector3 pivot=P(side*.42f,a),knee=P(side*.34f,k),shoe=P(side*.48f,b);Beam(pivot,knee,.060f,.061f);Beam(knee,shoe,.059f,.056f);Beam(pivot+Vector3.right*(side*.10f),knee+Vector3.right*(side*.10f),.036f,.036f);Beam(P(side*.25f,new Vector2(8.15f,4.906f)),knee,.040f,.041f);}
 Beam(P(-.45f,a),P(.45f,a),.08f,.080f);Beam(P(-.44f,k),P(.44f,k),.072f,.071f);Beam(P(-.48f,b),P(.48f,b),.065f,.064f);Beam(P(-.40f,k),P(.40f,b),.026f,.026f);
 links.vertices=vertices;links.normals=normals;if(!built){links.triangles=indices;built=true;}links.RecalculateBounds();}
 static Vector3 P(float x,Vector2 zy)=>new Vector3(x,zy.y,zy.x);
 void Beam(Vector3 a,Vector3 b,float w,float h){Vector3 z=(b-a)*.5f;Vector3 x=Vector3.Cross(Vector3.up,z).normalized*w*.5f;Vector3 y=Vector3.Cross(z,x).normalized*h*.5f;Vector3 c=(a+b)*.5f;Vector3 p=c-x-z,q=c-x+z,r=c+x+z,s=c+x-z;int i=box++*24;Face(i,p+y,q+y,r+y,s+y);Face(i+4,p-y,s-y,r-y,q-y);Face(i+8,p-y,p+y,s+y,s-y);Face(i+12,s-y,s+y,r+y,r-y);Face(i+16,r-y,r+y,q+y,q-y);Face(i+20,q-y,q+y,p+y,p-y);}
 void Face(int i,Vector3 a,Vector3 b,Vector3 c,Vector3 d){var n=Vector3.Cross(b-a,c-a).normalized;vertices[i]=a;vertices[i+1]=b;vertices[i+2]=c;vertices[i+3]=d;for(int j=0;j<4;j++)normals[i+j]=n;}
 }
}
