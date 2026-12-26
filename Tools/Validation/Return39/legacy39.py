from pathlib import Path
import tempfile,subprocess as sp,sys
tool=Path(__file__).resolve().parent;base=tool.parents[2];sdk=Path(sys.argv[1]).resolve();host=base/'Tools/Validation/HostChecks'
with tempfile.TemporaryDirectory() as td:
 d=Path(td);s=(host/'HostChecks.csproj').read_text().replace('../../../Assets',str(base/'Assets')).replace('<Compile Include="*.cs" />','<Compile Include="'+str(host/'*.cs')+'" Exclude="'+str(host/'UnityDoubles.cs')+'" /><Compile Include="*.cs"/><Compile Include="'+str(tool/'LegacyUI39.cs')+'"/>')
 (d/'run.csproj').write_text(s);t=(host/'UnityDoubles.cs').read_text().replace('public static void Main()','public static void Main(){Legacy39Entry();}public static void OldMain()')
 (d/'UnityDoubles.cs').write_text(t)
 sp.run([sdk/'dotnet','run','--project',d/'run.csproj','-c','Release'],check=True)

