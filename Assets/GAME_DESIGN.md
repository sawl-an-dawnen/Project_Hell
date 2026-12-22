# HEAVENxHELL Game Design Document

**Status** - Prototype design. Project Hell is a top-down 2D bullet heaven with up to two players in couch co-op and up to four in planned online co-op. The prototype uses colored player markers, square enemies, and simple weapon and pickup effects. The rules below are working playtest defaults.

**Documentation checkpoint: 2026-12-21.** The sections describing the prototype below describe the current implementation, not the upcoming replacements. The current development sequence is [ROADMAP.md](ROADMAP.md); the machine-transfer checkpoint is [HANDOFF.md](HANDOFF.md). Where a planned change below supersedes a prototype rule, keep the current behavior until that phase is implemented and tested.

## Approved next design direction (status tracked in roadmap)

- **Auto aim (implemented in source; runtime verification pending):** Forward, 15-degree split, 30-degree split, 60-degree split, 180/Front-Back and actively aimed turret hands on both mouse and controller independently aim directly at the nearest visible target within their individual cones. Both devices share regular directional patterns and neutral Forward convergence. Keyboard/mouse turret has separate mouse and cardinal-hand roles; controller turret uses dual sticks. Correction pivots arms only, never player facing/torso. No automatic fire. Persistent toggle and upgrade widen the cone; available in the hub.
- **Hub (implemented in source; runtime verification pending):** title screen has only Start, leading to a safe walkable hub with a standard-run team gate and physical party, permanent upgrades, settings, starting weapon and testing stations. The testing gate leads to a separate test environment that supports all catalog guns and enemy prefabs, as stationary target or fully active.
- **Health and damage (implemented in source; tuning/runtime checks pending):** base 100 HP, scaled weapons, enemies and hazards, 0.7 seconds post-hit protection independent of dash, heal 30 HP for 4 money; configurable weapon criticals default 10%/2x.
- **Weapons:** use a base allowance scaled by temporary player/team level and randomly rolled rarity. Higher rarity increases allowance. Allocate points with weighted random choices over applicable stats, including rollable attack power, rate, magazine size, cooldown, projectile characteristics, criticals, knockback, stopping power, lightning hops, radius and tick rate. Preserve weapon-specific fire profiles, exact two-hand inventory, and stored weapon stats.
- **Comparison:** compare dropped weapon against both hands; green better, red worse, neutral equal, with correct direction for stats like cooldown/reload.
- **Hit behavior:** physical enemy knockback respecting terrain, universal rolled stopping power (temporary enemy slowdown), damage numbers, distinctive critical feedback, enemy shake, and player hit/invincibility feedback.
- **Enemies:** add ranged damaging AOE enemy, visually and mechanically distinct from Frostcaster's slowing field.
- **Integration:** update gold/permanent progression, XP/run levels, drops, Heaven lottery/three featured stands, upgrades, HUD, pause/death stats and tests. Preserve the existing arena/wave/portal structure and local co-op, except instant transition triggers will be replaced by team-ready gates.
- **Performance:** verify existing optimizations before further changes; continue navigation, pooling, rendering and HUD work based on captures. Use the hub/debug area to test features and balance the complete game.

Phase 6 implements provisional stat formulas and rarity weights; final balance and guaranteed rarity attributes remain open, as do critical global-upgrade policy, invincibility tuning, boss resistance and new enemy tuning. See the roadmap for full requirements and acceptance checks.


### Additional approved run changes (planned, not implemented)

**Endless rolled player upgrades.** During a run, XP level-ups must always be able to offer further repeatable player-stat upgrades, without the existing finite player rank cap exhausting the available pool. Randomness applies not only to the offered stat types but to each offer's strength, with a chance to roll better-than-normal upgrades. Show the actual rolled value before the player chooses; individual upgrades accumulate for the run, stay with that player through shops/arenas, and reset for a new run. Permanent gold upgrades remain a separate system. This is not a change to the 100-wave limit.

