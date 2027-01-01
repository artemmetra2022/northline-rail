#!/usr/bin/env python3
"""Exercise current AndroidBuild, Track71 validation + loading, depot and driving.
Use .NET 8. Does not launch Unity or build an APK. All mutations are on disposable copies."""
from pathlib import Path
import argparse, contextlib, gzip, shutil, subprocess, tempfile, warnings, zipfile

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument("dotnet",type=Path,nargs="?",default=shutil.which("dotnet"))
parser.add_argument("obsolete_pack",type=Path,nargs="?",help="optional obsolete NL70 packet: verify rejection")
parser.add_argument("--quick",action="store_true",help="skip only the long route simulations")
args=parser.parse_args()
here=Path(__file__).resolve().parent
rail=here.parents[2]/"Assets/Rail"
host=rail/"Fleet35/Host"
editor=rail.parent/"Editor"
if args.dotnet is None:parser.error("pass the path to .NET 8 dotnet")
exe=args.dotnet.resolve()
sdk=exe.parent
compiler=next(sdk.glob("sdk/8.*/Roslyn/bincore/csc.dll"))
refs=["-r:"+str(path) for path in sdk.glob("packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll")]
sources=[f for folder in [rail/"Drive",rail/"Fleet35/Drive"] for f in folder.glob("*.cs") if f.name!="RailRoute.cs"]
sources+=[host/"NetworkMenu45.cs",rail/"World/ForestData70.cs",*here.glob("*.cs")]

def between(s,left,right):
    a=s.index(left)
    return s[a:s.index(right,a)]

with tempfile.TemporaryDirectory() as work:
    tmp=Path(work)
    ui=(host/"DepotGallery.cs").read_text()
    gallery=ui[:ui.index("namespace RailSim",ui.index("namespace RailSim")+1)]
    # Include the production yard eligibility + start handlers referenced
    # by Routes45. Do not fork the adapter shared with Realism76.
    for file,end in [("YardDesk77.cs","partial void Sync77"),("SortDesk78.cs","partial void SortSync78")]:
        if (host/file).exists():
            gallery+="\n"+between((host/file).read_text(),"namespace RailSim {",end)+"}}"
    (tmp/"Depot.cs").write_text(gallery)

    code=(editor/"AndroidBuild.cs").read_text()
    fleet=(editor/"FleetBuild35.cs").read_text()
    if "ValidateAdditionalFleet35();" not in between(code,"public static void ValidateAssets()","public static void ValidateAndroidPacing34()") or \
       "ValidateTrack71();" not in between(fleet,"static partial void ValidateAdditionalFleet35()","static void ValidateTrack71()"):
        raise RuntimeError("Track71 validation detached from Android build")
    build=("using System.IO; using UnityEngine; namespace RailSim.Editor { internal static partial class AndroidBuild {\n"
           +between(code,"const string World =","static void ValidateWorldAssets()")
           +between(fleet,"const string Way71=","static readonly string[] TankRoles35")
           +between(fleet,"static void Map35(","static void Stock35(")
           +between(fleet,"static void ValidateTrack71()","static void ValidateCab38()")
           +between(code,"public static void ValidateAndroidPacing34()","    // Cover direct Android")+"}")
    (tmp/"Build.cs").write_text(build)
    stations=(rail/"World/ForestStations70.cs").read_text()
    (tmp/"Decode.cs").write_text("using System.IO; using System.IO.Compression; using UnityEngine; namespace RailSim { public sealed partial class RailWorld {"
        +between(stations,"sealed class Batch70","void AddBatch70(")+"}}")
    subprocess.run([exe,compiler,"-nologo","-nostdlib+","-warnaserror+","-nowarn:0414,0649","-target:exe","-out:Proof.dll","-langversion:9","-define:UNITY_ANDROID","-optimize+",*refs,*sources,*tmp.glob("*.cs")],check=True,cwd=tmp)
    (tmp/"Proof.runtimeconfig.json").write_text('{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}')
    assets=tmp/"Assets"
    world=assets/"Rail/World/Resources"
    track=world/"Track71"
    original=rail/"World/Resources"
    shutil.copytree(original/"Track71",track)
    (world/"Forest70").mkdir()
    shader=world/"Forest70/ForestSurface.shader"
    shutil.copyfile(original/"Forest70/ForestSurface.shader",shader)
    def run(mode,long=False):
        subprocess.run([exe,"Proof.dll",mode,assets,*([] if long and not args.quick else ["probe"])],check=True,cwd=tmp)
    @contextlib.contextmanager
    def remove(path):
        parked=tmp/(path.name+".off")
        path.rename(parked)
        try:yield
        finally:parked.rename(path)

    (tmp/".disposable-forest-fixture").touch()
    run("identity")
    # Reject a second copy of the retired railway geometry too.
    (world/"TrackScan35").mkdir()
    run("mixed")
    (world/"TrackScan35").rmdir()
    # Require the mixed-tree guard, not just a failure to load an old file.
    stray=assets/"StreamingAssets/forest70.pak"
    stray.parent.mkdir()
    stray.write_bytes(args.obsolete_pack.read_bytes() if args.obsolete_pack else b"obsolete")
    run("mixed")
    stray.unlink()
    with remove(shader):run("noShader")
    for site in ("Oak","Fir"):
        packet=track/(site+".bytes")
        data=gzip.decompress(packet.read_bytes())
        with remove(packet):
            run("partial")
            for mode,body in [("truncated",b"truncated"),("wrong-version",gzip.compress(b"NL70"+data[4:])),
                              ("wrong-count",gzip.compress(data[:4]+b"\x00"+data[5:]))]:
                packet.write_bytes(body)
                run(mode)
            packet.unlink()
    with remove(track/"Fir1.png"):run("missing-texture")
    with remove(track/"Oak3.jpg"):run("missing-texture")
    with remove(track/"RailBed.png"):
        shutil.copyfile(track/"Fir1.png",track/"RailBed.png")
        run("bad-size")
        (track/"RailBed.png").unlink()
    with remove(track):
        # The retired APK reader must not bypass either gate, even with
        # duplicate entries. The current player uses only built-in resources.
        run("missing",True)
        with warnings.catch_warnings(), zipfile.ZipFile(tmp/"legacy.zip","w") as archive:
            warnings.simplefilter("ignore",UserWarning)
            for _ in range(2):archive.writestr("assets/forest70.pak",b"obsolete")
        run("duplicate")
    run("resources",True)
