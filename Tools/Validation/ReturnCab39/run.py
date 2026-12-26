"""Cross-component regression: signed route/seat -> actual physical display, UI, and material block.
Run: python3 Tools/Validation/ReturnCab39/run.py /path/to/dotnet-sdk /path/to/output
Native file access, projected input, mesh plus text and material data use the same test seams as cab checks.
No production sources are modified or replaced by this runner."""
from pathlib import Path
import sys
me=Path(__file__).resolve().parent
r=me.parent/'Passenger709R4/run.py'
text=r.read_text()
fix='''
 for p in list(src):
  if p.parent!=d:continue
  t=p.read_text()
  t=t.replace('public struct Vector2 {','public struct Vector2 {public static Vector2 zero=>new Vector2(0,0);public static Vector2 right=>new Vector2(1,0);public static Vector2 operator +(Vector2 a,Vector2 b)=>new Vector2(a.x+b.x,a.y+b.y);').replace('public const float PI=', 'public static float Exp(float x)=>(float)Math.Exp(x);public const float PI=').replace('public static Vector2 mousePosition;', 'public static Vector2 mousePosition,mouseScrollDelta;').replace('public Vector3 forward=>rotation','public string name=>gameObject.name;public Vector3 right=>rotation*Vector3.right;public Vector3 up=>rotation*Vector3.up;public int childCount=>children.Count;public Transform GetChild(int n)=>children[n];public Vector3 forward=>rotation').replace('public float xMin=>x;','public bool Contains(Vector2 q)=>q.x>=xMin&&q.x<xMax&&q.y>=yMin&&q.y<yMax; public float xMin=>x;')
  t=t.replace('public void Clear(){}public void SetColor(string k,Color c){}','public Dictionary<string,Color> colorProps=new Dictionary<string,Color>();public void Clear(){colorProps.Clear();}public void SetColor(string k,Color c){colorProps[k]=c;}public MaterialPropertyBlock Clone(){var b=new MaterialPropertyBlock();foreach(var kv in colorProps)b.colorProps[kv.Key]=kv.Value;return b;}').replace('block=p;','block=p?.Clone();')
  p.write_text(t)
 bd=(tool/'Boundary.cs').read_text().replace('Return,H,P,B,O,V,F,J,L}', 'Return,H,P,B,O,V,F,J,L,LeftShift,RightArrow,LeftArrow,PageUp,PageDown,UpArrow,DownArrow}').replace('public static void Save(){}','public static int GetInt(string k,int def=0)=>data.TryGetValue(k,out int v)?v:def;public static void Save(){}').replace('public sealed partial class RailWorld {','public static class Countryside{public static Vector3 Surface(RailRoute r,float x,float at)=>r.At(at).Position+new Vector3(x,-.3f,0); } public sealed partial class RailWorld {public float CameraFocus39;public void FleetSignals39(FleetDrive35 r,float h,float t){} ').replace('public void FleetDisplay35(bool a){}','public void FleetDisplay35(bool a){} public void ChangeRange39(){ViewSettings39.CycleRange();}').replace('float b,string msg)','float b,string msg,bool back=false)').replace('public TrackPose(float s)', 'public TrackPose(Vector3 p,Quaternion q){Position=p;Rotation=q;} public TrackPose(float s)').replace('internal bool FleetDarkR4','internal bool CabSnow39=>Conditions.Sky==WeatherKind.Snow;internal float CabPrecip39=>Conditions.Sky==WeatherKind.Snow||Conditions.Sky==WeatherKind.Rain?1:0;internal bool FleetDarkR4')
 src.remove(tool/'Boundary.cs');src.append(write(d/'Boundary.cs',bd))
 src.remove(tool/'Proof.cs');src.append(write(d/'Proof.cs',(tool/'Proof.cs').read_text().replace('public static void Main(string[] args)','public static void PriorMain(string[] args)')))
 src.extend([s/'RailCamera39.cs',s/'ViewSettings39.cs',s/'Stock/Ep20Catalog39.cs',me/'ReturnCabProof39.cs'])
'''
text=text.replace(" dot=sdk/'dotnet';",fix+" dot=sdk/'dotnet';")
exec(compile(text,str(r),'exec'),{'__file__':str(r),'me':me})
