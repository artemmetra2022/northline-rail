# Flora 0.2.9 — source provenance, conversion and limitations

All five original GLB archives in this directory are freely downloadable CC0 1.0 Universal assets by Quaternius, from the specific publisher/author asset cards:
- Pine_3: https://poly.pizza/m/699sFuLCN2
- Pine_5: https://poly.pizza/m/igSu0cPoBz
- Pine_4: https://poly.pizza/m/79gmlLnweB
- BirchTree_4 and BirchTree_1 (within the five Birch Trees): https://poly.pizza/m/R7qMWzb7nk
- Bush_Large: https://poly.pizza/m/ooG6CkLyE8

Each listing explicitly describes its license as Public Domain (CC0), identifies Quaternius and lists FBX/glTF. License deed: https://creativecommons.org/publicdomain/zero/1.0/. Publisher pack corroboration: https://quaternius.com/packs/stylizednaturemegakit.html and https://quaternius.com/packs/ultimatestylizednature.html. No payment, account or access bypass was used. `sources.json` records the original file URLs, byte lengths and SHA-256 digests verified on repeat download. It records only files from which assets are actually used. The birch GLB is supplied as a grouped file; only two of its five meshes are converted.

From this directory, execute `python3 convert.py` with NumPy and Pillow. No Blender, Unity, AI generation, or network access is required for reconversion. It reads embedded CC0 meshes and image assets, transforms them to Y-up ground-root normalized unit height, reflects Z for Unity winding, selects five tree variants and one bush, constructs a shared 4096x2048 alpha atlas, desaturates pine/birch foliage to fit northern green forest, and bakes real orthographic texture impostors from each source model. Mid LOD uses three crossed cards; far LOD uses two perpendicular (90°) cards. Near LOD preserves the authored source geometry and texture. `converted.json` gives per-template near/mid/far triangle count, vertex counts, and extents. `silhouette-proof.jpg` is a local CPU atlas bake proof from the same source meshes, not a Unity screenshot.

Runtime: instanced cutout rendering, steady world spatial phase for wind with zero displacement at root, chunk seeded deterministic placement and local footprint/clearance exclusions. Model geometry bounds are expanded for motion. Chunks stream into bounded cache and immediate warm-start around restored train position. Runtime omits new vegetation only when resources or instancing are unavailable and invokes the separately integrated legacy forest fallback. Shader is URP forward alpha-test and participates in scene fog, direct and ambient lighting, and casts alpha-tested wind-coherent near-tree shadows only in Ultra and at pressure < 2; mid/far LODs and Standard do not cast vegetation shadows. Shadow pass follows the official Unity URP shadow caster approach (TransformWorldToHClip + ApplyShadowBias + normal/reversed-Z near clamp): https://github.com/Unity-Technologies/Graphics/blob/master/Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl . Mid/far impostors are static angle views, not full volumetric geometry. No Unity-device performance claim from CPU proof.

Source asset license does not apply to the Northline game source; these CC0 inputs remain CC0. 

## Headless validation

CPU geometry adapter, not native Unity: final placement proof checked 73,029 retained envelopes over five journeys, 14,949 chunk ray records and 31 actual warm-start capture positions, with one conservative vegetation exclusion for signal sightlines. All six quality/pressure combinations remain nonempty. The table gives submitted index counts across seven shared chainages in journey 707 (before GPU visibility culling).

| Profile | Pressure | Draw calls | Instances | Submitted indices | Near shadow indices |
|---|---:|---:|---:|---:|---:|
| Standard | 0 | 49–69 | 2,874–4,644 | 121,302–702,744 | 0 |
| Standard | 1 | 44–67 | 2,874–4,644 | 39,858–364,026 | 0 |
| Standard | 2 | 39–55 | 1,913–3,454 | 31,770–349,134 | 0 |
| Ultra | 0 | 69–91 | 3,866–6,144 | 767,250–1,818,690 | 715,740–1,741,530 |
| Ultra | 1 | 69–91 | 3,866–6,144 | 302,394–1,077,870 | 250,128–999,360 |
| Ultra | 2 | 58–74 | 3,285–5,175 | 293,004–1,062,288 | 0 |

An RGBA8 full mip chain for the 4096×2048 atlas is about 42.67 MiB uncompressed; Android ASTC 6×6 is around 4.76 MiB, excluding engine-side allocation overhead or device format fallback. `compare_lod.py` measures CPU orthographic alpha silhouette IoU in `lod-silhouette.json`. Far minimum silhouette IoU improved with perpendicular cards across all six models: Pine_3 .4475→.6523, Pine_5 .5011→.6905, Pine_4 .5256→.7160, BirchTree_4 .5637→.6862, BirchTree_1 .6215→.6913 and Bush_Large .4801→.7564. Mid minima are .7310/.7577/.7851/.7939/.7848/.8153. Static LOD proxy transitions may still be noticeable. The pressure2 alignment bug found during this benchmark (range 850m / 550m not divisible by the 100m cache chunk size) was fixed to range 800m / 500m, and the proof asserts nonempty submissions across all modes. C# compile-only validation against official Unity 6000.3.15f1 refs passes both Android and Editor, warnings treated as errors.

Exact regenerated runtime SHA-256: Atlas.png `43f1626e418ec011a54490ec3b56c0a2f09bd96647d1cd996f474c4da3502f7c`; Meshset.bytes `a43d46cedc0d8a3cda4a48385d39ddfb78a23df50f1d2eb6429975ce82707a71`.

