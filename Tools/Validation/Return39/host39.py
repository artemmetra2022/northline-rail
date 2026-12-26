"""Exercise the full merged FleetHost/UI, camera, selected physical cab and sampled audio.
Only native Unity APIs, outside scenery and rolling-stock loading/renderer boundaries are adapted.
The separate GeometryChecks compiles the real scenery and checks its mesh/resource behavior.
"""
from pathlib import Path
import sys
D=Path(__file__).resolve().parent;driver=D.parent/'Passenger709R4/run.py'
def adapt(src,s,d,tool,write):
 extra=[]
 for p in list(src):
  if p==tool/'Boundary.cs':
   b=p.read_text().replace('F,J,L}','F,J,L,N,LeftShift,RightArrow,LeftArrow,PageUp,PageDown,UpArrow,DownArrow}').replace('public static void SetInt(string key,int value)=>','public static int GetInt(string key,int def=0)=>data.TryGetValue(key,out var v)?v:def;public static void SetInt(string key,int value)=>')
   b=b.replace('string path=Path.Combine(Environment.GetEnvironmentVariable("RAIL38_RES"),key+', 'string path=Path.Combine(Environment.GetEnvironmentVariable(key.StartsWith("Environment39/")?"RAIL39_WORLD":"RAIL38_RES"),key+');b=b.replace('public TrackPose(float s)','public TrackPose(Vector3 p,Quaternion q){Position=p;Rotation=q;} public TrackPose(float s)')
   b=b.replace('public sealed partial class RailWorld {','public static class Countryside{public static Vector3 Surface(RailRoute r,float x,float at)=>r.At(at).Position+new Vector3(x,-.3f,0);} public sealed partial class RailWorld {public float CameraFocus39;public void FleetSignals39(FleetDrive35 r,float h,float t){}')
   b=b.replace('public bool Ultra=true','internal void CabWhistle39(){Calls.Add("whistle");} public bool Ultra=true');b=b.replace('float b,string msg)','float b,string msg,bool back=false)').replace('internal bool FleetDarkR4','internal bool CabSnow39=>Conditions.Sky==WeatherKind.Snow;internal float CabPrecip39=>Conditions.Sky==WeatherKind.Snow||Conditions.Sky==WeatherKind.Rain?1:0;internal bool FleetDarkR4').replace('public void FleetDisplay35','public void ChangeRange39(){ViewSettings39.CycleRange();} public void FleetDisplay35')
   i=b.index(' public sealed class RailAudio:');j=b.index(' internal class DoubleDeckRig35',i)
   b=b[:i]+''' public sealed partial class RailAudio {internal void FleetSilence35(){ResetSound();}internal void FleetMix35(float a,float b,float c,float d,bool e,bool f,bool g){throw new Exception("merged Foley bank erroneously falling back");}}
'''+b[j:];src.remove(p);extra.append(write(d/p.name,b))
  elif p==tool/'Proof.cs':
   t=p.read_text().split('        static void Case(string path,bool complete)')[0]+' } }';src.remove(p);extra.append(write(d/p.name,t))
  elif p.name in ['FreightProof38.cs','TouchProof33.cs']:src.remove(p)
  elif p.parent==d:
   t=p.read_text().replace('public struct Vector2 {','public struct Vector2 {public static Vector2 zero=>new Vector2(0,0);public static Vector2 right=>new Vector2(1,0);public static Vector2 operator +(Vector2 a,Vector2 b)=>new Vector2(a.x+b.x,a.y+b.y);')
   t=t.replace('public Vector3 forward=>rotation','public string name=>gameObject.name;public Vector3 right=>rotation*Vector3.right;public Vector3 up=>rotation*Vector3.up;public int childCount=>children.Count;public Transform GetChild(int n)=>children[n];public Vector3 forward=>rotation').replace('public float xMin=>x;','public bool Contains(Vector2 p)=>p.x>=xMin&&p.x<xMax&&p.y>=yMin&&p.y<yMax; public float xMin=>x;')
   t=t.replace('public static Vector2 mousePosition;', 'public static Vector2 mousePosition,mouseScrollDelta;').replace('public const float PI=', 'public static float Exp(float x)=>(float)Math.Exp(x);public const float PI=')
   t=t.replace('if(typeof(T)==typeof(RailSim.StockModel))','if(typeof(T)==typeof(AudioClip)){var file=System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("RAIL39_FOLEY"),key+".wav");using(var rd=new System.IO.BinaryReader(System.IO.File.OpenRead(file))){rd.BaseStream.Position=24;var sr=rd.ReadInt32();rd.BaseStream.Position=40;return new AudioClip{name=System.IO.Path.GetFileNameWithoutExtension(file),samples=rd.ReadInt32()/2,rate=sr} as T;}}if(typeof(T)==typeof(RailSim.StockModel))')
   t=t.replace('public static Vector3 one=>','public static float Distance(Vector3 a,Vector3 b)=>(a-b).magnitude;public static Vector3 one=>').replace('public const float PI=', 'public static float MoveTowards(float x,float y,float max)=>x>y?Math.Max(x-max,y):Math.Min(x+max,y);public const float PI=')
   t=t.replace('public void Clear(){}public void SetColor(string k,Color c){}','public readonly Dictionary<string,Color> cols=new Dictionary<string,Color>();public void Clear(){cols.Clear();values.Clear();}public void SetColor(string k,Color c){cols[k]=c;}public MaterialPropertyBlock Copy39(){var q=new MaterialPropertyBlock();foreach(var v in cols)q.cols[v.Key]=v.Value;foreach(var v in values)q.values[v.Key]=v.Value;return q;}').replace('public void SetPropertyBlock(MaterialPropertyBlock p){block=p;}', 'public void SetPropertyBlock(MaterialPropertyBlock p){block=p?.Copy39();}')
   t=t.replace('public class MeshRenderer:Component{','public class MeshRenderer:Renderer{');p.write_text(t)
 # Compile production FleetHost and RailAudio scene bridge without the unrelated legacy menu host's dependencies.
 a=(s/'Audio39/AudioScene39.cs').read_text();i=a.index('    public sealed partial class RailAudio');j=a.index('    public sealed partial class NorthLine',i);k=a.index('    internal sealed partial class FleetHost35',j);extra.append(write(d/'Scene39.cs','using UnityEngine; namespace RailSim {\n'+a[i:j]+a[k:]))
 playback=(s.parents[1]/'Tools/Audio39/PlaybackBoundary.cs').read_text().split(' public class AudioLowPassFilter')[1].split(' public static class Resources')[0]
 extra.append(write(d/'Voices39.cs','using System;using System.Collections.Generic;namespace UnityEngine{ public class AudioLowPassFilter'+playback.replace(':Object{public float lowpass',':Component{public float lowpass').replace('AudioSource:Object','AudioSource:Component')+'}'))
 equip=(s/'World/EquipmentEnvironment39.cs').read_text().split('    public sealed partial class RailWorld')[0]+'}';extra.append(write(d/'Equipment39.cs',equip));extra.append(write(d/'Lods39.cs','namespace UnityEngine{public struct LOD{public float cut;public Renderer[] renderers;public LOD(float cut,Renderer[] r){this.cut=cut;renderers=r;}} public class Renderer:Component{} public class LODGroup:Component{public LOD[] lods;public void SetLODs(LOD[] v){lods=v;}public void RecalculateBounds(){}}}'));src.extend(extra+[s/'ViewSettings39.cs',s/'RailCamera39.cs',s/'Stock/Ep20Catalog39.cs',s/'RailAudio.cs',s/'Audio39/RailFoley39.cs',s/'Audio39/RailMixCore39.cs',D/'PanelFlow39.cs'])
 import os;os.environ['RAIL39_WORLD']=str(s/'World/Resources');os.environ['RAIL39_FOLEY']=str(s/'Resources')
s=driver.read_text().replace(" dot=sdk/'dotnet';", " adapt(src,s,d,tool,write)\n dot=sdk/'dotnet';")
exec(compile(s,str(driver),'exec'),{'__file__':str(driver),'adapt':adapt})
