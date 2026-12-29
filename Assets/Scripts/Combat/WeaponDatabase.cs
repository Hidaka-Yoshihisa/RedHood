using System.Collections.Generic;
using UnityEngine;

namespace RedHoodSurvivor
{
    public enum UpgradeKind
    {
        // 16 Weapons
        WeaponPunch,
        WeaponSpinKick,
        WeaponKiWave,
        WeaponAura,
        WeaponBaguette,
        WeaponWine,
        WeaponBasket,
        WeaponHoodSweep,
        WeaponSilverDagger,
        WeaponAppleBomb,
        WeaponRoseThorns,
        WeaponShoulderTackle,
        WeaponChainSickle,
        WeaponSilverShears,
        WeaponBerryTrap,
        WeaponFlamePillar,

        // 11 Passives
        PassiveMight,
        PassiveAgility,
        PassiveMikiri,
        PassiveSpirit,
        PassiveHaste,
        PassiveArea,
        PassiveArmor,
        PassiveMagnet,
        PassiveCrit,
        PassiveBlast,
        PassiveThorns
    }

    /// <summary>
    /// Chest-exclusive relics: NEVER offered in normal Level-Up choices, ONLY dropped from Granny's Chests!
    /// </summary>
    public enum RelicKind
    {
        RelicTwinEcho = 0,
        RelicMikiriReset = 1,
        RelicExecutioner = 2,
        RelicCrimsonVamp = 3,
        RelicChainLightning = 4,
        RelicGiantSlayer = 5,
        RelicFateDice = 6,
        RelicMoonCloak = 7,
        RelicMirageMirror = 8,
        RelicBilliardChain = 9,
        RelicShuraScales = 10,
        RelicHotSpice = 11,
        RelicGluttonSpoon = 12,
        RelicBloodPact = 13,

        // Stage-Exclusive Relics (2 per Stage = 6)
        RelicFairyBoots = 14,   // Stage 1: Full Moon Forest
        RelicGrannyJam = 15,    // Stage 1: Full Moon Forest
        RelicFrostHeart = 16,   // Stage 2: Silver Frost Gorge
        RelicAuroraCrown = 17,  // Stage 2: Silver Frost Gorge
        RelicBloodChalice = 18, // Stage 3: Crimson Castle Ruins
        RelicCursedBlade = 19   // Stage 3: Crimson Castle Ruins
    }

    public sealed class UpgradeMeta
    {
        public UpgradeKind Kind;
        public bool IsWeapon;
        public string LocPrefix;
        public string NameJa;
        public string ShortTagJa;
        public string DescriptionJa;
        public Color Accent;
        public UpgradeKind SynergyPartner;
        public string EvolvedNameJa;
        public string EvolvedDescJa;

        public string Name => L10n.Get(LocPrefix + ".name", NameJa);
        public string ShortTag => L10n.Get(LocPrefix + ".short", ShortTagJa);
        public string Description => L10n.Get(LocPrefix + ".desc", DescriptionJa);
        public string EvolvedName => string.IsNullOrEmpty(EvolvedNameJa) ? "" : L10n.Get(LocPrefix + ".evo_name", EvolvedNameJa);
        public string EvolvedDesc => string.IsNullOrEmpty(EvolvedDescJa) ? "" : L10n.Get(LocPrefix + ".evo_desc", EvolvedDescJa);
    }

    public sealed class RelicMeta
    {
        public RelicKind Kind;
        public StageId? ExclusiveStage;
        public string LocPrefix;
        public string NameJa;
        public string ShortTagJa;
        public string SummaryLineJa;
        public string DescriptionJa;
        public Color Accent;

        public string Name => L10n.Get(LocPrefix + ".name", NameJa);
        public string ShortTag => L10n.Get(LocPrefix + ".short", ShortTagJa);
        public string SummaryLine => L10n.Get(LocPrefix + ".summary", SummaryLineJa);
        public string Description => L10n.Get(LocPrefix + ".desc", DescriptionJa);
    }

