using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
namespace RailSim {
    public sealed partial class RailWorld {
        static object Get(object obj,string field)=>obj.GetType().GetField(field,BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance).GetValue(obj);
        internal static Plane[] CameraPlanes=>planes;
        internal static int opaque,shadows,nears;
        internal static ulong instances,casters;
        internal static void Capture(RenderParams rp,Mesh mesh, List<Matrix4x4> batch){
#if TIMBER81
            if(draw81!=null)draw81(rp,mesh,batch);
#endif
            bool color=rp.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            bool shadow=rp.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.Off;
            int n=mesh.triangles.Length/3;
            foreach(var m in batch){
                var root=new Vector3(m.m03,m.m13,m.m23);
                ulong key=Meter.Add(Meter.Add(Meter.Add(Meter.Add((ulong)n,root),m.m00),m.m20),m.m11);
                instances+=key;
                if(shadow){casters+=key;shadows+=n;}
                if(color){opaque+=n;if(shadow)nears++;}
            }
        }
#if WINDOW78
        void Fallback(){
            var loaded=new HashSet<int>();
            for(int d=CapePlan.Exit;d<Junction45.LandEnd;d+=100)loaded.Add(d);
            using var forest=new VegRender(route,transform,corridor);
            var view=Seat(spur45,7100,false);
            Frustum(view.Position,view.Rotation,64,20f/9);
            rear61.Reset();rear61.Follow(7100,186.95f,false,false);
            void Step(bool trim,bool lens=true){
                Time.frameCount++;
                forest.Update(rear61,7100,view.Position,JourneyId.Meet707,true,0,loaded,false,lens?Camera.main:null);
                if(forest.VisibleStands==0||(forest.Skipped78>0)!=trim)throw new Exception("card fallback");
            }
            Step(true);
            for(int i=0;i<16;i++)Step(true);
            forest.Restart72();Step(true);
            Camera.allCamerasCount=2;Step(false);Camera.allCamerasCount=1;Step(true);
            Camera.main.stereoEnabled=true;Step(false);Camera.main.stereoEnabled=false;Step(true);
            Step(false,false);Step(true);
            forest.FullWidth78=true;Step(false);forest.FullWidth78=false;Step(true);
            int bytes=0;
            foreach(DictionaryEntry pair in (IDictionary)Get(forest,"cache")){
                var m=(Mesh)Get(pair.Value,"mesh");
                if(!m||!m.isReadable)continue;
                bytes+=m.vertices.Length*32+m.triangles.Length*(m.vertices.Length>65535?4:2);
                if(m.vertexCount>0&&m.vertexCount<m.vertices.Length)m.isReadable=false;
            }
            forest.FullWidth78=true;Step(false);forest.FullWidth78=false;Step(false);
            if(!(bool)Get(forest,"rangeFailed"))throw new Exception("backend fallback not exercised");
            Console.WriteLine($"PASS card start, restart, stereo, second camera, no driver, control, unreadable fallback; readable payload at 7100: {bytes} B");
        }
#endif
#if VILLAGE78
        void Site(){
            var builder=new SceneryMesh(meshes);
            Klyuchevoy78.Road(builder);
            var road=builder.Take61("lane");
            Klyuchevoy78.Build(builder);
            var lot=builder.Take61("buildings");
            var ground=new Countryside.Sampler(route);
            float min=100,max=0,minVillage=100,peak=0,st=10000,last=0;
            int windows=0;
            foreach(var mesh in new[]{road,lot}){
                if(mesh.vertices.Length>65535)throw new Exception("index budget");
                foreach(var c in mesh.colors32)if(c.a==SceneryMesh.Window)windows++;
                foreach(var p in mesh.vertices){
                    float lo=6950,hi=7550;
                    for(int k=0;k<19;k++){
                        float mid=(lo+hi)*.5f;
                        if(route.At(mid).Position.z<p.z)lo=mid;else hi=mid;
                    }
                    float d=(lo+hi)*.5f,tx=p.x-route.At(d).Position.x;
                    var g=ground.Surface(tx,d);
                    float above=p.y-g.y;
                    if(mesh==road&&Math.Abs(above-.034f)>.003f)throw new Exception("floating/buried lane "+above);
                    if(!Klyuchevoy78.ClearLot(p,d,tx,false))throw new Exception("unprotected lot");
                    float s=d;
                    for(int i=0;i<8;i++){
                        var a=spur45.At(s);
                        s+=Vector3.Dot(p-a.Position,a.Rotation*Vector3.forward);
                    }
                    float offset=-Vector3.Dot(p-spur45.At(s).Position,spur45.At(s).Rotation*Vector3.right);
                    st=Math.Min(st,s);last=Math.Max(last,s);
                    min=Math.Min(min,offset);max=Math.Max(max,offset);
                    if(mesh==lot)minVillage=Math.Min(minVillage,offset);
                    peak=Math.Max(peak,above);
                    if(offset<14||offset>43||s<7000||s>7320||above<-.42f||above>15||!VegPlan.OpenGround(d,tx,2))
                        throw new Exception($"clearance {s} {offset} {above}");
                }
            }
            int triangles=(lot.triangles.Length+road.triangles.Length)/3;
            if(windows==0||triangles>2700)throw new Exception("window / mesh budget");
            Console.WriteLine($"PASS village {triangles} tris ({lot.triangles.Length/3} casters), {st:F1}-{last:F1}, left {min:F2}-{max:F2} m, houses etc. >= {minVillage:F2} m, top {peak:F2} m.");
        }
#endif
        void Forest(){
            var loaded=new HashSet<int>();
            for(int d=CapePlan.Exit;d<Junction45.LandEnd;d+=100)loaded.Add(d);
            using var forest=new VegRender(route,transform,corridor);
            var art=(VegAsset)Get(forest,"assets");
            Console.WriteLine("forest view metres cardsInView cut160 cut240 submittedTrees eligibleTrees draws near nearTris shadowTris eligibleHash instanceHash shadowHash");
            foreach(bool spur in new[]{true,false})
            foreach(int mode in new[]{0,1,2,3})
            foreach(int s in new[]{5800,5900,5950,6000,6500,6850,6950,7000,7048,7100,7150,7200,7250,7350,7500}){
                if(!spur&&s>7100)continue;
                var frame=(spur?spur45:grove45).At(s);
                var rot=frame.Rotation*Quaternion.Euler(0,mode==1?180:0,0);
                var seat=Seat(spur?spur45:grove45,s,mode==1);
                var eye=seat.Position;var view=seat.Rotation;
                float fov=64;
                if(mode==2){
                    var center=frame.Position+Vector3.up*2;
                    var angle=rot*Quaternion.Euler(-17,55,0);
                    eye=center+angle*Vector3.forward*36;
                    view=Quaternion.LookRotation(center-eye);fov=49;
                }else if(mode==3){
                    eye=frame.Position+rot*new Vector3(0,35,0);
                    view=rot*Quaternion.Euler(14,spur?-90:90,0);fov=60;
                }
                Frustum(eye,view,fov,20f/9);
                rear61.Reset();rear61.Follow(s,186.95f,mode==1,mode>=2);
                for(int i=0;i<16;i++){
                    opaque=shadows=nears=0;instances=casters=0;
                    Time.frameCount++;
                    forest.Update(rear61,s,eye,JourneyId.Meet707,true,0,loaded,false,Camera.main);
                }
                int[] nsite=new int[4],faces=new int[4];
                int visible=0,lost160=0,lost240=0,total=0,eligible=0,calls=0;
                ulong hash=0;
                int[] groups={1,2,3,4,6,8};
                int[] submittedBins=new int[groups.Length],callsBins=new int[groups.Length];
                foreach(DictionaryEntry pair in (IDictionary)Get(forest,"cache")){
                    var stand=pair.Value;
                    var r=(MeshRenderer)Get(stand,"cards");
                    if(!r||!r.enabled)continue;
                    var m=(Mesh)Get(stand,"mesh");
                    bool submitted=GeometryUtility.TestPlanesAABB(planes,m.bounds);
                    int length=m.vertexCount==0?m.vertices.Length:m.vertexCount;
                    var retained=new HashSet<Vector3>();
                    if(submitted){
                        total+=length/12;calls++;
                        for(int t=m.firstVertex;t<m.firstVertex+length;t+=12)retained.Add(m.vertices[t]);
                    }
                    var list=(Array)Get(stand,"plants");
                    Bounds[,] boxes=new Bounds[groups.Length,8];int[,] sizes=new int[groups.Length,8];
                    for(int i=0;i<(int)Get(stand,"count");i++){
                        var item=list.GetValue(i);
                        var p=(VegPlan.Plant)Get(item,"Plant");
                        if(p.Shrub)continue;
                        var root=(Vector3)Get(item,"Root");
                        for(int j=0;j<groups.Length;j++){
                            int index=Mathf.Clamp((int)(((root.x-m.bounds.center.x)/m.bounds.size.x+.5f)*groups[j]),0,groups[j]-1);
                            if(sizes[j,index]++==0)boxes[j,index]=new Bounds(root,Vector3.zero);
                            for(int l=1;l<3;l++){
                                var ext=art.Extents[p.Species,l];
                                float pad=ext.x*p.Height*p.Width;
                                boxes[j,index].Encapsulate(root+new Vector3(-pad,ext.y*p.Height,-pad));
                                boxes[j,index].Encapsulate(root+new Vector3(pad,ext.z*p.Height,pad));
                            }
                        }
                        float sq=(root-eye).sqrMagnitude;
                        float back=rear61.Behind(p.D);
                        if(spur&&mode==0&&s>=6950&&s<=7300&&p.X>0){
                            float across=(p.X-Junction45.East(p.D))*Mathf.Cos(Junction45.Heading(p.D));
                            float along=p.D+across*Mathf.Tan(Junction45.Heading(p.D));
                            if(Math.Abs(across)<53&&Math.Abs(across)>12&&along>=7010&&along<7310){
                                int j=across>0?1:0;
                                int type=VegPlan.Lod(Mathf.Sqrt(sq),true,false,0);
                                var radius2=art.Extents[p.Species,type].x*p.Height*p.Width;
                                var box2=new Bounds(root+Vector3.up*p.Height*.5f,new Vector3(2*radius2+4,p.Height+6,2*radius2+4));
                                if(GeometryUtility.TestPlanesAABB(planes,box2)){
                                    nsite[j]++;faces[j]+=art.TriangleCount(p.Species,type);
                                }
                                if(type==0){nsite[j+2]++;faces[j+2]+=art.TriangleCount(p.Species,type);}
                            }
                        }
                        if(sq>1140*1140||back>=400||sq<72*72&&back<=100)continue;
                        int lod=sq>=270*270||back>200?2:1;
                        var e=art.Extents[p.Species,lod];
                        float radius=e.x*p.Height*p.Width;
                        var box=new Bounds(root+Vector3.up*(e.y+e.z)*p.Height*.5f,new Vector3(2*radius,(e.z-e.y)*p.Height,2*radius));
                        box.Expand(4f);
                        eligible++;
                        if(!GeometryUtility.TestPlanesAABB(planes,box))continue;
                        if(!retained.Contains(root))throw new Exception("tree missing from mesh "+s+" "+p.D);
                        visible++;
                        hash+=Meter.Add(Meter.Add(Meter.Add((ulong)(p.Species*3+lod),root),p.Height),p.Yaw);
                        float width=Math.Abs(Math.Abs(p.X)-VegPlan.East(p.D));
                        if(width>160)lost160++;
                        if(width>240)lost240++;
                    }
                    for(int j=0;j<groups.Length;j++)for(int k=0;k<groups[j];k++)if(sizes[j,k]!=0){
                        boxes[j,k].Expand(4f);
                        if(GeometryUtility.TestPlanesAABB(planes,boxes[j,k])){submittedBins[j]+=sizes[j,k];callsBins[j]++;}
                    }
                }
                if(spur&&mode==0&&s>=6950&&s<=7300)Console.WriteLine($"site {s} {string.Join(" ",nsite)} {string.Join(" ",faces)}");
                Console.WriteLine($"groups {(spur?'K':'G')}{mode} {s} {string.Join(" ",submittedBins)} {string.Join(" ",callsBins)}");
                if(calls==0||visible==0)throw new Exception("missing stand");
                Console.WriteLine($"forest {(spur?'K':'G')}{mode} {s} {visible} {lost160} {lost240} {total} {eligible} {calls} {nears} {opaque} {shadows} {hash:X} {instances:X} {casters:X}");
            }
        }
    }
}
