using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    public sealed class LevelConductor : MonoBehaviour
    {
        [SerializeField] private EnemyController[] enemyPrefabs;
        [SerializeField, Min(4)] private int activeEnemyCap = 24;
        [SerializeField, Min(1)] private int maxWaves = 100;
        [SerializeField] private int[] waveThreatBudgets = { 12, 15, 19, 24 };
        [SerializeField, Min(0)] private int additionalThreatPerWave = 6;
        [SerializeField, Min(1)] private int startingThreatTier = 3;
        [SerializeField, Min(1)] private int wavesPerThreatTier = 1;
        [SerializeField, Min(1)] private int enemiesPerBatch = 3;
        [SerializeField, Min(0.25f)] private float spawnInterval = 2f;
        [SerializeField, Min(0f)] private float intermission = 60f;
        [SerializeField, Min(1)] private int roundsPerArena = 10;
        [SerializeField, HideInInspector] private WeaponRarityWeights weaponRarityWeights = new WeaponRarityWeights();
        [SerializeField, HideInInspector] private WeaponGenerationSettings weaponGenerationSettings = new WeaponGenerationSettings();
        [SerializeField] private WeaponGenerationConfig weaponGenerationConfig;
        [SerializeField, Min(0)] private int weaponLotteryCost = 12;
        [SerializeField, Min(0)] private int lotteryPriceIncrease = 4;
        [SerializeField, Min(0)] private int featuredWeaponBaseCost = 18;
        [SerializeField, Min(0)] private int featuredWeaponPriceStep = 6;
        [SerializeField] private WeaponRarity featuredMinimumRarity = WeaponRarity.Rare;
        [SerializeField, Min(0)] private int featuredRarityBonus = 1;
        [SerializeField, Min(0)] private int featuredLevelBonus = 1;
        [SerializeField] private EnemyController bossPrefab;
        [SerializeField, Min(1)] private int bossWaveInterval = 20;

        private readonly List<EnemyController> enemies = new List<EnemyController>();
        private readonly List<EnemyController> wavePrefabs = new List<EnemyController>();
        private readonly TeamProgression progression = new TeamProgression();
        private readonly List<DroppedWeapon> droppedWeapons = new List<DroppedWeapon>();
        private sealed class DroppedWeapon
        {
            public WeaponLoadout.Entry Entry;
            public SpriteRenderer Marker;
            public int ExpiresAfterWave;
        }
        private ExperiencePickups pickups;
        private WeaponCombat combat;
        private BonusObjectives bonus;
        private bool hellRewards;
        private int sectionStartRound;
        private SpriteRenderer heavenPortal;
        private SpriteRenderer hellPortal;
        private readonly HashSet<PlayerController> portalOccupantsAtSpawn = new HashSet<PlayerController>();
        private HeavenShop shop;
        private static readonly Vector2 HeavenPosition = new Vector2(-2f, 1.5f);
        private static readonly Vector2 HellPosition = new Vector2(2f, 1.5f);
        private static readonly Color HeavenColor = new Color(0.55f, 0.82f, 1f);
        private static readonly Color HellColor = new Color(1f, 0.3f, 0.23f);
        private MapGenerationController map;
        private IReadOnlyList<PlayerController> players;
        private System.Random random;
        private System.Random lootRandom;
        private float elapsed;
        private float nextWave = 2f;
        private float nextBatch;
        private WaveThreatBudget threatBudget;
        private EnemyController openingSpecial;
        private int openingSpawnsBeforeSpecial;
        private bool elitePending;
        private int wave;
        private bool ended;
        private bool bossWave;
        private EnemyController activeBoss;

        public IReadOnlyList<EnemyController> Enemies => enemies;
        internal IReadOnlyList<PlayerController> Players => players;
        public int TeamLevel => progression.Level;
        internal WeaponGenerationSettings GenerationSettings => weaponGenerationConfig != null
            ? weaponGenerationConfig.Settings : weaponGenerationSettings ??= new WeaponGenerationSettings();
        public int ThreatThreshold => startingThreatTier + Mathf.Max(0, wave - 1) / Mathf.Max(1, wavesPerThreatTier);
        public bool Ended => ended;
        internal bool Paused { get; set; }
        internal bool TestingMode { get; private set; }
        internal int TestWeaponLevel { get; private set; } = 1;
        internal bool TestInvulnerable { get; set; }
        internal long TestDamage { get; private set; }
        internal int TestKills { get; private set; }
        internal int TestCriticalHits { get; private set; }
        internal TeamProgression Progression => progression;
        internal int WavesCleared { get; private set; }
        internal int CurrentWave => wave;
        internal int DroppedWeaponCount => droppedWeapons.Count;
        internal bool WaveInProgress => threatBudget != null;
        internal bool BetweenWaves => !ended && threatBudget == null && wave > 0;
        private bool SectionCleared => BetweenWaves && wave < maxWaves && wave > sectionStartRound &&
            (wave - sectionStartRound >= Mathf.Max(1, roundsPerArena) || IsBossWave(wave));
        internal bool CanSkipLootBreak => BetweenWaves && !Paused && !SectionCleared && !InHeavenShop;
        internal bool PortalsReady => heavenPortal != null;
        internal bool InHeavenShop => shop != null;
        internal ObjectiveMarker HeavenTarget => new ObjectiveMarker(HeavenPosition, "Heaven", HeavenColor);
        internal ObjectiveMarker HellTarget => new ObjectiveMarker(HellPosition, "Hell", HellColor);
        internal bool FinalLootBreak => BetweenWaves && wave >= maxWaves;
        internal int EnemiesDefeated { get; private set; }
        internal int MaxWaves => maxWaves;
        internal int LotteryPrice(int rolls) => PriceWithIncrease(weaponLotteryCost, lotteryPriceIncrease, rolls);
        internal int FeaturedPrice(int stand) => PriceWithIncrease(featuredWeaponBaseCost, featuredWeaponPriceStep, stand);

        private static int PriceWithIncrease(int start, int increase, int count) =>
            (int)System.Math.Min(int.MaxValue, (long)Mathf.Max(0, start) + (long)Mathf.Max(0, increase) * count);
        internal float Elapsed => elapsed;
        public string Status => WaveStatus;
        private string WaveStatus => InHeavenShop ? "Heaven · Merchant shop"
            : PortalsReady ? $"Round {wave} cleared · Heaven and Hell portals open"
            : BetweenWaves
            ? $"{(FinalLootBreak ? "Final loot break" : $"Round {wave} cleared · Loot break")} · {Mathf.CeilToInt(Mathf.Max(0f, nextWave - elapsed))}s"
            : threatBudget == null
            ? $"Round {wave + 1}/{maxWaves} in {Mathf.CeilToInt(Mathf.Max(0f, nextWave - elapsed))}s"
            : $"Round {wave}/{maxWaves}   |   Threat {threatBudget.Remaining}/{threatBudget.Total}   |   Enemies {enemies.Count}" +
                (hellRewards ? "   |   Hell rewards ×2" : "");
        public string Result { get; private set; } = "";
        internal string BossStatus => activeBoss != null ? $"{bossPrefab.name}   |   HP {activeBoss.Health}/{activeBoss.MaxHealth}" :
            bossWave && threatBudget?.Reserved > 0 ? "Boss incoming" :
            threatBudget == null && wave < maxWaves && IsBossWave(wave + 1) ? "Boss in the next round" : "";
        internal string Objective => bonus.Status;
        internal ObjectiveMarker? BonusTarget => bonus.Target;

        internal void Initialize(MapGenerationController layout, IReadOnlyList<PlayerController> roster,
            ExperiencePickups experiencePickups, WeaponCombat weapons)
        {
            map = layout;
            players = roster;
            pickups = experiencePickups;
            combat = weapons;
            bonus = new BonusObjectives(transform, map, players, enemies, progression, RewardObjectiveWeapon);
            random = new System.Random(unchecked(map.Seed + 431));
            lootRandom = new System.Random(unchecked(map.Seed + 577));
        }

        internal void InitializeTesting(MapGenerationController layout, IReadOnlyList<PlayerController> roster, WeaponCombat weapons)
        {
            TestingMode = true;
            map = layout;
            players = roster;
            combat = weapons;
        }

        internal IEnumerable<EnemyController> TestingCatalog()
        {
            var seen = new HashSet<EnemyController>();
            if (enemyPrefabs != null)
                foreach (var prefab in enemyPrefabs)
                    if (prefab != null && seen.Add(prefab)) yield return prefab;
            if (bossPrefab != null && seen.Add(bossPrefab)) yield return bossPrefab;
        }

        internal void SetTestWeaponLevel(int level)
        {
            if (TestingMode) TestWeaponLevel = Mathf.Clamp(level, 1, 1000);
        }

        internal WeaponLoadout.Entry SpawnTestWeapon(PlayerController player, string weaponName, WeaponRarity? rarity, System.Random random)
        {
            if (!TestingMode || player == null) return null;
            bool inRoster = false;
            foreach (var member in players)
                if (member == player) { inRoster = true; break; }
            if (!inRoster) return null;
            var points = map.ObjectivePoints(player.transform.position);
            int index = points.FindIndex(point =>
            {
                foreach (var member in players)
                    if (((Vector2)member.transform.position - point).sqrMagnitude < 4f) return false;
                foreach (var enemy in enemies)
                    if (((Vector2)enemy.transform.position - point).sqrMagnitude < 2.25f) return false;
                return true;
            });
            if (index < 0) return null;
            var entry = player.CreateTestWeapon(weaponName, gameObject, rarity ?? RollRarity(random), random);
            if (entry == null) return null;
            // Only replace stock after a valid new weapon has been created.
            // Equipped entries are not part of droppedWeapons, including the other player's.
            ClearTestWeapons();
            LeaveWeapon(entry, points[index]);
            return entry;
        }

        internal void ClearTestWeapons()
        {
            if (!TestingMode) return;
            for (int i = droppedWeapons.Count - 1; i >= 0; i--)
                ExpireDroppedWeapon(i);
        }

        internal IEnumerable<(WeaponLoadout.Entry Entry, Vector2 Position)> TestGroundWeapons()
        {
            if (!TestingMode) yield break;
            foreach (var drop in droppedWeapons) yield return (drop.Entry, (Vector2)drop.Marker.transform.position);
        }

        internal int SpawnTestEnemies(EnemyController prefab, Vector2 origin, bool stationary, int count)
        {
            if (!TestingMode || prefab == null) return 0;
            var points = map.ObjectivePoints(origin);
            Vector2 desired = origin + Vector2.up * 4f;
            points.Sort((a, b) => (a - desired).sqrMagnitude.CompareTo((b - desired).sqrMagnitude));
            int spawned = 0;
            foreach (Vector2 point in points)
            {
                if (spawned >= count || enemies.Count >= 128) break;
                bool clear = true;
                foreach (var player in players)
                    if (((Vector2)player.transform.position - point).sqrMagnitude < 6.25f) { clear = false; break; }
                if (!clear) continue;
                foreach (var enemy in enemies)
                    if (((Vector2)enemy.transform.position - point).sqrMagnitude < 1.44f) { clear = false; break; }
                if (!clear) continue;

                var instance = Instantiate(prefab, point, Quaternion.identity, transform);
                instance.Initialize(map, players, combat);
                instance.SetStationaryTestTarget(stationary);
                instance.TestDamageApplied += RecordTestDamage;
                instance.Defeated += OnTestDefeated;
                enemies.Add(instance);
                combat.RegisterEnemy(instance);
                spawned++;
            }
            return spawned;
        }

        private void RecordTestDamage(int amount, bool critical)
        {
            TestDamage += amount;
            if (critical) TestCriticalHits++;
        }

        private void OnTestDefeated(EnemyController enemy)
        {
            enemy.Defeated -= OnTestDefeated;
            enemy.TestDamageApplied -= RecordTestDamage;
            enemies.Remove(enemy);
            combat.UnregisterEnemy(enemy);
            TestKills++;
        }

        internal void ClearTestEnemies()
        {
            if (!TestingMode) return;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var enemy = enemies[i];
                enemy.Defeated -= OnTestDefeated;
                enemy.TestDamageApplied -= RecordTestDamage;
                combat.UnregisterEnemy(enemy);
                enemy.gameObject.SetActive(false);
                Destroy(enemy.gameObject);
            }
            enemies.Clear();
        }

        internal void ResetTestMeasurements()
        {
            if (!TestingMode) return;
            TestDamage = 0;
            TestKills = 0;
            TestCriticalHits = 0;
        }

        internal bool UpdatePortals()
        {
            if (SectionCleared && !PortalsReady && !InHeavenShop)
            {
                heavenPortal = CreatePortal(HeavenTarget);
                hellPortal = CreatePortal(HellTarget);
                foreach (PlayerController player in players)
                    if (InsidePortal(player.transform.position, HeavenPosition) || InsidePortal(player.transform.position, HellPosition))
                        portalOccupantsAtSpawn.Add(player);
                return false;
            }

            foreach (PlayerController player in players)
            {
                if (!player.CanFight)
                    continue;
                if (InHeavenShop && shop.ReachedExit(player))
                {
                    EnterNextArena(false);
                    return true;
                }
                if (!PortalsReady)
                    continue;
                Vector2 position = player.transform.position;
                bool atHeaven = InsidePortal(position, HeavenPosition);
                bool atHell = InsidePortal(position, HellPosition);
                if (!atHeaven && !atHell)
                {
                    portalOccupantsAtSpawn.Remove(player);
                    continue;
                }
                if (portalOccupantsAtSpawn.Contains(player))
                    continue;
                if (atHeaven)
                {
                    EnterHeavenShop();
                    return true;
                }
                EnterNextArena(true);
                return true;
            }
            return false;
        }

        private static bool InsidePortal(Vector2 position, Vector2 center) => (position - center).sqrMagnitude <= 0.64f;

        private SpriteRenderer CreatePortal(ObjectiveMarker marker)
        {
            SpriteRenderer portal = SquareVisual.Create(transform, marker.Label + " Portal", Vector2.zero,
                new Vector2(1.25f, 1.25f), marker.Color, 0);
            portal.transform.SetPositionAndRotation(marker.Position, Quaternion.Euler(0f, 0f, 45f));
            SquareVisual.Create(portal.transform, "Portal Center", Vector2.zero, new Vector2(0.57f, 0.57f),
                new Color(0.12f, 0.09f, 0.16f), 1);
            return portal;
        }

        private void EnterHeavenShop()
        {
            ClearCurrentArea();
            shop = new HeavenShop(transform, this);
            map.GenerateHeavenShop();
            MovePlayers();
        }

        private void EnterNextArena(bool hell)
        {
            ClearCurrentArea();
            hellRewards = hell;
            sectionStartRound = wave;
            map.Generate(unchecked(map.Seed + 104729));
            random = new System.Random(unchecked(map.Seed + 431));
            lootRandom = new System.Random(unchecked(map.Seed + 577));
            MovePlayers();
            nextWave = elapsed + 2f;
        }

        private void ClearCurrentArea()
        {
            if (PortalsReady)
            {
                heavenPortal.gameObject.SetActive(false);
                hellPortal.gameObject.SetActive(false);
                Destroy(heavenPortal.gameObject);
                Destroy(hellPortal.gameObject);
                heavenPortal = null;
                hellPortal = null;
                portalOccupantsAtSpawn.Clear();
            }
            shop?.Remove();
            shop = null;
            bonus.ResetForArena(elapsed);
            pickups.Clear();
            for (int i = droppedWeapons.Count - 1; i >= 0; i--)
                ExpireDroppedWeapon(i);
        }

        private void MovePlayers()
        {
            for (int i = 0; i < players.Count; i++)
                players[i].EnterArena(map.PlayerStart(i));
            combat.ClearArenaEffects();
        }

        internal void BuyNearby(PlayerController player) => shop?.BuyNearby(player);
        internal void DrawHeavenShop(Camera camera, RunHud hud) => shop?.Draw(camera, hud, players);

        internal void StartNextWaveEarly()
        {
            if (CanSkipLootBreak)
                nextWave = elapsed;
        }

        internal void LeaveWeapon(WeaponLoadout.Entry entry, Vector2 position)
        {
            if (entry == null)
                return;

            Sprite sprite = WeaponSpriteLibrary.Get(entry.Weapon);
            SpriteRenderer marker = SquareVisual.Create(transform, "Dropped " + entry.Weapon.DisplayName,
                Vector2.zero, Vector2.one * 0.45f, entry.RarityColor, 2);
            marker.transform.position = position;
            marker.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            if (sprite != null)
            {
                SpriteRenderer art = SquareVisual.Create(marker.transform, "Weapon Sprite", Vector2.zero, Vector2.one,
                    Color.white, 3);
                art.sprite = sprite;
                float longestEdge = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
                art.transform.localScale = Vector3.one * (1.35f / Mathf.Max(0.001f, longestEdge));
                art.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
            }
            droppedWeapons.Add(new DroppedWeapon { Entry = entry, Marker = marker, ExpiresAfterWave = wave + 1 });
        }

        internal bool PickUpWeapon(PlayerController player, int hand)
        {
            if ((!TestingMode && !BetweenWaves) || Paused || !player.CanFight || hand < 0 || hand > 1)
                return false;

            int nearest = FindNearbyWeapon(player);
            if (nearest < 0)
                return false;

            Vector2 position = droppedWeapons[nearest].Marker.transform.position;
            WeaponLoadout.Entry replaced = player.SwapWeapon(droppedWeapons[nearest].Entry, hand);
            RemoveDroppedWeapon(nearest);
            LeaveWeapon(replaced, position);
            return true;
        }

        private int FindNearbyWeapon(PlayerController player)
        {
            int nearest = -1;
            float closest = 1.1f * 1.1f;
            Vector2 position = player.transform.position;
            for (int i = 0; i < droppedWeapons.Count; i++)
            {
                Vector2 target = droppedWeapons[i].Marker.transform.position;
                float distance = (target - position).sqrMagnitude;
                if (distance < closest && map.CanMoveStraight(position, target, 0f))
                {
                    nearest = i;
                    closest = distance;
                }
            }
            return nearest;
        }

        internal void DrawWeaponComparisons(Camera camera, RunHud hud)
        {
            if ((!TestingMode && !BetweenWaves) || Paused || Event.current.type != EventType.Repaint)
                return;

            int previousDrop = -1;
            foreach (PlayerController player in players)
            {
                if (!player.CanFight)
                    continue;
                int nearest = FindNearbyWeapon(player);
                if (nearest < 0)
                    continue;
                DroppedWeapon drop = droppedWeapons[nearest];
                Vector3 screen = camera.WorldToScreenPoint(drop.Marker.transform.position);
                hud.DrawWeaponComparison(player, drop.Entry, screen, nearest == previousDrop);
                previousDrop = nearest;
            }
        }

        private void RemoveDroppedWeapon(int index)
        {
            var marker = droppedWeapons[index].Marker.gameObject;
            marker.SetActive(false);
            DestroyDropObject(marker);
            droppedWeapons.RemoveAt(index);
        }

        private void ExpireDroppedWeapon(int index)
        {
            if (droppedWeapons[index].Entry.Weapon is MonoBehaviour weapon)
                DestroyDropObject(weapon);
            RemoveDroppedWeapon(index);
        }

        private void DestroyDropObject(Object value)
        {
#if UNITY_EDITOR
            if (TestingMode && !Application.isPlaying) { DestroyImmediate(value); return; }
#endif
            Destroy(value);
        }

        private void Update()
        {
            if (TestingMode || ended || Paused)
                return;

            int living = 0;
            int weaponPower = 0;
            foreach (PlayerController player in players)
            {
                if (player.CanFight)
                {
                    living++;
                    weaponPower += player.WeaponPower;
                }
            }

            if (living == 0)
            {
                EndRun("Defeat");
                return;
            }

            if (threatBudget != null && threatBudget.IsCleared(enemies.Count))
            {
                WavesCleared++;
                for (int i = droppedWeapons.Count - 1; i >= 0; i--)
                    if (droppedWeapons[i].ExpiresAfterWave <= WavesCleared)
                        ExpireDroppedWeapon(i);

                threatBudget = null;
                bossWave = false;
                nextWave = elapsed + intermission;
            }

            elapsed += Time.deltaTime;
            if (!SectionCleared && !InHeavenShop)
                bonus.Update(elapsed, living, Time.deltaTime);

            if (threatBudget == null)
            {
                if (elapsed < nextWave || SectionCleared || InHeavenShop)
                    return;
                if (wave >= maxWaves)
                {
                    EndRun($"Victory! All {maxWaves} rounds cleared");
                    return;
                }
                BeginWave(TeamLevel >= 4 || weaponPower >= living * 3);
            }

            if (threatBudget.Remaining > 0 && elapsed >= nextBatch)
            {
                nextBatch = elapsed + Mathf.Max(0.25f, spawnInterval);
                SpawnBatch();
            }
        }

        private void EndRun(string result)
        {
            ended = true;
            Result = result;
            foreach (EnemyController enemy in enemies)
                enemy.enabled = false;
        }

        internal bool BuyWeaponLevel(PlayerController player, int hand)
        {
            WeaponLoadout.Entry entry = player.EquippedEntry(hand);
            int cost = entry == null ? 0 : PriceWithIncrease(0, 5, entry.Level);
            if (entry == null || player.Money < cost || !entry.Improve(lootRandom, GenerationSettings))
                return false;
            player.AddMoney(-cost);
            return true;
        }

        internal WeaponLoadout.Entry BuyWeaponRoll(PlayerController player, Vector2 dropPosition, int rolls)
        {
            int price = LotteryPrice(rolls);
            if (player.Money < price)
                return null;
            WeaponLoadout.Entry entry = RollWeapon(player);
            if (entry == null)
                return null;
            LeaveWeapon(entry, dropPosition);
            player.AddMoney(-price);
            return entry;
        }

        private WeaponLoadout.Entry RollWeapon(PlayerController player) =>
            player.RollWeapon(lootRandom, gameObject, RollRarity(lootRandom), TeamLevel, GenerationSettings);

        internal WeaponRarity RollRarity(System.Random random) => (weaponGenerationConfig != null
            ? weaponGenerationConfig.Rarities : weaponRarityWeights ??= new WeaponRarityWeights()).Roll(random);

        private bool RewardObjectiveWeapon()
        {
            foreach (PlayerController player in players)
            {
                if (!player.CanFight) continue;
                WeaponLoadout.Entry reward = RollWeapon(player);
                if (reward == null) return false;
                LeaveWeapon(reward, player.transform.position);
                return true;
            }
            return false;
        }

        internal WeaponLoadout.Entry[] RollFeaturedStock(int count)
        {
            int bestLevel = 1;
            int bestRarity = (int)WeaponRarity.Common;
            foreach (PlayerController player in players)
            {
                if (!player.CanFight)
                    continue;
                for (int hand = 0; hand < 2; hand++)
                {
                    WeaponLoadout.Entry entry = player.EquippedEntry(hand);
                    if (entry == null)
                        continue;
                    bestLevel = Mathf.Max(bestLevel, entry.Level);
                    bestRarity = Mathf.Max(bestRarity, (int)entry.Rarity);
                }
            }
            int targetLevel = Mathf.Max(TeamLevel, PriceWithIncrease(bestLevel, 1, Mathf.Max(0, featuredLevelBonus)));
            int minimumRarity = Mathf.Clamp(Mathf.Max((int)featuredMinimumRarity, bestRarity + featuredRarityBonus),
                (int)WeaponRarity.Common, (int)WeaponRarity.Unique);
            var stock = new WeaponLoadout.Entry[count];
            var names = new HashSet<string>();
            for (int i = 0; i < count; i++)
            {
                WeaponRarity rarity = (WeaponRarity)Mathf.Max(minimumRarity, (int)RollRarity(lootRandom));
                WeaponLoadout.Entry offer = players[0].RollWeapon(lootRandom, gameObject, rarity, targetLevel, GenerationSettings, names);
                if (offer == null)
                    continue;
                names.Add(offer.Weapon.DisplayName);
                stock[i] = offer;
            }
            return stock;
        }

        private void BeginWave(bool favorElite)
        {
            wave++;
            int index = wave - 1;
            int count = waveThreatBudgets?.Length ?? 0;
            int requested = count == 0 ? 12 + index * additionalThreatPerWave :
                waveThreatBudgets[Mathf.Min(index, count - 1)] + Mathf.Max(0, index - count + 1) * additionalThreatPerWave;

            wavePrefabs.Clear();
            var costs = new List<int>();
            foreach (EnemyController enemy in enemyPrefabs)
                if (enemy != null && enemy.Threat > 0 && enemy.Threat <= ThreatThreshold)
                {
                    wavePrefabs.Add(enemy);
                    costs.Add(enemy.Threat);
                }

            requested = Mathf.Clamp(requested, 1, 4096);
            bossWave = IsBossWave(wave);
            openingSpecial = null;
            openingSpawnsBeforeSpecial = 0;
            bool openingWave = !bossWave && wave <= 3;
            int reserved = 0;
            if (bossWave)
            {
                reserved = Mathf.Max(bossPrefab.Threat, Mathf.CeilToInt(requested * 0.6f));
                requested = Mathf.Max(requested - reserved, Mathf.CeilToInt(reserved * 2f / 3f));
            }
            else if (openingWave && wavePrefabs.Count > 0)
            {
                ConfigureOpeningWave(costs, requested);
                if (openingSpecial != null)
                {
                    reserved = openingSpecial.Threat;
                    requested -= reserved;
                    openingSpawnsBeforeSpecial = 2;
                }
            }
            threatBudget = new WaveThreatBudget(requested, costs, reserved);
            elitePending = !bossWave && !openingWave && wave % (favorElite ? 2 : 3) == 0;
            nextBatch = elapsed;
        }

        private void ConfigureOpeningWave(List<int> costs, int budget)
        {
            int basicCost = int.MaxValue;
            foreach (EnemyController enemy in wavePrefabs)
                basicCost = Mathf.Min(basicCost, enemy.Threat);

            if (wave > 1)
            {
                int candidates = 0;
                foreach (EnemyController enemy in wavePrefabs)
                {
                    int remaining = budget - enemy.Threat;
                    if (enemy.Threat == basicCost + 1 && remaining / basicCost >= 2 &&
                        remaining % basicCost == 0 && random.Next(++candidates) == 0)
                        openingSpecial = enemy;
                }
            }

            wavePrefabs.RemoveAll(enemy => enemy.Threat != basicCost);
            costs.Clear();
            costs.Add(basicCost);
        }

        private bool IsBossWave(int waveNumber) => bossPrefab != null && waveNumber % Mathf.Max(1, bossWaveInterval) == 0;

        private void SpawnBatch()
        {
            for (int spawned = 0; spawned < enemiesPerBatch && enemies.Count < activeEnemyCap; spawned++)
            {
                if (threatBudget.Reserved > 0 && openingSpawnsBeforeSpecial == 0)
                {
                    if (!TrySpawn(openingSpecial != null ? openingSpecial : bossPrefab))
                        return;
                    threatBudget.SpendReserved();
                    continue;
                }

                EnemyController pick = null;
                bool mix = !elitePending && random.NextDouble() < 0.45;
                int candidates = 0;
                foreach (EnemyController enemy in wavePrefabs)
                {
                    if (!threatBudget.CanSpend(enemy.Threat))
                        continue;
                    if (elitePending)
                    {
                        if (pick == null || enemy.Threat > pick.Threat)
                        {
                            pick = enemy;
                            candidates = 1;
                        }
                        else if (enemy.Threat == pick.Threat && random.Next(++candidates) == 0)
                            pick = enemy;
                    }
                    else if (mix ? random.Next(++candidates) == 0 : pick == null || enemy.Threat < pick.Threat)
                        pick = enemy;
                }
                if (pick == null || !TrySpawn(pick))
                    return;

                threatBudget.TrySpend(pick.Threat);
                if (openingSpawnsBeforeSpecial > 0)
                    openingSpawnsBeforeSpecial--;
                elitePending = false;
            }
        }

        private bool TrySpawn(EnemyController prefab)
        {
            if (enemies.Count >= activeEnemyCap)
                return false;

            int count = map.SpawnPoints.Count;
            if (count == 0)
                return false;
            int offset = random.Next(count);
            Vector2? spawn = null;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                Vector2 point = map.SpawnPoints[(offset + i) % count];
                float nearest = float.PositiveInfinity;
                foreach (PlayerController player in players)
                    if (player.CanFight)
                        nearest = Mathf.Min(nearest, ((Vector2)player.transform.position - point).sqrMagnitude);
                if (nearest < 9f || nearest >= bestDistance)
                    continue;

                bool clear = true;
                foreach (EnemyController enemy in enemies)
                    if (((Vector2)enemy.transform.position - point).sqrMagnitude < 1f)
                        clear = false;
                if (!clear)
                    continue;

                spawn = point;
                bestDistance = nearest;
                if (nearest <= 121f)
                    break;
            }
            if (!spawn.HasValue)
                return false;

            EnemyController instance = Instantiate(prefab, spawn.Value, Quaternion.identity, transform);
            instance.Initialize(map, players, combat);
            instance.Defeated += OnDefeated;
            enemies.Add(instance);
            combat.RegisterEnemy(instance);
            if (prefab == bossPrefab)
            {
                activeBoss = instance;
                SpriteRenderer marker = SquareVisual.Create(instance.transform, "Boss ring", Vector2.zero,
                    Vector2.one * 1.24f, new Color(1f, 0.75f, 0.3f, 0.85f), 0);
                marker.sprite = CircleSprite.Get();
            }
            return true;
        }

        private void OnDefeated(EnemyController enemy)
        {
            enemy.Defeated -= OnDefeated;
            enemies.Remove(enemy);
            combat.UnregisterEnemy(enemy);
            EnemiesDefeated++;
            if (enemy == activeBoss)
                activeBoss = null;
            Vector2 point = enemy.transform.position;
            int multiplier = hellRewards ? 2 : 1;
            if (lootRandom.NextDouble() < enemy.ExperienceDropRate)
                pickups.Drop(point, enemy.Experience * multiplier);
            if (lootRandom.NextDouble() < enemy.MoneyDropRate * multiplier)
                pickups.Drop(point + new Vector2(0.2f, 0f), (1 + enemy.Threat / 3) * multiplier, ExperiencePickups.Kind.Money);
            if (lootRandom.NextDouble() < enemy.GoldDropRate * multiplier)
                pickups.Drop(point + new Vector2(-0.2f, 0f), multiplier, ExperiencePickups.Kind.Gold);
            if (lootRandom.NextDouble() < enemy.WeaponDropRate * multiplier)
                LeaveWeapon(RollWeapon(players[0]), point);
            bonus.EnemyDefeated(enemy);
        }

    }
}