    /// <summary>
    /// Central catalog for all 16 weapons, 11 passives, 16 weapon evolutions, and 14 chest-exclusive relics.
    /// All display strings resolve live from Unity Localization (GameStrings).
    /// </summary>
    public static class WeaponDatabase
    {
        public const int MaxWeaponLevel = 5;
        public const int MaxPassiveLevel = 5;
        public const int MaxWeaponSlots = 6;
        public const int MaxPassiveSlots = 6;

        public static readonly UpgradeKind[] AllWeapons =
        {
            UpgradeKind.WeaponPunch,
            UpgradeKind.WeaponSpinKick,
            UpgradeKind.WeaponKiWave,
            UpgradeKind.WeaponAura,
            UpgradeKind.WeaponBaguette,
            UpgradeKind.WeaponWine,
            UpgradeKind.WeaponBasket,
            UpgradeKind.WeaponHoodSweep,
            UpgradeKind.WeaponSilverDagger,
            UpgradeKind.WeaponAppleBomb,
            UpgradeKind.WeaponRoseThorns,
            UpgradeKind.WeaponShoulderTackle,
            UpgradeKind.WeaponChainSickle,
            UpgradeKind.WeaponSilverShears,
            UpgradeKind.WeaponBerryTrap,
            UpgradeKind.WeaponFlamePillar
        };

        public static readonly UpgradeKind[] AllPassives =
        {
            UpgradeKind.PassiveMight,
            UpgradeKind.PassiveAgility,
            UpgradeKind.PassiveMikiri,
            UpgradeKind.PassiveSpirit,
            UpgradeKind.PassiveHaste,
            UpgradeKind.PassiveArea,
            UpgradeKind.PassiveArmor,
            UpgradeKind.PassiveMagnet,
            UpgradeKind.PassiveCrit,
            UpgradeKind.PassiveBlast,
            UpgradeKind.PassiveThorns
        };

