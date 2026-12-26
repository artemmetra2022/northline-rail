PRIVATE coach matte QA; no native Unity runtime or Android device benchmark.
The production atlas is linear RGBA, metallic R and G/B exactly zero.
A byte range 8..255 -> 9..76; p50 151 -> 52; p90 255 -> 76.
PNG 632542 -> 491478 bytes. Import GUID/meta unchanged; no new runtime shader,
texture fetch, texture, pass, material, light, allocations or physics edits.
Original diffuse/normal atlas and all six EP20/coach mesh files are unchanged.

Actual near/mid/far geometry and base/smoothness/normal UV atlas rasterized at
760 px width using CPU diagnostic URP-like direct BRDF and approximate sky probe.
Three Daylight source weather cases per LOD. In each pair, exact same diffuse
term, same glass/lamp pixel appearance and geometry; only coach specular changes.
Day p99 spec energy: near .22260 -> .06641; mid .20188 -> .06582;
far .56961 -> .13213. Rain and night p99 also reduced on all levels.
Original ivory/blue livery stays visible; broad dielectric reflection remains.
No self-emission added. Night remains naturally dark, not artificially blacked.
Outputs: 3 labeled A/B sheets, actual UV/smoothness histogram and render metrics,
StockPaint34 source/slot check, StockLighting32 legacy geometry regression.
The software render approximation does NOT establish native Unity/Android
appearance, probe/bloom/compression/driver behavior or actual FPS.

Post-reset integration check: actual wheel overlay and matte map combined in
isolated fixture; StockPaint34 --integrated PASS, source triangle records intact
including all normal/UV/slots, +64 coach / +96 EP20 mark triangles each LOD.
StockLighting32 NTR8 PASS, corrected body side orientation 0.6517 EP20 and
0.9748 coach; wheel records distinct. Strict no-wheel and overlay-only pass
unchanged. See integrated-wheel.json and lighting32-ntr8.json.