**Combat-only missions.** New bonus objectives may appear only while a round is actively fighting. No mission spawns, announcements or visible mission activity during inter-round loot/transition periods, portal/shop visits, preparation, paused level-up screens or results. Decide whether unfinished missions are suspended or expire between rounds; prevent mission time progressing during transitions and clean up on arena changes.

- **Crystal collection:** a large number of crystals continually spawn in increments at distributed reachable locations throughout the map; each uncollected crystal disappears after its lifetime and new crystals keep arriving. Replace the current one-time 30 nearby crystal batch with a dynamic collect-count objective. Tune count, cadence, lifetime and required collection total.
- **Chase:** defeat the fleeing runner with weapon damage. Touching or approaching it must not count as completion. Give it health, targetability and fleeing behavior; reward only when killed.
- **Totem:** all participating players must occupy the same totem radius simultaneously. A shared timer/bar progresses only with everyone inside; if any required player leaves, the timer pauses without losing progress. Resume only when everyone is back, and complete once the bar fills. Solo requires that one player inside.
- Keep the existing enemy-kill bonus mission unless revised separately. Mission rewards remain part of run progression, independent of normal round completion.

**All-player transition gates.** Entering Heaven, choosing Hell, exiting Heaven and starting the next round require all participating players to stand inside the same gate/portal/ready zone simultaneously while a visible progress bar fills. Touching alone is never sufficient, neither is a single player's button press. The progress stops if any required player leaves; the exact gate reset-versus-pause behavior is not yet decided (unlike the totem, which explicitly retains progress). Different destination portals cannot combine occupancy. The 60-second loot window may remain, but expiration cannot auto-start the next round without all-player gate confirmation. Solo uses one player. Transition once on a full bar and preserve run state across sections. Handle death/disconnection explicitly without trapping the team; exact eligible-roster policy TBD. The hub standard-run and testing gates each use a provisional 2-second continuous hold and 1.75-unit radius; leaving resets progress, and split occupancy never combines across destinations. Arena transitions remain pending Phase 11C.

Exact upgrade roll weights and strength ranges, crystal numbers, runner health, totem/gate sizes and timers, unfinished-mission handling, and required-roster policy remain open; see roadmap 11A-11C.

## First playable run (current prototype)

The starting player has 100 base health, a base movement speed of 5 units per second, and Ember Bolt at 10 damage per projectile. Provisional health/damage scale: existing enemy health and damaging attack/weapon values multiplied by ten (Chaser 30 HP, Brute 160, Siegebreaker 1100; contact 10; default weapon hit 10 or 20). Temporary and permanent max-health ranks add 10 HP (temporary rank also heals 10); weapon damage ranks and temporary/permanent damage bonuses add 5 each. Heaven restores 30 HP for 4 money, capped at max. The post-hit protection duration is 0.7 seconds, configurable and separate from dash protection; blocked hits do not extend it. Hitscan, each projectile/fragment, each chain jump, each beam/area/orbit victim and seeker hit roll a per-weapon critical independently (default 10% chance, 2x damage; rounded to integer, scaled damage capped to integer range). Enemy attacks do not crit. Critical stats are copied with each weapon, displayed in comparisons and stats, and are rollable through Phase 6. No change to threat, weapon power rating, money or gold cost. All balance values except requested 100 base HP are provisional. The current progression loop resets at the start of each run. Persistent gold-funded global upgrades are available separately from the temporary team level earned during play; they are purchased at the hub upgrades station.

Up to four players enter the same generated arena. Each player moves, aims, fires, and dashes independently. Square enemies chase the nearest living player and deal contact damage. Defeated enemies drop XP. The team levels up together, and each living player picks their own upgrades.

The team wins by clearing Wave 100 with at least one player alive. The run ends in defeat when everyone is eliminated. Eliminated players spectate until the next run.

