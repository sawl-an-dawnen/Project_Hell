# HEAVENxHELL — Machine Handoff

Last updated: 2026-12-21 (America/Chicago)
Purpose: resume the same project and implementation roadmap on any development computer without relying on conversation history.

## Read in this order

1. This file.
2. [ROADMAP.md](ROADMAP.md) — all current planned work, dependencies, acceptance criteria and outstanding decisions.
3. [GAME_DESIGN.md](GAME_DESIGN.md) — design rules, current prototype vs planned changes.
4. [README.md](README.md) — current controls, setup and editing instructions.

## Current checkpoint

- Phase 1 initial gate passed (60 FPS standalone early-wave baseline). Phase 2 per-arm auto aim implemented in source and compiled; user reports the revised auto aim feels much better; formal regression and full input/co-op tests remain pending. Phases 3 and 4 hub/testing ground are implemented and compiled; runtime smoke tests are pending. User renamed the game HEAVENxHELL (visible title/docs/capture header); legacy internal Unity productName retained for saves and log paths.
- Standalone capture workflow: normal release for acceptance; separate Development Build for full profiler diagnosis. Frame Timing Stats enabled in ProjectSettings for next builds; rebuild and verify actual timing counters. Runtime log and capture path documented in README and PERFORMANCE_BASELINE.md.
- Next action: open StartMenu, test the hub and run Project Hell > Hub > Run hub regression checks. Use the second all-player gate to enter TestingGround and run Project Hell > Testing > Run testing ground regression checks outside Play Mode. Then manually verify its tools, reward isolation, cleanup and return. Phase 2A and Phase 5 are implemented; next action is test the revised aiming cycle and health/damage in TestingGround, run Project Hell > Combat > Run damage regression checks, then run Project Hell > Combat > Run weapon generation regression checks, test Phase 6 rolls in TestingGround, and continue with Phase 7 weapon comparisons. Enemy body collision is queued at the start of Phase 8 before knockback. Outstanding Phase 2 combat regression checks remain. Phase 2 source: PlayerController, WeaponCombat, ProjectileAim, Player.prefab, GameSettingsMenu, GlobalProgression, AimAssistRegressionChecks. Settings and permanent upgrades now use their existing save keys in the hub. See [PERFORMANCE_BASELINE.md](PERFORMANCE_BASELINE.md) for measured results and future stress-test protocol. Prefer release-build performance acceptance; matched high-load, co-op and resolution tests remain Phase 12/13 tasks.
- Hub source: HubController.cs, TeamReadyGate.cs, HubRegressionChecks.cs, new Hub.unity and metadata, registered in EditorBuildSettings; player prefab operates in safe noncombat mode, StartMenu forwards the confirming input, LevelController returns to hub with starting selections. Physical stations are G/A, modal menus block team movement; two-second 1.75-unit radius run gate resets on departure/disconnect/menu. Phase 4 replaces the testing station with its own all-player gate; both gate fills are independent. No run rewards or combat simulation in hub.
- Testing source: TestingGroundController, TestingGroundRegressionChecks, TestingGround.unity and .meta, LevelConductor testing-only initialization/spawns/kill handler, EnemyController stationary target/damage event, WeaponLoadout test weapon copies, PlayerController test-only equip/restore/invulnerability, ArenaLayout/MapGenerationController test floor. Uses existing real combat, catalogs and camera; all 19 enemy prefab GUIDs statically confirmed in scene. F2/Esc/Start tools; unrolled/base or rolled rarity, 1/5/20 stationary/active enemies, 128 cap, clear effects, revive, invulnerability, stats, reset meter/room, return hub. No normal wave controller, rewards or run state. Phase 6 added a persistent room weapon level (1-1000, default 1), spawn a selected type at fixed/random rarity, labeled test-only ground stock and normal hand swaps. Each successful spawn replaces all previous ground stock; equipped gear stays unchanged. Direct equip shares the chosen level. Actual player-level and upgrade tools remain Phase 11.
- Phase 2A implemented: 18-degree Y removed, replaced with +/-30-degree and +/-60-degree splits; shared mouse/controller cycle Forward -> 15 -> 30 -> 60 -> 180 (15 added in a subsequent revision), independent auto aim/manual fire/turret preserved. Updated ProjectileAim, PlayerController, RunStatsPanel and AimAssistRegressionChecks. Enemy collision remains pending Phase 8.
- Phase 2B implemented: keyboard/mouse turret now uses mouse for one hand and exact WASD world cardinals for the other; middle click swaps roles. WASD retains last direction and continuously auto aims at nearest visible enemy with provisional 45-degree half-angle, 12-unit range, +1 degree per permanent rank (60-degree cap); mouse keeps ordinary stats, controller unchanged. Manual fire and stationary turret preserved. HUD, controls, stats and regression checks updated. Runtime verification pending in TestingGround.
- Phase 5 implemented: DamageRules/CriticalProfile, player 100 base HP, +10 health ranks, +5 damage ranks, all enemy HP and damage prefab values x10, 10 contact damage, 30 HP heal for 4 money, configurable 0.7s post-hit protection separate from dash. All ten weapon prefab components have scaled damage and 10%/2x critical profiles; actual hits independently roll in WeaponCombat, projectile/seekers carry profile; criticals recorded in sandbox, comparisons/stats include chance/multiplier. Critical rolls implemented in Phase 6; Phase 9 visuals pending.
- Phase 6 implemented: WeaponGeneration.cs, WeaponGenerationConfig.cs and shared Assets/WeaponGenerationConfig.asset referenced by Standard, TestAndDebug and TestingGround, compatible weighted per-weapon options (all 10 catalog definitions), shared enemy/objective/lottery/featured/test rolls, stored metadata and paid levels, test generation level/rarity selector, roll point stats and regression menu. Default level/rank formula, costs, caps, probabilities and tuning listed in GAME_DESIGN.md. Starting hands unrolled; actual player level tools and mission changes Phase 11; universal knockback/stopping power Phase 8. Editor/player C# compile passed (16 Editor warnings, 0 player warnings); Unity regression and Play Mode pending. Next Phase 7.
- Source includes terrain row indexing, combat spatial indexing (enemies/projectiles/dodge searches), bounded reusable navigation route cache, projectile/tracer/pickup pools, performance capture and Editor regression checks.
- User added six pending run changes: endless repeatable strength-rolled player upgrades; combat-only mission spawning; dynamically spawned/expiring map-wide crystals; kill the fleeing runner; all-player totem timer pauses on departure; all-player hold-to-confirm Heaven/Hell, Heaven exit and next-round gates. ROADMAP.md sections 11A-11C and GAME_DESIGN.md contain full requirements. Arena/run code is unchanged for these additions; reuse the Phase 3 TeamReadyGate where appropriate.
- Phase 2 revised on user clarification: direct auto aim toward the nearest visible enemy per arm, fixed Y +/-18 degree and 180 opposite nominal headings, symmetrical correction cone; no auto-target feedback to torso/facing. User subsequently requested identical mouse/controller scheme: Forward uses the same neutral eight-unit point from the input heading, not exact cursor convergence; both receive independent auto aim. At that checkpoint turret active arms used the same physical arm constraints; Phase 2B supersedes the keyboard parked-hand behavior. Firing remains manual. New configurable default 8-degree half-angle, 8-unit range; +1 degree per permanent rank, cap 15. Toggle and rank use existing save keys. Added nearest-vs-aligned, inward/outward Y and symmetric 180 tests; both assemblies recompiled successfully. Computer-use connection unavailable in this session; interactive tests still need user run. The old health/damage scale was replaced in Phase 5; the old rarity/stat-bonus generator was replaced in Phase 6.
- Standalone Roslyn compilation of the entire Assembly-CSharp using existing Unity Bee references/defines succeeded (exit 0; wrote only temporary output). Unity batch regression attempt did not reach the test method: licensing IPC refused and WMI/system assertions in Logs/phase1-regression.log. Subsequent user-provided Editor Console confirmed all interactive regression checks passed; new schema v2 Editor capture parsed successfully. No Git status/commit/push verified; do not assume a clean tree.

