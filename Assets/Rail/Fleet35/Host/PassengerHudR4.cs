using System;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim {
    // EP20 HUD. Positions, shapes, palette, font and lever response from the existing DriverUI.
    // The screen reads and writes ONLY FleetDrive35; no legacy Trip is made or advanced.
    internal sealed partial class FleetPanel35 {
        protected override bool WorldPointer(int id, Vector2 p, TouchPhase phase, float scale)=>host!=null&&host.Run?.Sort78==null&&host.Run?.Sorting77!=true&&host.Run?.ShiftBusy76!=true&&!host.Rider.Active&&(host.IsFreight?host.Pointer801(id,p,phase,scale):host.Pointer709(id,p,phase,scale));
        protected override void CancelWorldInputs(){if(host!=null){host.ClearPointer709();host.Release38();}}
        Text v709,limit709,timer709,target709,range709,aspect709,advice709,traction709,brake709,reverse709,urgent709,door709,doorView709,focus709,lights709,wipers709,collector709,fps709,stop709,station709,shunt709;
        Image lamp709,doorSurface709;
        RectTransform powerHandle709,brakeHandle709,bar709,cue709;
        static void Show709(GameObject obj,bool on){if(obj.activeSelf!=on)obj.SetActive(on);}
        static readonly Color Ink709 = new Color32(9, 22, 31, 255);
        static readonly Color Panel709 = new Color32(9, 23, 33, 224);
        static readonly Color Frost709 = new Color32(225, 238, 239, 255);
        static readonly Color Muted709 = new Color32(172, 196, 205, 255);
        static readonly Color Amber709 = new Color32(255, 190, 64, 255);
        static readonly Color Sea709 = new Color32(95, 235, 206, 255);
        static readonly Color Coral709 = new Color32(255, 109, 91, 255);
        static readonly Color Slate709 = new Color32(42, 63, 76, 238);
        const TextAnchor Center709 = TextAnchor.MiddleCenter;
        const TextAnchor Right709 = TextAnchor.MiddleRight;

        Text Key709(RectTransform parent, string title, float x, float y, float w, float h,
                 Action tap, Color bg, Color fg, int size = 21)
        {
            float minimum=Mathf.CeilToInt(44f/CanvasUnit30());h=Mathf.Max(h,minimum);w=Mathf.Max(w,minimum);
            var key = Box(parent, x, y, w, h, bg).rectTransform;
            Button(key, tap);
            return Label(key, title, 0, 0, w, h, size, fg, true, Center709);
        }

        RectTransform Lever709(RectTransform page, float x, bool traction, Color accent, out Text amount)
        {
            var body = Box(page,x,Height-443,126,342,Panel709).rectTransform;
            Label(body,traction ? "ТЯГА" : "ТОРМОЗ",0,8,126,31,18,Muted709,true,Center709);
            amount = Label(body,"0%",0,37,126,39,26,accent,true,Center709);
            Box(body,58,96,10,212,Ink709,ShapeType.Plain);
            int ticks=!traction&&host.Run.Ed?6:10;
            for (int i=0; i<=ticks; ++i)
            {
                float w = i%(ticks/2) == 0 ? 21 : 11;
                Box(body,43-w,95+212f*i/ticks,w,2,Muted709,ShapeType.Plain);
                Box(body,83,95+212f*i/ticks,w,2,Muted709,ShapeType.Plain);
            }
            var handle = Box(body,15,286,96,43,accent).rectTransform;
            for (int i=0; i<3; ++i) Box(handle,29,14+i*6,38,2,Ink709,ShapeType.Plain);
            Drag(body, p =>
            {
                float amount01 = Mathf.Round(20 * Mathf.Clamp01((308-p.y)/212)) / 20;
                if (traction) host.Run.SetPower(amount01);
                else if(host.Run.Ed)host.Run.EdValve(Mathf.RoundToInt(6*Mathf.Clamp01((p.y-96)/212)));
                else host.Run.SetBrake(amount01);
            });
            return handle;
        }

        int GuideSlots30=>host.Owner.ModernEp39?12:11;
        Text guideToggle,guideLegend,zoomButton;RectTransform[] guideRoots;
        RectTransform[,] corners;DeskPatch30[] previousGuide;float nextGuide;int visibleLast=-1,minLast=-1;
        void BuildCabGuide(RectTransform page)
        {
            guideRoots=null;corners=null;guideLegend=null;nextGuide=0;visibleLast=minLast=-1;
            Key709(page,"Центр",Width-350,98,93,48,host.CenterR4,Panel709,Frost709,17);
            guideToggle=Key709(page,"Метки",164,123,110,49,host.ToggleGuideR4,Panel709,host.GuideR4?Sea709:Muted709,17);
            guideToggle.transform.parent.gameObject.SetActive(host.FocusR4&&!host.Run.Ed);
            zoomButton=Key709(page,host.ZoomR4?"Весь пульт":"Приборы",20,123,136,49,host.InstrumentsR4,Panel709,Frost709,18);
            zoomButton.transform.parent.gameObject.SetActive(host.FocusR4);
            if(host.Run.Ed||!host.FocusR4 || !host.GuideR4)return;
            // Pure overlay, no registered touch owners and no one-object-per-frame rebuilding.
            guideRoots=new RectTransform[GuideSlots30];corners=new RectTransform[GuideSlots30,8];previousGuide=new DeskPatch30[GuideSlots30];
            for(int i=0;i<GuideSlots30;i++)
            {
                var root=Box(page,0,0,1,1,new Color(0,0,0,0),ShapeType.Plain).rectTransform;
                guideRoots[i]=root;
                for(int k=0;k<8;k++)corners[i,k]=Box(root,0,0,9,2,i==1?Amber709:Sea709,ShapeType.Plain).rectTransform;
                root.gameObject.SetActive(false);
            }
            var help=Box(page,20,Height-159,276,59,Panel709).rectTransform;OpaqueHUD(help);
            guideLegend=Label(help,"Зоны пульта",9,2,258,27,17,Sea709,true);
            Label(help,"Рычаг ↑↓ · сброс ЭКСТР. 0,6 с",9,28,258,25,15,Frost709);
        }
        public void RefreshCabGuides(){nextGuide=0;UpdateCabGuides();}
        public void UpdateCabGuides()
        {
            if(!host.Driving709)return;
            if(guideToggle && guideToggle.transform.parent.gameObject.activeSelf!=host.FocusR4)
                guideToggle.transform.parent.gameObject.SetActive(host.FocusR4&&!host.Run.Ed);
            if(zoomButton){
                if(zoomButton.transform.parent.gameObject.activeSelf!=host.FocusR4)zoomButton.transform.parent.gameObject.SetActive(host.FocusR4);
                string caption=host.ZoomR4?"Весь пульт":"Приборы";if(zoomButton.text!=caption)zoomButton.text=caption;
            }
            if(guideRoots==null)return;
            bool available=host.FocusR4&&!host.Run.Ed&&host.GuideR4&&host.CabR4;
            if(guideLegend && guideLegend.transform.parent.gameObject.activeSelf!=available)guideLegend.transform.parent.gameObject.SetActive(available);
            if(!available){for(int j=0;j<guideRoots.Length;j++)if(guideRoots[j].gameObject.activeSelf)guideRoots[j].gameObject.SetActive(false);return;}
            if(Time.unscaledTime<nextGuide)return;nextGuide=Time.unscaledTime+.05f;
            float scale=CanvasUnit30();int visible=0,min=int.MaxValue;
            for(int i=0;i<guideRoots.Length;i++)
            {
                var marker=guideRoots[i];
                bool ok=host.Target709(i,scale,out var patch,out var kind);
                var screen=new Vector2(patch.X,patch.Y);var xy=GuideCanvasPoint30(screen);
                ok=ok && xy.x>=patch.EdgeX/scale && xy.y>=patch.EdgeY/scale &&
                    xy.x<=Width-patch.EdgeX/scale && xy.y<=Height-patch.EdgeY/scale && GuideWorldUncovered30(screen);
                bool was=marker.gameObject.activeSelf;if(was!=ok)marker.gameObject.SetActive(ok);if(!ok)continue;
                visible++;min=System.Math.Min(min,(int)(patch.MinSpan+.1f));
                var old=previousGuide[i];float epsilon=.18f*scale;
                if(was&&System.Math.Abs(old.X-patch.X)<epsilon&&System.Math.Abs(old.Y-patch.Y)<epsilon&&
                    System.Math.Abs(old.HX-patch.HX)<epsilon&&System.Math.Abs(old.HY-patch.HY)<epsilon&&
                    System.Math.Abs(old.VX-patch.VX)<epsilon&&System.Math.Abs(old.VY-patch.VY)<epsilon)continue;
                previousGuide[i]=patch;marker.anchoredPosition=new Vector2(xy.x,-xy.y);
                // Corners follow the exact oriented picking parallelogram, not its
                // axis-aligned screen box. The outline itself never intercepts input.
                for(int k=0;k<4;k++)
                {
                    float sx=(k&1)==0?-1:1,sy=(k&2)==0?-1:1;
                    var origin=new Vector2((sx*patch.HX+sy*patch.VX)/scale,(sx*patch.HY+sy*patch.VY)/scale);
                    var a=corners[i,2*k];var b=corners[i,2*k+1];a.anchoredPosition=b.anchoredPosition=origin;
                    a.localRotation=Quaternion.Euler(0,0,(float)(System.Math.Atan2(-sx*patch.HY,-sx*patch.HX)*180/System.Math.PI));
                    b.localRotation=Quaternion.Euler(0,0,(float)(System.Math.Atan2(-sy*patch.VY,-sy*patch.VX)*180/System.Math.PI));
                }
            }
            if(visible!=visibleLast||min!=minLast){visibleLast=visible;minLast=min;
                guideLegend.text=visible==0?"Поверните взгляд к пульту":$"Зоны: {visible}/{GuideSlots30}  ·  мин. {min} ед.";}
        }
        void Driving709R4(RectTransform page){
            var r=host.Run;
            var pace=Box(page,20,20,262,93,Panel709).rectTransform;OpaqueHUD(pace);
            v709=Label(pace,"0",9,2,106,82,56,Color.white,true,Right709);
            Label(pace,"км/ч",121,27,64,43,20,Muted709);
            Box(pace,180,13,66,66,new Color32(234,63,52,255),ShapeType.Circle);
            Box(pace,186,19,54,54,Frost709,ShapeType.Circle);
            limit709=Label(pace,"",180,13,66,66,24,Ink709,true,Center709);
            fps709=Label(pace,"",116,68,64,23,15,Sea709,false,Center709);
            var trip=Box(page,Width/2-237,20,474,124,Panel709).rectTransform;OpaqueHUD(trip);
            target709=Label(trip,"",20,5,170,41,19,Frost709,true);
            timer709=Label(trip,"",313,5,139,41,23,Frost709,true,Right709);
            range709=Label(trip,"",186,5,122,41,20,Frost709,false,Center709);
            lamp709=Box(trip,20,52,14,14,Sea709,ShapeType.Circle);
            aspect709=Label(trip,"",46,42,405,32,20,Muted709);
            Box(trip,20,80,434,3,Slate709,ShapeType.Plain);bar709=Box(trip,20,80,2,3,Sea709,ShapeType.Plain).rectTransform;
            for(int k=1;k<host.Run.StopCount-1;k++){
                float mark=host.Run.Mark45(k);
                Box(trip,16+434f*(host.Run.Return39?1-mark:mark),76,8,9,Amber709,ShapeType.Circle);
            }
            stop709=Label(trip,"",20,89,434,29,17,Sea709);
            focus709=Key709(page,"Пульт",Width-350,20,93,68,host.FocusPassengerR4,Panel709,Sea709,16);
            var cameraKey=Key709(page,host.Extended39?host.ViewName:"Камера",Width-248,20,142,68,host.CameraNext,Panel709,Frost709);
            CameraHold(cameraKey,14,()=>host.CameraIndex,host.CameraLabel,host.CanUseCamera,host.SelectCamera);
            lights709=Key709(page,"Фары",Width-248,98,107,48,host.Owner.ToggleHeadlamps,Panel709,Sea709,17);
            wipers709=Key709(page,"Щётки",Width-132,98,112,48,host.Owner.ToggleWeatherWipers,Panel709,Sea709,17);
            float minimum=Mathf.CeilToInt(44f/CanvasUnit30());var pause=Box(page,Width-90,20,Mathf.Max(70,minimum),Mathf.Max(68,minimum),Panel709).rectTransform;Button(pause,host.Pause);
            Box(pause,24,21,7,26,Frost709,ShapeType.Plain);Box(pause,39,21,7,26,Frost709,ShapeType.Plain);
            // Same auxiliary area as the legacy dispatcher; never cover the physical controls in desk mode.
            float thirdY=Mathf.Max(154,98+minimum+8);
            station709=Key709(page,"Станция",Width-300,thirdY,142,66,host.ShowStation37,Panel709,Amber709,18);
            shunt709=Key709(page,"Манёвр II",Width-150,thirdY,130,66,host.RequestStationShunt37,Panel709,Sea709,18);
            cue709=Box(page,Width/2-273,155,546,47,Panel709).rectTransform;OpaqueHUD(cue709);
            advice709=Label(cue709,"",0,0,546,47,21,Amber709,true,Center709);
            powerHandle709=Lever709(page,20,true,Sea709,out traction709);brakeHandle709=Lever709(page,Width-146,false,Amber709,out brake709);
            reverse709=Key709(page,"Вперёд",20,Height-88,136,68,()=>{if(host.CanReverseR4)host.Reverse();},Panel709,Frost709,19);
            Key709(page,"Гудок",166,Height-88,121,68,host.Horn,Panel709,Frost709,19);
            urgent709=Key709(page,"Экстренный",Width-206,Height-88,186,68,()=>{r.ToggleEmergency();Refresh();},new Color32(168,42,38,245),Color.white,19);
            door709=Key709(page,"Открыть двери",Width/2-224,Height-93,258,72,host.Operate,Sea709,Ink709,22);
            doorSurface709=door709.transform.parent.GetComponent<Image>();
            doorView709=Key709(page,"К дверям",Width/2+45,Height-93,179,72,host.DoorCameraR4,Panel709,Frost709,20);
            collector709=Key709(page,"Токоприёмник",20,123,262,48,()=>{r.TogglePantographA();Refresh();},Panel709,Sea709,17);
            BuildGrip78(page,r.Sand78,false);
            BuildCabGuide(page);
        }
        void Refresh709R4(){
            if(!v709 || !v709.gameObject.activeInHierarchy)return;
            var r=host.Run;bool cab=host.CabR4,focus=host.FocusR4;
            int kmh=Mathf.RoundToInt(r.Kmh),lim=Mathf.RoundToInt(r.MaxKmh);
            Set(v709,Number52(kmh));v709.color=kmh>lim?Coral709:Frost709;Set(limit709,Number52(lim));
            Show709(fps709.gameObject,host.Owner.ShowLiveFPS);if(host.Owner.ShowLiveFPS)Set(fps709,host.Owner.LiveFpsText34);
            Set(target709,r.TargetName);if(r.Duty!=Duty40.Late)Set(timer709,Clock35(r.Elapsed));Set(range709,Fmt(r.DistanceToTarget*r.CabSign39));
            Aspect a=host.NextSignalR4(out float range);
            lamp709.color=r.Studio79==null&&r.Direction*r.CabSign39<0?Muted709:a==Aspect.Clear?Sea709:a==Aspect.Caution?Amber709:Coral709;
            string aspectText=r.Studio79==null&&r.Direction*r.CabSign39<0?"Задний ход":(a==Aspect.Clear?"Зелёный":a==Aspect.Caution?"Жёлтый":"Красный")+"  ·  "+Fmt(range);
            bar709.sizeDelta=new Vector2(434*Mathf.Clamp01(r.Progress45),3);
            if(!r.Built&&!r.Network&&r.Duty!=Duty40.Late)Set(stop709,"№709  ·  "+(r.StopIndex+1)+"/"+r.StopCount+"  ·  "+(r.DoorsLocked?"Двери заперты":"Посадка / высадка"));
            if(r.Ed&&!r.Network)Set(stop709,"ЭД4М  ·  №6201   "+(r.StopIndex+1)+"/4   ·   график "+Clock35(r.EdDue));
            else if(r.Built&&!r.Network&&r.Duty!=Duty40.Late)Set(stop709,r.Formation.Engines+" лок.  ·  "+r.Formation.Wagons+" ваг.  ·  "+Mathf.RoundToInt(r.MassKg/1000f)+" т  ·  "+Mathf.RoundToInt(r.Formation.Length)+" м");
            if(r.Network&&r.Duty!=Duty40.Late)Set(stop709,(r.Observer39?"Автоведение":"Машинист")+"  ·  "+(r.StopIndex+1)+"/"+r.StopCount+"  ·  "+(r.Studio79!=null||r.ExtendedLine?(r.Return39?"Двери слева":"Двери справа"):r.Diverging?"Стрелка вправо":"Стрелка влево"));
            if(r.Duty==Duty40.Late){
                if(r.Kmh>r.MaxKmh-2)v709.color=Amber709;
                Set(timer709,"− "+Clock35(r.SecondsLeft));timer709.color=r.SecondsLeft<=60?Coral709:Amber709;
                int delay=r.DelaySeconds;
                Set(stop709,(delay>0?"Опоздание ":"Запас ")+Mathf.Abs(delay)+" с   ·   "+(r.StopIndex+1)+"/"+r.StopCount+"   ·   без превышений");
                if(r.Phase==FleetPhase35.Running)aspectText+="  ·  цель "+Mathf.FloorToInt(r.AdvisoryKmh)+" км/ч";
            }
            if((ForestSignals72.AtExit(r)||KamenkaSignals80.AtExit(r))&&r.Direction*r.CabSign39>=0)
                aspectText=ForestSignals72.ExitName(r.Return39,false)+" · "+aspectText;
            Set(aspect709,aspectText);
            ShowGrip78(r.Grip78,r.Phase==FleetPhase35.Running&&!r.GateLocked,r.Observer39);
            powerHandle709.anchoredPosition=new Vector2(15,-286+r.Power*212);
            brakeHandle709.anchoredPosition=new Vector2(15,-286+(r.Ed?1-r.EdHandle:r.Brake)*212);
            Set(traction709,r.Ed?Ed301.Position(r.Power):Percent52(Mathf.RoundToInt(100*r.Power)));Set(brake709,r.Ed?r.EdLabel:Percent52(Mathf.RoundToInt(100*r.Brake)));
            Set(reverse709,r.Direction==0?"Нейтр.":r.Direction*r.CabSign39<0?"Назад":"Вперёд");reverse709.color=host.CanReverseR4?Frost709:Muted709;
            Set(urgent709,r.Emergency&&r.Stopped?"Сброс":"Экстренный");Set(focus709,focus?"Обзор":"Пульт");
            Show709(powerHandle709.parent.gameObject,!focus);Show709(brakeHandle709.parent.gameObject,!focus);
            bool at=r.Phase==FleetPhase35.Start||r.Phase==FleetPhase35.Stop||r.Phase==FleetPhase35.Final;
            Show709(door709.transform.parent.gameObject,at);Show709(doorView709.transform.parent.gameObject,at||host.DoorCamR4);
            Set(doorView709,host.DoorCamR4?"В кабину":"К дверям");
            Set(door709,r.Doors==FleetDoor35.Locked?"Открыть двери":r.Doors==FleetDoor35.Open?(r.DoorCommandAvailable?"Закрыть двери":"Посадка / высадка"):r.Doors==FleetDoor35.Opening?"Открываются":"Закрываются");
            doorSurface709.color=r.DoorCommandAvailable?(r.DoorsLocked?Sea709:Amber709):Slate709;door709.color=r.DoorCommandAvailable?Ink709:Frost709;
            lights709.color=host.Owner.Conditions.HeadOff?Muted709:Amber709;wipers709.color=host.Owner.WipersActive?Sea709:Muted709;
            Show709(collector709.transform.parent.gameObject,!cab);Set(collector709,r.PantographACommand?"Опустить токоприёмник":"Поднять токоприёмник");
            // Shunt button is only shown on its camera, away from the driving levers.
            bool stationCam=host.View==FleetView35.Station;
            Show709(station709.transform.parent.gameObject,!focus&&host.StationNear37);Set(station709,stationCam?"К составу":"Станция");
            Show709(shunt709.transform.parent.gameObject,stationCam&&host.StationShuntReady37);
            string hint=stationCam&&r.ShuntRequested37?r.ShuntMessage37:r.Notice;
            if(hint.Length==0&&!r.ContactA&&r.Power>0)hint="Нет контакта · тяга отключена";
            Set(advice709,hint);Show709(cue709.gameObject,hint.Length>0);advice709.color=r.Emergency||kmh>lim?Coral709:Amber709;
            UpdateCabGuides();
        }

    }
}
