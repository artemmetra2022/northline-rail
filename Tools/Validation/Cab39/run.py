"""Actual FleetPanel35 -> button touch -> persisted cab -> projected desk input and simulated train.
Uses historic C# renderer/input doubles; does not launch Unity or emulate the Android GPU."""
from pathlib import Path
import tempfile,sys
D=Path(__file__).resolve().parent;r=D.parent/'Passenger709R4/run.py'
text=r.read_text()
a="src.append(write(d/n,t.replace("
text=text.replace(a,"""t=t.replace('public static Vector2 one=>','public static Vector2 zero=>new Vector2(0,0);public static Vector2 right=>new Vector2(1,0);public static Vector2 one=>').replace('public Vector3 forward=>rotation','public string name=>gameObject.name;public Vector3 right=>rotation*Vector3.right;public Vector3 up=>rotation*Vector3.up;public int childCount=>children.Count;public Transform GetChild(int n)=>children[n];public Vector3 forward=>rotation').replace('public bool Equals(Vector2','public bool Equals(Vector2').replace('public float xMin=>x;','public bool Contains(Vector2 p)=>p.x>=xMin&&p.x<xMax&&p.y>=yMin&&p.y<yMax; public float xMin=>x;')
  """+a)
key=" dot=sdk/'dotnet';"
text=text.replace(key,""" # Exercise the new design through the actual depot UI without replacing game logic.
 src.remove(tool/'Boundary.cs');src.remove(tool/'Proof.cs');src.remove(tool/'FreightProof38.cs');src.append(write(d/'FreightProof38.cs',(tool/'FreightProof38.cs').read_text().replace('    Tick(h,12);h.PresentProof();','    CabCapture39(h,owner);Tick(h,12);h.PresentProof();')))
 bd=(tool/'Boundary.cs').read_text().replace('public static void SetInt(string key,int value)=>','public static int GetInt(string key,int def=0)=>data.TryGetValue(key,out var v)?v:def;public static void SetInt(string key,int value)=>').replace('internal bool FleetDarkR4','internal bool CabSnow39=>Conditions.Sky==WeatherKind.Snow;internal float CabPrecip39=>Conditions.Sky==WeatherKind.Snow||Conditions.Sky==WeatherKind.Rain?1:0;internal bool FleetDarkR4')
 src.append(write(d/'Boundary.cs',bd));src.extend([s/'Stock/Ep20Catalog39.cs',D/'Cab39Proof.cs'])
 zz=(tool/'Proof.cs').read_text().replace('TouchProof33.Main();','Trace39();').replace('Tap(ui,"Новый рейс",1);','ScreenProof(h,"Depot39");bool oldDesign=cab.NewCab39;Tap(ui,"Кабина:");Q(oldDesign!=cab.NewCab39,"cab button flips visible model");Q(PlayerPrefs.GetInt(DriverCab.Cab39ChoiceKey)==(cab.NewCab39?1:0),"stored new preference");if(idx39%2==1){Tap(ui,"Кабина:");}var reboot=new GameObject("restart cab").AddComponent<DriverCab>();reboot.Initialize();Q(reboot.NewCab39==cab.NewCab39,"app restart keeps cab choice");Tap(ui,"Новый рейс",1);').replace('Case(Path.Combine(args[1],"case"+idx),idx++==0);','for(int v39=0;v39<2;v39++){PlayerPrefs.SetInt(DriverCab.Cab39ChoiceKey,0);idx39=v39;Case(Path.Combine(args[1],"case"+idx+"-"+v39),idx==0);}idx++;').replace('bool before=owner.Conditions.HeadOff;', 'if(cab.NewCab39){var count=h.whistles39;Press(h,CabControl.Whistle);Q(h.whistles39==count+1&&sound.horn==0,"separate air whistle without typhon");}bool before=owner.Conditions.HeadOff;').replace('bool capture=layout==','bool capture=cab.NewCab39 && layout==')
 src.append(write(d/'Proof.cs',zz))
"""+key)
exec(compile(text,str(r),'exec'),{'__file__':str(r),'D':D})
