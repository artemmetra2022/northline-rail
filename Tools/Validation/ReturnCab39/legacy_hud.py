"""Runs actual DriverUI from its menu through a physical round trip for all original services."""
from pathlib import Path
import tempfile,subprocess as sp,sys
D=Path(__file__).resolve().parent
r=D.parents[2];sdk=Path(sys.argv[1]).resolve();host=r/'Tools/Validation/HostChecks'
out=Path(sys.argv[2]).resolve();out.mkdir(parents=True,exist_ok=True)
with tempfile.TemporaryDirectory() as td:
 d=Path(td);csproj=(host/'HostChecks.csproj').read_text().replace('../../../Assets',str(r/'Assets')).replace('<Compile Include="*.cs" />','<Compile Include="'+str(host/'*.cs')+'" Exclude="'+str(host/'UnityDoubles.cs')+'" /><Compile Include="*.cs"/><Compile Include="'+str(D/'LegacyHudProof39.cs')+'"/>')
 (d/'run.csproj').write_text(csproj);u=(host/'UnityDoubles.cs').read_text().replace('public static void Main()','public static void Main(){RunCabDisplayProof39();} public static void OldMain()')
 (d/'UnityDoubles.cs').write_text(u)
 sp.run([sdk/'dotnet','run','--project',d/'run.csproj','--configuration','Release','--',str(out)],check=True)
