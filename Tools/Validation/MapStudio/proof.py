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
    for marker in ["struct Vector4","struct Quaternion","struct Vector2", "struct Vector3", "struct Color", "class RectTransform",
                   "class Texture2D", "class Material", "class Mathf", "class Application",
                   "class MonoBehaviour", "class Debug"]:
        adapter = adapter.replace(marker+":","partial "+marker+":")
        adapter = adapter.replace(marker+" ", "partial "+marker+" ").replace(marker+"{", "partial "+marker+"{")
        adapter = adapter.replace(marker+"\n", "partial "+marker+"\n")
    (work / "Geometry.cs").write_text(adapter)
    veg = read(GEOM / "VegProofDoubles.cs")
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
        part(base, "        protected NorthLine game;", "        protected void OpenEnvironment") + """
}
public sealed partial class DriverUI : DriveCanvas {
""" + part(driver, "        string AudioText", "        void CabMenu") + part(practice,"        void PracticeMenuEntry31(","        public bool TryClosePractice31()") + """
}
public sealed partial class RailWorld : MonoBehaviour {
""" + part(world, "        TextMesh Label(", "        void OnEnable()") + """
}
internal static class Countryside {
""" + part(land,"        internal static void Portal(","        static void Tree(") + """
}
}
""")
    (work / "Wire.cs").write_text(wire[:wire.index("        internal static Vector3 OakWire76")]+
        "internal static void Main(SceneryMesh m,RailRoute r,int d)=>throw new System.Exception();}}\n")

    wet=read(RAIL / "Cab/WetPane39.cs")
    tunnel=read(RAIL / "World/KamenkaTunnel49.cs")
    (work / "Window.cs").write_text("using System;using UnityEngine;using UnityEngine.Rendering;namespace RailSim{"+
        part(wet," internal sealed class SideSnow39"," internal sealed class WetPane39")+
        part(tunnel,"    internal static class Tunnel49","        internal static bool Clear(")+"}}")
    sources = [GEOM / "StockFixture.cs", *HERE.glob("*.cs"),
               *RAIL.glob("Drive/*.cs"), *RAIL.glob("MapStudio/*.cs"),
               *RAIL.glob("Stock/Editor/Collector*.cs")]
    sources += [RAIL/(path+".cs") for path in [
        "UI/TouchCanvas", "Fleet35/Host/FleetMenuEntry35", "Stock/RollingStock", "Stock/Ep20Collector35", "Stock/StockModel",
        "World/SceneryMesh", "World/TrackWorks", "World/TrackFinish71", "World/SignalOptics34",
        "World/PassengerStation", "World/VegAsset", "World/PassengerAssets", "World/PlatformPassengers",
        "World/PassengerContacts", "World/WeatherEffects", "World/SceneLamps"]]
    (work / "Test.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType><StartupObject>RailSim.StudioProof</StartupObject>
    <ImplicitUsings>disable</ImplicitUsings><LangVersion>9.0</LangVersion><Nullable>disable</Nullable>
    <NoWarn>$(NoWarn);0414;0649;0169</NoWarn><TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <UseSharedCompilation>false</UseSharedCompilation><NuGetAudit>false</NuGetAudit>
  </PropertyGroup><ItemGroup>
""" + "".join('    <Compile Include="'+escape(str(path))+'" />\n' for path in sources) +
        "</ItemGroup></Project>\n")
    (work / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")


if __name__ == "__main__":
    with tempfile.TemporaryDirectory(prefix="studio-test-") as tmp:
        work = pathlib.Path(tmp)
        write_sources(work)
        sdk = sys.argv[1] if len(sys.argv)>1 else "dotnet"
        env = dict(os.environ, DOTNET_NOLOGO="1", DOTNET_CLI_HOME=tmp, DOTNET_CLI_TELEMETRY_OPTOUT="1")
        sys.exit(subprocess.call([sdk,"run","-c","Release","--",str(RAIL / "World/Resources")],cwd=work,env=env))