        public static readonly RelicMeta[] AllRelics =
        {
            new RelicMeta
            {
                Kind = RelicKind.RelicTwinEcho,
                LocPrefix = "relic.twin_echo",
                NameJa = "双狼のこだま鈴",
                ShortTagJa = "双狼鈴",
                SummaryLineJa = "【宝箱限定レリック】 全武器の発射数・連撃数 +1",
                DescriptionJa = "すべての射撃・投擲・連打・周回武器の同時発射数が常時 +1 される！",
                Accent = Palette.AccentEvoGold
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicMikiriReset,
                LocPrefix = "relic.mikiri_reset",
                NameJa = "見切りの緋色懐中時計",
                ShortTagJa = "緋時計",
                SummaryLineJa = "【宝箱限定レリック】 見切り時に全クールタイム即時解消 ＆ HP回復",
                DescriptionJa = "「見切りカウンター」成功時、全武器が即座に再発動し HP が 10 回復する！",
                Accent = Palette.AccentMikiri
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicExecutioner,
                LocPrefix = "relic.executioner",
                NameJa = "銀狼の処刑牙",
                ShortTagJa = "処刑牙",
                SummaryLineJa = "【宝箱限定レリック】 瀕死の敵を即処刑 ＆ 爆風発生",
                DescriptionJa = "ボス以外の敵の残りHPが 20% 以下になった瞬間、即座に処刑して周囲に衝撃波を放つ！",
                Accent = Palette.AccentDanger
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicCrimsonVamp,
                LocPrefix = "relic.crimson_vamp",
                NameJa = "赤ずきんの吸血ブローチ",
                ShortTagJa = "吸血飾",
                SummaryLineJa = "【宝箱限定レリック】 撃破吸収回復 ＆ 覚醒時間 +4秒",
                DescriptionJa = "敵を 10 体撃破するたびに HP が 6 回復し、さらに覚醒持続時間が +4秒 伸びる！",
                Accent = Palette.RedHoodPrimary
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicChainLightning,
                LocPrefix = "relic.chain_lightning",
                NameJa = "紫電の狩人紋章",
                ShortTagJa = "紫電紋",
                SummaryLineJa = "【宝箱限定レリック】 攻撃ヒット時に連鎖雷撃が発生",
                DescriptionJa = "攻撃ヒット時 28% の確率で周囲の敵 3 体に紫電が連鎖し追加ダメージを与える！",
                Accent = Palette.AccentHellfire
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicGiantSlayer,
                LocPrefix = "relic.giant_slayer",
                NameJa = "大狼狩りの銀弾",
                ShortTagJa = "銀弾",
                SummaryLineJa = "【宝箱限定レリック】 エリート・ボス特攻 +45% ＆ 被ダメ軽減",
                DescriptionJa = "重装・呪術・黄金・中ボス・大ボスへのダメージ +45%、受けるダメージ -12%！",
                Accent = Palette.AccentAura
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicFateDice,
                LocPrefix = "relic.fate_dice",
                NameJa = "運命の黄金ダイス",
                ShortTagJa = "金賽",
                SummaryLineJa = "【宝箱限定レリック】 リロール権 +3 ＆ XP +25% ＆ 会心 +15%",
                DescriptionJa = "即座にリロール回数が +3 増え、獲得経験値 +25%・クリティカル率 +15%！",
                Accent = Palette.AccentXP
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicMoonCloak,
                LocPrefix = "relic.moon_cloak",
                NameJa = "満月の疾風マント",
                ShortTagJa = "疾風衣",
                SummaryLineJa = "【宝箱限定レリック】 移動 +18%・攻撃速度 +16%・見切り拡大",
                DescriptionJa = "移動速度 +18%、全武器クールタイム -16%、見切り判定範囲 +35%！",
                Accent = Palette.AccentWind
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicMirageMirror,
                LocPrefix = "relic.mirage_mirror",
                NameJa = "赤頭巾の残像鏡",
                ShortTagJa = "残像鏡",
                SummaryLineJa = "【宝箱限定レリック】 見切り・覚醒の3D残像が攻撃分身に変化",
                DescriptionJa = "見切りや修羅覚醒ダッシュで生まれる3D残像がその場に留まり、周囲の敵を斬り刻んで爆発する！",
                Accent = Palette.AccentMikiri
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicBilliardChain,
                LocPrefix = "relic.billiard_chain",
                NameJa = "狩人の銀鎖",
                ShortTagJa = "銀鎖",
                SummaryLineJa = "【宝箱限定レリック】 吹き飛んだ敵が他の敵に激突し連鎖ダメージ",
                DescriptionJa = "強くノックバックしたオオカミが別のオオカミに激突すると、ビリヤードのように連鎖衝撃ダメージを与える！",
                Accent = Palette.WolfSecondary
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicShuraScales,
                LocPrefix = "relic.shura_scales",
                NameJa = "修羅の逆鱗首飾り",
                ShortTagJa = "逆鱗飾",
                SummaryLineJa = "【宝箱限定レリック】 減少HPに応じて攻撃力最大+75% ＆ 被弾時自動見切り",
                DescriptionJa = "失ったHP割合に応じて全ダメージが最大+75%上昇し、さらに被弾時に自動で見切り衝撃波を放つ！",
                Accent = Palette.AccentAura
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicHotSpice,
                LocPrefix = "relic.hot_spice",
                NameJa = "おばあちゃんの激辛スパイス瓶",
                ShortTagJa = "激辛瓶",
                SummaryLineJa = "【宝箱限定レリック】 爆発・設置エリアで装甲融解（被ダメ+30%＆鈍足）",
                DescriptionJa = "爆発や設置エリアを受けた敵に5秒間の装甲融解（受けるダメージ+30%）と移動鈍足（-25%）を付与！",
                Accent = Palette.AccentWine
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicGluttonSpoon,
                LocPrefix = "relic.glutton_spoon",
                NameJa = "暴食の黄金スプーン",
                ShortTagJa = "金匙",
                SummaryLineJa = "【宝箱限定レリック】 回収で攻撃速度＆範囲強化 ＋ 満腹回復で最大HP成長",
                DescriptionJa = "ジェムや肉を拾うと10秒間攻撃速度最大+30%・範囲+24%！HP満タン時の回復で最大HPが永続+4成長！",
                Accent = Palette.AccentEvoGold
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicBloodPact,
                LocPrefix = "relic.blood_pact",
                NameJa = "紅月の血判状",
                ShortTagJa = "血判状",
                SummaryLineJa = "【宝箱限定レリック】 最大HP-20%の代償に発射数+1 ＆ 会心威力2.75倍",
                DescriptionJa = "最大HPが20%減少する代わりに、全武器の発射数・連撃数+1 ＆ クリティカル威力が2.0倍→2.75倍に強化！",
                Accent = Palette.AccentDanger
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicFairyBoots,
                ExclusiveStage = StageId.FullMoonForest,
                LocPrefix = "relic.fairy_boots",
                NameJa = "森妖精の翠風ブーツ",
                ShortTagJa = "翠風靴",
                SummaryLineJa = "【満月の森・限定秘宝】 移動+15% ＆ 走行軌跡に翠風の竜巻が発生",
                DescriptionJa = "移動速度 +15%！さらに走るたびに背後へ「翠風の竜巻」を自動発生させ、追ってくる群れを切り刻む！",
                Accent = Palette.AccentHeal
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicGrannyJam,
                ExclusiveStage = StageId.FullMoonForest,
                LocPrefix = "relic.granny_jam",
                NameJa = "おばあちゃんの秘伝ジャム壺",
                ShortTagJa = "秘伝壺",
                SummaryLineJa = "【満月の森・限定秘宝】 回復肉の回復量2倍 ＆ 取得時に紅苺大爆発",
                DescriptionJa = "回復肉のHP回復量が2倍（+40 HP）になり、拾った瞬間に周囲の群れを吹き飛ばす紅苺爆炎ノヴァが炸裂！",
                Accent = Palette.RedHoodPrimary
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicFrostHeart,
                ExclusiveStage = StageId.SilverFrostGorge,
                LocPrefix = "relic.frost_heart",
                NameJa = "絶対零度の氷狼心",
                ShortTagJa = "氷狼心",
                SummaryLineJa = "【氷狼渓谷・限定秘宝】 会心ヒットで氷結付与 ＆ 撃破時に氷片炸裂",
                DescriptionJa = "クリティカル時に敵を氷結（行動不能＋被ダメ+30%）させ、凍った敵を倒すと周囲へ氷結破片が飛び散る！",
                Accent = Palette.FrostCrystal
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicAuroraCrown,
                ExclusiveStage = StageId.SilverFrostGorge,
                LocPrefix = "relic.aurora_crown",
                NameJa = "オーロラの氷晶冠",
                ShortTagJa = "氷晶冠",
                SummaryLineJa = "【氷狼渓谷・限定秘宝】 見切り時に8方向氷晶槍 ＆ 氷の守護盾",
                DescriptionJa = "「見切りカウンター」成功時、全方位へ貫通する8本の氷晶ランスを放ち、次の被ダメを半減する氷盾を纏う！",
                Accent = Palette.AccentMikiri
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicBloodChalice,
                ExclusiveStage = StageId.CrimsonCastleRuins,
                LocPrefix = "relic.blood_chalice",
                NameJa = "魔王城の紅月聖杯",
                ShortTagJa = "紅聖杯",
                SummaryLineJa = "【古城遺跡・限定秘宝】 修羅覚醒中に追撃血雷 ＆ 覚醒終了大爆発",
                DescriptionJa = "修羅覚醒中の攻撃ヒット時に空から「紅月の追撃雷」が落ち、さらに覚醒終了時に周囲一帯を焼き払う大爆発が発生！",
                Accent = Palette.RuinsEclipse
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicCursedBlade,
                ExclusiveStage = StageId.CrimsonCastleRuins,
                LocPrefix = "relic.cursed_blade",
                NameJa = "処刑騎士の呪血剣",
                ShortTagJa = "呪血剣",
                SummaryLineJa = "【古城遺跡・限定秘宝】 全ダメージ+22%・出血付与 ＆ 出血撃破で血刃連鎖",
                DescriptionJa = "全攻撃ダメージ+22%＆攻撃に出血呪いを付与！出血中の敵を倒すと呪血の斬撃波が周囲の敵へ連鎖爆発する！",
                Accent = Palette.AccentDanger
            }
        };

