# HEAVENxHELL

HEAVENxHELL is a top-down 2D bullet heaven with two-player couch co-op and planned four-player online co-op. Aim and fire each hand independently, dash through enemy swarms, and collect experience to upgrade your build.

## Development handoff and roadmap

Last documentation checkpoint: 2026-12-21.

- [HANDOFF.md](HANDOFF.md): read first when changing machines or resuming development.
- [ROADMAP.md](ROADMAP.md): complete 13-phase implementation order, requirements and acceptance checks.
- [GAME_DESIGN.md](GAME_DESIGN.md): current prototype rules and explicitly labeled planned replacements.

The current source includes the single-Start title and walkable hub, Phase 2/2A per-arm auto aim with 15/30/60-degree splits, Phase 5 scaled 100-health combat and weapon critical hits, and Phase 6 level/rarity-scaled weighted weapon generation. All new generator balance values remain provisional. User approved the revised auto-aim feel; full regression and hub playtest remain pending. The hub-accessible weapon/enemy testing ground is implemented in source; runtime checks pending. Universal knockback/stopping power, damage feedback and damaging AOE enemy are planned, not yet implemented. The interactive performance regression checks passed; initial standalone release baseline sustained 60 FPS at 2560 x 1600 during recorded early-wave combat. Matched high-load and fullscreen/windowed benchmarks are still pending. Use standalone release for player-facing performance acceptance.

### Performance testing

- In the Editor, use **Project Hell > Performance > Run regression checks**. For Phase 2, use **Project Hell > Combat > Run auto aim regression checks**; then try both input devices in Forward, 15-degree split, 30-degree split, 60-degree split, Front / Back and Turret, with auto aim On/Off and independently held controller turret directions. For keyboard turret, test WASD cardinal selection, release retention, middle-click role swaps, manual firing, expanded cone/range, and the disabled auto aim fallback. Check blockers, no-target behavior, upgrade persistence and co-op. The expanded automated checks cover shared Forward convergence and mouse/stick direction parity, upgrade caps, independent/shared and inactive/no targets, nearest target selection, both sides of 15/30/60/180 cones, range and walls; they have compiled but not yet run in the Editor.
- **F4** starts/stops performance capture in a running arena; **F8** marks an event (e.g. switch to fullscreen). Editor files are saved as CSV/TXT pairs in Logs/PerformanceCaptures; player builds use Application.persistentDataPath/PerformanceCaptures. CSV schema v2 adds per-frame screen dimensions, display mode, quality index, VSync and target FPS. See [PERFORMANCE_BASELINE.md](PERFORMANCE_BASELINE.md) for recorded measurements and the matched retest procedure.
- In a Windows standalone build, both Player.log and PerformanceCaptures are under %USERPROFILE%/AppData/LocalLow/DefaultCompany/HEAVEN OR HELL/. Player.log is Unity's normal runtime log; F4 explicitly records/saves the paired CSV and TXT gameplay capture. Press F8 to mark events; F3 toggles the live performance HUD. Stop capture before quitting.
- For player-facing performance, make a normal release build (Development Build off). Frame Timing Stats is enabled in Project Settings to improve CPU/GPU/present-wait capture where supported; rebuild to apply. Recheck release baseline because timing instrumentation may introduce overhead. Some ProfilerRecorder counters and custom gameplay markers remain unavailable in non-development builds.
- For detailed bottleneck diagnosis, make a separate Development Build in File > Build Profiles (Autoconnect Profiler optional; Deep Profiling and Script Debugging off for initial measurements). Run the standalone executable and capture with F4/F8 just as in release. In the Editor Profiler, select/connect the standalone Player when desired for a CPU timeline; do not measure the Editor Play Mode by accident. Compare against release, as profiler/development instrumentation can change performance.
- Record reproduction seed, resolution, quality, environment, wave, player/enemy/projectile counts and timings. Keep logs separately when switching machines because Logs is ignored by Git.
- Update the roadmap and handoff after every work session; update the design and this README whenever rules or playable behavior change.

**New planned run requirements (not implemented yet):** unlimited repeatable, strength-rolled player level-ups during a run; combat-only mission scheduling; continuously spawning/expiring map-wide crystals; defeat the fleeing runner rather than touch it; simultaneous all-player timed totem capture that pauses if anyone leaves; and all-player hold-to-confirm transitions for Heaven/Hell, Heaven exit and round starts. Current prototype still uses finite upgrade ranks, static crystals, a tag-to-catch runner, one-player portal touch and old round-continue controls until Phase 11A–11C is implemented. See ROADMAP.md and GAME_DESIGN.md for acceptance checks and open decisions.

