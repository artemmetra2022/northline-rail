using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    public sealed partial class NorthLine
    {
        internal readonly Klub53 Safety=new Klub53();
        void CheckKlub(){
            var r=Run;
            int sign=r.Reversing?-1:1;
            float nose=sign>0?r.Front:r.Position-MeetPlan.PlayerTail;
            int mark=GameBlock39.Next(nose,sign,r.Coastal);
            bool signal=mark!=int.MinValue;
            r.NextTarget(out float range,out int limit);
            Safety.Step(r,DriveCanvas.KlubOn,r.Observer39,false,sign,r.Position,r.Kmh,r.Limit,range,limit,
                signal?GameBlock39.Legacy(r,mark,sign,false):Aspect.Clear,signal?(mark-nose)*sign:-1,
                r.Climate.Brake,false,r.Emergency,r.Stopped);
            if(Safety.Holding&&!r.Emergency)r.EmergencyButton();
        }
    }

    internal sealed partial class FleetHost35
    {
        internal readonly Klub53 Safety=new Klub53();
        void CheckKlub(){
            var r=Run;
            int sign=r.Speed==0?(r.Direction==0?r.CabSign39:r.Direction):r.Speed<0?-1:1;
            bool shunt=r.Duty==Duty40.Shunt||r.PickingUp||r.Rescue&&!r.Coupled;
            NextTargetR4(out float range,out int limit);
            Aspect code=NextSignalR4(out float signal);
            if(r.Studio79==null&&sign!=r.CabSign39){
                float nose=sign>0?r.Front:r.Tail;
                int mark=GameBlock39.Next(nose,sign,true);
                signal=mark==int.MinValue?-1:(mark-nose)*sign;
                code=signal<0?Aspect.Clear:GameBlock39.Head(mark,sign,true,Aspect.Clear,r.Tail,r.Front,false,false,0,0);
                if(ForestSignals72.BackingExit(r,sign,out float exit)){signal=exit;code=Aspect.Stop;}
            }else if(signal==0&&!(r.Network&&sign>0))signal=-1;
            Safety.Step(r,DriveCanvas.KlubOn,r.Observer39,shunt,sign,r.Position,r.Kmh,r.MaxKmh,range,limit,
                code,signal,r.Climate.Brake,IsFreight,r.Emergency,r.Stopped);
            if(Safety.Holding&&!r.Emergency)r.ToggleEmergency();
        }
    }

    public abstract partial class DriveCanvas
    {
        static int setting=-1;
        internal static bool KlubOn=>(setting<0?setting=PlayerPrefs.GetInt("Klub53",1):setting)!=0;
        void ToggleKlub(){
            setting=KlubOn?0:1;PlayerPrefs.SetInt("Klub53",setting);PlayerPrefs.Save();Rebuild();
        }
        Klub53 unit;
        Text values53,status53,button53;
        Image lamp53,buttonFace53;
        AudioSource alert53;
        static AudioClip whistle53;
        int next53;
        bool expanded53;
        internal void KlubHud(RectTransform page,Klub53 state,bool vlDesk=false){
            unit=state;
            if(!KlubOn&&!unit.Holding)return;
            var panel=Box(page,Width*.5f-238,Height-(vlDesk?168:243),476,70,new Color32(9,24,30,242)).rectTransform;
            lamp53=Box(panel,8,7,9,56,Sea,ShapeType.Plain);
            values53=Label(panel,"КЛУБ-У",24,2,340,33,18,Frost,true,Center);
            status53=Label(panel,"Самопроверка",21,34,347,31,16,Sea,false,Center);
            var info=Box(panel,20,0,345,70,Color.clear).rectTransform;
            Button(info,()=>{expanded53=!expanded53;next53=0;});
            button53=Key(panel,"РБ",370,5,101,60,Confirm53,Slate,Frost,21);
            buttonFace53=button53.transform.parent.GetComponent<Image>();
            alert53=panel.gameObject.AddComponent<AudioSource>();alert53.playOnAwake=false;
            alert53.spatialBlend=0;alert53.loop=true;alert53.volume=.35f;
            next53=0;
        }
        void Confirm53(){
            if(unit==null)return;
            unit.Confirm();next53=0;
        }
        void ShowKlub(){
            if(!values53||unit==null)return;
            var k=unit;
            if(Input.GetKeyDown(KeyCode.K))Confirm53();
            bool sound=game.Sound&&k.Active&&!k.Auto&&(k.Holding||k.Prompt>0||k.Exceed);
            if(sound&&!alert53.isPlaying){
                if(!whistle53){
                    const int rate=24000;
                    var samples=new float[rate/2];
                    for(int i=0;i<7200;i++)samples[i]=.55f*Mathf.Sin(2*Mathf.PI*880*i/rate)*Mathf.Clamp01(Mathf.Min(i,7200-i)/180f);
                    whistle53=AudioClip.Create("ЭПК",samples.Length,1,rate,false);whistle53.SetData(samples,0);
                }
                alert53.clip=whistle53;alert53.Play();
            }else if(!sound&&alert53.isPlaying)alert53.Stop();
            if(Time.frameCount<next53||!k.Active)return;
            next53=Time.frameCount+3;
            bool red=k.HasSignal&&k.Code==Aspect.Stop;
            string code=!k.HasSignal?"Б":red?"КЖ":k.Code==Aspect.Caution?"Ж":"З";
            lamp53.color=!k.HasSignal?Frost:red?Coral:k.Code==Aspect.Caution?Amber:Sea;
            values53.text=$"КЛУБ-У   {code}    {k.Actual} / {k.Allowed} км/ч";
            bool request=k.Prompt>0;
            buttonFace53.color=request?(k.Prompt%40<20?Amber:Coral):Slate;
            button53.color=request?Ink:Frost;
            button53.text=request?$"РБ  {(k.Prompt+49)/50}":"РБ";
            status53.color=k.Holding||k.Exceed?Coral:request?Amber:Sea;
            string reason=k.TripReason==Klub53.Fault.Vigilance?"Нет РБ":k.TripReason==Klub53.Fault.Signal?"Красный":"Скорость";
            if(k.Holding)status53.text=reason+(k.Actual>0?"  ·  АВТОСТОП":"  ·  Сброс экстр. тормоза");
            else if(k.Exceed&&!k.Auto)status53.text=k.Grace>0?$"ТОРМОЗИ  ·  ЭПК через {(k.Grace+49)/50} с":"Снизьте скорость";
            else if(request)status53.text="Подтвердите бдительность";
            else if(expanded53)status53.text=$"{k.Position} м  ·  РБ {(k.CheckIn+49)/50} с  ·  ЭПК {k.Events}";
            else status53.text=(k.Auto?"АВТО":k.Shunt?"МАН":k.RedTarget?"СТОП":"ЦЕЛЬ")+
                (k.Shunt?"  ·  маневровый режим":$"  {k.Target} км/ч  ·  {k.Remaining} м");
        }
    }
}
