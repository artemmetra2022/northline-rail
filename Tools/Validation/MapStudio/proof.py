"""Offline production-code test of Map Studio. Builds only in a temporary directory.
Usage: python3 Tools/Validation/MapStudio/proof.py /absolute/path/to/dotnet
No Unity process, GPU, actual touchscreen or APK; not performance evidence.
"""
import os
import pathlib
import subprocess
import sys
import tempfile
from xml.sax.saxutils import escape

HERE = pathlib.Path(__file__).resolve().parent
RAIL = HERE.parents[2] / "Assets/Rail"
GEOM = HERE.parent / "GeometryChecks"


def read(path):
    return path.read_text(encoding="utf-8-sig")


def part(source, begin, end):
    return source[source.index(begin):source.index(end, source.index(begin)+1)]


def write_sources(work):
    # Reuse the repository's headless hierarchy, math and .railmesh decoder.
    # Extend only *test doubles* for UI/instancing APIs missing from that fixture.
    adapter = read(GEOM / "EngineGeometryDoubles.cs")
    adapter = adapter.replace("string key,int fallback)", "string key,int fallback=0)")
    for marker in ["class Object", "class Shader", "class Mesh", "class GameObject", "class Transform", "struct Vector4","struct Quaternion","struct Vector2", "struct Vector3", "struct Color", "class RectTransform",
                   "class Texture2D", "class Material", "class Mathf", "class Application",
                   "class MonoBehaviour", "class Debug"]:
        adapter = adapter.replace(marker+":","partial "+marker+":")
        adapter = adapter.replace(marker+" ", "partial "+marker+" ").replace(marker+"{", "partial "+marker+"{")
        adapter = adapter.replace(marker+"\n", "partial "+marker+"\n")
    adapter=adapter.replace("public string name=>gameObject.name;", "public string name{get=>gameObject.name;set=>gameObject.name=value;}")
    (work / "Geometry.cs").write_text(adapter.replace("public class MeshRenderer:Renderer{","public class MeshRenderer:Renderer{public Rendering.ReflectionProbeUsage reflectionProbeUsage;"))
    veg = read(GEOM / "VegProofDoubles.cs")
    veg=veg.replace('public static bool supportsInstancing=true;', 'public static bool supportsInstancing=true,reject81;')
    veg=veg.replace('SceneryInstances29.Capture(rp,mesh,submesh,matrices);',
        'if(SystemInfo.reject81 && rp.material.name=="Лес • стволы и ветви")throw new UnityException();'
        ' SceneryInstances29.Capture(rp,mesh,submesh,matrices);')
    (work / "Instances.cs").write_text(veg.replace("struct Matrix4x4", "partial struct Matrix4x4"))

    # Exact compilable slices of large host files. The excluded methods
    # depend on unrelated stock services; no editing of the selected bodies.
    driver = read(RAIL / "UI/DriverUI.cs")
    practice = read(RAIL / "UI/PracticeUI31.cs")
    base = read(RAIL / "UI/DriveCanvas.cs")
    world = read(RAIL / "World/RailWorld.cs")
    land = read(RAIL / "World/Countryside.cs")
    wire = read(RAIL / "World/Catenary.cs")
    (work / "Menu.cs").write_text("""
using System; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.UI;
using static RailSim.SceneryMesh;
namespace RailSim {
public abstract partial class DriveCanvas : TouchCanvas {
""" + part(base, "        protected static readonly Color Ink", "        Text flightStatus") +
        part(base, "        protected NorthLine game;", "        protected void OpenEnvironment") +
        part(base,"        protected RectTransform Modal","        protected bool weatherPanel") +
        part(base,"        protected RectTransform PauseFrame","\n    }") + """
}
public sealed partial class DriverUI : DriveCanvas {
""" + part(driver, "        string AudioText", "        void CabMenu") + part(practice,"        void PracticeMenuEntry31(","        public bool TryClosePractice31()") + """
}
public sealed partial class RailWorld : MonoBehaviour {
""" + part(world, "        TextMesh Label(", "        void OnEnable()") + """
}
internal static class Countryside {
internal struct Sampler{
    internal Sampler(RailRoute main)=>throw new Exception("ordinary terrain sampler on editor");
    internal Vector3 Surface(float x,float s)=>throw new Exception("ordinary surface");
}
internal static Vector3 Waterline(RailRoute main,float x,float s)=>throw new Exception("ordinary water");

internal static Vector3 Surface(RailRoute main,float x,float s)=>throw new Exception("ordinary terrain on editor map");
""" + part(land,"        internal static void Portal(","        static void Tree(") + """
}
}
""")
    (work / "Wire.cs").write_text(wire[:wire.index("        internal static Vector3 OakWire76")]+next(line for line in wire.splitlines() if "static bool LoopPost(" in line)+
        "internal static void Main(SceneryMesh m,RailRoute r,int d)=>throw new System.Exception();}}\n")

    wet=read(RAIL / "Cab/WetPane39.cs")
    tunnel=read(RAIL / "World/KamenkaTunnel49.cs")
    (work / "Window.cs").write_text("using System;using UnityEngine;using UnityEngine.Rendering;namespace RailSim{"+
        part(wet," internal sealed class SideSnow39"," internal sealed class WetPane39")+
        part(tunnel,"    internal static class Tunnel49","        internal static bool Clear(")+"}}")
    # Compile the actual passenger/freight driving HUDs, not an imitation
    # of their labels or coordinates. Rendering and unrelated menus stop at
    # a headless boundary. Only exact source ranges are extracted.
    fleet=RAIL / "Fleet35/Host"
    common=read(fleet/"FleetPanel35.cs")
    host=read(fleet/"FleetHost35.cs")
    passenger=read(fleet/"PassengerHudR4.cs")
    labels=read(fleet/"NetworkMenu45.cs")
    freight=read(fleet/"FleetCabInput38.cs")
    signal=read(fleet/"FleetPassengerDeskR4.cs")
    bridge=read(fleet/"FleetBridge35.cs")
    safety=read(RAIL/"KlubPanel53.cs")
    (work/"Panel.cs").write_text("""
using System;using UnityEngine;using UnityEngine.UI;
namespace RailSim {
"""+part(host,"    internal enum FleetPage35","    internal sealed partial class FleetHost35")+
        part(freight,"    internal static class VlDirection38","    internal sealed partial class FleetHost35")+"""
    internal sealed partial class FleetPanel35 : DriveCanvas {
"""+part(common,"        new static readonly Color Ink","        protected override bool PairEnabled39")+
        part(common,"        Text Key35(","        void Confirm(RectTransform p)")+
        part(common,"        bool confirmRestart","        internal bool ClosePausePanel")+
        part(common,"        void ConfirmPauseAction","        void Driving(RectTransform page)")+
        part(common,"        static string Fmt(","        bool confirmRestart")+
        part(common,"        void Driving(RectTransform page)","        internal void Refresh()")+
        part(labels,"        internal static readonly string[] codes45","        internal static readonly string[] names45")+
        next(x for x in labels.splitlines() if 'string[] names45=' in x)+"""
"""+part(passenger,"        Text v709","        int GuideSlots30")+passenger[passenger.index("        void Driving709R4("):]+"""
namespace RailSim {
    public sealed partial class RailWorld {
"""+part(world,"        internal const int ForkApproach69","        SignalOptics34 loopExit")+"""
    }
    internal sealed partial class FleetHost35 {
"""+part(safety,"        internal readonly Klub53 Safety=new Klub53();\n        void CheckKlub(){\n            var r=Run;\n            int sign=r.Speed","    }\n\n    public abstract partial class DriveCanvas")+
        part(signal,"        internal void NextTargetR4","    }\n    public sealed partial class NorthLine")+
        part(host,"        void OnApplicationPause(bool p)","        void OnApplicationQuit()")+
        part(labels,"        internal void Depart45(","        void Align45()")+
        part(host,"        internal void Pause(){","        void ReturnDepot(")+
        part(host,"        bool Save(bool visible){","        internal readonly Passenger48")+
        part(host,"        internal void Operate()","        internal void Horn()")+
        part(host,"        internal void ObserverToggle39()","        internal void Turn39()")+
        part(host,"        internal void RestartPaused()","            if(Run.Sort78!=null){Begin")+
        'throw new Exception("unexpected regular restart");}'+"""
    }
"""+part(bridge,"    public sealed partial class RollingStock","    public sealed partial class RailWorld")+"}")
    sources = [GEOM / "StockFixture.cs", *HERE.glob("*.cs"),
               *RAIL.glob("Drive/*.cs"), *RAIL.glob("Fleet35/Drive/*.cs"), *RAIL.glob("MapStudio/*.cs"),
               *RAIL.glob("Stock/Editor/Collector*.cs")]
    sources += [RAIL/(path+".cs") for path in [
        "UI/TouchCanvas","UI/GripDesk78","Fleet35/Host/FreightHud38","World/SosnovayaPack37","World/SignalFoundation37","World/PassingWay","World/PassingAlignment","World/OpposingStock", "Fleet35/Host/FleetMenuEntry35", "Stock/RollingStock", "Stock/Ep20Collector35", "Stock/StockModel",
        "World/GrassVerge", "World/SceneryMesh", "World/TrackWorks", "World/TrackFinish71", "World/SignalOptics34",
        "World/PassengerStation", "World/VegAsset", "World/PassengerAssets", "World/PlatformPassengers",
        "World/PassengerContacts", "World/WeatherEffects", "World/SceneLamps"]]
    return sources
