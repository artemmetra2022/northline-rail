using System;
using System.Linq;
using System.IO;
using UnityEngine;
namespace RailSim
{
    internal static class FreightRigProof35
    {
        static int checks;static void Q(bool ok,string s){checks++;if(!ok)throw new Exception(s);}
        static Transform N(Transform p,string name)=>p.children.Single(t=>t.gameObject.name==name);
        static void Near(Vector3 a,Vector3 b,float t,string w)=>Q((a-b).magnitude<t,w+" error "+(a-b).magnitude);
        static TrackPose Straight(float m)=>new TrackPose(new Vector3(0,0,m),Quaternion.identity);
        static Mesh M(Transform t)=>t.GetComponent<MeshFilter>().sharedMesh;
        static void Check(FreightRig35 car,bool isGondola,Func<float,TrackPose> track,float centre,float spin)
        {
            var profile=FreightDimensions35.Profile(isGondola?"Gondola":"Tank");var root=car.Body.parent;var f=N(root,"Front");var r=N(root,"Rear");var tf=track(centre+profile.HalfBase);var tr=track(centre-profile.HalfBase);
            Near(f.position,tf.Position,.0005f,"front pivot");Near(r.position,tr.Position,.0005f,"rear pivot");Near(car.Body.position,(tf.Position+tr.Position)*.5f,.0005f,"body centroid");
            Near(f.rotation*Vector3.forward,tf.Rotation*Vector3.forward,.0005f,"front direction");Near(r.rotation*Vector3.forward,tr.Rotation*Vector3.forward,.0005f,"rear direction");
            for(int i=0;i<4;i++){var ax=N(i<2?f:r,"Axle"+i);Q(ax.gameObject.activeInHierarchy,"axle not active");Near(ax.localPosition,new Vector3(0,profile.Radius,profile.Offsets[i]),.0002f,"axle pivot");var m=M(ax);Q(m.triangles.Length>=3&&m.uv.Length==m.positions.Length,"mesh");
                int key=m.triangles[m.triangles.Length-1];var witness=m.positions[key];Q(Math.Abs(witness.x)>.6f&&Math.Sqrt(witness.y*witness.y+witness.z*witness.z)>.30f,"last physical paint witness");
                var local=ax.parent.InverseTransformPoint(ax.TransformPoint(witness))-ax.localPosition;Near(local,RollingStock.WheelSpin(spin,profile.Radius)*witness,.0025f,"absolute wheel phase");}
        }
        public static void Main(string[] args)
        {
            Resources.Directory=Path.Combine(args[0],"Assets/Rail/World/Resources");Q(FreightRig35.Available&&FreightRig35.Available,"small manifest cached");
            var route=new RailRoute();Func<float,TrackPose> main=route.At,op=s=>PassingAlignment.West(route,s);
            foreach(string k in new[]{"Tank","Gondola"})
            {
                var root=new GameObject("proof").transform;bool isGondola=k=="Gondola";var car=new FreightRig35(root,k);var same=new FreightRig35(root,k);
                Q(car.Length>12&&car.Length<14,"pitch");Q(car.Body.GetComponent<MeshFilter>().sharedMesh==same.Body.GetComponent<MeshFilter>().sharedMesh,"shared mesh");Q(car.Body.GetComponent<MeshRenderer>().sharedMaterial==same.Body.GetComponent<MeshRenderer>().sharedMaterial,"shared material");Q(car.Body.GetComponent<MeshRenderer>().sharedMaterial.numbers["_Metallic"]==0,"matte fallback");
                if(isGondola)Q(car.Body.GetComponent<MeshRenderer>().sharedMaterial.tex.ContainsKey("_BumpMap"),"real normal atlas binding");
                foreach(var track in new Func<float,TrackPose>[]{Straight,main,op})
                foreach(float c in new[]{45f,232.19f,1100.77f,3407.8f,3801.7f})
                foreach(bool ultra in new[]{false,true})
                {
                    var p=track(c).Position;int[] tris=new int[3];int li=0;
                    foreach(float dist in new[]{0f,75f,300f})
                    {
                        Vector3 eye=p+new Vector3(dist,3,0);
                        foreach(float dd in new[]{0f,13.4f,13.4f,-7.2f})
                        {car.Present(track,c,dd,eye,ultra,true);Check(car,isGondola,track,c,dd);if(isGondola){Q(N(car.Body,"Coal").gameObject.activeSelf,"loaded");car.Present(track,c,dd,eye,ultra,false);Q(!N(car.Body,"Coal").gameObject.activeSelf,"empty");}}
                        tris[li++]=M(car.Body).triangles.Length;
                    }
                    Q(tris[0]>tris[1]&&tris[1]>tris[2],"three real LODs");car.Present(track,c,0,p+new Vector3(2500,0,0),ultra,true);Q(!car.Body.parent.gameObject.activeSelf,"cull");car.Present(track,c,9,p,ultra,true);Q(car.Body.gameObject.activeInHierarchy,"reactivate");
                }
                car.Dispose();same.Dispose();Console.WriteLine("PASS "+k+" shared material/meshes, 3 poses (straight, main, meeting), 5 positions, 3 real LODs, 4 wheelsets, stop/reverse/absolute spin and cargo/cull.");
            }
            Console.WriteLine("PASS "+checks+" rig assertions, actual model geometry plus C# Unity vector/mesh adapter.");
        }
    }
}
