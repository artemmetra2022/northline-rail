"""Runs actual fleet HUD taps, look/pinch camera and save logic using the established R4 affine/GUI doubles. Not a Player."""
from pathlib import Path
import sys
tool=Path(__file__).resolve().parent
driver=tool.parent/'Passenger709R4'/'run.py'
s=driver.read_text().replace("src += [p for p in (s/'Drive')",'''src+= [s/'ViewSettings39.cs',s/'RailCamera39.cs',tool.parent/'Views39'/'Proof39.cs']
 # Only add methods available on native Unity's APIs, and a fixture terrain height for Fleet host.
 for tmp in src:
  z=tmp.read_text().replace('public struct Vector2 {','public struct Vector2 {public static Vector2 zero=>new Vector2(0,0);public static Vector2 operator +(Vector2 a,Vector2 b)=>new Vector2(a.x+b.x,a.y+b.y);').replace('public const float PI=', 'public static float Exp(float x)=>(float)Math.Exp(x);public const float PI=').replace('public static Vector2 mousePosition;', 'public static Vector2 mousePosition,mouseScrollDelta;')
  if tmp.parent==d:tmp.write_text(z)
 boundary=(tool/'Boundary.cs').read_text().replace('Return,H,P,B,O,V,F,J,L}', 'Return,H,P,B,O,V,F,J,L,LeftShift,RightArrow,LeftArrow,PageUp,PageDown,UpArrow,DownArrow}').replace('public static void Save(){}','public static int GetInt(string k,int def=0)=>data.TryGetValue(k,out int v)?v:def;public static void Save(){}').replace('public sealed partial class RailWorld {','public static class Countryside{public static Vector3 Surface(RailRoute r,float x,float at)=>r.At(at).Position+new Vector3(x,-.3f,0); } public sealed partial class RailWorld {public float CameraFocus39;')
 write(d/'Boundary.cs',boundary.replace('public void FleetDisplay35(bool a){}','public void FleetDisplay35(bool a){} public void ChangeRange39(){ViewSettings39.CycleRange();}'))
 proof=(tool/'Proof.cs').read_text().replace('Q(h.CabR4&&h.CarsProof==6&&Math.Abs(h.ConsistLength-186.95)<.01&&h.CameraProof.fieldOfView==60,','ProbeCameras39(h);Q(h.CabR4&&h.CarsProof==6&&Math.Abs(h.ConsistLength-186.95)<.01&&h.CameraProof.fieldOfView==60,')
 write(d/'Proof.cs',proof)
 src += [p for p in (s/'Drive')''').replace("tool/'Boundary.cs',tool/'Proof.cs',tool/'FreightProof38.cs',","d/'Boundary.cs',d/'Proof.cs',d/'FreightProof38.cs',")
s=s.replace("write(d/'Proof.cs',proof)","write(d/'Proof.cs',proof);write(d/'FreightProof38.cs',(tool/'FreightProof38.cs').read_text().replace('Q(h.IsFreight&&h.CarsProof==12&&h.IsCab38&&h.View==FleetView35.Cab,','ProbeCameras39(h);Q(h.IsFreight&&h.CarsProof==12&&h.IsCab38&&h.View==FleetView35.Cab,'))")
exec(compile(s,str(driver),'exec'),{'__file__':str(driver),'__name__':'__main__'})