| System | Prototype rule |
| --- | --- |
| Movement | Two-axis input with normalized diagonal speed, acceleration, and braking. Players carry momentum when releasing movement or changing direction. Wall collisions remove motion into the wall and allow sliding along it. Local play supports keyboard and mouse, one gamepad for solo, or a keyboard and mouse plus a gamepad or two gamepads for couch co-op. |
| Camera | Lerp toward the solo player and widen the view for the longest-range weapon currently equipped. In couch co-op, use the greatest equipped range among living players and widen further to fit both as they spread out. For online co-op, each client should follow its own player. |
| Enemies | Chasers and Brutes pursue directly, and Interceptors aim slightly ahead of a moving player. Dodgers sidestep approaching projectiles when their dodge is ready and terrain allows it. Ranged enemies maintain distance and use slow aimed shots, predictive lead, turn-limited homing, or moving slow circles. Frostcaster circles slow players from launch and dissipate when their centers reach a wall. Instant rays still hit Dodgers normally. |
| Weapons | Ember Bolt is the default right-hand weapon. It launches a projectile from the right arm's pivot in the aim direction. The projectile expires at its range limit or stops at the first enemy or wall. Cinder Ring is a planned unlockable, manually triggered pulse around its owner. |
| XP and upgrades | XP drops move toward the closest active player within pickup range and accelerate as they get closer. Walls block attraction. Each pickup adds XP to the shared pool once. A level-up pauses the run and offers up to three distinct eligible upgrades to each living player. Each player gets one choice. Resume after everyone picks or a 15-second selection window expires. On timeout, apply the first eligible option. |
| Progression | Team XP grants player stat choices. Enemies roll separately for run money, persistent gold, and weapons as well as XP. A weapon rolls its own rank and type-specific stat bonuses. Money buys weapon levels, new weapons, and healing in Heaven. Gold buys permanent stats through the main menu. |
| HUD | Show the current wave out of 100, remaining spawn threat, and active enemies at the top. Put team level and an XP bar directly below player health. In solo play, place weapons in their respective bottom corners. In couch co-op, group health, dash readiness, and hands by player color. Screen-edge arrows point toward active objectives outside the shared viewport. |

Pause and results share a recap of team progress, player stats, earned level upgrades, and every owned weapon's effective stats and applied ranks. Tracer Round locks onto the nearest enemy, routes around walls, and retargets if that enemy is defeated. The round has no travel-range limit while a target is available.

## Character controls

In regular combat, F or controller B (East) cycles Forward, 15° Split, 30° Split, 60° Split, and 180° Front / Back. Split modes aim each hand 15°, 30° or 60° to either side, respectively. Front / Back aims the right hand forward and the left hand backward. The torso keeps each arm on its own side, and the legs backpedal when travel points behind the torso. Each hand still fires from its own arm pivot, and both hands project aim lasers along their shot directions until the first enemy or wall.

Forward mode computes a separate shot direction from each arm pivot. Both inputs define a facing direction: mouse displacement from the player after camera movement, or right stick (last valid direction when neutral). Both converge on the same neutral aim point eight units ahead regardless of cursor distance or stick magnitude; each hand independently selects the nearest visible enemy by distance from its own pivot within its own auto-aim cone and range. With auto aim disabled or no valid target, both retain the nominal direction to that neutral point, rather than forcing mouse shots through the exact cursor position. Both can target the same enemy if it is the best match, or different enemies when appropriate. No target leaves intentional aim unchanged.