## Set up on another computer

1. Before switching, close or save Unity changes. Use Git/GitHub Desktop to review the working tree, commit intended source/assets/settings/docs and push to the shared remote/branch. Include Unity .meta files for changed/new assets. Do not force overwrite work.
2. On the other computer, clone or pull the same repository/branch; check its commit and local changes before editing. If no remote is configured, arrange a repository transfer, including version-control history as desired.
3. Install Unity 6000.7.1f1 (see ProjectSettings/ProjectVersion.txt). Open the repository root using Unity Hub; let packages/assets import. Do not copy the generated Library, Temp, Logs or UserSettings directories as a substitute for version control.
4. Open Assets/Scenes/StartMenu.unity for normal play. Use Assets/Scenes/Standard.unity for the canonical arena, enter Assets/Scenes/TestingGround.unity from the hub, or use Assets/Scenes/TestAndDebug.unity in Editor for the fixed-seed 42 normal-run test scenario. TestAndDebug is not in the player build.
5. Bind the assistant workspace to the actual repository root on the new computer, then ask it to read these four files and continue with the next action.
6. Verify Unity Console and run a smoke test; inspect scene/prefab changes before committing.

The repository includes source, scenes, prefabs, art, Packages and ProjectSettings. Machine-local player preferences, progress, resolution/quality preferences and captures may not follow Git. Preserve relevant local save data separately if needed; do not copy secrets or blindly overwrite application settings.

