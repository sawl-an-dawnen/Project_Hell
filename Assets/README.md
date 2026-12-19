# Project Hell

Project Hell is a top-down 2D bullet heaven with two-player couch co-op and planned four-player online co-op. Aim and fire each hand independently, dash through enemy swarms, and collect experience to upgrade your build.

## Project status

The prototype runs in `Assets/Scenes/SampleScene.unity`. It generates a 41×29-cell arena with connected rooms, three-cell-wide corridors, and solid terrain islands. A run spans 100 waves against square enemies. The HUD shows threat, team level, XP, and timed bonus objectives. Enemies drop green pickups for shared team XP. Timed bonus objectives grant XP immediately. Special objective rewards are planned.

## Open the project

1. Install Unity Editor `6000.7.1f1`, as specified in [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt).
2. Add the project folder in Unity Hub and open it with that editor version.
3. After Unity imports the project, open `Assets/Scenes/StartMenu.unity` to choose an arena. Open an arena scene directly to skip the menu during playtesting.
4. Press **Play** and focus the Game view. Choose **Single Player** or **Couch Co-op**, select a starting weapon for each player, then choose an arena. The input device that confirms the mode controls Player 1. In couch co-op, Player 2 joins with **A** or **Start** on a second gamepad, or **Enter** on keyboard if Player 1 has a gamepad. **Online Multiplayer** opens a separate lobby screen with a disabled **Invite friends** placeholder.

## Playground controls

| Action | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Move | WASD | Left stick |
| Aim | Mouse | Right stick |
| Fire left hand continuously | Hold right mouse button | Hold left trigger |
| Fire right hand continuously | Hold left mouse button | Hold right trigger |
| Cycle left hand | Q | Tap LB, west face button, or D-pad left |
| Cycle right hand | E | Tap RB, north face button, or D-pad right |
| Dash | Space | A / south face button |
| Pause or resume | Esc, or click Pause and then Resume | Start on a joined gamepad |
| Open loadout | Hold Ctrl, Left Alt, or Tab | Hold LB for the left hand or RB for the right |
| Assign or stow a weapon | Drag with the mouse, or Up/Down to select and Q/E/X to assign or stow | Right stick up/down selects. Release the bumper to equip. West or D-pad left assigns left, north or D-pad right assigns right, and east stows. |
| Pick an upgrade | Click or press 1–3 | D-pad up/down, then A |

## Leveling up

The player starts each run with 7 health and a base movement speed of 5 units per second. Ember Bolt starts at 1 damage per projectile and fires every 0.42 seconds while held. Team level and upgrades are earned within the run. A separate global level that persists across runs is planned.

The first level-up costs 5 XP, and each subsequent level costs 1 more. Combat pauses while each active player chooses a personal upgrade with their own input device. After 15 seconds, anyone still choosing receives their first offer. Multiple level-ups open consecutive choice rounds before combat resumes.

Players start with the weapon they chose on the right hand. **Ember Bolt** is the default when opening an arena directly. Restart keeps each player's original weapon and input device. Early level-ups offer player stats. Weapon caches unlock at **team levels 10, 30, 50, and 70**. If the team passes another milestone before securing a cache, the next cache waits its turn. Hold the gold zone for **six total seconds** to unlock a weapon choice for each active player. Either teammate can build progress. Weapon-specific upgrades can appear after the first cache. Tune **Weapon Objective Levels** on the Level Conductor.

New weapons start stowed. Hold **Ctrl**, **Left Alt**, or **Tab** and drag a weapon onto **Left**, **Right**, or **Stow**. On gamepad, tap a bumper to cycle its hand, or hold it for 0.24 seconds to open that hand's selector. Flick the right stick up or down, then release the bumper to equip the selection. Release without moving the selection to leave the loadout as it was. West or D-pad left assigns left, north or D-pad right assigns right, and east stows. The left stick keeps moving the player.

Each player owns up to four weapons and can equip one per hand. At capacity, a cache offers the choice to keep the loadout or replace a weapon, prioritizing one that is stowed. It never replaces a weapon currently in hand. Assign several weapons to the same hand to cycle between them in combat. Stat rounds offer personal upgrades and upgrades for weapons currently equipped. **Pickup Range +1** increases that player's XP attraction radius by one unit, up to three ranks. Weapon upgrades stay with that weapon after cycling or stowing.