15-degree split, 30-degree split, 60-degree split and 180 (Front / Back) on either device, plus actively aimed turret hands, use per-arm auto aim. Split nominal arm headings are fixed at +/-15, +/-30 or +/-60 degrees from player input; 180 nominal headings are opposite. Each arm points directly at the nearest visible enemy within its own cone, measured from its own shoulder pivot. The cone permits inward and outward movement, including both sides of the 180 arm heading; no target leaves the manual pattern intact. Default search half-angle is 8 degrees (16 total), range 8 units; walls reject blocked targets. Auto aim never feeds back into player facing, torso or hip direction; arm/weapon art, laser and shot share the final arm heading. Fire remains manual. Released controller turret sticks retain the last effective shot heading while torso continues to use raw user aim. The keyboard turret cardinal hand continuously retargets around its retained cardinal direction. All values are provisional. Persistent Settings > Auto aim defaults On and applies equally to both devices in every aiming mode. Permanent Auto aim cone upgrades add one degree per rank, up to five ranks (10/20/30/40/50 gold); half-angle capped at 15 degrees. Existing settings and upgrade saves are retained; the hub stations and pause settings expose these.

**Aiming-pattern refinement (Phase 2A implemented, runtime checks pending):** the original 18-degree Y/Split pattern is replaced by 30-degree split (arms at +30/-30 degrees from input facing, 60-degree total separation) and 60-degree split (+60/-60, 120-degree total separation). A 15-degree split (+15/-15, 30-degree total separation) was subsequently added. Regular cycle on both devices: Forward, 15-degree split, 30-degree split, 60-degree split, 180 Front/Back. All three split patterns keep the same independent per-arm auto aim, no-target nominal heading, and manual firing. Turret remains a separate mode.

T or right-stick click toggles turret mode. The player plants in place and keeps the usual fire controls. On controller each stick independently aims its corresponding arm. On keyboard and mouse, the right hand initially tracks the cursor. The left hand initially uses WASD: W north, A west, S south, D east, in world coordinates. A new key press changes the cardinal direction; releasing all keys retains the last direction. Middle click swaps mouse and WASD roles, preserving the selected cardinal. The WASD hand searches a provisional 45-degree half-angle (90 total), 12-unit radius, versus the normal 8-degree half-angle and 8-unit radius for the mouse hand. Both target the nearest visible enemy independently and obey the global auto aim toggle; the cardinal hand uses its exact cardinal when auto aim is off or no enemy is eligible. The existing permanent cone upgrade adds one degree per rank, with a separate 60-degree cap for the WASD hand. No automatic fire. Movement and dash resume on exit. The pause menu includes a controls page for each input device.

The player uses six sprite renderers. The body draws above the legs, the arms draw above the body, and the head draws above the arms. Each leg switches between its forward and back poses, with opposite poses on the two legs. Backpedaling reverses the stepping cycle while the legs face away from the direction of travel. The player upper body follows aim with a 180-degree total twist arc relative to the hips. Shoulders rotate with the torso, and each arm has a limited arc around its shoulder. In turret mode the player stays in place, and the hips pivot as needed to let the torso follow the shared direction of both arms. Body art rotation is independent of gameplay collision.

| Action | Controller | Keyboard and mouse |
| --- | --- | --- |
| Move | Left stick | WASD |
| Aim | Right stick | Mouse cursor |
| Fire left hand | Left trigger | Right click |
| Fire right hand | Right trigger | Left click |
| Swap left hand near weapon | LB | Q |
| Swap right hand near weapon | RB | E |
| Dash | A (south face button) | Space |

Aim sets facing independently of movement; each hand uses its own shot direction according to the selected firing pattern or turret mode. Retain the last valid aim direction when the right stick is in its dead zone or the cursor is directly over the player. Initialize facing at spawn so a stationary dash works before the first aim input.

### Weapon inventory and hand cycling

- Each player owns exactly two weapons, one equipped in each hand; the chosen starting weapon is copied into both hands.
- Start with an independent copy of the chosen weapon in each hand. The two hands are the entire inventory. When a ground weapon is in reach, show both equipped weapons beside the ground weapon stats. Q or LB swaps the left hand, and E or RB swaps the right hand. The swapped-out weapon stays on the ground.
- Each weapon has its own cooldown, which persists when dropped. Holding a fire button repeats at the equipped weapon's current fire rate. Both hands can fire independently at the same time.

