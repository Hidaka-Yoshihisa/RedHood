using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RedHoodSurvivor
{
    public sealed class UpgradeOption
    {
        public UpgradeKind Kind;
        public bool IsWeapon;
        public bool IsOwned;
        public string Title;
        public string Subtitle;
        public string SynergyHint;
        public bool IsSynergyMatch;
        public Color Accent;
        public int NextLevel;
    }

    public sealed class ChestRewardResult
    {
        public bool IsEvolution;
        public bool IsRelic;
        public string Heading;
        public string Title;
        public string RecipeLine;
        public string Description;
        public Color Accent;
    }

    /// <summary>
    /// Single owner of the active run state, difficulty mode, opening weapon pick,
    /// reroll charges, level-up choices, chest relic rewards, and high-score calculation.
    /// </summary>
    public class GameLoop : MonoBehaviour
    {
        public static GameLoop Instance { get; private set; }

        [Header("Run Targets (Live-Tunable)")]
        public float TargetRunSeconds = 180f;
        public float MidBossSpawnSeconds = 45f;
        public float XpBaseRequirement = 22f;
        public float XpGrowthPerLevel = 15f;

        public RunState State { get; private set; } = RunState.Title;
        public DifficultyMode ActiveDifficulty { get; private set; } = DifficultyMode.Normal;
        public StageId ActiveStage { get; private set; } = StageId.FullMoonForest;
        public bool IsEndlessMode => ActiveDifficulty == DifficultyMode.Endless;
        public int EndlessLoopCount { get; private set; } = 1;
        public int EndlessLoopsCleared => Mathf.Max(0, EndlessLoopCount - 1);
        public float StageDamageMultiplier { get; private set; } = 1f;
        public float StageSpiritMultiplier { get; private set; } = 1f;
        public float StageMoveSpeedMultiplier { get; private set; } = 1f;
        public float StageMikiriRangeMultiplier { get; private set; } = 1f;
        public float StageCooldownMultiplier { get; private set; } = 1f;
        public bool IsInBloodSigil => StageDamageMultiplier > 1.01f;
        public float ElapsedSeconds { get; private set; }
        public int Level { get; private set; } = 1;
        public float CurrentXp { get; private set; }
        public float NextLevelXp { get; private set; }
        public int KillCount { get; private set; }
        public int MikiriCount { get; private set; }
        public float SpiritGauge { get; private set; } // 0..100
        public bool IsAwakened { get; private set; }
        public float AwakeningTimeRemaining { get; private set; }
        public float AwakeningDuration = 10f;
        public bool BossSpawned { get; private set; }
        public bool BossIsAlpha { get; private set; }
        public float BossHpRatio { get; private set; }
        public string ActiveBossName { get; private set; } = "";
        public ChestRewardResult LastChestReward { get; private set; }

        public int RerollsRemaining { get; private set; } = MetaProgressionDatabase.BaseStartingRerolls;
        public bool IsOpeningWeaponChoice { get; private set; }
        public int LastRunScore { get; private set; }
        public bool LastRunWasNewBestScore { get; private set; }

        public float HitStopRemaining { get; private set; }

        private static bool _openHubOnLoad;
        private static bool _startPlayingOnLoad;

        public event Action<RunState> StateChanged;
        public event Action<int> LevelUpTriggered;
        public event Action ChoicesChanged;
        public event Action<ChestRewardResult> ChestOpened;
        public event Action<float, float> XpChanged;
        public event Action<int, int> StatsChanged;
        public event Action<float, bool> SpiritChanged;
        public event Action<bool> AwakeningChanged;

        private readonly List<UpgradeOption> _currentChoices = new List<UpgradeOption>();
        public IReadOnlyList<UpgradeOption> CurrentChoices => _currentChoices;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ResetCounters();
            Time.timeScale = 1f;
        }

        void Start()
        {
            if (_startPlayingOnLoad)
            {
                _startPlayingOnLoad = false;
                _openHubOnLoad = false;
                StartRun();
            }
            else if (_openHubOnLoad)
            {
                _openHubOnLoad = false;
                OpenHub();
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        void ResetCounters()
        {
            ElapsedSeconds = 0f;
            Level = 1;
            CurrentXp = 0f;
            NextLevelXp = XpBaseRequirement;
            KillCount = 0;
            MikiriCount = 0;
            SpiritGauge = 20f;
            IsAwakened = false;
            AwakeningTimeRemaining = 0f;
            BossSpawned = false;
            BossIsAlpha = false;
            BossHpRatio = 0f;
            ActiveBossName = "";
            LastChestReward = null;
            HitStopRemaining = 0f;
            RerollsRemaining = MetaProgressionDatabase.BaseStartingRerolls;
            IsOpeningWeaponChoice = false;
            LastRunScore = 0;
            LastRunWasNewBestScore = false;
            EndlessLoopCount = 1;
            StageDamageMultiplier = 1f;
            StageSpiritMultiplier = 1f;
            StageMoveSpeedMultiplier = 1f;
            StageMikiriRangeMultiplier = 1f;
            StageCooldownMultiplier = 1f;
        }

        public void SetStageBuff(float dmgMult, float spiritMult, float moveMult = 1f, float mikiriMult = 1f, float cdMult = 1f)
        {
            StageDamageMultiplier = Mathf.Max(1f, dmgMult);
            StageSpiritMultiplier = Mathf.Max(1f, spiritMult);
            StageMoveSpeedMultiplier = Mathf.Max(0.7f, moveMult);
            StageMikiriRangeMultiplier = Mathf.Max(1f, mikiriMult);
            StageCooldownMultiplier = Mathf.Clamp(cdMult, 0.7f, 1.15f);
        }

        public void AdvanceEndlessLoop()
        {
            if (!IsEndlessMode) return;
            int cleared = EndlessLoopCount;
            EndlessLoopCount++;
            GrantBonusRerolls(1);
            var player = FindAnyObjectByType<RedHoodController>();
            if (player != null) player.Heal(60f);
            AddSpirit(35f);
            if (GameShellUI.Instance != null)
            {
                GameShellUI.Instance.TriggerMilestoneBanner(
                    L10n.Format("ui.banner.endless_loop", "LOOP {0} 突破！ 次の修羅へ！", cleared),
                    Palette.AccentEvoGold);
            }
            if (SynthAudioManager.Instance != null)
            {
                SynthAudioManager.Instance.PlayEvolutionFanfare();
            }
        }

        void Update()
        {
            if (HitStopRemaining > 0f)
            {
                HitStopRemaining -= Time.unscaledDeltaTime;
                if (HitStopRemaining <= 0f)
                {
                    HitStopRemaining = 0f;
                    ApplyTimeScale();
                }
            }

            if (State != RunState.Playing) return;

            ElapsedSeconds += Time.deltaTime;

            if (IsAwakened)
            {
                AwakeningTimeRemaining -= Time.deltaTime;
                SpiritGauge = Mathf.Max(0f, (AwakeningTimeRemaining / AwakeningDuration) * 100f);
                SpiritChanged?.Invoke(SpiritGauge, true);
                if (AwakeningTimeRemaining <= 0f)
                {
                    IsAwakened = false;
                    AwakeningTimeRemaining = 0f;
                    SpiritGauge = 0f;
                    AwakeningChanged?.Invoke(false);
                    SpiritChanged?.Invoke(0f, false);
                }
            }
        }

        public void RequestHitStop(float unscaledDuration)
        {
            if (State != RunState.Playing) return;
            HitStopRemaining = Mathf.Max(HitStopRemaining, unscaledDuration);
            Time.timeScale = 0.05f;
        }

        public void OpenHub()
        {
            if (State != RunState.Title) return;
            SetState(RunState.Hub);
        }

        public void StartRun()
        {
            if (State != RunState.Title && State != RunState.Hub) return;

            ActiveDifficulty = LiveServicesBootstrap.Instance != null && LiveServicesBootstrap.Instance.Progress != null
                ? LiveServicesBootstrap.Instance.Progress.GetSelectedDifficulty()
                : DifficultyMode.Normal;
            ActiveStage = LiveServicesBootstrap.Instance != null && LiveServicesBootstrap.Instance.Progress != null
                ? LiveServicesBootstrap.Instance.Progress.GetSelectedStage()
                : StageId.FullMoonForest;

            if (ArenaBootstrap.Instance != null)
            {
                ArenaBootstrap.Instance.ApplyStage(ActiveStage);
            }

            ResetCounters();
            CombatDamageTracker.Reset();
            EnemyManager.Instance?.ResetForRun();

            var player = FindAnyObjectByType<RedHoodController>();
            if (player != null)
            {
                player.ResetForRun();
                player.transform.rotation = Quaternion.identity;
            }

            var combat = FindAnyObjectByType<AutoAttackController>();
            if (combat != null)
            {
                combat.ResetForNewRun();
            }

            XpChanged?.Invoke(CurrentXp, NextLevelXp);
            StatsChanged?.Invoke(KillCount, MikiriCount);
            SpiritChanged?.Invoke(SpiritGauge, IsAwakened);

            IsOpeningWeaponChoice = true;
            BuildUpgradeChoices(weaponsOnly: true, excludeCurrent: false);
            SetState(RunState.LevelUp);
            ChoicesChanged?.Invoke();
        }

        public void GrantBonusRerolls(int amount)
        {
            if (amount <= 0) return;
            RerollsRemaining += amount;
            ChoicesChanged?.Invoke();
        }

        public bool TryRerollChoices()
        {
            if (State != RunState.LevelUp || RerollsRemaining <= 0) return false;
            RerollsRemaining--;
            BuildUpgradeChoices(weaponsOnly: IsOpeningWeaponChoice, excludeCurrent: true);
            ChoicesChanged?.Invoke();
            return true;
        }

        public void TogglePause()
        {
            if (State == RunState.Playing)
            {
                SetState(RunState.Paused);
            }
            else if (State == RunState.Paused)
            {
                SetState(RunState.Playing);
            }
        }

        public void AddXp(float amount)
        {
            if (State != RunState.Playing) return;
            float xpMult = AutoAttackController.ActiveInstance != null
                ? AutoAttackController.ActiveInstance.XpGainMultiplier
                : 1f;
            CurrentXp += amount * xpMult;

            while (CurrentXp >= NextLevelXp)
            {
                CurrentXp -= NextLevelXp;
                Level++;
                NextLevelXp = XpBaseRequirement + (Level - 1) * XpGrowthPerLevel + Mathf.Max(0, Level - 8) * 3f;
                IsOpeningWeaponChoice = false;
                BuildUpgradeChoices(weaponsOnly: false, excludeCurrent: false);
                if (_currentChoices.Count > 0)
                {
                    SetState(RunState.LevelUp);
                    LevelUpTriggered?.Invoke(Level);
                    ChoicesChanged?.Invoke();
                    break;
                }
                else
                {
                    var player = FindAnyObjectByType<RedHoodController>();
                    if (player != null) player.Heal(18f);
                    AddSpirit(22f);
                }
            }
            XpChanged?.Invoke(CurrentXp, NextLevelXp);
        }

        public void ForceLevelUpForTest()
        {
            if (State != RunState.Playing) return;
            CurrentXp = 0f;
            Level++;
            NextLevelXp = XpBaseRequirement + (Level - 1) * XpGrowthPerLevel + Mathf.Max(0, Level - 8) * 3f;
            IsOpeningWeaponChoice = false;
            BuildUpgradeChoices(weaponsOnly: false, excludeCurrent: false);
            SetState(RunState.LevelUp);
            LevelUpTriggered?.Invoke(Level);
            ChoicesChanged?.Invoke();
            XpChanged?.Invoke(CurrentXp, NextLevelXp);
        }

        public void ApplyUpgradeChoice(int index)
        {
            if (State != RunState.LevelUp) return;
            if (index < 0 || index >= _currentChoices.Count) return;

            var choice = _currentChoices[index];
            var combat = FindAnyObjectByType<AutoAttackController>();
            if (combat != null)
            {
                combat.ApplyUpgrade(choice.Kind);
            }

            IsOpeningWeaponChoice = false;
            SetState(RunState.Playing);

            // Process chained level-ups immediately if surplus XP still exceeds NextLevelXp
            if (CurrentXp >= NextLevelXp)
            {
                AddXp(0f);
            }
        }

        public void OpenGrannyChest(ChestVariant variant = ChestVariant.StandardGranny)
        {
            if (State != RunState.Playing) return;

            var combat = FindAnyObjectByType<AutoAttackController>();
            var player = FindAnyObjectByType<RedHoodController>();

            string stageChestHeading = variant switch
            {
                ChestVariant.ForestElder => L10n.Get("ui.chest.heading_forest", "古樹の黄金宝箱！（満月の森限定）"),
                ChestVariant.GlacialCrystal => L10n.Get("ui.chest.heading_frost", "氷晶の秘宝箱！（氷狼渓谷限定）"),
                ChestVariant.CrimsonReliquary => L10n.Get("ui.chest.heading_ruins", "紅月の魔王棺チェスト！（古城遺跡限定）"),
                _ => L10n.Get("ui.chest.heading_relic", "おばあちゃんの秘宝！（宝箱限定）")
            };

            if (combat != null && combat.TryEvolveWeapon(out UpgradeKind evolvedWeapon))
            {
                var meta = WeaponDatabase.Get(evolvedWeapon);
                var partner = WeaponDatabase.Get(meta.SynergyPartner);
                LastChestReward = new ChestRewardResult
                {
                    IsEvolution = true,
                    IsRelic = false,
                    Heading = L10n.Get("ui.chest.heading_evo", "武器進化！"),
                    Title = meta.EvolvedName,
                    RecipeLine = $"{meta.Name} (LV {WeaponDatabase.MaxWeaponLevel})  ＋  {partner.Name}",
                    Description = meta.EvolvedDesc,
                    Accent = Palette.AccentEvoGold
                };
                if (player != null) player.Heal(25f);
                if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayEvolutionFanfare();
            }
            else
            {
                bool prioritizeStageRelic = variant != ChestVariant.StandardGranny;
                StageId chestStage = variant switch
                {
                    ChestVariant.ForestElder => StageId.FullMoonForest,
                    ChestVariant.GlacialCrystal => StageId.SilverFrostGorge,
                    ChestVariant.CrimsonReliquary => StageId.CrimsonCastleRuins,
                    _ => ActiveStage
                };
                RelicMeta relic = combat != null ? combat.TryGrantRandomChestRelic(chestStage, prioritizeStageRelic) : null;
                if (relic != null)
                {
                    LastChestReward = new ChestRewardResult
                    {
                        IsEvolution = false,
                        IsRelic = true,
                        Heading = relic.ExclusiveStage.HasValue ? stageChestHeading : L10n.Get("ui.chest.heading_relic", "おばあちゃんの秘宝！（宝箱限定）"),
                        Title = relic.Name,
                        RecipeLine = relic.SummaryLine,
                        Description = relic.Description,
                        Accent = relic.Accent
                    };
                    if (player != null) player.Heal(25f);
                    AddSpirit(25f);
                    if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayChestOpen();
                }
                else
                {
                    UpgradeKind? bonus = FindBonusChestUpgrade(combat);
                    if (bonus.HasValue && combat != null)
                    {
                        combat.ApplyUpgrade(bonus.Value);
                        var meta = WeaponDatabase.Get(bonus.Value);
                        int lv = combat.GetLevel(bonus.Value);
                        LastChestReward = new ChestRewardResult
                        {
                            IsEvolution = false,
                            IsRelic = false,
                            Heading = L10n.Get("ui.chest.heading_bonus", "おばあちゃんの宝箱！"),
                            Title = $"{meta.Name} (LV {lv})",
                            RecipeLine = L10n.Get("ui.chest.bonus_recipe", "ボーナス強化  ＋  HP35回復 ＆ 闘気+35%"),
                            Description = meta.Description,
                            Accent = Palette.AccentChest
                        };
                        if (player != null) player.Heal(35f);
                        AddSpirit(35f);
                    }
                    else
                    {
                        GrantBonusRerolls(1);
                        LastChestReward = new ChestRewardResult
                        {
                            IsEvolution = false,
                            IsRelic = false,
                            Heading = L10n.Get("ui.chest.heading_bonus", "おばあちゃんの宝箱！"),
                            Title = L10n.Get("ui.chest.feast_title", "戦闘民族の満腹ごちそう"),
                            RecipeLine = L10n.Get("ui.chest.feast_recipe", "全秘宝＆装備制覇  ＋  HP50回復 ＆ 闘気+50%"),
                            Description = L10n.Get("ui.chest.feast_desc", "おばあちゃん特製のごちそうでHPが大きく回復し闘気がみなぎる！"),
                            Accent = Palette.AccentHeal
                        };
                        if (player != null) player.Heal(50f);
                        AddSpirit(50f);
                    }
                    if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayMilestone();
                }
            }

            SetState(RunState.ChestReward);
            ChestOpened?.Invoke(LastChestReward);
        }

        public void CloseChestReward()
        {
            if (State != RunState.ChestReward) return;
            SetState(RunState.Playing);
        }

        UpgradeKind? FindBonusChestUpgrade(AutoAttackController combat)
        {
            if (combat == null) return null;
            foreach (var w in WeaponDatabase.AllWeapons)
            {
                int lv = combat.GetLevel(w);
                if (lv > 0 && lv < WeaponDatabase.MaxWeaponLevel) return w;
            }
            foreach (var p in WeaponDatabase.AllPassives)
            {
                int lv = combat.GetLevel(p);
                if (lv > 0 && lv < WeaponDatabase.MaxPassiveLevel) return p;
            }
            return null;
        }

        public void RegisterKill(float spiritGain = 4f)
        {
            KillCount++;
            AutoAttackController.ActiveInstance?.OnEnemyKilledForRelics();
            StatsChanged?.Invoke(KillCount, MikiriCount);
            AddSpirit(spiritGain);
        }

        public void RegisterMikiri(float spiritGain = 25f)
        {
            MikiriCount++;
            StatsChanged?.Invoke(KillCount, MikiriCount);
            AddSpirit(spiritGain);
        }

        public void AddSpirit(float amount)
        {
            if (State != RunState.Playing || IsAwakened) return;
            float spiritMult = 1.20f;
            var combat = AutoAttackController.ActiveInstance;
            if (combat != null) spiritMult = combat.SpiritGainMultiplier;

            SpiritGauge = Mathf.Clamp(SpiritGauge + amount * spiritMult, 0f, 100f);
            SpiritChanged?.Invoke(SpiritGauge, false);

            if (SpiritGauge >= 100f)
            {
                IsAwakened = true;
                AwakeningTimeRemaining = AwakeningDuration + (combat != null ? combat.AwakeningBonusSeconds : 0f);
                AwakeningChanged?.Invoke(true);
                SpiritChanged?.Invoke(100f, true);
            }
        }

        public void SetBossStatus(bool active, string bossName, float hpRatio, bool isAlpha = false)
        {
            BossSpawned = active;
            BossIsAlpha = active && isAlpha;
            ActiveBossName = bossName ?? "";
            BossHpRatio = Mathf.Clamp01(hpRatio);
        }

        public void Win()
        {
            if (State == RunState.Playing || State == RunState.LevelUp || State == RunState.ChestReward || State == RunState.Paused)
            {
                FinalizeRunScore(won: true);
                SetState(RunState.Won);
            }
        }

        public void Lose()
        {
            if (State == RunState.Playing || State == RunState.LevelUp || State == RunState.ChestReward || State == RunState.Paused)
            {
                FinalizeRunScore(won: false);
                SetState(RunState.Lost);
            }
        }

        void FinalizeRunScore(bool won)
        {
            int relics = AutoAttackController.ActiveInstance != null
                ? AutoAttackController.ActiveInstance.OwnedRelicCount
                : 0;
            int prevBest = LiveServicesBootstrap.Instance != null && LiveServicesBootstrap.Instance.Progress != null
                ? LiveServicesBootstrap.Instance.Progress.bestScore
                : 0;
            LastRunScore = MetaProgressionDatabase.CalculateRunScore(
                KillCount, MikiriCount, Level, relics, won, ActiveDifficulty, ActiveStage, EndlessLoopsCleared);
            LastRunWasNewBestScore = LastRunScore > prevBest;
        }

        public void ReturnToHub()
        {
            _openHubOnLoad = true;
            _startPlayingOnLoad = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void PlayAgainImmediate()
        {
            _openHubOnLoad = false;
            _startPlayingOnLoad = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void RestartRun()
        {
            PlayAgainImmediate();
        }

        void SetState(RunState next)
        {
            if (State == next) return;
            State = next;
            ApplyTimeScale();
            StateChanged?.Invoke(next);
        }

        void ApplyTimeScale()
        {
            if (State == RunState.Paused || State == RunState.LevelUp || State == RunState.ChestReward || State == RunState.Won || State == RunState.Lost)
            {
                Time.timeScale = 0f;
            }
            else if (HitStopRemaining > 0f)
            {
                Time.timeScale = 0.05f;
            }
            else
            {
                Time.timeScale = 1f;
            }
        }

        void BuildUpgradeChoices(bool weaponsOnly = false, bool excludeCurrent = false)
        {
            HashSet<UpgradeKind> excluded = null;
            if (excludeCurrent && _currentChoices.Count > 0)
            {
                excluded = new HashSet<UpgradeKind>();
                for (int i = 0; i < _currentChoices.Count; i++)
                {
                    excluded.Add(_currentChoices[i].Kind);
                }
            }

            _currentChoices.Clear();
            var combat = FindAnyObjectByType<AutoAttackController>();
            int ownedWeapons = combat != null ? combat.GetOwnedWeaponCount() : 0;
            int ownedPassives = combat != null ? combat.GetOwnedPassiveCount() : 0;

            var freshPool = new List<UpgradeOption>();
            var fallbackPool = new List<UpgradeOption>();
            var passivePartners = new List<UpgradeMeta>(3);

            foreach (var meta in WeaponDatabase.AllMetas())
            {
                if (weaponsOnly && !meta.IsWeapon) continue;

                int lv = combat != null ? combat.GetLevel(meta.Kind) : 0;
                int max = meta.IsWeapon ? WeaponDatabase.MaxWeaponLevel : WeaponDatabase.MaxPassiveLevel;
                if (lv >= max) continue;
                if (!weaponsOnly && lv == 0)
                {
                    if (meta.IsWeapon && ownedWeapons >= WeaponDatabase.MaxWeaponSlots) continue;
                    if (!meta.IsWeapon && ownedPassives >= WeaponDatabase.MaxPassiveSlots) continue;
                }

                bool hasPartner = false;
                string hint;
                if (meta.IsWeapon)
                {
                    var partner = WeaponDatabase.Get(meta.SynergyPartner);
                    hasPartner = combat != null && combat.GetLevel(meta.SynergyPartner) > 0;
                    hint = weaponsOnly
                        ? L10n.Format("ui.synergy.pair", "進化ペア：＋ {0}  →  {1}", partner.Name, meta.EvolvedName)
                        : (hasPartner
                            ? L10n.Format("ui.synergy.active", "シナジー成立！（＋ {0}）", partner.Name)
                            : L10n.Format("ui.synergy.req", "進化条件：＋ {0}", partner.Name));
                }
                else
                {
                    WeaponDatabase.GetPartnerWeaponsForPassive(meta.Kind, passivePartners);
                    string sep = L10n.Get("ui.synergy.sep", "／");
                    string ownedNames = "";
                    string allNames = "";
                    for (int p = 0; p < passivePartners.Count; p++)
                    {
                        var pw = passivePartners[p];
                        if (allNames.Length > 0) allNames += sep;
                        allNames += pw.Name;

                        if (combat != null && combat.GetLevel(pw.Kind) > 0 && !combat.IsEvolved(pw.Kind))
                        {
                            hasPartner = true;
                            if (ownedNames.Length > 0) ownedNames += sep;
                            ownedNames += pw.Name;
                        }
                    }
                    if (!hasPartner && combat != null)
                    {
                        for (int p = 0; p < passivePartners.Count; p++)
                        {
                            var pw = passivePartners[p];
                            if (combat.GetLevel(pw.Kind) > 0)
                            {
                                hasPartner = true;
                                if (ownedNames.Length > 0) ownedNames += sep;
                                ownedNames += pw.Name;
                            }
                        }
                    }
                    hint = hasPartner
                        ? L10n.Format("ui.synergy.active", "シナジー成立！（＋ {0}）", ownedNames)
                        : L10n.Format("ui.synergy.req", "進化条件：＋ {0}", allNames);
                }

                var opt = new UpgradeOption
                {
                    Kind = meta.Kind,
                    IsWeapon = meta.IsWeapon,
                    IsOwned = lv > 0,
                    Title = meta.Name,
                    Subtitle = meta.Description,
                    SynergyHint = hint,
                    IsSynergyMatch = hasPartner,
                    Accent = meta.Accent,
                    NextLevel = lv + 1
                };

                if (excluded != null && excluded.Contains(meta.Kind))
                {
                    fallbackPool.Add(opt);
                }
                else
                {
                    freshPool.Add(opt);
                }
            }

            ShuffleAndPrioritize(freshPool, weaponsOnly, combat);
            ShuffleAndPrioritize(fallbackPool, weaponsOnly, combat);

            for (int i = 0; i < freshPool.Count && _currentChoices.Count < 3; i++)
            {
                _currentChoices.Add(freshPool[i]);
            }
            for (int i = 0; i < fallbackPool.Count && _currentChoices.Count < 3; i++)
            {
                _currentChoices.Add(fallbackPool[i]);
            }
        }

        static void ShuffleAndPrioritize(List<UpgradeOption> pool, bool weaponsOnly, AutoAttackController combat)
        {
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                var tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }

            if (weaponsOnly || pool.Count <= 3) return;

            pool.Sort((a, b) =>
            {
                int lvA = combat != null ? combat.GetLevel(a.Kind) : 0;
                int lvB = combat != null ? combat.GetLevel(b.Kind) : 0;
                int scoreA = (a.IsSynergyMatch ? 2 : 0) + (lvA > 0 ? 1 : 0);
                int scoreB = (b.IsSynergyMatch ? 2 : 0) + (lvB > 0 ? 1 : 0);
                return scoreB.CompareTo(scoreA);
            });

            int mixCap = Mathf.Min(6, pool.Count);
            for (int i = mixCap - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                var tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }
        }
    }
}
