# HEAVEN OR HELL

HEAVEN OR HELL is a top-down 2D bullet heaven with two-player couch co-op and planned four-player online co-op. Aim and fire each hand independently, dash through enemy swarms, and collect experience to upgrade your build.

## Project status

The prototype runs in `Assets/Scenes/Standard.unity`. It generates a 41×29-cell arena with connected rooms, three-cell-wide corridors, and solid terrain islands. A run spans 100 rounds against square enemies. The HUD shows threat, team level, XP, and timed bonus objectives. Enemies drop green pickups for shared team XP. Timed bonus objectives grant XP immediately. Enemy drops and the Heaven shop drive weapon progression.

## Open the project

1. Install Unity Editor `6000.7.1f1`, as specified in [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt).
2. Add the project folder in Unity Hub and open it with that editor version.
3. After Unity imports the project, open `Assets/Scenes/StartMenu.unity`. Open `Assets/Scenes/TestAndDebug.unity` directly in the Unity Editor for a repeatable run with seed 42. The test scene is outside the player build.
4. Press **Play** and focus the Game view. Choose **Single Player** or **Couch Co-op**, select a starting weapon for each player. The standard run starts after the last weapon selection. The input device that confirms the mode controls Player 1. In couch co-op, Player 2 joins with **A** or **Start** on a second gamepad, or **Enter** on keyboard if Player 1 has a gamepad. **Online Multiplayer** opens a separate lobby screen with a disabled **Invite friends** placeholder.

## Playground controls

Open **Pause → Controls** for the combat, turret, and weapon swap bindings. Click a device tab or use Tab or the bumpers to change pages.

Press **F** or **B (East)** in regular combat to cycle Forward, Split, and Front / Back. In Front / Back the right hand aims forward and the left hand aims behind. The HUD shows the current pattern, the mouse has a reticle, and both hands project aim lasers that stop at the first enemy or wall. The lasers can span the arena regardless of the equipped weapon's range.

In Forward mode, both arms aim through the mouse reticle. On controller, both arms converge on the nearest unobstructed enemy inside a narrow lane along the right-stick direction. With the lane clear, both aim at a shared point ahead. **Aim Assist Padding** and **Aim Assist Distance** on the Player Controller tune the lane width and reach.

Press **T** on keyboard or click the **right stick** on controller to enter or exit turret mode. With a mouse, the right hand starts tracking the cursor. Middle click holds that hand's aim and switches mouse control to the other hand. On controller each stick aims its corresponding hand and releasing a stick holds that aim. The usual fire buttons work in turret mode, and movement and dash resume when you exit. **Turret Aim Assist Angle** on Player Controller defaults to 3 degrees. Set it to 0 to disable it. Each actively aimed hand gets a small nudge toward a visible enemy inside that angle, up to **Aim Assist Distance**.

### Swap the player's sprites

On the **Player Controller**, set **Scarf Color**, **Scarf Anchor**, **Scarf Length**, **Scarf Attached Width**, and **Scarf Tip Width** to tune the trailing scarf. A smaller tip width tapers the scarf. A larger tip width flares it. The anchor is relative to the upper body in its right-facing rest pose. A length of zero hides the scarf. **Dash Ghost Start Color** and **Dash Ghost End Color** control each afterimage over its lifetime, including opacity. Set end alpha to zero for a complete fade.

Open `Assets/Prefabs/Player.prefab` in Prefab Mode, select the **Player** root, and find **Player Controller > Player Sprites**. Drag sprites directly from the Project window into these fields.

1. **Head**
2. **Body Sprite**
3. **Left Arm Sprite**
4. **Right Arm Sprite**
5. **Left Leg Move Forward**
6. **Left Leg Move Back**
7. **Right Leg Move Forward**
8. **Right Leg Move Back**

The game applies these slots in Play Mode. Adjust the child transforms in Prefab Mode to align the art. The draw order from bottom to top is legs, body, arms, head. Author the rest pose facing right, with the same pixels per unit and hip pivot for both poses of each leg. Keep the arm pivots at the shoulders. In Prefab Mode, rotate each arm child so the art points right. This rest rotation is preserved while aiming. The current upward-facing arm sprites use Z = -90 degrees. On backpedal the gait runs in reverse, alternating left forward and right back with left back and right forward.

For an enemy, add a child **Sprite Renderer** and assign it to **Enemy Controller → Body Visual**. Set its rest pose facing right. Enemy bodies turn with movement while their combat bounds stay centered at the configured radius.