### Dash

On dash press, sample the current movement direction. With movement input above its dead zone, dash along that direction even when aiming elsewhere. Otherwise dash along the player's facing. During the dash, side input gradually bends the heading up to 22 degrees from the launch direction. Letting go of side input steers back toward the launch heading. A completed dash carries some momentum into walking, and a wall impact stops the dash.

The player has invulnerability frames during the dash. Arena walls and obstacles stop the dash. Start with a cooldown and keep distance, duration, cooldown, and the invulnerability window tunable. Try lateral escapes while aiming at enemies, stationary dashes with a released aim stick, diagonal movement, and dash timing against a charging square. Test contact on the first and last dash frames and at a wall.

## Run control and system ownership

The current Unity prototype uses `LevelController` to wire the scene, `MapGenerationController` to build the arena, and `LevelConductor` to schedule encounters and timed objectives. `PlayerController` lives on the player prefab. Weapons implement `IWeapon` and receive a fire context from the equipped hand.

Each wave gets its own fixed threat budget, configured on the Level Conductor. Wave 1 is all Chasers. Waves 2 and 3 reserve one light special when it fits, introduced after two Chasers. Chasers start with 3 health and cost 2 threat. Enemy prefab threat is both the minimum tier for eligibility and the cost of spawning that enemy. Threat tiers rise with the wave number. A successful spawn spends threat once. Blocked spawn points and the active enemy cap delay spawning. The conductor can spend part of a budget on an elite or use it on several smaller enemies. Stronger loadouts can favor elites without increasing the budget. When all threat is spent and all spawned enemies are defeated, a 60-second loot break lets players collect loot and compare or swap ground weapons. Ground weapon swaps are available only during the break. The team can continue early with the on-screen button, N, or View / Select. The action stays paused through queued level-ups and rewards. A shared Settings menu in the main menu and pause menu offers an optional three-second countdown after the last choice. The setting defaults to Off and is saved locally. The run ends when the final wave is cleared. Shared XP levels remain separate from wave progression, and timed objectives still award bonus XP.

At each arena boundary, including after the round 20 boss, two physical portals open once every enemy in the round is defeated. Heaven leads to a walkable room where a merchant sells healing and left- or right-hand weapon levels at physical stands. The repeatable lottery drops a random weapon on the shop floor and raises its price with each successful roll. Its starting price resets with each new Heaven visit. Three featured stands each sell a pre-rolled weapon, using the active team's equipped weapons as their rarity and level baseline. The shop exit portal leads to the next seeded arena. Hell leads directly there and doubles the next arena rewards. One active player stepping through a portal takes the whole team. Round progress, player stats, currencies, and equipped weapons persist. Uncollected loot and combat effects from the previous area are cleared.

Spawn a boss at the start of rounds 20, 40, 60, 80, and 100. The first prototype boss, Siegebreaker, reserves about 60% of its wave's threat, with a minimum boss cost of 20 and a separate budget for supporting enemies. The boss and all supporting enemies must be defeated to clear that wave. Chargers and Siegebreaker lock their direction, display the charge lane, then dash and recover. A wall ends the charge early.

Use a run controller to coordinate state, a spawn director to manage pressure, and separate systems to resolve gameplay. The director makes one adaptive decision in the first version. It uses elapsed time and living player count to decide how quickly to add enemies up to an active enemy cap. Four players should face more pressure than one, and the remaining players should face fewer new spawns after a teammate goes down. Existing enemies stay in play.

