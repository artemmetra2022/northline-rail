# Passenger sources and authoring chain (0.2.5)

Three public, pinned **tevy v1** character assets are included in `source/`. The specific model pages below identify them as [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/); each original GLB also identifies its generator and CC0 in its glTF asset metadata. Consult the supplied originals for upstream details. They are not Quaternius characters and this project makes no claim to creating them.

| Runtime identity | Author's model page | Pinned original supplied in this directory | Original SHA-256 |
|---|---|---|---|
| Walker | [Casual Walker — tevy](https://tevy.dev/models/casual-walker) | [v1 LOD2 GLB](https://tevy.dev/models/casual-walker/v1/lod2.glb) | 9ae23cac191eb57ca75750b9af94afb0c909ab257b6868843a4de6cf16004734 |
| Hiker | [Hiker — tevy](https://tevy.dev/models/hiker) | [v1 LOD2 GLB](https://tevy.dev/models/hiker/v1/lod2.glb) | faafc8e6a6bb577cf2f945334ce9b8e863d31eac44841fbf046f5ae7e3f33406 |
| Senior | [Dog Walker — tevy](https://tevy.dev/models/dog-walker) | [v1 LOD2 GLB](https://tevy.dev/models/dog-walker/v1/lod2.glb) | c150adc9c8d1add29795c8f27d5df67e188cf36e90f7c2631e40d850bf0fd82b |

Looked up and fetched 2026-12-24. No account, payment or model generator was used. The runtime keeps original clothing albedos (512²) and takes the idle/walk skeleton clips from the original files, rescales to the actual rail loading gauge and bakes interpolable key poses. The lower rail-specific LOD is a further topology simplification. Original photographs, human recordings or new audio are not used. Only derivative textures and pose packs are in Assets, so Tools/PassengerSources does not become a player runtime asset directory.

## Optional rebake

The game needs none of these authoring tools. For reproducing a dataset, from the project root use Python (NumPy, SciPy, Pillow, VTK), Node and a private working directory OUT. Obtain the unmodified **meshoptimizer 0.22.0** npm package and **three 0.181.0** npm package, from their official npm releases (no authoring code from those packages is bundled here). Copy these files into OUT/deps:

- meshoptimizer: `meshopt_decoder.js` → `meshopt_decoder.cjs`
- three: `examples/jsm/libs/basis/basis_transcoder.js` → `basis_transcoder.cjs`; `examples/jsm/libs/basis/basis_transcoder.wasm` → `basis_transcoder.wasm`

Example for one of three models:
```sh
node Tools/PassengerSources/tools/unpack.cjs Tools/PassengerSources/source/hiker.glb OUT/hiker OUT/deps
python Tools/PassengerSources/tools/bake.py OUT/hiker OUT/generated Hiker
```
Repeat for casual-walker (Walker) and dog-walker (Senior). Compare generated files against the shipping `Assets/Rail/World/Resources/People` directory. Run `python Checks/PassengerGeometry.py` from the project root to verify the pinned originals, derived resources and actual wagon clearance. No third-party rig, library, external fetch or service is required on a player's device.