## Essential project map

| Path | Purpose |
| --- | --- |
| Assets/Scripts/Player/PlayerController.cs | player movement, input, hand aiming, dash, health |
| Assets/Scripts/Combat/ | weapons, fire profiles, weapon loadout, rarity, projectiles, hit queries |
| Assets/Scripts/Enemies/ | enemy health, AI/steering, projectile attacks and charges |
| Assets/Scripts/Arena/ | procedural layout, terrain collision, navigation |
| Assets/Scripts/Progression/ | shared XP, pickups, upgrades, permanent gold progression |
| Assets/Scripts/Run/ | level controller/conductor, wave budgets, portals, Heaven shop, HUD, menus, performance capture and checks |
| Assets/Scripts/Visuals/ | player/weapon visuals, scarf, dash ghost |
| Assets/Prefabs/ | player, enemy and hazard prefabs |
| Assets/Scenes/ | StartMenu, Hub, Standard, TestingGround, TestAndDebug |
| Assets/ROADMAP.md | active work order and acceptance criteria |
| Assets/HANDOFF.md | this checkpoint |
| Assets/GAME_DESIGN.md | design rules |
| Assets/README.md | currently playable setup and controls |

## Phase 1 test procedure for future regression (initial gate passed)

1. Confirm compilation and open the Editor menu Project Hell > Performance > Run regression checks (PerformanceRegressionChecks.cs). It checks terrain sweeps/moves, spatial index lifecycle/order, projectile/pickup reuse.
2. Enter Play Mode in TestAndDebug (seed 42), or note the seed and reproduce settings in Standard. Record hardware, resolution, quality, editor/build, VSync, target FPS, player count, wave and load.
3. Press F4 to start capture, F8 to mark a fullscreen transition or specific event, F4 again to stop. Editor outputs a CSV and TXT metadata pair under Logs/PerformanceCaptures/; a player build uses Application.persistentDataPath/PerformanceCaptures/.
4. Run matched windowed/fullscreen and comparable load tests. Inspect main/render/GPU/present timings where available, frame intervals, GC, draw calls and gameplay markers. Asynchronous timing samples may not align with the same frame; nested markers overlap, so do not sum them.
5. This machine has a local capture pair: performance-20261221-121728-971.csv and .txt in Logs/PerformanceCaptures. Analyzed in PERFORMANCE_BASELINE.md: 8,945 frames, ~38 FPS pre-marker combat (low entity load), only 4.69 s after F8, so fullscreen comparison is inconclusive. Logs are ignored by Git; transfer the pair separately if needed, and capture new machine-specific baselines.
6. Record results, exact environment, any failures and next action here and on the roadmap. Initial gate passed; continue to Phase 2 aim assistance. Schedule matched stress tests in Phase 12/13.

