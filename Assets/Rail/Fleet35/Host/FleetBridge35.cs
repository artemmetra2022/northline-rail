using System;
using UnityEngine;

namespace RailSim
{
    // One opt-in branch of the old menu; current Trip and its saved slots are never replaced by fleet data.
    public sealed partial class NorthLine
    {
        FleetHost35 fleet35;
        void FleetLegacyMenuVisible35(bool on){ui.CancelCaptures();Transform content=ui.transform.Find("Interface");if(content)content.gameObject.SetActive(on);}

        internal bool FleetDarkR4=>atmosphere.Frame.Darkness>.48f;
        internal void FleetDepotCamera35(){PositionCamera(0);}
        internal PassengerAssets[] FleetSkins35()=>crowd.FleetSkins35();

        internal void OpenFleet35()
        {
            if(Page!=ScreenMode.Menu||!enabled)return;
            if(!fleet35){
                var host=new GameObject("Депо • рейсы 0.3.6"); host.transform.SetParent(transform,false);
                fleet35=host.AddComponent<FleetHost35>();fleet35.Bind(this,route,world,consist,cab,eye,railAudio);
            }
            FleetLegacyMenuVisible35(false); StopArcs40();StopPerformance();enabled=false;
            otherTrain?.Dispose();otherTrain=new OpposingStock(transform,route,consist);
            crowd.gameObject.SetActive(false);fleet35.OpenHub();
        }
        internal void LeaveFleet35()
        {
            consist.gameObject.SetActive(true);consist.FleetCoachBodies35(true);crowd.gameObject.SetActive(true);
            FleetLegacyMenuVisible35(true); enabled=true;Menu();PositionCamera(0);
        }
        internal void FleetWeather35(float metres,Vector3 position,bool cabVisible,bool running,float elapsed){
            float preview=Mathf.Min(.25f,Time.unscaledDeltaTime);
            var oldSweep=cab.WiperSweep;
            cab.AdvanceFleetWipers35(running&&cabVisible?preview:0);
            atmosphere.Step(preview,running?preview:0,oldSweep,cab.WipersEnabled);
            sky.SeasonLight(ActiveSeason,CurrentClimate,preview);
            var options=atmosphere.Choice;sky.Weather(atmosphere.Frame,options,metres);StormFrame40(elapsed,running);
            cab.SetLighting(options.CabOn,!options.HeadOff);
            if(!fleet35.IsFreight&&!fleet35.Run.Ed)consist.WeatherLights(!options.HeadOff,atmosphere.Frame.Wet,fleet35.Run.Return39);
            // Real rain and station lamps still render. The shared windshield overlay is attached to the EP20 only.
            var beam=fleet35.BeamFrame39();
            if(fleet35.Run.Studio79 is StudioRun studioRun){
                int deck=studioRun.NearestDeck(metres);
                weatherFx.PresentOn(atmosphere,metres,position,Ultra,cabVisible,Time.unscaledTime,RenderPressure,
                    PlatformStop.Ozyornaya,beam,studioRun.Path79,deck-Line.Terminus);
            }else weatherFx.Present39(atmosphere,metres,position,Ultra,cabVisible,Time.unscaledTime,RenderPressure,
                PassengerFlow.Nearest39(metres,true,true),beam);
        }
        internal void FleetDisplay35(bool active){
            if(!active||Background64)return;
            double now=Time.realtimeSinceStartupAsDouble;
            CheckCadence59(now);
            double dt=meter.Frame(now);SampleLive34(dt);
            Measure57(dt,fleet35.Run.Position);
        }
        internal void FleetBoundary35(){StopPerformance(fleet35.Page!=FleetPage35.Pause);}
    }

