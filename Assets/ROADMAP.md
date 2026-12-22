# HEAVENxHELL — Development Roadmap

Last updated: 2026-12-21 (America/Chicago)
Status: Phase 1 initial gate passed; Phase 2 per-arm auto aim implemented, C# compilation passed, and user reports improved gameplay feel; formal regression and full input/co-op checks remain pending. Phase 3 hub implemented in source and compiled; hub playtest is pending. Phase 4 hub-accessible testing area implemented in source; playtest pending. Phase 2A replacement split modes and Phase 5 health/damage overhaul implemented in source; runtime/balance checks pending. Phase 2B keyboard/mouse turret revision implemented in source; runtime checks pending. Phase 6 shared procedural weapon generation implemented and compiled; Unity regression and playtest pending. Phase 7 weapon comparisons is next; enemy-to-enemy collision remains queued at the start of Phase 8. High-load/matched-release validation deferred to Phases 12-13.

Read [HANDOFF.md](HANDOFF.md) first when resuming on another computer. [GAME_DESIGN.md](GAME_DESIGN.md) defines the game; [README.md](README.md) describes the currently playable prototype. This roadmap is the active implementation order and work tracker. Do not treat planned features as implemented.

Status conventions: **Pending**, **In progress**, **Implemented — unverified**, **Verified**, **Deferred**. A feature is not Verified until its acceptance checks have been run and recorded.

## 1. Performance regression testing — Verified for initial gate (stress tests deferred)

Existing source implementations (interactive regression checks passed):
- [x] Performance capture and regression-check tools.
- [x] Indexed terrain collision.
- [x] Enemy and projectile spatial index, including dodge candidate searches.
- [x] Bounded navigation route cache with reusable route storage.
- [x] Projectile, tracer and pickup reuse.
- [x] Run Editor menu Project Hell > Performance > Run regression checks (passed: 20,000 terrain sweeps/moves, spatial-index lifecycle/order, projectile/pickup reuse).
- [ ] Deferred to Phase 12/13: matched fixed-seed windowed/fullscreen, high enemy/projectile counts and solo/co-op comparison; early standalone and Editor captures analyzed.
- [x] Analyze existing capture and compile capture schema v2 (per-frame resolution, display mode, quality, VSync, FPS cap). See [PERFORMANCE_BASELINE.md](PERFORMANCE_BASELINE.md). Schema v2 verified in the new Editor capture.
- [x] Record available frame-time distribution, entity counts, resolution, seed and build/editor environment. Release build (2560 x 1600) held 60 FPS during 766 focused early-wave combat frames; release detailed timing/GC allocation counters unavailable.
- [x] Establish initial low-load release baseline and verify regression tests. Editor is not the player-facing performance acceptance environment. No measured optimization speedup or high-load guarantee. Matched release/high-load validation remains a Phase 12/13 task.

Target: stable 60 FPS (16.67 ms frame budget) at a supported resolution on the target laptop, near-zero recurring combat allocations where practical, no unintended gameplay changes. Missing or incomparable measurements must be labeled.

## 2. Per-arm auto aim and targeting — Implemented (runtime verification pending)

