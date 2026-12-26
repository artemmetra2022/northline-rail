// Renderer, sound and external scenery stand-ins ONLY. FleetHost, cab, HUD, save and simulation are production sources.
using System.IO;using System.IO.Compression;using System.Linq;using System;using System.Collections.Generic;using UnityEngine;
namespace UnityEngine {
 public enum KeyCode{Escape,W,A,S,D,C,R,Space,Return,H,P,B,O,V,F,J,L}
 public static class PlayerPrefs{public static Dictionary<string,int> data=new Dictionary<string,int>(); public static void SetInt(string key,int value)=>data[key]=value;public static void Save(){}}
}
namespace RailSim {
 internal static class StockFixture{
 static readonly Dictionary<string,StockModel> cache=new Dictionary<string,StockModel>();
 internal static StockModel Load(string dir,string key){
 if(cache.TryGetValue(key,out var v))return v;
 string path=Path.Combine(Environment.GetEnvironmentVariable("RAIL38_RES"),key+".railmesh");if(!File.Exists(path))return null;
 using(var file=File.OpenRead(path))using(var gz=new GZipStream(file,CompressionMode.Decompress))using(var r=new BinaryReader(gz)){
 var m=new StockModel();m.Parts=new StockModel.Part[r.ReadInt32()];for(int i=0;i<m.Parts.Length;i++){var n=r.ReadString();var count=r.ReadInt32();var mesh=new Mesh{name=n,vertices=new Vector3[count],normals=new Vector3[count],uv=new Vector2[count]};
 for(int k=0;k<count;k++){mesh.vertices[k]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());mesh.normals[k]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());mesh.uv[k]=new Vector2(r.ReadSingle(),r.ReadSingle());}
 int q=r.ReadInt32();mesh.subMeshCount=q;var slots=new string[q];for(int j=0;j<q;j++){slots[j]=r.ReadString();int nf=r.ReadInt32();int[]f=new int[nf];for(int k=0;k<nf;k++)f[k]=r.ReadInt32();mesh.submeshes.Add(f);}
 m.Parts[i]=new StockModel.Part{Mesh=mesh,Materials=slots};}cache[key]=m;return m;}
 }}
 public sealed partial class NorthLine {
    public bool Ultra=true,Sound=true,ShowLiveFPS=true,DeskGuide;public int RenderPressure=0;public const float DeskPitch30=27f,DeskYaw30=-5f,DeskEyeX30=-.02f,DeskEyeY30=.10f,DeskEyeZ30=-.20f;const string GuidePrefKey="Northline.CabTargetGuide.v1";
    public string LiveFpsText34=>"60 FPS";public void ToggleLiveFPS34()=>ShowLiveFPS=!ShowLiveFPS;public WeatherChoice Conditions;public bool WipersActive=>cab.WipersEnabled;internal bool FleetDarkR4=>false;
    public void FleetDisplay35(bool a){} public void FleetBoundary35(){} public void FleetDepotCamera35(){}public void LeaveFleet35(){}
    public object FleetSkins35()=>null;public void FleetWeather35(float s,Vector3 p,bool c,bool r,float t){cab.SetLighting(Conditions.CabOn,!Conditions.HeadOff);}
 }
 public readonly struct TrackPose{public readonly Vector3 Position;public readonly Quaternion Rotation;public TrackPose(float s){Position=new Vector3(0,0,s);Rotation=Quaternion.identity;}}
 public sealed class RailRoute {public TrackPose At(float s)=>new TrackPose(s);}
 public static class PassingWay{public static Vector3 Contact(RailRoute r,int d)=>r.At(d).Position+Vector3.up*6.1f;}
 public static class PassingAlignment{public static TrackPose West(RailRoute r,float s)=>r.At(s);}
 public sealed partial class RailWorld {public void RoadState38(Crossing38 x){}
    internal struct S {public int at;public S(int a){at=a;}}
    readonly S[] controlled={new S(Line.Departure),new S(Line.Distant),new S(Line.Signal),new S(Line.Exit),new S(CapePlan.Distant),new S(CapePlan.Signal),new S(CapePlan.Exit)};
    public bool HasStation37=>true;public TrackPose StationTrack37(float s)=>new TrackPose(s);
    public void StationMessage37(string s,bool w){}public void StationTime37(float t,Vector3 v,bool u){}public void SelectService(JourneyId j){}public void UpdateView(float s,bool u,bool x){}
    public void FleetSigns35(bool f,float a,float b,string msg){}public void UpdateEnvironment(float s,Vector3 p,bool u,int i,float dt){}
 }
 public sealed class RollingStock:MonoBehaviour{public static Quaternion WheelSpin(float d,float r)=>Quaternion.Euler(d/r*Mathf.Rad2Deg,0,0);public const float LocoLength=22;public void FleetCoachBodies35(bool on){}public void ShowLoco(bool on){}public void SetDoors(float t){}public void Place(float p,float a,JourneyId j){}public void UpdateDetail(Vector3 pos,bool u,int i){}}
 public sealed class RailAudio:MonoBehaviour{public int horn,begin,end,cancel;public void Horn(){horn++;}public void DeskHornBegin33(){begin++;}public void DeskHornEnd33(bool c){if(c)cancel++;else end++;}public void ResetSound(){}public void FleetSilence35(){}public void FleetMix35(float a,float b,float c,float d,bool e,bool f,bool g){}}
 internal class DoubleDeckRig35:IDisposable{public static bool Available=>true;public Transform Body=new GameObject("test double coach").transform;public Vector3 ThresholdLocal=>Vector3.zero;public float Length=>27.45f;public DoubleDeckRig35(Transform p){Body.SetParent(p,false);}public void Present(Func<float,TrackPose> f,float a,float b,Vector3 p,bool u,float doors){}public void Dispose(){}}
 internal class FreightRig35:IDisposable{public static bool Available=>true;public Transform Body=new GameObject("test cargo").transform;public float Length;public FreightRig35(Transform p,string name){Length=name=="Tank"?12.5f:13.42f;}public void Present(Func<float,TrackPose> f,float a,float b,Vector3 p,bool u,float q){}public void Dispose(){}}
 internal class FleetBoarding35:IDisposable{public FleetBoarding35(Transform t,RailRoute r,DoubleDeckRig35[] c,object skins,FleetSpacing35 s){}public void Present(FleetDrive35 r,float s,float d,Vector3 p,bool u){}public void Dispose(){}}
 internal class FleetYard35:IDisposable{public FleetYard35(Transform t,RailRoute r,FleetSpacing35 s){}public void Present(FleetDrive35 r,Vector3 p,bool u){}public void Dispose(){}}
 internal sealed partial class FleetHost35 {
    internal FleetPanel35 CanvasProof=>ui;internal DriverCab CabProof=>desk;internal Camera CameraProof=>eye;internal RailAudio SoundProof=>sound;
    internal void PresentProof()=>Present(1);internal void FixedProof()=>FixedUpdate();internal void FrameProof()=>Update();
    internal void ExactLookProof(float y,float p){yaw=y;pitch=p;PositionCam(Run.Position);}
    internal Vl85Rig35 RigProof=>head;internal void RearProof()=>Present(1);
    internal int CarsProof=>coaches?.Length??cargo?.Length??0;
 }
}
