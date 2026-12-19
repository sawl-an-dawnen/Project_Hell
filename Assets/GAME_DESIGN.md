# Project Hell Game Design Document

**Status** - Prototype design. Project Hell is a top-down 2D bullet heaven with up to two players in couch co-op and up to four in planned online co-op. The prototype uses colored player markers, square enemies, and simple weapon and pickup effects. The rules below are working playtest defaults.

## First playable run

The starting player has 7 health, a base movement speed of 5 units per second, and Ember Bolt at 1 damage per projectile. The current progression loop resets at the start of each run. A future global level will persist between runs, alongside the temporary team level earned during play.

Up to four players enter the same generated arena. Each player moves, aims, fires, and dashes independently. Square enemies chase the nearest living player and deal contact damage. Defeated enemies drop XP. The team levels up together, and each living player picks their own upgrades.

The team wins by clearing Wave 100 with at least one player alive. The run ends in defeat when everyone is eliminated. Eliminated players spectate until the next run.

| System | Prototype rule |
| --- | --- |
| Movement | Two-axis input with normalized diagonal speed, acceleration, and braking. Players carry momentum when releasing movement or changing direction. Wall collisions remove motion into the wall and allow sliding along it. Local play supports keyboard and mouse, one gamepad for solo, or a keyboard and mouse plus a gamepad or two gamepads for couch co-op. |
| Camera | Lerp toward the solo player and widen the view for the longest-range weapon currently equipped. In couch co-op, use the greatest equipped range among living players and widen further to fit both as they spread out. For online co-op, each client should follow its own player. |
| Enemies | Chasers and Brutes pursue directly, and Interceptors aim slightly ahead of a moving player. Dodgers sidestep approaching projectiles when their dodge is ready and terrain allows it. Ranged enemies maintain distance and use slow aimed shots, predictive lead, turn-limited homing, or moving slow circles. Frostcaster circles slow players from launch and dissipate when their centers reach a wall. Instant rays still hit Dodgers normally. |
| Weapons | Ember Bolt is the default right-hand weapon. It launches a projectile from the player's center in the aim direction. The projectile expires at its range limit or stops at the first enemy or wall. Cinder Ring is a planned unlockable, manually triggered pulse around its owner. |
| XP and upgrades | XP drops move toward the closest active player within pickup range and accelerate as they get closer. Walls block attraction. Each pickup adds XP to the shared pool once. A level-up pauses the run and offers up to three distinct eligible upgrades to each living player. Each player gets one choice. Resume after everyone picks or a 15-second selection window expires. On timeout, apply the first eligible option. |
| Upgrade pool | Early stat rounds offer general damage and cooldown, movement speed, dash distance and cooldown, pickup range, and max health with a small heal. The first level costs 5 XP and each subsequent level costs one more. Weapon caches unlock at team levels 10, 30, 50, and 70 and award weapon choices after six total seconds in the zone. Subsequent levels can offer equipped-weapon upgrades after the first cache. At the four-weapon cap, players can keep their loadout or replace a weapon that is out of hand. |
| HUD | Show the current wave out of 100, remaining spawn threat, and active enemies at the top. Put team level and an XP bar directly below player health. In solo play, place weapons in their respective bottom corners. In couch co-op, group health, dash readiness, and hands by player color. Screen-edge arrows point toward active objectives outside the shared viewport. |

Pause and results share a recap of team progress, player stats, earned level upgrades, and every owned weapon's effective stats and applied ranks. Tracer Round locks onto the nearest enemy, routes around walls, and retargets if that enemy is defeated. The round has no travel-range limit while a target is available.

## Character controls

| Action | Controller | Keyboard and mouse |
| --- | --- | --- |
| Move | Left stick | WASD |
| Aim | Right stick | Mouse cursor |
| Fire left hand | Left trigger | Right click |
| Fire right hand | Right trigger | Left click |
| Cycle left hand | Tap LB, west face button, or D-pad left | Q |
| Cycle right hand | Tap RB, north face button, or D-pad right | E |
| Dash | A (south face button) | Space |

Each player uses one aim direction for both hands. Aim sets facing independently of movement. Retain the last valid aim direction when the right stick is in its dead zone or the cursor is directly over the player. Initialize facing at spawn so a stationary dash works before the first aim input.

### Weapon inventory and hand cycling

- Each player owns up to four weapons and can equip one in each hand. A hand can be empty. Start with Ember Bolt in the right hand.
- Start with one weapon chosen from the start menu and equipped in the right hand. Ember Bolt is the default when launching an arena directly. Acquired weapons are initially stowed. Hold Ctrl, Left Alt, or Tab and drag a weapon to a hand or to Stow. For gamepad, a quick bumper tap cycles that hand. Holding a bumper opens its selector. Pick a weapon with the right stick and release the bumper to equip it. West or D-pad left assigns left, north or D-pad right assigns right, and east stows. The left stick continues to move the player.
- A cycle press advances only the corresponding hand to its next assigned weapon and wraps at the end. A hand with zero or one weapon stays as it is. The first weapon assigned to an empty hand equips immediately. At four owned weapons, skip new weapon offers and continue offering eligible upgrades.
- Each weapon has its own cooldown, which persists when stowed. Holding a fire button repeats at the equipped weapon's current fire rate. Both hands can fire independently at the same time.

### Dash

