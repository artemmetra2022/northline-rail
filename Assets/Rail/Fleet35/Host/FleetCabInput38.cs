using System;
using System.Collections.Generic;
using UnityEngine;
namespace RailSim {
    // A direction in FleetDrive is in route coordinates and never changes merely because a seat moves.
    // The local reverser, display and controller all use this same observer transform.
    internal static class VlDirection38 {
        internal static int Local(bool cabII,int routeDirection)=>cabII?-routeDirection:routeDirection;
        internal static int Route(bool cabII,int cabDirection)=>cabII?-cabDirection:cabDirection;
        internal static float LeverAngle(int local)=>local<0?-32f:local>0?0f:-16f;
        internal static string Name(int local)=>local<0?"НАЗАД":local>0?"ВПЕРЁД":"НЕЙТР.";
    }
    internal enum VlKey38 { Wheel,Brake,Aux,Reverse,PantoA,PantoB,Horn,Light,Dome,Wiper,Emergency,RB,Whistle62,Release62,Breaker62,Compressor62,Screen62,RightChs,LeftChs,SandChs,RedChs,RightLampChs,LeftLampChs,CompressorChs }
    internal sealed partial class FleetHost35 {
        internal bool Rear38{get;private set;} internal bool Focus38{get;private set;}
        internal bool IsCab38=>IsFreight&&(View==FleetView35.Cab||View==FleetView35.RearCab);
        internal bool CabChange38=>IsFreight&&Page==FleetPage35.Result&&Run.CanTurn39;
        internal string CabNote38{get;private set;}="";
        float noteEnd38;
        internal string CabHint38=>Time.unscaledTime<noteEnd38?CabNote38:"";
        internal void Note38(string s){CabNote38=s;noteEnd38=Time.unscaledTime+2.4f;}
        internal void CabSwitch38(){
            if(Run.Diesel&&Page==FleetPage35.Driving&&!Run.LeavingShed72){
                Rear38=!Rear38;SelectCamera(0);
            }else if(CabChange38)Turn39();
        }
        internal void Desk38(){if(Page!=FleetPage35.Driving||!IsFreight)return;ui.CancelCaptures();assistant72=false;Focus38=!IsCab38||!Focus38;View=Rear38?FleetView35.RearCab:FleetView35.Cab;yaw=pitch=0;Present(1);ui.Rebuild();}
        internal void Centre38(){if(!IsCab38)return;ui.CancelCaptures();yaw=pitch=0;PositionCam(Run.Position);}
        internal void Cycle38(){
            ui.CancelCaptures();Focus38=false;yaw=pitch=0;
            if(IsCab38)View=FleetView35.Train;else if(View==FleetView35.Train)View=FleetView35.Detail;
            else if(View==FleetView35.Detail&&MeetingInView)View=FleetView35.Meet;else View=Rear38?FleetView35.RearCab:FleetView35.Cab;
            Present(1);ui.Rebuild();
        }
        internal int LocalGear38=>Run==null?0:VlDirection38.Local(Rear38,Run.Direction);
        internal int LocalMotion38=>Run==null||Run.Stopped?0:VlDirection38.Local(Rear38,Math.Sign(Run.Speed));
        internal void SetLocalGear38(int local){
            if(Page!=FleetPage35.Driving||!IsFreight||(local!=1&&local!=-1))return;
            if(!Run.Stopped||Run.Power!=0||Run.Emergency){Note38("Реверс: остановись и сними тягу");ui.Refresh();return;}
            Run.SetReverser(VlDirection38.Route(Rear38,local));ui.Refresh();
        }
        internal void Key38(VlKey38 k,bool held=false){
            if(Page!=FleetPage35.Driving||!IsFreight)return;
            switch(k){
             case VlKey38.SandChs:if(Run.Chs)Run.Sand78();break;
             case VlKey38.RedChs:case VlKey38.RightLampChs:case VlKey38.LeftLampChs:
                if(Run.Chs)ten58.LampChs((int)k-(int)VlKey38.RedChs);break;
             case VlKey38.RightChs:case VlKey38.LeftChs:if(Run.Chs)ten58.WindowChs(Rear38,k==VlKey38.LeftChs);break;
             case VlKey38.Screen62:Run.CycleScreen62();Note38(Run.Screen62==0?"МСУД • ход":Run.Screen62==1?"МСУД • тормоза":"МСУД • энергия");break;
             case VlKey38.Whistle62:if(Run.Chs){if(Owner.Sound)ten58.SignalChs(true);}else CabWhistle39();break;
             case VlKey38.Release62:Run.SetAux38(0);break;
             case VlKey38.Breaker62:
                if(!Run.Observer39){Run.SetPower(0);Run.EdBreaker=!Run.EdBreaker;Note38(Run.EdBreaker?"ГВ включён":"ГВ отключён");}break;
             case VlKey38.CompressorChs:case VlKey38.Compressor62:
                if(!Run.Observer39){Run.EdCompressor=!Run.EdCompressor;Note38(Run.EdCompressor?"Компрессор включён":"Компрессор отключён");}break;
             case VlKey38.Horn:Horn();break;
             case VlKey38.RB:if(!Run.Diesel&&Safety.Active)Safety.Confirm();break;
             case VlKey38.Reverse:SetLocalGear38(LocalGear38>0?-1:1);return;
             case VlKey38.PantoA:Run.TogglePantographA();break;case VlKey38.PantoB:Run.TogglePantographB();break;
             case VlKey38.Light:Owner.ToggleHeadlamps();break;case VlKey38.Dome:Owner.ToggleCabLamp();break;case VlKey38.Wiper:Owner.ToggleWeatherWipers();break;
             case VlKey38.Emergency:if(!Run.Emergency||held&&Run.Stopped)Run.ToggleEmergency();else Note38("Сброс на остановке: удерживай ЭКСТР. на пульте");break;
            }ui.Refresh();
        }
        sealed class Finger38{internal VlKey38 Key;internal Vector2 Down;internal float Time,Scale,Initial;internal bool Horn,OldEmergency;}
        readonly Dictionary<int,Finger38> fingers38=new Dictionary<int,Finger38>();
        static readonly string[] help38={"Штурвал: тяга ↑↓","Кран поезда: тормоз ↑↓","Кран локомотива: тормоз ↑↓","Реверс","Токоприёмник секции I","Токоприёмник секции II","Тифон: нажми или удерживай","Фары","Освещение кабины","Щётки","Экстренное торможение / сброс","РБ • подтверждение бдительности","Свисток","Отпуск тормоза локомотива","Главный выключатель","Компрессор","МСУД • сменить страницу","Правая форточка","Левая форточка","Подача песка","Красные огни","Правый буферный фонарь","Левый буферный фонарь","Компрессор"};
        static readonly string[] target38={"Wheel","Brake","Aux","Reverse","PantoA","PantoB","Horn","Light","Dome","Wiper","Emergency","RB","Whistle62","Release62","Breaker62","Compressor62","Screen62","RightChs","LeftChs","SandChs","RedChs","RightLampChs","LeftLampChs","CompressorChs"};
        internal bool Project38(VlKey38 key,out Vector2 p,out float radius)=>Project38(key,out p,out radius,out _);
        float Hit38(VlKey38 key,Vector2 point,Vector2 centre,float radius){
            var delta=point-centre;
            if(key==VlKey38.Aux&&Run.Ermak){
                var tip=eye.WorldToScreenPoint(ten58.GripEnd215(Rear38));
                if(tip.z>.07f){
                    var span=new Vector2(tip.x,tip.y)-centre;
                    float t=Mathf.Clamp01(Vector2.Dot(delta,span)/Mathf.Max(1,span.sqrMagnitude));
                    delta-=span*t;
                }
            }
            return delta.magnitude/radius;
        }
        internal int FocusPoint69(Vector2 point,out Vector3 aim,out bool low){
            aim=default;low=false;int slot=-1;float best=1.00001f;
            for(int i=0;i<target38.Length;i++){
                var key=(VlKey38)i;
                if(!Project38(key,out var pixel,out float radius,out var pos))continue;
                float cost=Hit38(key,point,pixel,radius);
                if(cost>=best)continue;
                best=cost;slot=i;aim=pos;
                low=key<=VlKey38.Reverse||Run.Diesel||Run.Ermak&&key!=VlKey38.Screen62;
            }
            if(slot<0&&Run.Ermak){
                // The original KLUB face sits beside the MSUD page selector.
                Vector3 centre=ten58.Body(Rear38).TransformPoint(new Vector3(.7136f,2.879f,7.948f));
                var pixel=eye.WorldToScreenPoint(centre);
                if(pixel.z>.07f){
                    float focal=eye.pixelHeight/(2*Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f));
                    if((point-new Vector2(pixel.x,pixel.y)).magnitude<.118f*focal/pixel.z){
                        aim=centre;return target38.Length;
                    }
                }
            }
            return slot;
        }
        bool Project38(VlKey38 key,out Vector2 p,out float radius,out Vector3 pos){
            pos=default;
            p=default;radius=0;if(key==VlKey38.RB&&!Safety.Active)return false;if(!IsCab38||Page!=FleetPage35.Driving)return false;
            if(key>VlKey38.Screen62&&!Run.Chs)return false;
            if(key>VlKey38.RB&&!Run.Ermak&&!Run.Chs)return false;
            if(Run.Diesel){if(key>VlKey38.Aux)return false;}
            else if(!Run.Twin58&&(head==null||head.CabTransform38==null))return false;
            Vector3 local=Vector3.zero;
            switch(key){case VlKey38.Brake:local+=new Vector3(-.072f,0,-.077f);break;case VlKey38.Aux:local+=new Vector3(-.075f,0,-.097f);break;
              case VlKey38.Reverse:local+=new Vector3(-.072f,.096f,-.084f);break;case VlKey38.Wheel:local.y+=.012f;break;}
            if(Run.Twin58){if(!ten58.Anchor(Rear38,(int)key,out pos))return false;}
            else pos=Run.Diesel?tem.Lever(Rear38,(int)key):head.CabAnchor38(target38[(int)key],local);Vector3 sp=eye.WorldToScreenPoint(pos);
            if(sp.z<.07f||sp.x<0||sp.y<0||sp.x>Screen.width||sp.y>Screen.height)return false;
            p=new Vector2(sp.x,sp.y);float physical=Run.Chs&&(key==VlKey38.LeftChs||key==VlKey38.RightChs)?.1f:key==VlKey38.Screen62?.064f:key==VlKey38.RB?.029f:key==VlKey38.Wheel?.084f:key==VlKey38.Aux||key==VlKey38.Brake?.034f:.014f;
            float focal=eye.pixelHeight/(2*Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f));radius=Mathf.Clamp(focal*physical/sp.z,22,Mathf.Max(28,eye.pixelHeight*.095f));return true;
        }
        internal bool VentTap58(Vector2 point){
            if(Page!=FleetPage35.Driving||Run==null||(!IsCab38&&!CabR4)||Walk.Active||Rider.Active)return false;
            var ray=eye.ScreenPointToRay(point);
            bool opened;
            if(Run.Chs)return ten58.TapWindowChs(Rear38,ray);
            if(Run.VL10){
                if(!ten58.TapVent58(Rear38,ray,out opened))return false;
            }else{
                Transform frame=Run.Ed?unit301.FreeLensFrame69:Run.Ermak?ten58.Body(Rear38):
                    Run.Diesel?tem.Body:IsFreight?head.CabTransform38:desk.transform;
                if(!SideVent72.Tap(frame,ray,out opened))return false;
            }
            Note38(opened?"Форточка открыта":"Форточка закрыта");
            return true;
        }
        internal bool Pointer801(int id,Vector2 point,TouchPhase phase,float scale){
            if(phase==TouchPhase.Began){
                if(!IsCab38||Page!=FleetPage35.Driving||fingers38.ContainsKey(id))return false;
                VlKey38 pick=0;float best=1.00001f;bool got=false;
                for(int i=0;i<target38.Length;i++){var key=(VlKey38)i;if(!Project38(key,out var px,out float rad))continue;float d=Hit38(key,point,px,rad);if(d<best){best=d;pick=key;got=true;}}
                if(!got)return false;foreach(var f in fingers38.Values)if(f.Key==pick)return true;
                Note38(Run.Diesel&&pick==VlKey38.Wheel?"Контроллер • тяга ↑↓":help38[(int)pick]);fingers38[id]=new Finger38{Key=pick,Down=point,Time=Time.unscaledTime,Scale=Mathf.Max(.1f,scale),Initial=pick==VlKey38.Wheel?Run.Power:pick==VlKey38.Aux?Run.Aux38:(Run.Ermak||Run.Chs)?Run.EdHandle:Run.Brake,OldEmergency=Run.Emergency};return true;
            }
            if(!fingers38.TryGetValue(id,out var g))return false;
            bool cancel=phase==TouchPhase.Canceled||Page!=FleetPage35.Driving||!IsCab38;
            bool end=phase==TouchPhase.Ended;var delta=(point-g.Down)/g.Scale;float heldFor=Time.unscaledTime-g.Time;
            if(!cancel){if(g.Key==VlKey38.Wheel||g.Key==VlKey38.Brake||g.Key==VlKey38.Aux){
                  if(phase!=TouchPhase.Stationary){float raw=Mathf.Clamp01(g.Initial+((Run.Ermak||Run.Chs)&&g.Key!=VlKey38.Wheel?-1:1)*delta.y/145f);
                  float v=(Run.Ermak||Run.Chs)?(g.Key==VlKey38.Aux?Mathf.Round(raw*5)/5:raw):Mathf.Round(raw*20)/20;if(g.Key==VlKey38.Wheel)Run.SetPower(v);else if(g.Key==VlKey38.Aux)Run.SetAux38(v);else if(Run.Ermak||Run.Chs)Run.EdValve(Mathf.RoundToInt(6*v));else Run.SetBrake(v);}}
                else if(!Run.Chs&&g.Key==VlKey38.Horn&&!g.Horn&&!end&&heldFor>=.20f&&delta.magnitude<28){g.Horn=true;Owner.SignalWalker();if(Owner.Sound)sound.DeskHornBegin33();}
            }
            if(end||cancel){fingers38.Remove(id);if(g.Horn)sound.DeskHornEnd33(cancel);
                else if(!cancel&&delta.magnitude<28&&Project38(g.Key,out var px,out float rad)&&(px-point).magnitude<=rad&&g.Key>=VlKey38.Reverse&&(g.Key!=VlKey38.Emergency||Run.Emergency==g.OldEmergency))Key38(g.Key,heldFor>=.6f);}
            return true;
        }
        internal void Release38(){foreach(var f in fingers38.Values)if(f.Horn&&sound)sound.DeskHornEnd33(true);fingers38.Clear();}
    }
}