| System | Owns |
| --- | --- |
| Run controller | Seed, roster, wave completion, and transitions from Setup to Playing, Upgrade Selection, and Results. Starts a fresh session on restart. |
| Player systems | Input, movement, aim and facing, dash, health, and per-hand loadout for each player slot. An eliminated slot stops moving, firing, collecting XP, and receiving offers. |
| Arena generator | Arena bounds, floor and wall cells, player starts, and enemy spawn candidates. Produces a layout from a seed and settings. |
| Spawn director | Spawn budget, pacing curve, active enemy cap, and spawn placement using the layout, live roster, and current enemy count. Skips a spawn when no valid candidate exists. |
| Combat | Resolves fire input using the equipped weapon and aim direction. Owns weapon cooldowns, hits, damage, enemy defeat, and XP drops. Each enemy defeat can produce one drop. |
| Progression | Pickup claims, shared XP thresholds, per-player offers, upgrade eligibility, and application. The upgrade UI submits choices for its assigned player slot. |

On setup, generate and validate the arena before placing players and enabling spawns. During play, pickups feed progression and progression signals the controller when an upgrade round is ready. Process each simulation step before changing phases. If the whole team dies on the same step that the final enemy falls, resolve defeat first. Resolve either run-ending outcome before offering upgrades.

During upgrade selection, pause movement, combat, spawns, and objective timers. Keep the choice UI and its timeout on unscaled time. Apply each selection once. XP that crosses multiple thresholds queues one round per level, with fresh offers generated after the previous round applies. Restart clears the old run state, including queued rounds and combat entities. Offer a same-seed restart for debugging and a fresh seed for variety.

Keep weapon and upgrade definitions in shared Unity assets and store mutable stats on each player's runtime state.

## Multiplayer development

The title screen only offers Start. The confirming device becomes Player 1 in the hub. The hub party station lets a second player join with an unused gamepad or unclaimed keyboard, or removes P2 before launching. Each player selects their own starting weapon at the loadout station; both hands receive copies in the run. Online Multiplayer remains a disabled friend invite placeholder. Hub movement uses WASD or left stick; G/A interacts with stations; Escape/Start opens the title-return menu. Hub station menus stop team movement. Hub combat, dash and turret mode are disabled; the testing ground supports all normal combat inputs without persistent rewards.

Finish one playable progression loop in solo and two-player couch co-op. Before adding a broad upgrade catalog, try a small host-and-client run that synchronizes the arena, movement, shooting, enemy damage, shared XP, and one upgrade choice. Expand that test to four online players before building lobby and matchmaking features.

Use a host-authoritative run as the starting design. Clients send player input and upgrade selections. The host owns the arena layout, encounter pacing, damage, XP awards, and level-up timing. Each client follows its own player and presents that player's choices. Decide how online upgrade screens affect combat and the run clock when designing the first progression loop.

**Planned enemy body collision (Phase 8):** enemies physically collide with one another using their body collision radii so they cannot stand directly on top of each other. Crowd movement respects walls and other enemy bodies, including charges and knockback; stationary test targets remain stationary. Use spatial-index neighbors and bounded separation, with dense-crowd and corridor testing. Current prototype does not yet enforce enemy-to-enemy collision.

## Procedural arena generation

Bonus objectives rotate between collecting objective crystals, tagging a runner that alternates sprints with recovery, and defeating a group of enemies.

StartMenu is the entry point, Hub is the safe staging scene, and Standard is the only normal arena. A visible gate requires all current hub players to remain inside its radius for two seconds to launch; partial occupancy, disconnect or departure resets the fill. Restart starts a fresh run with the same starting selections; Return to hub discards temporary run state while retaining party and starting weapons.

