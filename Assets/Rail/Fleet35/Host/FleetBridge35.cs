using System;
using UnityEngine;

namespace RailSim
{
    // One opt-in branch of the old menu; current Trip and its saved slots are never replaced by fleet data.
    public sealed partial class NorthLine
    {
        FleetHost35 fleet35;
        void FleetLegacyMenuVisible35(bool on){ui.CancelCaptures();Transform content=ui.transform.Find("Interface");if(content)content.gameObject.SetActive(on);}

        Trip fleetLamps35;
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
            FleetLegacyMenuVisible35(false); StopPerformance();enabled=false;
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
            var options=atmosphere.Choice;sky.Weather(atmosphere.Frame,options,metres);
            cab.SetLighting(options.CabOn,!options.HeadOff);
            consist.WeatherLights(!options.HeadOff,atmosphere.Frame.Wet);
            // Real rain and station lamps still render. The shared windshield overlay is attached to the EP20 only.
            if(fleetLamps35==null)fleetLamps35=new Trip(JourneyId.Meet707);
            weatherFx.Present(atmosphere,fleetLamps35,metres,position,Ultra,cabVisible,Time.unscaledTime,RenderPressure);
        }
        internal void FleetDisplay35(bool active){
            screenRequest34.Poll();if(!active)return;
            double dt=meter.Frame(Time.realtimeSinceStartupAsDouble);SampleLive34(dt);
            if(governor.Frame(dt))sky.Apply(Ultra,governor.Pressure);
        }
        internal void FleetBoundary35(){StopPerformance(true);}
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
        internal void FleetSigns35(bool freight,float front,float tail,string status){
            string heading=freight?"ГРУЗОВОЙ  /  БЕЗ ОСТАНОВКИ":"ДВУХЭТАЖНЫЙ  /  СЕВЕРНЫЙ МЫС";
            if(forestHeading&&forestHeading.text!=heading)forestHeading.text=heading;
            if(forestBoard&&(fleetMessage35!=status||forestBoard.text!=status)){fleetMessage35=status;forestBoard.text=status;}
            // Both main-line switches are straight; the work movement is confined to the parallel part of the siding.
            if(meeting&&loopRoot!=null){
                lowPoints.Set(1);highPoints.Set(1);opposingHead.Set(Aspect.Stop);
                guardHead.Set(FleetProfile36.Occupies(front,tail,MeetPlan.LowClear,MeetPlan.HighClear)?Aspect.Stop:Aspect.Clear);
                foreach(var signal in controlled){
                    signal.head.Set(FleetProfile36.ForwardAspect(signal.at,front,tail));
                }
            }
        }
    }
    public sealed partial class RailAudio
    {
        internal void FleetSilence35(){ResetSound();traction.volume=wheels.volume=air.volume=0;horn.mute=joints.mute=true;}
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
