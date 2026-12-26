# Authorized Northline Rail 0.3.2 APK static audit

Input: `Northline-Rail-0.3.2.apk` (50,370,479 bytes; SHA-256 `1ed5ca5681dbdc5f5d332ed2c1cd350da36149d214e7c54743839df348388dd3`), matching supplied private Library identity. ZIP read only; APK never installed/executed; no Unity Cloud or external delivery. GUIDs mapped from `Assets/Rail/Stock/Resources/RollingStock/*.meta` in 0.3.3 base. APK members read by exact GUID. Probe derived from existing project `Tools/Validation/StockLight32/probe-shipped-apk.py`, updated to inspect 0.3.2 expected output instead of the known bad 0.3.1 baseline.

## Texture evidence

UnityPy 1.23.0 decodes actual serialized `rough0` ETC2_RGBA8, 1024x1024, 11 mips. Independent `texture2ddecoder` 1.0.6 unpacked all serialized mip blocks (1,398,128 bytes, including terminal padded compression blocks). **Exactly zero decoded red at every texel of every mip, red min=max=mean=0.** Top mip alpha range 0..255, all alpha ranges in `report-032.json`. This verifies the actual metallic mask is nonmetallic in shipped Texture2D; it does not prove exact source alpha after lossy compression or the appearance of an actual rendered frame.

## Imported mesh normal orientation

Existing weighted geometric normal method uses triangle cross-products with established Unity winding sign, triangle double-area weight, mean vertex normal normalized; checks index bounds, finite values, counts and per-part triangle totals. Mesh reader `check_read=False` is necessary due Unity 6000.3.15f1 Mesh tail bytes and the available UnityPy class model; not a claim that every serialized field was parsed. It reads actual mesh vertex/index streams, not reconstructed `.railmesh` values.

| Mesh | parts | vertices | triangles | shipped face/normal weighted cosine | if old axis transform applied a second time |
|---|---:|---:|---:|---:|---:|
| EP20 | 10 | 649539 | 473012 | 0.99901091 | 0.00002422 |
| EP20 Mid | 10 | 137893 | 162020 | 0.96958119 | 0.02321134 |
| EP20 Far | 10 | 82944 | 102450 | 0.94636559 | 0.00907389 |
| Coach | 11 | 80818 | 71296 | 0.99785259 | 0.99785259 |
| Coach Mid | 11 | 38642 | 24133 | 0.99189776 | 0.99189776 |
| Coach Far | 11 | 26406 | 15064 | 0.99160560 | 0.99160560 |

**PASS documented stock policy thresholds:** EP20 all levels above .92, wrong repeated-axis transform absolute cosine below .06, all Coach levels above .98. An additional uniform `>.98` check for all EP20 levels deliberately remains false (simplified Mid/Far). It is incorrect to claim perfect per-triangle normals or assert all LODs exceed .98. Source `Checks/StockLighting32.py` expected .92 for EP20 and .98 Coach. No shader/driver image proof.

## Static Android facts

Binary AndroidManifest.xml parsed via `probe-manifest.py`, raw fields in `manifest-032.json`: package `com.northline.rail`, versionName 0.3.2, versionCode 14, minSdkVersion 26, compile/target 36, appCategory raw 0 (game), GLES version 196608 (3.0), Vulkan capability declared optional; activity UnityPlayerActivity, screenOrientation raw 11, resizeableActivity true; fullscreen launch and outside safe area meta true; native boot config includes `androidStartInFullscreen=1`. BuildSettings serialized engine string: Unity 6000.3.15f1, `m_GraphicsAPIs=[21,11]` raw. PlayerSettings and QualitySettings in shipped game lack embedded type trees; UnityPy's fallback tree read fails with `ValueError: read_str out of bounds`. Therefore no defensible raw `androidUseSwappy` or vSync setting readout in this APK. Build/source flag observations are not runtime evidence. Nothing demonstrates 120 Hz, 120 FPS, Android refresh policy override or iQOO performance.

## Reproduce (read-only)

Use a temporary Python environment with `numpy`, `UnityPy==1.23.0`, `texture2ddecoder==1.0.6`. `python probe-032.py /path/to/0.3.3-base /path/to/Northline-Rail-0.3.2.apk report-032.json`; `python probe-manifest.py /path/to/Northline-Rail-0.3.2.apk manifest-032.json`. No third party wheel or APK is bundled. The reports carry exact APK digest; both probes completed exit 0 against supplied input.