| Cache weapon | How it works |
| --- | --- |
| Shatterbolt | Fires a projectile that bursts into six smaller shots on impact or at max range. |
| Thread Beam | Hold fire for a continuous beam that deals light damage at intervals. |
| Chain Lightning | Hits the first target along your aim and can jump to three more nearby enemies. Walls block jumps. |
| Cinder Aura | Damages nearby enemies at intervals while equipped. |
| Orbit Ember | Circles the player while equipped and damages enemies near the orb. |
| Tracer Round | Fires a fast, long-range traveling projectile with a visible trail. |

## Edit the prototype

**StartMenu** is the first build scene. It opens any of the four arenas below. **Start menu** in the pause or results screen returns to arena selection.

| Scene | Arena | Encounter pacing | Seed |
| --- | --- | --- | --- |
| SampleScene | 41×29 cells | Wave budgets 12, 15, 19, 24, then +6 per wave | Fixed at 42 |
| WideArena | 59×41 cells | Same as SampleScene | Random each load |
| HardArena | 41×29 cells | Wave budgets 16, 19, 23, 30, then +8 per wave, with faster spawn batches | Fixed at 93 |
| RandomArena | 41x29 cells | Same as SampleScene | Random each load or restart |

Each wave starts with a fixed threat budget. A Chaser costs 2 threat and a Brute costs 5. The standard opening wave has six Chasers. Waves 2 and 3 each add one Interceptor or Spitter after the first two Chasers spawn. Successful spawns spend that amount. When no threat remains, clear the surviving enemies to start a short break before the next wave. The HUD shows the wave number, remaining spawn threat, and active enemies. Clear Wave 100 to win. Team XP levels still drive upgrades separately, and bonus objectives retain their own timers.

To make another arena, duplicate a sample scene and edit its **Level** components. Use **Map Generation Controller** for room dimensions and the fixed seed, and **Level Conductor** for difficulty. Enable **Random Seed** on **Level Controller** to roll a fresh map seed on each load or restart. Copy the seed shown on the HUD into the map's **Seed** field and turn off **Random Seed** to replay that layout. To make another arena selectable, add the scene to the build scene list and to **Arenas** on **Start Menu Controller** in StartMenu, with a label and full scene path.

| Change | Where to edit |
| --- | --- |
| Room dimensions, fixed seed, island count, and hazard prefabs | **Level** in the scene, **Map Generation Controller** component |
| Max waves, per-wave threat budgets, threat tier, spawn batches, intermission, and enemy cap | **Level** in the scene, **Level Conductor** component |
| Player movement, dash, pickup range, health, starting weapon, and reward catalog | `Assets/Prefabs/Player.prefab`, **Player Controller** component |
| Camera zoom, follow speed, weapon range zoom scale and cap, and co-op framing | **Main Camera** in the scene, **Player Camera** component |
| Enemy threat, health, speed, and XP | `Assets/Prefabs/Chaser.prefab` and `Assets/Prefabs/Brute.prefab`, **Enemy Controller** component |

To add an enemy, create a prefab with an **Enemy Controller**, set its threat, and add it to the conductor's enemy prefab list. Higher threat tiers unlock as waves advance. Team level and equipped weapon power can make elites appear more often within the same wave budget. For the opening waves, choose budgets that fit the Chaser cost plus the cost of one light special on waves 2 and 3.

**Interceptor** is a threat-3 enemy that leads the target based on their current velocity. **Dodger** is a threat-4 enemy that makes fast sidesteps with a short recovery between dodges. It can use a shorter step if a wall blocks the full dodge. Instant ray weapons still hit normally. Both can appear alongside Chasers and Brutes in all arena presets.

All nine regular enemy types have lighter-colored **Veteran** prefabs. They keep the original behaviors, have roughly 50% more health and 12% faster base movement, and cost 4 extra threat so they enter later waves.

Ranged enemies approach until they can fire from their preferred distance. Each prefab's **Enemy Projectile Attack** component controls its spacing and shot behavior.

