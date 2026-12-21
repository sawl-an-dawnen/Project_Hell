using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Serialization;

namespace ProjectHell
{
    public sealed class PlayerController : MonoBehaviour
    {
        internal const float CollisionRadius = 0.3f;
        [Header("Player Sprites")]
        [SerializeField] private Sprite head;
        [SerializeField] private Sprite bodySprite;
        [SerializeField] private Sprite leftArmSprite;
        [SerializeField] private Sprite rightArmSprite;
        [SerializeField] private Sprite leftLegMoveForward;
        [SerializeField] private Sprite leftLegMoveBack;
        [SerializeField] private Sprite rightLegMoveForward;
        [SerializeField] private Sprite rightLegMoveBack;
        [Header("Sprite Renderers")]
        [SerializeField] private SpriteRenderer headVisual;
        [FormerlySerializedAs("bodyVisual")]
        [SerializeField] private SpriteRenderer upperBodyVisual;
        [SerializeField] private LowerBodyMotion.Leg leftLeg = new LowerBodyMotion.Leg();
        [SerializeField] private LowerBodyMotion.Leg rightLeg = new LowerBodyMotion.Leg();
        [SerializeField] private SpriteRenderer leftArmVisual;
        [SerializeField] private SpriteRenderer rightArmVisual;
        [SerializeField] private SpriteRenderer leftWeaponVisual;
        [SerializeField] private SpriteRenderer rightWeaponVisual;
        [SerializeField, Range(0f, 90f)] private float torsoTwistLimit = 90f;
        [SerializeField, Range(0f, 90f)] private float armSwingLimit = 90f;
        [SerializeField, Min(0f)] private float aimAssistPadding = 0.25f;
        [SerializeField, Min(0.5f)] private float aimAssistDistance = 8f;
        [SerializeField, Range(0f, 15f)] private float turretAimAssistAngle = 3f;
        [SerializeField, Min(1f)] private float bodyTurnSpeed = 720f;
        [SerializeField, Min(1f)] private float armTurnSpeed = 1080f;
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
        [SerializeField] private Color dashGhostStartColor = new Color(0.45f, 0.9f, 1f, 0.56f);
        [SerializeField] private Color dashGhostEndColor = new Color(0.62f, 0.31f, 0.92f, 0f);
        [SerializeField] private Color scarfColor = new Color(0.78f, 0.13f, 0.24f, 1f);
        [SerializeField] private Vector2 scarfAnchor = new Vector2(-0.2f, 0f);
        [SerializeField, Min(0f)] private float scarfLength = 0.94f;
        [FormerlySerializedAs("scarfWidth")]
        [SerializeField, Min(0.01f)] private float scarfAttachedWidth = 0.125f;
        [SerializeField, Min(0.01f)] private float scarfTipWidth = 0.054f;

