using System;using System.Reflection;
namespace UnityEngine{
 public class Object { public static void Destroy(object o){} }
 public class MonoBehaviour:Object { public GameObject gameObject=new GameObject();public T[] GetComponents<T>()=>Array.Empty<T>(); }
 public class GameObject{public T AddComponent<T>() where T:new()=>new T();}
 public class AudioClip{public static AudioClip Create(string s,int n,int c,int sr,bool stream)=>throw new Exception("this fixture never synthesizes or reads new audio");public void SetData(float[] v,int i)=>throw new Exception("unexpected sample write");}
 public class AudioSource { public AudioClip clip;public bool isPlaying,playOnAwake,loop,mute;public int timeSamples,starts,stops;public float volume,pitch;public void Play(){starts++;timeSamples=0;isPlaying=true;}public void Stop(){stops++;timeSamples=0;isPlaying=false;} }
 public static class Time {public static float deltaTime,unscaledDeltaTime;}
 public static class Mathf {public const float PI=(float)Math.PI;public static float Sin(float x)=>(float)Math.Sin(x); public static float Exp(float x)=>(float)Math.Exp(x);public static float Floor(float x)=>(float)Math.Floor(x);public static float Abs(float x)=>Math.Abs(x);public static float Sqrt(float x)=>(float)Math.Sqrt(x);public static float Clamp01(float x)=>Math.Clamp(x,0,1);public static float MoveTowards(float x,float y,float d)=>x>y?Math.Max(x-d,y):Math.Min(x+d,y);public static float SmoothStep(float a,float b,float t)=>throw new Exception("no wave in this test"); }
}
namespace RailSim {
 public sealed class Trip{public float Kmh,Power,Cylinder,Position;public bool PantographInContact=>true;public float TractionPower=>Power;}
 public static class Proof {
  static int checks;
  static void C(bool v,string w){checks++;if(!v)throw new Exception(w);}
  public static void Main(){
   foreach(int hz in new[]{30,60,120}){
    var audio=new RailAudio();UnityEngine.AudioSource horn=null;var trip=new Trip();
    foreach(string n in new[]{"horn","traction","wheels","air","joints"}){var v=new UnityEngine.AudioSource{volume=.54f};typeof(RailAudio).GetField(n,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(audio,v);if(n=="horn")horn=v;}
    UnityEngine.Time.unscaledDeltaTime=UnityEngine.Time.deltaTime=1f/hz;
    audio.Horn();C(horn.starts==1&&horn.isPlaying,"HUD/keyboard tap");
    audio.DeskHornBegin33();audio.DeskHornBegin33();audio.Horn();C(horn.starts==2,"one held attack");
    int wraps=0;for(int i=0;i<hz*8;i++){
     horn.timeSamples+=24000/hz;int prev=horn.timeSamples;audio.Mix(trip,true,true);
     if(horn.timeSamples<prev){wraps++;C((prev-horn.timeSamples)%12000==0,"sustained original partials lost phase");}
     C(horn.isPlaying&&horn.timeSamples<18000,"silent gap in held source");
    }
    C(wraps>=14&&horn.starts==2,"new attack while held");audio.DeskHornEnd33(false);
    int ticks=0;while(horn.isPlaying&&ticks<hz){ticks++;audio.Mix(trip,true,true);}
    C(!horn.isPlaying&&ticks/(double)hz<=.08+1.0/hz,"release did not fade promptly");
    audio.DeskHornBegin33();audio.DeskHornEnd33(true);C(!horn.isPlaying,"cancel left horn playing");
    audio.DeskHornBegin33();audio.Mix(trip,false,true);C(!horn.isPlaying&&horn.mute,"muted horn retained owner");
    audio.Horn();audio.ResetSound();C(!horn.isPlaying,"scene reset retained horn");
   }
   Console.WriteLine("PASS "+checks+" actual RailAudio playback control checks at 30/60/120. One attack for an 8 s hold, phase-aligned seek, <=80 ms + one frame release, mute/reset/cancel; AudioSource timing double, no waveform synthesized and no native audio output.");
  }
 }
}
