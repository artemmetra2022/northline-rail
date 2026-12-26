# 0.2.9 scenery A/B proof — external Mesa OpenGL, not Unity or Android

The offline .NET adapter executes shipped RailWorld/Countryside/TrackWorks/Daylight/WeatherEffects, samples the camera in RailRoute coordinates, settles 32 production environment calls and captures active mesh positions, normals, colors, UVs and indices, material resource keys/properties, actual submitted flora matrices and local mesh/tile data, and weather/light globals. The immutable 0.2.8 archive is independently extracted and only the proof harness is patched (new dump file and hook; MeshRenderer.receiveShadows default corrected in both doubles to match Unity). No `Assets` production code is changed in the baseline.

## Repeat
From project root, with .NET 8 SDK and Python 3 (numpy, Pillow, moderngl), Mesa EGL GL 4.3, glslangValidator, spirv-val, spirv-cross:

    python Tools/Validation/render29/prepare_baseline.py /path/0.2.8.zip /tmp/nl-before
    python Tools/Validation/render29/dump.py /tmp/nl-before /tmp/nl-before-data --dotnet /path/dotnet --baseline
    python Tools/Validation/render29/dump.py . /tmp/nl-after-data --dotnet /path/dotnet
    python Tools/Validation/render29/compile.py /tmp/nl-before /tmp/nl-before-data/compiled --tools /path/bin
    python Tools/Validation/render29/compile.py . /tmp/nl-after-data/compiled --tools /path/bin --extra World/Resources/Flora29/Veg.shader
    python Tools/Validation/render_corridor29.py /tmp/nl-before /tmp/nl-before-data --size 1400
    python Tools/Validation/render_corridor29.py . /tmp/nl-after-data --size 1400
    python Tools/Validation/render29/compare.py . /tmp/nl-before-data /tmp/nl-after-data /tmp/nl-pairs --baseline-zip /path/0.2.8.zip

## Key limitations

- Neither Unity nor Android was run, nor is this a platform screenshot, importer check, GPU draw-call measurement, or game FPS metric.
- Shipped HLSL shader source is compiled to SPIR-V, validated, and translated to GLSL via a small explicit Unity/URP adapter. The shadow map is an external fixed-camera directional 2048² approximation; shaders consume the scene's shadow strength. Flora's actual alpha-clipped ShadowCaster is compiled and replayed only for batches that requested casting (near LOD). Mesa lacks optional vendor FP16 GLSL extensions: after SPIR-V validation, explicit half constant casts are promoted to float, preserving their rounded constant values. The proof does not implement URP's cascades, depth bias, tonemapping/bloom, probes or driver shader variants.
- Geometry adapter uses deterministic analytic replacement for Unity native PerlinNoise, identically in both versions.
- The captured TextMesh text/size/transform is rasterized with the local project font using approximate glyph metrics, not Unity text rendering.
- Flora local meshes and actual submission matrices preserve production Shader root-based wind and tint calculation; instance draws are replayed individually for correctness, not a measurement of instancing performance.
- Matching camera, light and common weather globals are checked byte-for-byte, and dumps/images SHA-256 hashed. Paired visuals are direct scene renders, not paintings or fabricated asset previews.