| Action | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Move | WASD | Left stick |
| Aim | Mouse | Right stick |
| Fire left hand continuously | Hold right mouse button | Hold left trigger |
| Fire right hand continuously | Hold left mouse button | Hold right trigger |
| Swap left hand near a ground weapon | Q | LB |
| Swap right hand near a ground weapon | E | RB |
| Dash | Space | A / south face button |
| Pause or resume | Esc, or click Pause and then Resume | Start on a joined gamepad |
| Pick an upgrade | Click or press 1–3 | D-pad up/down, then A |

## Leveling up

The player starts each run with 7 health and a base movement speed of 5 units per second. Ember Bolt starts at 1 damage per projectile and fires every 0.42 seconds while held. Team level and upgrades are earned within the run. A separate global level that persists across runs is planned.

The first level-up costs 5 XP, and each subsequent level costs 1 more. Combat pauses while each active player chooses a personal upgrade with their own input device. After 15 seconds, anyone still choosing receives their first offer. Multiple level-ups open consecutive choice rounds before combat resumes.

Players start with a copy of their chosen weapon in each hand. The two hands are the entire inventory, and each weapon has independent cooldowns and stats. **Ember Bolt** is the direct-arena default. Shared XP still grants player stat choices.

Each enemy prefab configures independent XP, money, gold, and weapon drop chances. XP goes to the team, run money goes to the collecting player, and gold goes to the shared save. Weapon drops roll Common, Uncommon, Rare, Epic, Legendary, God Like, or Unique rarity and one through seven type-specific stat bonuses. Weapons begin at level 1 and retain their stats, rarity, and level when dropped or traded.

During the loot break, approach a ground weapon to compare the equipped left weapon, the ground weapon, and the equipped right weapon. Press **Q / LB** to swap the left hand or **E / RB** to swap the right. The replaced weapon stays on the ground and expires when the following round clears.

In Player Prefab Mode, the **Left Weapon** and **Right Weapon** children hold the weapon Sprite Renderers. Assign **Held Sprite** on each weapon component on the prefab root to give that weapon its own appearance. Author weapon sprites facing right. Adjust the child transforms to tune placement, size, and art rotation. An optional Sprite Renderer sprite on the child serves as a fallback.

At the end of each ten-round section, physical Heaven and Hell portals appear in the arena. Round 20 and later boss rounds open both portals once the boss and all remaining enemies are defeated. Step into Heaven to visit a walkable merchant room. Approach a stand and press **G** or **A** to buy healing or upgrade an equipped weapon. Each **Weapon Lottery** purchase drops a fresh random weapon at the stand. The first roll costs 12 money, each successful roll adds 4 to the next price for the entire team, and a new shop resets the price. The three featured stands show pre-rolled weapons and prices. Compare their stats before buying with G / A. Each stand sells one weapon, which drops nearby and can be swapped into either hand. Step into the shop exit portal to continue. Hell takes the team directly to the next seeded arena and doubles its rewards. In co-op, one player entering a portal moves the whole team. Round progress and equipped weapons carry over. Uncollected loot stays behind. Arena dimensions still use the selected preset. Use **Permanent Upgrades** on the main menu to spend gold. Adjust **Rounds Per Arena** and **Boss Wave Interval** on the conductor for pacing.

| Weapon | How it works |
| --- | --- |
| Shatterbolt | Fires a projectile that bursts into six smaller shots on impact or at max range. |
| Thread Beam | Hold fire for a continuous beam that deals light damage at intervals. |
| Chain Lightning | Hits the first target along your aim and can jump to three more nearby enemies. Walls block jumps. |
| Cinder Aura | Damages nearby enemies at intervals while equipped. |
| Orbit Ember | Circles the player while equipped and damages enemies near the orb. |
| Tracer Round | Fires a fast, long-range traveling projectile with a visible trail. |

## Edit the prototype

**StartMenu** is the first build scene. Both Single Player and Couch Co-op load **Standard** for the standard run. The initial arena is 41×29 cells with a fresh random seed for each run. Section portals generate new layouts during the same run.

Each wave starts with a fixed threat budget. A Chaser costs 2 threat and a Brute costs 5. The standard opening wave has six Chasers. Waves 2 and 3 each add one Interceptor or Spitter after the first two Chasers spawn. Successful spawns spend that amount. When no threat remains, clear the surviving enemies to start a 60-second loot break. Players can collect loot and inspect or swap nearby weapons during the break. Click **Start next round**, press **N**, or press controller **View / Select** to continue early. At section boundaries the physical portals replace the continue prompt and wait until a player enters one. Play resumes after the team resolves all queued level-up and reward choices. **Settings > Upgrade resume countdown (3s)** in the main menu or pause menu enables a single countdown after the last choice. It defaults to Off and saves across runs. The HUD shows the wave number, remaining spawn threat, and active enemies. Clear Wave 100 to win. Team XP levels still drive upgrades separately, and bonus objectives retain their own timers.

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

