using System.Collections.Generic;
using UnityEngine;
using static RailSim.SceneryMesh;

namespace RailSim
{
    public sealed partial class RailWorld
    {
        Transform network45;
        GameObject capeBuffer45;
        RailRoute grove45,spur45,west45;
        readonly HashSet<int> loaded45=new HashSet<int>();
        readonly GameObject[,] blades45=new GameObject[2,2];
        bool active45,branch45,yard45;
        internal void SelectNetwork45(bool active,bool branch,bool yard=false,int extension=0)
        {
            active45=active;branch45=branch;yard45=yard;
            extension70=active&&branch&&extension>0&&ForestData70.Available?extension:0;
            if(capeBuffer45)capeBuffer45.SetActive(!active);
            if(active&&!network45){
                network45=new GameObject("Северный Мыс • развилка").transform;
                network45.SetParent(transform,false);
                forest70=new GameObject("Каменка — Ольхово — Еловая").transform;
                forest70.SetParent(network45,false);
                grove45=new RailRoute();
                spur45=new RailRoute{Branch45=true};
                west45=new RailRoute{Yard45=true};
            }
            if(network45)network45.gameObject.SetActive(active);
            if(forest70)forest70.gameObject.SetActive(extension70>0);
            if(stoneBuffer70)stoneBuffer70.SetActive(extension70==0);
            Tunnel49.Shelter(active?spur45:null);
            AlignPoints45();lastView=float.NegativeInfinity;
        }
        readonly List<MeshRenderer> bore65=new List<MeshRenderer>(3);
        Camera boreView65;
        // A ray to the buried lining must cross a mouth. Project the entire
        // renderer bounds onto the portal's normal and lateral axes, with padding.
        static bool Through65(TrackPose mouth,float sign,Vector3 eye,Bounds box){
            var right=mouth.Rotation*Vector3.right;
            var inward=mouth.Rotation*Vector3.forward*sign;
            var from=eye-mouth.Position;
            float outside=-Vector3.Dot(from,inward);
            if(outside<0)return false;
            float lateral=Mathf.Abs(Vector3.Dot(from,right));
            if(lateral<=12)return true;
            var offset=box.center-mouth.Position;
            float radius=box.extents.magnitude;
            float depth=Vector3.Dot(offset,inward)-radius;
            if(depth<=0)return true;
            // Min lateral displacement at the mouth, after perspective division.
            return (lateral-12)*depth<=outside*(12+Mathf.Abs(Vector3.Dot(offset,right))+radius);
        }
        void UpdateBore65(Vector3 eye){
            if(!active45||bore65.Count==0)return;
            if(!boreView65||!boreView65.isActiveAndEnabled)boreView65=Camera.main;
            bool single=!free61 && boreView65 && Camera.allCamerasCount==1 &&
                !boreView65.stereoEnabled && !boreView65.orthographic;
            var a=spur45.At(Tunnel49.Start);var b=spur45.At(Tunnel49.End);
            var axis=(b.Position-a.Position).normalized;
            var lateral=Vector3.Cross(Vector3.up,axis);
            bool inside=Mathf.Abs(Vector3.Dot(eye-a.Position,lateral))<60;
            foreach(var wall in bore65){
                bool show=!single||inside||Through65(a,1,eye,wall.bounds)||Through65(b,-1,eye,wall.bounds);
                if(wall.enabled!=show)wall.enabled=show;
            }
        }
        void AlignPoints45(){
            for(int i=0;i<2;i++)for(int j=0;j<2;j++)
                if(blades45[i,j])blades45[i,j].SetActive((i==0?branch45:yard45)==(j==1));
        }