**Pending combat change:** enemy-to-enemy body collision so enemies cannot stack or overlap directly, including in crowds and knockback (Phase 8). Phase 2A replacement splits are implemented; playtest pending.

## Project status

The prototype runs in `Assets/Scenes/Standard.unity`. It generates a 41×29-cell arena with connected rooms, three-cell-wide corridors, and solid terrain islands. A run spans 100 rounds against square enemies. The HUD shows threat, team level, XP, and timed bonus objectives. Enemies drop green pickups for shared team XP. Timed bonus objectives grant XP immediately. Enemy drops and the Heaven shop drive weapon progression.

## Open the project

1. Install Unity Editor `6000.7.1f1`, as specified in [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt).
2. Add the project folder in Unity Hub and open it with that editor version.
3. After Unity imports the project, open `Assets/Scenes/StartMenu.unity`. Open `Assets/Scenes/TestAndDebug.unity` directly in the Unity Editor for a repeatable run with seed 42. The test scene is outside the player build.
4. Press **Play** and focus the Game view. Select **Start** (the confirming device controls P1). Walk around the hub with WASD / left stick and press G / A near a station.
5. At the **Local / online party** station, join P2 with **A** or **Start** on an unused gamepad, or **Enter** on an unclaimed keyboard. The station also removes P2 and exposes the online placeholder. Each player interacts with **Starting weapon** to choose their own weapon (default is Ember Bolt).
6. Visit **Permanent upgrades** to spend saved gold and **Settings** for auto aim/countdown. Stand together inside the **Standard run** or **Testing area** gate for two continuous seconds; leaving resets progress. The testing gate leads to TestingGround.unity, not the Editor-only TestAndDebug scene. Solo requires only P1. Disconnected devices must reconnect (Start on an unused pad, or Enter on an unclaimed keyboard).
7. In a run, pause or results > **Return to hub** keeps the party and starting selections while discarding run progress. Restart starts a fresh run with the same party and starting weapons. Hub Escape / Start offers return to title.

Hub verification: use **Project Hell > Hub > Run hub regression checks**, then manually test menus, persistence, device join/reconnect, gate partial entry and reset, solo/co-op launch, restart and return. Hub source compiles, but Play Mode and rebuilt executable have not yet been tested.

## Testing ground

- Enter the testing gate from the hub (all players in one gate for two continuous seconds). TestingGround is included in standalone builds.
- Open Testing tools with **F2**, **Esc**, **Start**, or the on-screen button. The opening player owns weapon selections. Normal combat controls remain available outside the tools menu.
- **Set weapon level**: set a shared testing-room generation level (presets 1/10/25/50/100 or +/-1 and +/-10, bounded 1-1000). It persists until the room is reset or exited.
- **Spawn weapon**: choose a weapon from the catalog (currently 10 types), then random or fixed rarity. One weapon spawns near the initiating player at the selected level. Each successful spawn removes all previous ground weapons, not equipped weapons. Move near a labeled weapon to see the normal comparison; Q/E or LB/RB swaps either hand without a loot break. Clear ground weapons removes only uncollected weapons.
- **Equip weapon directly**: choose left/right hand, catalog weapon, unrolled base or fixed/random rarity. Rolled weapons use the room level; unrolled base remains level 1. Inspect stats shows both hands, generation level and points spent/granted.
- **Spawn enemy**: choose any of the 19 current prefabs including boss/veterans, then stationary or fully active, then 1/5/20. Stationary targets do not move/attack but retain health, damage and targeting; active enemies behave normally. Cap 128 live targets.
- **Clear enemies / effects**, **Restore team health** (revives), **Invulnerability** toggle, **Reset damage meter**, **Reset testing room**. Average DPS reports actual damage / active elapsed time since reset, including idle time. F3 toggles frame/projectile overlay, F4/F8 writes existing capture files.
- **Return to hub** preserves original starting weapon selections and current device assignments, not test gear. No test gold, XP, cash, automatic enemy drops or run progression; manually spawned weapons are test-only. Permanent stat bonuses apply as normal; simulated weapon generation level does not modify team level; actual player upgrade tools remain pending Phase 11.
- Editor menu **Project Hell > Testing > Run testing ground regression checks** (outside Play Mode). Verify test kills do not award gold, all weapons and enemy modes work, cleanup, re-entry and return to hub. Both gate and testing checks are compiled but not yet executed in Unity.

