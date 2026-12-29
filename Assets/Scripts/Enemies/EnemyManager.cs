using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace RedHoodSurvivor
{
    /// <summary>
    /// High-density wolf crowd manager supporting 230-310+ active enemies, pack swarm waves,
    /// Golden Treasure Wolf spawns, Mid-Bosses, Alpha Boss, and Crimson Moon Hard scaling.
    /// </summary>
    public class EnemyManager : MonoBehaviour
    {
        public static EnemyManager Instance { get; private set; }

        [Header("Crowd Tuning")]
        public int BaseMaxActiveWolves = 230;
        public float SpawnRadiusMin = 15.5f;
        public float SpawnRadiusMax = 25.0f;

        private ObjectPool<WolfEntity> _wolfPool;
        private readonly List<WolfEntity> _activeWolves = new List<WolfEntity>(340);
        public IReadOnlyList<WolfEntity> ActiveWolves => _activeWolves;

        private RedHoodController _player;
        private Light _mainLight;
        private float _spawnTimer;
        private float _packWaveTimer = 14f;
        private int _midBossStage;
        private int _treasureStage;
        private bool _alphaBossSpawned;
        private float _nextEndlessTreasureTime = 30f;
        private float _nextEndlessMidBossTime = 45f;
        private float _nextEndlessAlphaTime = 180f;
        private int _endlessMidBossIndex;
        private int _endlessAlphaCount;
        private WolfEntity _activeBoss;

        // Stage gimmicks (Forest Fairy Lantern & Gale / Frost Nova & Blizzard Icicles / Ruins Blood Sigil, Lightning & Brazier Cross-Flame)
        private float _gimmickCooldown = 11f;
        private float _secondaryGimmickCooldown = 17f;
        private float _fairyBuffTimer;
        private float _galeWindTimer;
        private Vector3 _galeWindDir;
        private float _windVfxTimer;
        private bool _frostTelegraphActive;
        private float _frostTelegraphTimer;
        private Vector3 _frostCenter;
        private float _blizzardTimer;
        private Vector3 _blizzardDir;
        private bool _sigilActive;
        private float _sigilTimer;
        private float _sigilPulseTimer;
        private Vector3 _sigilCenter;
        private int _ruinsHazardCycle;

        private static readonly Vector3[] ForestLanternAnchors =
        {
            new Vector3(9f, 0f, 8f),
            new Vector3(-11f, 0f, 9f),
            new Vector3(10f, 0f, -10f),
            new Vector3(-9f, 0f, -9f),
            new Vector3(0f, 0f, 16f),
            new Vector3(0f, 0f, -16f)
        };

        private static readonly Vector3[] RuinsBrazierAnchors =
        {
            new Vector3(10.5f, 0f, 8.5f),
            new Vector3(-10.5f, 0f, 8.5f),
            new Vector3(10.5f, 0f, -8.5f),
            new Vector3(-10.5f, 0f, -8.5f),
            new Vector3(0f, 0f, 16.5f),
            new Vector3(0f, 0f, -16.5f)
        };

        private static readonly System.Comparison<WolfEntity> CompareWolfX =
            (a, b) => a.transform.position.x.CompareTo(b.transform.position.x);

        private static readonly float[] MidBossTimes = { 45f, 90f, 135f };
        private static readonly float[] MidBossHpScales = { 1.00f, 1.65f, 2.25f };
        private static readonly float[] TreasureWolfTimes = { 28f, 68f, 112f, 154f };

        private struct BilliardHitRecord
        {
            public WolfEntity Target;
            public Vector3 Dir;
            public float Force;
            public float Damage;
            public Vector3 MidPoint;
        }

        private readonly List<BilliardHitRecord> _pendingBilliardHits = new List<BilliardHitRecord>(16);

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _wolfPool = new ObjectPool<WolfEntity>(
                createFunc: () =>
                {
                    var go = new GameObject("Wolf");
                    go.transform.SetParent(transform, false);
                    return go.AddComponent<WolfEntity>();
                },
                actionOnGet: w => w.gameObject.SetActive(true),
                actionOnRelease: w => w.gameObject.SetActive(false),
                actionOnDestroy: w => { if (w != null) Destroy(w.gameObject); },
                collectionCheck: false,
                defaultCapacity: 96,
                maxSize: 360
            );

            EnemyAttackManager.EnsureInstance(transform);
        }

        void Start()
        {
            _player = FindAnyObjectByType<RedHoodController>();
            foreach (var l in FindObjectsByType<Light>())
            {
                if (l.type == LightType.Directional) { _mainLight = l; break; }
            }
        }

        public void ResetForRun()
        {
            for (int i = _activeWolves.Count - 1; i >= 0; i--)
            {
                var w = _activeWolves[i];
                if (w != null) _wolfPool.Release(w);
            }
            _activeWolves.Clear();
            _activeBoss = null;
            _spawnTimer = 0f;
            _packWaveTimer = 14f;
            _midBossStage = 0;
            _treasureStage = 0;
            _alphaBossSpawned = false;
            _nextEndlessTreasureTime = 30f;
            _nextEndlessMidBossTime = 45f;
            _nextEndlessAlphaTime = 180f;
            _endlessMidBossIndex = 0;
            _endlessAlphaCount = 0;
            _gimmickCooldown = 11f;
            _secondaryGimmickCooldown = 16f;
            _fairyBuffTimer = 0f;
            _galeWindTimer = 0f;
            _windVfxTimer = 0f;
            _frostTelegraphActive = false;
            _frostTelegraphTimer = 0f;
            _blizzardTimer = 0f;
            _sigilActive = false;
            _sigilTimer = 0f;
            _sigilPulseTimer = 0f;
            _ruinsHazardCycle = 0;
            if (_player != null) _player.SetExternalWindPush(Vector3.zero);
            EnemyAttackManager.Instance?.ResetAll();
        }

        public void NotifyFairyLanternActivated(float duration)
        {
            _fairyBuffTimer = Mathf.Max(_fairyBuffTimer, duration);
        }

        public static WolfKind GetStageFinalBossKind(StageId stage)
        {
            return stage switch
            {
                StageId.SilverFrostGorge => WolfKind.GlacialEmperorBoss,
                StageId.CrimsonCastleRuins => WolfKind.BloodMoonKingBoss,
                _ => WolfKind.AlphaBoss
            };
        }

        void Update()
        {
            var loop = GameLoop.Instance;
            if (loop == null || loop.State != RunState.Playing) return;
            if (_player == null) _player = FindAnyObjectByType<RedHoodController>();
            if (_player == null) return;

            var diff = MetaProgressionDatabase.GetDifficulty(loop.ActiveDifficulty);
            var stageMeta = MetaProgressionDatabase.GetStage(loop.ActiveStage);
            bool endless = loop.IsEndlessMode;
            bool crimsonHard = loop.ActiveDifficulty == DifficultyMode.CrimsonMoonHard;
            float elapsed = loop.ElapsedSeconds;
            float targetSecs = Mathf.Max(1f, loop.TargetRunSeconds);
            float progress = endless
                ? Mathf.Clamp01((elapsed % targetSecs) / targetSecs)
                : Mathf.Clamp01(elapsed / targetSecs);

            int endlessIdx = endless ? Mathf.Max(0, loop.EndlessLoopCount - 1) : 0;
            float loopHpBoost = endless ? (1f + endlessIdx * 0.55f + (elapsed / 360f) * 0.35f) : 1f;
            float loopSpeedBoost = endless ? Mathf.Min(1.38f, 1f + endlessIdx * 0.07f) : 1f;
            float loopDmgBoost = endless ? (1f + endlessIdx * 0.20f) : 1f;
            float loopSpawnBoost = endless ? Mathf.Min(1.75f, 1f + endlessIdx * 0.14f) : 1f;

            UpdateStageLighting(loop.ActiveStage, progress, crimsonHard || (endless && endlessIdx >= 1));

            int maxWolves = Mathf.Min(330, Mathf.RoundToInt(BaseMaxActiveWolves * diff.MaxCrowdMult * (endless ? (1f + endlessIdx * 0.06f) : 1f)));
            float hpScale = (1f + progress * 1.65f) * diff.EnemyHpMult * stageMeta.EnemyHpMult * loopHpBoost;
            float speedMult = diff.EnemySpeedMult * stageMeta.EnemySpeedMult * loopSpeedBoost;
            float dmgMult = diff.EnemyDamageMult * loopDmgBoost;

            // Stage-specific biome gimmicks (Stage 2 Frost Nova, Stage 3 Blood Moon Power Sigil)
            TickStageGimmick(Time.deltaTime, loop, hpScale);

            // Continuous wave spawning (scales up into dense swarms!)
            float baseInterval = Mathf.Lerp(0.55f, 0.14f, progress) / (diff.SpawnRateMult * loopSpawnBoost);
            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f && _activeWolves.Count < maxWolves)
            {
                _spawnTimer = baseInterval;
                int batch = progress > 0.65f ? 3 : (progress > 0.25f ? 2 : 1);
                if (crimsonHard || (endless && endlessIdx >= 1)) batch++;

                for (int i = 0; i < batch && _activeWolves.Count < maxWolves; i++)
                {
                    WolfKind kind = PickWaveWolfKind(progress, crimsonHard || endless, loop.ActiveStage);
                    SpawnWolf(kind, hpScale, speedMult, dmgMult);
                }
            }

            // Periodic coordinated SwarmPup pack ambush (6-10 pups rushing together from one flank!)
            _packWaveTimer -= Time.deltaTime;
            if (_packWaveTimer <= 0f && _activeWolves.Count + 6 <= maxWolves)
            {
                _packWaveTimer = Mathf.Lerp(16f, 9.5f, progress) / (diff.SpawnRateMult * loopSpawnBoost);
                SpawnSwarmPack(progress, hpScale, speedMult, dmgMult);
            }

            // Golden Treasure Wolf milestones (guaranteed Chest drop!)
            if (endless)
            {
                if (elapsed >= _nextEndlessTreasureTime)
                {
                    _nextEndlessTreasureTime += 42f;
                    SpawnWolf(WolfKind.GoldenTreasureWolf, hpScale * 1.15f, speedMult, dmgMult);
                    if (FeelAndVfxManager.Instance != null)
                    {
                        FeelAndVfxManager.Instance.SpawnFloatingText(_player.transform.position + Vector3.up * 2.0f, L10n.Get("boss.treasure_spawn", "黄金の宝箱オオカミ出現！"), Palette.AccentEvoGold, 1.3f);
                    }
                }
            }
            else if (_treasureStage < TreasureWolfTimes.Length && elapsed >= TreasureWolfTimes[_treasureStage])
            {
                _treasureStage++;
                SpawnWolf(WolfKind.GoldenTreasureWolf, hpScale * 1.15f, speedMult, dmgMult);
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.SpawnFloatingText(_player.transform.position + Vector3.up * 2.0f, L10n.Get("boss.treasure_spawn", "黄金の宝箱オオカミ出現！"), Palette.AccentEvoGold, 1.3f);
                }
            }

            // Mid-boss milestones
            if (endless)
            {
                if (elapsed >= _nextEndlessMidBossTime)
                {
                    float scheduled = _nextEndlessMidBossTime;
                    _nextEndlessMidBossTime += 45f;
                    // Skip exact Alpha Boss timestamps (180, 360, 540...)
                    if (Mathf.Abs((scheduled % targetSecs)) > 5f && Mathf.Abs((scheduled % targetSecs) - targetSecs) > 5f)
                    {
                        int stageIndex = _endlessMidBossIndex % 3;
                        _endlessMidBossIndex++;
                        float bossHp = MidBossHpScales[stageIndex] * ComputeBossBuildHpMultiplier() * diff.EnemyHpMult * stageMeta.EnemyHpMult * loopHpBoost;
                        SpawnMidBossByIndex(stageIndex, bossHp, speedMult, dmgMult);
                    }
                }

                if (elapsed >= _nextEndlessAlphaTime)
                {
                    _endlessAlphaCount++;
                    _nextEndlessAlphaTime += targetSecs;
                    float alphaHp = 1.45f * ComputeBossBuildHpMultiplier() * diff.EnemyHpMult * stageMeta.EnemyHpMult * loopHpBoost;
                    WolfKind alphaKind = GetStageFinalBossKind(loop.ActiveStage);
                    _activeBoss = SpawnWolf(alphaKind, alphaHp, speedMult, dmgMult);
                    if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayWolfHowl();
                    if (FeelAndVfxManager.Instance != null)
                    {
                        string bossMsg = L10n.Format("boss.alpha_spawn_endless", "LOOP {0} 大魔王ウルフ出現！", _endlessAlphaCount);
                        FeelAndVfxManager.Instance.SpawnFloatingText(_player.transform.position + Vector3.up * 2.4f, bossMsg, Palette.AccentAura, 1.55f);
                    }
                }
            }
            else
            {
                if (_midBossStage < MidBossTimes.Length && elapsed >= MidBossTimes[_midBossStage])
                {
                    int stageIndex = _midBossStage;
                    float bossHp = MidBossHpScales[stageIndex] * ComputeBossBuildHpMultiplier() * diff.EnemyHpMult * stageMeta.EnemyHpMult;
                    _midBossStage++;
                    SpawnMidBossByIndex(stageIndex, bossHp, speedMult, dmgMult);
                }

                if (!_alphaBossSpawned && elapsed >= targetSecs)
                {
                    _alphaBossSpawned = true;
                    float alphaHp = 1.45f * ComputeBossBuildHpMultiplier() * diff.EnemyHpMult * stageMeta.EnemyHpMult;
                    WolfKind alphaKind = GetStageFinalBossKind(loop.ActiveStage);
                    _activeBoss = SpawnWolf(alphaKind, alphaHp, speedMult, dmgMult);
                    if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayWolfHowl();
                    if (FeelAndVfxManager.Instance != null)
                    {
                        string bossMsg = alphaKind switch
                        {
                            WolfKind.GlacialEmperorBoss => L10n.Get("boss.glacial_spawn", "絶対零度の氷帝・グレイシャルウルフ出現！"),
                            WolfKind.BloodMoonKingBoss => L10n.Get("boss.bloodking_spawn", "紅月の魔王・ブラッドムーンキング出現！"),
                            _ => crimsonHard
                                ? L10n.Get("boss.alpha_spawn_hard", "紅月の大魔王ウルフ出現！")
                                : L10n.Get("boss.alpha_spawn_normal", "満月の森王・ビッグバッドウルフ出現！")
                        };
                        FeelAndVfxManager.Instance.SpawnFloatingText(_player.transform.position + Vector3.up * 2.4f, bossMsg, Palette.AccentAura, 1.5f);
                    }
                }
            }

            if (_activeBoss == null || _activeBoss.IsDead || (_alphaBossSpawned && !_activeBoss.IsAlphaTierBoss))
            {
                _activeBoss = FindBestActiveBoss();
            }

            if (_activeBoss != null && !_activeBoss.IsDead)
            {
                string title;
                float hpRatio;
                if (_activeBoss.Kind == WolfKind.GlacialEmperorBoss)
                {
                    title = loop.IsEndlessMode
                        ? L10n.Format("boss.name_glacial_endless", "絶対零度の氷帝・グレイシャルウルフ (LOOP {0})", Mathf.Max(1, _endlessAlphaCount))
                        : L10n.Get("boss.name_glacial", "絶対零度の氷帝・グレイシャルウルフ");
                    hpRatio = _activeBoss.CurrentHp / _activeBoss.MaxHp;
                }
                else if (_activeBoss.Kind == WolfKind.BloodMoonKingBoss)
                {
                    title = loop.IsEndlessMode
                        ? L10n.Format("boss.name_bloodking_endless", "紅月の魔王・ブラッドムーンキング (LOOP {0})", Mathf.Max(1, _endlessAlphaCount))
                        : L10n.Get("boss.name_bloodking", "紅月の魔王・ブラッドムーンキング");
                    hpRatio = _activeBoss.CurrentHp / _activeBoss.MaxHp;
                }
                else if (_activeBoss.Kind == WolfKind.AlphaBoss)
                {
                    title = loop.IsEndlessMode
                        ? L10n.Format("boss.name_alpha_endless", "修羅の覇王・ビッグバッドウルフ (LOOP {0})", Mathf.Max(1, _endlessAlphaCount))
                        : (loop.ActiveDifficulty == DifficultyMode.CrimsonMoonHard
                            ? L10n.Get("boss.name_alpha_hard", "紅月の覇王・ビッグバッドウルフ")
                            : L10n.Get("boss.name_alpha_normal", "満月の森王・ビッグバッドウルフ"));
                    hpRatio = _activeBoss.CurrentHp / _activeBoss.MaxHp;
                }
                else if (_activeBoss.Kind == WolfKind.FrostQueenMidBoss)
                {
                    title = L10n.Get("boss.name_frostqueen", "氷嵐の白銀女王・フェンリル");
                    hpRatio = _activeBoss.CurrentHp / _activeBoss.MaxHp;
                }
                else if (_activeBoss.Kind == WolfKind.CrimsonKnightMidBoss)
                {
                    title = L10n.Get("boss.name_crimsonknight", "紅蓮の処刑騎士団長・ブラッドファング");
                    hpRatio = _activeBoss.CurrentHp / _activeBoss.MaxHp;
                }
                else if (_activeBoss.Kind == WolfKind.LumberBruteMidBoss)
                {
                    title = L10n.Get("boss.name_lumber", "木こり鎧の暴走巨狼");
                    hpRatio = _activeBoss.CurrentHp / _activeBoss.MaxHp;
                }
                else if (_activeBoss.Kind == WolfKind.TwinFangMidBoss)
                {
                    title = L10n.Get("boss.name_twinfang", "双影の紅狼・ツインファング");
                    hpRatio = GetCombinedBossHpRatio(WolfKind.TwinFangMidBoss);
                }
                else
                {
                    title = L10n.Get("boss.name_granny", "おばあちゃん変装オオカミ");
                    hpRatio = _activeBoss.CurrentHp / _activeBoss.MaxHp;
                }
                loop.SetBossStatus(true, title, hpRatio, _activeBoss.IsAlphaTierBoss);
            }
            else
            {
                loop.SetBossStatus(false, "", 0f, false);
            }

            float dt = Time.deltaTime;
            for (int i = _activeWolves.Count - 1; i >= 0; i--)
            {
                if (i >= _activeWolves.Count) continue;
                var w = _activeWolves[i];
                if (w == null || w.IsDead) continue;
                w.TickWolf(dt, _player);
            }

            // 1D X-axis Sweep-and-Prune crowd separation + RelicBilliardChain pinball impacts
            int total = _activeWolves.Count;
            if (total > 1)
            {
                _activeWolves.Sort(CompareWolfX);
                var combat = AutoAttackController.ActiveInstance;
                bool hasBilliard = combat != null && combat.HasRelic(RelicKind.RelicBilliardChain);
                float billiardDmgMult = combat != null ? combat.DamageMultiplier : 1f;
                _pendingBilliardHits.Clear();

                float maxArenaR = (_player != null ? _player.ArenaRadius : 28.0f) - 0.3f;
                float maxArenaRSq = maxArenaR * maxArenaR;
                for (int i = 0; i < total; i++)
                {
                    var a = _activeWolves[i];
                    Vector3 posA = a.transform.position;
                    float maxPairD = (a.HitRadius + 1.85f) * 0.72f;
                    for (int j = i + 1; j < total && j < i + 16; j++)
                    {
                        var b = _activeWolves[j];
                        Vector3 posB = b.transform.position;
                        float dx = posB.x - posA.x;
                        if (dx > maxPairD) break;
                        float minD = (a.HitRadius + b.HitRadius) * 0.72f;
                        if (dx > minD) continue;

                        float dz = posB.z - posA.z;
                        float sq = dx * dx + dz * dz;
                        if (sq > 0.0001f && sq < minD * minD)
                        {
                            float d = Mathf.Sqrt(sq);
                            Vector3 push = new Vector3(-dx / d, 0f, -dz / d) * ((minD - d) * 0.45f);
                            posA += push;
                            posB -= push;
                            if (posA.sqrMagnitude > maxArenaRSq) posA = posA.normalized * maxArenaR;
                            if (posB.sqrMagnitude > maxArenaRSq) posB = posB.normalized * maxArenaR;
                            a.transform.position = posA;
                            b.transform.position = posB;

                            if (hasBilliard && _pendingBilliardHits.Count < 16)
                            {
                                if (a.IsFlyingFromKnockback && b.BilliardCooldown <= 0f)
                                {
                                    b.BilliardCooldown = 0.22f;
                                    float speed = a.KnockbackVelocity.magnitude;
                                    _pendingBilliardHits.Add(new BilliardHitRecord
                                    {
                                        Target = b,
                                        Dir = new Vector3(dx / d, 0f, dz / d),
                                        Force = speed * 0.68f,
                                        Damage = (24f + speed * 1.65f) * billiardDmgMult,
                                        MidPoint = (posA + posB) * 0.5f
                                    });
                                }
                                else if (b.IsFlyingFromKnockback && a.BilliardCooldown <= 0f)
                                {
                                    a.BilliardCooldown = 0.22f;
                                    float speed = b.KnockbackVelocity.magnitude;
                                    _pendingBilliardHits.Add(new BilliardHitRecord
                                    {
                                        Target = a,
                                        Dir = new Vector3(-dx / d, 0f, -dz / d),
                                        Force = speed * 0.68f,
                                        Damage = (24f + speed * 1.65f) * billiardDmgMult,
                                        MidPoint = (posA + posB) * 0.5f
                                    });
                                }
                            }
                        }
                    }
                }

                for (int h = 0; h < _pendingBilliardHits.Count; h++)
                {
                    var rec = _pendingBilliardHits[h];
                    if (rec.Target == null || rec.Target.IsDead) continue;
                    rec.Target.ApplyDamage(rec.Damage, rec.Dir, rec.Force);
                    if (FeelAndVfxManager.Instance != null)
                    {
                        FeelAndVfxManager.Instance.PlayBurst(rec.MidPoint + Vector3.up * 0.5f, Palette.WolfSecondary, 6, 1.15f, 0.85f, 1.9f);
                    }
                }
            }
        }

        /// <summary>
        /// Adaptive boss HP multiplier (1.0x - 3.2x) reflecting current player weapon evolutions,
        /// attack multipliers, crit power, fire rate, and boss-slaying relics so high-roll builds
        /// still get a proper boss showdown without making modest builds feel spongy.
        /// </summary>
        float ComputeBossBuildHpMultiplier()
        {
            var combat = AutoAttackController.ActiveInstance;
            if (combat == null) return 1.0f;

            int evolvedWeapons = 0;
            int totalWeaponLevels = 0;
            foreach (var w in WeaponDatabase.AllWeapons)
            {
                totalWeaponLevels += combat.GetLevel(w);
                if (combat.IsEvolved(w)) evolvedWeapons++;
            }

            float critEv = 1f + Mathf.Clamp01(combat.CritChance) * (combat.CritDamageMultiplier - 1f);
            float hasteFactor = 1f / Mathf.Clamp(combat.CooldownMultiplier, 0.30f, 1.0f);
            float projFactor = 1f + combat.BonusProjectiles * 0.28f;
            float weaponDepth = 1f + Mathf.Max(0, totalWeaponLevels - 4) * 0.045f + evolvedWeapons * 0.34f;
            float relicBonus = (combat.HasRelic(RelicKind.RelicGiantSlayer) ? 1.28f : 1f)
                             * (combat.HasRelic(RelicKind.RelicHotSpice) ? 1.15f : 1f);

            float powerScore = combat.DamageMultiplier * critEv * Mathf.Sqrt(hasteFactor) * projFactor * weaponDepth * relicBonus;
            // Smooth sub-linear scaling: modest builds stay near 1.0x-1.35x, stacked late-game builds scale up to 3.2x
            float scaled = 1f + Mathf.Max(0f, Mathf.Pow(Mathf.Max(1f, powerScore), 0.52f) - 1f) * 0.85f;
            return Mathf.Clamp(scaled, 1.0f, 3.2f);
        }

        void SpawnMidBossByIndex(int stageIndex, float bossHp, float speedMult, float dmgMult)
        {
            StageId stage = GameLoop.Instance != null ? GameLoop.Instance.ActiveStage : StageId.FullMoonForest;
            string spawnBanner;

            if (stage == StageId.SilverFrostGorge)
            {
                // Stage 2 Exclusive Mid-Boss roster: Frost Queen Fenrir!
                _activeBoss = SpawnWolf(WolfKind.FrostQueenMidBoss, bossHp, speedMult, dmgMult);
                spawnBanner = L10n.Get("boss.frostqueen_spawn", "氷嵐の白銀女王・フェンリル出現！");
            }
            else if (stage == StageId.CrimsonCastleRuins)
            {
                // Stage 3 Exclusive Mid-Boss roster: TwinFang (45s) & Crimson Executioner Knight (90s / 135s)!
                if (stageIndex == 0)
                {
                    _activeBoss = SpawnTwinFangPair(bossHp, speedMult, dmgMult);
                    spawnBanner = L10n.Get("boss.twinfang_spawn", "双影の紅狼・ツインファング出現！");
                }
                else
                {
                    _activeBoss = SpawnWolf(WolfKind.CrimsonKnightMidBoss, bossHp, speedMult, dmgMult);
                    spawnBanner = L10n.Get("boss.crimsonknight_spawn", "紅蓮の処刑騎士団長・ブラッドファング出現！");
                }
            }
            else
            {
                // Stage 1 Exclusive Mid-Boss roster: Lumberjack Juggernaut & Granny Wolf!
                if (stageIndex % 2 == 0)
                {
                    _activeBoss = SpawnWolf(WolfKind.LumberBruteMidBoss, bossHp, speedMult, dmgMult);
                    spawnBanner = L10n.Get("boss.lumber_spawn", "木こり鎧の暴走巨狼出現！");
                }
                else
                {
                    _activeBoss = SpawnWolf(WolfKind.GrannyMidBoss, bossHp, speedMult, dmgMult);
                    spawnBanner = L10n.Get("boss.granny_spawn", "おばあちゃん変装オオカミ出現！");
                }
            }

            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayWolfHowl();
            if (FeelAndVfxManager.Instance != null && _player != null)
            {
                FeelAndVfxManager.Instance.SpawnFloatingText(_player.transform.position + Vector3.up * 2.2f, spawnBanner, Palette.AccentDanger, 1.35f);
            }
        }

        public void SpawnBossMinionWave(WolfKind bossKind, Vector3 bossPos)
        {
            var loop = GameLoop.Instance;
            var diff = MetaProgressionDatabase.GetDifficulty(loop != null ? loop.ActiveDifficulty : DifficultyMode.Normal);
            var stageMeta = MetaProgressionDatabase.GetStage(loop != null ? loop.ActiveStage : StageId.FullMoonForest);
            float hpScale = 1.6f * diff.EnemyHpMult * stageMeta.EnemyHpMult;
            float speedMult = diff.EnemySpeedMult * stageMeta.EnemySpeedMult;
            float dmgMult = diff.EnemyDamageMult;

            WolfKind minionKind = bossKind switch
            {
                WolfKind.GlacialEmperorBoss => WolfKind.IceMirrorWolf,
                WolfKind.BloodMoonKingBoss => WolfKind.DreadKnightWolf,
                _ => WolfKind.BrambleStalker
            };

            float limit = _player != null ? _player.ArenaRadius - 1.0f : 27f;
            for (int i = 0; i < 3; i++)
            {
                if (_activeWolves.Count >= 335) break;
                float ang = (i * 120f + UnityEngine.Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
                Vector3 pos = bossPos + new Vector3(Mathf.Cos(ang) * 3.0f, 0f, Mathf.Sin(ang) * 3.0f);
                if (pos.sqrMagnitude > limit * limit) pos = pos.normalized * limit;
                pos.y = 0f;

                var w = _wolfPool.Get();
                w.transform.position = pos;
                w.Initialize(minionKind, hpScale, speedMult, dmgMult, OnWolfKilled);
                _activeWolves.Add(w);
            }
        }

        void TickStageGimmick(float dt, GameLoop loop, float hpScale)
        {
            var atkMgr = EnemyAttackManager.Instance;

            if (loop.ActiveStage == StageId.FullMoonForest)
            {
                if (_fairyBuffTimer > 0f) _fairyBuffTimer -= dt;
                if (_galeWindTimer > 0f)
                {
                    _galeWindTimer -= dt;
                    if (_player != null) _player.SetExternalWindPush(_galeWindDir * 1.45f);
                    _windVfxTimer -= dt;
                    if (_windVfxTimer <= 0f && FeelAndVfxManager.Instance != null && _player != null)
                    {
                        _windVfxTimer = 0.35f;
                        FeelAndVfxManager.Instance.PlayTurbulentRibbonSwirl(_player.transform.position + Vector3.up * 0.6f, Palette.AccentWind, Palette.AccentHeal, 4, 2.2f, 1.15f, 1.85f);
                    }
                }
                else if (_player != null)
                {
                    _player.SetExternalWindPush(Vector3.zero);
                }

                float moveMult = (1f + (_fairyBuffTimer > 0f ? 0.26f : 0f) + (_galeWindTimer > 0f ? 0.14f : 0f));
                float mikiriMult = _fairyBuffTimer > 0f ? 1.40f : 1f;
                float cdMult = _galeWindTimer > 0f ? 0.86f : 1f;
                float spiritMult = _fairyBuffTimer > 0f ? 1.20f : 1f;
                loop.SetStageBuff(1f, spiritMult, moveMult, mikiriMult, cdMult);

                // Gimmick 1: Fairy Lantern Blessing Ring
                _gimmickCooldown -= dt;
                if (_gimmickCooldown <= 0f && atkMgr != null)
                {
                    _gimmickCooldown = 16f;
                    Vector3 anchor = ForestLanternAnchors[UnityEngine.Random.Range(0, ForestLanternAnchors.Length)];
                    Vector2 jitter = UnityEngine.Random.insideUnitCircle * 2.2f;
                    atkMgr.SpawnFairyLanternRing(anchor + new Vector3(jitter.x, 0f, jitter.y), 3.1f, 10.0f);
                }

                // Gimmick 2: Full-Moon Forest Gale Tailwind
                _secondaryGimmickCooldown -= dt;
                if (_secondaryGimmickCooldown <= 0f && _player != null)
                {
                    _secondaryGimmickCooldown = 25f;
                    _galeWindTimer = 6.0f;
                    float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    _galeWindDir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    if (FeelAndVfxManager.Instance != null)
                    {
                        FeelAndVfxManager.Instance.SpawnFloatingText(_player.transform.position + Vector3.up * 2.1f, L10n.Get("vfx.forest_gale", "満月の追い風！ 連撃＆移動スピード上昇！"), Palette.AccentWind, 1.18f);
                    }
                }
                return;
            }

            if (loop.ActiveStage == StageId.SilverFrostGorge)
            {
                loop.SetStageBuff(1f, 1f);

                // Blizzard crosswind + falling icicles
                if (_blizzardTimer > 0f)
                {
                    _blizzardTimer -= dt;
                    if (_player != null) _player.SetExternalWindPush(_blizzardDir * 1.55f);
                    _windVfxTimer -= dt;
                    if (_windVfxTimer <= 0f && FeelAndVfxManager.Instance != null && _player != null)
                    {
                        _windVfxTimer = 0.32f;
                        FeelAndVfxManager.Instance.PlayImpactSmoke(_player.transform.position + Vector3.up * 0.5f, Palette.FrostCrystal, 5, 3.2f, 1.1f);
                    }
                }
                else if (_player != null)
                {
                    _player.SetExternalWindPush(Vector3.zero);
                }

                _secondaryGimmickCooldown -= dt;
                if (_secondaryGimmickCooldown <= 0f && _player != null && atkMgr != null)
                {
                    _secondaryGimmickCooldown = 19f;
                    _blizzardTimer = 4.8f;
                    float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    _blizzardDir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    if (FeelAndVfxManager.Instance != null)
                    {
                        FeelAndVfxManager.Instance.SpawnFloatingText(_player.transform.position + Vector3.up * 2.1f, L10n.Get("vfx.blizzard_icicle", "猛吹雪＆落下つらら注意！（砕氷跡で高速移動）"), Palette.FrostCrystal, 1.18f);
                    }
                    float wolfDmg = 135f * Mathf.Max(1f, hpScale * 0.7f);
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 off = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(2.8f, 7.8f);
                        atkMgr.SpawnIcicleFall(_player.transform.position + new Vector3(off.x, 0f, off.y), 2.6f, 1.25f + i * 0.28f, wolfDmg, 16f);
                    }
                }

                if (_frostTelegraphActive)
                {
                    _frostTelegraphTimer -= dt;
                    if (_frostTelegraphTimer <= 0f)
                    {
                        _frostTelegraphActive = false;
                        TriggerFrostNova(_frostCenter, hpScale);
                    }
                }
                else
                {
                    _gimmickCooldown -= dt;
                    if (_gimmickCooldown <= 0f && _player != null)
                    {
                        _gimmickCooldown = 14f;
                        Vector2 off = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(3.2f, 6.8f);
                        Vector3 pos = _player.transform.position + new Vector3(off.x, 0f, off.y);
                        float lim = _player.ArenaRadius - 3.5f;
                        if (pos.sqrMagnitude > lim * lim) pos = pos.normalized * lim;
                        pos.y = 0f;

                        _frostCenter = pos;
                        _frostTelegraphActive = true;
                        _frostTelegraphTimer = 1.6f;
                        if (FeelAndVfxManager.Instance != null)
                        {
                            FeelAndVfxManager.Instance.PlayFrostNovaTelegraph(pos, 8.0f, 1.6f);
                        }
                    }
                }
            }
            else if (loop.ActiveStage == StageId.CrimsonCastleRuins)
            {
                if (_player != null) _player.SetExternalWindPush(Vector3.zero);

                // Secondary Gimmick: Indiscriminate Blood-Moon Lightning OR Brazier Cross-Flame!
                _secondaryGimmickCooldown -= dt;
                if (_secondaryGimmickCooldown <= 0f && _player != null && atkMgr != null)
                {
                    _secondaryGimmickCooldown = 14.5f;
                    _ruinsHazardCycle++;
                    float wolfDmg = 185f * Mathf.Max(1f, hpScale * 0.75f);

                    if (_ruinsHazardCycle % 2 == 1)
                    {
                        if (FeelAndVfxManager.Instance != null)
                        {
                            FeelAndVfxManager.Instance.SpawnFloatingText(_player.transform.position + Vector3.up * 2.1f, L10n.Get("vfx.blood_lightning", "紅月の無差別落雷！ 敵を誘導して巻き込め！"), Palette.RuinsEclipse, 1.18f);
                        }
                        for (int i = 0; i < 3; i++)
                        {
                            Vector2 off = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(2.4f, 7.2f);
                            atkMgr.SpawnBloodLightningStrike(_player.transform.position + new Vector3(off.x, 0f, off.y), 2.75f, 1.20f + i * 0.25f, wolfDmg, 18f);
                        }
                    }
                    else
                    {
                        // Pick nearest Castle Fire Brazier and erupt a Cross-Flame!
                        Vector3 bestBrazier = RuinsBrazierAnchors[0];
                        float bestSq = float.MaxValue;
                        for (int b = 0; b < RuinsBrazierAnchors.Length; b++)
                        {
                            float sq = (RuinsBrazierAnchors[b] - _player.transform.position).sqrMagnitude;
                            if (sq < bestSq) { bestSq = sq; bestBrazier = RuinsBrazierAnchors[b]; }
                        }
                        bool diag = (_ruinsHazardCycle % 4 == 0);
                        atkMgr.SpawnBrazierCrossFlame(bestBrazier, diag, 9.5f, 1.35f, wolfDmg * 0.85f, 18f);
                        if (FeelAndVfxManager.Instance != null)
                        {
                            FeelAndVfxManager.Instance.SpawnFloatingText(bestBrazier + Vector3.up * 2.2f, L10n.Get("vfx.brazier_cross", "篝火暴走！ 十字火炎放射！"), Palette.RuinsBrazierFlame, 1.18f);
                        }
                    }
                }

                if (_sigilActive)
                {
                    _sigilTimer -= dt;
                    _sigilPulseTimer -= dt;
                    if (_sigilPulseTimer <= 0f)
                    {
                        _sigilPulseTimer = 1.8f;
                        if (FeelAndVfxManager.Instance != null)
                        {
                            FeelAndVfxManager.Instance.PlayMagicCircle(_sigilCenter, 8.6f, 9.0f, Palette.RuinsRuneGold, Palette.RuinsEclipse, 1.85f, 48f, true);
                        }
                    }

                    bool inside = false;
                    if (_player != null)
                    {
                        Vector3 d = _player.transform.position - _sigilCenter;
                        d.y = 0f;
                        inside = d.sqrMagnitude <= 4.6f * 4.6f;
                    }
                    loop.SetStageBuff(inside ? 1.20f : 1f, inside ? 1.30f : 1f);

                    if (_sigilTimer <= 0f)
                    {
                        _sigilActive = false;
                        loop.SetStageBuff(1f, 1f);
                    }
                }
                else
                {
                    loop.SetStageBuff(1f, 1f);
                    _gimmickCooldown -= dt;
                    if (_gimmickCooldown <= 0f && _player != null)
                    {
                        _gimmickCooldown = 16f;
                        Vector2 off = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(4.0f, 8.5f);
                        Vector3 pos = _player.transform.position + new Vector3(off.x, 0f, off.y);
                        float lim = _player.ArenaRadius - 4.5f;
                        if (pos.sqrMagnitude > lim * lim) pos = pos.normalized * lim;
                        pos.y = 0f;

                        _sigilCenter = pos;
                        _sigilActive = true;
                        _sigilTimer = 7.5f;
                        _sigilPulseTimer = 1.75f;

                        if (FeelAndVfxManager.Instance != null)
                        {
                            FeelAndVfxManager.Instance.PlayMagicCircle(pos, 8.6f, 9.2f, Palette.RuinsRuneGold, Palette.RuinsEclipse, 1.9f, 52f, true);
                            FeelAndVfxManager.Instance.PlayImpactCrown(pos, 1.6f, 7.6f, 2.2f, Palette.RuinsEclipse, Palette.RuinsRuneGold, 0.52f, true);
                            FeelAndVfxManager.Instance.SpawnFloatingText(pos + Vector3.up * 2.0f, L10n.Get("vfx.blood_sigil", "紅月魔力陣！ 攻撃+20%＆闘気+30%"), Palette.AccentEvoGold, 1.18f);
                        }
                    }
                }
            }
        }

        void TriggerFrostNova(Vector3 center, float hpScale)
        {
            float wolfRadius = 4.6f;
            float dmg = 65f * Mathf.Max(1f, hpScale * 0.65f);
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayFrostNovaEruption(center, wolfRadius);
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayExplosion(center);

            int hitCount = 0;
            for (int i = _activeWolves.Count - 1; i >= 0; i--)
            {
                if (i >= _activeWolves.Count) continue;
                var w = _activeWolves[i];
                if (w == null || w.IsDead) continue;
                Vector3 d = w.transform.position - center;
                d.y = 0f;
                float r = wolfRadius + w.HitRadius;
                if (d.sqrMagnitude <= r * r)
                {
                    hitCount++;
                    w.ApplySlow(0.60f, 2.5f);
                    w.ApplyVulnerable(3.5f);
                    w.ApplyDamage(dmg, d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward, 8.5f, source: DamageSourceId.RelicsAndEnv);
                }
            }
            if (hitCount > 0 && FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.SpawnFloatingText(center + Vector3.up * 1.6f, L10n.Get("vfx.frost_shatter", "氷結砕破！"), Palette.FrostCrystal, 1.25f);
            }
            if (_player != null)
            {
                Vector3 pd = _player.transform.position - center;
                pd.y = 0f;
                if (pd.sqrMagnitude <= 3.5f * 3.5f)
                {
                    _player.ApplyStageChill(1.5f);
                }
            }
        }

        WolfKind PickWaveWolfKind(float progress, bool crimsonHard, StageId stage)
        {
            float r = UnityEngine.Random.value;

            // Stage 2: Silver Frost Gorge (Exclusive: FrostHound, IceMirrorWolf, AvalancheGoliath)
            if (stage == StageId.SilverFrostGorge)
            {
                if (progress < 0.24f)
                {
                    if (r < 0.26f) return WolfKind.FrostHound;
                    if (r < 0.42f) return WolfKind.IceMirrorWolf;
                    if (r < 0.62f) return WolfKind.SwarmPup;
                    if (r < 0.80f) return WolfKind.Lunge;
                    return WolfKind.Hungry;
                }
                if (r < 0.20f) return WolfKind.FrostHound;
                if (r < 0.36f) return WolfKind.IceMirrorWolf;
                if (r < 0.49f) return WolfKind.AvalancheGoliath;
                if (r < 0.62f) return WolfKind.ShadowStalker;
                if (r < 0.74f) return WolfKind.SwarmPup;
                if (r < 0.84f) return WolfKind.ArmoredBrute;
                if (r < 0.92f) return WolfKind.HowlerShaman;
                return WolfKind.PackBannerLeader;
            }

            // Stage 3: Crimson Castle Ruins (Exclusive: ReaperWolf, BloodNobleWolf, DreadKnightWolf)
            if (stage == StageId.CrimsonCastleRuins)
            {
                if (progress < 0.24f)
                {
                    if (r < 0.22f) return WolfKind.BloodNobleWolf;
                    if (r < 0.40f) return WolfKind.BomberPup;
                    if (r < 0.60f) return WolfKind.SwarmPup;
                    if (r < 0.78f) return WolfKind.Lunge;
                    return WolfKind.ShadowStalker;
                }
                if (r < 0.18f) return WolfKind.BloodNobleWolf;
                if (r < 0.33f) return WolfKind.DreadKnightWolf;
                if (r < 0.48f) return WolfKind.ReaperWolf;
                if (r < 0.62f) return WolfKind.BomberPup;
                if (r < 0.74f) return WolfKind.ShadowStalker;
                if (r < 0.84f) return WolfKind.HowlerShaman;
                if (r < 0.92f) return WolfKind.PackBannerLeader;
                return WolfKind.SwarmPup;
            }

            // Stage 1: Full Moon Forest (Exclusive: BrambleStalker, AncientTreantWolf)
            if (progress < 0.24f)
            {
                if (r < 0.24f) return WolfKind.BrambleStalker;
                if (r < 0.44f) return WolfKind.SwarmPup;
                if (r < 0.56f) return WolfKind.BomberPup;
                if (r < 0.76f) return WolfKind.Lunge;
                return WolfKind.Hungry;
            }
            if (r < 0.18f) return WolfKind.BrambleStalker;
            if (r < 0.31f) return WolfKind.AncientTreantWolf;
            if (r < 0.45f) return WolfKind.SwarmPup;
            if (r < 0.56f) return WolfKind.BomberPup;
            if (r < 0.68f) return WolfKind.Lunge;
            if (r < 0.79f) return WolfKind.ShadowStalker;
            if (r < 0.88f) return WolfKind.ArmoredBrute;
            if (r < 0.94f) return WolfKind.HowlerShaman;
            return WolfKind.PackBannerLeader;
        }

        void SpawnSwarmPack(float progress, float hpScale, float speedMult, float dmgMult)
        {
            Vector3 center = _player != null ? _player.transform.position : Vector3.zero;
            float baseAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float baseRadius = UnityEngine.Random.Range(SpawnRadiusMin + 1f, SpawnRadiusMax - 1f);
            Vector3 packAnchor = center + new Vector3(Mathf.Cos(baseAngle) * baseRadius, 0f, Mathf.Sin(baseAngle) * baseRadius);

            int packSize = Mathf.RoundToInt(Mathf.Lerp(5f, 9f, progress));
            float limit = _player != null ? _player.ArenaRadius - 0.6f : 27f;

            for (int i = 0; i < packSize; i++)
            {
                Vector2 jitter = UnityEngine.Random.insideUnitCircle * 2.2f;
                Vector3 pos = packAnchor + new Vector3(jitter.x, 0f, jitter.y);
                if (pos.sqrMagnitude > limit * limit) pos = pos.normalized * limit;
                pos.y = 0f;

                var wolf = _wolfPool.Get();
                wolf.transform.position = pos;
                wolf.Initialize(WolfKind.SwarmPup, hpScale, speedMult, dmgMult, OnWolfKilled);
                _activeWolves.Add(wolf);
            }
        }

        public WolfEntity SpawnWolf(WolfKind kind, float hpScale, float speedMult = 1f, float dmgMult = 1f)
        {
            Vector3 center = _player != null ? _player.transform.position : Vector3.zero;
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float radius = UnityEngine.Random.Range(SpawnRadiusMin, SpawnRadiusMax);
            Vector3 spawnPos = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            float limit = _player != null ? _player.ArenaRadius - 0.5f : 27.5f;
            if (spawnPos.sqrMagnitude > limit * limit) spawnPos = spawnPos.normalized * limit;
            spawnPos.y = 0f;

            var wolf = _wolfPool.Get();
            wolf.transform.position = spawnPos;
            wolf.Initialize(kind, hpScale, speedMult, dmgMult, OnWolfKilled);
            _activeWolves.Add(wolf);
            return wolf;
        }

        public WolfEntity SpawnTwinFangPair(float hpScale, float speedMult = 1f, float dmgMult = 1f)
        {
            Vector3 center = _player != null ? _player.transform.position : Vector3.zero;
            float baseAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float radius = Mathf.Lerp(SpawnRadiusMin, SpawnRadiusMax, 0.45f);
            float limit = _player != null ? _player.ArenaRadius - 0.8f : 27.2f;

            WolfEntity first = null;
            for (int t = 0; t < 2; t++)
            {
                float ang = baseAngle + (t == 0 ? -0.68f : 0.68f);
                Vector3 spawnPos = center + new Vector3(Mathf.Cos(ang) * radius, 0f, Mathf.Sin(ang) * radius);
                if (spawnPos.sqrMagnitude > limit * limit) spawnPos = spawnPos.normalized * limit;
                spawnPos.y = 0f;

                var wolf = _wolfPool.Get();
                wolf.transform.position = spawnPos;
                wolf.Initialize(WolfKind.TwinFangMidBoss, hpScale, speedMult, dmgMult, OnWolfKilled);
                wolf.SyncInitialLungeCooldown(1.25f);
                _activeWolves.Add(wolf);
                if (t == 0) first = wolf;
            }
            return first;
        }

        void OnWolfKilled(WolfEntity wolf)
        {
            _activeWolves.Remove(wolf);
            Vector3 deathPos = wolf.transform.position;
            int xp = wolf.XpReward;
            float deadMaxHp = wolf.MaxHp;
            WolfKind kind = wolf.Kind;
            bool wasAlpha = wolf.IsAlphaTierBoss;
            bool wasMidBoss = wolf.IsMidBoss;
            bool wasFrostbitten = wolf.IsFrostbitten;
            bool wasBleeding = wolf.IsBleeding;
            bool isStageExclusiveElite = kind == WolfKind.AncientTreantWolf
                                      || kind == WolfKind.AvalancheGoliath
                                      || kind == WolfKind.DreadKnightWolf;
            bool dropsChest = kind == WolfKind.LumberBruteMidBoss
                           || kind == WolfKind.GrannyMidBoss
                           || kind == WolfKind.FrostQueenMidBoss
                           || kind == WolfKind.CrimsonKnightMidBoss
                           || kind == WolfKind.GoldenTreasureWolf
                           || (isStageExclusiveElite && UnityEngine.Random.value < 0.08f)
                           || (wasAlpha && GameLoop.Instance != null && GameLoop.Instance.IsEndlessMode)
                           || (kind == WolfKind.TwinFangMidBoss && !HasLivingWolfOfKind(WolfKind.TwinFangMidBoss));

            if (_activeBoss == wolf) _activeBoss = FindBestActiveBoss();
            _wolfPool.Release(wolf);

            if (FeelAndVfxManager.Instance != null)
            {
                bool isGolden = kind == WolfKind.GoldenTreasureWolf;
                bool isBoss = wasAlpha || wasMidBoss;
                FeelAndVfxManager.Instance.PlayEnemyDeathPop(deathPos, Palette.WolfSecondary, isGolden, isBoss);
            }

            var combat = AutoAttackController.ActiveInstance;
            if (combat != null)
            {
                if (wasFrostbitten && combat.HasRelic(RelicKind.RelicFrostHeart))
                {
                    combat.TriggerFrostHeartShatter(deathPos);
                }
                if (wasBleeding && combat.HasRelic(RelicKind.RelicCursedBlade))
                {
                    combat.TriggerCursedBloodBurst(deathPos);
                }
            }

            if (kind == WolfKind.BomberPup)
            {
                TriggerBomberPupExplosion(deathPos, deadMaxHp);
            }
            else if (kind == WolfKind.BrambleStalker)
            {
                if (EnemyAttackManager.Instance != null)
                {
                    EnemyAttackManager.Instance.SpawnPoisonMireField(deathPos, 1.85f, 2.8f);
                }
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.PlayBurst(deathPos + Vector3.up * 0.4f, Palette.AccentHeal, 8, 1.0f, 0.9f, 1.8f);
                }
            }
            else if (kind == WolfKind.PackBannerLeader)
            {
                TriggerBannerBreakShock(deathPos);
            }

            if (PickupManager.Instance != null)
            {
                PickupManager.Instance.SpawnXpGem(deathPos, xp);
                if (dropsChest)
                {
                    PickupManager.Instance.SpawnGrannyChest(deathPos);
                    PickupManager.Instance.SpawnHealMeat(deathPos + new Vector3(1.1f, 0f, 0.4f));
                }
                else if (UnityEngine.Random.value < 0.032f)
                {
                    PickupManager.Instance.SpawnHealMeat(deathPos + new Vector3(0.5f, 0f, 0.3f));
                }
            }

            if (GameLoop.Instance != null)
            {
                float spirit = wasMidBoss ? 22f : (kind == WolfKind.GoldenTreasureWolf ? 15f : (kind == WolfKind.SwarmPup ? 2.0f : 3.8f));
                GameLoop.Instance.RegisterKill(spirit);
                if (wasAlpha)
                {
                    if (GameLoop.Instance.IsEndlessMode)
                    {
                        GameLoop.Instance.AdvanceEndlessLoop();
                    }
                    else
                    {
                        GameLoop.Instance.Win();
                    }
                }
            }
        }

        void TriggerBomberPupExplosion(Vector3 center, float bomberMaxHp)
        {
            float blastR = 3.8f;
            float blastDmg = 48f + bomberMaxHp * 1.15f;
            bool hotSpice = AutoAttackController.ActiveInstance != null
                         && AutoAttackController.ActiveInstance.HasRelic(RelicKind.RelicHotSpice);

            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayFireballExplosion(center, blastR * 0.85f, Palette.AccentDanger, Palette.AccentEvoGold, false);
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayExplosion(center);

            for (int i = _activeWolves.Count - 1; i >= 0; i--)
            {
                if (i >= _activeWolves.Count) continue;
                var w = _activeWolves[i];
                if (w == null || w.IsDead) continue;
                Vector3 d = w.transform.position - center;
                d.y = 0f;
                float r = blastR + w.HitRadius;
                if (d.sqrMagnitude <= r * r)
                {
                    if (hotSpice)
                    {
                        w.ApplyVulnerable(5f);
                        w.ApplySlow(0.75f, 5f);
                    }
                    Vector3 push = d.sqrMagnitude > 0.001f ? d.normalized : Vector3.forward;
                    w.ApplyDamage(blastDmg, push, 14.5f);
                }
            }
        }

        void TriggerBannerBreakShock(Vector3 center)
        {
            float shockR = 7.5f;
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayShockwaveRing(center, 0.8f, shockR * 2.0f, Palette.AccentMikiri, Palette.VfxCoreWhite, 0.30f, true);
                FeelAndVfxManager.Instance.SpawnFloatingText(center + Vector3.up * 1.5f, L10n.Get("vfx.stun_break", "指揮崩壊！ STUN!"), Palette.AccentMikiri, 1.15f);
            }
            for (int i = _activeWolves.Count - 1; i >= 0; i--)
            {
                if (i >= _activeWolves.Count) continue;
                var w = _activeWolves[i];
                if (w == null || w.IsDead) continue;
                Vector3 d = w.transform.position - center;
                d.y = 0f;
                if (d.sqrMagnitude <= shockR * shockR)
                {
                    w.ApplyStun(1.5f);
                    w.ApplyDamage(22f, d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward, 5f);
                }
            }
        }

        bool HasLivingWolfOfKind(WolfKind kind)
        {
            for (int i = 0; i < _activeWolves.Count; i++)
            {
                var w = _activeWolves[i];
                if (w != null && !w.IsDead && w.Kind == kind) return true;
            }
            return false;
        }

        float GetCombinedBossHpRatio(WolfKind kind)
        {
            float cur = 0f;
            float max = 0f;
            for (int i = 0; i < _activeWolves.Count; i++)
            {
                var w = _activeWolves[i];
                if (w != null && !w.IsDead && w.Kind == kind)
                {
                    cur += w.CurrentHp;
                    max += w.MaxHp;
                }
            }
            return max > 0.01f ? Mathf.Clamp01(cur / max) : 0f;
        }

        WolfEntity FindBestActiveBoss()
        {
            WolfEntity fallbackMidBoss = null;
            for (int i = 0; i < _activeWolves.Count; i++)
            {
                var w = _activeWolves[i];
                if (w == null || w.IsDead || !w.IsBoss) continue;
                if (w.IsAlphaTierBoss) return w;
                if (fallbackMidBoss == null) fallbackMidBoss = w;
            }
            return fallbackMidBoss;
        }

        void UpdateStageLighting(StageId stage, float progress, bool crimsonAccent)
        {
            if (_mainLight == null) return;

            if (stage == StageId.SilverFrostGorge)
            {
                Color nightCol = crimsonAccent ? Color.Lerp(Palette.FrostAurora, Palette.AccentDanger, 0.28f) : Palette.FrostAurora;
                if (progress < 0.5f)
                {
                    float t = progress * 2f;
                    _mainLight.color = Color.Lerp(Palette.FrostDawn, Palette.MoonNight, t);
                    _mainLight.intensity = Mathf.Lerp(1.24f, 1.08f, t);
                    RenderSettings.fogColor = Color.Lerp(Palette.FrostFog, Palette.Shadow, t * 0.45f);
                }
                else
                {
                    float t = (progress - 0.5f) * 2f;
                    _mainLight.color = Color.Lerp(Palette.MoonNight, nightCol, t);
                    _mainLight.intensity = Mathf.Lerp(1.08f, 0.98f, t);
                    RenderSettings.fogColor = Color.Lerp(Palette.FrostFog * 0.85f, Palette.Shadow, t * 0.65f);
                }
                return;
            }

            if (stage == StageId.CrimsonCastleRuins)
            {
                if (progress < 0.5f)
                {
                    float t = progress * 2f;
                    _mainLight.color = Color.Lerp(Palette.RuinsDusk, Palette.RedHoodPrimary, t * 0.55f);
                    _mainLight.intensity = Mathf.Lerp(1.12f, 1.02f, t);
                    RenderSettings.fogColor = Color.Lerp(Palette.RuinsFog, Palette.Shadow, t * 0.35f);
                }
                else
                {
                    float t = (progress - 0.5f) * 2f;
                    _mainLight.color = Color.Lerp(Palette.RedHoodPrimary, Palette.RuinsEclipse, t);
                    _mainLight.intensity = Mathf.Lerp(1.02f, 0.95f, t);
                    RenderSettings.fogColor = Color.Lerp(Palette.RuinsFog, Palette.RuinsFog * 0.72f, t);
                }
                return;
            }

            Color forestNight = crimsonAccent ? Color.Lerp(Palette.MoonNight, Palette.AccentDanger, 0.42f) : Palette.MoonNight;
            if (progress < 0.5f)
            {
                float t = progress * 2f;
                _mainLight.color = Color.Lerp(Palette.SunDay, Palette.SunDusk, t);
                _mainLight.intensity = Mathf.Lerp(1.2f, 1.05f, t);
                RenderSettings.fogColor = Color.Lerp(Palette.SkyBottom, Palette.Shadow, t * 0.5f);
            }
            else
            {
                float t = (progress - 0.5f) * 2f;
                _mainLight.color = Color.Lerp(Palette.SunDusk, forestNight, t);
                _mainLight.intensity = Mathf.Lerp(1.05f, 0.94f, t);
                RenderSettings.fogColor = Color.Lerp(Palette.Shadow * 0.8f, Palette.Shadow, t);
            }
        }
    }
}
