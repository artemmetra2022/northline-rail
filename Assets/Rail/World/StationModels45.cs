using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.IO.Compression;
using UnityEngine;
using static RailSim.SceneryMesh;

namespace RailSim
{
    public sealed partial class RailWorld
    {
        // The packet belongs to this world. No scene object ever crosses onto the worker.
        sealed class StationData67 {
            internal Vector3[] points;
            internal Color32[] colors;
            internal int[] triangles;
        }
        sealed class StationJob67 {
            internal ResourceRequest request;
            internal Task<StationData67> decode;
            internal IEnumerator<int> steps;
            internal GameObject root;
            internal bool ready;
        }
        readonly StationJob67[] stations67={new StationJob67(),new StationJob67()};
        internal int stationStage67;

        void PrepareStation67(bool spur,bool immediate){
            var job=stations67[spur?1:0];
            if(job.ready)return;
            string key=spur?"Kamenka45":"Grove45";
            lastChunk65=spur?7450:6950;
            if(job.decode==null && job.steps==null){
                if(job.request==null && !immediate){
                    job.request=Resources.LoadAsync<TextAsset>(key);
                    stationStage67=1;
                    return;
                }
                if(!immediate && !job.request.isDone)return;
                var asset=job.request!=null && job.request.isDone ?
                    job.request.asset as TextAsset : Resources.Load<TextAsset>(key);
                if(!asset)throw new FileNotFoundException(key);
                var bytes=asset.bytes;
                job.request=null;
                job.decode=Task.Run(()=>Decode67(bytes,key));
                stationStage67=2;
                if(!immediate)return;
            }
            if(job.steps==null){
                if(!immediate && !job.decode.IsCompleted)return;
                // Only an immediate spawn/teleport can require waiting for a worker.
                var data=job.decode.GetAwaiter().GetResult();
                job.decode=null;
                job.steps=Station45(new SceneryMesh(meshes),spur,data,job);
            }
            do{
                if(!job.steps.MoveNext()){
                    job.steps.Dispose();job.steps=null;job.ready=true;stationStage67=6;
                    break;
                }
                stationStage67=job.steps.Current;
            }while(immediate);
        }

        IEnumerator<int> Station45(SceneryMesh m,bool spur,StationData67 data,StationJob67 job)
        {
            int stop=spur?Junction45.Kamenka:Junction45.Grove;
            RailRoute line=spur?spur45:grove45;
            string name=spur?Junction45.KamenkaName:Junction45.GroveName;
            job.root=new GameObject(name);
            job.root.SetActive(false);
            var group=job.root.transform;
            group.SetParent(network45,false);
            var pose=line.At(spur?stop-80:Junction45.GroveCentre);
            Model45(group,pose,spur?"Kamenka45":"Grove45",data);
            data=null;
            yield return 3;
            if(spur){
                foreach(int step in Hall49(m,group,pose))yield return step;
                yield return 4;
                KamenkaPlatform45(m,line.At(stop));
            }
            var enamel=Paint(0x1C4663,Steel);
            foreach(int z in new[]{-176,6}){
                var frame=line.At(stop+z);m.Frame(frame);
                m.Box(5.3f,2.1f,0,.108f,2.2f,.11f,enamel);
                m.Box(5.3f,3.35f,0,5.25f,.77f,.12f,enamel);
                Label(group,frame,5.3f,3.35f,-.069f,name.ToUpperInvariant(),.072f,Color.white);
                Label(group,new TrackPose(frame.Position,frame.Rotation*Quaternion.Euler(0,180,0)),
                    -5.3f,3.35f,-.069f,name.ToUpperInvariant(),.072f,Color.white);
            }
            var terminal=group;
            if(spur){
                stoneBuffer70=new GameObject("Каменка • тупик");
                terminal=stoneBuffer70.transform;
                terminal.SetParent(group,false);
                stoneBuffer70.SetActive(extension70==0);
            }
            void EndOfRoad(RailRoute path){
                var board=path.At(stop+11);m.Frame(board);
                m.Box(2.84f,1.52f,0,.08f,2.8f,.08f,enamel);
                m.Box(2.84f,2.87f,0,.79f,.58f,.10f,enamel);
                Label(group,board,2.84f,2.87f,-.055f,"ОП",.062f,Color.white);
                if(spur)m.Flush(group,"Платформа, освещение и указатели",corridor);
                var beam=path.At(stop+90.2f);
                CapeTerminal.Buffer(m,new TrackPose(beam.Position-beam.Rotation*Vector3.forward*45.2f,beam.Rotation));
            }
            EndOfRoad(line);
            if(!spur)EndOfRoad(west45);
            m.Flush(terminal,spur?"Упор":"Платформа, освещение и указатели",corridor);
            yield return 5;
            if(spur)KamenkaHeads80(m,group,line);
            else SignalOptics34.Build(m,terminal,line.At(stop+60),corridor,signalPalette,meshes,5.45f,4.25f,false,Aspect.Stop).Set(Aspect.Stop);
        }

