# HEAVENxHELL — Performance Baseline

Date: 2026-12-21 (America/Chicago)
Roadmap Phase 1: In progress. This is a historical capture analysis, not evidence of speedup or completed runtime regression testing.

## Capture and environment

- Local files: Logs/PerformanceCaptures/performance-20261221-121728-971.csv and .txt (Logs is ignored by Git; transfer separately between machines).
- Standard scene, seed 499470266, one player, waves 1–8; Unity 6000.7.1f1 Editor, debug build, Direct3D12.
- Intel Core Ultra 9 285H (16 logical cores), 15,805 MB RAM; NVIDIA RTX 5070 Laptop GPU (7,891 MB reported VRAM).
- Starting resolution 839 x 582, windowed, 60 Hz, VSync 1, target FPS -1, Ultra.
- 8,945 samples over 220.43 s. F8 mark at 215.73 s, wave 8; capture ended only 4.69 s later (86 combat and 85 results samples after mark).
- Capture predates the schema v2 change below. It records only initial resolution/display mode and has no trustworthy row-level fullscreen label or exact source revision. No same-load pre-optimization capture was compared.

## Results

Pre-mark combat excludes the last 3 s before F8 and unfocused/non-combat frames. Percentiles use the sorted sample at floor((n-1)*p); FPS is 1000 / arithmetic mean frame interval.

| Metric | Whole capture (mixed phases) | Pre-marker combat |
| --- | ---: | ---: |
| Frames | 8,945 | 4,600 |
| Average frame interval | 24.64 ms | 26.35 ms |
| Effective sampled FPS | 40.58 | 37.96 |
| Median frame interval | 16.79 ms | 16.78 ms |
| p95 frame interval | 64.48 ms | 66.62 ms |
| p99 frame interval | 79.29 ms | 81.74 ms |
| Worst frame interval | 218.10 ms | 144.00 ms |
| Median enemies / projectiles | 2 / 1 | 3 / 2 |
| Median GC allocated per frame | 22,014 B | 22,771 B |

Pre-marker combat detail:

| Marker or timing | Median | p95 |
| --- | ---: | ---: |
| Main thread profiler counter | 16.86 ms | 69.06 ms |
| Frame timing CPU | 16.88 ms | 68.93 ms |
| Frame timing GPU (3,738 available samples) | 0.386 ms | 0.533 ms |
| Frame timing main thread | 13.48 ms | 64.29 ms |
| HUD | 0.439 ms | 0.958 ms |
| Enemy update | 0.086 ms | 0.260 ms |
| Terrain sweep | 0.061 ms | 0.168 ms |
| Navigation waypoint | 0.017 ms | 0.094 ms |
| Navigation build | 0.000 ms | 0.035 ms |
| Shot target | 0.028 ms | 0.060 ms |
| Dodge search | 0.000 ms | 0.010 ms |
| Pickup update | 0.006 ms | 0.023 ms |
| GC allocated | 22,771 B | 38,345 B |

Marker timings use nanoseconds converted to milliseconds. Nested timings overlap; do not sum. FrameTimingManager timings are asynchronous and may not correspond to that row's frame interval. Render-thread profiler counter was unavailable. Enemy counts reached only 10 and projectiles only 7 in the pre-marker combat slice.

## Findings

- Target 60 FPS was not stable even at low combat load. Median interval is near 60 FPS, but intermittent long frames result in ~38 FPS effective average during the filtered combat period.
- The measured GPU samples in this initial windowed/low-load slice are small compared with CPU/main-thread timing. Current custom gameplay markers are typically short; they do not explain the full long-frame budget. Investigate editor overhead, main thread timeline, rendering/present, scheduling and GC with matched tests and a standalone build rather than concluding a particular cause.
- The remaining post-mark duration is too short and enters Results. No meaningful fullscreen comparison or high-load result is available. No claim of optimization speedup, GPU bottleneck, or regression pass is justified from this capture.

## Phase 1 changes and verification

- Added capture CSV schema v2 columns at the end: screen_width, screen_height, display_mode, quality_level, vsync, target_fps. All values sampled at next Update, as entity counts are. Editor Game view maximization can change dimensions without changing display_mode. Existing columns retain their order.
- Compiled the full Assembly-CSharp source using Unity 6000.7.1f1 bundled Roslyn and the existing Bee response file/references, with outputs redirected to a temporary directory. Compiler exit code 0. Not equivalent to Editor import or runtime testing.
- Attempted Editor batch method ProjectHell.PerformanceRegressionChecks.Run; the log stopped at license-client connection refused and WMI/system assertions. Regression result unavailable, not a failed gameplay assertion. Run the menu manually in a normally licensed interactive Editor.
- No gameplay tuning changed.

## Next capture protocol

1. In Unity, confirm Console has no compiler errors. Run Project Hell > Performance > Run regression checks and record the result.
2. Open TestAndDebug (fixed seed 42), note settings. Use F4 to start capture. Keep input, seed, weapon setup, player count, quality and VSync comparable; record windowed resolution.
3. Stay windowed for at least 30–60 s of representative active combat. F8 immediately before maximizing, then continue for 30–60 s of comparable active combat. If the run ends, repeat the same seed/setup and capture windowed and maximized as separate runs; avoid relying on results/menu/loot time. F4 to save.
4. Compare matching wave/load groups, separate combat from other phases, omit transition intervals, inspect actual resolution columns and annotate changing entity load. Include high-enemy/projectile tests, solo and couch co-op. Capture a standalone build where practical to separate Editor overhead from gameplay.
5. Send or retain the latest CSV/TXT pairs (Editor: Logs/PerformanceCaptures). Check schema v2 values and column alignment. Record p50/p95/p99, mean FPS, CPU/GPU/main/present timing, allocations, quality and load. Do not label Phase 1 verified until regression and comparable baseline checks are recorded.

