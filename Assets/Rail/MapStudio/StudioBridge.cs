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
            studioWorld.Construct(run,consist);
            mapProbe79=studioWorld.Probe79;
            consist.StudioRoute(path);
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
        internal void ReleaseStudioWorld()
        {
            mapProbe79=null;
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


        FleetHost35 parked79;
        internal void DriveStudio79(StudioRun run,RailRoute path)
        {
            // Do not repoint the ordinary depot, touch its slots or change
            // the alignment cached by the ordinary service.
            parked79=fleet35;
            var node=new GameObject("Рейс на карте редактора");
            node.transform.SetParent(transform,false);
            fleet35=node.AddComponent<FleetHost35>();
            try
            {
                fleet35.Bind(this,path,world,consist,cab,eye,railAudio,true);
                fleet35.OpenMap79(run.Vehicle79);
            }
            catch
            {
                if (fleet35 && fleet35.gameObject==node)
                {
                    fleet35.AbortMap79();
                    CloseMap79(fleet35);
                }
                throw;
            }
        }
        internal void CloseMap79(FleetHost35 host)
        {
            if (host!=fleet35) return;
            host.gameObject.SetActive(false);
            Destroy(host.gameObject);
            fleet35=parked79;
            parked79=null;
        }
        internal void ReturnMap79(FleetHost35 host,string message)
        {
            CloseMap79(host);
            studio.EndRide(message);
        }
        internal void RewindMap79()=>studioWorld.Rewind();
        internal void PresentMap79(StudioRun run,float s,Vector3 position,bool high,float t)
            =>studioWorld.Present(run,s,position,high,t,RenderPressure);
    }

    internal sealed partial class FleetHost35
    {
        bool map79;
        internal void OpenMap79(FleetDrive35 fresh)
        {
            active=true;
            Begin(fresh);
        }
        void RestartMap79()
        {
            var route=(StudioRun)Run.Studio79;
            var fresh=route.Start79(Run.Formation,rail,Run.Observer39,Run.Return39);
            Owner.RewindMap79();
            Begin(fresh);
        }
        internal void AbortMap79()
        {
            active=false;
            ClearVisuals();
            Run=null;
            if(old)old.FleetCoachBodies35(true);
        }
        void ReturnMap79(string message)
        {
            AbortMap79();
            Owner.ReturnMap79(this,message);
        }
    }
}