## Design guardrails

- Original top-down manually aimed bullet heaven; two equipped weapons total, independent hand fire, starting weapon copies in both hands.
- One canonical randomized standard arena, separate repeatable debug scene. Preserve 100-wave progression, 10-wave sections, bosses every 20 waves, physical Heaven/Hell choice and 60-second weapon loot collection window. Planned Phase 11C replaces instant portal touch and single-player early continue with all-player hold-to-confirm gates; no timer-based bypass.
- Shared temporary XP/team level, personal run money, persistent gold; permanent leveling separate from run level.
- Do not confuse implemented prototype values with the planned 100-health, critical, stopping-power, knockback and stat-allowance overhaul.
- Couch co-op up to two is the working target; planned online co-op is four, currently placeholder.
- Exact design numbers and unresolved mechanics are listed in ROADMAP.md; do not invent final decisions as if user-approved.

## Session log

| Date | Work | Verification | Next |
| --- | --- | --- | --- |
| 2026-12-21 | Documented full roadmap, handoff, updated current-vs-planned design and README. Existing performance optimizations observed in code. | Documentation readback only; Unity tests not run; Git status unavailable. | Phase 1 regression checks and performance baseline. |
| 2026-12-21 | Phase 1: analyzed historical capture; added CSV schema v2 display-state columns to PerformanceCapture.cs and documented baseline. | Full C# Roslyn compile passed; Unity batch regression blocked by licensing/system access; interactive checks and matched captures not run. | In Unity, run regression checks and collect matched captures per PERFORMANCE_BASELINE.md. |
| 2026-12-21 | Reviewed new Editor capture and existing standalone release capture plus pasted Unity Console; documented 60 FPS early-wave release baseline and confirmed regression pass. | User-run interactive regression passed; schema v2 verified; matched high-load/release windowed comparisons remain unverified. | Phase 2 aim assistance; later stress-test release builds. |
| 2026-12-21 | Enabled player Frame Timing Stats; documented standalone release and development profiling workflows. | Verified project setting and prior release CSV/TXT/Player.log paths; new executable not yet built/tested. | Phase 2; verify next release capture timings. |
| 2026-12-21 | Implemented Phase 2 per-hand bounded aim assistance, persistent settings, permanent rank, turret held aim, stats and regression menu. | Editor and player Assembly-CSharp Roslyn compile exit 0 (14 pre-existing Editor analyzer warnings; 0 player warnings); interactive runtime not run. | Run new combat checks/manual input test, rebuild and continue Phase 3 hub. |
| 2026-12-21 | Added user-requested endless RNG upgrades, combat-only/dynamic crystal/kill-runner/totem missions, and all-player transition gates to roadmap Phase 11A-11C, game design and README. | Documentation only; no code changes or runtime tests. | Phase 2 playtest and Phase 3 hub remain next; implement additions in Phase 11, reusing the hub gate design where applicable. |
| 2026-12-21 | Strengthened Phase 2 aim-assist regression checks; extracted Forward aim and bounded upgrade-angle helpers used by PlayerController. | Editor/player C# compiled exit 0 (14 existing Editor warnings, 0 player warnings); Unity UI connection unavailable and runtime tests not run. | Run Project Hell > Combat > Run aim assistance regression checks and perform brief manual test. |
| 2026-12-21 | User clarified true per-arm auto aim; replaced halfway nudge with exact nearest-target direction, fixed input-defined Y/180 pattern, isolated torso from target headings, renamed settings/upgrade/HUD and extended tests. | Editor/player C# compile exit 0 (14 existing Editor warnings; 0 player warnings); runtime not run. | Run Project Hell > Combat > Run auto aim regression checks and verify arm-only aiming in Y and 180. |
| 2026-12-21 | User approved improved feel of revised per-arm auto aim. | Qualitative user playtest feedback; formal regression and exhaustive input/co-op tests not reported. | Phase 3 playable hub next; retain outstanding verification checks. |