**Siegebreaker** is the first boss. Siegebreaker enters on rounds 20, 40, 60, 80, and 100 and drops XP, money, gold, and a weapon. Its charge is longer and deals 2 damage. The director reserves about 60% of the boss wave's threat for the boss and budgets the rest for supporting enemies. Defeat the boss and its supporting enemies to clear the wave. To test a shorter run or an earlier boss, adjust **Max Waves** or **Boss Wave Interval** on the Level Conductor.

Bonus objectives rotate between collecting **30 blue crystals**, catching a **pink runner** by getting close enough to tag it, and defeating a set of enemies. The runner alternates faster sprints with slower recovery. Each active spatial objective has a screen-edge arrow when its target is out of view.

Chasers move directly toward their target when there is room for their body to pass. They use grid routing when a wall blocks the path and skip intermediate waypoints when they have a clear shortcut. For a custom behavior, implement `IEnemySteering` on a prefab component and assign it to the enemy's **Steering** field. The behavior supplies a destination. It can read the target's position and actual movement velocity for an interception, while the enemy controller handles routing and collision.

**Ember Bolt** starts in the right hand. Left click or pull the right trigger to launch a projectile from the right arm's pivot. Its speed, range, damage, and cooldown are editable on the player prefab.

To add a weapon, write a `MonoBehaviour` that implements `IWeapon`. Add the component to the player prefab and assign it to **Starting Weapon** or **Weapon Catalog**. Implement `IUpgradeableWeapon` to expose that weapon's own `IUpgrade` options. `ProjectileWeapon` demonstrates projectile count, speed, range, damage, cooldown, and slowing on hit. `TracerWeapon` demonstrates hitscan and upgrades such as tighter spread for multi-ray weapons.

The HUD shows current and maximum health with the team level and XP bar directly below. Equipped weapons sit in the bottom left and right corners in solo play. Couch co-op gives each player a color-coded health and weapon panel with the same shared XP progress. The camera eases wider for longer-range weapons currently equipped, including range upgrades. In local co-op it uses the longest equipped range among living players and widens further as needed to keep them in frame. Custom weapons can participate by implementing `IRangedWeapon`.

Walking builds speed and slows gradually when you release movement. Steer a dash with WASD or the left stick during the burst. The default steering limit is 22 degrees to either side of the launch direction. A dash carries some forward momentum on exit and leaves fading snapshots along its path. Tune acceleration, braking, and dash steering on the player prefab.

**Pause** and the end-of-run screen show the same recap: progress, kills, time, seed, each player's stats and upgrade ranks, and the effective stats of every equipped weapon. Scroll with the mouse wheel, Page Up/Down, or the right stick. Switch players with the tabs, Tab, or either bumper.

### Floor hazards

Red zones are lava, blue zones slow walking, and gold conveyor zones push the player to the right, even with no movement input. Dashing bypasses floor effects while the dash is active. Walking and conveyor movement slide along walls. A dash ends on first wall contact.

To configure a new zone, use the `TerrainHazard` component or implement `ITerrainHazard` on your own component. Set its footprint and floor color, then implement `Apply` to transform walking velocity or apply an effect to the player. Put the component on a prefab and add it to **Hazard Prefabs**. The generator attempts one placement per entry, in an open room away from starts and corridors. It skips zones that cannot fit.

## Design and development

See [GAME_DESIGN.md](GAME_DESIGN.md) for the planned controls, weapon rules, and dash playtests. Update this README when setup, controls, playable features, or milestone status change. Record design decisions in the design document.

### Testing weapon profiles and rarity

- In the Player prefab, open a weapon component's **Fire Profile**. Choose Cooldown, Magazine, or Overheat, then adjust the settings for that mode. Ember Bolt uses a magazine, Thread Beam uses heat, and Chain Lightning uses cooldown.
- Set **Held Sprite** on the weapon component to replace its prototype art, both in hand and on the ground.
- On the Level Conductor, set **Rounds Per Arena** to 1 for quick shop access and **Weapon Lottery Cost** and **Lottery Price Increase** to 0 for repeated free rolls. Set one **Weapon Rarity Weight** above zero and the rest to zero to force that rarity.
Featured weapons default to prices of 18, 24, and 30 money. On Level Conductor, tune **Featured Weapon Base Cost**, **Featured Weapon Price Step**, **Featured Minimum Rarity**, **Featured Rarity Bonus**, and **Featured Level Bonus**. Stock targets one level and one rarity tier above the best equipped weapons on the active team, with a Rare minimum and normal stat caps.
