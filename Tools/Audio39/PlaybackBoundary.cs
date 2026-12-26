// Host-only engine boundary for validating actual production voice/event code; never imported by Unity.
using System;using System.Linq;using System.IO;using System.Collections.Generic;
namespace UnityEngine {
 public class Object{public static implicit operator bool(Object o)=>o!=null;public static void Destroy(object o){}}
 public class Transform{public void SetParent(Transform t,bool stays){}}
 public class MonoBehaviour:Object{public readonly GameObject gameObject=new GameObject("root");public Transform transform=>gameObject.transform;public T[] GetComponents<T>()=>Array.Empty<T>();}
 public class GameObject {public Transform transform=new Transform();public GameObject(string s){}public T AddComponent<T>() where T:new()=>new T();}
 public class AudioLowPassFilter:Object{public float lowpassResonanceQ,cutoffFrequency;}
 public class AudioClip:Object{public string name;public int samples,rate;public static AudioClip Create(string s,int n,int c,int sr,bool stream)=>throw new Exception("legacy synthesis used");public void SetData(float[]v,int i)=>throw new Exception("legacy synthesis used");}
 public class AudioSource:Object{
   public static List<AudioSource> All=new List<AudioSource>();public static Dictionary<string,int> Starts=new Dictionary<string,int>();
   public AudioSource(){All.Add(this);}public AudioClip clip;public bool isPlaying,playOnAwake,loop,mute;
   public int timeSamples,priority,starts,stops;public float pitch=1,volume,panStereo,spatialBlend,dopplerLevel;
   public void Play(){if(clip==null)throw new Exception("empty clip");isPlaying=true;timeSamples=0;starts++;
    if(!Starts.ContainsKey(clip.name))Starts[clip.name]=0;Starts[clip.name]++;}
   public void Stop(){isPlaying=false;timeSamples=0;stops++;}
   public void Advance(float dt){if(!isPlaying)return;timeSamples+=(int)(dt*pitch*clip.rate);
    if(timeSamples>=clip.samples){if(loop)timeSamples%=clip.samples;else Stop();}}
 }
 public static class Resources{public static string PathRoot;public static int loads;
   public static T Load<T>(string id) where T:Object {loads++;string file=Path.Combine(PathRoot,id+".wav");
    using(var b=new BinaryReader(File.OpenRead(file))){b.BaseStream.Seek(24,SeekOrigin.Begin);var sr=b.ReadInt32();
     b.BaseStream.Seek(40,SeekOrigin.Begin);var n=b.ReadInt32()/2;
     return new AudioClip{name=Path.GetFileNameWithoutExtension(file),samples=n,rate=sr} as T;}}
 }
 public static class Debug{public static void LogWarning(string s)=>Console.WriteLine("WARNING "+s);}
 public static class Time{public static float unscaledDeltaTime,deltaTime;}
 public enum KeyCode{N}public static class Input{public static bool N;public static bool GetKeyDown(KeyCode k)=>N;}
 public static class PlayerPrefs{static Dictionary<string,int> v=new Dictionary<string,int>();public static int GetInt(string k,int d)=>v.TryGetValue(k,out int n)?n:d;public static void SetInt(string k,int n)=>v[k]=n;public static void Save(){}}
 public static class Mathf{public const float PI=(float)Math.PI;public static float Clamp01(float x)=>Clamp(x,0,1);public static int Clamp(int x,int a,int b)=>Math.Min(b,Math.Max(a,x));public static float Clamp(float x,float a,float b)=>Math.Min(b,Math.Max(a,x));public static float Sin(float v)=>(float)Math.Sin(v);public static float Exp(float v)=>(float)Math.Exp(v);public static float Sqrt(float v)=>(float)Math.Sqrt(v);public static float Floor(float v)=>(float)Math.Floor(v);public static float Abs(float x)=>Math.Abs(x);public static float MoveTowards(float x,float y,float max)=>x>y?Math.Max(x-max,y):Math.Min(x+max,y);public static float SmoothStep(float a,float b,float t){t=Clamp01(t);return a+(b-a)*t*t*(3-2*t);}}
}