| 2026-12-21 | Phase 3: added title-only Start, walkable hub, party/loadout/settings/gold stations, team-ready run gate, testing placeholder, and return-to-hub flow. | Editor/player Roslyn compile passed (16 Editor analyzer warnings; 0 player warnings); added hub regression menu, not run in Unity; Play Mode/build smoke test pending. | Test hub with solo and co-op, then Phase 4 testing area. |

| 2026-12-21 | Renamed visible game title HEAVENxHELL; added separate hub test gate and TestingGround scene, test-only weapon/enemy/health/effects/stat tools and reward isolation, plus Editor regression checks. | Editor/player C# compile passed; all 19 enemy prefab GUIDs present. Runtime checks pending; old Unity productName retained deliberately to preserve saved progress. | Test both gates and testing tools in Unity, then Phase 5 health and damage overhaul. |

| 2026-12-21 | User requested the same mouse/controller aiming scheme. Removed Forward mouse exemption; unified neutral forward convergence, input direction and turret arm constraints; refreshed mouse heading after camera movement; updated tests and controls. | Editor/player C# compile passed (16 Editor analyzer warnings, 0 player warnings); runtime verification still pending. | Playtest both devices (Forward/Y/180/turret), toggle and no target. Then Phase 5. |

| 2026-12-21 | Added user-requested +/-30 and +/-60 replacement aiming modes and enemy body collision/separation to roadmap, design, README and handoff. | Documentation only; no code changed. | Phase 2A next, then Phase 5; enemy collision at start of Phase 8. |

| 2026-12-21 | Implemented Phase 2A: 30/60 split modes, cycle, shared pattern labels and parity/cone regression checks. Phase 5: 100 HP scale, damage/health upgrades and shop heal, independent hit protection, per-weapon criticals across all hit paths and test meter; all relevant prefabs and docs updated. | Full Editor/player compilation passed; final regression checks and gameplay not yet run in Unity. | Test current combat defaults in TestingGround; then Phase 6 procedural generation. Enemy collision remains queued for Phase 8. |

| 2026-12-21 | Phase 2B: mouse/WASD turret hand swapping, cardinal retention and expanded per-hand auto aim; HUD, controls, stats, docs and regression checks updated. | Editor/player C# compile passed (16 Editor warnings, 0 player warnings); Unity regression and Play Mode checks pending. | Test new turret controls in TestingGround, then Phase 6. |

| 2026-12-21 | Added 15-degree split, five-pattern mouse/controller cycle, controls, HUD label, and expanded split targeting regression coverage; synchronized docs. | Editor/player C# compile passed (16 Editor warnings, 0 player warnings); Unity regression and Play Mode not run. | Test all five regular patterns and turret in TestingGround, then Phase 6. |

| 2026-12-21 | Phase 6 shared procedural weapon generation, weighted stat allowance/caps, runtime sources, test levels, stats, regression and docs. | Editor/player C# compile passed (16 Editor warnings, 0 player warnings); Unity regression/Play Mode not run. | Test generator and shop/mission rewards before Phase 7. |

| 2026-12-21 | Test room revision: persistent weapon generation level, all catalog types as physical drops, fixed/random rarity, replacement/clear ground stock, normal pickup and comparisons in test mode; updated HUD and regression checks. | Editor/player C# compilation passed (16 Editor warnings, 0 player warnings). Unity regression/Play Mode pending. | Test room spawn, level changes, Q/E and LB/RB pickup, reroll and cleanup; then Phase 7. |

| 2026-12-21 | Testing spawn revision: choose individual weapon type and rarity; successful spawn clears all other ground weapons and preserves equipped hands. Updated regressions for every type, failed rolls, replaced stock and swaps. | Editor and player compilation passed; Unity regression/Play Mode pending. | Verify individual spawns in TestingGround; then Phase 7. |

For each subsequent session add a row and update the checkpoint above with changed files, tests (including failures/not run), open decisions, new issues and the next actionable step. Keep ROADMAP.md, GAME_DESIGN.md and README.md synchronized in the same change. Include relevant documentation and .meta files in the next commit.
