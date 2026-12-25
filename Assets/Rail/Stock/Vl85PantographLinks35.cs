using System;
using UnityEngine;
namespace RailSim {
 // Original game linkage. Rigid visual arms with a folded/raised solution, not maintenance instructions.
 internal sealed class Vl85PantographLinks35:IDisposable {
 readonly Transform node;readonly Mesh mesh;readonly Vector3[] verts=new Vector3[14*24],normals=new Vector3[14*24];readonly int[] ids=new int[14*36];
 readonly float centre;int beam;float last=float.NaN;bool assigned;
 internal Vl85PantographLinks35(Transform owner,Material material,bool rear){
 centre=rear?-Vl85Rig35.ShoeZ:Vl85Rig35.ShoeZ;node=new GameObject("Игровые сочленённые рычаги").transform;node.SetParent(owner,false);mesh=new Mesh{name="VL85 procedural pantograph links"};mesh.MarkDynamic();node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
 for(int b=0;b<14;b++)for(int f=0;f<6;f++){int p=b*24+f*4,k=b*36+f*6;ids[k]=p;ids[k+1]=p+1;ids[k+2]=p+2;ids[k+3]=p;ids[k+4]=p+2;ids[k+5]=p+3;}SetHeight(Vl85Rig35.Folded);}
 internal void SetHeight(float top){
 if(!float.IsNaN(last)&&Mathf.Abs(last-top)<.0002f)return;last=top;beam=0;const float bottom=4.470f,length=1.18f;float upper=top-.280f,delta=Mathf.Max(.035f,upper-bottom),run=Mathf.Sqrt(Mathf.Max(.02f,length*length-delta*delta*.25f)),mid=bottom+delta*.5f;
 for(int side=-1;side<=1;side+=2)for(int end=-1;end<=1;end+=2){
 var a=new Vector3(side*.43f,bottom,centre+end*.08f);var b=new Vector3(side*.43f,mid,centre+end*(.08f+run));var c=new Vector3(side*.43f,upper,centre+end*.08f);Add(a,b,.055f,.055f);Add(b,c,.050f,.050f);}
 for(int end=-1;end<=1;end+=2){Add(new Vector3(-.44f,bottom,centre+end*.08f),new Vector3(.44f,bottom,centre+end*.08f),.055f,.054f);Add(new Vector3(-.44f,mid,centre+end*(.08f+run)),new Vector3(.44f,mid,centre+end*(.08f+run)),.052f,.052f);Add(new Vector3(-.44f,upper,centre+end*.08f),new Vector3(.44f,upper,centre+end*.08f),.052f,.052f);}
 mesh.vertices=verts;mesh.normals=normals;if(!assigned){mesh.triangles=ids;assigned=true;}mesh.RecalculateBounds();}
 void Add(Vector3 a,Vector3 b,float w,float h){var z=(b-a)*.5f;var x=Vector3.Cross(Vector3.up,z);x=(x.sqrMagnitude<1e-8f?Vector3.right:x.normalized)*(w*.5f);Vector3 y=Vector3.Cross(z,x).normalized*(h*.5f),o=a+z;Vector3 p=o-x-z,q=o-x+z,r=o+x+z,s=o+x-z;int i=beam++*24;Face(i,p+y,q+y,r+y,s+y);Face(i+4,p-y,s-y,r-y,q-y);Face(i+8,p-y,p+y,s+y,s-y);Face(i+12,s-y,s+y,r+y,r-y);Face(i+16,r-y,r+y,q+y,q-y);Face(i+20,q-y,q+y,p+y,p-y);}
 void Face(int i,Vector3 a,Vector3 b,Vector3 c,Vector3 d){var n=Vector3.Cross(b-a,c-a).normalized;verts[i]=a;verts[i+1]=b;verts[i+2]=c;verts[i+3]=d;for(int j=0;j<4;j++)normals[i+j]=n;}
 public void Dispose(){if(mesh)UnityEngine.Object.Destroy(mesh);if(node)UnityEngine.Object.Destroy(node.gameObject);}
 }
}