| Enemy | Threat | Attack |
| --- | --- | --- |
| Spitter | 3 | Slow aimed shots. It backs away only at close range. |
| Sharpshooter | 4 | Leads the player using their current velocity and the shot's travel time. |
| Seeker | 5 | Fires a homing shot that turns at up to 55 degrees per second. Changing direction late can shake it. |
| Frostcaster | 5 | Launches a visible slow circle toward the player's position at 2.2 units per second. It halves walking speed from launch and dissipates at a wall or after 4.5 seconds. |

Walls block enemy shots and slow effects. Dashes keep their speed through slow fields and can pass through hostile shots during invulnerability.

**Charger** costs 4 threat. It stops, marks a straight charge lane, and dashes along that lane after a 0.6-second warning. The direction locks when the warning appears. Walls stop the charge, and the Charger pauses briefly before pursuing again.

**Siegebreaker** is the first boss. Siegebreaker enters on waves 25, 50, 75, and 100. Its charge is longer and deals 2 damage. The director reserves about 60% of the boss wave's threat for the boss and budgets the rest for supporting enemies. Defeat the boss and its supporting enemies to clear the wave. To test a shorter run or an earlier boss, adjust **Max Waves** or **Boss Wave Interval** on the Level Conductor.

Bonus objectives rotate between collecting **30 blue crystals**, catching a **pink runner** by getting close enough to tag it, and defeating a set of enemies. The runner alternates faster sprints with slower recovery. Each active spatial objective has a screen-edge arrow when its target is out of view. The weapon cache appears as a gold circle, and only time spent inside the circle counts.

Chasers move directly toward their target when there is room for their body to pass. They use grid routing when a wall blocks the path and skip intermediate waypoints when they have a clear shortcut. For a custom behavior, implement `IEnemySteering` on a prefab component and assign it to the enemy's **Steering** field. The behavior supplies a destination. It can read the target's position and actual movement velocity for an interception, while the enemy controller handles routing and collision.

**Ember Bolt** starts in the right hand. Left click or pull the right trigger to launch a projectile from the player's center. Its speed, range, damage, and cooldown are editable on the player prefab.

To add a weapon, write a `MonoBehaviour` that implements `IWeapon`. Add the component to the player prefab and assign it to **Starting Weapon** or **Weapon Catalog**. Implement `IUpgradeableWeapon` to expose that weapon's own `IUpgrade` options. `ProjectileWeapon` demonstrates projectile count, speed, range, damage, cooldown, and slowing on hit. `TracerWeapon` demonstrates hitscan and upgrades such as tighter spread for multi-ray weapons.

The HUD shows current and maximum health with the team level and XP bar directly below. Equipped weapons sit in the bottom left and right corners in solo play. Couch co-op gives each player a color-coded health and weapon panel with the same shared XP progress. The camera eases wider for longer-range weapons currently equipped, including range upgrades. In local co-op it uses the longest equipped range among living players and widens further as needed to keep them in frame. Custom weapons can participate by implementing `IRangedWeapon`.

Walking builds speed and slows gradually when you release movement. Steer a dash with WASD or the left stick during the burst. The default steering limit is 22 degrees to either side of the launch direction. A dash carries some forward momentum on exit and leaves fading snapshots along its path. Tune acceleration, braking, and dash steering on the player prefab.

**Pause** and the end-of-run screen show the same recap: progress, kills, time, seed, each player's stats and upgrade ranks, and the effective stats of every equipped or stowed weapon. Scroll with the mouse wheel, Page Up/Down, or the right stick. Switch players with the tabs, Tab, or either bumper.

### Floor hazards

Red zones are lava, blue zones slow walking, and gold conveyor zones push the player to the right, even with no movement input. Dashing bypasses floor effects while the dash is active. Walking and conveyor movement slide along walls. A dash ends on first wall contact.

To configure a new zone, use the `TerrainHazard` component or implement `ITerrainHazard` on your own component. Set its footprint and floor color, then implement `Apply` to transform walking velocity or apply an effect to the player. Put the component on a prefab and add it to **Hazard Prefabs**. The generator attempts one placement per entry, in an open room away from starts and corridors. It skips zones that cannot fit.

## Design and development

See [GAME_DESIGN.md](GAME_DESIGN.md) for the planned controls, weapon rules, and dash playtests. Update this README when setup, controls, playable features, or milestone status change. Record design decisions in the design document.
