using UnityEngine;
using static RailSim.SceneryMesh;
namespace RailSim {
    public sealed partial class RailWorld {
        Transform firBase77,interlocking77;
        readonly GameObject[,] blades77=new GameObject[2,2];
        readonly Transform[,] hoses77=new Transform[2,2];
        Transform wedges77;
        readonly SignalOptics34[] heads77=new SignalOptics34[4];

        // Built only for this assignment. Each point has two static combined
        // meshes; the train sampler and these blades use the same road state.
        void Create77(){
            interlocking77=new GameObject("Еловая • маневровые маршруты").transform;
            interlocking77.SetParent(firBase77,false);
            var m=new SceneryMesh(meshes);
            for(int i=0;i<2;i++){
                int s=i==0?FirYard77.First:FirYard77.Second;
                float origin=-5.3f*i;
                for(int set=0;set<2;set++){
                    for(int side=-1;side<=1;side+=2){
                        for(int d=0;d<12;d++){
                            Vector3 Blade(float at){
                                float x=origin+side*.798f;
                                float bend=FirYard77.Side(s+at,i+2)-origin;
                                float bias=side>0?.13f-.08f*set:.05f+.08f*set;
                                return Local45(spur45.At(s+at),x-side*bias+bend*set,-.038f);
                            }
                            m.Beam(Blade(d),Blade(d+1),.04f,.069f,Paint(0xC0C6C9,TrackFinish71.Crown));
                        }
                    }
                    m.Frame(spur45.At(s+2));
                    m.Box(origin-1.64f,-.115f,0,.55f,.18f,.88f,Paint(0x353C40,Steel));
                    m.Box(origin-1.02f-set*.07f,-.141f,0,1.12f,.053f,.085f,Paint(0x8A9093,Steel));
                    m.Box(origin-1.65f,-.012f,set==0?.22f:-.22f,.48f,.038f,.11f,Paint(0xE3AC56,Steel));
                    blades77[i,set]=m.Flush(interlocking77,"Остряки №"+(i+1)+" / "+set,corridor,false).gameObject;
                }
            }
            SignalOptics34 Signal(int s,float x,bool back){
                var a=spur45.At(s);
                // Native shunt heads normally sit on a raised deck; this is bare track.
                var q=new TrackPose(Local45(a,x,pack37==null?0:-1.066f),a.Rotation*Quaternion.Euler(0,back?180:0,0));
                var head=SignalOptics34.Build(m,interlocking77,q,corridor,signalPalette,meshes,4.9f,3.8f,false,null,pack37,true);
                head.Set(Aspect.Stop);
                return head;
            }
            heads77[0]=Signal(9508,0,false);
            heads77[1]=Signal(9663,-5.85f,false);
            heads77[2]=Signal(9856,-4.75f,true);
            heads77[3]=Signal(9856,-10.6f,true);
            if(m.HasGeometry)m.Flush(interlocking77,"М1 – М4",corridor);
            // Two joints made by the player. Half-couplings hang below
            // their closed cocks until the brake pipe has actually been joined.
            m.Frame(new TrackPose(Vector3.zero,Quaternion.identity));
            for(int joint=0;joint<2;joint++)for(int state=0;state<2;state++){
                bool open=state==1;
                for(int side=-1;side<=1;side+=2){
                    var rubber=Paint(0x282C31);
                    var steel=Paint(0x534F49,Steel);
                    var red=Paint(0xC04429,Steel);
                    float z=side*.57f,x=side*.43f;
                    m.Box(x,.985f,z,.102f,.105f,.37f,steel);
                    m.Box(x,1.056f,z,open?.048f:.20f,.045f,open?.20f:.048f,red);
                    Vector3 Bend(float t)=>new Vector3(x*(1-(open?t:.10f*t)),
                        .98f-(open?.36f*Mathf.Sin(t*1.57f):.51f*t),side*.39f*(1-(open?t:.33f*t)));
                    for(int j=0;j<7;j++)m.Beam(Bend(j/7f),Bend((j+1)/7f),.054f,.054f,rubber);
                    var end=Bend(1);
                    m.Box(end.x,end.y,end.z,.105f,.093f,.111f,steel);
                    m.Box(end.x,end.y+.044f,end.z,.046f,.016f,.09f,open?Paint(0xD3BE87):red);
                }
                hoses77[joint,state]=m.Flush(interlocking77,"ТМ • "+joint+" / "+state,corridor,false).transform;
            }
            var yellow=Paint(0xF09E29,Steel);
            for(int sign=-1;sign<=1;sign+=2){
                float x=sign*.798f;
                m.Box(x,.011f,-.18f,.112f,.021f,.50f,yellow);
                m.Beam(m.Point(x,.014f,-.14f),m.Point(x,.14f,-.33f),.109f,.04f,yellow);
                m.Box(x,.071f,-.34f,.105f,.12f,.05f,yellow);
            }
            wedges77=m.Flush(interlocking77,"Закрепление первой цистерны",corridor,false).transform;
        }
        void Secure77(FleetDrive35 run,FirYard77 y){
            void Align(Transform t,int road,float s,bool show){
                if(t.gameObject.activeSelf!=show)t.gameObject.SetActive(show);
                if(!show)return;
                var f=spur45.At(s);
                float angle=Mathf.Atan(FirYard77.Side(s+.5f,road)-FirYard77.Side(s-.5f,road))*Mathf.Rad2Deg;
                t.SetPositionAndRotation(Local45(f,FirYard77.Side(s,road),0),f.Rotation*Quaternion.Euler(0,angle,0));
            }
            for(int joint=0;joint<2;joint++){
                int i=joint*3;
                var car=y.Cars[i];
                float s=y.Centre(i,run.Position)-car.Length*.5f;
                bool present=(i<y.Hooks||i==3&&y.Secured)&&Mathf.Abs(s-run.Position)<150;
                for(int j=0;j<2;j++)Align(hoses77[joint,j],y.VehicleRoad(i),s,present&&car.Hose==(j==1));
            }
            // Tank: westernmost axle = 6.25 - 3.83546 - 0.92535 m.
            Align(wedges77,3,y.TieDown+1.4892f,y.Secured);
        }
        void Signals77(FleetDrive35 run){
            var y=run.Yard77;
            if(y==null){
                if(interlocking77&&interlocking77.gameObject.activeSelf)interlocking77.gameObject.SetActive(false);
                return;
            }
            if(!interlocking77)Create77();
            if(!interlocking77.gameObject.activeSelf)interlocking77.gameObject.SetActive(true);
            Secure77(run,y);
            for(int i=0;i<2;i++)for(int j=0;j<2;j++){
                bool wanted=(i==0?y.FirstSet:y.Third)==(j==1);
                if(blades77[i,j].activeSelf!=wanted)blades77[i,j].SetActive(wanted);
            }
            for(int i=0;i<4;i++){
                var aspect=y.White(i)?pack37==null?Aspect.Clear:(Aspect)3:Aspect.Stop;
                if(i==3&&y.Line&&run.Tail>9856)aspect=pack37==null?Aspect.Clear:Aspect.Caution;
                heads77[i].Animate39(aspect,false,run.Elapsed);
            }
        }
    }
}
