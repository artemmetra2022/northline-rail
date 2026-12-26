# Northline Rail 0.3.3 / code15 — private additions: track workers

This is an unreleased source overlay, **not an APK or a Unity build**. Internal file suffix “34” distinguishes the independent worker module; it does not change the app version.

## Provenance and authoring chain
The original models were created by tevy, not Northline. They are the already supplied CC0 1.0 originals in `Tools/PassengerSources/source/` documented by that directory's README:
- Casual Walker v1 LOD2, `casual-walker.glb`, original SHA-256 `9ae23cac191eb57ca75750b9af94afb0c909ab257b6868843a4de6cf16004734` ([CC0 model](https://tevy.dev/models/casual-walker)).
- Dog Walker v1 LOD2, `dog-walker.glb`, original SHA-256 `c150adc9c8d1add29795c8f27d5df67e188cf36e90f7c2631e40d850bf0fd82b` ([CC0 model](https://tevy.dev/models/dog-walker)).

No new asset fetch was made. Both original model metadata and the repository's existing passenger provenance specify CC0 1.0. The worker authoring script consumes the corresponding existing **Walker/Senior** baked geometry and texture derivatives, not any protected recordings or photographs. It welds mesh topology to obtain geodesic sleeve weights, bakes original cyclic arm/elbow/torso/head poses, generates new workwear colors and striping, hardhats, gloves, a two-grip shoulder broom and inspection sheet with tabs/marks. Helmet/tools are modeled in the same posed mesh. The source remains a stylized, realistically proportioned low-poly character, not a photorealistic human. No changes were made to passenger assets or logic. No imported binary SDK is included.

Optional reproducible local bake, using only existing project inputs (Python, NumPy, SciPy, Pillow):
```sh
python Tools/WorkerSources34/bake_workers.py . Assets/Rail/World/Resources/TrackWorkers34
python Checks/WorkerAssets34.py .
```
The runtime needs none of those authoring packages. Assets use two 1024×512 mipmapped compressed atlases and compressed cyclic pose packs. LOD0: 2011/1996 triangles, 12 phases each. LOD1: 553/531 triangles, 6 phases each. Cyclic frames use the released lit passenger shader with GPU pose interpolation, no Animator, physics object or collision body. There are exactly two fixed pooled actor roots, an isolated contact-shadow pool, frustum culling, pressure-sensitive near/far LOD with hysteresis and shadow-off actor renders, fade-out and range cull (92/128 m before pressure). Body and tools do not interact with train authority or physics. Animations stop when the caller provides zero visual seconds.

## Integration
`RailWorld` owns `TrackWorkers34`, initializes it with the existing route and transform, then calls `Present(metres, eye, selectedJourney, ultra, pressure, visualSeconds)`; dispose in OnDestroy. NorthLine passes visual seconds only in Running mode. All seven crew locations are west of the rendered ballast; three are coast-only. No platform, signal lens, door or passing spline is occupied.

## Verification
`Checks/WorkerAssets34.py` checks the pinned input/output hashes, dimensions, UV palette separation, all bounds, LOD cycles, and every brush head's ground-contact altitude. `Tools/Validation/GeometryChecks/WorkerGeometryChecks34.cs` runs in the existing offline Unity geometry-double harness, with its own optional main. Run `Run(rail)` from the geometry entrypoint once Resources.Directory points to World/Resources. With standalone Roslyn main, pass the project root and optional geometry dump path. This is **not Unity**, GPU timing, actual native lighting, or Android device verification.

Observed proof on the candidate: 1,138,956 transformed phase/interpolation vertices. Minimum clearance beyond main/intervening ballast edge 1.939 m; actual active loop's opposing ballast 9.276 m; minimum ground clearance about 0.000 m; to tree placement strip 1.834 m; mast 15.55 m; station chainage margin 103 m, signal chainage margin 206 m. The existing actual terrain-lattice function is used by runtime and proof (offline Perlin is an adapter). The test exercises pause, pool reuse, pressure culling, near/far meshes and coastal gating. Near and far character sheets and the two exact C# route/track/terrain perspective projections in QA are technical renders, not Unity screenshots. No live platform, rail collision, hardware performance, APK/export or publishing was attempted.

`render_workers.py PROJECT OUTPUT [exact-CSharp-dump.bin]` reproduces the character sheets and optional context projections using the installed atlases and unaltered pose-pack geometry. Render intentionally omits forest/weather/material effects and has plain technical background.

