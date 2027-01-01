using UnityEngine;
using static RailSim.SceneryMesh;

namespace RailSim {
    public sealed partial class RailWorld {
        // One static mesh using the same rail profile and surface atlas as the line.
        internal Mesh BuildGallery(Transform root,RailRoute path,bool live=false){
            var owned=new System.Collections.Generic.List<Mesh>();
            var m=new SceneryMesh(owned,65000);
            var datum=path.At(live?FleetDrive35.ShedCentre:0);
            for(int start=live?-1050:-200;start<=(live?-450:0);start+=100){
                TrackWorks.Line(m,path,start,false,false);
                if(!live||start>=-850)TrackWorks.CloseDetails(m,path,start);
                for(int d=start;d<start+100;d+=50){
                    var a=path.At(d);var b=path.At(d+50);
                    float x=Catenary.Stagger(d);
                    Catenary.Wires(m,a.Position+a.Rotation*new Vector3(x,6.1f,0),
                        b.Position+b.Rotation*new Vector3(-x,6.1f,0));
                    if(live&&d>=Tunnel49.DepotIn&&d<=Tunnel49.DepotOut){Tunnel49.Support(m,a,x);continue;}
                    if(d>(live?FleetDrive35.ShedCentre:0)+34){Catenary.Support(m,a,-3.45f,x);continue;}
                    m.Frame(a);
                    m.Box(x,8.35f,0,.09f,1.8f,.09f,Paint(0x515B62,Steel));
                    m.Box(0,9.23f,0,22,.17f,.22f,Paint(0x26373C));
                    m.Box(x,7.66f,0,.18f,.34f,.18f,Paint(0x754F39));
                    // Swivelling registration arm on the inside truss, no support in the envelope.
                    float away=x>0?1:-1;
                    m.Beam(m.Point(x,6.115f),m.Point(away*2.3f,6.58f),.042f,.042f,Paint(0x656F73,Steel));
                    m.Beam(m.Point(away*2.3f,6.58f),m.Point(away*2.3f,9.22f),.071f,.071f,Paint(0x44565D,Steel));
                }
            }
            m.Frame(datum);
            Color32 graphite=Paint(0x243740),iron=Paint(0x455860),blue=Paint(0x22676A);
            Color32 gold=Paint(0xE9A43D),ivory=Paint(0xE3DEBF),brick=Paint(0x995841,Stone);
            Color32 glow=Paint(0xFFEBBB,Fixture),dark=Paint(0x18272C),stone=Paint(0x777F7D,Stone);
            void Bar(float x,float y,float z,float u,float v,float w,float size,Color32 paint){
                m.Beam(m.Point(x,y,z),m.Point(u,v,w),size,size,paint);
            }
            // Concrete inspection apron with recessed bed, drainage and twin safety lines.
            m.Box(0,-.58f,live?-140:-64,26,.55f,live?368:196,graphite);
            if(live){
                for(int sign=-1;sign<=1;sign+=2){
                    m.Box(sign*5,-.32f,57,6,.45f,46,stone);
                    m.Box(sign*3,-.08f,57,.1f,.04f,46,gold);
                    for(int i=0;i<9;i++){
                        float z=37+i*5;
                        m.Box(sign*7,.45f,z,.09f,1.3f,.09f,iron);
                        m.Box(sign*7,1.06f,z,.09f,.09f,5.02f,gold);
                        m.Box(sign*7,.56f,z,.06f,.06f,5.02f,iron);
                    }
                }
            }
            for(int i=live?-53:-26;i<=5;i++){
                float z=i*6;
                for(int j=-2;j<2;j++){
                    float x=j>=0?4.7f+j*6:-4.7f+(j+1)*6;
                    m.Box(x,-.244f,z,5.977f,.32f,5.97f,Paint(((i+j)&1)==0?0x777E7B:0x808682,Stone));
                }
                for(int k=-1;k<=1;k+=2){
                    m.Box(k*2.15f,-.076f,z,.095f,.012f,5.98f,gold);
                    m.Box(k*2.32f,-.075f,z,.035f,.014f,5.98f,ivory);
                    m.Box(k*3.48f,-.076f,z,.25f,.014f,5.98f,graphite);
                    for(int j=0;j<20;j++)m.Box(k*3.48f,-.066f,z-2.9f+j*.30f,.23f,.012f,.056f,iron);
                    for(int j=0;j<6;j++)m.Box(k*1.78f,-.072f,z-2.75f+j,.16f,.018f,.49f,j%2==0?gold:dark);
                }
            }
            // Tall glazed bays with lintels, painted dado and riveted uprights.
            for(int i=live?-39:-19;i<=4;i++){
                float z=i*8;
                float end=z-4;
                var origin=datum;
                for(int wall=0;wall<2;wall++){
                    if(wall==1)m.Frame(new TrackPose(origin.Position+origin.Rotation*new Vector3(0,0,2*z),
                        origin.Rotation*Quaternion.Euler(0,180,0)));
                    m.Box(-12,5,z,.38f,11,8,brick);
                    m.Box(-11.72f,1,z,.22f,2.4f,8,blue);
                    m.Box(-11.56f,2.1f,z,.12f,.1f,8,ivory);
                    for(int j=0;j<3;j++){
                        float c=z-2.35f+j*2.35f;
                        m.Box(-11.71f,5.6f,c,.26f,5.8f,2.19f,graphite);
                        m.Box(-11.54f,5.6f,c,.08f,5.48f,1.96f,Paint((i+j)%3==0?0xA8CFD4:0xC6DCD6,Window));
                        for(int l=1;l<5;l++)m.Box(-11.47f,2.85f+l*1.1f,c,.07f,.055f,2,iron);
                        m.Box(-11.46f,5.6f,c,.08f,5.55f,.054f,iron);
                        m.Box(-11.45f,2.75f,c,.42f,.16f,2.3f,stone);
                    }
                    {
                        float x=-10.8f;
                        m.Box(x,5,end,.46f,10,.21f,iron);
                        m.Box(x+.3f,5,end,.11f,10,.5f,graphite);
                        m.Box(x,.66f,end,.91f,1.56f,.92f,stone);
                        for(int l=0;l<6;l++)m.Box(x+.47f,.2f+.21f*l,end,.03f,.21f,.8f,l%2==0?gold:dark);
                        Bar(x,6.6f,end,x+2.25f,9,end,.21f,iron);
                    }
                }
                m.Frame(origin);
                m.Box(2,9.3f,end,26,.24f,.27f,graphite);
                for(int j=-5;j<7;j++){
                    float x=j*2;
                    Bar(x,9.33f,end,x+1,10.7f,end,.12f,iron);
                    Bar(x+1,10.7f,end,x+2,9.33f,end,.12f,iron);
                }
                for(int j=-2;j<=2;j++){
                    float x=5*j;
                    m.Box(x,10.85f,z,4.96f,.20f,8,j%2==0?iron:Paint(0xCBD9D6,Window));
                    m.Box(x,8.52f,z,.5f,.19f,4.5f,graphite);
                    m.Box(x,8.4f,z,.4f,.075f,4.4f,glow);
                    for(int q=-1;q<=1;q+=2)Bar(x,8.55f,z+q*1.8f,x,10.85f,z+q*1.8f,.035f,iron);
                }
                // Cabinets and cable trays on the service side.
                m.Box(-9.85f,1.02f,z,.93f,2.24f,2.05f,Paint(0x597379));
                for(int k=0;k<2;k++){
                    float c=z-.51f+k*1.02f;
                    m.Box(-9.365f,1.06f,c,.05f,2,.97f,Paint(0x95A7A2));
                    m.Box(-9.31f,1.02f,c+.34f,.06f,.29f,.05f,graphite);
                    for(int l=0;l<5;l++)m.Box(-9.33f,1.6f+l*.06f,c,.04f,.025f,.62f,iron);
                }
                m.Box(-10.2f,2.43f,z,.14f,.13f,8,Paint(0xAB4931));
                m.Box(-10.2f,2.66f,z,.12f,.1f,8,ivory);

            }
            var signRotation=datum.Rotation*Quaternion.Euler(0,-90,0);
            for(int i=0;i<3;i++){
                float z=8-i*24;
                m.Box(-10.74f,6.37f,z,.18f,1.42f,7.2f,graphite);
                m.Box(-10.62f,5.73f,z,.08f,.095f,7.2f,gold);
                var sign=new TrackPose(m.Point(-10.59f,6.4f,z),signRotation);
                FitBoard39(Label(root,sign,0,0,0,"СОСНОВАЯ   /   07",.16f,Color.white),6.8f,1.08f);
            }
            // Overhead travelling cranes, service walkways, trolley and hook block.
            for(int i=0;i<3;i++){
                float z=-35+i*18;
                m.Box(1,7.63f,z,24,.82f,.66f,gold);
                for(int j=-10;j<13;j++){
                    m.Box(j,7.63f,z+.36f,.072f,.79f,.11f,Paint(0xAC6227));
                    m.Box(j,8.47f,z+.35f,.04f,.91f,.04f,gold);
                }
                m.Box(1,8.92f,z+.35f,24,.055f,.055f,gold);
                m.Box(1,8.12f,z,24,.14f,1.04f,graphite);
                m.Box(-5.8f,7.05f,z,1.53f,.52f,1.06f,iron);
                for(int k=-1;k<=1;k+=2)Bar(-5.8f+k*.42f,6.84f,z,-5.8f+k*.14f,6.14f,z,.04f,dark);
                m.Box(-5.8f,6.02f,z,.63f,.44f,.38f,gold);
                Bar(-5.8f,5.82f,z,-5.8f,5.42f,z,.09f,dark);
                Bar(-5.8f,5.42f,z,-5.54f,5.59f,z,.09f,dark);
            }
            // End doors and a high band of clerestory lights.
            foreach(float end in new[]{live?-315f:-155f,34f}){
                float facing=end<0?1:-1;
                bool gate=live&&end>0;
                if(gate){
                    for(int side=-1;side<=1;side+=2){
                        m.Box(side*8.15f,5,end,9.7f,12,.45f,brick);
                        m.Box(side*3.35f,3.8f,end,.24f,7.8f,.8f,graphite);
                        for(int i=0;i<12;i++)
                            m.Box(side*3.34f,.27f+i*.52f,end-.43f,.27f,.5f,.08f,i%2==0?gold:dark);
                    }
                    m.Box(0,9.55f,end,6.65f,2.9f,.45f,brick);
                    m.Box(0,8.06f,end,7.2f,.21f,.9f,graphite);
                    m.Box(0,7.95f,end-.47f,5,.1f,.1f,glow);
                    FitBoard39(Label(root,datum,0,9.3f,end-.27f,"07    /    СОСНОВАЯ",.17f,Color.white),6,.95f);
                }else m.Box(0,5,end,26,12,.45f,brick);
                for(int i=-1;i<=1;i++){
                    if(gate&&i==0)continue;
                    float x=i*7;
                    m.Box(x,3.54f,end+facing*.31f,6.5f,7.5f,.34f,graphite);
                    for(int j=0;j<18;j++)m.Box(x,j*.4f,end+facing*.53f,6.15f,.37f,.14f,j==9||j==10?glow:blue);
                    m.Box(x,8.9f,end+facing*.45f,6.2f,1.88f,.11f,glow);
                }
            }
            var part=m.Flush(root,"Цех • крановые пути и остекление",corridor,false);
            return part.GetComponent<MeshFilter>().sharedMesh;
        }
    }
}