        // Permanent meshes are shared across restarts. Prioritise the whole
        // formation on reverse starts, then stream one remote section per frame.
        Transform pendingBore65;
        int pendingStart65;
        void BuildBore65(Transform area,int start){
            Tunnel49.Bore(extraBuilder,spur45,start);
            var lining=extraBuilder.Flush(area,"Свод, кабельные линии и освещение",corridor);
            if(start>Tunnel49.Start && start+100<Tunnel49.End)bore65.Add(lining);
        }
        void Stream45(float s,bool ultra){
            // Drain the single pending job even if every track chunk is already loaded.
            if(active45 && pendingBore65){
                streamed65++;lastChunk65=pendingStart65;
                BuildBore65(pendingBore65,pendingStart65);
                pendingBore65=null;
            }
            if(!active45||loaded45.Count>=(VegPlan.NetworkEnd-CapePlan.Exit)/100)return;
            float radius=(ultra?1460:895)*ViewSettings39.Scale,nearest=radius+120;
            int next=0;
            int terrainEnd=extension70==0?8350:VegPlan.NetworkEnd;
            for(int d=CapePlan.Exit;d<terrainEnd;d+=100){
                if(rear61.Behind(d+50)>550||loaded45.Contains(d))continue;
                if(d<=s+120&&d+100>=s-310){Add45(d);continue;}
                float dist=Mathf.Abs(Focus39(s)-d-50);
                if(dist<nearest){nearest=dist;next=d;}
            }
            // Stage stations while still 500+ m outside the normal streaming radius.
            // Reserve immediate work for the train and camera after a teleport.
            if(streamed65==0 && (next==0 || nearest>420)){
                for(int i=0;i<2;i++){
                    if(stations67[i].ready)continue;
                    float gap=Mathf.Abs(Focus39(s)-(i==0?7000:7500));
                    if(gap>radius+700)continue;
                    PrepareStation67(i==1,false);
                    if(stationStage67!=0){streamed65++;return;}
                    lastChunk65=-1;
                }
            }
            if(next!=0 && (streamed65==0 || nearest<420)){
                bool far=Mathf.Abs(Focus39(s)-next-50)>320;
                float farClip=(ultra?1430f:810f)*ViewSettings39.Scale;
                Add45(next,far,nearest>farClip+60);
            }
        }
        void Add45(int d,bool far=false,bool deferBore=false){
            streamed65++;lastChunk65=d;
            buildParent=network45;
            try{
                var m=extraBuilder;
                var area=Area("Северная линия "+d,d+50,50);
                if(d>=6050){
                    WideLand68(m,area,d);
                }
                if(d==Junction45.Toe||d==Junction45.Yard){
                    if(d==Junction45.Toe&&fork69==null){
                        fork69=Protect69(m,grove45,ForkApproach69,false);
                        grove69=Protect69(m,grove45,BranchReturn69,true);
                        spur69=Protect69(m,spur45,BranchReturn69,true);
                    }
                    var turn=Area("Стрелочный перевод "+d,d+100,104);
                    Turnout45(m,turn,d,d==Junction45.Yard);
                }
                bool fork=d>=Junction45.Toe&&d<Junction45.Toe+200;
                bool yard=d>=Junction45.Yard&&d<Junction45.Yard+200;
                if(!fork&&!yard&&d<7250){
                    m.lowWire61=far;
                    TrackWorks.Line(m,grove45,d,false,d<Junction45.Yard);
                    if(d>=6850){
                        TrackWorks.Line(m,west45,d,false,false);
                        for(int k=0;k<100;k+=50)Portal45(m,d+k,west45);
                    }
                    Remember61(m.Flush(area,"Главный путь",corridor),d,true,x=>{
                        TrackWorks.Line(x,grove45,d,false,d<Junction45.Yard);
                        if(d>=6850){
                            TrackWorks.Line(x,west45,d,false,false);
                            for(int k=0;k<100;k+=50)Portal45(x,d+k,west45);
                        }
                    },far);
                    m.lowWire61=false;
                }
                if(d>=5850&&d<Junction45.ExtensionStart){
                    if(d>=Tunnel49.Start&&d<Tunnel49.End){
                        Tunnel49.Hill(m,spur45,d);
                        m.Flush(area,"Скальный массив",corridor);
                        if(d==Tunnel49.Start||d+100==Tunnel49.End){
                            int entrance=d==Tunnel49.Start?d:d+100;
                            Tunnel49.Portal(m,spur45,entrance);
                            var pose=spur45.At(entrance);
                            if(entrance==Tunnel49.End)pose=new TrackPose(pose.Position,pose.Rotation*Quaternion.Euler(0,180,0));
                            FitBoard39(Label(area,pose,0,9.78f,-.37f,"КАМЕНСКИЙ   •   500 м",.105f,Color.white),5.24f,.62f);
                            m.Flush(area,"Портал Каменского тоннеля",corridor);
                        }
                        if(deferBore && !pendingBore65){
                            pendingBore65=area;pendingStart65=d;
                        }else BuildBore65(area,d);
                    }
                    m.lowWire61=far;
                    TrackWorks.Line(m,spur45,d);
                    Remember61(m.Flush(area,"Ветка на Каменку",corridor),d,true,x=>TrackWorks.Line(x,spur45,d),far);
                    m.lowWire61=false;
                }
                // Area switches own visibility; the parent owns service selection.
                // Old runs can preload terrain past their buffer, then switch routes.
                if(d>=Junction45.ExtensionStart&&d<Junction45.RoadEnd){
                    buildParent=forest70;
                    var section=Area("Лесной ход "+d,d+50,50);
                    buildParent=network45;
                    m.lowWire61=far;
                    TrackWorks.Line(m,spur45,d,forest:true);
                    Remember61(m.Flush(section,"Путь и КС",corridor),d,true,
                        x=>TrackWorks.Line(x,spur45,d,forest:true),far);
                    m.lowWire61=false;
                }
                // The low, dry ballast fringe uses the same ground triangles as the
                // authored meadow. Keep these small details in the near culling group.
                // Separate bounds allow Unity to cull the other embankment on the fork.
                for(int side=0;side<2;side++){
                    if(side==0?(d<6050||d>=7250):(d<5850||d>=Junction45.ExtensionStart))continue;
                    TrackVerge29.Section(m,route,d,null,null,side==1);
                    if(!m.HasGeometry)continue;
                    var detail=m.Flush(area,"Трава у насыпи",corridor,false);
                    bool branch61=side==1;Remember61(detail,d,false,x=>TrackVerge29.Section(x,route,d,null,null,branch61));
                    areas.Add((detail.gameObject,d+50,-1));
                }
                if(d==Klyuchevoy78.Load){
                    var village=Area("Ключевой",7160,165);
                    Klyuchevoy78.Road(m);
                    m.Flush(village,"Грунтовая дорога",corridor,false);
                    Klyuchevoy78.Build(m);
                    m.Flush(village,"Ключевой • дачи и водонапорная башня",corridor);
                }
                if(d==6950 || d==7450){
                    bool spur=d==7450;
                    PrepareStation67(spur,true);
                    areas.Add((stations67[spur?1:0].root,spur?Junction45.Kamenka-115:Junction45.Grove-90,spur?220:205));
                }
                loaded45.Add(d);lastView=float.NegativeInfinity;
            }finally{extraBuilder.lowWire61=false;buildParent=null;}
        }