        SignalOptics34 east80,west80;
        void KamenkaHeads80(SceneryMesh m,Transform group,RailRoute line){
            SignalOptics34 Head(bool west){
                int mark=KamenkaSignals80.Mast(west);
                var p=line.At(mark);
                if(west)p=new TrackPose(p.Position,p.Rotation*Quaternion.Euler(0,180,0));
                var head=SignalOptics34.Build(m,group,p,corridor,signalPalette,meshes,5.45f,4.25f,true,null,pack37);
                if(pack37!=null)SignalFoundation37.Install(meshes,group,corridor,route,mark,p,false);
                m.Frame(p);
                const float x=SignalOptics34.X;
                m.Box(x,3.54f,-.176f,.74f,.43f,.066f,Paint(0x151F24,Steel));
                FitBoard39(Label(group,p,x,3.54f,-.215f,ForestSignals72.ExitName(west,false),.055f,Color.white),.66f,.35f);
                head.Set(Aspect.Stop);
                return head;
            }
            east80=Head(false);
            west80=Head(true);
            m.Flush(group,"Каменка • выходные",corridor);
        }
        void KamenkaLights80(FleetDrive35 r){
            if(east80==null||west80==null)return;
            east80.Animate39(KamenkaSignals80.Read(r,false),false,r.Elapsed);
            west80.Animate39(KamenkaSignals80.Read(r,true),false,r.Elapsed);
        }

        static void KamenkaPlatform45(SceneryMesh m,TrackPose frame){
            m.Frame(frame);
            var granite=Paint(0x9E9A91,Stone);var blue=Paint(0x315161,Steel);
            var wood=Paint(0xA4724B);
            const float edge=ServicePlan.InnerEdge;
            m.Box((9+edge)/2,.145f,-85,9-edge,1.81f,220,granite);
            m.Box(16.7f,.136f,-80,15.4f,1.80f,70,granite);
            m.Box(edge+.10f,1.055f,-85,.19f,.01f,220,Paint(0xEDEEE9));
            m.Box(edge+.69f,1.056f,-85,.24f,.012f,220,Paint(0xF5C637));
            for(int z=-195;z<25;z+=5){
                m.Box(5.6f,1.052f,z,6.8f,.005f,.023f,Paint(0x706A65));
                if(z>=-115&&z< -45)continue;
                m.Box(8.86f,1.58f,z,.09f,1.1f,.09f,blue);
                m.Box(8.86f,2.11f,z+2.5f,.07f,.07f,5,blue);
                m.Box(8.86f,1.63f,z+2.5f,.05f,.05f,5,blue);
            }
            for(int z=-188;z<25;z+=24){
                if(z>=-120&&z<= -44)continue;
                m.Box(6.7f,3.49f,z,.139f,4.88f,.139f,blue);
                m.Box(5.88f,5.87f,z,1.72f,.13f,.13f,blue);
                m.Box(5.1f,5.74f,z,.57f,.14f,.38f,Paint(0xFFE7AE,Fixture));
                m.Box(6.98f,1.52f,z+4,.56f,.095f,2.46f,wood);
                m.Box(7.21f,1.86f,z+4,.09f,.43f,2.46f,wood);
                for(int k=3;k<=5;k+=2)m.Box(7,1.26f,z+k,.41f,.47f,.10f,blue);
            }
        }

