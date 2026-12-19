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
        [SerializeField, Min(0f)] private float intermission = 2f;
        [SerializeField, Tooltip("Team level milestones in ascending order. Only one weapon cache is active at a time.")]
        private int[] weaponObjectiveLevels = { 10, 30, 50, 70 };
        [SerializeField] private EnemyController bossPrefab;
        [SerializeField, Min(1)] private int bossWaveInterval = 25;

        private readonly List<EnemyController> enemies = new List<EnemyController>();
        private readonly List<EnemyController> wavePrefabs = new List<EnemyController>();
        private readonly TeamProgression progression = new TeamProgression();
        private ExperiencePickups pickups;
        private WeaponCombat combat;
        private WeaponCacheObjective weaponCache;
        private BonusObjectives bonus;
        private bool weaponRewardPending;
        private int nextWeaponCache;
        private bool weaponCacheSecured;
        private MapGenerationController map;
        private IReadOnlyList<PlayerController> players;
        private System.Random random;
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
        public int ThreatThreshold => startingThreatTier + Mathf.Max(0, wave - 1) / Mathf.Max(1, wavesPerThreatTier);
        public bool Ended => ended;
        internal bool Paused { get; set; }
        internal bool RunIsComplete => wave >= maxWaves && threatBudget?.IsCleared(enemies.Count) == true;
        internal TeamProgression Progression => progression;
        internal int WavesCleared { get; private set; }
        internal int EnemiesDefeated { get; private set; }
        internal int MaxWaves => maxWaves;
        internal float Elapsed => elapsed;
        public string Status => WaveStatus;
        private string WaveStatus => threatBudget == null
            ? $"Wave {wave + 1}/{maxWaves} in {Mathf.CeilToInt(Mathf.Max(0f, nextWave - elapsed))}s"
            : $"Wave {wave}/{maxWaves}   |   Threat {threatBudget.Remaining}/{threatBudget.Total}   |   Enemies {enemies.Count}";
        public string Result { get; private set; } = "";
        internal string BossStatus => activeBoss != null ? $"{bossPrefab.name}   |   HP {activeBoss.Health}/{activeBoss.MaxHealth}" :
            bossWave && threatBudget?.Reserved > 0 ? "Boss incoming" :
            threatBudget == null && wave < maxWaves && IsBossWave(wave + 1) ? "Boss in the next wave" : "";
        internal string Objective => bonus.Status;
        internal ObjectiveMarker? BonusTarget => bonus.Target;
        internal ObjectiveMarker? WeaponTarget => weaponCache?.Target;
        internal string WeaponObjective => weaponCache?.Status ?? (weaponRewardPending ? "Weapon cache secured" : "");
        internal bool CanOfferWeaponUpgrades(int level) => weaponCacheSecured && level > weaponObjectiveLevels[0];

        internal void Initialize(MapGenerationController layout, IReadOnlyList<PlayerController> roster,
            ExperiencePickups experiencePickups, WeaponCombat weapons)
        {
            map = layout;
            players = roster;
            pickups = experiencePickups;
            combat = weapons;
            bonus = new BonusObjectives(transform, map, players, enemies, progression);
            random = new System.Random(unchecked(map.Seed + 431));
        }

        internal bool TakeWeaponReward()
        {
            bool pending = weaponRewardPending;
            weaponRewardPending = false;
            return pending;
        }

        private void Update()
        {
            if (ended || Paused)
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
                if (RunIsComplete)
                {
                    EndRun($"Victory! All {maxWaves} waves cleared");
                    return;
                }

                threatBudget = null;
                bossWave = false;
                nextWave = elapsed + intermission;
            }

            elapsed += Time.deltaTime;
            bonus.Update(elapsed, living, Time.deltaTime);
            UpdateWeaponCache();

            if (threatBudget == null)
            {
                if (elapsed < nextWave)
                    return;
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

        private void UpdateWeaponCache()
        {
            if (weaponCache == null && !weaponRewardPending && weaponObjectiveLevels != null &&
                nextWeaponCache < weaponObjectiveLevels.Length &&
                TeamLevel >= weaponObjectiveLevels[nextWeaponCache])
                weaponCache = new WeaponCacheObjective(transform, map);

            if (weaponCache == null || !weaponCache.Update(players, Time.deltaTime))
                return;

            weaponCache = null;
            nextWeaponCache++;
            weaponCacheSecured = true;
            weaponRewardPending = true;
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
            EnemiesDefeated++;
            if (enemy == activeBoss)
                activeBoss = null;
            pickups.Drop(enemy.transform.position, enemy.Experience);
            bonus.EnemyDefeated(enemy);
        }

    }
}
