# Coach matte industrial coating (private idea patch)
Production delta: `Assets/Rail/Stock/Resources/RollingStock/rough0.png` only. Keep its existing .meta and GUID in the project; the URP Lit material already uses this mask, shared by all Passenger submeshes in Coach, CoachMid, CoachFar and meeting train detail meshes. No scalar, normal, diffuse, geometry, animation, light, bloom or glass changes. Original distant proxy uses its existing matte vertex-coloured shader. No extra texture, shader variant, sample, light, pass or runtime allocation; PNG is smaller, imported image dimensions and format policy unchanged.

The old released map has metallic R=0 but smoothness A reaching 255 (mirror limit); the mapping preserves the spatial organization of this authored atlas, with lightly broadened roughness where the original normal field has local variance. New smoothness A is 9..76 / 255, therefore perceptual roughness 0.702..0.965 and GGX slope alpha 0.493..0.931, retaining ordinary dielectric F0≈0.04 and diffuse contribution. Original colour and normal bytes are unchanged. This is coated steel, not bare metallic R=1 and not disabling reflections entirely. Glass and lamp slots do not sample the coach mask.

Reproduce from untouched 0.3.2/0.3.3 archive:
```sh
python Tools/Validation/StockPaint34/bake_matte.py /old/Assets/Rail/Stock/Resources/RollingStock /new/Assets/Rail/Stock/Resources/RollingStock/rough0.png
python Checks/StockPaint34.py --base /old --project /new --json paint.json
python Checks/StockLighting32.py
python Tools/Validation/StockPaint34/ab_preview.py --base /old --matte Assets/Rail/Stock/Resources/RollingStock/rough0.png --out paint-ab
```
Only Pillow + NumPy required. Original alpha digest must match to prevent rebaking the output. `StockLighting32.py` remains compatible with its historical baseline; the new `StockPaint34.py` independently requires exact reproducible matte pixels and compares all preserved stock assets, material slot assignments and CreateFinishes. The offline A/B renderer is not native Unity or an Android screenshot, not a mobile FPS benchmark, and does not model precise reflection-probe captures, rain particles, postprocessing or transparency stacking. It evaluates the actual source geometry and texture atlas at the three LODs, approximates URP direct/indirect dielectric lighting with source weather values, and checks exact per-pixel diffuse and nonpaint appearance equivalence between paired views. A real device remains the final visual validation.

## Combined wheel and collector work

After a combined merge, run:

```sh
python Checks/StockPaint34.py --base /untouched/0.3.3 --project /combined --integrated
python Checks/StockLighting32.py --project /combined
```

Integrated mode permits only append-only new axle vertex/index records; every original stock model triangle, vertex position, normal, UV, and slot is still checked exactly, across all six meshes. Existing body material definitions are checked; original texture maps and import metadata remain byte-exact. Collector splitting is a separate importer operation, not a raw-stock override. The strict isolated modes remain available without this flag. The historical lighting check also reads NTR8 body and wheel proxy records without treating pivot-space wheel geometry as body sides; it still enforces the original outward-facing body thresholds. The old StockLighting32 `--base` comparison means the historical isolated 0.3.2 upgrade and remains strict; use StockPaint34 against the integrated base instead.