- [x] Mouse and controller Forward unified on user request: both input devices produce a directional heading and share the same nominal eight-unit convergence point; each hand independently aims directly at the nearest visible enemy within its own directional cone/range and may choose a different target. No prior mouse Forward exception. Auto aim disabled/no target retains shared nominal pattern.
- [x] Split nominal firing directions are input-relative; Phase 2A replaced +/-18 with +/-30 and +/-60 degrees; the user subsequently added +/-15 degrees. 180 (Front / Back) nominal directions are opposite. Both arms can independently shift inward or outward to aim directly at the nearest visible enemy in their own cone. With no valid target, keep their original pattern headings.
- [x] Auto aim changes only the arm/weapon/laser/shot directions, never player facing or torso/hip aim. Cone limits correction on both sides of the nominal arm heading, including outward corrections in 180 mode; never aim through walls. Actively aimed controller turret hands and the mouse-controlled turret hand retain existing arm constraints; released controller sticks retain direction. Phase 2B adds an independently targeted exact-cardinal keyboard hand. No automatic firing.
- [x] Add a persistent enable/disable setting and tunable assist strength.
- [x] Connect upgrade to existing permanent progression and settings to current start/pause menus (carry both into hub in Phase 3). Defaults: 8-degree search half-angle (16 degrees total), 8-unit range, exact direction to nearest eligible target, +1 degree per permanent rank (up to 5 ranks; 10/20/30/40/50 gold), overall angle capped at 15 degrees. Values are provisional and tunable.
- [x] Added Editor menu Project Hell > Combat > Run auto aim regression checks for targeting policy, mouse/controller direction and Forward convergence parity, upgrade scaling/caps, independent/shared targets, empty/inactive targets, zero angle/range, nearest-versus-aligned targets, symmetric 15/30/60/180 cones and walls; Editor/player C# standalone compilation passed (existing Editor lifecycle warnings, no errors).
- [x] User playtest feedback: revised direct per-arm auto aim feels much better.
- [ ] Run the new Editor regression checks and manually verify each mode, both hands/devices, held turret aim, walls, no target, multiple targets, disabled auto aim, permanent rank/persistence, and local co-op. Rebuild standalone to try the new source.

### 2A. Revised aiming patterns — Implemented (runtime verification pending)

- [x] Replace the existing Y/Split (+/-18 degree) mode with two modes: 30-degree split (left +30, right -30 degrees relative to input facing; 60 degrees total) and 60-degree split (left +60, right -60; 120 degrees total).
- [x] Add a 15-degree split (left +15, right -15 degrees from center; 30 degrees total).
- [x] Regular aiming cycle: Forward -> 15-degree split -> 30-degree split -> 60-degree split -> 180 Front/Back -> Forward. Retain separate turret mode and the same cycle/controls on mouse and controller.
- [x] All three splits use current independent nearest-visible-enemy auto aim within each arm cone; with auto aim off/no target, preserve exact nominal headings. Do not rotate torso/facing in response to targets or auto-fire.
- [x] Updated controls, HUD, stats, documentation and regression checks for cycle, nominal headings, device parity and both sides of cones; no old 18-degree Y option remains in source. Five-pattern revision Editor/player C# compile passed; runtime checks pending.
- [ ] Verify arm poses, aim lasers, manual firing, target acquisition and cycle order on both devices, including couch co-op and TestingGround.

### 2B. Keyboard/mouse turret roles (implemented; runtime verification pending)

- [x] Middle mouse button swaps mouse-controlled and WASD-controlled hands; right hand starts on mouse.
- [x] WASD selects world north/west/south/east, with no diagonal input. Retain last direction when released; preserve selected cardinal on each hand-role swap.
- [x] WASD hand independently searches the nearest visible enemy with a provisional 45-degree half-angle (90 total) and 12-unit range. Permanent upgrade adds one degree per rank, cap 60 degrees. Mouse hand keeps normal settings; global auto aim toggle and wall rejection still apply.
- [x] Preserve manual fire, stationary turret, controller dual-stick controls, and regular aiming patterns. Update HUD, controls, stats and regression checks. Editor/player C# compile passed (16 Editor analyzer warnings, 0 player warnings).
- [ ] In TestingGround, verify WASD direction selection/retention and swapping, independent mouse and keyboard shots, target acquisition at wider angle and range, wall blocking, no-target/disabled-auto-aim cardinal fallback, and controller behavior.

## 3. Title screen and walkable hub — Implemented (runtime verification pending)

