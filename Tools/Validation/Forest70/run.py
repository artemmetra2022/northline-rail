#!/usr/bin/env python3
"""Run depot callbacks, physics and package checks on .NET 8. No APK is created."""
from pathlib import Path
import subprocess,sys,tempfile,shutil,warnings,zipfile
here=Path(__file__).resolve().parent
rail=here.parents[2]/"Assets/Rail"
host=rail/"Fleet35/Host"
exe=Path(sys.argv[1] if len(sys.argv)>1 else shutil.which("dotnet")).resolve()
sdk=exe.parent
compiler=next(sdk.glob("sdk/8.*/Roslyn/bincore/csc.dll"))
refs=["-r:"+str(path) for path in sdk.glob("packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll")]
sources=[f for folder in [rail/"Drive",rail/"Fleet35/Drive"] for f in folder.glob("*.cs") if f.name!="RailRoute.cs"]
sources += [host/"NetworkMenu45.cs",rail/"World/ForestData70.cs",*here.glob("*.cs")]
with tempfile.TemporaryDirectory() as tmp:
    gallery=Path(tmp)/"Depot.cs"
    ui=(host/"DepotGallery.cs").read_text()
    gallery.write_text(ui[:ui.index("namespace RailSim",ui.index("namespace RailSim")+1)])
    build=Path(tmp)/"Build.cs"
    code=(rail.parent/"Editor/AndroidBuild.cs").read_text()
    fragment=code[code.index("static bool ForestPreview70()"):code.index("    // Cover direct Android")]
    build.write_text("using System.IO; namespace RailSim.Editor {internal static partial class AndroidBuild {"+fragment+"}")
    subprocess.run([exe,compiler,"-nologo","-nostdlib+","-warnaserror+","-nowarn:0414,0649","-target:exe","-out:Proof.dll","-langversion:9","-define:UNITY_ANDROID","-optimize+",*refs,*sources,gallery,build],check=True,cwd=tmp)
    (Path(tmp)/"Proof.runtimeconfig.json").write_text('{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}')
    fixture=Path(tmp)/"test.zip"
    def run(mode,full=False):
        subprocess.run([exe,"Proof.dll",mode,fixture,*([] if full else ["probe"])],check=True,cwd=tmp)
    def write(*blocks):
        with warnings.catch_warnings(), zipfile.ZipFile(fixture,"w") as z:
            warnings.simplefilter("ignore",UserWarning)
            z.writestr("assets/other.bin",b"unrelated",zipfile.ZIP_DEFLATED)
            for block in blocks:z.writestr("assets/forest70.pak",block,zipfile.ZIP_STORED)
    run("identity")
    run("missing")
    write()
    run("public",True)
    write(b"truncated")
    run("partial")
    write(bytes(5948545))
    run("wrong-hash")
    if len(sys.argv)>2:
        pack=Path(sys.argv[2]).read_bytes()
        write(pack,pack)
        run("duplicate")
        write(pack)
        run("noShader")
        run("resources")
        run("pack",True)
    else:
        run("resources",True)
