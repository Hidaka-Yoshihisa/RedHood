using System.Collections.Generic;
using UnityEngine;

namespace RedHoodSurvivor
{
    public enum DamageSourceId
    {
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
        MikiriCounter,
        RelicsAndEnv
    }

    public sealed class DamageBreakdownRow
    {
        public DamageSourceId Source;
        public string DisplayName;
        public float TotalDamage;
        public float Dps;
        public float ShareRatio;
        public float BarFillRatio;
        public Color Accent;
    }

    /// <summary>
    /// Tracks per-weapon, Mikiri counter, and relic/environment damage & active DPS
    /// across the current run for the End Screen breakdown. Static utility (not a MonoBehaviour).
    /// </summary>
    public static class CombatDamageTracker
    {
        private static readonly Dictionary<DamageSourceId, float> _totals = new Dictionary<DamageSourceId, float>();
        private static readonly Dictionary<DamageSourceId, float> _firstActiveTime = new Dictionary<DamageSourceId, float>();

        public static float TotalRunDamage { get; private set; }

        public static void Reset()
        {
            _totals.Clear();
            _firstActiveTime.Clear();
            TotalRunDamage = 0f;
        }

        public static void RegisterWeaponAcquired(UpgradeKind weapon, float elapsedSeconds)
        {
            DamageSourceId src = FromWeapon(weapon);
            if (!_firstActiveTime.ContainsKey(src))
            {
                _firstActiveTime[src] = Mathf.Max(0f, elapsedSeconds);
            }
        }

        public static void RecordDamage(DamageSourceId source, float amount)
        {
            if (amount <= 0f || float.IsNaN(amount) || float.IsInfinity(amount)) return;

            if (_totals.TryGetValue(source, out float existing))
            {
                _totals[source] = existing + amount;
            }
            else
            {
                _totals[source] = amount;
            }
            TotalRunDamage += amount;

            if (!_firstActiveTime.ContainsKey(source))
            {
                float t = GameLoop.Instance != null ? GameLoop.Instance.ElapsedSeconds : 0f;
                _firstActiveTime[source] = Mathf.Max(0f, t);
            }
        }

        public static DamageSourceId FromWeapon(UpgradeKind weapon)
        {
            return weapon switch
            {
                UpgradeKind.WeaponPunch => DamageSourceId.WeaponPunch,
                UpgradeKind.WeaponSpinKick => DamageSourceId.WeaponSpinKick,
                UpgradeKind.WeaponKiWave => DamageSourceId.WeaponKiWave,
                UpgradeKind.WeaponAura => DamageSourceId.WeaponAura,
                UpgradeKind.WeaponBaguette => DamageSourceId.WeaponBaguette,
                UpgradeKind.WeaponWine => DamageSourceId.WeaponWine,
                UpgradeKind.WeaponBasket => DamageSourceId.WeaponBasket,
                UpgradeKind.WeaponHoodSweep => DamageSourceId.WeaponHoodSweep,
                UpgradeKind.WeaponSilverDagger => DamageSourceId.WeaponSilverDagger,
                UpgradeKind.WeaponAppleBomb => DamageSourceId.WeaponAppleBomb,
                UpgradeKind.WeaponRoseThorns => DamageSourceId.WeaponRoseThorns,
                UpgradeKind.WeaponShoulderTackle => DamageSourceId.WeaponShoulderTackle,
                UpgradeKind.WeaponChainSickle => DamageSourceId.WeaponChainSickle,
                UpgradeKind.WeaponSilverShears => DamageSourceId.WeaponSilverShears,
                UpgradeKind.WeaponBerryTrap => DamageSourceId.WeaponBerryTrap,
                UpgradeKind.WeaponFlamePillar => DamageSourceId.WeaponFlamePillar,
                _ => DamageSourceId.RelicsAndEnv
            };
        }

