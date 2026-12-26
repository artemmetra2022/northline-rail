using System;
using System.IO;
using UnityEngine;
using RailSim;
using RailSim.Editor;
internal static class CollectorGeometryAudit35 {
 static bool[] Flags(int[] ranges,int count){bool[] b=new bool[count];for(int i=0;i<ranges.Length;i+=2)for(int j=ranges[i];j<ranges[i]+ranges[i+1];j++)b[j]=true;return b;}
 static bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
 static bool Vertex(Mesh mesh,int i,Vector3 p,Vector3 n,Vector2 uv,bool head,float top){
 var offset=head?new Vector3(0,top,PantographGeometry35.ShoeZ):Vector3.zero;
 return Same(mesh.vertices[i],p-offset)&&Same(mesh.normals[i],n)&&mesh.uv[i].x==uv.x&&mesh.uv[i].y==uv.y;}
 internal static void ReadBody(BinaryReader raw,StockModel model,StockModel.Part part,string name,int count,Action<bool,string> check,ref int vertices,ref int tris,ref double cosine,ref double area){
 var body=part.Mesh;var raised=model.TrafficCollectorRaised;var head=model.PlayerCollectorHead;
 check(body==model.PlayerCollectorBody&&body!=raised&&raised!=head&&head!=body&&raised.BoundsCalculated&&head.BoundsCalculated,"shared split bodies "+name);
 var rm=name=="EP20"?CollectorMask35.RemoveNear:name=="EP20Mid"?CollectorMask35.RemoveMid:CollectorMask35.RemoveFar;
 var hm=name=="EP20"?CollectorMask35.HeadNear:name=="EP20Mid"?CollectorMask35.HeadMid:CollectorMask35.HeadFar;
 var pos=new Vector3[count];var norm=new Vector3[count];var uv=new Vector2[count];
 for(int i=0;i<count;i++){pos[i]=new Vector3(raw.ReadSingle(),raw.ReadSingle(),raw.ReadSingle());float nx=raw.ReadSingle(),ny=raw.ReadSingle(),nz=raw.ReadSingle();norm[i]=new Vector3(-ny,nz,nx);uv[i]=new Vector2(raw.ReadSingle(),raw.ReadSingle());}
 int slots=raw.ReadInt32();check(slots==body.subMeshCount&&slots==raised.subMeshCount&&slots==head.subMeshCount,"split slots");
 var ids=new int[slots][];float top=float.NegativeInfinity;
 for(int j=0;j<slots;j++){check(raw.ReadString()==part.Materials[j],"split material order");int n=raw.ReadInt32();ids[j]=new int[n];for(int k=0;k<n;k++)ids[j][k]=raw.ReadInt32();bool[] h=Flags(hm[j],n/3);for(int t=0;t<n/3;t++)if(h[t])for(int j2=0;j2<3;j2++)top=Math.Max(top,pos[ids[j][3*t+j2]].y);}
 check(top>6.09f&&top<6.12f,"head height bound "+name);
 int removed=0,headTri=0;
 for(int j=0;j<slots;j++){var a=body.Indices(j);var b=raised.Indices(j);var c=head.Indices(j);var old=ids[j];bool[] r=Flags(rm[j],old.Length/3),h=Flags(hm[j],old.Length/3);int ia=0,ib=0,ic=0,bad=0;
 check(a.Length+b.Length==old.Length,"split triangle count exactly restored");
 for(int t=0;t<old.Length/3;t++){
 var m=r[t]?raised:body;var indices=r[t]?b:a;int start=r[t]?ib:ia;if(r[t]){ib+=3;removed++;}else ia+=3;
 for(int k=0;k<3;k++){int src=old[t*3+k];if(!Vertex(m,indices[start+k],pos[src],norm[src],uv[src],false,top))bad++;if(h[t]){if(!r[t]||!Vertex(head,c[ic++],pos[src],norm[src],uv[src],true,top))bad++;}}
 if(h[t])headTri++;var p=m.vertices[indices[start]];var q=m.vertices[indices[start+1]];var s=m.vertices[indices[start+2]];
 double ux=q.x-p.x,uy=q.y-p.y,uz=q.z-p.z,vx=s.x-p.x,vy=s.y-p.y,vz=s.z-p.z;double fx=uz*vy-uy*vz,fy=ux*vz-uz*vx,fz=uy*vx-ux*vy,mag=Math.Sqrt(fx*fx+fy*fy+fz*fz);
 var an=m.normals[indices[start]];var bn=m.normals[indices[start+1]];var cn=m.normals[indices[start+2]];double nx=an.x+bn.x+cn.x,ny=an.y+bn.y+cn.y,nz=an.z+bn.z+cn.z,len=Math.Sqrt(nx*nx+ny*ny+nz*nz);
 if(mag>=1e-9&&len>=1e-9){area+=mag;cosine+=(fx*nx+fy*ny+fz*nz)/len;}
 }
 check(bad==0&&ia==a.Length&&ib==b.Length&&ic==c.Length,"split position/normal/UV/winding source mismatch "+name);tris+=old.Length/3;}
 vertices+=count;
 long Raw(Mesh m){long n=(long)m.vertexCount*32;for(int j=0;j<m.subMeshCount;j++)n+=(long)m.Indices(j).Length*(m.vertexCount>65535?4:2);return n;}
 Console.WriteLine($"COLLECTOR35 {name}: exact body+raised triangle multiset; removed={removed}, head={headTri}; raw GPU shared body={Raw(body)} B, full raised={Raw(raised)} B, head={Raw(head)} B");
 }
}
