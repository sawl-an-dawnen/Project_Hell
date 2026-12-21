# HEAVEN OR HELL Game Design Document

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
| Weapons | Ember Bolt is the default right-hand weapon. It launches a projectile from the right arm's pivot in the aim direction. The projectile expires at its range limit or stops at the first enemy or wall. Cinder Ring is a planned unlockable, manually triggered pulse around its owner. |
| XP and upgrades | XP drops move toward the closest active player within pickup range and accelerate as they get closer. Walls block attraction. Each pickup adds XP to the shared pool once. A level-up pauses the run and offers up to three distinct eligible upgrades to each living player. Each player gets one choice. Resume after everyone picks or a 15-second selection window expires. On timeout, apply the first eligible option. |
| Progression | Team XP grants player stat choices. Enemies roll separately for run money, persistent gold, and weapons as well as XP. A weapon rolls its own rank and type-specific stat bonuses. Money buys weapon levels, new weapons, and healing in Heaven. Gold buys permanent stats through the main menu. |
| HUD | Show the current wave out of 100, remaining spawn threat, and active enemies at the top. Put team level and an XP bar directly below player health. In solo play, place weapons in their respective bottom corners. In couch co-op, group health, dash readiness, and hands by player color. Screen-edge arrows point toward active objectives outside the shared viewport. |

Pause and results share a recap of team progress, player stats, earned level upgrades, and every owned weapon's effective stats and applied ranks. Tracer Round locks onto the nearest enemy, routes around walls, and retargets if that enemy is defeated. The round has no travel-range limit while a target is available.

## Character controls

In regular combat, F or controller B (East) cycles Forward, Split, and Front / Back. Split aims the hands 18° to either side. Front / Back aims the right hand forward and the left hand backward. The torso keeps each arm on its own side, and the legs backpedal when travel points behind the torso. Each hand still fires from its own arm pivot, and both hands project aim lasers along their shot directions until the first enemy or wall.

Forward mode computes a separate shot direction from each arm pivot to a shared aim point. For mouse input the aim point is the cursor projected into the arena after camera movement. For gamepad input the player looks along the right stick, and the aim point is the nearest enemy in a shoulder-width lane with a clear line from both arms. The lane extends 8 units by default, with 0.25 units of padding on each side. An empty lane uses a point at the far end of the lane.

T or right-stick click toggles turret mode. The player plants in place and keeps the usual fire controls. On controller each stick independently aims its corresponding arm. On keyboard and mouse, the right hand initially tracks the cursor. Middle click holds the current hand's aim and passes mouse control to the other hand. Movement and dash resume on exit. The pause menu includes a controls page for each input device.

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

Each player uses one aim direction for both hands. Aim sets facing independently of movement. Retain the last valid aim direction when the right stick is in its dead zone or the cursor is directly over the player. Initialize facing at spawn so a stationary dash works before the first aim input.

### Weapon inventory and hand cycling

- Each player owns up to four weapons and can equip one in each hand. A hand can be empty. Start with Ember Bolt in the right hand.
- Start with an independent copy of the chosen weapon in each hand. The two hands are the entire inventory. When a ground weapon is in reach, show both equipped weapons beside the ground weapon stats. Q or LB swaps the left hand, and E or RB swaps the right hand. The swapped-out weapon stays on the ground.
- A cycle press advances only the corresponding hand to its next assigned weapon and wraps at the end. A hand with zero or one weapon stays as it is. The first weapon assigned to an empty hand equips immediately. At four owned weapons, skip new weapon offers and continue offering eligible upgrades.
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

The start menu supports single player and couch co-op. Each local player chooses one starting weapon before the arena opens. The Online Multiplayer option opens a separate lobby screen with a disabled friend invite placeholder.

Finish one playable progression loop in solo and two-player couch co-op. Before adding a broad upgrade catalog, try a small host-and-client run that synchronizes the arena, movement, shooting, enemy damage, shared XP, and one upgrade choice. Expand that test to four online players before building lobby and matchmaking features.

Use a host-authoritative run as the starting design. Clients send player input and upgrade selections. The host owns the arena layout, encounter pacing, damage, XP awards, and level-up timing. Each client follows its own player and presents that player's choices. Decide how online upgrade screens affect combat and the run clock when designing the first progression loop.

## Procedural arena generation

Bonus objectives rotate between collecting objective crystals, tagging a runner that alternates sprints with recovery, and defeating a group of enemies.

StartMenu is the entry point. Single Player and Couch Co-op load Standard directly after weapon selection. The standard arena starts from a fresh random seed each run. Section portals generate fresh layouts during that run, and the HUD shows the current seed. TestAndDebug is an Editor-only copy of the arena setup with a fixed starting seed of 42 for repeatable testing.

Generate once per run on a 41×29 grid. Keep the four starts in a central open room. Vary the dimensions and positions of outer rooms and sometimes omit corner rooms. Carve a network of three-cell-wide corridors with randomized bends, connect every room to the network, and occasionally add links to create alternate routes. Place solid islands only where a ring of walkable floor remains around them. Enemies route on the same grid that defines walls and weapon line of sight.

Use a separate random stream to place floor hazards. The first set includes damaging lava, slow zones, and a conveyor that applies velocity even while stationary. The generation rules keep hazards out of the start room, corridors, and enemy spawn candidates. Hazards affect players during normal movement. Dashes bypass their effects. During play, spawn on clear candidates away from all living players. Spawn warnings remain planned.

Expose the layout seed in the results screen. With the same generator settings, the same seed should reproduce the layout and spawn candidates. Use separate random streams for arena generation and upgrade offers so changing the upgrade pool leaves the arena layout reproducible.

## Build and playtest order

The prototype in `Assets/Scenes/Standard.unity` has live square chasers, connected rooms with hazards, and two independent copies of each player's starting weapon. Each hand fires from its own arm pivot. Passive auras and orbiting weapons remain centered on the player. Enemy XP pickups feed team levels that award personal upgrades. Run money upgrades individual weapons through the Heaven shop. Spawn warnings are still planned.

1. **Character control** - Verify movement, aim, and both dash directions on keyboard and controller in an open arena. Check independent control and shared camera framing for two local players.
2. **Combat** - Add square chasers, contact damage, manual fire, and independent hand swaps. Check both fire inputs together, empty hands, cooldowns across swaps, and the two-weapon cap. Add drops, pacing, and the win and loss states.
3. **Progression** - Playtest shared XP pickups, per-player choices, selection timeout, queued levels, weapon rewards, and upgrades surviving being dropped and picked up.
4. **Arena generation** — Add seeded obstacles, layout validation, chaser routing, and spawn warnings. Verify repeatability and check varied seeds for disconnected cells, blocked starts, and unsafe spawns.
5. **Complete run** - Play solo and with two local players. Confirm both outcomes and restart. Check that players can track their characters and make distinct builds as enemy counts rise.

The first milestone is a playable two-player local prototype. The next multiplayer milestone is a small online run that scales to four players.

Weapon profiles configure cooldown-only firing, automatic magazine reloads, or heat and recovery. Drops roll Common, Uncommon, Rare, Epic, Legendary, God Like, or Unique rarity and gain type-specific stat bonuses. The same weapon sprite is used when equipped and on the ground.