    internal sealed partial class FleetHost35
    {
        internal HeadlightFrame39 BeamFrame39(){
            if(Run.Ed){
                var face=unit301.LitEnd(Run.Reverse);
                return new HeadlightFrame39(face.TransformPoint(new Vector3(0,3.69f,10.36f)),
                    face.TransformDirection(new Vector3(0,-.046f,1).normalized),20.72f);
            }
            if(Run.Twin58){
                var face=ten58.Body(Run.RearDuty38);
                var lens=Run.Chs?new Vector3(0,4.2f,9.1f):Run.Ermak?new Vector3(0,4.24f,7.42f):new Vector3(0,4.295f,7.40f);
                return new HeadlightFrame39(face.TransformPoint(lens),
                    face.TransformDirection(new Vector3(0,-.055f,1).normalized),2*lens.z);
            }
            if(Run.Diesel){
                float sign=Run.Reverse?-1:1;
                return new HeadlightFrame39(tem.Body.TransformPoint(new Vector3(0,3.349f,7.611f*sign)),
                    tem.Body.TransformDirection(new Vector3(0,-.041f,sign).normalized),15.222f);
            }
            bool rear=IsFreight?Run.RearDuty38:Run.Return39;
            Transform body=IsFreight?(rear?head.RearBody:head.Body):old.CoachBody(0);
            return HeadlightFrame39.FromBody(body,rear,IsFreight);
        }
    }
    public sealed partial class PlatformPassengers
    { internal PassengerAssets[] FleetSkins35()=>assets; }
    public sealed partial class DriverCab
    {
        internal void AdvanceFleetWipers35(float dt){
            if(dt<=0||(!wipers&&sweep<=0))return;
            sweep=GlassKinematics.PhaseAfter(sweep,wipers,dt);PoseWipers(GlassKinematics.Degrees(sweep));
        }
    }
    public sealed partial class RollingStock
    {
        internal void FleetCoachBodies35(bool on){
            for(int i=1;i<vehicles.Length;i++)vehicles[i].Root.gameObject.SetActive(on);
        }
    }
    public sealed partial class RailWorld
    {
        string fleetMessage35;
        internal void FleetSigns35(bool freight,float front,float tail,string status,bool back=false,bool transfer=false,string terminal=null){
            string heading=terminal!=null?terminal.ToUpperInvariant():transfer?"ПЕРЕГОНКА  /  СЕВЕРНЫЙ МЫС":back?(freight?"ГРУЗОВОЙ / СОСНОВАЯ":"№709 / СОСНОВАЯ"):freight?"ГРУЗОВОЙ  /  БЕЗ ОСТАНОВКИ":"ДВУХЭТАЖНЫЙ  /  СЕВЕРНЫЙ МЫС";
            if(forestHeading&&forestHeading.text!=heading)forestHeading.text=heading;
            if(forestBoard&&(fleetMessage35!=status||forestBoard.text!=status)){fleetMessage35=status;forestBoard.text=status;}
        }
    }
    public sealed partial class RailAudio
    {
        internal void FleetSilence35(){bool taken=false;Reset39(ref taken);if(taken)return;ResetSound();traction.volume=wheels.volume=air.volume=0;horn.mute=joints.mute=true;}
        internal void FleetMix35(float kmh,float metres,float tractive,float brakeCylinder,bool contact,bool active,bool enclosed){
            float speed=Mathf.Clamp01(kmh/125f);float gain=active?(enclosed?.74f:1f):0;
            float diff=Mathf.Abs(brakeCylinder-previousCylinder);previousCylinder=brakeCylinder;
            traction.pitch=.64f+speed*1.78f;traction.volume=contact?gain*(.06f+tractive*.26f):0;
            wheels.pitch=.76f+speed*.67f;wheels.volume=gain*Mathf.Sqrt(speed)*.75f;
            air.volume=Mathf.MoveTowards(air.volume,active&&diff>.001f?.8f:0,Time.deltaTime*3);
            horn.mute=joints.mute=!active;SustainHorn33(active);
            float a=Mathf.Floor(metres/25f);if(active&&a!=previousAxle){joints.volume=gain*Mathf.Sqrt(speed)*.65f;joints.Play();}
            previousAxle=a;
        }
    }
}
