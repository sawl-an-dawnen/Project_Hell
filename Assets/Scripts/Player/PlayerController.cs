using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace ProjectHell
{
    public sealed class PlayerController : MonoBehaviour
    {
        internal const float CollisionRadius = 0.3f;
        [SerializeField] private MonoBehaviour startingWeapon;
        [SerializeField] private MonoBehaviour[] weaponCatalog;
        [SerializeField, Min(1)] private int maxHealth = 7;
        [SerializeField, Min(0f)] private float moveSpeed = 5f;
        [SerializeField, Min(0.7f)] private float pickupRange = 3f;
        [SerializeField, Min(0.1f)] private float moveAcceleration = 26f;
        [SerializeField, Min(0.1f)] private float moveBraking = 20f;
        [SerializeField, Min(0f)] private float dashDistance = 2.6f;
        [SerializeField, Min(0.01f)] private float dashDuration = 0.16f;
        [SerializeField, Min(0f)] private float dashCooldown = 0.55f;
        [SerializeField, Range(0f, 45f)] private float dashSteeringLimit = 22f;
        [SerializeField, Min(0f)] private float dashSteeringSpeed = 270f;
        [SerializeField, Range(0f, 1f)] private float dashExitMomentum = 0.55f;
        [SerializeField, Min(0.05f)] private float dashGhostSpacing = 0.36f;
        [SerializeField, Min(0.01f)] private float dashGhostLifetime = 0.24f;
        [SerializeField, Min(0.05f)] private float bumperHoldDelay = 0.24f;

        private readonly WeaponLoadout loadout = new WeaponLoadout();
        private readonly LoadoutMenu loadoutMenu = new LoadoutMenu();
        private readonly int[] upgradeRanks = new int[(int)PlayerUpgrade.Count];
        private MapGenerationController map;
        private WeaponCombat combat;
        private LevelConductor conductor;
        private Camera arenaCamera;
        private Gamepad gamepad;
        private Vector2 facing = Vector2.right;
        private Vector2 moveVelocity;
        private Vector2 dashDirection;
        private float dashSteeringAngle;
        private float dashRemaining;
        private float dashReadyAt;
        private float distanceToGhost;
        private float damageReadyAt;
        private Transform aimMarker;
        private SpriteRenderer body;
        private Color playerColor;
        private int health;
        private int bumperHand = -1;
        private float bumperPressedAt;
        private bool bumperMenuOpen;

        public bool CanFight => health > 0 && !DeviceDisconnected;
        internal float PickupRange => pickupRange + upgradeRanks[(int)PlayerUpgrade.PickupRange];
        public bool DeviceDisconnected => gamepad != null && !gamepad.added;
        internal bool UsesKeyboard => gamepad == null;
        internal Gamepad AssignedGamepad => gamepad;
        public bool Invulnerable => dashRemaining > 0f;
        public Vector2 Velocity { get; private set; }
        public int WeaponPower => (EquippedWeapon(0)?.Power ?? 0) + (EquippedWeapon(1)?.Power ?? 0);
        internal int Health => health;
        internal string StartingWeaponName { get; private set; }
        internal int MaxHealth => maxHealth;
        internal Color PlayerColor => playerColor;
        internal string Condition => health <= 0 ? "Eliminated" : DeviceDisconnected ? "Reconnect with Start" :
            Invulnerable ? "Dashing" : Time.time < dashReadyAt ? "Dash recovering" : "Dash ready";

        internal void Initialize(MapGenerationController layout, WeaponCombat weaponCombat, LevelConductor encounters,
            Camera view, Gamepad pad, Color color, string selectedWeapon = null)
        {
            map = layout;
            combat = weaponCombat;
            conductor = encounters;
            arenaCamera = view;
            gamepad = pad;
            playerColor = color;
            health = maxHealth;
            loadout.Initialize(startingWeapon, weaponCatalog, selectedWeapon);
            StartingWeaponName = EquippedWeapon(1)?.DisplayName;
            body = SquareVisual.Create(transform, "Body", Vector2.zero, Vector2.one * 0.6f, color, 2);
            aimMarker = SquareVisual.Create(transform, "Aim", Vector2.zero, new Vector2(0.45f, 0.09f), color, 3).transform;
        }

        internal bool Uses(Gamepad pad) => gamepad == pad;
        internal IEnumerable<IWeapon> StartingWeaponOptions() => WeaponLoadout.StartingOptions(startingWeapon, weaponCatalog);
        internal void Rebind(Gamepad pad) => gamepad = pad;

        internal IWeapon EquippedWeapon(int hand) => loadout.Equipped(hand)?.Weapon;

        internal IEnumerable<IUpgrade> AcquisitionOptions() => loadout.AcquisitionOptions();
        internal bool LoadoutFull => loadout.IsFull;
        internal IReadOnlyList<WeaponLoadout.Entry> OwnedWeapons => loadout.Owned;
        internal int DamageBonus => upgradeRanks[(int)PlayerUpgrade.WeaponDamage];
        internal float WeaponCooldownScale => CooldownMultiplier(PlayerUpgrade.FireRate);
        private float MoveSpeed => moveSpeed * (1f + 0.1f * upgradeRanks[(int)PlayerUpgrade.Movement]);
        private float DashDistance => dashDistance * (1f + 0.1f * upgradeRanks[(int)PlayerUpgrade.DashDistance]);
        private float DashCooldown => dashCooldown * CooldownMultiplier(PlayerUpgrade.DashRecovery);

        internal IEnumerable<StatLine> ReadStats()
        {
            yield return new StatLine("Health", $"{health}/{maxHealth}");
            yield return new StatLine("Status", Condition);
            yield return new StatLine("Move speed", $"{MoveSpeed:0.##} units/s");
            yield return new StatLine("Acceleration / braking", $"{moveAcceleration:0.##} / {moveBraking:0.##} units/s²");
            yield return new StatLine("Pickup radius", $"{PickupRange:0.##} units");
            yield return new StatLine("Dash distance", $"{DashDistance:0.##} units");
            yield return new StatLine("Dash duration and invulnerability", $"{dashDuration:0.##} s");
            yield return new StatLine("Dash cooldown", $"{DashCooldown:0.##} s");
            yield return new StatLine("Dash steering limit and speed", $"{dashSteeringLimit:0.#}° / {dashSteeringSpeed:0.#}°/s");
            yield return new StatLine("Dash exit momentum", $"{dashExitMomentum:P0}");
            yield return new StatLine("Damage bonus", $"+{DamageBonus}");
            yield return new StatLine("Weapon cooldown modifier", $"{WeaponCooldownScale:P0} of weapon cooldown");
        }

        internal IEnumerable<StatLine> ReadUpgrades()
        {
            foreach (var entry in UpgradeSelection.Catalog)
            {
                int rank = upgradeRanks[(int)entry.Type];
                if (rank > 0)
                    yield return new StatLine(entry.Label, $"Rank {rank}/3");
            }
        }

        internal IEnumerable<IUpgrade> EquippedUpgrades()
        {
            for (int hand = 0; hand < 2; hand++)
                if (EquippedWeapon(hand) is IUpgradeableWeapon weapon)
                    foreach (IUpgrade upgrade in weapon.Upgrades)
                        if (upgrade.IsAvailable)
                            yield return upgrade;
        }

        internal bool LoadoutOpen => CanFight && !conductor.Ended && !conductor.Paused &&
            (UsesKeyboard ? IsKeyboardLoadoutHeld(Keyboard.current) : bumperMenuOpen);

        private static bool IsKeyboardLoadoutHeld(Keyboard keyboard) =>
            keyboard != null && (keyboard.ctrlKey.isPressed || keyboard.leftAltKey.isPressed || keyboard.tabKey.isPressed);

        internal void DrawLoadout(Rect area) => loadoutMenu.Draw(name, loadout, UsesKeyboard, bumperHand, area);

        internal void UpdateLoadoutPointer(Rect area)
        {
            if (LoadoutOpen && UsesKeyboard)
                loadoutMenu.UpdateMouse(loadout, area);
        }
        private void Update()
        {
            Velocity = Vector2.zero;
            if (!CanFight || conductor.Ended || conductor.Paused)
            {
                bumperHand = -1;
                bumperMenuOpen = false;
                loadoutMenu.Close();
                UpdateWeapons(false, false, false);
                return;
            }

            if (gamepad != null)
                UpdateBumperLoadout();

            bool managingLoadout = LoadoutOpen;
            if (!managingLoadout)
                loadoutMenu.Close();

            Keyboard keyboard = gamepad == null ? Keyboard.current : null;
            Mouse mouse = gamepad == null ? Mouse.current : null;
            Vector2 movement = gamepad != null ? gamepad.leftStick.ReadValue() : ReadMovement(keyboard);
            Vector2 aim = gamepad != null ? gamepad.rightStick.ReadValue() : Vector2.zero;
            if (mouse != null)
            {
                Vector2 screen = mouse.position.ReadValue();
                Vector2 cursor = arenaCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -arenaCamera.transform.position.z));
                aim = cursor - (Vector2)transform.position;
            }
            if (!managingLoadout && aim.sqrMagnitude > 0.0001f)
                facing = aim.normalized;

            if ((keyboard?.spaceKey.wasPressedThisFrame == true || gamepad?.buttonSouth.wasPressedThisFrame == true)
                && !managingLoadout && !Invulnerable && Time.time >= dashReadyAt)
            {
                dashDirection = movement.sqrMagnitude > 0.0001f ? movement.normalized : facing;
                dashSteeringAngle = 0f;
                dashRemaining = dashDuration;
                distanceToGhost = 0f;
            }

            Vector2 previousPosition = transform.position;
            float speed = MoveSpeed;
            if (Invulnerable)
            {
                float step = Mathf.Min(Time.deltaTime, dashRemaining);
                Vector2 lateral = Vector2.Perpendicular(dashDirection);
                float targetAngle = Vector2.Dot(movement, lateral) * dashSteeringLimit;
                float nextAngle = Mathf.MoveTowards(dashSteeringAngle, targetAngle, dashSteeringSpeed * step);
                float midpointAngle = (dashSteeringAngle + nextAngle) * 0.5f * Mathf.Deg2Rad;
                Vector2 heading = dashDirection * Mathf.Cos(midpointAngle) + lateral * Mathf.Sin(midpointAngle);
                dashSteeringAngle = nextAngle;
                float distance = DashDistance;
                Vector2 travel = heading * (distance / Mathf.Max(0.01f, dashDuration)) * step;
                Vector2 start = transform.position;
                Vector2 end = map.MoveDash(start, travel, CollisionRadius, out bool hitWall);
                transform.position = end;
                AddDashGhosts(start, end);
                dashRemaining = hitWall ? 0f : dashRemaining - step;
                if (!Invulnerable)
                {
                    moveVelocity = hitWall ? Vector2.zero : heading * (speed * dashExitMomentum);
                    dashReadyAt = Time.time + DashCooldown;
                }
            }
            else
            {
                Vector2 desired = movement * speed;
                float rate = movement.sqrMagnitude < 0.0001f || desired.sqrMagnitude < moveVelocity.sqrMagnitude
                    ? moveBraking
                    : moveAcceleration;
                moveVelocity = Vector2.MoveTowards(moveVelocity, desired, rate * Time.deltaTime);
                Vector2 travel = map.ApplyHazards(this, moveVelocity * combat.SlowFieldMultiplier(previousPosition)) * Time.deltaTime;
                if (!CanFight)
                    return;
                transform.position = map.Move(previousPosition, travel, CollisionRadius);
                Vector2 actual = (Vector2)transform.position - previousPosition;
                // Cancel drive into walls without carrying conveyor velocity into the next frame.
                if (Mathf.Abs(travel.x - actual.x) > 0.0001f && travel.x * moveVelocity.x > 0f)
                    moveVelocity.x = 0f;
                if (Mathf.Abs(travel.y - actual.y) > 0.0001f && travel.y * moveVelocity.y > 0f)
                    moveVelocity.y = 0f;
            }
            if (Time.deltaTime > 0f)
                Velocity = ((Vector2)transform.position - previousPosition) / Time.deltaTime;

            aimMarker.localPosition = facing * 0.49f;
            aimMarker.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg);
            body.color = Invulnerable ? Color.white : Time.time < damageReadyAt ? Color.Lerp(playerColor, Color.red, 0.5f) : playerColor;

            if (managingLoadout)
            {
                if (gamepad != null)
                    loadoutMenu.UpdateStick(loadout, aim);
                if (keyboard?.upArrowKey.wasPressedThisFrame == true || gamepad?.dpad.up.wasPressedThisFrame == true)
                    loadoutMenu.Navigate(loadout, -1);
                if (keyboard?.downArrowKey.wasPressedThisFrame == true || gamepad?.dpad.down.wasPressedThisFrame == true)
                    loadoutMenu.Navigate(loadout, 1);
                if (keyboard?.qKey.wasPressedThisFrame == true || gamepad?.buttonWest.wasPressedThisFrame == true ||
                    gamepad?.dpad.left.wasPressedThisFrame == true)
                    loadoutMenu.Assign(loadout, 0);
                if (keyboard?.eKey.wasPressedThisFrame == true || gamepad?.buttonNorth.wasPressedThisFrame == true ||
                    gamepad?.dpad.right.wasPressedThisFrame == true)
                    loadoutMenu.Assign(loadout, 1);
                if (keyboard?.xKey.wasPressedThisFrame == true || gamepad?.buttonEast.wasPressedThisFrame == true)
                    loadoutMenu.Assign(loadout, WeaponLoadout.Stowed);
                UpdateWeapons(false, false);
                return;
            }

            if (keyboard?.qKey.wasPressedThisFrame == true || gamepad?.dpad.left.wasPressedThisFrame == true ||
                gamepad?.buttonWest.wasPressedThisFrame == true)
                loadout.Cycle(0);
            if (keyboard?.eKey.wasPressedThisFrame == true || gamepad?.dpad.right.wasPressedThisFrame == true ||
                gamepad?.buttonNorth.wasPressedThisFrame == true)
                loadout.Cycle(1);
            UpdateWeapons(WantsToFire(mouse?.rightButton ?? gamepad?.leftTrigger),
                WantsToFire(mouse?.leftButton ?? gamepad?.rightTrigger));
        }

        private void UpdateBumperLoadout()
        {
            if (bumperHand < 0)
            {
                if (gamepad.leftShoulder.wasPressedThisFrame)
                    bumperHand = 0;
                else if (gamepad.rightShoulder.wasPressedThisFrame)
                    bumperHand = 1;
                else
                    return;

                bumperPressedAt = Time.unscaledTime;
            }

            ButtonControl bumper = bumperHand == 0 ? gamepad.leftShoulder : gamepad.rightShoulder;
            float heldTime = Time.unscaledTime - bumperPressedAt;
            if (bumper.wasReleasedThisFrame || !bumper.isPressed)
            {
                if (bumperMenuOpen)
                    loadoutMenu.EquipPending(loadout, bumperHand);
                else if (heldTime < bumperHoldDelay)
                    loadout.Cycle(bumperHand);

                bumperHand = -1;
                bumperMenuOpen = false;
            }
            else if (!bumperMenuOpen && heldTime >= bumperHoldDelay)
            {
                bumperMenuOpen = true;
                loadoutMenu.BeginHandSelection(loadout, bumperHand);
            }
        }

        public void TakeDamage(int amount)
        {
            if (amount <= 0 || !CanFight || Invulnerable || Time.time < damageReadyAt)
                return;
            health = Mathf.Max(0, health - amount);
            damageReadyAt = Time.time + 0.7f;
            if (health == 0)
            {
                body.enabled = false;
                aimMarker.gameObject.SetActive(false);
            }
        }

        internal bool CanUpgrade(PlayerUpgrade upgrade) => upgradeRanks[(int)upgrade] < 3;

        internal void ApplyUpgrade(PlayerUpgrade upgrade)
        {
            if (!CanUpgrade(upgrade))
                return;

            upgradeRanks[(int)upgrade]++;
            if (upgrade == PlayerUpgrade.Health)
            {
                maxHealth++;
                health++;
            }
        }

        private float CooldownMultiplier(PlayerUpgrade upgrade) => Mathf.Pow(0.9f, upgradeRanks[(int)upgrade]);

        internal int ReadUpgradeChoice(ref int highlight, int count)
        {
            if (UsesKeyboard)
            {
                Keyboard keyboard = Keyboard.current;
                if (keyboard?.digit1Key.wasPressedThisFrame == true)
                    return 0;
                if (keyboard?.digit2Key.wasPressedThisFrame == true)
                    return 1;
                return keyboard?.digit3Key.wasPressedThisFrame == true ? 2 : -1;
            }

            if (DeviceDisconnected)
                return -1;
            if (gamepad.dpad.down.wasPressedThisFrame)
                highlight = (highlight + 1) % count;
            if (gamepad.dpad.up.wasPressedThisFrame)
                highlight = (highlight + count - 1) % count;
            return gamepad.buttonSouth.wasPressedThisFrame ? highlight : -1;
        }

        private void AddDashGhosts(Vector2 start, Vector2 end)
        {
            Vector2 travel = end - start;
            float distance = travel.magnitude;
            if (distance <= 0.0001f)
                return;

            float spacing = Mathf.Max(0.05f, dashGhostSpacing);
            while (distanceToGhost < distance)
            {
                Vector2 sample = start + travel * (distanceToGhost / distance);
                DashGhost.Spawn(body, sample, playerColor, Mathf.Max(0.01f, dashGhostLifetime));
                distanceToGhost += spacing;
            }
            distanceToGhost -= distance;
        }

        private static Vector2 ReadMovement(Keyboard keyboard)
        {
            if (keyboard == null)
                return Vector2.zero;
            return Vector2.ClampMagnitude(new Vector2(
                (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0),
                (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0)), 1f);
        }

        private static bool WantsToFire(ButtonControl button) =>
            button != null && (button.isPressed || button.wasPressedThisFrame);

        private void UpdateWeapons(bool leftFiring, bool rightFiring, bool active = true)
        {
            WeaponLoadout.Entry left = loadout.Equipped(0);
            WeaponLoadout.Entry right = loadout.Equipped(1);
            var context = new WeaponContext(transform.position, facing, combat, DamageBonus);
            foreach (WeaponLoadout.Entry entry in loadout.Owned)
            {
                bool equipped = entry == left || entry == right;
                bool firing = active && (entry == left && leftFiring || entry == right && rightFiring);
                if (entry.Weapon is ISustainedWeapon sustained)
                {
                    firing |= active && equipped && sustained.Passive;
                    if (firing)
                        sustained.UpdateVisual(context);
                    else
                        sustained.StopVisual();
                }

                if (!firing || Time.time < entry.ReadyAt)
                    continue;
                entry.ReadyAt = Time.time + entry.Weapon.Cooldown * WeaponCooldownScale;
                entry.Weapon.Fire(context);
            }
        }
    }
}