        private readonly WeaponLoadout loadout = new WeaponLoadout();
        private readonly int[] upgradeRanks = new int[(int)PlayerUpgrade.Count];
        private MapGenerationController map;
        private WeaponCombat combat;
        private LevelConductor conductor;
        private Camera arenaCamera;
        private Gamepad gamepad;
        private Vector2 facing = Vector2.right;
        private Vector2 leftAim = Vector2.right;
        private Vector2 rightAim = Vector2.right;
        private bool turretMode;
        private bool dashedThisFrame;
        private Vector2 previousPosition;
        private enum FirePattern { Forward, Split, FrontBack }
        private FirePattern firePattern;
        private bool mouseAimsLeft;
        private SpriteRenderer leftGuide;
        private SpriteRenderer rightGuide;
        private Vector2 moveVelocity;
        private Vector2 dashDirection;
        private float dashSteeringAngle;
        private float dashRemaining;
        private float dashReadyAt;
        private float distanceToGhost;
        private float damageReadyAt;
        private SpriteRenderer leftArm;
        private SpriteRenderer rightArm;
        private HeldWeaponArt leftWeaponArt;
        private HeldWeaponArt rightWeaponArt;
        private SpriteRenderer body;
        private Color bodyTint;
        private Vector3 bodyOffset;
        private Vector3 leftShoulderOffset;
        private Vector3 rightShoulderOffset;
        private Quaternion leftArmArtRotation;
        private Quaternion rightArmArtRotation;
        private Quaternion bodyPose;
        private Vector3 headOffset;
        private Quaternion headPose;
        private float lowerHeading;
        private float lowerTargetHeading;
        private float torsoTwist;
        private bool backpedaling;
        private LowerBodyMotion lowerBodyMotion;
        private ScarfTrail scarf;
        private float leftArmSwing;
        private float rightArmSwing;
        private Vector2 leftShotHeading = Vector2.right;
        private Vector2 rightShotHeading = Vector2.right;
        private Color playerColor;
        private int health;
        private readonly struct HeldWeaponArt
        {
            private readonly SpriteRenderer renderer;
            private readonly Sprite fallback;
            private readonly Vector3 offset;
            private readonly Quaternion restRotation;

            internal HeldWeaponArt(SpriteRenderer renderer, Transform root, Transform shoulder)
            {
                this.renderer = renderer;
                fallback = renderer != null ? renderer.sprite : null;
                offset = renderer != null ? root.InverseTransformPoint(renderer.transform.position) -
                    root.InverseTransformPoint(shoulder.position) : Vector3.zero;
                restRotation = renderer != null ? renderer.transform.localRotation : Quaternion.identity;
            }

            internal void Pose(IWeapon weapon, Transform shoulder, Vector2 heading)
            {
                if (renderer == null)
                    return;
                renderer.sprite = WeaponSpriteLibrary.Get(weapon, fallback);
                renderer.enabled = weapon != null && renderer.sprite != null;
                Quaternion aim = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, heading));
                renderer.transform.SetPositionAndRotation(shoulder.position + aim * offset, aim * restRotation);
            }
        }
        private int permanentDamage;
        private int permanentMovement;
        internal int Money { get; private set; }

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
            turretMode ? "Turret mode" : Invulnerable ? "Dashing" : Time.time < dashReadyAt ? "Dash recovering" : "Dash ready";

        internal void Initialize(MapGenerationController layout, WeaponCombat weaponCombat, LevelConductor encounters,
            Camera view, Gamepad pad, Color color, string selectedWeapon = null)
        {
            map = layout;
            combat = weaponCombat;
            conductor = encounters;
            arenaCamera = view;
            gamepad = pad;
            playerColor = color;
            maxHealth += GlobalProgression.Rank(0);
            permanentDamage = GlobalProgression.Rank(1);
            permanentMovement = GlobalProgression.Rank(2);
            health = maxHealth;
            loadout.Initialize(startingWeapon, weaponCatalog, selectedWeapon);
            StartingWeaponName = EquippedWeapon(1)?.DisplayName;
            ApplySprite(headVisual, head);
            ApplySprite(upperBodyVisual, bodySprite);
            ApplySprite(leftArmVisual, leftArmSprite);
            ApplySprite(rightArmVisual, rightArmSprite);
            if (headVisual != null)
            {
                headOffset = transform.InverseTransformPoint(headVisual.transform.position);
                headPose = Quaternion.Inverse(transform.rotation) * headVisual.transform.rotation;
            }
            body = upperBodyVisual != null && upperBodyVisual.sprite != null ? upperBodyVisual :
                SquareVisual.Create(transform, "Body Fallback", Vector2.zero, Vector2.one * 0.6f, color, 2);
            bodyTint = body.color;
            leftArm = CreateArm(leftArmVisual, "Left", 0.19f, Color.Lerp(color, Color.white, 0.45f));
            rightArm = CreateArm(rightArmVisual, "Right", -0.19f, color);
            leftWeaponArt = new HeldWeaponArt(leftWeaponVisual, transform, ArmPivot(leftArm, leftArmVisual));
            rightWeaponArt = new HeldWeaponArt(rightWeaponVisual, transform, ArmPivot(rightArm, rightArmVisual));
            leftGuide = SquareVisual.Create(transform, "Left Aim Guide", Vector2.zero, Vector2.zero,
                new Color(0.35f, 0.85f, 1f, 0.7f), 4);
            rightGuide = SquareVisual.Create(transform, "Right Aim Guide", Vector2.zero, Vector2.zero,
                new Color(1f, 0.78f, 0.35f, 0.7f), 4);
            bodyOffset = transform.InverseTransformPoint(body.transform.position);
            bodyPose = Quaternion.Inverse(transform.rotation) * body.transform.rotation;
            leftShoulderOffset = transform.InverseTransformPoint(ArmPivot(leftArm, leftArmVisual).position);
            rightShoulderOffset = transform.InverseTransformPoint(ArmPivot(rightArm, rightArmVisual).position);
            leftArmArtRotation = leftArm == leftArmVisual
                ? Quaternion.Inverse(transform.rotation) * leftArm.transform.rotation : Quaternion.identity;
            rightArmArtRotation = rightArm == rightArmVisual
                ? Quaternion.Inverse(transform.rotation) * rightArm.transform.rotation : Quaternion.identity;
            lowerBodyMotion = new LowerBodyMotion(transform, leftLeg, rightLeg);
            leftLeg?.SetPoses(leftLegMoveForward, leftLegMoveBack);
            rightLeg?.SetPoses(rightLegMoveForward, rightLegMoveBack);
            if (scarfLength > 0f)
            {
                scarf = new ScarfTrail(transform, scarfLength, scarfAttachedWidth, scarfTipWidth, scarfColor, body.sortingOrder - 1);
                UpdateScarf(Quaternion.identity);
            }
        }

        private static void ApplySprite(SpriteRenderer renderer, Sprite sprite)
        {
            if (renderer != null && sprite != null)
                renderer.sprite = sprite;
        }

        private SpriteRenderer CreateArm(SpriteRenderer artwork, string side, float offset, Color color)
        {
            if (artwork != null && artwork.sprite != null)
                return artwork;

            Transform pivot = artwork != null ? artwork.transform : new GameObject(side + " Arm Fallback").transform;
            if (artwork == null)
            {
                pivot.SetParent(transform, false);
                pivot.localPosition = new Vector2(0.12f, offset);
            }
            return SquareVisual.Create(pivot, "Aim", new Vector2(0.21f, 0f), new Vector2(0.42f, 0.07f), color, 3);
        }

        private static Transform ArmPivot(SpriteRenderer arm, SpriteRenderer artwork) =>
            artwork != null ? artwork.transform : arm.transform.parent;

        private float LocalHeading(Vector2 direction)
        {
            Vector3 local = transform.InverseTransformDirection(direction);
            return Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
        }

        private void UpdateBodyPose(bool dashing, Vector2? cursor)
        {
            bool frontBack = !turretMode && firePattern == FirePattern.FrontBack;
            bool leftShoulderAboveRight = leftShoulderOffset.y >= rightShoulderOffset.y;
            Vector2 torsoAim = turretMode ? leftAim + rightAim : facing;
            if (frontBack)
                torsoAim = Vector2.Perpendicular(rightAim) * (leftShoulderAboveRight ? 1f : -1f);

            bool moving = Velocity.sqrMagnitude > 0.0025f;
            if (moving)
            {
                float forward = Vector2.Dot(Velocity.normalized, frontBack ? torsoAim : facing);
                backpedaling = frontBack ? forward < 0f :
                    !dashing && (backpedaling ? forward < -0.35f : forward < -0.65f);
                lowerTargetHeading = LocalHeading(backpedaling ? -Velocity : Velocity);
            }
            else
            {
                backpedaling = false;
            }

            if (torsoAim.sqrMagnitude < 0.01f)
            {
                torsoAim = Vector2.Perpendicular(rightAim);
                // Opposing arms have two valid stances. Keep the one closer to the current torso.
                if (Mathf.Abs(Mathf.DeltaAngle(lowerHeading + torsoTwist, LocalHeading(torsoAim))) > 90f)
                    torsoAim = -torsoAim;
            }
            float torsoHeading = LocalHeading(torsoAim);
            if (turretMode)
            {
                float turn = Mathf.DeltaAngle(lowerHeading, torsoHeading);
                // Pivot the hips in place once the aim leaves the comfortable part of the twist arc.
                float comfortableTwist = torsoTwistLimit * 0.5f;
                lowerTargetHeading = torsoHeading - Mathf.Clamp(turn, -comfortableTwist, comfortableTwist);
            }

            float turnStep = bodyTurnSpeed * Time.deltaTime;
            lowerHeading = Mathf.MoveTowardsAngle(lowerHeading, lowerTargetHeading, turnStep);
            if (frontBack)
            {
                // Keep the shoulders on their firing sides even while the hips turn into the stance.
                lowerHeading = torsoHeading + Mathf.Clamp(Mathf.DeltaAngle(torsoHeading, lowerHeading),
                    -torsoTwistLimit, torsoTwistLimit);
                torsoTwist = Mathf.DeltaAngle(lowerHeading, torsoHeading);
            }
            else
            {
                float twist = Mathf.Clamp(Mathf.DeltaAngle(lowerHeading, torsoHeading), -torsoTwistLimit, torsoTwistLimit);
                torsoTwist = Mathf.MoveTowards(torsoTwist, twist, turnStep);
            }
            float upperHeading = lowerHeading + torsoTwist;

            lowerBodyMotion.Update(dashing ? Vector2.zero : Velocity, backpedaling, Quaternion.Euler(0f, 0f, lowerHeading));
            SetBodyLayer(body.transform, bodyOffset, bodyPose, upperHeading);
            if (headVisual != null)
                SetBodyLayer(headVisual.transform, headOffset, headPose, upperHeading);

            Quaternion heading = Quaternion.Euler(0f, 0f, upperHeading);
            Transform leftPivot = ArmPivot(leftArm, leftArmVisual);
            Transform rightPivot = ArmPivot(rightArm, rightArmVisual);
            leftPivot.position = transform.TransformPoint(heading * leftShoulderOffset);
            rightPivot.position = transform.TransformPoint(heading * rightShoulderOffset);
            UpdateScarf(heading);
            Vector2? sharedTarget = null;
            if (!turretMode && firePattern == FirePattern.Forward)
            {
                sharedTarget = cursor;
                if (!UsesKeyboard)
                {
                    float halfWidth = Vector2.Distance(leftPivot.position, rightPivot.position) * 0.5f + aimAssistPadding;
                    sharedTarget = combat.FindAimAssistPoint(transform.position, facing, leftPivot.position,
                        rightPivot.position, halfWidth, aimAssistDistance);
                }
            }

            Vector2? leftTarget = turretMode && mouseAimsLeft ? cursor : sharedTarget;
            Vector2? rightTarget = turretMode && !mouseAimsLeft ? cursor : sharedTarget;
            if (frontBack)
            {
                leftArmSwing = leftShoulderAboveRight ? 90f : -90f;
                rightArmSwing = -leftArmSwing;
                leftShotHeading = leftAim;
                rightShotHeading = rightAim;
            }
            else
            {
                leftShotHeading = PoseAndAimArm(leftPivot, leftAim, leftTarget, upperHeading, ref leftArmSwing);
                rightShotHeading = PoseAndAimArm(rightPivot, rightAim, rightTarget, upperHeading, ref rightArmSwing);
            }
            if (turretMode && UsesKeyboard)
            {
                if (mouseAimsLeft)
                    rightShotHeading = rightAim;
                else
                    leftShotHeading = leftAim;
            }
            if (turretMode && turretAimAssistAngle > 0f)
            {
                bool assistLeft = UsesKeyboard ? mouseAimsLeft && cursor.HasValue :
                    gamepad.leftStick.ReadValue().sqrMagnitude > 0.0001f;
                bool assistRight = UsesKeyboard ? !mouseAimsLeft && cursor.HasValue :
                    gamepad.rightStick.ReadValue().sqrMagnitude > 0.0001f;
                if (assistLeft)
                    leftShotHeading = combat.AssistTurretAim(leftPivot.position, leftShotHeading, turretAimAssistAngle, aimAssistDistance);
                if (assistRight)
                    rightShotHeading = combat.AssistTurretAim(rightPivot.position, rightShotHeading, turretAimAssistAngle, aimAssistDistance);
            }
            leftPivot.rotation = ArmArtRotation(leftShotHeading, leftArmArtRotation);
            rightPivot.rotation = ArmArtRotation(rightShotHeading, rightArmArtRotation);
            leftWeaponArt.Pose(EquippedWeapon(0), leftPivot, leftShotHeading);
            rightWeaponArt.Pose(EquippedWeapon(1), rightPivot, rightShotHeading);
        }

        private Quaternion ArmArtRotation(Vector2 direction, Quaternion restRotation) =>
            transform.rotation * Quaternion.Euler(0f, 0f, LocalHeading(direction)) * restRotation;

        private void UpdateScarf(Quaternion heading)
        {
            Vector2 anchor = transform.TransformPoint(heading * (bodyOffset + (Vector3)scarfAnchor));
            Vector2 forward = transform.rotation * heading * Vector3.right;
            scarf?.Update(anchor, forward.normalized, Velocity);
        }

        private void SetBodyLayer(Transform layer, Vector3 offset, Quaternion pose, float angle)
        {
            Quaternion heading = Quaternion.Euler(0f, 0f, angle);
            layer.SetPositionAndRotation(transform.TransformPoint(heading * offset), transform.rotation * heading * pose);
        }

        private Vector2 PoseArm(Vector2 aim, float upperHeading, ref float swing)
        {
            float desiredSwing = Mathf.Clamp(Mathf.DeltaAngle(upperHeading, LocalHeading(aim)), -armSwingLimit, armSwingLimit);
            swing = Mathf.MoveTowards(swing, desiredSwing, armTurnSpeed * Time.deltaTime);
            return transform.rotation * Quaternion.Euler(0f, 0f, upperHeading + swing) * Vector3.right;
        }

        private Vector2 PoseAndAimArm(Transform pivot, Vector2 aim, Vector2? target, float upperHeading, ref float swing)
        {
            Vector2 direction = target.HasValue ? target.Value - (Vector2)pivot.position : Vector2.zero;
            bool hasTargetDirection = direction.sqrMagnitude > 0.00000001f;
            if (hasTargetDirection)
                direction.Normalize();
            Vector2 posedHeading = PoseArm(hasTargetDirection ? direction : aim, upperHeading, ref swing);
            return hasTargetDirection ? direction : posedHeading;
        }

        private Vector2 MouseWorldPosition(Mouse mouse)
        {
            Vector2 screen = mouse.position.ReadValue();
            return arenaCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -arenaCamera.transform.position.z));
        }

        internal bool Uses(Gamepad pad) => gamepad == pad;
        internal IEnumerable<IWeapon> StartingWeaponOptions() => WeaponLoadout.StartingOptions(startingWeapon, weaponCatalog);
        internal void Rebind(Gamepad pad) => gamepad = pad;

        internal IWeapon EquippedWeapon(int hand) => loadout.Equipped(hand)?.Weapon;

        internal WeaponLoadout.Entry EquippedEntry(int hand) => loadout.Equipped(hand);

        internal void EnterArena(Vector2 position)
        {
            UpdateWeapons(false, false, false);
            transform.position = position;
            moveVelocity = Velocity = Vector2.zero;
            dashRemaining = 0f;
            if (conductor.InHeavenShop)
                turretMode = false;
            scarf?.Reset();
        }
        internal WeaponLoadout.Entry RollWeapon(System.Random random, GameObject owner, WeaponRarity rarity,
            ISet<string> excludedNames = null) => loadout.RollWeapon(random, owner, rarity, excludedNames);
        internal WeaponLoadout.Entry SwapWeapon(WeaponLoadout.Entry entry, int hand) => loadout.Swap(entry, hand);
        internal void AddMoney(int amount) => Money += amount;
        internal bool BuyHealing()
        {
            if (Money < 4 || health >= maxHealth)
                return false;
            Money -= 4;
            health = Mathf.Min(maxHealth, health + 2);
            return true;
        }
        internal int DamageBonus => permanentDamage + upgradeRanks[(int)PlayerUpgrade.WeaponDamage];
        internal float WeaponCooldownScale => CooldownMultiplier(PlayerUpgrade.FireRate);
        private float MoveSpeed => moveSpeed * (1f + 0.05f * permanentMovement + 0.1f * upgradeRanks[(int)PlayerUpgrade.Movement]);
        private float DashDistance => dashDistance * (1f + 0.1f * upgradeRanks[(int)PlayerUpgrade.DashDistance]);
        private float DashCooldown => dashCooldown * CooldownMultiplier(PlayerUpgrade.DashRecovery);

        internal IEnumerable<StatLine> ReadStats()
        {
            yield return new StatLine("Health", $"{health}/{maxHealth}");
            yield return new StatLine("Run money", $"{Money}");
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

        private void Update()
        {
            Velocity = Vector2.zero;
            if (!CanFight || conductor.Ended || conductor.Paused)
            {
                leftGuide.enabled = rightGuide.enabled = false;
                UpdateWeapons(false, false, false);
                return;
            }

            Keyboard keyboard = gamepad == null ? Keyboard.current : null;
            Mouse mouse = gamepad == null ? Mouse.current : null;
            Vector2 movement = gamepad != null ? gamepad.leftStick.ReadValue() : ReadMovement(keyboard);
            Vector2 aim = gamepad != null ? gamepad.rightStick.ReadValue() : Vector2.zero;
            bool inShop = conductor.InHeavenShop;
            if (inShop && (keyboard?.gKey.wasPressedThisFrame == true || gamepad?.buttonSouth.wasPressedThisFrame == true))
                conductor.BuyNearby(this);
            bool toggleTurret = keyboard?.tKey.wasPressedThisFrame == true ||
                gamepad?.rightStickButton.wasPressedThisFrame == true;
            if (keyboard?.qKey.wasPressedThisFrame == true || gamepad?.leftShoulder.wasPressedThisFrame == true)
                conductor.PickUpWeapon(this, 0);
            else if (keyboard?.eKey.wasPressedThisFrame == true || gamepad?.rightShoulder.wasPressedThisFrame == true)
                conductor.PickUpWeapon(this, 1);
            if (toggleTurret && !Invulnerable && !inShop)
            {
                turretMode = !turretMode;
                moveVelocity = Vector2.zero;
                if (turretMode)
                {
                    lowerTargetHeading = lowerHeading;
                    mouseAimsLeft = false;
                    leftAim = leftShotHeading;
                    rightAim = rightShotHeading;
                }
            }
            if (mouse != null)
                aim = MouseWorldPosition(mouse) - (Vector2)transform.position;
            if (turretMode)
            {
                if (UsesKeyboard)
                {
                    if (mouse?.middleButton.wasPressedThisFrame == true)
                    {
                        if (mouseAimsLeft)
                            leftAim = leftShotHeading;
                        else
                            rightAim = rightShotHeading;
                        mouseAimsLeft = !mouseAimsLeft;
                    }
                    Transform pivot = mouseAimsLeft ? ArmPivot(leftArm, leftArmVisual) : ArmPivot(rightArm, rightArmVisual);
                    Vector2 handAim = aim + (Vector2)(transform.position - pivot.position);
                    if (mouse != null && handAim.sqrMagnitude > 0.0001f)
                    {
                        if (mouseAimsLeft)
                            leftAim = handAim.normalized;
                        else
                            rightAim = handAim.normalized;
                    }
                }
                else
                {
                    if (movement.sqrMagnitude > 0.0001f)
                        leftAim = movement.normalized;
                    if (aim.sqrMagnitude > 0.0001f)
                        rightAim = aim.normalized;
                }
            }
            else
            {
                if (keyboard?.fKey.wasPressedThisFrame == true || gamepad?.buttonEast.wasPressedThisFrame == true)
                    firePattern = (FirePattern)(((int)firePattern + 1) % 3);
                if (aim.sqrMagnitude > 0.0001f)
                    facing = aim.normalized;
                leftAim = firePattern == FirePattern.FrontBack ? -facing : facing;
                rightAim = facing;
                if (firePattern == FirePattern.Split)
                {
                    leftAim = Quaternion.Euler(0f, 0f, 18f) * facing;
                    rightAim = Quaternion.Euler(0f, 0f, -18f) * facing;
                }
            }

            if ((keyboard?.spaceKey.wasPressedThisFrame == true || gamepad?.buttonSouth.wasPressedThisFrame == true)
                && !turretMode && !inShop && !Invulnerable && Time.time >= dashReadyAt)
            {
                dashDirection = movement.sqrMagnitude > 0.0001f ? movement.normalized : facing;
                dashSteeringAngle = 0f;
                dashRemaining = dashDuration;
                distanceToGhost = 0f;
            }

            previousPosition = transform.position;
            dashedThisFrame = Invulnerable;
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
                dashRemaining = hitWall ? 0f : dashRemaining - step;
                if (!Invulnerable)
                {
                    moveVelocity = hitWall ? Vector2.zero : heading * (speed * dashExitMomentum);
                    dashReadyAt = Time.time + DashCooldown;
                }
            }
            else if (turretMode)
            {
                map.ApplyHazards(this, Vector2.zero);
                if (!CanFight)
                    return;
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
        }

        private void LateUpdate()
        {
            if (!CanFight || conductor.Ended || conductor.Paused)
                return;

            Mouse mouse = UsesKeyboard ? Mouse.current : null;
            // The camera has finished following and zooming for this frame.
            Vector2? cursor = mouse != null ? MouseWorldPosition(mouse) : (Vector2?)null;
            UpdateBodyPose(dashedThisFrame, cursor);
            UpdateAimGuide(leftGuide, ArmPivot(leftArm, leftArmVisual), leftShotHeading);
            UpdateAimGuide(rightGuide, ArmPivot(rightArm, rightArmVisual), rightShotHeading);
            if (dashedThisFrame)
                AddDashGhosts(previousPosition, transform.position);
            body.color = Invulnerable ? Color.white : Time.time < damageReadyAt ? Color.Lerp(bodyTint, Color.red, 0.5f) : bodyTint;

            UpdateWeapons(WantsToFire(mouse?.rightButton ?? gamepad?.leftTrigger),
                WantsToFire(mouse?.leftButton ?? gamepad?.rightTrigger), !conductor.InHeavenShop);
        }

        private void UpdateAimGuide(SpriteRenderer guide, Transform pivot, Vector2 heading)
        {
            guide.enabled = true;
            Vector2 origin = pivot.position;
            WeaponCombat.SetLine(guide, origin, combat.AimRayEnd(origin, heading), 0.025f);
        }

        internal string AimStatus
        {
            get
            {
                if (turretMode)
                    return UsesKeyboard ? (mouseAimsLeft ? "Turret · Mouse aims left" : "Turret · Mouse aims right") : "Turret · Dual stick";
                return firePattern == FirePattern.FrontBack ? "Front / Back" : firePattern.ToString();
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
                if (headVisual != null)
                    headVisual.enabled = false;
                lowerBodyMotion.Hide();
                scarf?.Hide();
                leftArm.enabled = rightArm.enabled = false;
                if (leftWeaponVisual != null)
                    leftWeaponVisual.enabled = false;
                if (rightWeaponVisual != null)
                    rightWeaponVisual.enabled = false;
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
                if (keyboard?.digit3Key.wasPressedThisFrame == true)
                    return 2;
                if (keyboard?.digit4Key.wasPressedThisFrame == true)
                    return 3;
                return keyboard?.digit5Key.wasPressedThisFrame == true ? 4 : -1;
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
                DashGhost.Spawn(body, sample, dashGhostStartColor, dashGhostEndColor, Mathf.Max(0.01f, dashGhostLifetime));
                if (headVisual != null && headVisual.sprite != null)
                    DashGhost.Spawn(headVisual, sample, dashGhostStartColor, dashGhostEndColor, Mathf.Max(0.01f, dashGhostLifetime));
                lowerBodyMotion.SpawnGhosts(sample, dashGhostStartColor, dashGhostEndColor, Mathf.Max(0.01f, dashGhostLifetime));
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
            for (int hand = 0; hand < 2; hand++)
            {
                bool isLeft = hand == 0;
                WeaponLoadout.Entry entry = loadout.Equipped(hand);
                if (entry == null)
                    continue;
                Vector2 origin = isLeft ? ArmPivot(leftArm, leftArmVisual).position : ArmPivot(rightArm, rightArmVisual).position;
                var context = new WeaponContext(origin, isLeft ? leftShotHeading : rightShotHeading, combat, DamageBonus, transform.position);
                var sustained = entry.Weapon as ISustainedWeapon;
                bool requested = active && ((isLeft ? leftFiring : rightFiring) || sustained?.Passive == true);
                bool firing = entry.FireState.CanSustain(requested, Time.time);
                if (sustained != null)
                {
                    if (firing)
                        sustained.UpdateVisual(context);
                    else
                        sustained.StopVisual();
                }

                if (!firing || !entry.FireState.TryFire(Time.time, entry.Weapon.Cooldown * WeaponCooldownScale))
                    continue;
                entry.Weapon.Fire(context);
            }
        }
    }
}
