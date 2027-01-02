# Forest A/B — build 81

The original NF29 mesh indices, placements and texture source are retained.
The tree renderer has separate detail and stand materials. Low shrubs continue
to use Veg. No grass materials, density, route widths, settings or save format
changes. Tree templates, not individual plants, hold the extra channels. The
new Crowns81.png is a depth-tested multisampled bake, **not** new third-party
art. See Tools/FloraSources35 and Tools/FloraSources for the existing CC0
source notices. The 28 projections are four views of each of the five
tree meshes plus four views of each of the two bare winter skeletons.
Each stand uses just one view per tree, selected by its stable root, on
three joined bands. It faces the eye; it is not full 3D from every angle.
The old shaders and original meshes remain available as a control and
a fallback. With no instancing, retained crowns cover the whole distance,
including near objects. Map editor lines use their own stream and limits.

## Reproduce off device

From the repository root, set OUT to an empty writable directory outside Assets,
DOTNET to the SDK 8 executable and GRAPHICS to a Unity Graphics source tree
with URP 17.3.0. Use Python 3, NumPy, Pillow, ModernGL, Mesa EGL with OpenGL 4.5
and ARB_pipeline_statistics_query, glslangValidator, spirv-val, spirv-cross
and DXC. See also the Optics78 README.

    python3 Tools/Validation/Gpu78/run.py "$DOTNET" --trees81 "$OUT"
    python3 Tools/Validation/Optics78/capture.py . "$OUT" "$DOTNET"
    python3 Tools/Validation/Optics78/shaders.py . "$OUT" --matrix --export
    python3 Tools/Validation/Optics78/urp.py . "$GRAPHICS" "$OUT/dxc"
    python3 Tools/Validation/Optics78/branches.py . "$OUT/trees81.bin" "$OUT/Crowns81.png"
    python3 Tools/Validation/Optics78/trees.py . "$OUT" --width 2048 --msaa 4
    python3 Tools/Validation/Optics78/isolated.py . "$OUT" --width 2048 --msaa 4
    python3 Tools/Validation/MapStudio/proof.py "$DOTNET"

The bake uses only the supplied runtime data. Compare it with the committed
Crowns81.png (different rasterizers, PNG codecs and mip filters need not
produce byte-identical output). The scene runs use the committed texture.

Timber81.cs records both render paths after orbit, restart, portal, direction,
material loss and no-instancing checks. It asserts identical input streams
at 5900, 6950, 7048, 7150 and 7250 m. trees.py replays production HLSL through
the lighting adapter at a 2ES5K cab I eye and 1430 m clip, not the dashboard.
It excludes a full grass field, trains, particles and HUD. Light, shadow atlas,
Perlin and display transforms are approximate. It is not Unity or a phone.

In trees81.json, projectedNear + projectedCards = projected triangle area
in MSAA samples **including** overlap, before alpha and depth rejection,
using a constant fragment. At 7048 m in daytime that is about 41.44 to
24.34 million samples in this fixture. The near and cards arrays hold
[fragment invocation query, passing samples] for the actual shaders with
depth and cutouts. These counts depend on the driver and draw order.
Neither metric predicts GPU milliseconds, power or FPS. isolated.py
measures changes to single-tree silhouette *area* at fixed apparent size,
not pixel alignment or temporal stability. It also checks nonempty coverage
at nominal lens distances through 1139 m. The 1430 m camera clip is not
the vegetation streaming radius.

## Verify on device

On a regular route, park with the same lens and lighting. Use Ultra, 1430 m,
120 FPS, no auto quality, Eco or thermal control. In the pause graphics
screen choose «Стресс-тест / отчёт» then «Стоя: лес №81/80, тени, MSAA ×4/×2 · 55 с».
Do not move. The test brackets two #80 passes between #81 controls at
the same position, MSAA ×4 and standard Ultra shadows. The copied report
includes the metre mark. In «Лес №81 − №80» negative GPU ms and positive FPS
favour the new renderer. Compare both repetitions, check nGPU, display Hz
and thermal status, repeat from similar starting conditions. The separate
shadow and MSAA probes keep their own sign convention (probe minus control).
The 44 s removal test is not a renderer-to-renderer comparison.

Separately check slow motion, zoom, side and raised views, portals, cold
starts in both directions, winter silhouettes, moving shadows, app resume
and map editor rides. Verify shimmer and temperature on target hardware.