**Testing ground:** accessible from the hub via its own team-ready gate. This dedicated open 41 x 29 room uses real weapons and enemies, with no waves, bonus objectives, automatic enemy drops, gold, XP or run progress. Manual test weapon drops are supported. F2/Esc/Start opens the tools menu; the initiating player selects either hand, base or rarity-rolled weapon, any enemy prefab and stationary/active behavior, and spawn count (1/5/20, 128 active cap). Stationary enemies keep original health and remain targetable/damageable, but do not steer, charge or fire. Restore team health revives eliminated players; invulnerability is optional and only affects testing. The damage meter measures applied damage and active average DPS since reset, including idle time, not theoretical weapon DPS. Return to hub retains only original starting selections and current devices. Phase 6 adds a room-wide simulated weapon generation level (default 1, presets 1/10/25/50/100, +/-1 and +/-10 adjustments, bounded 1-1000). It remains selected until the room resets or exits. Spawn weapon prompts for one specific catalog type and fixed or random rarity at the selected level. Each successful spawn removes every previous ground weapon, including swapped-out weapons, without changing equipped weapons; failed spawns preserve ground stock. The new drop is placed on open floor near the initiating player, avoiding players/enemies, labeled with weapon/rarity/level, and uses normal comparisons and Q/E or LB/RB swaps without a loot break. Clear ground weapons removes uncollected stock only. Direct equip remains available and uses the shared level for rolled weapons, or level 1 for unrolled base. Actual temporary player progression controls remain pending Phase 11. The separate Editor-only TestAndDebug seeded normal run remains unchanged. The standard arena starts from a fresh random seed each run. Section portals generate fresh layouts during that run, and the HUD shows the current seed. TestAndDebug is an Editor-only copy of the arena setup with a fixed starting seed of 42 for repeatable testing.

Generate once per run on a 41×29 grid. Keep the four starts in a central open room. Vary the dimensions and positions of outer rooms and sometimes omit corner rooms. Carve a network of three-cell-wide corridors with randomized bends, connect every room to the network, and occasionally add links to create alternate routes. Place solid islands only where a ring of walkable floor remains around them. Enemies route on the same grid that defines walls and weapon line of sight.

Use a separate random stream to place floor hazards. The first set includes damaging lava, slow zones, and a conveyor that applies velocity even while stationary. The generation rules keep hazards out of the start room, corridors, and enemy spawn candidates. Hazards affect players during normal movement. Dashes bypass their effects. During play, spawn on clear candidates away from all living players. Spawn warnings remain planned.

Expose the layout seed in the results screen. With the same generator settings, the same seed should reproduce the layout and spawn candidates. Use separate random streams for arena generation and upgrade offers so changing the upgrade pool leaves the arena layout reproducible.

## Original prototype milestones (historical reference)

The active order for new implementation is now [ROADMAP.md](ROADMAP.md).

The prototype in `Assets/Scenes/Standard.unity` has live square chasers, connected rooms with hazards, and two independent copies of each player's starting weapon. Each hand fires from its own arm pivot. Passive auras and orbiting weapons remain centered on the player. Enemy XP pickups feed team levels that award personal upgrades. Run money upgrades individual weapons through the Heaven shop. Spawn warnings are still planned.

1. **Character control** - Verify movement, aim, and both dash directions on keyboard and controller in an open arena. Check independent control and shared camera framing for two local players.
2. **Combat** - Add square chasers, contact damage, manual fire, and independent hand swaps. Check both fire inputs together, empty hands, cooldowns across swaps, and the two-weapon cap. Add drops, pacing, and the win and loss states.
3. **Progression** - Playtest shared XP pickups, per-player choices, selection timeout, queued levels, weapon rewards, and upgrades surviving being dropped and picked up.
4. **Arena generation** — Add seeded obstacles, layout validation, chaser routing, and spawn warnings. Verify repeatability and check varied seeds for disconnected cells, blocked starts, and unsafe spawns.
5. **Complete run** - Play solo and with two local players. Confirm both outcomes and restart. Check that players can track their characters and make distinct builds as enemy counts rise.

The first milestone is a playable two-player local prototype. The next multiplayer milestone is a small online run that scales to four players.

Weapon profiles configure cooldown-only firing, automatic magazine reloads, or heat and recovery. Drops roll Common, Uncommon, Rare, Epic, Legendary, God Like, or Unique rarity and gain type-specific stat bonuses. The same weapon sprite is used when equipped and on the ground.

