"""Cross-build isolated old and new NMAP readers/writers against the same fixtures.
Usage: python3 Tools/Validation/MapStudio/formats.py /path/to/dotnet /path/to/old-checkout
No app data is read or written. #78 is the reference (bbe68eed).
"""
from pathlib import Path
import tempfile,subprocess,sys
candidate=Path(__file__).resolve().parents[3]
baseline=Path(sys.argv[2]).resolve()
dll=Path(sys.argv[1]).resolve()
sdk=dll.parent
csc=next(sdk.glob("sdk/8.*/Roslyn/bincore/csc.dll"))
refs=["-r:"+str(p) for p in sdk.glob("packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll")]
source="""
using System;
using System.IO;
using System.Linq;
namespace RailSim {
 public class Format79 {
  public static void Main(string[] args){
   var maps=new StudioStore(Environment.CurrentDirectory);
   var rng=new Random(672);
   bool write=args[0]=="write";
   for(int i=0;i<200;i++){
    var line=i==0?StudioLine.New():StudioLine.Demo();
    line.Title="Линия "+i;
    if(i>1)foreach(var p in line.Sections){
     p.Object=StudioObject.None;
     p.Metres=500+50*rng.Next(11);
     p.Turn=0;p.Rise=(rng.Next(9)-4)*2;
     p.Signal=(StudioSignal)rng.Next(4);p.Post=100;p.Site=100;
    }
    var data=StudioStore.Encode(line,i+1);
    var file="map-fixture-"+i;
    if(write){File.WriteAllBytes(file,data);if(i<=6){if(maps.Save(i,line)!=null)throw new Exception("fixture save");}}
    else{
     var original=File.ReadAllBytes(file);var entry=StudioStore.Decode(original);
     if(data[4]!=1||!original.SequenceEqual(data)||entry.Generation!=i+1||entry.Line.Title!=line.Title)throw new Exception("compatibility "+i);
     if(i<=6&&maps.Load(i).Line.Title!=line.Title)throw new Exception("old slot "+i);
    }
   }
   Console.WriteLine("PASS "+args[0]+": 200 original maps, 6 named slots + draft");
  }
 }
}
"""
with tempfile.TemporaryDirectory() as t:
 work=Path(t);src=work/'Program.cs';src.write_text(source)
 for tree,action in [(baseline,'write'),(candidate,'verify')]:
  out=work/(action+'.dll');path=tree/'Assets/Rail/MapStudio'
  subprocess.run([dll,csc,"-nologo","-optimize+","-target:exe","-nostdlib+","-langversion:9","-out:"+str(out),*refs,path/'StudioLine.cs',path/'StudioStore.cs',src],cwd=t,check=True)
  out.with_suffix('.runtimeconfig.json').write_text('{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}')
  subprocess.run([dll,out,action],cwd=t,check=True)
