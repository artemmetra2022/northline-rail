using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using UnityEngine;
using static RailSim.SceneryMesh;

namespace RailSim
{
    public sealed partial class RailWorld
    {
        // Only the extended right-hand services remove the original end of road.
        Transform forest70;
        GameObject stoneBuffer70;
        int extension70;
        readonly List<Material> stock70=new List<Material>(24);
        readonly Site70[] sites70={
            new Site70("Oak",Junction45.OakName,Junction45.OakCentre,Junction45.OakHalf,Junction45.Olkhovo),
            new Site70("Fir",Junction45.FirName,Junction45.FirCentre,Junction45.FirHalf,Junction45.Yelovaya)
        };

        sealed class Site70
        {
            internal readonly string asset,title;
            internal readonly int centre,half,stop;
            internal Task<Batch70[]> work;
            internal int stage;
            internal Transform body,rails;
            internal GameObject proxy;
            internal SignalOptics34 east72,west72,inEast76,inWest76,secondEast78,secondWest78;
            internal readonly List<Strip71> strips=new List<Strip71>(27);
            internal Mesh precise,medium;
            internal Material finish;
            internal float reach;
            internal bool ready;
            internal Site70(string file,string label,int c,int h,int s){
                asset=file;title=label;centre=c;half=h;stop=s;
            }
        }
        // Shared 16-bit meshes: a detailed 20/36 m length, or a light strip
        // with the same joints, gauge and sleeper spacing. No overlaid rails.
        sealed class Strip71
        {
            internal MeshFilter filter;
            internal MeshRenderer renderer;
            internal float centre;
            internal bool precise,main;
        }
        Mesh MidDistance71(int span){
            var m=new SceneryMesh(meshes,2048);
            m.Frame(new TrackPose(Vector3.zero,Quaternion.identity));
            float h=span*.5f;
            TrackFinish71.Join(m,new TrackPose(Vector3.back*h,Quaternion.identity),
                                   new TrackPose(Vector3.forward*h,Quaternion.identity));
            for(int i=0;i<span/4*7;i++)
                m.Box(0,-.258f,(i+.5f)*(4f/7)-h,2.7f,.118f,.235f,Paint(0xB0ACA0,TrackFinish71.Tie));
            for(int j=-1;j<=1;j+=2){
                float x=.798f*j;
                m.Box(x,-.021f,0,.076f,.042f,span,Paint(0xC0C6C9,TrackFinish71.Crown));
                m.Box(x,-.112f,0,.023f,.14f,span,Paint(0x6F6B65,TrackFinish71.Upright));
                m.Box(x,-.18f,0,.152f,.038f,span,Paint(0x6F6B65,TrackFinish71.Upright));
            }
            return m.Take61("1520 мм • средний план");
        }
        void Detail71(Site70 site,float camera,bool ultra){
            foreach(var strip in site.strips){
                float gap=Mathf.Abs(camera-strip.centre)-site.reach;
                // Keep the previous representation within a short hysteresis band.
                bool full=gap<(strip.main?(ultra?55:26):(ultra?25:10))+(strip.precise?3:0);
                if(strip.precise==full)continue;
                strip.precise=full;
                strip.filter.sharedMesh=full?site.precise:site.medium;
                strip.renderer.sharedMaterial=full?site.finish:corridor;
                strip.renderer.shadowCastingMode=full?UnityEngine.Rendering.ShadowCastingMode.On:
                                                      UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        sealed class Batch70
        {
            internal string texture;
            internal Vector4 tint,emission;
            internal Vector3[] positions,normals,copies;
            internal Vector2[] uv;
            internal Vector4[] tangents;
            internal int[] indices;
        }

        // Tools/Track71/bake.py writes a checked single mesh per material,
        // and one set of vertices per repeated 20 m / 36 m railway module.
        // This method does not access Unity objects: it may run on a worker.
        static Batch70[] Decode70(byte[] data){
            using var stream=new MemoryStream(data,false);
            using var input=new GZipStream(stream,CompressionMode.Decompress);
            using var buffered=new BufferedStream(input,32768);
            using var r=new BinaryReader(buffered);
            if(r.ReadUInt32()!=0x31374c4e)throw new InvalidDataException("NL71");
            var batches=new Batch70[r.ReadByte()];
            Vector3 V()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            Vector4 C()=>new Vector4(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),1);
            for(int j=0;j<batches.Length;j++){
                var b=new Batch70 {texture=r.ReadString(),tint=C(),emission=C()};
                int k=r.ReadByte(),n=r.ReadUInt16(),count=r.ReadInt32();
                b.positions=new Vector3[n];b.normals=new Vector3[n];b.uv=new Vector2[n];
                if(k>0)b.tangents=new Vector4[n];
                for(int i=0;i<n;i++){
                    b.positions[i]=V();b.normals[i]=V();
                    b.uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    if(k>0)b.tangents[i]=new Vector4(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                }
                b.indices=new int[count];
                for(int i=0;i<count;i++)b.indices[i]=r.ReadUInt16();
                b.copies=new Vector3[k];
                for(int i=0;i<k;i++)b.copies[i]=V();
                batches[j]=b;
            }
            return batches;
        }
        void AddBatch70(Site70 site,Batch70 b){
            const string path=ForestData70.Path70;
            bool rail=b.copies.Length!=0;
            string name=site.title+" "+(b.texture==""?"свет":b.texture)+" "+site.stage;
            var material=new Material(Resources.Load<Shader>(path+"ForestSurface")){name=name};
            stock70.Add(material);
            material.SetVector("_Tint",b.tint);material.SetVector("_Emission",b.emission);
            if(b.texture!="")material.SetTexture("_MainTex",ForestData70.Texture(b.texture));
            if(rail){
                material.SetFloat("_Rail",1);
                material.SetTexture("_Relief",ForestData70.Texture("RailSlope"));
                material.SetTexture("_Metal",ForestData70.Texture("RailFinish"));
            }
            var mesh=new Mesh{name=name,vertices=b.positions,normals=b.normals,uv=b.uv};
            if(rail)mesh.tangents=b.tangents;
            mesh.triangles=b.indices;
            mesh.UploadMeshData(true);
            meshes.Add(mesh);
            if(rail){
                int span=site.stop==Junction45.Yelovaya?36:20;
                site.precise=mesh;site.finish=material;site.reach=span*.5f;
                site.medium=MidDistance71(span);
            }
            for(int i=0;i<(rail?b.copies.Length:1);i++){
                var part=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
                part.transform.SetParent(rail?site.rails:site.body,false);
                if(rail)part.transform.localPosition=b.copies[i];
                var filter=part.GetComponent<MeshFilter>();
                var renderer=part.GetComponent<MeshRenderer>();
                filter.sharedMesh=mesh;renderer.sharedMaterial=material;
                if(rail)site.strips.Add(new Strip71{
                    filter=filter,renderer=renderer,centre=site.centre+b.copies[i].z,
                    main=b.copies[i].x==0,precise=true
                });
            }
        }
        void StreamForest70(float s,bool ultra){
            if(extension70==0)return;
            foreach(var site in sites70){
                float gap=Mathf.Min(Mathf.Abs(Focus39(s)-site.centre),Mathf.Abs(s-site.centre))-site.half;
                if(!site.ready){
                    if(gap>(ultra?1460:895)*ViewSettings39.Scale+690)continue;
                    if(site.work==null){
                        byte[] packed=ForestData70.Geometry(site.asset);
                        site.work=Task.Run(()=>Decode70(packed));
                    }
                    // Stage while outside the view radius; finish synchronously
                    // on direct/reverse starts before the first visible frame.
                    if(gap>380 && (!site.work.IsCompleted||streamed65>0&&gap>650))continue;
                    var batches=site.work.GetAwaiter().GetResult();
                    if(!site.body){
                        site.body=new GameObject(site.title).transform;
                        site.body.SetParent(forest70,false);
                        var pose=spur45.At(site.centre);
                        site.body.SetPositionAndRotation(pose.Position,pose.Rotation);
                        site.body.gameObject.SetActive(false);
                        site.rails=new GameObject("1520 мм • ближний план").transform;
                        site.rails.SetParent(site.body,false);
                    }
                    do{AddBatch70(site,batches[site.stage++]);}
                    while(gap<=380&&site.stage<batches.Length);
                    if(site.stage<batches.Length)continue;
                    FitSite70(site);
                    site.work=null;site.ready=true;
                    areas.Add((site.body.gameObject,site.centre,site.half+40));
                    lastView=float.NegativeInfinity;
                }
                bool close=gap<420;
                if(close)Detail71(site,Focus39(s),ultra);
                if(site.rails.gameObject.activeSelf!=close)site.rails.gameObject.SetActive(close);
                if(site.proxy.activeSelf==close)site.proxy.SetActive(!close);
            }
        }

        void FitSite70(Site70 site){
            bool fir=site.stop==Junction45.Yelovaya;
            int half=site.half;
            var m=new SceneryMesh(meshes);
            m.Frame(new TrackPose(Vector3.zero,Quaternion.identity));
            // Only one LOD is active at a time. Neither one covers the procedural
            // permanent way outside the measured ends of the imported modules.
            for(int i=0;i<(fir?3:2);i++){
                float x=-5.30f*i;
                m.Box(x,-.33f,0,3.76f,.19f,2*half,Paint(0x7F7871,TrackFinish71.Bed));
                for(int sign=-1;sign<=1;sign+=2)m.Box(x+.798f*sign,-.08f,0,.076f,.16f,2*half,Paint(0xC0C6C9,TrackFinish71.Crown));
            }
            site.proxy=m.Flush(site.body,"1520 мм • дальний план",corridor,false).gameObject;
            // Low crushed-stone foundation; no additional passenger decks.
            void Fill(float left,float right,float depth,int color){
                m.Box((left+right)*.5f,-.60f,0,right-left,.38f,depth,Paint(color,TrackFinish71.Bed));
            }
            Fill(fir?-14:-15.65f,fir?7.8f:10f,2*half,0x807868);
            if(fir){
                Fill(-21.5f,-14,2*half,0x6B695B);
                Fill(7.8f,15.6f,42,0x847867);
            }else Fill(10,25.5f,63,0x827D76);
            if(fir)for(int j=1;j<=2;j++)
                CapeTerminal.Buffer(m,new TrackPose(new Vector3(-5.3f*j,0,half-48.3f),Quaternion.identity));
            var board=new TrackPose(new Vector3(0,0,site.stop-site.centre+11),Quaternion.identity);
            var blue=Paint(0x183A4B,Steel);
            m.Frame(board);
            m.Box(2.9f,1.89f,0,.08f,1.68f,.08f,blue);
            m.Box(2.9f,2.87f,0,.79f,.58f,.10f,blue);
            m.Flush(site.body,"Основание и знак остановки",corridor);
            var mark=spur45.At(site.stop+11);
            Label(site.body,mark,2.9f,2.87f,-.055f,"ОП",.062f,Color.white);

            // The turnout and the terminal signal use absolute route coordinates.
            var yard=new GameObject(site.title+" • горловина").transform;
            yard.SetParent(forest70,false);
            if(fir)firBase77=yard;
            areas.Add((yard.gameObject,site.centre,site.half+(fir?320:180)));
            if(fir){
                Throat70(m,9518,160,0,false);
                Throat70(m,9678,160,0,true);
                Throat70(m,9678,160,-5.3f,false);
                CapeTerminal.Buffer(m,spur45.At(site.stop+45));
            }else{
                Throat70(m,8520,180,0,false);
                Throat70(m,8920,-180,0,false);
            }
            m.Flush(yard,"Съезды • положение по главному",corridor);
            SignalOptics34 Head(bool west,int mark72,bool departure=false,bool second=false){
                var p=spur45.At(mark72);
                if(departure){
                    float offset=ForestSignals72.ExitX(west,second)-(west?-1:1)*SignalOptics34.X;
                    p=new TrackPose(Local45(p,offset,0),p.Rotation);
                }
                if(west){
                    // Centre this mast in the 5.3 m gap, clear of both envelopes.
                    if(fir)p=new TrackPose(Local45(p,.55f,0),p.Rotation);
                    p=new TrackPose(p.Position,p.Rotation*Quaternion.Euler(0,180,0));
                }
                var head=SignalOptics34.Build(m,yard,p,corridor,signalPalette,meshes,5.45f,4.25f,true,null,pack37);
                if(!fir&&pack37!=null)SignalFoundation37.Install(meshes,yard,corridor,route,mark72,p,false);
                if(departure){
                    const float x=SignalOptics34.X;
                    m.Frame(p);
                    m.Box(x,3.54f,-.176f,.74f,.43f,.066f,Paint(0x151F24,Steel));
                    FitBoard39(Label(yard,p,x,3.54f,-.215f,ForestSignals72.ExitName(west,second),.055f,Color.white),.66f,.35f);
                }
                head.Set(Aspect.Stop);
                return head;
            }
            site.east72=Head(false,ForestSignals72.Mast(fir,false),!fir);
            site.west72=Head(true,ForestSignals72.Mast(fir,true),!fir);
            if(!fir){
                site.secondEast78=Head(false,ForestSignals72.ExitMark(false,true),true,true);
                site.secondWest78=Head(true,ForestSignals72.ExitMark(true,true),true,true);
                site.inEast76=Head(false,Dispatch76.EastEntry);
                site.inWest76=Head(true,Dispatch76.WestEntry);
            }
            if(m.HasGeometry)m.Flush(yard,"Входные и выходные",corridor);
        }

        void ForestLights72(FleetDrive35 run){
            if(!run.ExtendedLine)return;
            foreach(var site in sites70){
                if(!site.ready)continue;
                bool fir=site.stop==Junction45.Yelovaya;
                if(!fir){
                    var a=ForestSignals72.Entry76(run,false);var b=ForestSignals72.Entry76(run,true);
                    site.inEast76.Animate39(a,a==Aspect.Caution,run.Elapsed);
                    site.inWest76.Animate39(b,b==Aspect.Caution,run.Elapsed);
                    site.secondEast78.Animate39(ForestSignals72.Second(run,false),false,run.Elapsed);
                    site.secondWest78.Animate39(ForestSignals72.Second(run,true),false,run.Elapsed);
                }
                if(fir)Signals77(run);
                var east=ForestSignals72.Read(run,fir,false);
                var west=ForestSignals72.Read(run,fir,true);
                site.east72.Animate39(east,fir&&east==Aspect.Caution,run.Elapsed);
                site.west72.Animate39(west,fir&&west==Aspect.Caution,run.Elapsed);
            }
        }

        // The service roads curve away from the working main. Start the blade
        // at the edge of the stock rail. Do not lay a duplicate road on axis 0.
        void Throat70(SceneryMesh m,int start,int span,float origin,bool straight){
            int length=Mathf.Abs(span);
            float Offset(float d){
                if(straight)return -5.3f;
                float t=span>0?d/length:1-d/length;
                return origin-5.3f*t*t*(3-2*t);
            }
            TrackPose P(float d){
                var p=spur45.At(start+d);
                return new TrackPose(Local45(p,Offset(d),0),p.Rotation);
            }
            for(int i=0;i<length;i+=2){
                var a=P(i);var b=P(i+2);
                float drift=origin-Offset(i+1);
                void Strip(float left,float right,float h1,float h2){
                    m.Face(Local45(a,left,h1),Local45(b,left,h1),Local45(b,right,h2),Local45(a,right,h2),Paint(0x7F7871,TrackFinish71.Bed));
                }
                float bed=origin<0?-.254f:-.247f;
                if(Junction45.NearSite(start+i+1,6)){
                    TrackFinish71.Join(m,a,b,TrackFinish71.Mix(start+i),TrackFinish71.Mix(start+i+2),bed);
                }else{
                    Strip(-2.65f,-1.62f,-.79f,bed);
                    Strip(-1.62f,1.62f,bed,bed);
                    Strip(1.62f,2.65f,bed,-.79f);
                }
                if(drift<.025f)continue;
                for(int sign=-1;sign<=1;sign+=2){
                    float x=.798f*sign;
                    if(drift<.24f){
                        m.Beam(Local45(a,x,-.036f),Local45(b,x,-.036f),drift*.28f,.065f,Paint(0xC0C6C9,TrackFinish71.Crown));
                    }else PassingWay.StationRail37(m,a,b,x);
                }
                if(Mathf.Abs(drift-1.596f)<.16f)PassingWay.StationRail37(m,a,b,-.675f);
            }
            for(int tie=0;tie<length/4*7;tie++){
                float d=(tie+.5f)*(4f/7);
                float gap=origin-Offset(d);
                if(gap<=.12f)continue;
                m.Frame(P(d));
                float right=Mathf.Min(1.355f,gap-1.355f);
                m.Box((right-1.355f)*.5f,-.226f,0,right+1.355f,.108f,.25f,Paint(0xB0ACA0,TrackFinish71.Tie));
            }
        }
    }
}
