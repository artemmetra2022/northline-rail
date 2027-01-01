#!/usr/bin/env python3
"""Run the real yard geometry builders with a numerics + CPU mesh sink.
No Editor, Unity engine, graphics backend, network or device is required.
Pass an optional second argument to export the raw near mesh for visual QA."""
import subprocess,tempfile,sys
from pathlib import Path
here=Path(__file__).resolve().parent
base=here.parents[3]/"Assets/Rail"
sdk=Path(sys.argv[1]).resolve().parent
with tempfile.TemporaryDirectory() as temp:
 d=Path(temp)
 world=base/'World'
 src=(world/'SceneryMesh.cs').read_text()
 src=src[:src.index('        internal MeshRenderer Flush')]
 # No model or transform substitutions: only replace writing the result
 # to a Unity Mesh with a CPU readback of vertices and triangle indices.
 src=src[:src.index('        internal void AppendModule')]+src[src.index('        internal void Face('):]
 (d/'Raw.cs').write_text(src+'internal void Capture(int zone){Probe78.Check(zone,vertices,indices,colours); vertices.Clear(); normals.Clear();colours.Clear();indices.Clear();} } }')
 c=(world/'TrackFinish71.cs').read_text()
 (d/'Finish.cs').write_text(c[:c.index('        internal static Color32 Finish')]+'}}')
 c=(base/'Fleet35/Host/SortView78.cs').read_text()
 (d/'Frames.cs').write_text(c[:c.index('    internal sealed partial class FleetHost35')]+'}')
 refs=['-r:'+str(p) for p in sdk.glob('packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll')]
 files=[*here.glob("*.cs"),*d.glob("*.cs"),*sorted((base/"Drive").glob("*.cs")),*sorted((base/"Fleet35/Drive").glob("*.cs")),world/"SortFabric78.cs"]
 exe=Path(sys.argv[1]).resolve()
 subprocess.run([exe,next(sdk.glob("sdk/8.*/Roslyn/bincore/csc.dll")),"-nologo","-nostdlib+","-target:exe","-out:Check.dll","-langversion:9","-define:UNITY_ANDROID","-optimize+","-nowarn:0649,0414",*refs,*files],check=True,cwd=d)
 (d/"Check.runtimeconfig.json").write_text('{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}')
 subprocess.run([exe,"Check.dll",*[Path(p).resolve() for p in sys.argv[2:]]],cwd=d,check=True)
