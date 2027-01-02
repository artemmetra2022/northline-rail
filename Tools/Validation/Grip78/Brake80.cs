// Exercise the actual 215 mesh split, seat, hit test and drag callbacks.
// Only Unity mesh uploading, surrounding panels and unrelated trains are stubbed.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEngine;
namespace RailSim {
    partial class Brake80 {
        sealed class Unit {
            public Transform body=new GameObject("cab").transform,lever215;
            public Transform[] part=new Transform[197];
        }
        readonly Unit[] sections={new Unit(),new Unit()};
        Transform Body(bool rear)=>sections[rear?1:0].body;
        FleetDrive35 run;
        List<Mesh> meshes=new List<Mesh>();
        bool AnchorChs(bool rear,int key,out Vector3 pos)=>throw new Exception("ChS");
        static void Q(bool ok,string msg){if(!ok)throw new Exception(msg);}
        void Load(string root){
            using var b=new BinaryReader(new GZipStream(File.OpenRead(Path.Combine(root,"Ermak","stock.bytes")),CompressionMode.Decompress));
            Q(b.ReadInt32()==0x30314c56,"stock");
            int count=b.ReadInt32();
            for(int i=0;i<count;i++){
                int id=b.ReadInt32();
                var pivot=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
                int size=b.ReadInt32(),slots=b.ReadInt32();
                bool use=keys62.Contains(id)&&id!=0;
                var mesh=use?new Mesh{vertices=new Vector3[size]}:null;
                Vector3 lo=Vector3.one*999,hi=Vector3.one*(-999);
                for(int j=0;j<size;j++){
                    var v=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
                    if(use){
                        mesh.vertices[j]=v;
                        lo=new Vector3(Math.Min(lo.x,v.x),Math.Min(lo.y,v.y),Math.Min(lo.z,v.z));
                        hi=new Vector3(Math.Max(hi.x,v.x),Math.Max(hi.y,v.y),Math.Max(hi.z,v.z));
                    }
                    for(int n=0;n<5;n++)b.ReadSingle();
                }
                for(int j=0;j<slots;j++){
                    int tex=b.ReadInt32(),kind=b.ReadInt32(),n=b.ReadInt32();
                    if(id!=25){b.ReadBytes(n*2);continue;}
                    Q(tex==78&&kind==0&&slots==1,"215 material");
                    var tri=new List<int>();
                    for(int k=0;k<n;k++)tri.Add(b.ReadUInt16());
                    mesh.SetTriangles(tri,0);
                    Separate215(mesh);
                    int[] grip=lever215.triangles,fixedBody=mesh.triangles;
                    Q(grip.Length==312&&fixedBody.Length==1194&&!grip.Intersect(fixedBody).Any(),"mesh separation");
                    Q(grip.Concat(fixedBody).OrderBy(a=>a).SequenceEqual(tri.OrderBy(a=>a)),"lost/duplicated vertices");
                    Q(grip.Min(k=>mesh.vertices[k].y)>.004f,"base collision");
                }
                if(!use)continue;
                mesh.bounds=new Bounds((lo+hi)*.5f,hi-lo);
                foreach(var u in sections){
                    var t=u.part[id]=new GameObject("part",typeof(MeshFilter)).transform;
                    t.SetParent(u.body,false);t.localPosition=pivot;
                    t.gameObject.GetComponent<MeshFilter>().sharedMesh=mesh;
                    if(id==25){
                        u.lever215=new GameObject("arm").transform;
                        u.lever215.SetParent(t,false);
                    }
                }
            }
        }
        enum FleetPage35 {Driving,Pause}
        FleetPage35 Page=FleetPage35.Driving;
        bool IsCab38=>true;
        FleetDrive35 Run=>run;
        bool Rear38;
        Camera eye=new GameObject("eye").AddComponent<Camera>();
        Brake80 ten58=>this;
        class Stub:UnityEngine.Object {
            public bool Active=true,Sound=false;
            public Transform CabTransform38=>null;
            public Vector3 CabAnchor38(string k,Vector3 l)=>throw new Exception("VL");
            public Vector3 Lever(bool rear,int key)=>throw new Exception("TEM");
            public void DeskHornBegin33(){} public void DeskHornEnd33(bool c){} public void SignalWalker(){}
        }
        Stub Safety=new Stub(),head,tem,sound,Owner;
        void Note38(string s){}
        void Key38(VlKey38 key,bool held)=>throw new Exception("wrong control "+key);
        public void Test(string root){
            Load(root);
            int count=0;
            foreach(var width in new[]{2048,1920,1280}){
                Screen.width=width;eye.pixelHeight=Screen.height=width==2048?936:width==1920?1080:720;
                foreach(bool rear in new[]{false,true})foreach(bool focus in new[]{false,true}){
                    Rear38=rear;
                    run=FleetDrive35.RouteRun(new Consist41("KAUBUPNFUTCGUBP"),rear?3:4,true,rear,false,rear?0:1);
                    var u=sections[rear?1:0];
                    u.body.localRotation=Quaternion.Euler(0,rear?180:0,0);
                    Seat(eye,rear,focus,0,0);
                    var p=u.part;
                    for(int i=0;i<=122;i++){
                        run.SetAux38(i/122f);Present(u,p);
                        var end=p[25].InverseTransformPoint(GripEnd215(rear));
                        var expected=Quaternion.Euler(0,-i,0)*new Vector3(.001f,.0175f,.129f);
                        Q((end-expected).magnitude<.00001f,"215 wrong arc");
                        Q((p[25].localRotation*Vector3.forward-Vector3.forward).magnitude<.00001f,"rotating housing");
                        if(i==122)Q(end.x<-.10f&&end.z<-.06f,"must point toward driver");
                    }
                    for(int step=0;step<7;step++)for(int k=0;k<=5;k++){
                        run.EdValve(step);
                        float start=k*.2f,change=k==5?-.2f:.2f;
                        run.SetAux38(start);Present(u,p);
                        Q((p[25].rotation*Vector3.up-Vector3.up).magnitude<.0001f,"tipped");
                        Q(Project38(VlKey38.Aux,out var at,out var radius),"215 outside view");
                        var tip=eye.WorldToScreenPoint(GripEnd215(rear));
                        foreach(var pt in new[]{at,new Vector2(tip.x,tip.y)}){
                            run.SetAux38(start);
                            Q(Pointer801(8,pt,TouchPhase.Began,1),"215 miss");
                            Q(fingers38[8].Key==VlKey38.Aux,"wrong handle");
                            var to=pt-new Vector2(0,change*145);
                            Pointer801(8,to,TouchPhase.Moved,1);
                            Pointer801(8,to,TouchPhase.Ended,1);
                            Q(Math.Abs(run.Aux38-start-change)<.001f&&run.EdStep==step,"notches");
                            count++;
                        }
                    }
                }
            }
            Console.WriteLine($"PASS 215 stock, 104 moving + 398 fixed triangles, {count} 3D drags: both cabs × two views × three screens × six 215 × seven 395 × grip/body");
        }
    }
}