        public static bool TryToWeapon(DamageSourceId source, out UpgradeKind weapon)
        {
            switch (source)
            {
                case DamageSourceId.WeaponPunch: weapon = UpgradeKind.WeaponPunch; return true;
                case DamageSourceId.WeaponSpinKick: weapon = UpgradeKind.WeaponSpinKick; return true;
                case DamageSourceId.WeaponKiWave: weapon = UpgradeKind.WeaponKiWave; return true;
                case DamageSourceId.WeaponAura: weapon = UpgradeKind.WeaponAura; return true;
                case DamageSourceId.WeaponBaguette: weapon = UpgradeKind.WeaponBaguette; return true;
                case DamageSourceId.WeaponWine: weapon = UpgradeKind.WeaponWine; return true;
                case DamageSourceId.WeaponBasket: weapon = UpgradeKind.WeaponBasket; return true;
                case DamageSourceId.WeaponHoodSweep: weapon = UpgradeKind.WeaponHoodSweep; return true;
                case DamageSourceId.WeaponSilverDagger: weapon = UpgradeKind.WeaponSilverDagger; return true;
                case DamageSourceId.WeaponAppleBomb: weapon = UpgradeKind.WeaponAppleBomb; return true;
                case DamageSourceId.WeaponRoseThorns: weapon = UpgradeKind.WeaponRoseThorns; return true;
                case DamageSourceId.WeaponShoulderTackle: weapon = UpgradeKind.WeaponShoulderTackle; return true;
                case DamageSourceId.WeaponChainSickle: weapon = UpgradeKind.WeaponChainSickle; return true;
                case DamageSourceId.WeaponSilverShears: weapon = UpgradeKind.WeaponSilverShears; return true;
                case DamageSourceId.WeaponBerryTrap: weapon = UpgradeKind.WeaponBerryTrap; return true;
                case DamageSourceId.WeaponFlamePillar: weapon = UpgradeKind.WeaponFlamePillar; return true;
                default: weapon = default; return false;
            }
        }

        public static void GetSortedBreakdown(float runElapsedSeconds, AutoAttackController combat, List<DamageBreakdownRow> results)
        {
            results.Clear();
            if (_totals.Count == 0 || TotalRunDamage <= 0.01f) return;

            foreach (var kv in _totals)
            {
                if (kv.Value <= 0.01f) continue;

                string displayName;
                Color accent;
                if (kv.Key == DamageSourceId.MikiriCounter)
                {
                    displayName = L10n.Get("dmg.mikiri", "見切りカウンター");
                    accent = Palette.AccentMikiri;
                }
                else if (kv.Key == DamageSourceId.RelicsAndEnv)
                {
                    displayName = L10n.Get("dmg.relics", "秘宝・連鎖効果");
                    accent = Palette.AccentEvoGold;
                }
                else if (TryToWeapon(kv.Key, out UpgradeKind wk))
                {
                    var meta = WeaponDatabase.Get(wk);
                    int lv = combat != null ? combat.GetLevel(wk) : 0;
                    bool evolved = combat != null && combat.IsEvolved(wk);
                    displayName = evolved ? $"{meta.EvolvedName}★" : (lv > 0 ? $"{meta.Name} LV{lv}" : meta.Name);
                    accent = meta.Accent;
                }
                else
                {
                    displayName = L10n.Get("dmg.other", "その他");
                    accent = Palette.UiTextMuted;
                }

                float firstTime = _firstActiveTime.TryGetValue(kv.Key, out float ft) ? ft : 0f;
                float activeSecs = Mathf.Max(1f, runElapsedSeconds - firstTime);

                results.Add(new DamageBreakdownRow
                {
                    Source = kv.Key,
                    DisplayName = displayName,
                    TotalDamage = kv.Value,
                    Dps = kv.Value / activeSecs,
                    ShareRatio = kv.Value / TotalRunDamage,
                    Accent = accent
                });
            }

            results.Sort((a, b) => b.TotalDamage.CompareTo(a.TotalDamage));

            float topDamage = results.Count > 0 ? results[0].TotalDamage : 1f;
            for (int i = 0; i < results.Count; i++)
            {
                results[i].BarFillRatio = topDamage > 0.01f ? Mathf.Clamp01(results[i].TotalDamage / topDamage) : 0f;
            }
        }
    }
}