namespace RailSim {
    public sealed partial class RailWorld {
        void ShedLandscape(SceneryMesh m,Transform root,RailRoute path){
            for(int d=-1050;d< -350;d+=100){
                Countryside.Section(m,path,d,dressed:surfaceReady,replaceTrees:ReplacementForest||d< -750);
                if(d>=-750){
                    TrackVerge29.Shoulder(m,path,d);
                    TrackVerge29.Section(m,path,d,null,null);
                }
                m.Flush(root,"Сосновая • полоса отвода "+d,corridor,false);
            }
            Tunnel49.Hill(m,path,Tunnel49.DepotIn);
            foreach(int d in new[]{Tunnel49.DepotIn,Tunnel49.DepotOut}){
                Tunnel49.Portal(m,path,d);
                var pose=path.At(d);
                if(d==Tunnel49.DepotOut)pose=new TrackPose(pose.Position,pose.Rotation*Quaternion.Euler(0,180,0));
                FitBoard39(Label(root,pose,0,9.78f,-.37f,"СОСНОВСКИЙ   •   100 м",.105f,Color.white),5.24f,.62f);
            }
            m.Flush(root,"Сосновский • скалы и порталы",corridor);
            Tunnel49.Bore(m,path,Tunnel49.DepotIn);
            m.Flush(root,"Сосновский • свод и служебные проходы",corridor,false);

            var zinc=Paint(0x929996,Steel);var post=Paint(0x434E51,Steel);
            var curb=Paint(0xA29E90,Stone);
            // Access lane along the workshop, with a turning pad and a fenced boundary.
            m.Frame(path.At(-641));
            m.Box(-10,-.67f,0,4,.2f,110,Paint(0x54585A,Stone));
            m.Box(-12,-.67f,61,8,.2f,12,Paint(0x54585A,Stone));
            for(int j=0;j<22;j++){
                float z=-52.5f+j*5;
                m.Box(-8,-.56f,z,.18f,.24f,4.94f,curb);
                m.Box(-11.7f,-.56f,z,.12f,.025f,2.4f,Paint(0xDDDACB));
                m.Box(10,.14f,z,.14f,1.9f,.14f,post);
                for(int k=0;k<4;k++)m.Box(10,.01f+k*.33f,z+2.5f,.07f,.06f,5,zinc);
                if(j%5!=0)continue;
                m.Box(-8.34f,2.7f,z,.14f,6.8f,.14f,zinc);
                m.Box(-7.65f,6.1f,z,1.55f,.11f,.11f,post);
                m.Box(-7.12f,6,z,.82f,.16f,.42f,post);
                m.Box(-7.12f,5.9f,z,.73f,.05f,.35f,Paint(0xFFE2A3,Fixture));
            }
            foreach(int d in new[]{-635,-534}){
                m.Frame(path.At(d));
                m.Box(5,-.51f,0,1.5f,.5f,2.5f,curb);
                for(int side=-1;side<=1;side+=2){
                    float z=side*.51f;
                    m.Box(5,.54f,z,.78f,1.6f,.96f,zinc);
                    m.Box(5,1.38f,z,.9f,.1f,1.01f,post);
                    for(int i=0;i<5;i++)m.Box(4.6f,.75f+i*.064f,z,.03f,.025f,.65f,post);
                }
            }
            m.Flush(root,"Депо • проезд и шкафы СЦБ",corridor,false);
        }
        internal ShedExit OpenShed(Transform parent,RailRoute path)=>new ShedExit(this,parent,path);
        internal sealed class ShedExit {
            readonly Transform root,left,right;
            readonly RailWorld owner;
            readonly SignalOptics34 departure;
            const int Mast=FleetDrive35.ShedCentre+27;
            bool sheltered;
            readonly System.Collections.Generic.List<Mesh> parts=new System.Collections.Generic.List<Mesh>();
            internal ShedExit(RailWorld world,Transform parent,RailRoute path){
                root=new GameObject("Сосновая • выпуск на линию").transform;
                root.SetParent(parent,false);
                owner=world;
                world.shedTrees72=true;
                if(world.westPortal)world.westPortal.SetActive(false);
                parts.Add(world.BuildGallery(root,path,true));
                var datum=path.At(FleetDrive35.ShedCentre);
                var m=new SceneryMesh(parts,32000);
                world.ShedLandscape(m,root,path);
                Tunnel49.Shelter(path,true);sheltered=true;
                m.Frame(datum);
                Transform Door(int sign){
                    float x=sign*1.63f;
                    m.Box(x,2.96f,33.12f,3.26f,5.86f,.18f,Paint(0x254751));
                    for(int j=0;j<15;j++){
                        bool window=j==8||j==9;
                        m.Box(x,.24f+j*.389f,33,3.07f,.365f,.09f,window?Paint(0x9CC8CF,Window):Paint(0x317B78));
                    }
                    m.Box(sign*.09f,2.96f,32.91f,.13f,5.84f,.12f,Paint(0xFFB63D));
                    m.Box(x,1.7f,32.91f,3.06f,.13f,.095f,Paint(0xF5D79C));
                    for(int j=0;j<4;j++){
                        float u=sign*(.62f+j*.53f);
                        for(int k=-1;k<=1;k+=2)
                            m.Beam(m.Point(u,2.5f,32.85f),m.Point(u-sign*.3f,2.5f+k*.33f,32.85f),.085f,.085f,Paint(0xFAD28B));
                    }
                    return m.Flush(root,"Створка",world.corridor,false).transform;
                }
                left=Door(-1);right=Door(1);
                departure=SignalOptics34.Build(m,root,path.At(Mast),world.corridor,world.signalPalette,
                    parts,5.45f,4.25f,false,null,world.pack37);
                departure.Set(Aspect.Stop);
                axis=datum.Rotation*Vector3.right;
            }
            readonly Vector3 axis;
            internal void Show(FleetDrive35 run){
                bool visible=run.Tail<50;
                if(root.gameObject.activeSelf!=visible)root.gameObject.SetActive(visible);
                if(!visible){RestoreShelter();return;}
                float t=Mathf.Clamp01((run.GateTime76-1)/5);
                var travel=axis*(3.52f*Mathf.SmoothStep(0,1,t));
                left.localPosition=-travel;right.localPosition=travel;
                departure.Animate39(run.GateLocked||run.Front>=Mast?Aspect.Stop:Aspect.Clear,false,run.Elapsed);
            }
            void RestoreShelter(){
                if(!sheltered)return;
                Tunnel49.Shelter(owner.active45?owner.spur45:null);
                sheltered=false;
            }
            internal void Dispose(){
                RestoreShelter();
                owner.shedTrees72=false;
                if(owner.westPortal)owner.westPortal.SetActive(true);
                foreach(var mesh in parts)if(mesh)Object.Destroy(mesh);
                if(root)Object.Destroy(root.gameObject);
            }
        }
    }
}
