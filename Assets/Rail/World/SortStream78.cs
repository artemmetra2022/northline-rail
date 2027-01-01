using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
using static RailSim.SceneryMesh;
namespace RailSim {
    public sealed partial class RailWorld {
        // Per-line batches use world coordinates and the same material as the
        // rest of the railway. Cold stages are built near-first, not rebuilt on
        // every direction change. No Update on individual wagons.
        internal SortDuty78 Sorting78;
        sealed class Section78 {
            internal int start,lane,first,count;
            internal float at;
            internal Vector3 pivot;
            internal MeshFilter filter;
            internal Mesh far,near;
            internal bool ready,detailed,close,visible=true;
        }
        readonly List<Section78> groups78=new List<Section78>(44);
        Transform works78,movers78;
        SceneryMesh builder78;
        readonly Transform[] shuttle78=new Transform[4];
        readonly Transform[] switches78=new Transform[14];
        readonly MeshRenderer[] aspects78=new MeshRenderer[15];
        readonly GameObject[] boards78=new GameObject[15];
        int built78,thrown78=-1;
        float yardClock78;
        bool awake78,crewActive78=true;
        // Lit() starts disabled, only TextMesh signs are active before the first camera sample.
        int shown78=4,open78=0,points78=0x7FFE;

        void Register78(){
            works78=new GameObject("Озёрная-Сортировочная • 3180–5180").transform;
            works78.SetParent(transform,false);
            builder78=new SceneryMesh(meshes,53000);
            for(int i=0;i<20;i++){
                int start=SortPlan78.West+i*100;
                groups78.Add(new Section78{start=start,at=start+50,pivot=route.At(start+50).Position});
            }
            for(int lane=1;lane<=14;lane++){
                int n=SortPlan78.Stored(lane);
                for(int i=0;i<n;i+=6){
                    int count=Mathf.Min(n-i,6);
                    float at=4180+(i+.5f*count-n*.5f)*13.8f;
                    groups78.Add(new Section78{at=at,first=i,count=count,lane=lane,
                        pivot=SortTrack78.Pose(route,at,lane).Position});
                }
            }
        }
        void Build78(Section78 g,bool fine){
            var m=builder78;
            bool track=g.lane==0;
            if(track)SortFabric78.Tracks(m,route,g.start,fine);
            else SortFabric78.Stack(m,route,g.lane,g.first,g.count,fine);
            if(fine){
                g.detailed=true;g.near=m.Take61(track?"Парк · шпалы":"Отстой · ближний");
                return;
            }
            var renderer=m.Flush(works78,track?"Горловина / "+g.start:"Отстой / "+SortPlan78.Names[g.lane],corridor,false);
            g.filter=renderer.GetComponent<MeshFilter>();
            g.far=g.filter.sharedMesh;g.ready=true;
            if(!track)return;
            SortFabric78.Buildings(m,route,g.start);
            if(m.HasGeometry)m.Flush(works78,"ЭЦ · мачты · грузовой двор",corridor,false);
            if(g.start==4180){
                var p=SortFabric78.PathOffset(route,4180,-91.82f);
                Label(works78,new TrackPose(p.Position,p.Rotation*Quaternion.Euler(0,-90,0)),0,8.49f,0,
                    "ОЗЁРНАЯ-СОРТИРОВОЧНАЯ",.119f,Color.white);
            }
            if(g.start==3480||g.start==4780){
                bool rear=g.start==4780;
                var q=SortFabric78.PathOffset(route,rear?4826:3534,-6.25f);
                var pose=rear?new TrackPose(q.Position,q.Rotation*Quaternion.Euler(0,180,0)):q;
                m.Frame(pose);
                m.Box(0,2.83f,0,6.2f,.84f,.12f,Paint(0x175955,Steel));
                for(int side=-1;side<=1;side+=2)m.Box(2.62f*side,.93f,.09f,.096f,3.4f,.096f,Paint(0xC8BCA4,Steel));
                m.Flush(works78,"Граница станции",corridor,false);
                Label(works78,pose,0,2.85f,-.069f,"ОЗЁРНАЯ-СОРТ.",.092f,Color.white);
            }
        }
        void Stream78(float s,bool ultra){
            float focus=Focus39(s);
            bool want=coast&&Mathf.Min(Mathf.Abs(s-4180),Mathf.Abs(focus-4180))<2090;
            if(!want){
                if(awake78){awake78=false;works78.gameObject.SetActive(false);}
                return;
            }
            if(!works78)Register78();
            if(!awake78){works78.gameObject.SetActive(true);awake78=true;}
            // Always fill directly under a restored train. Otherwise add a
            // single cold tile at a time. At line speed a 1 km lead is ample.
            if(built78<groups78.Count){
                Section78 best=null;float score=1e6f;
                foreach(var g in groups78){
                    if(g.ready)continue;
                    float gap=Mathf.Min(Mathf.Abs(g.at-s),Mathf.Abs(g.at-focus));
                    if(g.lane==0&&gap<91){Build78(g,false);built78++;continue;}
                    float estimate=gap+(g.lane==0?0:125);
                    if(estimate<score){score=estimate;best=g;}
                }
                if(best!=null){Build78(best,false);built78++;}
            }
            if(!movers78&&Mathf.Abs(focus-4180)<1500)MakeSignals78();
        }
        void Move78(float s,Vector3 eye,bool ultra,int pressure,float dt){
            if(!awake78)return;
            float focus=Focus39(s),range=ultra&&pressure<2?945:700;
            // Cache immutable geometry. Switch only the shared mesh at LOD
            // boundaries. Exterior low-end mode keeps detailed ties underfoot.
            Section78 next=null;float priority=1e6f;
            foreach(var g in groups78){
                if(!g.ready)continue;
                float delta=Mathf.Min(Mathf.Abs(g.at-s),Mathf.Abs(g.at-focus));
                float d=g.lane==0?delta:(g.pivot-eye).magnitude;
                bool visible=delta<range+(g.visible?50:0);
                if(g.visible!=visible){g.visible=visible;g.filter.gameObject.SetActive(visible);}
                if(!visible)continue;
                float band=g.lane==0?ultra&&pressure==0?109:70:ultra&&pressure==0?78:46;
                if(d<band+275&&!g.detailed&&d<priority){priority=d;next=g;}
                bool desired=g.detailed&&d<band+(g.close?14:0);
                if(desired==g.close)continue;
                g.close=desired;g.filter.sharedMesh=desired?g.near:g.far;
            }
            if(next!=null)Build78(next,true);
            if(!movers78)return;
            var q=Sorting78;
            bool active=Mathf.Abs(focus-4180)<range+590||q!=null;
            if(crewActive78!=active){crewActive78=active;movers78.gameObject.SetActive(active);}
            if(!active)return;
            int lane=q==null?1:q.Lane;
            if(lane!=thrown78){
                for(int j=1;j<14;j++){
                    var p=SortTrack78.Pose(route,SortPlan78.Point(j),j);
                    switches78[j].SetPositionAndRotation(p.Position+p.Rotation*(Vector3.left*(lane>j?.085f:0)),p.Rotation);
                }
                thrown78=lane;
            }
            int tips=0;
            for(int i=1;i<14;i++)if(Mathf.Abs(SortPlan78.Point(i)-focus)<165)tips|=1<<i;
            if(tips!=points78){
                for(int i=1;i<14;i++)if(((points78^tips)&1<<i)!=0)
                    switches78[i].gameObject.SetActive((tips&1<<i)!=0);
                points78=tips;
            }
            float reach=ultra?520:360;
            int shown=(Mathf.Abs(focus-3476)<reach?1:0)|(Mathf.Abs(focus-4064)<reach?2:0)|
                      (Mathf.Abs(focus-4064)<280?4:0);
            int open=q!=null&&q.Green?1:0;
            if(q!=null&&q.Withdraw&&q.Permit&&q.Travel<0&&q.Datum-FleetDrive35.TemLength*.5f>SortPlan78.Arc(lane,4064))
                open|=1<<lane;
            if(open!=open78||shown!=shown78){
                for(int i=0;i<15;i++){
                    int flag=i==0?1:2;
                    if(((shown^shown78)&flag)!=0)aspects78[i].enabled=(shown&flag)!=0;
                    if(((open^open78)&1<<i)!=0)aspects78[i].sharedMaterial=signalPalette.For((open&1<<i)!=0?(Aspect)3:Aspect.Stop);
                    if(i>0&&((shown^shown78)&4)!=0)boards78[i].SetActive((shown&4)!=0);
                }
                open78=open;shown78=shown;
            }
            if(dt>0)yardClock78=(yardClock78+dt)%310;
            float arc=SortPlan78.Arc(10,SortPlan78.Shuttle(q==null?yardClock78:q.Elapsed));
            for(int i=0;i<4;i++){
                var p=SortTrack78.Pose(route,SortPlan78.Chain(10,arc),10);
                shuttle78[i].SetPositionAndRotation(p.Position,p.Rotation);
                arc-=i==0?15.13f:14.54f;
            }
        }
        void MakeSignals78(){
            movers78=new GameObject("Парки П, С, О").transform;movers78.SetParent(works78,false);
            var m=builder78;var origin=new TrackPose(Vector3.zero,Quaternion.identity);
            for(int i=0;i<4;i++){
                m.Frame(origin);
                if(i==0)SortFabric78.Engine(m);else SortFabric78.Car(m,'P',i,true);
                shuttle78[i]=m.Flush(movers78,"Восточный пост · С7",corridor,false).transform;
            }
            var bright=Paint(0xB9C4C4,TrackFinish71.Crown);
            for(int j=1;j<=13;j++){
                // Spring switch rails sit at the beginning of each diverging leg.
                m.Frame(origin);
                for(int sign=-1;sign<=1;sign+=2)
                    m.Beam(m.Point(sign*.70f,-.036f),m.Point(sign*.67f,-.036f,8),.039f,.068f,bright);
                switches78[j]=m.Flush(movers78,"Стрелка З"+j,corridor,false).transform;
            }
            for(int i=0;i<=14;i++){
                var path=i==0?SortTrack78.Pose(route,3476,1):SortTrack78.Pose(route,4064,i);
                bool main=i==0;
                var pose=new TrackPose(path.Position+path.Rotation*(Vector3.right*2.80f),
                    main?path.Rotation:path.Rotation*Quaternion.Euler(0,180,0));
                // The optics shader enlarges a UV disc around the object's
                // origin. Never use a world-space box for this material.
                var lens=aspects78[i]=SignalOptics34.Lit(movers78,pose,0,Aspect.Stop,signalPalette,meshes);
                lens.transform.SetPositionAndRotation(pose.Position+pose.Rotation*new Vector3(0,1.17f,-.174f),pose.Rotation);
                lens.transform.localScale=new Vector3(.8f,.8f,1);
                if(i==0)continue;
                boards78[i]=Label(movers78,path,2.80f,2.59f,-.071f,SortPlan78.Names[i],.131f,Color.white).gameObject;
            }
            for(int i=0;i<=14;i++){
                var path=i==0?SortTrack78.Pose(route,3476,1):SortTrack78.Pose(route,4064,i);
                m.Frame(path);
                m.Box(2.80f,.48f,0,.10f,1.98f,.11f,Paint(0x8D9596,Steel));
                m.Box(2.80f,1.17f,0,.45f,.57f,.32f,Paint(0x212A2F,Steel));
                if(i==0)continue;
                m.Box(2.80f,2.02f,0,.09f,1.80f,.10f,Paint(0x909A98,Steel));
                m.Box(2.80f,2.59f,0,1.09f,.57f,.13f,Paint(i<4?0x1A5E54:i<12?0x355974:0x86542B,Steel));
            }
            m.Flush(movers78,"Парковые указатели",corridor,false);
        }
    }
}