- [x] Replace the title menu choices with a single Start option that enters a physical, walkable hub (Hub.unity, 23 x 15 grid, actual player prefab, fixed shared camera).
- [x] Physical stations for standard-run launch, permanent upgrades/gold spending, starting weapon selection, settings (including auto aim), and testing access. Phase 4 replaced the testing placeholder with a second all-player gate to TestingGround.
- [x] Preserve solo and two-player local setup; title Start input assigns P1, party station joins/removes P2, separate starting weapon per player. Online remains a placeholder.
- [x] Existing persistent upgrade/settings keys retained; safe hub has no enemies, combat simulation, XP, run money or gold rewards. Return to hub preserves roster and starting selections, not run-specific state.
- [x] Reusable TeamReadyGate: all connected roster members must occupy same 1.75-unit launch radius for 2 continuous seconds; any departure or missing player resets progress. Menu opening resets progress; full gate fires once. Values provisional. Phase 11C arena gates remain pending.
- [x] Added Project Hell > Hub > Run hub regression checks (gate/reset/solo/latch, floor and scene registration); Editor and player C# compile passed.
- [ ] Verify hub navigation, controls, all station menus, save persistence, both device combinations, partial gate entry, gate reset, run launch, restart/return and co-op in Unity. Run Editor checks; rebuild standalone.

## 4. Weapon and enemy test environment — Implemented (runtime verification pending)

- [x] TestingGround.unity included in player build; accessible via the hub testing gate with the same two-second all-player continuous hold as the standard run gate. Independent gates reject split-party occupancy.
- [x] Equip any catalog weapon independently into either hand of the player who opened Testing tools. Choose unrolled base, fixed rarity or random rarity at the room-wide simulated roll level. Phase 6 replaced prototype bonuses with the shared weighted generator. Inspect stats to verify rolls.
- [x] Spawn any enemy prefab (all 19 current enemy prefabs including boss and veterans, statically verified); stationary targets stay combat-targetable but cannot move or attack; fully active enemies run normal AI. Spawn 1, 5 or 20 at a time (128 active cap).
- [x] Existing fixed-seed Editor TestAndDebug scene retained; TestingGround is a separate 41 x 29 open arena (seed 42).
- [x] Clear enemies/effects, reset test room, restore/revive health, toggle test-only invulnerability, spawn groups, inspect stats, reset damage meter and show average DPS since reset, F3 HUD and F4/F8 capture. Equip changes clear existing projectiles/effects. Test damage counts applied damage rather than overkill.
- [x] Spawn a selected catalog weapon type as a labeled ground drop at room level, fixed or random rarity; every successful spawn removes all unequipped ground weapons, swaps use Q/E or LB/RB in test only, and clear ground stock is separate from enemy/effect cleanup. Expanded test-room regression checks for distinct weapon types, level, pickup, reroll and isolation. Editor/player C# compilation passed; runtime test pending.
- [x] Phase 6 testing-only persistent room weapon generation level selector (presets 1/10/25/50/100, +/-1 and +/-10, 1-1000), without modifying team XP. Actual temporary player upgrade setup remains pending Phase 11.
- [x] Separate testing conductor initialization bypasses normal waves/missions/loot/reward handler. Returning to hub or resetting preserves original starting choices/devices only; temporary test weapons, health, counters, enemies and effects are discarded. Visible title and documentation renamed HEAVENxHELL; legacy Unity productName/save folder retained to avoid resetting persistent preferences.
- [x] Added Project Hell > Testing > Run testing ground regression checks for scene references, all enemy prefabs, independent weapon copies, stationary targeting, layout and nonlethal test damage isolation. C# compile verified; Unity execution pending.
- [ ] Manually verify every weapon and enemy, both roles, death/restore, invulnerability, test kill gold/XP isolation, cleanup and menu/capture behavior, solo/co-op gates, return to hub and standalone build.

## 5. Health and damage overhaul — Implemented (runtime/balance verification pending)