On dash press, sample the current movement direction. With movement input above its dead zone, dash along that direction even when aiming elsewhere. Otherwise dash along the player's facing. During the dash, side input gradually bends the heading up to 22 degrees from the launch direction. Letting go of side input steers back toward the launch heading. A completed dash carries some momentum into walking, and a wall impact stops the dash.

The player has invulnerability frames during the dash. Arena walls and obstacles stop the dash. Start with a cooldown and keep distance, duration, cooldown, and the invulnerability window tunable. Try lateral escapes while aiming at enemies, stationary dashes with a released aim stick, diagonal movement, and dash timing against a charging square. Test contact on the first and last dash frames and at a wall.

## Run control and system ownership

The current Unity prototype uses `LevelController` to wire the scene, `MapGenerationController` to build the arena, and `LevelConductor` to schedule encounters and timed objectives. `PlayerController` lives on the player prefab. Weapons implement `IWeapon` and receive a fire context from the equipped hand.

Each wave gets its own fixed threat budget, configured on the Level Conductor. Wave 1 is all Chasers. Waves 2 and 3 reserve one light special when it fits, introduced after two Chasers. Chasers start with 3 health and cost 2 threat. Enemy prefab threat is both the minimum tier for eligibility and the cost of spawning that enemy. Threat tiers rise with the wave number. A successful spawn spends threat once. Blocked spawn points and the active enemy cap delay spawning. The conductor can spend part of a budget on an elite or use it on several smaller enemies. Stronger loadouts can favor elites without increasing the budget. When all threat is spent and all spawned enemies are defeated, a short intermission precedes the next wave. The run ends when the final wave is cleared. Shared XP levels remain separate from wave progression, and timed objectives still award bonus XP.

Spawn a boss at the start of waves 25, 50, 75, and 100. The first prototype boss, Siegebreaker, reserves about 60% of its wave's threat, with a minimum boss cost of 20 and a separate budget for supporting enemies. The boss and all supporting enemies must be defeated to clear that wave. Chargers and Siegebreaker lock their direction, display the charge lane, then dash and recover. A wall ends the charge early.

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

The start menu supports single player and couch co-op. Each local player chooses one starting weapon before the arena opens. The Online Multiplayer option opens a separate lobby screen with a disabled friend invite placeholder.

Finish one playable progression loop in solo and two-player couch co-op. Before adding a broad upgrade catalog, try a small host-and-client run that synchronizes the arena, movement, shooting, enemy damage, shared XP, and one upgrade choice. Expand that test to four online players before building lobby and matchmaking features.

Use a host-authoritative run as the starting design. Clients send player input and upgrade selections. The host owns the arena layout, encounter pacing, damage, XP awards, and level-up timing. Each client follows its own player and presents that player's choices. Decide how online upgrade screens affect combat and the run clock when designing the first progression loop.

## Procedural arena generation

Bonus objectives rotate between collecting objective crystals, tagging a runner that alternates sprints with recovery, and defeating a group of enemies. The weapon cache is a separate circular capture zone. It tracks time spent inside the circle and can run alongside a bonus objective.

StartMenu is the entry point and loads one of four arenas. SampleScene is the standard layout, WideArena uses larger rooms, HardArena has more frequent waves, and RandomArena uses the standard arena settings with Random Seed enabled. Each arena configures its own dimensions and encounter pacing. **Random Seed** rolls a new seed per scene load. The HUD shows the seed so the same layout can be replayed with a fixed seed.

Generate once per run on a 41×29 grid. Keep the four starts in a central open room. Vary the dimensions and positions of outer rooms and sometimes omit corner rooms. Carve a network of three-cell-wide corridors with randomized bends, connect every room to the network, and occasionally add links to create alternate routes. Place solid islands only where a ring of walkable floor remains around them. Enemies route on the same grid that defines walls and weapon line of sight.

Use a separate random stream to place floor hazards. The first set includes damaging lava, slow zones, and a conveyor that applies velocity even while stationary. The generation rules keep hazards out of the start room, corridors, and enemy spawn candidates. Hazards affect players during normal movement. Dashes bypass their effects. During play, spawn on clear candidates away from all living players. Spawn warnings remain planned.

Expose the layout seed in the results screen. With the same generator settings, the same seed should reproduce the layout and spawn candidates. Use separate random streams for arena generation and upgrade offers so changing the upgrade pool leaves the arena layout reproducible.

## Build and playtest order

The prototype in `Assets/Scenes/SampleScene.unity` has live square chasers, connected rooms with hazards, and a single starting weapon per player. Both hands fire from the center of the player. Enemy XP pickups feed team levels that award personal upgrades, weapon upgrades, or new weapons. Spawn warnings are still planned.

1. **Character control** - Verify movement, aim, and both dash directions on keyboard and controller in an open arena. Check independent control and shared camera framing for two local players.
2. **Combat** - Add square chasers, contact damage, manual fire, and independent hand cycling. Check both fire inputs together, empty hands, cooldowns across swaps, and the four-weapon cap. Add drops, pacing, and the win and loss states.
3. **Progression** - Playtest shared XP pickups, per-player choices, selection timeout, queued levels, weapon rewards, and upgrades surviving a hand swap or stow.
4. **Arena generation** — Add seeded obstacles, layout validation, chaser routing, and spawn warnings. Verify repeatability and check varied seeds for disconnected cells, blocked starts, and unsafe spawns.
5. **Complete run** - Play solo and with two local players. Confirm both outcomes and restart. Check that players can track their characters and make distinct builds as enemy counts rise.

The first milestone is a playable two-player local prototype. The next multiplayer milestone is a small online run that scales to four players.