        static Vector3 Local45(TrackPose p,float x,float y)=>p.Position+p.Rotation*new Vector3(x,y,0);
        static void Span45(SceneryMesh m,RailRoute path,int d){
            float x=d%100==0?.21f:-.21f;
            Catenary.Wires(m,Local45(path.At(d),x,6.1f),Local45(path.At(d+50),-x,6.1f));
        }
        void Portal45(SceneryMesh m,int d,RailRoute other){
            var a=grove45.At(d);var b=other.At(d);
            // The first gantry spans both roads perpendicular to the bisector.
            var frame=other==spur45?new TrackPose(a.Position,Quaternion.identity):a;
            float dx=Vector3.Dot(b.Position-frame.Position,frame.Rotation*Vector3.right);
            float left=Mathf.Min(-3.6f,dx-3.6f),right=Mathf.Max(3.6f,dx+3.6f);
            if(d>=6850){left=-17;right=11.8f;}
            float stagger=Catenary.Stagger(d);
            Catenary.Twin(m,frame,left,right,Local45(a,stagger,6.1f),Local45(b,stagger,6.1f));
            Span45(m,grove45,d);Span45(m,other,d);
        }
        void Turnout45(SceneryMesh m,Transform group,int toe,bool yard){
            int index=yard?1:0;
            var other=yard?west45:spur45;
            float sign=yard?-1:1,rail=.797f*sign;
            var steel=Paint(0xC0C6C9,TrackFinish71.Crown);
            for(int d=toe;d<toe+200;d+=50)Portal45(m,d,other);
            for(int i=0;i<200;i++){
                var a=grove45.At(toe+i);var b=grove45.At(toe+i+1);
                var u=other.At(toe+i);var v=other.At(toe+i+1);
                float mid=(u.Position-a.Position).magnitude;
                float gap=(v.Position-b.Position).magnitude;
                void Bed(float x,float y,float next,float high){
                    var p=Local45(a,x,y);var q=Local45(b,x,high);
                    var r=Local45(b,next,high);var t=Local45(a,next,y);
                    m.Face(p,q,r,t,Paint(0x7F7871,TrackFinish71.Bed));
                }
                if(mid<5.4f){
                    float l=yard?-gap-1.74f:-1.74f,r=yard?1.74f:gap+1.74f;
                    Bed(l,-.24f,r,-.24f);
                    {
                        m.Face(Local45(a,l-1,-.79f),Local45(b,l-1,-.79f),Local45(b,l,-.24f),Local45(a,l,-.24f),Paint(0x7F7871,TrackFinish71.Bed));
                        m.Face(Local45(a,r,-.24f),Local45(b,r,-.24f),Local45(b,r+1,-.79f),Local45(a,r+1,-.79f),Paint(0x7F7871,TrackFinish71.Bed));
                    }
                }else {
                    for(int road=0;road<2;road++){
                        var line=road==0?grove45:other;
                        var pa=line.At(toe+i);var pb=line.At(toe+i+1);
                        void Strip(float l,float ly,float r,float ry)=>m.Face(Local45(pa,l,ly),Local45(pb,l,ly),Local45(pb,r,ry),Local45(pa,r,ry),Paint(0x7F7871,TrackFinish71.Bed));
                        Strip(-2.65f,-.79f,-1.62f,-.24f);Strip(-1.62f,-.24f,1.62f,-.24f);Strip(1.62f,-.24f,2.65f,-.79f);
                    }
                }
                PassingWay.StationRail37(m,a,b,-rail);
                PassingWay.StationRail37(m,u,v,rail);
                if(i>=16){
                    PassingWay.StationRail37(m,a,b,rail);
                    PassingWay.StationRail37(m,u,v,-rail);
                }
                if(Mathf.Abs(mid-1.594f)<.19f){
                    PassingWay.StationRail37(m,a,b,-sign*.675f);
                    PassingWay.StationRail37(m,u,v,sign*.675f);
                }
            }
            for(int i=0;i<320;i++){
                float s=toe+(i+.5f)*.625f;
                var a=grove45.At(s);var b=other.At(s);
                float dx=Vector3.Dot(b.Position-a.Position,a.Rotation*Vector3.right);
                var tie=Paint(0x9A9489,TrackFinish71.Tie);
                m.Frame(a);
                if(Mathf.Abs(dx)<3.15f)m.Box(dx*.5f,-.22f,0,2.8f+Mathf.Abs(dx),.11f,.26f,tie);
                else {m.Box(0,-.22f,0,2.71f,.11f,.26f,tie);m.Frame(b);m.Box(0,-.22f,0,2.71f,.11f,.26f,tie);}
            }
            m.Frame(grove45.At(toe+2));m.Box(-sign*1.65f,.01f,0,.65f,.35f,1.08f,Paint(0x485453,Steel));
            m.Box(0,-.09f,0,3.2f,.055f,.069f,steel);
            PassingWay.Cabinet(m,grove45,toe+24);
            m.Flush(group,"Рельсы, контррельсы, брусья и привод",corridor);
            for(int j=0;j<2;j++){
                for(int k=0;k<16;k++){
                    Vector3 Blade(RailRoute path,float side,int d,bool open){
                        float inset=(open?.16f:.038f)*(1-d/16f);
                        return Local45(path.At(toe+d),side*(.797f-inset),-.033f);
                    }
                    float width=.015f+.059f*(k+.5f)/16;
                    m.Beam(Blade(grove45,sign,k,j==1),Blade(grove45,sign,k+1,j==1),width,.065f,steel);
                    m.Beam(Blade(other,-sign,k,j==0),Blade(other,-sign,k+1,j==0),width,.065f,steel);
                }
                var pose=grove45.At(toe-9);m.Frame(pose);
                m.Box(3.3f,.69f,0,.095f,2.85f,.1f,steel);
                m.Box(3.3f,2.1f,0,1.6f,.68f,.14f,Paint(0x183541));
                var blade=m.Flush(group,"Остряки "+(index+1),corridor);
                blades45[index,j]=blade.gameObject;
                Label(blade.transform,pose,3.3f,2.1f,-.08f,(index+1)+(j==0?(yard?"  ↑":"  ←"):yard?"  ←":"  →"),.085f,Color.white);
            }
            AlignPoints45();
        }
    }
}