        private static readonly Dictionary<UpgradeKind, UpgradeMeta> _metas = new Dictionary<UpgradeKind, UpgradeMeta>
        {
            // Weapons (16)
            [UpgradeKind.WeaponPunch] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponPunch, IsWeapon = true, LocPrefix = "weapon.punch",
                NameJa = "百裂パンチラッシュ", ShortTagJa = "百裂拳",
                DescriptionJa = "前方へ高速パンチ衝撃波を連打",
                Accent = Palette.RedHoodPrimary,
                SynergyPartner = UpgradeKind.PassiveHaste,
                EvolvedNameJa = "流星・千烈拳",
                EvolvedDescJa = "多方向の流星連打が連鎖爆発を起こす！"
            },
            [UpgradeKind.WeaponSpinKick] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponSpinKick, IsWeapon = true, LocPrefix = "weapon.spinkick",
                NameJa = "旋風脚", ShortTagJa = "旋風脚",
                DescriptionJa = "周囲のオオカミを薙ぎ払う回転蹴り",
                Accent = Palette.AccentWind,
                SynergyPartner = UpgradeKind.PassiveAgility,
                EvolvedNameJa = "暴風竜巻脚",
                EvolvedDescJa = "巨大な蒼い暴風が赤ずきんの周囲を荒れ狂う！"
            },
            [UpgradeKind.WeaponKiWave] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponKiWave, IsWeapon = true, LocPrefix = "weapon.kiwave",
                NameJa = "気功掌底波", ShortTagJa = "気功波",
                DescriptionJa = "最も近い敵へ貫通する気の玉を放つ",
                Accent = Palette.AccentMikiri,
                SynergyPartner = UpgradeKind.PassiveSpirit,
                EvolvedNameJa = "超赤狼波",
                EvolvedDescJa = "直線上の群れを一掃する極太貫通ビーム！"
            },
            [UpgradeKind.WeaponAura] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponAura, IsWeapon = true, LocPrefix = "weapon.aura",
                NameJa = "戦闘民族の覇気", ShortTagJa = "覇気",
                DescriptionJa = "周囲の敵に継続ダメージを与える闘気",
                Accent = Palette.AccentAura,
                SynergyPartner = UpgradeKind.PassiveArmor,
                EvolvedNameJa = "紅蓮無双オーラ",
                EvolvedDescJa = "紅蓮の領域で周囲の群れを焼き払う！"
            },
            [UpgradeKind.WeaponBaguette] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponBaguette, IsWeapon = true, LocPrefix = "weapon.baguette",
                NameJa = "硬すぎるフランスパン", ShortTagJa = "仏パン",
                DescriptionJa = "巨大バゲットで広範囲を強力に吹き飛ばす",
                Accent = Palette.AccentBread,
                SynergyPartner = UpgradeKind.PassiveMight,
                EvolvedNameJa = "聖剣エクスバゲット",
                EvolvedDescJa = "黄金の二連斬撃でオオカミの群れを粉砕！"
            },
            [UpgradeKind.WeaponWine] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponWine, IsWeapon = true, LocPrefix = "weapon.wine",
                NameJa = "おばあちゃんのワイン瓶", ShortTagJa = "ワイン",
                DescriptionJa = "ワイン瓶を投擲し炎上エリアを生成",
                Accent = Palette.AccentWine,
                SynergyPartner = UpgradeKind.PassiveArea,
                EvolvedNameJa = "特濃ヴィンテージ地獄炎",
                EvolvedDescJa = "複数の紫炎エリアが敵を焼き続ける！"
            },
            [UpgradeKind.WeaponBasket] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponBasket, IsWeapon = true, LocPrefix = "weapon.basket",
                NameJa = "お見舞いバスケット", ShortTagJa = "篭",
                DescriptionJa = "敵の間を跳弾するバスケットを投げる",
                Accent = Palette.RedHoodBasket,
                SynergyPartner = UpgradeKind.PassiveMagnet,
                EvolvedNameJa = "無限お見舞い爆撃",
                EvolvedDescJa = "爆裂跳弾の嵐＋経験値ジェム自動吸引！"
            },
            [UpgradeKind.WeaponHoodSweep] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponHoodSweep, IsWeapon = true, LocPrefix = "weapon.hoodsweep",
                NameJa = "伸びる赤い頭巾", ShortTagJa = "赤頭巾",
                DescriptionJa = "頭巾を鞭のように伸ばし全方位を掃討",
                Accent = Palette.AccentDanger,
                SynergyPartner = UpgradeKind.PassiveMikiri,
                EvolvedNameJa = "深紅の舞・八岐頭巾",
                EvolvedDescJa = "深紅の多連刃が周囲の敵を切り刻む！"
            },
            [UpgradeKind.WeaponSilverDagger] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponSilverDagger, IsWeapon = true, LocPrefix = "weapon.silverdagger",
                NameJa = "銀の狩人ナイフ", ShortTagJa = "銀刃",
                DescriptionJa = "強敵を狙い扇状に高速の銀ナイフを連射",
                Accent = Palette.WolfSecondary,
                SynergyPartner = UpgradeKind.PassiveCrit,
                EvolvedNameJa = "月光の千本刃",
                EvolvedDescJa = "全方位へ貫通する月光刃の嵐を絶え間なく放つ！"
            },
            [UpgradeKind.WeaponAppleBomb] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponAppleBomb, IsWeapon = true, LocPrefix = "weapon.applebomb",
                NameJa = "紅林檎ボム", ShortTagJa = "林檎爆",
                DescriptionJa = "敵の密集地へ爆発する赤い林檎爆弾を投擲",
                Accent = Palette.RedHoodPrimary,
                SynergyPartner = UpgradeKind.PassiveBlast,
                EvolvedNameJa = "禁断の黄金林檎ノヴァ",
                EvolvedDescJa = "大爆発と連鎖衝撃波で群れごと吹き飛ばす！"
            },
            [UpgradeKind.WeaponRoseThorns] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponRoseThorns, IsWeapon = true, LocPrefix = "weapon.rosethorns",
                NameJa = "茨の紅薔薇リング", ShortTagJa = "薔薇輪",
                DescriptionJa = "赤ずきんの周囲を回転し続ける紅薔薇の刃",
                Accent = Palette.AccentHellfire,
                SynergyPartner = UpgradeKind.PassiveThorns,
                EvolvedNameJa = "深紅の薔薇嵐・ロンド",
                EvolvedDescJa = "二重反転する8枚の紅薔薇刃が近づく敵を粉砕！"
            },
            [UpgradeKind.WeaponShoulderTackle] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponShoulderTackle, IsWeapon = true, LocPrefix = "weapon.shouldertackle",
                NameJa = "修羅・鉄山靠", ShortTagJa = "鉄山靠",
                DescriptionJa = "一定距離を走るたび進行方向へ豪快な体当たり衝撃波を放つ",
                Accent = Palette.AccentAura,
                SynergyPartner = UpgradeKind.PassiveMight,
                EvolvedNameJa = "金剛破山撃",
                EvolvedDescJa = "突進体当たりに黄金二連爆破＋無敵判定が宿り群れを粉砕！"
            },
            [UpgradeKind.WeaponChainSickle] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponChainSickle, IsWeapon = true, LocPrefix = "weapon.chainsickle",
                NameJa = "狩人の銀鎖鎌", ShortTagJa = "銀鎖鎌",
                DescriptionJa = "前方へ鎖鎌を投擲し、戻り軌道で敵を手前へ引き寄せる",
                Accent = Palette.WolfSecondary,
                SynergyPartner = UpgradeKind.PassiveMagnet,
                EvolvedNameJa = "断罪の紅月大鎌",
                EvolvedDescJa = "交差する二振りの紅月大鎌が群れを刈り集め確定会心で両断！"
            },
            [UpgradeKind.WeaponSilverShears] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponSilverShears, IsWeapon = true, LocPrefix = "weapon.silvershears",
                NameJa = "おばあちゃんの銀鋏", ShortTagJa = "銀鋏",
                DescriptionJa = "自律浮遊する裁ち鋏が強敵へ飛翔し高速で連続斬撃",
                Accent = Palette.AccentMikiri,
                SynergyPartner = UpgradeKind.PassiveHaste,
                EvolvedNameJa = "双翼の処刑鋏・シュラ",
                EvolvedDescJa = "紅金の双翼処刑鋏が戦場を舞い、出血の呪いで群れを刻む！"
            },
            [UpgradeKind.WeaponBerryTrap] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponBerryTrap, IsWeapon = true, LocPrefix = "weapon.berrytrap",
                NameJa = "毒苺の茨トラップ", ShortTagJa = "苺罠",
                DescriptionJa = "移動軌跡に毒苺罠を設置し、踏んだ敵に爆発ダメージ＋鈍足",
                Accent = Palette.AccentWine,
                SynergyPartner = UpgradeKind.PassiveThorns,
                EvolvedNameJa = "眠れる森の荊棘陣",
                EvolvedDescJa = "爆発後に茨の捕縛陣が残り、敵を拘束しつつHPを吸収する！"
            },
            [UpgradeKind.WeaponFlamePillar] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponFlamePillar, IsWeapon = true, LocPrefix = "weapon.flamepillar",
                NameJa = "マッチ売りの紅焔柱", ShortTagJa = "紅焔柱",
                DescriptionJa = "遠距離・高HPの敵の頭上へ空から紅蓮の炎雷柱を落とす",
                Accent = Palette.AccentDanger,
                SynergyPartner = UpgradeKind.PassiveCrit,
                EvolvedNameJa = "天罰・赫雷神",
                EvolvedDescJa = "極太の赫雷柱が落雷スタンを与え、周囲4体へ紅電が連鎖！"
            },

            // Passives (11)
            [UpgradeKind.PassiveMight] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveMight, IsWeapon = false, LocPrefix = "passive.might",
                NameJa = "戦闘民族の筋力", ShortTagJa = "筋力",
                DescriptionJa = "全攻撃のダメージ +20%",
                Accent = Palette.AccentAura,
                SynergyPartner = UpgradeKind.WeaponBaguette
            },
            [UpgradeKind.PassiveAgility] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveAgility, IsWeapon = false, LocPrefix = "passive.agility",
                NameJa = "森駆けの俊足", ShortTagJa = "俊足",
                DescriptionJa = "移動速度 +11%",
                Accent = Palette.AccentHeal,
                SynergyPartner = UpgradeKind.WeaponSpinKick
            },
            [UpgradeKind.PassiveMikiri] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveMikiri, IsWeapon = false, LocPrefix = "passive.mikiri",
                NameJa = "見切りの極意", ShortTagJa = "見切り",
                DescriptionJa = "見切り範囲 +20% ＆ 反撃威力 +35%",
                Accent = Palette.AccentMikiri,
                SynergyPartner = UpgradeKind.WeaponHoodSweep
            },
            [UpgradeKind.PassiveSpirit] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveSpirit, IsWeapon = false, LocPrefix = "passive.spirit",
                NameJa = "闘気の器", ShortTagJa = "闘気",
                DescriptionJa = "闘気獲得 +25% ＆ 覚醒時間 +2秒",
                Accent = Palette.AccentXP,
                SynergyPartner = UpgradeKind.WeaponKiWave
            },
            [UpgradeKind.PassiveHaste] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveHaste, IsWeapon = false, LocPrefix = "passive.haste",
                NameJa = "連撃の心得", ShortTagJa = "連撃",
                DescriptionJa = "武器クールタイム -10%",
                Accent = Palette.RedHoodPrimary,
                SynergyPartner = UpgradeKind.WeaponPunch
            },
            [UpgradeKind.PassiveArea] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveArea, IsWeapon = false, LocPrefix = "passive.area",
                NameJa = "お見舞いの心", ShortTagJa = "範囲",
                DescriptionJa = "攻撃範囲・エリアサイズ +16%",
                Accent = Palette.AccentHellfire,
                SynergyPartner = UpgradeKind.WeaponWine
            },
            [UpgradeKind.PassiveArmor] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveArmor, IsWeapon = false, LocPrefix = "passive.armor",
                NameJa = "頑丈な頭巾", ShortTagJa = "頑丈",
                DescriptionJa = "最大HP +22、即時回復 +22、被ダメ -8%",
                Accent = Palette.BossBonnet,
                SynergyPartner = UpgradeKind.WeaponAura
            },
            [UpgradeKind.PassiveMagnet] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveMagnet, IsWeapon = false, LocPrefix = "passive.magnet",
                NameJa = "強欲なバスケット", ShortTagJa = "磁石",
                DescriptionJa = "経験値ジェム回収範囲 +28%",
                Accent = Palette.AccentEvoGold,
                SynergyPartner = UpgradeKind.WeaponBasket
            },
            [UpgradeKind.PassiveCrit] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveCrit, IsWeapon = false, LocPrefix = "passive.crit",
                NameJa = "狩人の急所突き", ShortTagJa = "会心",
                DescriptionJa = "クリティカル率 +12%（会心時ダメージ 2.0倍）",
                Accent = Palette.WolfSecondary,
                SynergyPartner = UpgradeKind.WeaponSilverDagger
            },
            [UpgradeKind.PassiveBlast] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveBlast, IsWeapon = false, LocPrefix = "passive.blast",
                NameJa = "紅の爆裂弾帯", ShortTagJa = "弾帯",
                DescriptionJa = "ノックバック +16% ＆ Lv3/Lv5で発射数 +1",
                Accent = Palette.AccentDanger,
                SynergyPartner = UpgradeKind.WeaponAppleBomb
            },
            [UpgradeKind.PassiveThorns] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveThorns, IsWeapon = false, LocPrefix = "passive.thorns",
                NameJa = "薔薇の再生衣", ShortTagJa = "再生棘",
                DescriptionJa = "毎秒HP回復 +1.6 ＆ 接触した敵へ棘反撃",
                Accent = Palette.AccentHeal,
                SynergyPartner = UpgradeKind.WeaponRoseThorns
            }
        };

        public static UpgradeMeta Get(UpgradeKind kind)
        {
            return _metas[kind];
        }

        public static RelicMeta GetRelic(RelicKind kind)
        {
            for (int i = 0; i < AllRelics.Length; i++)
            {
                if (AllRelics[i].Kind == kind) return AllRelics[i];
            }
            return AllRelics[0];
        }

        public static IEnumerable<UpgradeMeta> AllMetas()
        {
            return _metas.Values;
        }

        public static void GetPartnerWeaponsForPassive(UpgradeKind passiveKind, List<UpgradeMeta> results)
        {
            results.Clear();
            for (int i = 0; i < AllWeapons.Length; i++)
            {
                var wMeta = _metas[AllWeapons[i]];
                if (wMeta.SynergyPartner == passiveKind)
                {
                    results.Add(wMeta);
                }
            }
        }
    }
}
