using UnityEngine;
namespace RailSim {
    public abstract partial class DriveCanvas {
        partial void SoundLevelRow39(RectTransform p){
            Label(p,"Громкость звука",26,320,235,58,21,Frost);
            Key(p,RailSoundLevel39.Label,268,320,264,58,()=>{RailSoundLevel39.Next();Rebuild();},Slate,Sea,21);
        }
    }
    public sealed partial class RailAudio {
        internal static Heard39 Listener39(RailRoute rail,float metres,float length,Transform listener,bool cab,bool passenger,WeatherChoice weather){
            // Distances to locomotive, closest rail segment, and coach-door zone rather than a fixed global mixer.
            Vector3 eye=listener.position,right=listener.right;
            Vector3 lead=rail.At(metres).Position+Vector3.up*2.7f, tail=rail.At(metres-length).Position+Vector3.up*2;
            Vector3 v=tail-lead;float u=Mathf.Clamp01(Vector3.Dot(eye-lead,v)/Mathf.Max(1,v.sqrMagnitude));
            var body=rail.At(metres-length*u).Position+Vector3.up*1.6f;
            var door=rail.At(metres-Mathf.Max(22,length*u)).Position+Vector3.up*2;
            float Pan(Vector3 point)=>Vector3.Dot((point-eye).normalized,right);
            return new Heard39{EngineDist=Vector3.Distance(eye,lead),BodyDist=Vector3.Distance(eye,body),DoorDist=Vector3.Distance(eye,door),
                EnginePan=Pan(lead),BodyPan=Pan(body),DoorPan=Pan(door),Room=cab?1:passenger?2:0,
                Rain=weather.Sky==WeatherKind.Rain?1:0,Cloud=weather.Sky==WeatherKind.Clear?0:1};
        }
    }
    public sealed partial class NorthLine {
        internal void CabWhistle39(){if(Sound&&Page==ScreenMode.Running)railAudio.Whistle39();}
        partial void SourceMix39(float metres,ref bool handled){
            bool live=Sound&&Page==ScreenMode.Running;var h=live?RailAudio.Listener39(route,metres,RollingStock.TrainLength,eye.transform,IsCab,PassengerView39,Conditions):default;
            railAudio.Select60(false);
            handled=railAudio.Play39(TrainSound39.From(Run),h,live);
        }
    }
    internal sealed partial class FleetHost35 {
        internal void CabWhistle39(){if(Page==FleetPage35.Driving&&Owner.Sound)sound.Whistle39();}
        partial void SourceMix39(float s,bool cabin,ref bool handled){
            bool live=Page==FleetPage35.Driving&&Owner.Sound;var h=live?RailAudio.Listener39(rail,s,ConsistLength,eye.transform,cabin,PassengerView39,Owner.Conditions):default;
            sound.Select60(Run.VL10,Run.Ermak);
            handled=sound.Play39(TrainSound39.From(Run,s),h,live);
        }
    }
}
