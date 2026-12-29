using UnityEngine;

namespace RedHoodSurvivor
{
    public enum DifficultyMode
    {
        Normal = 0,
        CrimsonMoonHard = 1,
        Endless = 2
    }

    public enum StageId
    {
        FullMoonForest = 0,
        SilverFrostGorge = 1,
        CrimsonCastleRuins = 2
    }

    public sealed class StageMeta
    {
        public StageId Id;
        public string LocPrefix;
        public string NameJa;
        public string ShortTagJa;
        public string SubtitleJa;
        public string GimmickSummaryJa;
        public float EnemyHpMult;
        public float EnemySpeedMult;
        public float XpMult;
        public float ScoreMult;
        public Color Accent;

        public string Name => L10n.Get(LocPrefix + ".name", NameJa);
        public string ShortTag => L10n.Get(LocPrefix + ".short", ShortTagJa);
        public string Subtitle => L10n.Get(LocPrefix + ".sub", SubtitleJa);
        public string GimmickSummary => L10n.Get(LocPrefix + ".gimmick", GimmickSummaryJa);
    }

    public sealed class DifficultyMeta
    {
        public DifficultyMode Mode;
        public string LocPrefix;
        public string NameJa;
        public string SubtitleJa;
        public string RuleSummaryJa;
        public float SpawnRateMult;
        public float MaxCrowdMult;
        public float EnemyHpMult;
        public float EnemySpeedMult;
        public float EnemyDamageMult;
        public float ScoreMult;
        public Color Accent;

        public string Name => L10n.Get(LocPrefix + ".name", NameJa);
        public string Subtitle => L10n.Get(LocPrefix + ".sub", SubtitleJa);
        public string RuleSummary => L10n.Get(LocPrefix + ".rule", RuleSummaryJa);
    }

    /// <summary>
    /// Pure arcade-roguelite stage catalog (3 biomes), difficulty modes (Normal / Hard / Endless),
    /// and high-score calculation. All display strings resolve live from Unity Localization (GameStrings).
    /// </summary>
    public static class MetaProgressionDatabase
    {
        public const int BaseStartingRerolls = 3;

        public static readonly StageMeta[] AllStages =
        {
            new StageMeta
            {
                Id = StageId.FullMoonForest,
                LocPrefix = "stage.forest",
                NameJa = "満月の森",
                ShortTagJa = "森",
                SubtitleJa = "古の巨木と妖精の灯火が宿る王道サバイバル",
                GimmickSummaryJa = "妖精の灯火＆追い風 ｜ 限定宝箱＆秘宝2種 ｜ XP: ×1.00 ｜ スコア: ×1.00",
                EnemyHpMult = 1.0f,
                EnemySpeedMult = 1.0f,
                XpMult = 1.0f,
                ScoreMult = 1.0f,
                Accent = Palette.AccentHeal
            },
            new StageMeta
            {
                Id = StageId.SilverFrostGorge,
                LocPrefix = "stage.frost",
                NameJa = "白銀の氷狼渓谷",
                ShortTagJa = "氷渓谷",
                SubtitleJa = "吹雪と落下つららが荒れ狂う極寒の雪原",
                GimmickSummaryJa = "氷結ノヴァ・吹雪＆落下つらら ｜ 氷晶宝箱＆秘宝2種 ｜ XP: ×1.15 ｜ スコア: ×1.15",
                EnemyHpMult = 1.08f,
                EnemySpeedMult = 1.05f,
                XpMult = 1.15f,
                ScoreMult = 1.15f,
                Accent = Palette.AccentMikiri
            },
            new StageMeta
            {
                Id = StageId.CrimsonCastleRuins,
                LocPrefix = "stage.ruins",
                NameJa = "紅蓮の古城遺跡",
                ShortTagJa = "古城",
                SubtitleJa = "紅月の落雷と十字篝火が灼く魔王の決戦場",
                GimmickSummaryJa = "紅月魔力陣・血雷＆十字火炎 ｜ 魔王棺＆秘宝2種 ｜ XP: ×1.25 ｜ スコア: ×1.30",
                EnemyHpMult = 1.18f,
                EnemySpeedMult = 1.08f,
                XpMult = 1.25f,
                ScoreMult = 1.30f,
                Accent = Palette.AccentDanger
            }
        };

        public static readonly DifficultyMeta[] AllDifficulties =
        {
            new DifficultyMeta
            {
                Mode = DifficultyMode.Normal,
                LocPrefix = "diff.normal",
                NameJa = "通常モード",
                SubtitleJa = "標準の3分間サバイバル ＆ 大ボス討伐",
                RuleSummaryJa = "敵出現: 標準（最大230体） ｜ 敵HP・速度: ×1.00 ｜ スコア: ×1.0",
                SpawnRateMult = 1.0f,
                MaxCrowdMult = 1.0f,
                EnemyHpMult = 1.0f,
                EnemySpeedMult = 1.0f,
                EnemyDamageMult = 1.0f,
                ScoreMult = 1.0f,
                Accent = Palette.RedHoodPrimary
            },
            new DifficultyMeta
            {
                Mode = DifficultyMode.CrimsonMoonHard,
                LocPrefix = "diff.hard",
                NameJa = "紅月ハード",
                SubtitleJa = "押し寄せる大群と強化エリートに挑む高難度3分決戦",
                RuleSummaryJa = "敵出現: ×1.45（最大310体） ｜ 敵HP: ×1.45 ｜ 速度: ×1.12 ｜ スコア: ×1.5",
                SpawnRateMult = 1.45f,
                MaxCrowdMult = 1.35f,
                EnemyHpMult = 1.45f,
                EnemySpeedMult = 1.12f,
                EnemyDamageMult = 1.20f,
                ScoreMult = 1.5f,
                Accent = Palette.AccentAura
            },
            new DifficultyMeta
            {
                Mode = DifficultyMode.Endless,
                LocPrefix = "diff.endless",
                NameJa = "エンドレス",
                SubtitleJa = "限界まで戦い続ける無限ループ！3分毎の大ボス撃破で次ループへ",
                RuleSummaryJa = "時間無制限 ｜ ループ毎に敵強化＆宝箱連発 ｜ スコア: ×1.25 + ループ報酬",
                SpawnRateMult = 1.15f,
                MaxCrowdMult = 1.25f,
                EnemyHpMult = 1.05f,
                EnemySpeedMult = 1.04f,
                EnemyDamageMult = 1.05f,
                ScoreMult = 1.25f,
                Accent = Palette.AccentEvoGold
            }
        };

        public static StageMeta GetStage(StageId id)
        {
            for (int i = 0; i < AllStages.Length; i++)
            {
                if (AllStages[i].Id == id) return AllStages[i];
            }
            return AllStages[0];
        }

        public static DifficultyMeta GetDifficulty(DifficultyMode mode)
        {
            for (int i = 0; i < AllDifficulties.Length; i++)
            {
                if (AllDifficulties[i].Mode == mode) return AllDifficulties[i];
            }
            return AllDifficulties[0];
        }

        public static int CalculateRunScore(
            int kills,
            int mikiri,
            int level,
            int relics,
            bool won,
            DifficultyMode mode,
            StageId stage = StageId.FullMoonForest,
            int endlessLoopsCleared = 0)
        {
            var diff = GetDifficulty(mode);
            var stg = GetStage(stage);
            int loopBonus = endlessLoopsCleared * 3000;
            int raw = kills * 12 + mikiri * 150 + level * 90 + relics * 250 + (won ? 2500 : 0) + loopBonus;
            return Mathf.RoundToInt(raw * diff.ScoreMult * stg.ScoreMult);
        }
    }
}