## Retest — 2026-12-21, 19:11 Editor and 18:19 standalone release

User confirmed that the built executable feels better than Play Mode; the existing standalone capture was located in the player's persistent data folder:
- Release: %USERPROFILE%/AppData/LocalLow/DefaultCompany/HEAVEN OR HELL/PerformanceCaptures/performance-20261221-181931-334.csv and .txt; Standard seed 1253180392, 2560 x 1600, FullScreenWindow, editor False, debug build False, D3D12, Ultra, 60 Hz, VSync 1, target FPS -1. Schema v1; frame timing disabled and custom gameplay/GC allocation markers unavailable. 3,672 frames over 61.20 s (766 focused combat frames, waves 2–3).
- Editor: Logs/PerformanceCaptures/performance-20261221-191118-211.csv and .txt; Standard seed 998992573, editor True, debug build True, D3D12, Ultra, VSync 1, target FPS -1. 18,954 frames over 105.83 s, waves 1–4. Schema v2 verified in actual capture. Game view was 1463 x 723, then 995 x 530 from 18.67 to 40.73 s, then 1463 x 723 again (one transitional 1463 x 747 row); display mode remained Windowed. F8 at 38.58 s during loot, actual resize occurred ~2.18 s later.
- Same laptop hardware as historical capture. Different seeds, wave/entity loads, build configurations, and resolution: observational comparison only, not an A/B measurement of the optimization code.

### Observed performance

All comparison rows except release whole run use focused combat frames. Editor size groups use actual per-frame resolution instead of F8; post-marker group excludes 3 seconds around the mark. Percentile calculation as above.

| Capture slice | Frames | Effective FPS | Mean ms | p95 ms | p99 ms | Max ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Release whole run, mixed phases | 3,672 | 59.97 | 16.675 | 16.697 | 16.746 | 39.732 |
| Release combat, 2560 x 1600 | 766 | 60.00 | 16.666 | 16.698 | 16.739 | 16.890 |
| New Editor combat, 1463 x 723 | 8,151 | 197.92 | 5.053 | 11.642 | 49.841 | 78.218 |
| New Editor combat, 995 x 530 | 378 | 145.76 | 6.861 | 44.047 | 49.063 | 60.660 |
| New Editor post-marker combat | 5,860 | 192.76 | 5.188 | 11.658 | 49.944 | 78.218 |

Release combat: median 2 enemies and 2 projectiles; maximum 5 enemies and 17 projectiles; no intervals above 33.33 ms, only 12.77 s of active combat. New Editor larger view: median 4 enemies, maximum 7; 3.13% of focused combat intervals above 33.33 ms despite high effective sampled FPS. The build was clearly smoother at the tested load, not necessarily higher in uncapped FPS.

The Editor's overall max interval (6,110.366 ms) coincides with loss of focus and resize at 18.673 s; excluded from focused combat results. GPU p95 0.374 ms at 1463 x 723; main-thread timing p95 11.28 ms. These timings are asynchronous, not cause attribution. F8/resize occurred in loot, small-size combat only lasted 2.59 s: cannot infer a fullscreen-specific performance penalty from these runs. Release 60 Hz VSync caps observed FPS; Editor frame intervals are effectively uncapped in this run despite reported VSync setting.

### Console / regression verification

User-provided Unity Console output explicitly reports: Performance regression checks passed (20,000 terrain sweeps and moves, spatial-index lifecycle and ordering, and projectile/pickup reuse). Interactive verification supersedes the prior failed batch launch. Console also includes Unity Sentis package shader integer-modulus / loop-shadow warnings, Unity lifecycle analyzer UAL0010/UAL0013 static-cleanup warnings, and Unity AI Assistant NoSubscription messages. These are distinct from the successful game regression checks; no evidence from the paste establishes those warnings as the cause of the Editor spikes. Review unused package dependencies and static cleanup separately if needed; do not remove/update packages without checking dependencies.

### Decision and next action

- Regression checks and capture schema v2 verified in the interactive Editor. Standalone 60 FPS baseline established at current early-wave load; no live gameplay changes in this review.
- Prefer standalone release captures for player-facing performance acceptance. Maintain Editor diagnostics for deep profiling, with comparable builds and settings. If detailed markers needed, use a development build with profiling enabled and compare separately with release.
- Phase 1 initial gate is met: proceed to Phase 2 aim assistance if approved. Defer matched high-load, two-player, later-wave and fullscreen/windowed release stress runs to Phase 12/13; these remain unverified, not discarded. Do not use an Editor-only FPS issue as a reason to pause feature work. Test new features for regression as they land.

## Standalone profiling configuration — 2026-12-21

Enabled ProjectSettings/ProjectSettings.asset enableFrameTimingStats (0 -> 1) so subsequent normal release builds can collect CPU/GPU timing and present-wait data through existing FrameTimingManager capture code on supported devices. This requires a rebuild. It has not been verified in a new executable. Frame timing collection can affect measurement overhead; retain prior release capture as a separate historical baseline. Custom ProfilerMarker timings and some allocation counters may still be absent in non-development builds.

Windows runtime log: %USERPROFILE%/AppData/LocalLow/DefaultCompany/HEAVEN OR HELL/Player.log. Capture directory: PerformanceCaptures/ in the same folder. Verified existing release CSV/TXT and Player.log are present. F3 toggles live FPS, F4 starts/stops capture, F8 marks. Use a separate Development Build with Profiler support (Deep Profiling off by default) to diagnose precise script timing and memory; use release builds for acceptance. Both can save gameplay capture pairs even when not connected to the Editor Profiler.