The visible game title is **HEAVENxHELL**. Unity internal productName remains HEAVEN OR HELL deliberately, preserving the existing PlayerPrefs and AppData paths (the OS-level product label may still show the old name).

## Playground controls

Open **Pause → Controls** for the combat, turret, and weapon swap bindings. Click a device tab or use Tab or the bumpers to change pages.

Press **F** or **B (East)** in regular combat to cycle Forward, 15° Split, 30° Split, 60° Split, and 180° Front / Back. In Front / Back the right hand aims forward and the left hand aims behind. The HUD shows the current pattern, the mouse has a reticle, and both hands project aim lasers that stop at the first enemy or wall. The lasers can span the arena regardless of the equipped weapon's range.

In Forward mode, mouse and controller now use the same directional aiming scheme: mouse position or right stick defines facing, and both arms nominally converge at the same neutral point eight units ahead, independent of how close or far the cursor is. Both hands independently auto aim within their cones when enabled. 15°, 30° and 60° Split arms initially aim +/-15, +/-30 and +/-60 degrees respectively from input facing; 180 (Front / Back) arms aim in opposite directions. In eligible modes, each arm independently points directly at the nearest visible enemy in its cone and can shift inward or outward without changing player facing or torso aim. If there is no target, the arm retains its normal aim. **Auto Aim Angle** (8-degree search half-angle, 16-degree total cone) and **Auto Aim Distance** (8 units) on the Player Controller tune search. The shared Settings > Auto aim toggle defaults On and saves across restarts. Permanent Upgrades offers Auto aim cone +1 degree per rank (five ranks, 10/20/30/40/50 gold; half-angle capped at 15 degrees). Pause/results show the effective cone or Off. These are provisional balance settings; fire remains manual.

Press **T** on keyboard or click the **right stick** on controller to enter or exit turret mode. With a mouse, the right hand starts tracking the cursor. Middle click swaps the mouse and WASD hands. W/A/S/D aim the non-mouse hand north/west/south/east in world coordinates; on release it retains the last cardinal and keeps searching for targets. On controller each stick aims its corresponding hand and releasing a stick holds that aim. The usual fire buttons work in turret mode, and movement and dash resume when you exit. The WASD hand has a provisional 45-degree auto aim half-angle (90 total) and 12-unit range; the mouse hand keeps normal 8-degree / 8-unit auto aim. Only the WASD hand has the extra range. Released controller sticks retain their last effective heading without retargeting. Use Settings to disable auto aim. The body uses raw player aim, not the auto-target direction.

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

The player starts each run with 100 base health and a base movement speed of 5 units per second. Ember Bolt starts at 10 damage per projectile and fires every 0.42 seconds while held. Team level and upgrades are earned within the run. Persistent gold-funded global upgrades are available separately from the run; buy them at the hub permanent upgrades station.

Combat defaults: enemy HP and damaging attacks scaled x10, Chaser 30 HP, Brute 160, Siegebreaker 1100; contact damage 10, weapon base damage 10 or 20. Temporary/permanent max-health ranks add 10 HP, temporary health upgrade also heals 10; weapon and player damage upgrades add 5. Heaven healing costs 4 money and restores up to 30 HP. Post-hit protection lasts 0.7 seconds independently of dash. Each player-weapon hit rolls its own critical (10% chance, 2x default; configurable in weapon Inspector), including fragments, chains, seeking and sustained effects. TestingGround tracks critical hits, and pause/weapon comparison shows critical stats. Use **Project Hell > Combat > Run damage regression checks** outside Play Mode, then manually test damage, healing, dash/hit protection, critical chance, death/revive and local co-op. Phase 5 is implemented but runtime/balance verification remains pending.

The first level-up costs 5 XP, and each subsequent level costs 1 more. Combat pauses while each active player chooses a personal upgrade with their own input device. After 15 seconds, anyone still choosing receives their first offer. Multiple level-ups open consecutive choice rounds before combat resumes.

Players start with a copy of their chosen weapon in each hand. The two hands are the entire inventory, and each weapon has independent cooldowns and stats. **Ember Bolt** is the direct-arena default. Shared XP still grants player stat choices.

