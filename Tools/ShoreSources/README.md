# Shore29 source record (Poly Haven / CC0)

The coast dressing uses three CC0 photogrammetric models obtained from the original publisher through their public asset files API, not third-party reuploads. Original glTF JSON, binary geometry, and 1K diffuse JPEG alone are retained under `source/<asset>/`; normal / arm texture maps, blend files, high-resolution images and redundant archives were intentionally not downloaded. `source/*.info.json` and `source/*.files.json` are the original public API records. Read-only asset evidence checked 2026-12-24 UTC.

| Publisher asset and licence evidence | Author | Original files used |
|---|---|---|
| [Boulder 01](https://polyhaven.com/a/boulder_01) — asset page identifies CC0 | Rico Cilliers | [official file API](https://api.polyhaven.com/files/boulder_01), [info API](https://api.polyhaven.com/info/boulder_01) |
| [Rock 07](https://polyhaven.com/a/rock_07) — asset page identifies CC0 | Jenelle van Heerden | [official file API](https://api.polyhaven.com/files/rock_07), [info API](https://api.polyhaven.com/info/rock_07) |
| [Coast Rocks 05](https://polyhaven.com/a/coast_rocks_05) — asset page identifies CC0 | Rob Tuytel | [official file API](https://api.polyhaven.com/files/coast_rocks_05), [info API](https://api.polyhaven.com/info/coast_rocks_05) |

Publisher [asset licence page](https://polyhaven.com/license) states that its assets are licensed CC0, with commercial use and redistribution allowed, and attribution optional. Licence: [Creative Commons Zero 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). The asset pages individually present the authors and label “CC0 License”; the general CC0 declaration applies to all three assets. Credit is retained here voluntarily. No publisher branding, site screenshots or example renders are bundled.

`fetch.py` optionally redownloads only source components from exact official URLs present in the API manifests and validates the publisher-provided MD5s. `SHA256SUMS` records source and runtime file fingerprints. Existing source files can be rebuilt entirely offline:
```sh
python Tools/ShoreSources/convert.py
sha256sum -c Tools/ShoreSources/SHA256SUMS
```
Run from project root, Python 3 + numpy + Pillow. The converter reads original glTF primitive attributes, reflects Z into Unity's coordinate convention, samples native diffuse using original UVs, averages position/normal/colour in spatial cells at three resolutions, drops collapsed and duplicate triangles, normalizes horizontal spans and outputs compact indexed SHORE1 resources. This geometry is an optimized derivative of real models, not unrelated generic rocks. The source-neutral grading preserves local texture variation and the runtime world uses the established corridor lighting, fog and wet weather without adding a unique material. All anchors derive from the real terrain and water lattice.