- [x] Base player HP 100; +10 max HP and heal 10 per temporary HP rank, +10 max HP per existing permanent rank; HP clamps to zero/max. Saved ranks/gold retained.
- [x] Provisional scale: enemy prefab HP x10 (Chaser 30, Brute 160, Siegebreaker 1100), weapon prefab damage x10 (10 or 20 base), enemy charge/projectile/hazard damage x10 (10 or 20, non-damaging effects remain 0), contact damage 10 (serialized). Weapon, temporary and permanent damage upgrades +5 per rank. Heaven heals 30 HP for existing 4 money. Weapon power ratings, threat and currency unchanged.
- [x] Existing 0.7s post-hit protection formalized as serialized duration, independent of dash invulnerability and test-only override; ignored hits do not reset duration. HUD/status reports Hit protected.
- [x] Per-weapon configurable CriticalProfile (default 10% chance, 2x multiplier), independently rolled per actual enemy hit with separate arena-seeded RNG. Normal shots, hitscan, fragments, seeker, beam, aura, orbit and lightning jumps all route through common enemy damage resolver. Projectile profiles copied and reset on reuse; enemy attacks do not crit. Phase 6 now rolls weapon critical chance and multiplier; global critical upgrades remain undecided.
- [x] Existing fractional health bar scales to 100+; updated upgrade/weapon critical stats, healing price/amount, hit protection status, pause/results and testing critical meter. Added Editor Project Hell > Combat > Run damage regression checks (scale, math, prefab profiles, protection/dash/heal and actual nonlethal resolver hits).
- [ ] Verify contact, projectiles, hazards, simultaneous hits, invincibility expiry, dash interaction, critical/no-critical damage, death and healing.

## 6. Procedural weapon generation - Implemented (runtime/balance verification pending)

- [x] Shared serialized Assets/WeaponGenerationConfig.asset referenced by Standard, TestAndDebug and TestingGround LevelConductor components: base allowance 3 + per-weapon extra allowance (default 0) + 0.5 per temporary team level above 1, multiplied by rolled rarity, rounded up and capped at 120. No permanent level input. Generated weapon level reflects the generation level.
- [x] Common, Uncommon, Rare, Epic, Legendary, God Like, Unique: default probabilities 49/27/14/6/3/0.8/0.2 percent, allowance multipliers 1/1.3/1.7/2.2/2.9/3.6/4.5. Configurable and provisional; no exclusive Unique attributes specified yet.
- [x] Allocate compatible stat improvements with weighted RNG, integer point costs, stat caps, budget accounting and deterministic seeded rolls. Default weight damage 4, interval 3, range and each critical statistic 2, others 1; override per stat in the Inspector.
- [x] Roll actual damage, cooldown/tick interval, applicable range, projectile speed/count/spread/fragments, existing projectile slow, lightning jump radius/count, aura/orbit range, orbit speed/hit radius, critical chance/multiplier, magazine/reload and overheat capacity/recovery/cooling. Preserve firing mechanisms, no seeker travel range or inactive profile rolls.
- [x] Replace fixed ranked weapon bonuses with the weighted generator. Paid weapon levels use the same allocator (3 points per level by default, level x5 money); no charge if no stat changes. Store rarity, level, origin generation level, granted/spent allowance and mutated weapon instance throughout swaps.
- [x] Enemy drops, successful bonus objectives (XP plus one team weapon drop), lottery, featured stands and testing share the generator. Featured rolls use existing rarity minimum and max(team level, best equipped level + bonus); no guaranteed DPS advantage across weapon types. Starting hands remain unrolled copies. Testing can set a shared simulated level, spawn a selected catalog type on the ground with fixed/random rarity, replacing previous ground weapons, inspect and swap, or directly equip without changing team progression.
- [x] Expose roll points and generation level in stats and roll points in existing comparisons. Added Project Hell > Combat > Run weapon generation regression checks (weights, budget caps, all ten weapons, seeded repeatability, distinct rolls, active profiles, independent copies, swaps and upgrades). Editor/player C# compile passed (16 Editor warnings, 0 player warnings).
- [ ] Run regression checks and runtime test all weapons, overheat/magazine operation, level scaling, rarity balance, drop/re-equip persistence, objective reward and shop integration, local co-op. Tune provisional caps/weights and prices after playtest.
- [ ] Phase 8: add universal rollable stopping power and knockback once actual hit behavior is implemented; existing projectile slow is preserved. Phase 7: direction-aware comparison colors.