Each enemy prefab configures independent XP, money, gold, and weapon drop chances. XP goes to the team, run money goes to the collecting player, and gold goes to the shared save. Weapon drops, successful objective rewards and Heaven rolls use the shared seeded generator. Rarity and temporary team level determine a point allowance spent across weighted compatible stats. Generated weapons start at their generation level; starting weapons remain unrolled at level 1. Weapons retain their actual stats, rarity, level and budget when dropped or traded. Use Project Hell > Combat > Run weapon generation regression checks outside Play Mode; then test in TestingGround. Tune the shared Assets/WeaponGenerationConfig.asset in the Inspector; all three gameplay/testing scenes reference it. See GAME_DESIGN.md for provisional balance.

During the loot break, approach a ground weapon to compare the equipped left weapon, the ground weapon, and the equipped right weapon. Press **Q / LB** to swap the left hand or **E / RB** to swap the right. The replaced weapon stays on the ground and expires when the following round clears.

In Player Prefab Mode, the **Left Weapon** and **Right Weapon** children hold the weapon Sprite Renderers. Assign **Held Sprite** on each weapon component on the prefab root to give that weapon its own appearance. Author weapon sprites facing right. Adjust the child transforms to tune placement, size, and art rotation. An optional Sprite Renderer sprite on the child serves as a fallback.

At the end of each ten-round section, physical Heaven and Hell portals appear in the arena. Round 20 and later boss rounds open both portals once the boss and all remaining enemies are defeated. Step into Heaven to visit a walkable merchant room. Approach a stand and press **G** or **A** to buy healing or upgrade an equipped weapon. Each **Weapon Lottery** purchase drops a fresh random weapon at the stand. The first roll costs 12 money, each successful roll adds 4 to the next price for the entire team, and a new shop resets the price. The three featured stands show pre-rolled weapons and prices. Compare their stats before buying with G / A. Each stand sells one weapon, which drops nearby and can be swapped into either hand. Step into the shop exit portal to continue. Hell takes the team directly to the next seeded arena and doubles its rewards. In co-op, one player entering a portal moves the whole team. Round progress and equipped weapons carry over. Uncollected loot stays behind. Arena dimensions still use the selected preset. Use the **Permanent upgrades** station in the hub to spend gold. Adjust **Rounds Per Arena** and **Boss Wave Interval** on the conductor for pacing.

| Weapon | How it works |
| --- | --- |
| Shatterbolt | Fires a projectile that bursts into six smaller shots by default (rollable) on impact or at max range. |
| Thread Beam | Hold fire for a continuous beam that deals light damage at intervals. |
| Chain Lightning | Hits the first target along your aim and can jump to three more nearby enemies. Walls block jumps. |
| Cinder Aura | Damages nearby enemies at intervals while equipped. |
| Orbit Ember | Circles the player while equipped and damages enemies near the orb. |
| Tracer Round | Fires a fast, long-range traveling projectile with a visible trail. |

## Edit the prototype

**StartMenu** is the first build scene, **Hub** is the physical staging area, **Standard** is the single standard-run scene, and **TestingGround** is the safe testing sandbox. HubController in Hub.unity configures launch hold time/radius; its stations and layout are defined in HubController and ArenaLayout.Hub. The initial arena is 41×29 cells with a fresh random seed for each run. Section portals generate new layouts during the same run.

Each wave starts with a fixed threat budget. A Chaser costs 2 threat and a Brute costs 5. The standard opening wave has six Chasers. Waves 2 and 3 each add one Interceptor or Spitter after the first two Chasers spawn. Successful spawns spend that amount. When no threat remains, clear the surviving enemies to start a 60-second loot break. Players can collect loot and inspect or swap nearby weapons during the break. Click **Start next round**, press **N**, or press controller **View / Select** to continue early. At section boundaries the physical portals replace the continue prompt and wait until a player enters one. Play resumes after the team resolves all queued level-up and reward choices. **Settings > Upgrade resume countdown (3s)** at the hub settings station or pause menu enables a single countdown after the last choice. It defaults to Off and saves across runs. The HUD shows the wave number, remaining spawn threat, and active enemies. Clear Wave 100 to win. Team XP levels still drive upgrades separately, and bonus objectives retain their own timers.

Keep Standard as the only normal arena and use TestAndDebug for repeatable tests. Use **Map Generation Controller** for room dimensions and the fixed seed, and **Level Conductor** for difficulty. Enable **Random Seed** on **Level Controller** to roll a fresh map seed on each load or restart. Copy the seed shown on the HUD into the map's **Seed** field and turn off **Random Seed** to replay that layout.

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
