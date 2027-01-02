#if TIMBER81
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim {
    public sealed partial class RailWorld {
        static Action<RenderParams,Mesh,List<Matrix4x4>> draw81;
        void Starts81(){
            var loaded=new HashSet<int>();
            for(int d=CapePlan.Exit;d<Junction45.LandEnd;d+=100)loaded.Add(d);
            int steps=0,starts=0;
            foreach(bool reverse in new[]{false,true})
            foreach(int mark in new[]{0,ServicePlan.Halt,Line.Terminus,CapePlan.End,Junction45.Grove,
                Junction45.Kamenka,Junction45.Olkhovo,Junction45.Yelovaya,Tunnel49.Start,Tunnel49.End}){
                bool network=mark>=CapePlan.End;
                var path=mark==Junction45.Grove?grove45:spur45;
                using var forest=new VegRender(route,transform,corridor);
                var art=(VegAsset)Get(forest,"assets");
                rear61.Reset();starts++;
                for(int i=0;i<36;i++){
                    int metres=mark+(reverse?-1:1)*i;
                    var seat=Seat(path,metres,reverse);
                    bool free=i>=10&&i<17;
                    var eye=seat.Position+(free?Vector3.up*28:Vector3.zero);
                    Frustum(eye,seat.Rotation*Quaternion.Euler(free?17:0,free?i*45:0,0),64,20f/9);
                    rear61.Follow(metres,186.95f,reverse,free);
                    if(i==19)forest.Restart72();
                    if(i==32)UnityEngine.Object.Destroy(art.Crown81);
                    Time.frameCount++;
                    SystemInfo.supportsInstancing=i!=15;
                    forest.Update(rear61,metres,eye,network?JourneyId.Meet707:JourneyId.Clear,
                        true,0,network?loaded:null,false,Camera.main);
                    if(forest.VisibleStands<=0||i==15&&Meter.near!=0)throw new Exception("cold start fallback");
                    foreach(DictionaryEntry pair in (IDictionary)Get(forest,"cache")){
                        var r=(MeshRenderer)Get(pair.Value,"cards");
                        if(r&&r.enabled&&r.sharedMaterial!=(i<32?art.Crown81:art.Cards))
                            throw new Exception("mixed lens or missing fallback");
                    }
                    steps++;
                }
            }
            Console.WriteLine($"PASS {starts} cold starts, {steps} frames: both cabs, free camera, portals, restore, no instancing, missing new material");
        }
        void Test81(string folder){
            Starts81();
            using var forest=new VegRender(route,transform,corridor);
            var art=(VegAsset)Get(forest,"assets");
            if(!forest.CanCompare81||art.Crowns81!=art.Crown81.mainTexture||art.Atlas!=art.Timber81.mainTexture)
                throw new Exception("new tree material unavailable");
            using(var f=new BinaryWriter(File.Create(Path.Combine(folder,"trees81.bin")))){
                for(int species=0;species<5;species++){
                    var mesh=art.Models81[species];
                    var old=art.Meshes[species,0];
                    if(old.vertices.Length!=mesh.vertices.Length||old.triangles.Length!=mesh.triangles.Length)
                        throw new Exception("lost detail");
                    f.Write(mesh.vertices.Length);f.Write(mesh.triangles.Length);
                    for(int i=0;i<mesh.vertices.Length;i++){
                        if(!mesh.vertices[i].Equals(old.vertices[i]))throw new Exception("rest shape changed");
                        var c=mesh.colors32[i];
                        f.Write(c.r);f.Write(c.g);f.Write(c.b);f.Write(c.a);
                        f.Write(mesh.uv[i].x);f.Write(mesh.uv[i].y);
                    }
                    if(species>=3){
                        var bare=(Vector3[])Get(mesh,"axes");
                        if(bare.Length!=mesh.vertices.Length)throw new Exception("incomplete winter skeleton");
                        foreach(var p in bare){f.Write(p.x);f.Write(p.y);f.Write(p.z);}
                    }
                    for(int i=0;i<mesh.triangles.Length;i+=3){
                        int a=mesh.triangles[i];int b=mesh.triangles[i+1];int c=mesh.triangles[i+2];
                        if(mesh.colors32[a].a!=mesh.colors32[b].a||mesh.colors32[a].a!=mesh.colors32[c].a)
                            throw new Exception("mixed UV tile");
                    }
                }
                foreach(var field in new[]{"basis","rectangle"})
                foreach(var v in (Vector4[])Get(art,field)){f.Write(v.x);f.Write(v.y);f.Write(v.z);f.Write(v.w);}
            }
            foreach(int s in new[]{5900,6950,7048,7150,7250}){
                for(int i=0;i<140;i++)Go(s,true,false,false,false);
                var seat=Seat(spur45,s,false);
                var eye=seat.Position;
                void Step(){Time.frameCount++;forest.Update(rear61,s,eye,JourneyId.Meet707,true,0,loaded45,false,Camera.main);}
                for(int i=0;i<18;i++)Step();
                int cards=0,detail=0;
                foreach(bool old in new[]{true,false}){
                    forest.Original81=old;
                    using var f=new BinaryWriter(new BufferedStream(File.Create(Path.Combine(folder,s+"-"+(old?80:81)+".bin")),1048576));
                    void V(Vector3 v){f.Write(v.x);f.Write(v.y);f.Write(v.z);}
                    V(eye);V(seat.Rotation*Vector3.forward);
                    f.Write(rear61.Tail);f.Write(rear61.Behind(0)-rear61.Behind(1));f.Write(rear61.Reserve);
                    int n=0,c=0;
                    draw81=(rp,mesh,batch)=>{
                        bool wood=rp.material==art.Timber81;
                        int species=-1,level=0;
                        if(wood)species=Array.IndexOf(art.Models81,mesh);
                        else for(int i=0;i<8;i++)for(int l=0;l<3;l++)if(art.Meshes[i,l]==mesh){species=i;level=l;}
                        if(species<0||wood!=(!old&&species<5))throw new Exception("mesh binding");
                        foreach(var m in batch){
                            f.Write(species);f.Write(level);f.Write((int)rp.shadowCastingMode);
                            f.Write(m.m00);f.Write(m.m20);f.Write(m.m11);
                            V(new Vector3(m.m03,m.m13,m.m23));n++;
                        }
                    };
                    Step();draw81=null;f.Write(-1);
                    foreach(DictionaryEntry pair in (IDictionary)Get(forest,"cache")){
                        var stand=pair.Value;
                        var r=(MeshRenderer)Get(stand,"cards");
                        if(!r||!r.enabled)continue;
                        if(r.sharedMaterial!=(old?art.Cards:art.Crown81))throw new Exception("stale test material");
                        var m=(Mesh)Get(stand,"mesh");
                        if(!GeometryUtility.TestPlanesAABB(planes,m.bounds))continue;
                        int len=m.vertexCount==0?m.vertices.Length:m.vertexCount;
                        var axes=(Vector3[])Get(m,"axes");
                        f.Write(len);
                        for(int i=m.firstVertex;i<m.firstVertex+len;i++){
                            V(m.vertices[i]);V(axes[i]);f.Write(m.uv[i].x);f.Write(m.uv[i].y);
                        }
                        c+=len/12;
                    }
                    f.Write(-1);
                    if(old){cards=c;detail=n;}
                    if(c==0||n==0||cards!=c||detail!=n)throw new Exception("pair differs");
                }
                var a=File.ReadAllBytes(Path.Combine(folder,s+"-80.bin"));
                var b=File.ReadAllBytes(Path.Combine(folder,s+"-81.bin"));
                if(!a.AsSpan().SequenceEqual(b))throw new Exception("A/B inputs do not match");
                Console.WriteLine($"PASS {s}: {cards} retained, {detail} instances, identical root+matrix stream");
                // Shared, identical background: world-coordinate geometry only.
                using(var f=new BinaryWriter(new BufferedStream(File.Create(Path.Combine(folder,s+"-scene.bin")),1048576))){
                    foreach(var r in MeshRenderer.all){
                        if(!r.enabled||!r.gameObject.activeInHierarchy)continue;
                        var mesh=r.GetComponent<MeshFilter>().peek;
                        if(!mesh||mesh.triangles==null||mesh.colors32==null||mesh.normals==null)continue;
                        string name=r.gameObject.name;
                        if(name.Contains("45")||name.Contains("Лес")||name.Contains("meadow")||name.Contains("Meadow"))continue;
                        if(!GeometryUtility.TestPlanesAABB(planes,mesh.bounds)||mesh.bounds.SqrDistance(eye)>700*700)continue;
                        f.Write(mesh.vertices.Length);f.Write(mesh.triangles.Length);
                        for(int i=0;i<mesh.vertices.Length;i++){
                            var v=mesh.vertices[i];f.Write(v.x);f.Write(v.y);f.Write(v.z);
                            v=mesh.normals[i];f.Write(v.x);f.Write(v.y);f.Write(v.z);
                            var c=mesh.colors32[i];f.Write(c.r);f.Write(c.g);f.Write(c.b);f.Write(c.a);
                        }
                        foreach(int j in mesh.triangles)f.Write(j);
                    }
                }
            }
        }
    }
}
#endif