## 7. Weapon comparison and stat displays — Pending

- [ ] Compare the nearby ground weapon against each equipped hand independently.
- [ ] Green for better, red for worse, neutral for equal; lower-is-better stats (e.g. reload time/cooldown) use the correct comparison direction.
- [ ] Expose all relevant rolled stats, rarity, weapon level and special properties; handle non-comparable types without misleading colors.
- [ ] Preserve Q/E and LB/RB hand swaps, exactly two weapons, ground drop of the replaced weapon, and post-wave loot-only swaps.
- [ ] Integrate with shop stock, pause statistics and death recap; verify both inputs and local co-op.

## 8. Enemy collision, knockback and stopping power — Pending

- [ ] First implement enemy-to-enemy physical collision/separation: active enemy bodies cannot occupy the same position or stack directly on one another; use their gameplay collision radii, a local spatial-index neighbor query, wall-aware movement and bounded overlap resolution. Prevent spawn overlap and resolve crowding without tunneling, excessive jitter, body compression or enemies being pushed through walls. Do not collapse into an all-pairs scan. Include chasers, ranged enemies, dodgers, chargers, boss and stationary test targets (stationary targets stay fixed). Verify dense packs, corners/corridors, mixed radius enemies, charges, knockback, spawn/despawn and solo/co-op; profile large groups.
- [ ] Knockback physically displaces enemies in response to damage, with rollable strength and terrain-aware movement.
- [ ] Every attack/shot supports a universal rollable stopping power statistic that temporarily slows enemies; define semantics for sustained, chain, area and orbiting effects.
- [ ] Make resistance, duration, stacking and boss behavior configurable; exact tuning TBD.
- [ ] Avoid wall penetration, invalid positions, unintentional permanent stun/slow and broken steering/dodge/charge state.
- [ ] Test all weapon mechanisms, repeated hits, tight corridors, bosses and co-op.

## 9. Damage and hit feedback — Pending

- [ ] Floating damage numbers, distinctly presented critical hits, enemy hit shake and visible knockback.
- [ ] Player hit feedback and invincibility indication.
- [ ] Keep gameplay collision separate from cosmetic shake; pool frequently created effects.
- [ ] Verify clarity in crowded combat, accurate displayed damage and negligible allocation overhead.

## 10. Ranged damaging AOE enemy — Pending

- [ ] Add a ranged enemy that produces damaging area effects, distinct from Frostcaster's slowing field.
- [ ] Configurable damage, radius, duration and damage tick rate; clear readable attack/area visuals.
- [ ] Integrate threat cost, spawn eligibility, prefab catalog and testing area.
- [ ] Verify damage timing, player invincibility/dash rules, terrain interaction, clean despawn/arena transitions and co-op.

## 11. Progression, missions, team transitions and economy integration — Pending

- [ ] Permanent upgrades available through the hub (including auto-aim upgrades); retain separate temporary team/run level.
- [ ] Update player upgrades to new stats and integrate the revised Phase 11 missions/rewards with the shared Phase 6 generator. Current enemy drops, existing objective rewards, shop and weapon levels already use it.
- [ ] Heaven remains a walkable merchant room with healing, left/right weapon levels, repeated random weapon lottery with increasing cost reset each shop, and three generally superior pre-rolled weapon stands.
- [ ] Preserve cash for run purchases, gold for permanent upgrades, and XP for temporary player progression; ensure hub/testing does not break currency ownership.
- [ ] Preserve the 60-second loot collection window, physical Heaven/Hell portals, new seeded arenas, boss rounds 20/40/60/80/100, and run state on transitions. Replace instant touch and early-continue actions with the team-ready zone/gate system below; an expired loot timer must not bypass the team gate.
- [ ] Update settings, HUD, comparisons, pause stats and death recap; verify persistence, transitions and co-op.