        // Baked from the two supplied GLBs. Little endian gzip: vertex count,
        // index count, packed XYZ (1 or 2 mm,mm,cm) and RGB+surface, then uint16 indices.
        static StationData67 Decode67(byte[] bytes,string key){
            using var input=new BinaryReader(new BufferedStream(
                new GZipStream(new MemoryStream(bytes,false),CompressionMode.Decompress),32768));
            int n=input.ReadInt32(),count=input.ReadInt32();
            if(n<=0||n>65535||count<=0||count>600000||count%3!=0)throw new InvalidDataException(key);
            float lateral=key=="Grove45"?.002f:.001f;
            var points=new Vector3[n];var colors=new Color32[n];var triangles=new int[count];
            for(int i=0;i<n;i++){
                points[i]=new Vector3(input.ReadInt16()*lateral,input.ReadInt16()*.001f,input.ReadInt16()*.01f);
                colors[i]=new Color32(input.ReadByte(),input.ReadByte(),input.ReadByte(),input.ReadByte());
            }
            for(int i=0;i<count;i+=3){
                // The GLB to track-space mapping mirrors one axis.
                triangles[i]=input.ReadUInt16();triangles[i+2]=input.ReadUInt16();triangles[i+1]=input.ReadUInt16();
            }
            // The two swept platform profiles in Grove45 have inward winding.
            // Their faces span one angular interval, unlike the steps, building
            // and furniture. Preserve the original curved vertex positions.
            if(key=="Grove45"){
                var angles=new float[n];
                for(int i=0;i<n;i++)
                    angles[i]=(float)System.Math.Atan2(points[i].z,(float)Junction45.PlatformRadius+points[i].x);
                for(int i=0;i<count;i+=3){
                    int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                    float span=System.Math.Max(angles[a],System.Math.Max(angles[b],angles[c]))
                              -System.Math.Min(angles[a],System.Math.Min(angles[b],angles[c]));
                    if(System.Math.Abs(span-.29f/87)>.000022f||points[a].y>1.07f)continue;
                    triangles[i+1]=c;triangles[i+2]=b;
                }
            }
            // The input scan includes blurred street furniture and a raised apron.
            // Retain the surveyed hipped roofs, dormers and chimneys over the new walls.
            if(key=="Kamenka45"){
                int kept=0;
                for(int i=0;i<count;i+=3){
                    if(System.Math.Max(points[triangles[i]].y,System.Math.Max(points[triangles[i+1]].y,points[triangles[i+2]].y))<7.57f)continue;
                    for(int j=0;j<3;j++)triangles[kept++]=triangles[i+j];
                }
                System.Array.Resize(ref triangles,kept);
            }
            return new StationData67{points=points,colors=colors,triangles=triangles};
        }
        void Model45(Transform parent,TrackPose pose,string key,StationData67 data){
            var points=data.points;var colors=data.colors;var triangles=data.triangles;
            var part=new GameObject(key,typeof(MeshFilter),typeof(MeshRenderer));
            part.transform.SetParent(parent,false);part.transform.SetPositionAndRotation(pose.Position,pose.Rotation);
            var mesh=new Mesh{name=key,vertices=points,colors32=colors,triangles=triangles};
            meshes.Add(mesh);mesh.RecalculateNormals();mesh.UploadMeshData(true);
            part.GetComponent<MeshFilter>().sharedMesh=mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial=corridor;
        }
    }
}
