using UnityEngine;

namespace RailSim
{
    public sealed partial class DriverUI
    {
        partial void StudioMenuEntry(RectTransform root)
        {
            Key(root,"Редактор карт",405,4,195,55,game.OpenStudio,Slate,Sea,20);
        }
    }

    public sealed partial class RollingStock
    {
        internal void StudioRoute(RailRoute alignment)
        {
            route=alignment;
            // A new route can begin at the same chainage as the previous one.
            lastMetres=float.NaN; detailReady=false;
            SetDoors(0); SetDoorLights(DoorPhase.Locked); ShowLoco(true);
        }
    }

    public sealed partial class NorthLine
    {
        MapStudio studio;
        StudioWorld studioWorld;
        int studioMask;
        internal void OpenStudio()
        {
            if (Page!=ScreenMode.Menu || !enabled || studio) return;
            var node=new GameObject("Редактор карт");
            node.transform.SetParent(transform,false);
            studio=node.AddComponent<MapStudio>();
            studioMask=eye.cullingMask;
            FleetLegacyMenuVisible35(false); StopArcs40(); StopPerformance();
            enabled=false;
            world.gameObject.SetActive(false);
            HideStudioTrain();
            studio.Enter(this);
        }
        void HideStudioTrain()
        {
            eye.cullingMask=0;
            cab.gameObject.SetActive(false);
            crowd.gameObject.SetActive(false);
            consist.gameObject.SetActive(false);
            railAudio.FleetSilence35();
        }
        internal void LeaveStudio(MapStudio owner)
        {
            if (owner!=studio) return;
            studio.gameObject.SetActive(false);
            Destroy(studio.gameObject);
            studio=null;
            world.gameObject.SetActive(true);
            consist.gameObject.SetActive(true);
            crowd.gameObject.SetActive(true);
            eye.cullingMask=studioMask;
            // Return to the *same* menu; never invoke Menu/BeforeMenu,
            // install a Trip or touch a checkpoint belonging to another mode.
            enabled=true;
            FleetLegacyMenuVisible35(true);
            SetView(View.Front); PositionCamera(0);
            consist.Place(0,Run.PantographTravel,Run.Journey);
            StopPerformance(true); ui.Rebuild();
        }
        internal void PrepareStudio(StudioRun run,RailRoute path)
        {
            studioWorld=new StudioWorld(world,run.Map,path);
            studioWorld.Construct();
            consist.StudioRoute(path);
            consist.gameObject.SetActive(true);
            crowd.gameObject.SetActive(true);
            consist.Place(0,1,JourneyId.Coast705);
            cab.ResetControlPanel();
            railAudio.Select60(false);
            StopPerformance(true);
        }
        internal float PrepareStudioFrame()
        {
            float ready=studioWorld.Prepare(Ultra && RenderPressure<2);
            if (ready>=1)
            {
                eye.cullingMask=studioMask;
                StopPerformance(true);
            }
            return ready;
        }
        internal void PauseStudio()
        {
            railAudio.FleetSilence35();
            StopPerformance();
        }
        internal void RewindStudio()
        {
            PauseStudio();
            eye.cullingMask=0;
            studioWorld.Rewind();
        }
        internal void StudioWipers()=>cab.ToggleWipers();
        internal void ReleaseStudioWorld()
        {
            studioWorld?.Dispose(); studioWorld=null;
        }
        internal void StopStudio()
        {
            HideStudioTrain();
            ReleaseStudioWorld();
            cab.ResetControlPanel();
            consist.StudioRoute(route);
            // Retract any footbridges left extended when leaving mid-dwell.
            crowd.Present(Run,0,0,0,eye.transform.position,Ultra);
            StopPerformance(true);
        }