**Phase 6 procedural generation (implemented in source, provisional balance):** the shared seeded generator replaces the old one-to-seven ranked bonuses. Base budget = ceiling((3 + weapon-specific extra allowance + 0.5 x (temporary team level - 1)) x rarity multiplier), capped at 120. Weapon-specific extra allowance starts at 0 and is configured in each weapon's Fire Profile. Assets/WeaponGenerationConfig.asset is shared by Standard, TestAndDebug and TestingGround. Its Inspector exposes the base allowance, level scaling, cap, paid upgrade allowance, rarity multipliers, per-stat weight overrides and rarity weights. Defaults:

| Rarity | Probability | Allowance multiplier |
|---|---:|---:|
| Common | 49% | 1.0 |
| Uncommon | 27% | 1.3 |
| Rare | 14% | 1.7 |
| Epic | 6% | 2.2 |
| Legendary | 3% | 2.9 |
| God Like | 0.8% | 3.6 |
| Unique | 0.2% | 4.5 |

Each weighted choice spends points only if legal and affordable. Weight damage 4, interval 3, range/critical chance/critical multiplier 2 each, all other stats 1; the Inspector can override each weight. Unspent points at caps or when no affordable eligible stat remains are recorded, not silently granted. Default changes/caps (values are balance starting points):

| Stat | Point cost | Change and cap |
|---|---:|---|
| Damage | 1 | +5, cap 500 |
| Fire interval / damage tick interval | 2 | -10%, floor 0.08 s |
| Critical chance | 2 | +5 percentage points, cap 75% |
| Critical multiplier | 2 | +0.25x, cap 5x |
| Shot/ray/lightning range | 1 | +2, cap 36 units |
| Beam range | 1 | +1, cap 24 units |
| Aura radius / orbit distance | 1 | +0.4, cap 8 units |
| Projectile speed | 1 | +2, cap 45 units/s |
| Projectile/ray count | 3 | +1, cap 5 projectiles / 7 rays |
| Spread (multi-shot only) | 1 | -15%, floor 2 degrees |
| Explosive fragments (existing explosive only) | 3 | +1, cap 8 |
| Existing projectile slow | 2 | speed multiplier x0.9, floor 0.5 |
| Lightning jump radius | 1 | +0.5, cap 8 units |
| Lightning jumps | 3 | +1, cap 10 |
| Orbit speed | 1 | +30, cap 600 degrees/s |
| Orbit hit radius | 2 | +0.15, cap 2 units |
| Magazine size | 2 | +2, cap 60 |
| Reload / overheat recovery / passive cooling | 2 | -10%, floor 0.2 s |
| Time before overheat | 2 | +0.5 s, cap 12 s |

The generator preserves Cooldown/Magazine/Overheat firing mode, uses only relevant stats (e.g. no travel range for unlimited-distance seekers, no magazine stats on heat weapons), and keeps the existing base power rating for threat behavior. Universal stopping power and knockback will enter the allocator in Phase 8 when hit behavior is implemented. Unique is currently a rarity tier, not an exclusive special affix. Generator settings and caps may need tuning after runtime tests.

Generated weapon level starts at the temporary team level used for its roll. Rarity, generation level, current weapon level, granted/spent points, critical profile and actual weapon stats stay on the same instance across ground and hand swaps; both starting hands use separate unrolled level-1 copies. Heaven paid levels spend another 3 points by default (price = current weapon level x 5 money), and do not charge when capped. Existing featured stock floors rarity and uses the greater of team level and best equipped weapon level + configured bonus; weapon types are usually distinct, but no guarantee of higher DPS. Lottery price increase/reset is unchanged. Successful existing bonus objectives drop one shared randomly rolled weapon at the first living player after XP is awarded; objective behavior and transition gating are still Phase 11. Testing has isolated simulated generation level and does not grant run progression. The new regression menu compiles; Unity execution and playtest are pending.