### 11A. Endless randomized in-run player upgrades — Pending

- [ ] Remove the current finite per-stat run rank cap / exhaustion of the player upgrade pool. Every eligible XP level-up throughout a run must continue offering meaningful repeatable player upgrades, including very high levels; do not confuse this with permanent gold upgrades or infinite waves.
- [ ] Randomize both the offered upgrade types and the strength of each offered upgrade (not just randomly selecting fixed-value choices). Use weighted rolls so stronger-than-normal level-ups are possible; exact rarity/quality tiers, roll probabilities, magnitude ranges and scaling are TBD.
- [ ] Show the actual rolled value before selection. Apply the selected result once, retaining individual player ownership and accumulation through arena/shop transitions; reset temporary upgrades on a new run.
- [ ] Preserve shared XP/team levels, individual offers, queued level-ups and the existing pause/selection flow; avoid an empty offer pool or invalid values at high levels. Tune scaling/balance separately.
- [ ] Test repeated picks of the same stat well past the previous cap, a range of upgrade strengths, high levels, multiple queued level-ups and couch co-op.

### 11B. Combat-only bonus missions and revised mission types — Pending

- [ ] Mission scheduling must permit new missions only during active round combat. Do not spawn or announce new missions during inter-round loot breaks, portal/shop transitions, the Heaven shop, pre-wave/ready gates, level-up/paused play, or results. Do not let transition time accumulate a backlog that spawns immediately outside combat.
- [ ] Define whether an unfinished mission pauses/resumes or expires at a wave boundary; in either case keep active mission displays/objects from appearing during transitions, clean up on arena change and avoid timer depletion during non-combat.
- [ ] Crystal collection mission: continuously spawn a large number of crystals incrementally at distributed, reachable locations across the entire map, not one static batch near a player. Individual uncollected crystals expire/disappear and replacements keep appearing throughout the active mission. Use configurable spawn rate, active count, lifetime and collection target; maintain a fair supply, avoid walls/invalid areas, and pool/reuse crystal visuals as appropriate.
- [ ] Chase mission: the small fleeing runner must be defeated with weapon damage, not tagged by contact. Give the runner targetable combat health, fleeing AI, hit/collision eligibility and a clear objective marker. Merely getting close does not complete the mission. Award completion exactly once when the runner dies.
- [ ] New totem mission: spawn a visible totem and capture radius at a valid reachable location. All participating players must be inside that one radius simultaneously to advance a shared hold timer/bar. If any required player leaves, immediately pause the timer, retaining accrued progress; resume only once everyone is inside. Complete and award once when full.
- [ ] Retain existing kill-enemies mission unless deliberately changed. All mission types remain bonus objectives, separate from normal wave completion.
- [ ] Test mission scheduler with loot, shops, upgrades, portals, pause, new wave and results; crystal expiry/replenishment/collection, runner damage vs touch, totem occupancy in solo and co-op, objective reward once and cleanup. Define eliminated/disconnected player eligibility before implementing team objectives.

### 11C. Team-ready transitions and accidental-continue prevention — Pending

