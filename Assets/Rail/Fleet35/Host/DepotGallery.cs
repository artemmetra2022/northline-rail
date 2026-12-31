using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim {
    internal sealed partial class FleetPanel35 {
        // Indices into Routes45. Both ED4M formations share a gallery entry.
        static readonly int[] routeDepot={0,7,4,1,5,6,2};
        static readonly string[] titleDepot={"ЭП20","ЧС4Т-285","ЭД4М-0431","ВЛ85-079","ВЛ10-1773","2ЭС5К-165","ТЭМ18ДМ-1450"};
        static readonly string[] typeDepot={"Пассажирский электровоз  /  Два рода тока","Пассажирский электровоз  /  Переменный ток","Пригородный электропоезд  /  6 вагонов","Грузовой электровоз  /  Две секции","Постоянный ток  /  Модель Ilyon","Ермак  /  Модель Ilyon","Маневровый тепловоз  /  Дизель"};
        int selectedDepot;
        bool insideDepot;
        Image veilDepot;
        Text errorDepot;
        internal bool InGallery=>host.Page==FleetPage35.Depot&&!routes45&&!builder41&&!temMenu&&!missionMenu;
        void BackFromRoutes(){
            routes45=false;
            selectedDepot=Array.IndexOf(routeDepot,train45==3?4:train45);
            if(selectedDepot<0)selectedDepot=0;
            Rebuild();
        }
        void ShiftDepot(int step){
            selectedDepot=(selectedDepot+step+routeDepot.Length)%routeDepot.Length;
            Rebuild();
        }
        internal void GalleryInput(){
            if(Input.GetKeyDown(KeyCode.RightArrow)){ShiftDepot(1);return;}
            if(Input.GetKeyDown(KeyCode.LeftArrow)){ShiftDepot(-1);return;}
            if(Input.GetKeyDown(KeyCode.C)){insideDepot=!insideDepot;Rebuild();}
        }
        internal void GalleryFade(float opacity,string issue){
            if(veilDepot)veilDepot.color=new Color(.025f,.066f,.08f,opacity);
            Set(errorDepot,issue);
        }
        void Depot(RectTransform p){
            int id=selectedDepot,route=routeDepot[id];
            bool ep=route==0,vl=route==1;
            float w=Width,h=Height,bottom=h-178;
            veilDepot=Box(p,-120,-120,w+240,h+240,Ink,ShapeType.Plain);
            Box(p,-120,-120,w+240,212,Ink,ShapeType.Plain);
            Key35(p,"←   В меню",24,12,146,68,host.Leave,Slate,Light,18);
            Label(p,"СОСНОВАЯ    /    ЛОКОМОТИВНОЕ ДЕПО",195,12,w-545,68,20,Light,true);
            Key35(p,insideDepot?"Выйти из кабины":"В кабину",w-322,12,205,68,()=>{insideDepot=!insideDepot;Rebuild();},Slate,Sea,17);
            Label(p,(id+1).ToString("00")+" / 07",w-114,12,102,68,19,Sea,true,C);
            host.OpenGallery(route,new Consist41(codes45[route]),insideDepot);
            if(insideDepot){
                errorDepot=Label(p,"",108,h*.5f-45,w-216,90,23,Orange,true,C);
                return;
            }
            float mid=(bottom+92)*.5f;
            Key35(p,"‹",22,mid-49,70,98,()=>ShiftDepot(-1),Panel,Light,46);
            Key35(p,"›",w-92,mid-49,70,98,()=>ShiftDepot(1),Panel,Light,46);
            errorDepot=Label(p,"",108,mid-45,w-216,90,23,Orange,true,C);
            Box(p,-120,bottom,w+240,300,Ink,ShapeType.Plain);
            for(int i=0;i<routeDepot.Length;i++){
                int k=i;float dx=(w-60)/routeDepot.Length;
                var tab=Box(p,30+i*dx,bottom-41,dx-3,41,Panel,ShapeType.Plain).rectTransform;
                Button(tab,()=>{selectedDepot=k;Rebuild();});
                Label(tab,titleDepot[i].Split('-')[0],0,0,dx-3,38,17,i==id?Sea:Muted,true,C);
                Box(tab,0,38,dx-3,3,i==id?Sea:Slate,ShapeType.Plain);
            }
            Label(p,titleDepot[id],32,bottom+3,396,54,34,Light,true);
            Label(p,typeDepot[id],34,bottom+52,435,30,16,Muted);
            float x=470,cell=(w-x-36)/3;
            void ActionKey(int i,string title,Action click,bool primary=false){
                Key35(p,title,x+cell*i,bottom+12,cell-8,68,click,primary?Sea:Slate,primary?Ink:Light,18);
            }
            if(ep||vl){
                var journey=ep?FleetJourney35.Passenger:FleetJourney35.Freight;
                bool ok=ep?host.PassengerOK:host.FreightOK;
                ActionKey(0,"Наблюдать",()=>host.Choose39(journey,false,true));
                ActionKey(1,"Новый рейс",ok?(Action)(()=>host.Choose(journey,false)):null);
            }else{
                ActionKey(0,"Наблюдать",()=>host.Depart45(new Consist41(codes45[route]),0,false,false,true));
                if(route==4)ActionKey(1,"Состав ЭД4М",()=>{
                    builder41=true;slot41=5;previous41=null;
                    var code=PlayerPrefs.GetString(LayoutKey41+5,Ed301.Local);
                    draft41=new Consist41(Ed301.Valid(code)?code:Ed301.Local);selected41=draft41.Count-1;Rebuild();
                });
                else ActionKey(1,"Вести поезд",()=>host.Depart45(new Consist41(codes45[route]),0,false,false,false));
            }
            ActionKey(2,"Маршруты   ›",()=>{train45=route;routes45=true;Rebuild();},true);
            float step=(w-56)/5;
            void Foot(int k,string label,Action tap)=>Key35(p, label,32+k*step,h-84,step-8,68,tap,Slate,Light,17);
            Foot(0,"Конструктор",OpenBuilder41);
            Foot(1,"Сценарии",()=>{missionMenu=true;Rebuild();});
            Foot(2,"ВЛ85 + Чижик",host.StartRecovery);
            Foot(3,"ТЭМ18ДМ",()=>{temMenu=true;Rebuild();});
            if(ep)Foot(4,host.Owner.ModernEp39?"Кабина · новая":"Кабина · старая",()=>{host.Owner.NextEp39(); Rebuild();});
            else Foot(4,"Следующий   ›",()=>ShiftDepot(1));
            if(ep||vl){
                var savedKind=ep?FleetJourney35.Passenger:FleetJourney35.Freight;
                if(host.HasSave(savedKind))Key35(p,"Продолжить",w-230,106,196,62,()=>host.Choose(savedKind,true),Panel,Sea,19);
            }
            if(!string.IsNullOrEmpty(host.Status)){
                Box(p,120,99,w-370,42,Panel);
                Label(p,host.Status,125,99,w-380,42,16,Orange,true,C);
            }

        }
    }
}

