# Windowed forest / Klyuchevoy

Use .NET SDK 8 and an unmodified #77 checkout (654decd5b594ba429f90affefdbb08ab2637f964).

    python3 Tools/Validation/Gpu78/compare.py /path/to/dotnet /path/to/77
    python3 Tools/Validation/Optics78/capture.py . /tmp/optics78 /path/to/dotnet

The first command compares the original, the new index window alone and the complete scene.
It temporarily copies C# sources, links the read-only assets and builds under a temporary
directory. To inspect each sample, run Gpu78/run.py /path/to/dotnet [--tree /path/to/77].
K/G: Kamenka/Grove. +/-: travel sign. C/E: seat/external. Forest modes 0/1: opposed
seat directions, 2: orbit, 3: high side view. The camera model uses 20:9 and a stationary
2ES5K lens. The scripted sweeps use a fixed consist length and no look gestures.

Counts are CPU-side candidates, not occlusion results, pixels, actual shadow atlas draws or FPS.
The stand frustum is the original padded mesh AABB. The window retains all sectors between
the first and last eligible boxes. The diagnostic width cuts are hypothetical offsets in
the terrain lattice, not changes to the game. The adapter replaces Unity, including Perlin
noise, and excludes the cab, trains and incidental scenery. Station bounds use decoded
model vertices. The retained readable mesh payload is an estimate, excluding driver copies.
The Optics78 test uses actual pause callbacks and Daylight with synthetic frame timings;
it checks restoration and does not benchmark an Android GPU.

The on-device test below describes #78–80. For the new tree-to-tree control see
[the #81 tests](../Optics78/Trees81.md).

On device, stop at each location (e.g. 5.9 and 7.1 km), keep the same lens and lighting,
select Ultra, original range and FPS cap, with auto quality, Eco and thermal control off.
In pause → graphics → stress test, choose the 55 s comparison. The 44 s test is unchanged.
The 13 stages use A-W-A-S-A-M-A-M-A-S-A-W-A: A is ordinary Ultra, W submits full-width
tree stands without moving any plants, S shortens the shadow range to 88 m while keeping
the first split in metres, M requests 2x MSAA only. The report subtracts adjacent controls;
a negative GPU time delta is faster. A zero skip count on controls means no width benefit
can be measured there. Check both repetitions, sampling counts, refresh and thermal status.
Repeat from similar starting conditions; verify appearance and heating separately during
a longer drive. No mobile performance target follows from these geometry tests alone.
