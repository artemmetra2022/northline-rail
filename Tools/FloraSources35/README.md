# Flora35 — selected CC0 plant assets, bounded railway scenery
## Provenance
All newly added models are pinned tevy v1 LOD2, CC0 1.0 (https://creativecommons.org/publicdomain/zero/1.0/). The four original GLB files in this folder are the exact publisher bytes; file lengths and SHA-256 were checked against the matching LOD2 entries in downloaded publisher metadata (*.publisher.json) after repeat download.

| Source page | File bytes | SHA-256 | Source triangles |
|--|--:|--|--:|
| https://tevy.dev/models/norway-spruce | 507592 | 2dbb026f880470e94924e9eb99acba144a7486ecc27908487235a1558b91285f | 2520 |
| https://tevy.dev/models/scots-pine | 317720 | 56a64a57948d13d22ed859bcee0ce5e284159a069942d2ea0e3f0d2169a41a8b | 1942 |
| https://tevy.dev/models/meadow-grass-patch | 86080 | d5788fadc048c9f7817f2b087e0ac0067373eef83c1bdad3fe0b7260020a9ae7 | 304 |
| https://tevy.dev/models/bracken-fern | 165088 | 8651e319cf6cb009497d9696ba53b49addf828d998f65a23f5ecc93d6e35eadf | 72 |

Pinned download URLs follow https://tevy.dev/models/{slug}/v1/lod2.glb. Total source bytes 1,076,480. The files are decoded and baked; no HTTP access or GLB importer in game. LOD1 and LOD0 of these models were not included. The publisher's fern LOD2 is a card-based low-detail asset, not a fully modeled frond closeup.

The existing Quaternius source files under Tools/FloraSources remain concrete CC0 assets and are reused:
- Pine_5: https://poly.pizza/m/igSu0cPoBz, pineC.glb, 2147312 bytes, b2cc7f2e672f94a41925ba831af8b3db9cbe6621172fb6f2717881c81c074e18
- BirchTree_4 and BirchTree_1: https://poly.pizza/m/R7qMWzb7nk, birch.glb, 4194972 bytes, f2e47d42052327adb2c232087fdfad06acf091acabad01abf180d342a5de03a8; selected two of five nodes only.
- Bush_Large: https://poly.pizza/m/ooG6CkLyE8, bush.glb, 131172 bytes, 917de9eee116cd439637abeca201ac0a823cb534c4618e15dcbca34d3a916782.
Existing exact direct file URLs and authorship are in Tools/FloraSources/sources.json.

The requested https://quaternius.itch.io/textured-lowpoly-trees page confirms CC0, pack of 45 models. Its no-payment link produced a temporary download URL, but following it returned the listing without the archive-download button. No account, payment, personal data or access bypass was used. The existing independently licensed Poly Pizza birches are therefore the explicit fallback; we do **not** assert equivalence to the itch archive, whose individual files were not acquired. No 45-model pack was bundled.

## Reproduce
From this directory after integrating the files into the project:
1. Python 3 + NumPy + Pillow; Node.js; KTX-Software 4.4.2 (Khronos, https://github.com/KhronosGroup/KTX-Software/releases/tag/v4.4.2, official Linux x86_64 tarball sha256 a8781bad05f9624edbf910b7f258cd0a4ba7d3e63b49ecc0a0ab440bf6a0a245).
2. Download https://cdn.jsdelivr.net/npm/three@0.186.1/examples/jsm/libs/meshopt_decoder.module.js into a private work directory (sha256 d428e73a000057c6c94bfcedc3412d0c2dc14ca8800e88553aab05113ad2bf19). Tools are build dependencies only, not runtime dependencies and not included in the game bundle.
3. Set KTX to the executable, MESHOPT_DECODER to that file, and optionally QUATERNIUS_SOURCE_ROOT (default sibling FloraSources); run python convert35.py. Meshopt is decoded using the official decoder; normalized quantized attributes are decoded; KTX2 base-color textures are extracted as RGBA; source author meshes/texture/color are transformed to ground-root normalized Y-up with Unity handedness. Meadow horizontal aspect tightened .8x for the verge. Normal maps and per-vertex _WIND are intentionally not imported; existing shared height-weighted wind shader is retained. Mid and far textures are orthographic rasterizations of real meshes, not AI-generated approximations.
4. The runtime still uses one 4096x2048 alpha atlas, same ASTC6x6 mip memory (~4.76 MiB, platform fallback unspecified), now 8x8 cells of 512x256. Existing alpha coverage import, fog, wet response, shadow coherence and stationary root are preserved. No additional texture or GameObject per plant. Mesh binary format revision 2 rejects old mismatches; all three LODs are bounded. For exact reproducibility original source hashes should match.
5. Meshset.bytes sha256 1219ccfce5787c18266b3ff7702ac8ed9a134b1e4dad2705e22399053da8246a, 476271 bytes. Atlas.png sha256 a477fabd468bed3c7a468476ebd2a9bd0bdfb6899962c4ff451e60bace1b25c2, 4606346 bytes. Exact hashes matched on two independent reruns. This is +259059 bytes relative to the prior atlas+mesh (4823558→5082617), not extra texture allocation. Complete new original GLBs add 1076480 bytes to developer source.
6. Runtime slots: spruce, old Pine_5, Scots pine, old BirchTree_4, old BirchTree_1, bush, meadow, bracken. Near indices use authored LOD2 for tevy and previous near mesh for retained Quaternius. Mid/far six/four triangles (three crossed/two perpendicular cards), unchanged from base. Old shrub slots deterministically split 2/5 bush, 2/5 grass, 1/5 fern; no added planting grid or increased instance capacity. Existing terrain-based dry/sight/track/meet/coastal/station exclusions remain and explicit worker tool envelopes were added. Near cutoffs 48m Standard/72m Ultra (was 55/85), low vegetation 26m; pressure contracts thresholds as before. Meadow and fern disappear by 90m; remaining shrubs 144m. Near tree alpha-tested shadows Ultra pressure<2, no near undergrowth shadow pass.

## Verified CPU geometry proof
The real C# VegAsset/VegPlan/VegRender compiled with Roslyn against the same geometry adapter used by the base. VegProof verified all eight template extents/indices, 73,045 retained placement envelopes, one conservative signal-sight rejection, 14,949 chunk ray records and 31 actual warm-start captures across five journeys; unsupported instancing fallback verified. Existing before proof was 73,029 / 1 / 14,949 / 31. Additional assertions checked actual near triangle caps and each retained placement against worker tool envelopes.

| Profile | Pressure | Before submitted indices min..max | After min..max | Before max calls | After max calls |
|--|--:|--:|--:|--:|--:|
|Standard|0|121302..702744|39648..361446|69|77|
|Standard|1|39858..364026|39648..210462|67|74|
|Standard|2|31770..349134|31530..195648|55|61|
|Ultra|0|767250..1818690|362352..987582|91|99|
|Ultra|1|302394..1077870|116178..518904|91|98|
|Ultra|2|293004..1062288|106758..503406|74|82|

Ultra P0 near-shadow max indices 1741530→905928; Ultra P1 999360→440340; all other shadow counts zero. P0 Ultra max instances 6144→6117, P0 Standard 4644→4617. The two new ground species incur up to eight extra maximum pre-cull batches but reduce total and shadow index submission maxima by approximately 46–53%; this is a measured CPU geometry trade, not a measured device FPS or GPU time. Instance group spatial bound remains the previous 200 m region. Distances and 3D terrain masks checked by engine adapter, not native Unity physics.

The source silhouette-proof.jpg is a CPU texture bake preview from actual original meshes. An independent simplified Mesa daylight visualization from actual C# captures of Countryside.Section, TrackWorks.Line, TrackVerge29.Section and VegRender submissions was also rendered at matching near/far/verge cameras. The pairs were regenerated identically and preserved in the separate private visual proof package. Both captured terrain files had matching SHA-256 f4ddaf95128da16f2d79b5949c468af24094e630d6a1205a89ab3567e9235010, preserving the terrain/track/grass geometry in the comparison. They are **not** screenshots from Unity or Android. No APK, no Unity runtime, no device FPS certification.