namespace RailSim {
    internal sealed partial class FleetHost35 {
        Transform hallDepot,modelDepot;
        Vl10Rig58 electricDepot;
        Vl85Rig35 heavyDepot;
        TemRig42 dieselDepot;
        EdRig301 emuDepot;
        Mesh hallMesh;
        int wantedDepot=-1,shownDepot=-1;
        Consist41 planDepot;
        bool cabDepot,shownCabDepot;
        float fadeDepot,orbitDepot=7,heightDepot=3,lastDragDepot,desiredOrbitDepot=7,desiredHeightDepot=3;
        float yawDepot,pitchDepot;
        FleetDrive35 parkedDepot;
        Vector3 lastEyeDepot;
        internal void DragGallery(Vector2 d){
            lastDragDepot=Time.unscaledTime;
            if(cabDepot){
                yawDepot=Mathf.Clamp(yawDepot-d.x*.16f,-115,115);
                pitchDepot=Mathf.Clamp(pitchDepot+d.y*.15f,-48,68);
            }else{
                desiredOrbitDepot-=d.x*.042f;
                desiredHeightDepot=Mathf.Clamp(desiredHeightDepot+d.y*.014f,.8f,5.05f);
            }
        }
        bool worldDepot,stockDepot,deskDepot;
        Vector3 eyePosDepot;
        Quaternion eyeRotDepot;
        float fovDepot,nearDepot;
        string faultDepot="";
        internal void OpenGallery(int route,Consist41 plan,bool inside){
            if(cabDepot!=inside||wantedDepot!=route){
                lastDragDepot=Time.unscaledTime-1.6f;
                yawDepot=pitchDepot=0;
                if(wantedDepot!=route)desiredOrbitDepot=orbitDepot=7;
            }
            wantedDepot=route;planDepot=plan;cabDepot=inside;
            if(hallDepot)return;
            worldDepot=world.gameObject.activeSelf;stockDepot=old.gameObject.activeSelf;deskDepot=desk.gameObject.activeSelf;
            eyePosDepot=eye.transform.position;eyeRotDepot=eye.transform.rotation;
            fovDepot=eye.fieldOfView;nearDepot=eye.nearClipPlane;
            hallDepot=new GameObject("Сосновая • цех 07").transform;
            world.gameObject.SetActive(false);desk.gameObject.SetActive(false);old.gameObject.SetActive(false);
            fadeDepot=1;
            try{hallMesh=world.BuildGallery(hallDepot,rail);}
            catch(Exception e){Debug.LogException(e);}
        }
        void DropDepot(){
            if(modelDepot){modelDepot.gameObject.SetActive(false);Destroy(modelDepot.gameObject);modelDepot=null;}
            electricDepot?.Dispose();electricDepot=null;
            heavyDepot?.Dispose();heavyDepot=null;
            emuDepot?.Dispose();emuDepot=null;
            dieselDepot?.ReleaseSnow69();dieselDepot=null;
            if(old)old.gameObject.SetActive(false);
        }
        internal void CloseGallery(){
            if(!hallDepot)return;
            DropDepot();
            if(hallMesh)Destroy(hallMesh);
            hallDepot.gameObject.SetActive(false);Destroy(hallDepot.gameObject);hallDepot=null;
            shownDepot=wantedDepot=-1;parkedDepot=null;
            if(world)world.gameObject.SetActive(worldDepot);
            if(old){old.FleetCoachBodies35(true);old.gameObject.SetActive(stockDepot);}
            if(desk)desk.gameObject.SetActive(deskDepot);
            if(eye){
                eye.transform.SetPositionAndRotation(eyePosDepot,eyeRotDepot);
                eye.fieldOfView=fovDepot;eye.nearClipPlane=nearDepot;
            }
        }
        void DisplayDepot(){
            DropDepot();desk.gameObject.SetActive(false);shownDepot=wantedDepot;faultDepot="";
            modelDepot=new GameObject(planDepot.Engine).transform;modelDepot.SetParent(hallDepot,false);
            // The preview has no saved run, dispatch or cargo simulation.
            var preview=parkedDepot=FleetDrive35.FromConsist(planDepot.Ed?planDepot:new Consist41(planDepot.Code.Substring(0,1)));
            if(planDepot.Ed){
                emuDepot=new EdRig301(modelDepot,preview);
            }else if(planDepot.Twin58){
                electricDepot=new Vl10Rig58(modelDepot,preview);
            }else if(planDepot.Tem){
                dieselDepot=new TemRig42(modelDepot);
            }else if(planDepot.VL){
                heavyDepot=new Vl85Rig35(modelDepot);heavyDepot.SetWireRoute(rail,false);
            }else{
                old.FleetCoachBodies35(false);old.gameObject.SetActive(true);
                old.Place(0,0,JourneyId.Meet707);
            }
        }
        // Straight runs along each flank joined by semicircles around the couplers.
        void OrbitGallery(float dt){
            if(Input.touchCount>0||Input.GetMouseButton(0))lastDragDepot=Time.unscaledTime;
            const float radius=8.3f;
            float half=planDepot.LeadLength*.5f;
            float span=planDepot.Ed?planDepot.Length:2*half;
            float arc=Mathf.PI*radius;
            float speed=Mathf.SmoothStep(0,1.85f,Time.unscaledTime-lastDragDepot-3);
            desiredOrbitDepot+=speed*dt;
            float ease=1-Mathf.Exp(-13*dt);
            orbitDepot=Mathf.Lerp(orbitDepot,desiredOrbitDepot,ease);
            heightDepot=Mathf.Lerp(heightDepot,desiredHeightDepot,ease);
            float d=Mathf.Repeat(orbitDepot+arc*.5f,2*(arc+span));
            bool back=d>=arc+span;
            if(back)d-=arc+span;
            float sign=back?-1:1;
            float angle=Mathf.Min(d,arc)/radius-Mathf.PI*.5f;
            float straight=Mathf.Max(0,d-arc);
            float end=back?half-span:half;
            float x=sign*radius*Mathf.Sin(angle);
            float z=end+sign*(radius*Mathf.Cos(angle)-straight);
            float targetZ=end-sign*straight;
            // Blend the view direction through the ends instead of snapping at a tangent.
            float lead=4*Mathf.Sin(angle)*Mathf.Sin(angle);
            if(straight>0)lead*=Mathf.Cos(Mathf.PI*straight/span);
            targetZ-=sign*lead;
            var frame=rail.At(0);
            var offset=new Vector3(Mathf.Clamp(x,-8.3f,8.3f),heightDepot,Mathf.Clamp(z,-151,30));
            var aim=new Vector3(0,1.15f,targetZ);
            eye.transform.SetPositionAndRotation(frame.Position+frame.Rotation*offset,
                frame.Rotation*Quaternion.LookRotation(aim-offset));
            eye.fieldOfView=67;eye.nearClipPlane=.075f;
        }
        void PoseGallery(Vector3 pos){
            var r=parkedDepot;
            lastEyeDepot=pos;
            if(emuDepot!=null)emuDepot.Present(rail,0,r,0,pos,true,cabDepot,cabDepot,true,Safety,false);
            else if(electricDepot!=null)electricDepot.Present(mainPath,0,pos,cabDepot,false,true,cabDepot,false,0,0,false,0,0);
            else if(dieselDepot!=null)dieselDepot.Present(mainPath,0,r,pos,cabDepot,true,cabDepot,false,false);
            else if(heavyDepot!=null){
                heavyDepot.Present(mainPath,0,0,pos,true,0,0);
                heavyDepot.Headlights(true,false);
                heavyDepot.ShowCab38(cabDepot,false,true,r,cabDepot,true,false,default(Aspect),0,0,false,Safety);
            }else{
                old.ShowLoco(!cabDepot);old.UpdateDetail(pos,true,Owner.RenderPressure);
                desk.gameObject.SetActive(cabDepot);
                if(cabDepot){
                    var frame=rail.At(0);
                    desk.transform.SetPositionAndRotation(frame.Position+frame.Rotation*new Vector3(.75f,3.59f,9.35f),frame.Rotation);
                    desk.SetInstruments(0,0,1,0,0,false,0,Aspect.Stop,1,DoorPhase.Locked,Owner.FleetDarkR4,0,0);
                }
            }
        }
        void SeatGallery(){
            eye.nearClipPlane=.035f;
            if(emuDepot!=null)emuDepot.Camera(eye,FleetView35.Cab,false,false,yawDepot,pitchDepot);
            else if(electricDepot!=null)electricDepot.Seat(eye,false,false,yawDepot,pitchDepot);
            else if(dieselDepot!=null)dieselDepot.Seat(eye,false,false,yawDepot,pitchDepot);
            else{
                var seat=heavyDepot!=null?heavyDepot.CabTransform38:desk.transform;
                eye.fieldOfView=62;
                eye.transform.SetPositionAndRotation(heavyDepot!=null?seat.TransformPoint(Vl85Cab38.Seated):seat.position,
                    seat.rotation*Quaternion.Euler(8+pitchDepot,yawDepot,0));
            }
        }
        void GalleryFrame(){
            if(!hallDepot)return;
            float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);
            bool change=wantedDepot!=shownDepot||shownCabDepot!=cabDepot;
            fadeDepot=Mathf.MoveTowards(fadeDepot,change?1:0,dt*7);
            if(!change||fadeDepot>=1){
                bool reload=wantedDepot!=shownDepot;
                shownCabDepot=cabDepot;
                try{
                    if(!cabDepot)OrbitGallery(dt);
                    var pos=cabDepot?rail.At(planDepot.LeadLength*.5f).Position:eye.transform.position;
                    if(reload)DisplayDepot();
                    if(modelDepot){
                        if(change||(pos-lastEyeDepot).sqrMagnitude>4)PoseGallery(pos);
                        if(cabDepot)SeatGallery();
                    }
                }catch(Exception e){
                    DropDepot();desk.gameObject.SetActive(false);Debug.LogException(e);
                    faultDepot="Не удалось показать модель "+planDepot.Engine;
                }
            }
            ui.GalleryFade(fadeDepot,faultDepot);
        }
    }
}