if __name__ == "__main__":
    with tempfile.TemporaryDirectory(prefix="studio-test-") as tmp:
        work = pathlib.Path(tmp)
        sources=write_sources(work)
        sdk = sys.argv[1] if len(sys.argv)>1 else "dotnet"
        env = dict(os.environ, DOTNET_NOLOGO="1", DOTNET_CLI_HOME=tmp, DOTNET_CLI_TELEMETRY_OPTOUT="1")
        sdk=pathlib.Path(sdk).resolve()
        exe=work/"MapProof.dll"
        refs=["-r:"+str(r) for r in sdk.parent.glob("packs/Microsoft.NETCore.App.Ref/*/ref/net8.0/*.dll")]
        code=subprocess.call([sdk,next(sdk.parent.glob("sdk/*/Roslyn/bincore/csc.dll")),
            "-nostdlib+","-target:exe","-langversion:9","-nologo","-optimize+","-main:RailSim.StudioProof",
            "-out:"+str(exe),"-nowarn:0414,0649,0169",*refs,*work.glob("*.cs"),*sources],cwd=work,env=env)
        if code:sys.exit(code)
        exe.with_suffix(".runtimeconfig.json").write_text('{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}')
        sys.exit(subprocess.call([sdk,exe,RAIL/"World/Resources"],cwd=work,env=env))
