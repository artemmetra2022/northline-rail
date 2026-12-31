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
        bool broadside;
        Vector2 swipeDepot;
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
            if(Input.touchCount>1){swipeDepot=Vector2.zero;return;}
            if(Input.touchCount>0||Input.GetMouseButton(0))return;
            var d=swipeDepot;swipeDepot=Vector2.zero;
            if(Mathf.Abs(d.x)>Mathf.Max(60,Mathf.Abs(d.y)*1.3f))ShiftDepot(d.x<0?1:-1);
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
            Key35(p,broadside?"Ракурс  /  Сбоку":"Ракурс  /  Спереди",w-322,12,205,68,()=>{broadside=!broadside;Rebuild();},Slate,Sea,17);
            Label(p,(id+1).ToString("00")+" / 07",w-114,12,102,68,19,Sea,true,C);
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
            host.OpenGallery(route,new Consist41(codes45[route]),broadside);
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
        bool SideGallery;
        float sideDepot,fadeDepot,entryDepot,lengthDepot;
        bool worldDepot,stockDepot,deskDepot;
        Vector3 eyePosDepot;
        Quaternion eyeRotDepot;
        float fovDepot,nearDepot;
        string faultDepot="";
        internal void OpenGallery(int route,Consist41 plan,bool side){
            wantedDepot=route;planDepot=plan;SideGallery=side;
            if(hallDepot)return;
            worldDepot=world.gameObject.activeSelf;stockDepot=old.gameObject.activeSelf;deskDepot=desk.gameObject.activeSelf;
            eyePosDepot=eye.transform.position;eyeRotDepot=eye.transform.rotation;
            fovDepot=eye.fieldOfView;nearDepot=eye.nearClipPlane;
            hallDepot=new GameObject("Сосновая • цех 07").transform;
            world.gameObject.SetActive(false);desk.gameObject.SetActive(false);old.gameObject.SetActive(false);
            sideDepot=side?1:0;fadeDepot=1;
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
            shownDepot=wantedDepot=-1;lengthDepot=0;
            if(world)world.gameObject.SetActive(worldDepot);
            if(old){old.FleetCoachBodies35(true);old.gameObject.SetActive(stockDepot);}
            if(desk)desk.gameObject.SetActive(deskDepot);
            if(eye){
                eye.transform.SetPositionAndRotation(eyePosDepot,eyeRotDepot);
                eye.fieldOfView=fovDepot;eye.nearClipPlane=nearDepot;
            }
        }
        void DisplayDepot(Vector3 pos){
            DropDepot();shownDepot=wantedDepot;faultDepot="";entryDepot=0;
            modelDepot=new GameObject(planDepot.Engine).transform;modelDepot.SetParent(hallDepot,false);
            // The preview has no saved run, dispatch or cargo simulation.
            var preview=FleetDrive35.FromConsist(planDepot.Ed?planDepot:new Consist41(planDepot.Code.Substring(0,1)));
            if(planDepot.Ed){
                emuDepot=new EdRig301(modelDepot,preview);
                emuDepot.Present(rail,0,preview,0,pos,true,false,false,true,Safety,false);
            }else if(planDepot.Twin58){
                electricDepot=new Vl10Rig58(modelDepot,preview);
                electricDepot.Present(mainPath,0,pos,false,false,true,false,false,0,0,false,0,0);
            }else if(planDepot.Tem){
                dieselDepot=new TemRig42(modelDepot);
                dieselDepot.Present(mainPath,0,preview,pos,false,true,false,false,false);
            }else if(planDepot.VL){
                heavyDepot=new Vl85Rig35(modelDepot);heavyDepot.SetWireRoute(rail,false);
                heavyDepot.Present(mainPath,0,0,pos,true,0,0);
                heavyDepot.Headlights(true,false);
            }else{
                old.FleetCoachBodies35(false);old.gameObject.SetActive(true);
                old.Place(0,0,JourneyId.Meet707);old.ShowLoco(true);old.UpdateDetail(pos,true,Owner.RenderPressure);
            }
        }
        void GalleryFrame(){
            if(!hallDepot)return;
            float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);
            fadeDepot=Mathf.MoveTowards(fadeDepot,wantedDepot==shownDepot?0:1,dt*7);
            sideDepot=Mathf.MoveTowards(sideDepot,SideGallery?1:0,dt*1.65f);
            float blend=Mathf.SmoothStep(0,1,sideDepot);
            if(wantedDepot==shownDepot)lengthDepot=planDepot.LeadLength;
            float half=(lengthDepot>0?lengthDepot:planDepot.LeadLength)*.5f;
            float front=half;
            var frame=rail.At(0);
            float move=1-Mathf.SmoothStep(0,1,entryDepot);
            var offset=Vector3.Lerp(new Vector3(15+move,3.05f,front+11),new Vector3(Mathf.Max(24,half*2.5f),3.4f,0),blend);
            var target=Vector3.Lerp(new Vector3(0,1.2f,front-Mathf.Min(11,half*.74f)),new Vector3(0,1f,0),blend);
            var pos=frame.Position+frame.Rotation*offset;
            eye.transform.SetPositionAndRotation(pos,frame.Rotation*Quaternion.LookRotation(target-offset));
            eye.fieldOfView=(40-6*blend+6*Mathf.Sin(blend*Mathf.PI))*Mathf.Max(1,1.8f/eye.aspect);eye.nearClipPlane=.1f;
            if(fadeDepot>=1&&wantedDepot!=shownDepot){
                try{DisplayDepot(pos);}
                catch(Exception e){DropDepot();Debug.LogException(e);faultDepot="Не удалось показать модель "+planDepot.Engine;}
            }
            entryDepot+=dt;
            ui.GalleryFade(fadeDepot,faultDepot);
        }
    }
}
