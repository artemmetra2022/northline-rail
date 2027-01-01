using System;
using UnityEngine;
using UnityEngine.UI;
namespace RailSim {
    internal sealed partial class FleetHost35 {
        Func<float,TrackPose> second77,third77;
        FleetDrive35 coldTem77;
        AudioSource link77;
        Consist41 displayed77;
        int hooks77,shots77;
        bool parked77;
        TrackPose FirPose77(float s,int road){
            var p=rail.At(s);
            if(s<=FirYard77.First)return p;
            float slope=(FirYard77.Side(s+.5f,road)-FirYard77.Side(s-.5f,road));
            return new TrackPose(p.Position+p.Rotation*(Vector3.right*FirYard77.Side(s,road)),
                p.Rotation*Quaternion.Euler(0,Mathf.Atan(slope)*Mathf.Rad2Deg,0));
        }
        Func<float,TrackPose> Path77(int road)=>road==3?third77:road==2?second77:mainPath;
        void Build77(){
            second77=s=>FirPose77(s,2);
            third77=s=>FirPose77(s,3);
            var y=Run.Yard77;
            int n=y.Cars.Length;
            hauledVL=new Vl85Rig35[n];hauledEP=new RollingStock[n];
            coaches=Array.Empty<DoubleDeckRig35>();
            cargo=new FreightRig35[n];
            for(int i=0;i<n;i++){
                var car=y.Cars[i];
                var rig=cargo[i]=new FreightRig35(scene,FleetProfile36.Model(car.Code));
                rig.Body.name="Еловая • "+car.Number+" • "+car.Load;
            }
            // Both engines and each wagon have a single lifetime. The handover
            // changes only the driver, kinematic constraints and cab anchor.
            ten58=new Vl10Rig58(scene,Run);
            coldTem77=FleetDrive35.FromConsist(new Consist41("M"));
            coldTem77.SwitchEngine();
            link77=scene.gameObject.AddComponent<AudioSource>();
            link77.playOnAwake=false;link77.loop=false;link77.spatialBlend=0;
            Rebind77();
        }
        void Rebind77(){
            displayed77=Run.Formation;
            spacing=new FleetSpacing35(displayed77){Line76=Run.Line76,East77=true};
            ConsistLength=spacing.Length;
        }
        partial void Sync77(FirYard77 y){
            bool wasHooked=hooks77!=y.Hooks;
            hooks77=y.Hooks;
            if(displayed77!=Run.Formation){
                if(y.HandedOver&&!parked77&&freightWind){
                    freightWind.enabled=false;freightWind=null;
                }
                Rebind77();
                SnapPrevious();
            }
            if(wasHooked&&Owner.Sound&&link77&&CabFeel76.Link77){
                link77.pitch=y.Hooks==0?1.12f:.78f;
                link77.PlayOneShot(CabFeel76.Link77,.92f);
            }
            if(y.Line){
                View=FleetView35.RearCab;Rear38=true;Focus38=assistant72=Controls=false;
                yaw=pitch=0;ui.CancelCaptures();SnapPrevious();ui.Rebuild();
                return;
            }
            if(y.CameraVersion!=shots77){shots77=y.CameraVersion;yaw=pitch=0;}
            if(y.Camera!=2)View=FleetView35.Train;
            else{
                if(y.Move!=0)Rear38=y.Move<0;
                View=Rear38?FleetView35.RearCab:FleetView35.Cab;
            }
        }
        void Present77(float s,Vector3 eye77,bool ultra){
            var y=Run.Yard77;
            if(!y.HandedOver){
                ten58.Present(mainPath,FirYard77.Stand,eye77,false,false,false,false,false,0,0,false,0,0);
            }else if(!parked77){
                // Static on the cleared II. Stop diesel audio even if the player
                // changed stations/cabs while it was playing.
                tem.Present(second77,y.ParkedAt,coldTem77,eye77,false,false,false,false,false);
                parked77=true;
            }
            if(y.HandedOver&&tem.Body.gameObject.activeSelf!=(s>9170))
                tem.Body.gameObject.SetActive(s>9170);
            for(int i=0;i<y.Cars.Length;i++){
                var at=y.Centre(i,s);
                cargo[i].Present(Path77(y.VehicleRoad(i)),at,at,eye77,ultra,y.Cars[i].Code=='C');
            }
        }
        void Inspect77(float s){
            var y=Run.Yard77;
            float at=s+Run.LeadLength*.5f;
            bool close=y.Camera==1;
            if(close){
                if(y.Stage==YardStep77.Coal||y.Stage==YardStep77.PipeCoal)at+=y.FirstLength;
                if(y.Move<0)at=s-Run.LeadLength*.5f;
                if(y.Stage==YardStep77.Secure||y.Stage==YardStep77.Separate)at+=1.3f;
            }else at=s+y.Attached*.43f;
            var pose=DrivePath(at);
            var centre=pose.Position+pose.Rotation*Vector3.up*(close?1.09f:1.52f);
            float dist=close?3.65f:Mathf.Max(40,ConsistLength*1.09f);
            float az=(close?90:61)+yaw;
            float el=close?Mathf.Clamp(8+pitch,-5,49):Mathf.Clamp(26+pitch,7,72);
            var axis=pose.Rotation*Quaternion.Euler(el,az,0);
            eye.nearClipPlane=.035f;eye.fieldOfView=close?43:47;
            eye.transform.SetPositionAndRotation(centre-axis*Vector3.forward*dist,axis);
        }
        void Clear77(){
            if(link77)link77.Stop();
            link77=null;displayed77=null;coldTem77=null;second77=third77=null;
            shots77=hooks77=0;parked77=false;
        }
    }
    internal sealed partial class FleetPanel35 {
        // Schematic uses the same switch/blade chainages as the mesh and model.
        // The coloured rectangles are individual vehicles, not a stage counter.
        readonly RectTransform[] dots77=new RectTransform[9];
        readonly Image[] paths77=new Image[4];
        float MapX77(float s)=>44+(s-9190)/950*((Width-80)*.5f-93);
        float MapY77(float s,int road)=>52-6.7f*FirYard77.Side(s,road);
        partial void Map77(RectTransform p){
            var blue=new Color32(112,190,232,255);
            float end=MapX77(10122),x1=MapX77(FirYard77.First),x2=MapX77(FirYard77.Second);
            Label(p,"←  КАМЕНКА      •      ЕЛОВАЯ",43,14,320,26,14,Muted,true);
            void Segment(int idx,float x,float y,float w,float h,float rot=0){
                var img=paths77[idx]=Box(p,x,y,w,h,Muted,ShapeType.Plain);
                if(rot!=0)img.rectTransform.localRotation=Quaternion.Euler(0,0,rot);
            }
            Segment(0,44,51,end-44,3);
            Segment(1,x1,52,Mathf.Sqrt((x2-x1)*(x2-x1)+1260),3,-Mathf.Atan2(35.5f,x2-x1)*Mathf.Rad2Deg);
            Segment(2,x2,86.5f,end-x2,3);
            Segment(3,x2,87.5f,Mathf.Sqrt((x2-x1)*(x2-x1)+1260),3,-Mathf.Atan2(35.5f,x2-x1)*Mathf.Rad2Deg);
            float x3=MapX77(FirYard77.Siding);
            Box(p,x3,122,end-x3,3,Muted,ShapeType.Plain);
            Label(p,"1",x1-8,57,24,22,14,Light,true);
            Label(p,"2",x2-10,94,24,20,14,Light,true);
            Label(p,"I",end+12,38,48,26,15,Muted,true);
            Label(p,"II",end+12,73,48,26,15,Light,true);
            Label(p,"III",end+12,109,48,26,15,Light,true);
            Box(p,MapX77(FirYard77.ParkCentre-18),77,MapX77(9928)-MapX77(9892),20,
                new Color(1,.69f,.24f,.26f),ShapeType.Plain);
            for(int i=0;i<9;i++)
                dots77[i]=Box(p,0,0,i<7?Mathf.Max(4,MapX77(9202)-MapX77(9190)-1):12,
                    i<7?11:15,i<3?blue:i<7?Light:i==7?Orange:Muted,ShapeType.Plain).rectTransform;
        }
        partial void MoveMap77(FleetDrive35 r){
            var y=r.Yard77;
            void At(int i,float s,int road){
                var rect=dots77[i];
                rect.anchoredPosition=new Vector2(MapX77(s)-rect.sizeDelta.x*.5f,-MapY77(s,road)+rect.sizeDelta.y*.5f);
            }
            for(int i=0;i<7;i++)At(i,y.Centre(i,r.Position),y.VehicleRoad(i));
            At(7,r.Position,y.Road);
            At(8,y.HandedOver?y.ParkedAt:FirYard77.Stand,y.HandedOver?2:1);
            for(int i=0;i<4;i++)paths77[i].color=i==1&&y.FirstSet||i==y.Road&&i>1?y.Permit?Sea:Orange:Muted;
        }
    }
}