        internal void DrawStudio(StudioRun run,RailRoute path,float s,float door,float substep,
            bool live,int lens,float horizontal,float vertical)
        {
            bool interior=lens==0;
            var t=run.Engine;
            float seconds=live?Mathf.Min(.25f,Time.unscaledDeltaTime):0;
            if (live)
            {
                double now=Time.realtimeSinceStartupAsDouble;
                CheckCadence59(now);
                double dt=meter.Frame(now); SampleLive34(dt);
                // The native stall logger assumes that a disabled NorthLine
                // is a fleet service. Do not mix map samples into that log.
                if (governor.Frame(dt)) sky.Apply(Ultra,RenderPressure);
            }
            if (cab.gameObject.activeSelf!=interior) cab.gameObject.SetActive(interior);
            consist.ShowLoco(!interior);
            consist.Place(s,1,JourneyId.Coast705);
            consist.SetDoors(door); consist.SetDoorLights(t.Doors);
            consist.GrassWind.Present(live?t.Kmh:0);
            var pose=path.At(s);
            float sweep=cab.WiperSweep;
            cab.AdvanceFleetWipers35(seconds);
            atmosphere.Step(seconds,seconds,sweep,cab.WipersEnabled);
            sky.SeasonLight(ActiveSeason,CurrentClimate,seconds);
            sky.Weather(atmosphere.Frame,Conditions,s);
            cab.SetLighting(Conditions.CabOn,!Conditions.HeadOff);
            consist.WeatherLights(!Conditions.HeadOff,atmosphere.Frame.Wet);
            eye.nearClipPlane=interior?.052f:.2f;
            eye.fieldOfView=interior?60:52;
            if (interior)
            {
                Vector3 seat=pose.Position+pose.Rotation*new Vector3(.75f,3.59f,9.35f);
                cab.transform.SetPositionAndRotation(seat,pose.Rotation);
                eye.transform.SetPositionAndRotation(seat,pose.Rotation*Quaternion.Euler(8+vertical,horizontal,0));
                run.Envelope(out float range,out int limit);
                cab.SetInstruments(t.Kmh,t.Power,t.Brake,t.Direction,run.Limit,t.Emergency,run.Distance,
                    run.AspectAhead,t.Cylinder,t.Doors,atmosphere.Frame.Darkness>.48f,range,limit);
                cab.DrawPanelR4(t.DoorsLocked,t.Stopped && t.Power==0 && !t.Emergency && t.DoorsLocked,
                    t.Direction,t.Emergency,t.Stopped,PantographPhase.RaisedContact,run.Ready && t.DoorsLocked,t.CanCloseDoors);
                motion48.Apply(eye,path,s,t.Speed,false,false,live,false,false,false);
            }
            else
            {
                bool near=lens==3, far=lens==2;
                var target=path.At(s-(near?PassengerFlow.DoorBehind(1,true):far?52:4));
                var point=target.Position+target.Rotation*new Vector3(near?1.4f:0,2.1f,0);
                var rotation=target.Rotation*Quaternion.Euler((far?31:near?9:14)+vertical,
                    (near?-81:far?30:148)+horizontal,0);
                eye.transform.SetPositionAndRotation(point-rotation*Vector3.forward*(far?91:near?3.5f:24),rotation);
            }
            var camera=eye.transform.position;
            studioWorld.Present(run,s,camera,Ultra && RenderPressure<2);
            consist.UpdateDetail(camera,Ultra,RenderPressure);
            int mark=run.NearestDeck(s);
            crowd.PresentAt(run.Actors,s,door,substep,camera,Ultra,seconds,RenderPressure,path,
                PlatformStop.Ozyornaya,mark-Line.Terminus);
            weatherFx.PresentOn(atmosphere,s,camera,Ultra,interior,Time.unscaledTime,RenderPressure,
                PlatformStop.Ozyornaya,HeadlightFrame39.FromBody(consist.CoachBody(0),false,false),path,mark-Line.Terminus);
            bool playing=Sound && live;
            var listener=playing?RailAudio.Listener39(path,s,RollingStock.TrainLength,eye.transform,interior,false,Conditions):default;
            var sound=TrainSound39.From(t);
            sound.LiveA=true; sound.Power=t.Power;
            if (!railAudio.Play39(sound,listener,playing))
                railAudio.FleetMix35(t.Kmh,s,t.Power,t.Cylinder,true,playing,interior);
        }
    }
}
