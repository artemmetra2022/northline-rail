# Northline 0.3.5: offline importer and complete-fleet build-preflight audit

Run from the Unity project:

```sh
python Tools/Validation/ImportChecks31/run.py --dotnet /absolute/path/to/dotnet
```

The actual production StockImporter.OnImportAsset, AndroidBuild.PrepareRendering,
AndroidBuild.ValidateAssets, FleetBuild35 and Android-only build guard execute
against an independent managed .NET adapter. The runner sets the working directory
to the project. Real PNGs have each chunk CRC verified before the C# adapter reads
their real dimensions; shaders, fonts, mesh streams and marker bytes are read
from the actual candidate, not synthesized. Optional packages may be absent.
The complete private variant must have all 18 stock archives; source-safe absent
packets must leave only the original six.

Every imported role, submesh registration, normal/position/UV channel, index and
material slot is checked against the stream, including the legacy EP20 collector
split and its old strict normal criteria. Explicit signed face-normal alignment
uses the historical clockwise/-RH-cross calculation. Tank, Gondola and DoubleDeck
use positive values, VL85 uses negative; simplified gondola has smooth normals,
so its minimum is .86 (others .97). Independent transverse shell rays check actual
outward normals from the visible surface on each side, not interior floors.
No content is altered based on these tests.

The full candidate exercises all 16 optional-packet subsets using real resource
copies in a temporary project-relative tree; assets not in a subset are removed
from both the filesystem view and adapter database. It tries removing every
required optional asset independently (both partial-packet and complete-private
paths), incorrectly imported/missing legacy and fleet assets, all new LOD
roles/material bindings/empty triangle slots, duplicate LOD budgets, coherent
wrong names/slots across all three tiers, bad atlas dimensions and marker bytes.
The temporary filesystem is destroyed and the working directory restored.
Deliberately corrupted mesh streams are written only under runner temp.

This does **not** run native Unity Editor, Mesh/texture/font import, real shaders
or URP drawing, Unity build pipeline, build stripping, mobile GPU, Android or
iQOO device. The dummy URP package and dynamic font are test fixtures; native
AssetDatabase and native rendering still require a real private build.
