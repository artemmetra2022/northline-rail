"""Execute production cold/warm streaming, lenses, points and mesh writes, not Unity."""
from pathlib import Path
import subprocess,tempfile,sys
here=Path(__file__).resolve().parent
base=here.parents[3]/"Assets/Rail"
sdk=Path(sys.argv[1]).resolve().parent
with tempfile.TemporaryDirectory() as temp:
 d=Path(temp); world=base/'World'
 # Re-use only CPU coordinate types. Game types below are unmodified.
 math=(here.parent/'Geometry78/Probe.cs').read_text().split('namespace RailSim {')[0]
 math=math.replace('sealed class Mesh {}','').replace('x=>v.X;', 'x{get=>v.X;set=>v.X=value;}')
 math=math.replace('internal static Vector3 zero','internal static Vector3 left=>new Vector3(-1,0,0);internal static Vector3 zero')
 math=math.replace('internal const float PI=', 'internal static float Sign(float x)=>x<0?-1:1;internal const float PI=')
 (d/'Math.cs').write_text(math)
 frames=(base/'Fleet35/Host/SortView78.cs').read_text()
 (d/'Frames.cs').write_text(frames.split('    internal sealed partial class FleetHost35')[0]+'}')
 src=(world/'RailWorld.cs').read_text()
 labels=src[src.index('        TextMesh Label('):src.index('        string boardHeading39')]
 focus=src[src.index('        float Focus39('):src.index('        bool lastUltra, lastRed;')]
 (d/'View.cs').write_text('using UnityEngine;using UnityEngine.Rendering;namespace RailSim{public sealed partial class RailWorld{'+labels+focus+'}}')
 files=[*here.glob("*.cs"),*d.glob("*.cs"),*(base/"Drive").glob("*.cs"),*(base/"Fleet35/Drive").glob("*.cs")]
 files+=[world/(name+'.cs') for name in ('SortFabric78','SceneryMesh','TrackFinish71','SignalOptics34','SortStream78')]
 refs=['-r:'+str(p) for p in sdk.glob('packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll')]
 exe=Path(sys.argv[1]).resolve()
 subprocess.run([exe,next(sdk.glob("sdk/8.*/Roslyn/bincore/csc.dll")),"-nologo","-nostdlib+","-target:exe","-out:Check.dll","-langversion:9","-define:UNITY_ANDROID","-optimize+","-nowarn:0649,0414",*refs,*files],check=True,cwd=d)
 (d/"Check.runtimeconfig.json").write_text('{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}')
 subprocess.run([exe,"Check.dll"],cwd=d,check=True)
