// Feed native touch phases into the actual dialog, Key/Key709 and TouchCanvas.
// Graphics persistence, heat and the pipeline are tested by Optics78.
using System;
using UnityEngine;
using UnityEngine.UI;
namespace RailSim {
    partial class Keys80:DriveCanvas {
        public class State {
            public bool Ultra=true,Adaptive,ShowLiveFPS,Eco63,Testing57;
            public int FrameCap=120,Samples=4;
            public string ProfileName=>Ultra?"Ультра":"Стандарт";
            public string HeatLabel64="",PacingNote="",BudgetName="",PerformanceSummary="",SampleWindow="";
            public string SamplesLabel80=>"×"+Samples;
            public void ToggleSamples80(){Samples=6-Samples;}
            public void ToggleQuality(){Ultra=!Ultra;}
            public string NativeTimes(bool cpu)=>"";
            public void ToggleLiveFPS34(){ShowLiveFPS=!ShowLiveFPS;}
            public void ToggleAdaptive(){Adaptive=!Adaptive;}
            public void CycleFrameCap(){throw new Exception("other key");}
        }
        State game=new State();
        Keys80 host=>this;
        FleetDrive35 Run;
        bool heatPanel64,historyPanel59,testPanel57,viewSettings39,screenDetails34;
        bool graphics=true;
        Text pacingLabel34,samplesLabel80;
        Text[] displayLines34;
        int nextDisplayText34;
        const TextAnchor Center709=Center;
        Color Enamel38=>Ink;
        Color Brass38=>Amber;
        void HeatDialog64(RectTransform p){}void HistoryDialog59(RectTransform p){}void ViewSettingsDialog39(RectTransform p){}
        void DeviceDialog34(RectTransform p){}void TestDialog57(RectTransform p){}void TryCloseGraphics(){}
        protected override void Draw(RectTransform page){if(graphics)GraphicsDialog(page);else Aux(page);}
        protected override void Pan(Vector2 d){if(d.magnitude>0||game.Ultra)throw new Exception("escaped touch");}
        void Tap(float x,float y,TouchPhase end=TouchPhase.Ended){
            if(graphics){x+=(Width-560)*.5f;y+=(Height-688)*.5f;}
            float scale=CanvasUnit30();
            var point=new Vector2(Screen.safeArea.x+x*scale,Screen.safeArea.yMax-y*scale);
            foreach(var phase in new[]{TouchPhase.Began,end}){
                Input.Frame=new[]{new Touch{fingerId=9,position=point,phase=phase}};
                ReadInput();
            }
            Input.Frame=Array.Empty<Touch>();
        }
        static void Q(bool ok){if(!ok)throw new Exception("wrong button");}
        public void Test(int w,int h){
            Screen.width=w;Screen.height=h;Screen.safeArea=new Rect(18,12,w-36,h-24);
            Setup();
            Tap(400,189,TouchPhase.Canceled);Q(game.Samples==4);
            Tap(400,189);Q(game.Samples==2&&!game.Adaptive&&!game.ShowLiveFPS);
            Tap(400,82);Tap(400,189);Q(!game.Ultra&&game.Samples==2);
            Tap(400,82);Tap(400,189);Q(game.Ultra&&game.Samples==4);
            Tap(114,240);Q(game.Adaptive&&!game.ShowLiveFPS&&game.Samples==4);
            Tap(391,240);Q(game.Adaptive&&game.ShowLiveFPS&&game.Samples==4);
            graphics=false;
            foreach(string code in new[]{"KAUBUPNFUTCGUBP","SDDDDDD"})foreach(bool back in new[]{false,true}){
                Run=FleetDrive35.RouteRun(new Consist41(code),back?3:4,true,back,false,back?0:1);
                Rebuild();
                Tap(Width-76,296,TouchPhase.Canceled);Q(Run.Aux38==0);
                for(int i=1;i<=5;i++){Tap(Width-76,296);Q(Math.Abs(Run.Aux38-.2f*i)<.001f);}
                for(int i=4;i>=0;i--){Tap(Width-182,296);Q(Math.Abs(Run.Aux38-.2f*i)<.001f);}
            }
            Console.WriteLine($"PASS TouchCanvas {w}×{h}: MSAA/cancel/profile/neighbours, 215 ± Ermak + ChS, both directions");
        }
    }
}