- [ ] Introduce a reusable physical ready zone/gate/portal radius with shared progress bar; transition may occur only after ALL required players are simultaneously inside and the bar is full. One player's touch, stray overlap, or button press must not transition the team.
- [ ] Apply to entering Heaven, choosing Hell, exiting Heaven/returning to the next arena, and starting each new round. Reuse the TeamReadyGate introduced for the hub; the hub launch is implemented, while the arena transitions remain pending.
- [ ] Show visible radius and fill progress. Advance progress only while all required players occupy the SAME destination; never combine one player in Heaven with another in Hell. If anybody exits before completion, stop progress immediately; exact pause vs reset rule for gates remains TBD (recommend reset for deliberate continuous confirmation).
- [ ] Replace one-player portal trigger and one-button early continue with this mechanic, including solo (one required player). Preserve tactical loot break, but do not force the next round solely because the loot-break countdown expired. Integrate countdown/ready feedback and retain existing round/section progression.
- [ ] Ensure transition fires once, clears progress on phase/destination changes, preserves intended team state and handles eliminated/disconnected players without softlock; required roster policy TBD, not silently decided.
- [ ] Test solo and co-op: partial entry, mixed portals, stepping out, repeated entry, complete bar, loot expiry, Heaven exit, Hell path, next round and no duplicate transitions.

## 12. Remaining performance optimizations — Pending

- [ ] Profile repeated enemy visibility checks, waypoint generation and route rebuilds; cache/stagger updates only where evidence warrants it and preserve responsive AI.
- [ ] Pool enemies, enemy projectiles, seeking projectiles, slow fields, damaging AOE, dash ghosts, damage numbers and other transient effects as appropriate. Reset all gameplay/visual state on reuse.
- [ ] Investigate fullscreen versus windowed GPU/render/present timings, resolution, sprite batches, transparency and overdraw. Frame Timing Stats now enabled for subsequent release builds; verify actual timing counters after rebuild and compare with prior baseline.
- [ ] Reduce HUD/UI redraw work and temporary allocations.
- [ ] Re-run regression/performance checks after each major change, with comparable scenes and loads. Prioritize standalone release for player-facing FPS; use Editor/development profiling for diagnosis. Complete deferred Phase 1 matched resolution/seed, high-load and local co-op captures.
- [ ] Conditional only: centralize simulation, Jobs/Burst, or other data-oriented changes if profiling justifies them; no full ECS migration by default.

## 13. Comprehensive balancing and playtesting — Pending

- [ ] Tune player survivability, enemy health/damage, criticals, knockback, stopping power, weapon stats/weights/rarities and allowance growth.
- [ ] Tune temporary and permanent progression, Heaven shop prices/stock, threat budgets, enemy variants, bosses and waves 1–100.
- [ ] Playtest every weapon and aiming pattern in solo and couch co-op, both input devices; validate rewards, portal paths, wave completion, win/loss and restart.
- [ ] Test performance with high counts and fullscreen, and record remaining limitations.

## Decisions before implementation of affected phases

- Balance-test the implemented weapon allowance formula, distribution algorithm and rarity probabilities/multipliers; guaranteed rarity attributes remain undecided.
- Critical stats: global upgrades as well as weapon rolls, or weapon-only.
- Player post-hit invincibility duration, detailed damage/health/healing scale, and knockback/stopping resistance, stacking, and boss behavior.
- Permanent progression costs and curves; hub layout and co-op interactions; final new enemy tuning.
- Rolled player-upgrade strength tiers/probabilities/magnitude/scaling; mission expiry vs pause across round boundaries; crystal target/spawn cadence/maximum active count/lifetime; runner health and reward; totem radius and hold time; gate hold time and pause vs reset; eligible all-player roster rules for eliminated/disconnected slots. Preserve the user requirements above while resolving these values. Suggested debug controls and exact performance test workload remain open.

## Beyond this batch

Planned four-player online co-op remains an existing future milestone, not an implemented capability. No networking rewrite, additional selectable standard arenas or broad architectural rewrite is part of the immediate roadmap.

## Update procedure

After each work session, update this roadmap's checkboxes/status and any decided values; update GAME_DESIGN.md for changed rules, README.md for current setup/controls/features, and HANDOFF.md with completed work, exact verification, known issues and next action. Record source/prefab/scene changes and any failures. Do not mark a phase done just because code exists.
