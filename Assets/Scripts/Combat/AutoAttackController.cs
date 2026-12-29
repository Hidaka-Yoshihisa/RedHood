using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Pool;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Full auto-attack weapon & relic controller managing 11 weapons, 11 passives,
    /// 11 weapon evolutions, and 8 chest-exclusive relics.
    /// </summary>
    public class AutoAttackController : MonoBehaviour
    {
        public static AutoAttackController ActiveInstance { get; private set; }

        private readonly Dictionary<UpgradeKind, int> _levels = new Dictionary<UpgradeKind, int>();
        private readonly HashSet<UpgradeKind> _evolved = new HashSet<UpgradeKind>();
        private readonly HashSet<RelicKind> _relics = new HashSet<RelicKind>();

        public int PunchLevel => GetLevel(UpgradeKind.WeaponPunch);
        public int SpinKickLevel => GetLevel(UpgradeKind.WeaponSpinKick);
        public int KiWaveLevel => GetLevel(UpgradeKind.WeaponKiWave);
        public int AuraLevel => GetLevel(UpgradeKind.WeaponAura);
        public int BaguetteLevel => GetLevel(UpgradeKind.WeaponBaguette);
        public int WineLevel => GetLevel(UpgradeKind.WeaponWine);
        public int BasketLevel => GetLevel(UpgradeKind.WeaponBasket);
        public int HoodLevel => GetLevel(UpgradeKind.WeaponHoodSweep);
        public int DaggerLevel => GetLevel(UpgradeKind.WeaponSilverDagger);
        public int AppleLevel => GetLevel(UpgradeKind.WeaponAppleBomb);
        public int RoseLevel => GetLevel(UpgradeKind.WeaponRoseThorns);
        public int TackleLevel => GetLevel(UpgradeKind.WeaponShoulderTackle);
        public int SickleLevel => GetLevel(UpgradeKind.WeaponChainSickle);
        public int ShearsLevel => GetLevel(UpgradeKind.WeaponSilverShears);
        public int TrapLevel => GetLevel(UpgradeKind.WeaponBerryTrap);
        public int PillarLevel => GetLevel(UpgradeKind.WeaponFlamePillar);

        public int MightLevel => GetLevel(UpgradeKind.PassiveMight);
        public int AgilityLevel => GetLevel(UpgradeKind.PassiveAgility);
        public int MikiriLevel => GetLevel(UpgradeKind.PassiveMikiri);
        public int SpiritLevel => GetLevel(UpgradeKind.PassiveSpirit);
        public int HasteLevel => GetLevel(UpgradeKind.PassiveHaste);
        public int AreaLevel => GetLevel(UpgradeKind.PassiveArea);
        public int ArmorLevel => GetLevel(UpgradeKind.PassiveArmor);
        public int MagnetLevel => GetLevel(UpgradeKind.PassiveMagnet);
        public int CritLevel => GetLevel(UpgradeKind.PassiveCrit);
        public int BlastLevel => GetLevel(UpgradeKind.PassiveBlast);
        public int ThornsLevel => GetLevel(UpgradeKind.PassiveThorns);

        public int OwnedRelicCount => _relics.Count;
        public bool HasExecutionerRelic => _relics.Contains(RelicKind.RelicExecutioner);
        public int GluttonStacks => _gluttonTimer > 0f ? _gluttonStacks : 0;
        public int ActiveMirageCloneCount => _mirageClones.Count;

        public int BonusProjectiles =>
            (BlastLevel >= 3 ? 1 : 0) +
            (BlastLevel >= 5 ? 1 : 0) +
            (_relics.Contains(RelicKind.RelicTwinEcho) ? 1 : 0) +
            (_relics.Contains(RelicKind.RelicBloodPact) ? 1 : 0);

        public float CritChance =>
            0.05f + CritLevel * 0.12f + (_relics.Contains(RelicKind.RelicFateDice) ? 0.15f : 0f);

        public float CritDamageMultiplier => _relics.Contains(RelicKind.RelicBloodPact) ? 2.75f : 2.0f;

        public float DamageMultiplier
        {
            get
            {
                float mult = 1f + MightLevel * 0.20f;
                if (_relics.Contains(RelicKind.RelicShuraScales) && _player != null && _player.MaxHp > 1f)
                {
                    float missing = Mathf.Clamp01(1f - (_player.CurrentHp / _player.MaxHp));
                    mult *= (1f + missing * 0.75f);
                }
                if (_relics.Contains(RelicKind.RelicCursedBlade))
                {
                    mult *= 1.22f;
                }
                if (GameLoop.Instance != null)
                {
                    mult *= GameLoop.Instance.StageDamageMultiplier;
                }
                return mult;
            }
        }

        public float MoveSpeedMultiplier =>
            (1f + AgilityLevel * 0.11f) *
            (_relics.Contains(RelicKind.RelicMoonCloak) ? 1.18f : 1f) *
            (_relics.Contains(RelicKind.RelicFairyBoots) ? 1.15f : 1f) *
            (GameLoop.Instance != null ? GameLoop.Instance.StageMoveSpeedMultiplier : 1f);

        public float GrazeRadiusBonus =>
            (1f + MikiriLevel * 0.20f) *
            (_relics.Contains(RelicKind.RelicMoonCloak) ? 1.35f : 1f) *
            (GameLoop.Instance != null ? GameLoop.Instance.StageMikiriRangeMultiplier : 1f);

        public float MikiriDamageMultiplier => 1f + MikiriLevel * 0.35f;
        public float SpiritGainMultiplier => 1.20f * (1f + SpiritLevel * 0.25f) * (GameLoop.Instance != null ? GameLoop.Instance.StageSpiritMultiplier : 1f);
        public float AwakeningBonusSeconds => SpiritLevel * 2.0f + (_relics.Contains(RelicKind.RelicCrimsonVamp) ? 4.0f : 0f);
        public float CooldownMultiplier => Mathf.Max(0.26f,
            (1f - HasteLevel * 0.10f) *
            (_relics.Contains(RelicKind.RelicMoonCloak) ? 0.84f : 1f) *
            (_relics.Contains(RelicKind.RelicGluttonSpoon) && _gluttonTimer > 0f ? (1f - _gluttonStacks * 0.05f) : 1f) *
            (GameLoop.Instance != null ? GameLoop.Instance.StageCooldownMultiplier : 1f));
        public float AreaMultiplier => (1f + AreaLevel * 0.16f) *
            (_relics.Contains(RelicKind.RelicGluttonSpoon) && _gluttonTimer > 0f ? (1f + _gluttonStacks * 0.04f) : 1f);
        public float ArmorDamageScale => Mathf.Max(0.45f, (1f - ArmorLevel * 0.08f) * (_relics.Contains(RelicKind.RelicGiantSlayer) ? 0.88f : 1f));
        public float MagnetMultiplier => 1f + MagnetLevel * 0.28f;
        public float KnockbackMultiplier => 1f + BlastLevel * 0.16f;
        public float XpGainMultiplier => (_relics.Contains(RelicKind.RelicFateDice) ? 1.25f : 1f) * (GameLoop.Instance != null ? MetaProgressionDatabase.GetStage(GameLoop.Instance.ActiveStage).XpMult : 1f);
        public float RegenPerSecond => ThornsLevel * 1.6f;
        public float ContactThornsDamage => ThornsLevel > 0 ? (28f + ThornsLevel * 18f) * DamageMultiplier : 0f;

        private float _punchTimer;
        private float _spinKickTimer = 0.2f;
        private float _kiWaveTimer = 0.3f;
        private float _auraTickTimer = 0.2f;
        private float _baguetteTimer = 0.4f;
        private float _wineTimer = 0.5f;
        private float _basketTimer = 0.5f;
        private float _hoodTimer = 0.3f;
        private float _daggerTimer = 0.2f;
        private float _appleTimer = 0.6f;
        private float _roseTickTimer = 0.2f;
        private float _roseAngle;
        private float _tackleDistAccum;
        private Vector3 _lastTackleTrackPos;
        private bool _tacklePosInitialized;
        private float _sickleTimer = 0.35f;
        private float _shearsTickTimer = 0.18f;
        private float _trapTimer = 0.45f;
        private float _pillarTimer = 0.50f;
        private int _vampKillCounter;
        private int _gluttonStacks;
        private float _gluttonTimer;
        private float _brambleLeechCooldown;
        private float _fairyBootDistAccum;
        private Vector3 _lastFairyBootPos;
        private bool _fairyBootPosInit;
        private float _chaliceBoltCooldown;
        private float _cursedBurstCooldown;

        private struct ActiveMirageClone
        {
            public Vector3 Pos;
            public float Remaining;
            public float SlashTimer;
        }

        private readonly List<ActiveMirageClone> _mirageClones = new List<ActiveMirageClone>(12);

        private sealed class ShearFamiliarSlot
        {
            public Transform Root;
            public Transform BladeA;
            public Transform BladeB;
            public Renderer RendA;
            public Renderer RendB;
            public TrailRenderer Trail;
            public Vector3 WorldPos;
            public WolfEntity Target;
        }

        private Transform _shearsContainer;
        private readonly List<ShearFamiliarSlot> _shearsSlots = new List<ShearFamiliarSlot>(6);
        private Material _shearsSilverMat;
        private Material _shearsEvoMat;

        private RedHoodController _player;
        private ObjectPool<VfxMeshEffect> _vfxPool;
        private ObjectPool<ProjectileEntity> _projPool;
        private ObjectPool<HazardZone> _zonePool;

        private Material _punchVfxMat;
        private Material _meteorVfxMat;
        private Material _hoodVfxMat;
        private Material _danceVfxMat;
        private Material _breadVfxMat;
        private Material _excalVfxMat;
        private Material _windRingVfxMat;
        private Material _windConeVfxMat;
        private Material _tempestRingVfxMat;
        private Material _tempestConeVfxMat;
        private Material _auraVfxMat;
        private Material _infernoVfxMat;
        private Material _roseBladeMat;
        private Material _roseEvoBladeMat;
        private Material _flamePillarMat;
        private Material _thunderPillarMat;

        private Transform _auraRingVisual;
        private Renderer _auraRingRenderer;
        private Transform _roseOrbitRoot;
        private readonly List<Transform> _roseBladeVisuals = new List<Transform>(12);

        void Awake()
        {
            ActiveInstance = this;
            _player = GetComponent<RedHoodController>();

            _punchVfxMat = ToonMaterialFactory.CreateVfx(Palette.RedHoodPrimary, Palette.VfxCoreWhite, 0, 5.5f, 0.94f);
            _meteorVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentEvoGold, Palette.VfxCoreWhite, 0, 6.5f, 0.96f);
            _hoodVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentDanger, Palette.VfxCoreWhite, 1, 5.0f, 0.90f);
            _danceVfxMat = ToonMaterialFactory.CreateVfx(Palette.RedHoodPrimary, Palette.AccentEvoGold, 0, 6.5f, 0.95f);
            _breadVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentBread, Palette.VfxCoreWhite, 0, 4.5f, 0.80f, 2.05f, true);
            _excalVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentEvoGold, Palette.VfxCoreWhite, 0, 5.8f, 0.82f, 2.20f, true);
            _windRingVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentWind, Palette.VfxCoreWhite, 1, 5.5f, 0.76f, 2.00f, true);
            _windConeVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentWind, Palette.VfxCoreWhite, 2, 7.0f, 0.68f, 1.95f, true);
            _tempestRingVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentMikiri, Palette.VfxCoreWhite, 1, 6.5f, 0.78f, 2.10f, true);
            _tempestConeVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentMikiri, Palette.VfxCoreWhite, 2, 8.5f, 0.72f, 2.05f, true);
            _auraVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentAura, Palette.AccentEvoGold, 13, 2.8f, 0.42f, 1.75f, true);
            _infernoVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentDanger, Palette.AccentEvoGold, 13, 3.8f, 0.50f, 1.95f, true);
            _roseBladeMat = ToonMaterialFactory.CreateVfx(Palette.RedHoodPrimary, Palette.AccentHellfire, 0, 6.0f, 0.86f, 2.25f, true);
            _roseEvoBladeMat = ToonMaterialFactory.CreateVfx(Palette.AccentEvoGold, Palette.RedHoodPrimary, 0, 8.0f, 0.88f, 2.35f, true);
            _flamePillarMat = ToonMaterialFactory.CreateVfx(Palette.AccentDanger, Palette.AccentAura, 2, 7.5f, 0.84f, 2.25f, true);
            _thunderPillarMat = ToonMaterialFactory.CreateVfx(Palette.AccentEvoGold, Palette.VfxCoreWhite, 2, 9.2f, 0.86f, 2.35f, true);
            _shearsSilverMat = ToonMaterialFactory.CreateVfx(Palette.AccentMikiri, Palette.VfxCoreWhite, 3, 7.0f, 0.95f, 2.1f);
            _shearsEvoMat = ToonMaterialFactory.CreateVfx(Palette.AccentEvoGold, Palette.AccentDanger, 3, 8.5f, 0.98f, 2.5f);

            _vfxPool = new ObjectPool<VfxMeshEffect>(
                createFunc: () =>
                {
                    var go = new GameObject("AttackVfxMesh");
                    return go.AddComponent<VfxMeshEffect>();
                },
                actionOnGet: fx => fx.gameObject.SetActive(true),
                actionOnRelease: fx => fx.gameObject.SetActive(false),
                actionOnDestroy: fx => { if (fx != null) Destroy(fx.gameObject); },
                collectionCheck: false,
                defaultCapacity: 28,
                maxSize: 110
            );

            _projPool = new ObjectPool<ProjectileEntity>(
                createFunc: () =>
                {
                    var go = new GameObject("Projectile");
                    return go.AddComponent<ProjectileEntity>();
                },
                actionOnGet: p => p.gameObject.SetActive(true),
                actionOnRelease: p => p.gameObject.SetActive(false),
                actionOnDestroy: p => { if (p != null) Destroy(p.gameObject); },
                collectionCheck: false,
                defaultCapacity: 24,
                maxSize: 140
            );

            _zonePool = new ObjectPool<HazardZone>(
                createFunc: () =>
                {
                    var go = new GameObject("HazardZone");
                    return go.AddComponent<HazardZone>();
                },
                actionOnGet: z => z.gameObject.SetActive(true),
                actionOnRelease: z => z.gameObject.SetActive(false),
                actionOnDestroy: z => { if (z != null) Destroy(z.gameObject); },
                collectionCheck: false,
                defaultCapacity: 8,
                maxSize: 40
            );
        }

        void OnDestroy()
        {
            if (_shearsContainer != null) Destroy(_shearsContainer.gameObject);
            if (ActiveInstance == this) ActiveInstance = null;
        }

        void Start()
        {
            BuildAuraRingVisual();
            BuildRoseOrbitVisuals();
            BuildShearsVisuals();
        }

        void BuildAuraRingVisual()
        {
            var go = new GameObject("HakiAuraRing");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.042f, 0f);
            go.transform.localScale = new Vector3(2.8f, 1f, 2.8f);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = ProceduralVfxMeshes.GetSoftDisc();
            _auraRingRenderer = go.AddComponent<MeshRenderer>();
            _auraRingRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _auraRingRenderer.receiveShadows = false;
            _auraRingRenderer.sharedMaterial = _auraVfxMat;
            go.SetActive(false);
            _auraRingVisual = go.transform;
        }

        void BuildRoseOrbitVisuals()
        {
            var root = new GameObject("RoseOrbitRoot");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            _roseOrbitRoot = root.transform;

            var roseTrailMat = ToonMaterialFactory.CreateParticleMaterial(ProceduralVfxMeshes.GetStreakTexture(), 1.95f, true);

            for (int i = 0; i < 12; i++)
            {
                var blade = new GameObject($"RoseBlade_{i}");
                blade.transform.SetParent(_roseOrbitRoot, false);
                var mf = blade.AddComponent<MeshFilter>();
                mf.sharedMesh = ProceduralVfxMeshes.GetCrescentArc();
                var mr = blade.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.sharedMaterial = _roseBladeMat;

                var trail = blade.AddComponent<TrailRenderer>();
                trail.sharedMaterial = roseTrailMat;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.time = 0.22f;
                trail.minVertexDistance = 0.12f;
                trail.startWidth = 0.22f;
                trail.endWidth = 0.02f;
                Color sCol = Palette.RedHoodPrimary * 1.9f;
                sCol.a = 0.78f;
                Color eCol = Palette.AccentEvoGold * 1.5f;
                eCol.a = 0f;
                trail.startColor = sCol;
                trail.endColor = eCol;

                blade.SetActive(false);
                _roseBladeVisuals.Add(blade.transform);
            }
        }

        void BuildShearsVisuals()
        {
            var container = new GameObject("SilverShearsFamiliars");
            _shearsContainer = container.transform;

            var shearTrailMat = ToonMaterialFactory.CreateParticleMaterial(ProceduralVfxMeshes.GetStreakTexture(), 2.05f, true);

            for (int i = 0; i < 6; i++)
            {
                var rootGo = new GameObject($"SilverShear_{i}");
                rootGo.transform.SetParent(_shearsContainer, false);

                var bladeAGo = new GameObject("ScissorBladeA");
                bladeAGo.transform.SetParent(rootGo.transform, false);
                bladeAGo.transform.localScale = new Vector3(0.28f, 0.14f, 0.95f);
                bladeAGo.AddComponent<MeshFilter>().sharedMesh = ProceduralVfxMeshes.GetEnergyLance();
                var mrA = bladeAGo.AddComponent<MeshRenderer>();
                mrA.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mrA.receiveShadows = false;
                mrA.sharedMaterial = _shearsSilverMat;

                var bladeBGo = new GameObject("ScissorBladeB");
                bladeBGo.transform.SetParent(rootGo.transform, false);
                bladeBGo.transform.localScale = new Vector3(0.28f, 0.14f, 0.95f);
                bladeBGo.AddComponent<MeshFilter>().sharedMesh = ProceduralVfxMeshes.GetEnergyLance();
                var mrB = bladeBGo.AddComponent<MeshRenderer>();
                mrB.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mrB.receiveShadows = false;
                mrB.sharedMaterial = _shearsSilverMat;

                var trail = rootGo.AddComponent<TrailRenderer>();
                trail.sharedMaterial = shearTrailMat;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.time = 0.20f;
                trail.minVertexDistance = 0.12f;
                trail.startWidth = 0.20f;
                trail.endWidth = 0.02f;
                Color sCol = Palette.AccentMikiri * 1.85f;
                sCol.a = 0.82f;
                Color eCol = Palette.VfxCoreWhite;
                eCol.a = 0f;
                trail.startColor = sCol;
                trail.endColor = eCol;

                rootGo.SetActive(false);
                _shearsSlots.Add(new ShearFamiliarSlot
                {
                    Root = rootGo.transform,
                    BladeA = bladeAGo.transform,
                    BladeB = bladeBGo.transform,
                    RendA = mrA,
                    RendB = mrB,
                    Trail = trail,
                    WorldPos = transform.position + Vector3.up * 0.85f
                });
            }
        }

        public int GetLevel(UpgradeKind kind) => _levels.TryGetValue(kind, out int lv) ? lv : 0;
        public bool IsEvolved(UpgradeKind kind) => _evolved.Contains(kind);
        public bool HasRelic(RelicKind kind) => _relics.Contains(kind);

        public int GetOwnedWeaponCount()
        {
            int count = 0;
            foreach (var w in WeaponDatabase.AllWeapons)
            {
                if (GetLevel(w) > 0) count++;
            }
            return count;
        }

        public int GetOwnedPassiveCount()
        {
            int count = 0;
            foreach (var p in WeaponDatabase.AllPassives)
            {
                if (GetLevel(p) > 0) count++;
            }
            return count;
        }

        public bool CanEvolve(UpgradeKind weapon)
        {
            var meta = WeaponDatabase.Get(weapon);
            if (!meta.IsWeapon || IsEvolved(weapon)) return false;
            return GetLevel(weapon) >= WeaponDatabase.MaxWeaponLevel && GetLevel(meta.SynergyPartner) >= 1;
        }

        public bool TryEvolveWeapon(out UpgradeKind evolvedWeapon)
        {
            foreach (var w in WeaponDatabase.AllWeapons)
            {
                if (CanEvolve(w))
                {
                    _evolved.Add(w);
                    evolvedWeapon = w;
                    return true;
                }
            }
            evolvedWeapon = default;
            return false;
        }

        public RelicMeta TryGrantRandomChestRelic(StageId? currentStage = null, bool prioritizeStageExclusive = false)
        {
            StageId activeStage = currentStage ?? (GameLoop.Instance != null ? GameLoop.Instance.ActiveStage : StageId.FullMoonForest);

            if (prioritizeStageExclusive)
            {
                var stageExclusive = new List<RelicMeta>(4);
                for (int i = 0; i < WeaponDatabase.AllRelics.Length; i++)
                {
                    var r = WeaponDatabase.AllRelics[i];
                    if (_relics.Contains(r.Kind)) continue;
                    if (r.ExclusiveStage.HasValue && r.ExclusiveStage.Value == activeStage)
                    {
                        stageExclusive.Add(r);
                    }
                }
                if (stageExclusive.Count > 0)
                {
                    var pickedStage = stageExclusive[Random.Range(0, stageExclusive.Count)];
                    GrantRelic(pickedStage.Kind);
                    return pickedStage;
                }
            }

            var candidates = new List<RelicMeta>();
            for (int i = 0; i < WeaponDatabase.AllRelics.Length; i++)
            {
                var r = WeaponDatabase.AllRelics[i];
                if (_relics.Contains(r.Kind)) continue;
                // Stage-exclusive relics ONLY appear on their home stage!
                if (r.ExclusiveStage.HasValue && r.ExclusiveStage.Value != activeStage) continue;
                candidates.Add(r);
            }
            if (candidates.Count == 0) return null;

            var chosen = candidates[Random.Range(0, candidates.Count)];
            GrantRelic(chosen.Kind);
            return chosen;
        }

        public void GrantRelic(RelicKind kind)
        {
            if (!_relics.Add(kind)) return;
            if (kind == RelicKind.RelicFateDice && GameLoop.Instance != null)
            {
                GameLoop.Instance.GrantBonusRerolls(3);
            }
            else if (kind == RelicKind.RelicBloodPact && _player != null)
            {
                _player.ApplyBloodPactPenalty();
            }
        }

        public void ResetForNewRun()
        {
            CombatDamageTracker.Reset();
            _levels.Clear();
            _evolved.Clear();
            _relics.Clear();
            _vampKillCounter = 0;
            _gluttonStacks = 0;
            _gluttonTimer = 0f;
            _brambleLeechCooldown = 0f;
            _fairyBootDistAccum = 0f;
            _fairyBootPosInit = false;
            _chaliceBoltCooldown = 0f;
            _cursedBurstCooldown = 0f;
            _tackleDistAccum = 0f;
            _tacklePosInitialized = false;
            _mirageClones.Clear();
            for (int i = 0; i < _shearsSlots.Count; i++)
            {
                if (_shearsSlots[i].Root != null) _shearsSlots[i].Root.gameObject.SetActive(false);
            }
            ResetAllWeaponCooldowns();
        }

        public void ResetAllWeaponCooldowns()
        {
            _punchTimer = 0f;
            _spinKickTimer = 0.02f;
            _kiWaveTimer = 0.04f;
            _auraTickTimer = 0.02f;
            _baguetteTimer = 0.05f;
            _wineTimer = 0.06f;
            _basketTimer = 0.05f;
            _hoodTimer = 0.03f;
            _daggerTimer = 0.01f;
            _appleTimer = 0.07f;
            _roseTickTimer = 0.02f;
            _sickleTimer = 0.03f;
            _shearsTickTimer = 0.02f;
            _trapTimer = 0.04f;
            _pillarTimer = 0.05f;
            _tackleDistAccum = 99f;
        }

        public void NotifyPickupForRelics()
        {
            if (!_relics.Contains(RelicKind.RelicGluttonSpoon)) return;
            _gluttonStacks = Mathf.Min(6, (_gluttonTimer > 0f ? _gluttonStacks : 0) + 1);
            _gluttonTimer = 10f;
        }

        public void NotifyBrambleLeech()
        {
            if (_brambleLeechCooldown > 0f || _player == null) return;
            _brambleLeechCooldown = 0.35f;
            _player.Heal(1.5f, false);
        }

        public void RegisterMirageClone(Vector3 pos)
        {
            pos.y = 0f;
            for (int i = 0; i < _mirageClones.Count; i++)
            {
                if ((_mirageClones[i].Pos - pos).sqrMagnitude < 0.25f * 0.25f && _mirageClones[i].Remaining > 0.95f)
                {
                    return;
                }
            }
            if (_mirageClones.Count >= 10)
            {
                _mirageClones.RemoveAt(0);
            }
            _mirageClones.Add(new ActiveMirageClone
            {
                Pos = pos,
                Remaining = 1.10f,
                SlashTimer = 0.14f
            });
        }

        public void OnEnemyKilledForRelics()
        {
            if (!_relics.Contains(RelicKind.RelicCrimsonVamp) || _player == null) return;
            _vampKillCounter++;
            if (_vampKillCounter >= 10)
            {
                _vampKillCounter = 0;
                _player.Heal(6f);
            }
        }

        public float ComputeFinalHitDamage(WolfEntity target, float baseDamage)
        {
            return ComputeFinalHitDamage(target, baseDamage, out _);
        }

        public float ComputeFinalHitDamage(WolfEntity target, float baseDamage, out bool isCrit, bool forceCrit = false)
        {
            float dmg = baseDamage;
            if (target != null && target.IsEliteOrBoss && _relics.Contains(RelicKind.RelicGiantSlayer))
            {
                dmg *= 1.45f;
            }
            isCrit = forceCrit || Random.value < CritChance;
            if (isCrit)
            {
                dmg *= CritDamageMultiplier;
                if (target != null && _relics.Contains(RelicKind.RelicFrostHeart))
                {
                    target.ApplyFrostFreeze(target.IsBoss ? 0.32f : 1.15f);
                }
            }
            if (target != null && _relics.Contains(RelicKind.RelicCursedBlade))
            {
                target.ApplyBleed(18f * DamageMultiplier, 3.5f);
            }
            return dmg;
        }

        public void NotifyRelicExecution(Vector3 pos)
        {
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayExecutionFeedback(pos);
            }
            if (EnemyManager.Instance == null) return;
            var wolves = EnemyManager.Instance.ActiveWolves;
            bool hotSpice = _relics.Contains(RelicKind.RelicHotSpice);
            float blastSq = 2.2f * 2.2f;
            float splashDmg = 28f * DamageMultiplier;
            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                if (w.IsDead) continue;
                Vector3 d = w.transform.position - pos;
                d.y = 0f;
                if (d.sqrMagnitude > 0.01f && d.sqrMagnitude <= blastSq)
                {
                    if (hotSpice)
                    {
                        w.ApplyVulnerable(5f);
                        w.ApplySlow(0.75f, 5f);
                    }
                    w.ApplyDamage(splashDmg, d.normalized, 6f, false);
                }
            }
        }

        public void TryProcChainLightning(WolfEntity primaryTarget, float hitDmg)
        {
            if (primaryTarget == null || EnemyManager.Instance == null) return;

            // Stage 3 RelicBloodChalice: Crimson Sky Bolt while Awakened
            if (_relics.Contains(RelicKind.RelicBloodChalice) && GameLoop.Instance != null && GameLoop.Instance.IsAwakened && _chaliceBoltCooldown <= 0f)
            {
                _chaliceBoltCooldown = 0.28f;
                Vector3 strike = primaryTarget.transform.position;
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.PlayChainLightningArc(strike + Vector3.up * 8.6f, strike + Vector3.up * 0.15f, Palette.RuinsEclipse, true);
                    FeelAndVfxManager.Instance.PlayImpactCrown(strike, 0.5f, 2.8f, 1.35f, Palette.RuinsEclipse, Palette.RuinsRuneGold, 0.22f);
                }
                DamageInRadiusNoRecurse(strike, 2.5f * AreaMultiplier, 44f * DamageMultiplier, 5f);
            }

            if (!_relics.Contains(RelicKind.RelicChainLightning)) return;
            if (Random.value > 0.28f) return;

            Vector3 center = primaryTarget.transform.position;
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayShockwaveRing(center, 0.5f, 4.6f, Palette.AccentHellfire, Palette.VfxCoreWhite, 0.16f);
            }

            var wolves = EnemyManager.Instance.ActiveWolves;
            int chained = 0;
            float chainDmg = hitDmg * 0.55f;
            float rSq = 5.6f * 5.6f;
            Vector3 prevPos = center;
            for (int i = wolves.Count - 1; i >= 0 && chained < 3; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                if (w == null || w == primaryTarget || w.IsDead) continue;
                Vector3 d = w.transform.position - center;
                d.y = 0f;
                if (d.sqrMagnitude <= rSq)
                {
                    Vector3 targetPos = w.transform.position;
                    if (FeelAndVfxManager.Instance != null)
                    {
                        FeelAndVfxManager.Instance.PlayChainLightningArc(prevPos, targetPos, Palette.AccentHellfire);
                    }
                    prevPos = targetPos;
                    w.ApplyDamage(chainDmg, d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward, 3f);
                    chained++;
                }
            }

            if (chained > 0 && SynthAudioManager.Instance != null)
            {
                SynthAudioManager.Instance.PlayLightning(center);
            }
        }

        public void ApplyUpgrade(UpgradeKind kind)
        {
            var meta = WeaponDatabase.Get(kind);
            int max = meta.IsWeapon ? WeaponDatabase.MaxWeaponLevel : WeaponDatabase.MaxPassiveLevel;
            int next = Mathf.Min(max, GetLevel(kind) + 1);
            _levels[kind] = next;

            if (meta.IsWeapon)
            {
                CombatDamageTracker.RegisterWeaponAcquired(kind, GameLoop.Instance != null ? GameLoop.Instance.ElapsedSeconds : 0f);
            }

            if (kind == UpgradeKind.PassiveArmor && _player != null)
            {
                _player.ApplyArmorUpgrade();
            }
        }

        public string GetBuildSummaryText()
        {
            var sb = new StringBuilder();
            sb.Append(L10n.Get("ui.build.weapons_prefix", "武器: "));
            bool first = true;
            foreach (var w in WeaponDatabase.AllWeapons)
            {
                int lv = GetLevel(w);
                if (lv <= 0) continue;
                if (!first) sb.Append(" | ");
                first = false;
                var m = WeaponDatabase.Get(w);
                sb.Append(m.ShortTag).Append(IsEvolved(w) ? "★" : $"L{lv}");
            }
            if (first) sb.Append(L10n.Get("ui.build.choosing", "選択中"));

            if (_relics.Count > 0)
            {
                sb.Append("\n").Append(L10n.Get("ui.build.relics_prefix", "秘宝: "));
                string sep = L10n.Get("ui.build.relic_sep", "・");
                bool rFirst = true;
                for (int i = 0; i < WeaponDatabase.AllRelics.Length; i++)
                {
                    var r = WeaponDatabase.AllRelics[i];
                    if (!_relics.Contains(r.Kind)) continue;
                    if (!rFirst) sb.Append(sep);
                    rFirst = false;
                    sb.Append(r.ShortTag);
                }
            }
            return sb.ToString();
        }

        void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing) return;
            if (EnemyManager.Instance == null) return;

            bool awakened = GameLoop.Instance.IsAwakened;
            float cdScale = CooldownMultiplier * (awakened ? 0.55f : 1f);
            float dt = Time.deltaTime;

            if (_gluttonTimer > 0f)
            {
                _gluttonTimer -= dt;
                if (_gluttonTimer <= 0f) _gluttonStacks = 0;
            }
            if (_brambleLeechCooldown > 0f) _brambleLeechCooldown -= dt;
            if (_chaliceBoltCooldown > 0f) _chaliceBoltCooldown -= dt;
            if (_cursedBurstCooldown > 0f) _cursedBurstCooldown -= dt;
            if (_relics.Contains(RelicKind.RelicFairyBoots)) UpdateFairyBootsTrail(dt);
            if (_mirageClones.Count > 0) UpdateMirageClones(dt);

            if (PunchLevel > 0)
            {
                _punchTimer -= dt;
                if (_punchTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponPunch);
                    _punchTimer = (evo ? 0.26f : Mathf.Max(0.28f, 0.62f - (PunchLevel - 1) * 0.08f)) * cdScale;
                    FireHundredFists(awakened, evo);
                }
            }

            if (SpinKickLevel > 0)
            {
                _spinKickTimer -= dt;
                if (_spinKickTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponSpinKick);
                    _spinKickTimer = (evo ? 0.34f : Mathf.Max(0.65f, 1.35f - (SpinKickLevel - 1) * 0.15f)) * cdScale;
                    FireCycloneKick(awakened, evo);
                }
            }

            if (KiWaveLevel > 0)
            {
                _kiWaveTimer -= dt;
                if (_kiWaveTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponKiWave);
                    _kiWaveTimer = (evo ? 0.80f : Mathf.Max(0.75f, 1.40f - (KiWaveLevel - 1) * 0.15f)) * cdScale;
                    FireKiWave(awakened, evo);
                }
            }

            if (AuraLevel > 0)
            {
                UpdateAuraVisual(IsEvolved(UpgradeKind.WeaponAura));
                _auraTickTimer -= dt;
                if (_auraTickTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponAura);
                    _auraTickTimer = (evo ? 0.28f : 0.40f) * cdScale;
                    PulseHakiAura(awakened, evo);
                }
            }
            else if (_auraRingVisual != null && _auraRingVisual.gameObject.activeSelf)
            {
                _auraRingVisual.gameObject.SetActive(false);
            }

            if (BaguetteLevel > 0)
            {
                _baguetteTimer -= dt;
                if (_baguetteTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponBaguette);
                    _baguetteTimer = (evo ? 0.95f : Mathf.Max(0.95f, 1.85f - (BaguetteLevel - 1) * 0.18f)) * cdScale;
                    FireIronBaguette(awakened, evo);
                }
            }

            if (WineLevel > 0)
            {
                _wineTimer -= dt;
                if (_wineTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponWine);
                    _wineTimer = (evo ? 1.40f : Mathf.Max(1.25f, 2.15f - (WineLevel - 1) * 0.18f)) * cdScale;
                    FireGrannyWine(awakened, evo);
                }
            }

            if (BasketLevel > 0)
            {
                _basketTimer -= dt;
                if (_basketTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponBasket);
                    _basketTimer = (evo ? 0.88f : Mathf.Max(1.0f, 1.80f - (BasketLevel - 1) * 0.16f)) * cdScale;
                    FireGiftBasket(awakened, evo);
                }
            }

            if (HoodLevel > 0)
            {
                _hoodTimer -= dt;
                if (_hoodTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponHoodSweep);
                    _hoodTimer = (evo ? 0.68f : Mathf.Max(0.75f, 1.48f - (HoodLevel - 1) * 0.16f)) * cdScale;
                    FireHoodWhip(awakened, evo);
                }
            }

            if (DaggerLevel > 0)
            {
                _daggerTimer -= dt;
                if (_daggerTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponSilverDagger);
                    _daggerTimer = (evo ? 0.28f : Mathf.Max(0.36f, 0.78f - (DaggerLevel - 1) * 0.09f)) * cdScale;
                    FireSilverDaggers(awakened, evo);
                }
            }

            if (AppleLevel > 0)
            {
                _appleTimer -= dt;
                if (_appleTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponAppleBomb);
                    _appleTimer = (evo ? 1.15f : Mathf.Max(1.15f, 2.05f - (AppleLevel - 1) * 0.18f)) * cdScale;
                    FireAppleBombs(awakened, evo);
                }
            }

            if (RoseLevel > 0)
            {
                bool evo = IsEvolved(UpgradeKind.WeaponRoseThorns);
                UpdateRoseOrbit(dt, awakened, evo);
            }
            else if (_roseOrbitRoot != null && _roseOrbitRoot.gameObject.activeSelf)
            {
                _roseOrbitRoot.gameObject.SetActive(false);
            }

            if (TackleLevel > 0)
            {
                UpdateShoulderTackle(dt, awakened, IsEvolved(UpgradeKind.WeaponShoulderTackle), cdScale);
            }

            if (SickleLevel > 0)
            {
                _sickleTimer -= dt;
                if (_sickleTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponChainSickle);
                    _sickleTimer = (evo ? 1.05f : Mathf.Max(1.08f, 1.88f - (SickleLevel - 1) * 0.18f)) * cdScale;
                    FireChainSickles(awakened, evo);
                }
            }

            if (ShearsLevel > 0)
            {
                UpdateSilverShears(dt, awakened, IsEvolved(UpgradeKind.WeaponSilverShears), cdScale);
            }
            else if (_shearsContainer != null && _shearsContainer.gameObject.activeSelf)
            {
                _shearsContainer.gameObject.SetActive(false);
            }

            if (TrapLevel > 0)
            {
                _trapTimer -= dt;
                if (_trapTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponBerryTrap);
                    _trapTimer = (evo ? 1.05f : Mathf.Max(1.12f, 1.92f - (TrapLevel - 1) * 0.18f)) * cdScale;
                    FireBerryTraps(awakened, evo);
                }
            }

            if (PillarLevel > 0)
            {
                _pillarTimer -= dt;
                if (_pillarTimer <= 0f)
                {
                    bool evo = IsEvolved(UpgradeKind.WeaponFlamePillar);
                    _pillarTimer = (evo ? 0.92f : Mathf.Max(1.02f, 1.82f - (PillarLevel - 1) * 0.18f)) * cdScale;
                    FireFlamePillars(awakened, evo);
                }
            }
        }

        void UpdateAuraVisual(bool evo)
        {
            if (_auraRingVisual == null) return;
            if (!_auraRingVisual.gameObject.activeSelf) _auraRingVisual.gameObject.SetActive(true);
            float radius = GetAuraRadius(evo);
            float beatBoost = SynthAudioManager.Instance != null ? SynthAudioManager.Instance.BeatPulse * 0.07f : 0f;
            float pulse = 1f + Mathf.Sin(Time.time * 7f) * 0.03f + beatBoost;
            _auraRingVisual.localScale = new Vector3(radius * pulse, 1f, radius * pulse);
            _auraRingVisual.Rotate(Vector3.up, (evo ? 52f : 34f) * Time.deltaTime, Space.Self);
            if (_auraRingRenderer != null)
            {
                _auraRingRenderer.sharedMaterial = evo ? _infernoVfxMat : _auraVfxMat;
            }
        }

        float GetAuraRadius(bool evo) => (evo ? 5.8f : 3.4f + (AuraLevel - 1) * 0.42f) * AreaMultiplier;

        void FireHundredFists(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            Vector3 aim = GetAimDirection(origin);

            float range = (evo ? 6.4f : 4.4f + (PunchLevel - 1) * 0.45f) * AreaMultiplier;
            float dmg = (evo ? 34f : 18f + (PunchLevel - 1) * 6f) * DamageMultiplier * (awakened ? 1.35f : 1f);
            float kb = (evo ? 13f : 7.5f + PunchLevel * 0.8f) * KnockbackMultiplier * (awakened ? 2f : 1f);

            int punches = (evo ? 5 : (awakened ? 3 : 2)) + BonusProjectiles;
            Material mat = evo ? _meteorVfxMat : _punchVfxMat;
            for (int p = 0; p < punches; p++)
            {
                float offset = p - (punches - 1) * 0.5f;
                Vector3 dir = Quaternion.Euler(0f, offset * (evo ? 11f : 7f), 0f) * aim;
                Vector3 side = Vector3.Cross(Vector3.up, dir) * (offset * 0.30f);
                Quaternion rot = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, (p % 2 == 0 ? 18f : -18f));
                float scale = (evo ? 2.4f : 1.75f) * AreaMultiplier;
                Vector3 arcPos = origin + Vector3.up * (0.68f + (p % 2) * 0.14f) + dir * (0.85f + Mathf.Abs(offset) * 0.2f) + side;
                Vector3 s0 = new Vector3(scale * 0.55f, 1f, scale * 0.55f);
                Vector3 s1 = new Vector3(scale * 1.15f, 1.25f, scale * 1.35f);
                SpawnVfx(ProceduralVfxMeshes.GetCrescentArc(), mat, arcPos, rot, s0, s1, 0f, 0.18f);
                if (p == punches / 2 && FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.PlayDistortionSlash(arcPos, rot, s0, s1, 0f, 0.20f, evo ? Palette.AccentEvoGold : Palette.RedHoodPrimary);
                }
            }
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayDirectionalSparks(origin + Vector3.up * 0.72f + aim * 0.9f, aim, evo ? Palette.AccentEvoGold : Palette.RedHoodPrimary, evo ? 10 : 6, 1.15f, 0.95f);
            }

            bool hitAny = false;
            Vector3 chainCenter = origin + aim * 2.5f;
            var wolves = EnemyManager.Instance.ActiveWolves;
            float coneDot = evo ? 0.12f : 0.32f;
            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                Vector3 delta = w.transform.position - origin;
                delta.y = 0f;
                float d = delta.magnitude;
                if (d <= range + w.HitRadius && (d < 1.0f || Vector3.Dot(delta.normalized, aim) > coneDot))
                {
                    if (!hitAny) chainCenter = w.transform.position;
                    float finalDmg = ComputeFinalHitDamage(w, dmg, out bool isCrit);
                    w.ApplyDamage(finalDmg, aim, kb, true, isCrit, DamageSourceId.WeaponPunch);
                    TryProcChainLightning(w, finalDmg);
                    hitAny = true;
                }
            }

            if (hitAny)
            {
                if (evo) TriggerAreaBurst(chainCenter, 3.2f * AreaMultiplier, dmg * 0.55f, Palette.AccentEvoGold, 9f, DamageSourceId.WeaponPunch);
                if (FeelAndVfxManager.Instance != null) FeelAndVfxManager.Instance.PlayPunchFeedback(origin + aim * 1.8f + Vector3.up * 0.6f);
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayPunch(origin + aim * 1.6f);
        }

        void FireCycloneKick(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            float radius = (evo ? 5.4f : 3.3f + (SpinKickLevel - 1) * 0.40f) * AreaMultiplier * (awakened ? 1.2f : 1f);
            float dmg = (evo ? 30f : 22f + (SpinKickLevel - 1) * 6f) * DamageMultiplier;
            float kb = (evo ? 14f : 10f) * KnockbackMultiplier * (awakened ? 2f : 1f);

            Material ringMat = evo ? _tempestRingVfxMat : _windRingVfxMat;
            Material coneMat = evo ? _tempestConeVfxMat : _windConeVfxMat;
            SpawnVfx(ProceduralVfxMeshes.GetHollowRing(), ringMat, origin + Vector3.up * 0.32f, Quaternion.identity,
                new Vector3(radius * 0.45f, 1f, radius * 0.45f), new Vector3(radius, 1f, radius), 480f, evo ? 0.30f : 0.24f);
            SpawnVfx(ProceduralVfxMeshes.GetTornadoCone(), coneMat, origin + Vector3.up * 0.08f, Quaternion.identity,
                new Vector3(radius * 0.35f, 0.7f, radius * 0.35f), new Vector3(radius * 0.78f, 1.35f, radius * 0.78f), 640f, evo ? 0.32f : 0.25f);
            if (FeelAndVfxManager.Instance != null)
            {
                Color windCol = evo ? Palette.AccentMikiri : Palette.AccentWind;
                FeelAndVfxManager.Instance.PlayImpactCrown(origin, radius * 0.7f, radius * 1.85f, evo ? 1.55f : 1.15f, windCol, Palette.VfxCoreWhite, 0.24f);
                FeelAndVfxManager.Instance.PlayDistortionWave(origin, radius * 0.6f, radius * 2.0f, 0.24f, windCol);
                FeelAndVfxManager.Instance.PlayStarGlitter(origin + Vector3.up * 0.55f, windCol, evo ? 10 : 5, radius * 0.65f, 0.95f);
            }
            DamageInRadius(origin, radius, dmg, kb, DamageSourceId.WeaponSpinKick);

            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayWhip();
        }

        void FireKiWave(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            Vector3 aim = GetAimDirection(origin);

            int count = (evo ? 2 : (KiWaveLevel >= 4 ? 2 : 1)) + BonusProjectiles;
            float speed = evo ? 24f : 16f;
            float dmg = (evo ? 62f : 28f + (KiWaveLevel - 1) * 8f) * DamageMultiplier * (awakened ? 1.3f : 1f);
            float hitR = (evo ? 1.45f : 0.72f) * AreaMultiplier;

            for (int c = 0; c < count; c++)
            {
                float ang = (c - (count - 1) * 0.5f) * 15f;
                Vector3 dir = Quaternion.Euler(0f, ang, 0f) * aim;
                var proj = _projPool.Get();
                proj.SetupLinear(evo ? ProjectileMode.KiBeam : ProjectileMode.KiOrb,
                    origin + dir * 0.8f, dir, speed, dmg, evo ? 11f : 5.5f, hitR, evo ? 1.4f : 1.8f, 0, evo, ReleaseProj);
            }

            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayWhip();
        }

        void PulseHakiAura(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            float radius = GetAuraRadius(evo);
            float dmg = (evo ? 26f : 12f + (AuraLevel - 1) * 4.5f) * DamageMultiplier * (awakened ? 1.3f : 1f);
            float kb = (evo ? 5.5f : 2.5f) * KnockbackMultiplier;
            DamageInRadius(origin, radius, dmg, kb, DamageSourceId.WeaponAura);
            if (FeelAndVfxManager.Instance != null && (evo || Random.value < 0.55f))
            {
                Color c = evo ? Palette.AccentDanger : Palette.AccentAura;
                FeelAndVfxManager.Instance.PlayTurbulentFirePlume(origin + Vector3.up * 0.1f, c, Palette.AccentEvoGold, evo ? 6 : 3, radius * 0.68f, 0.85f, 0.90f, 1.85f);
            }
        }

        void FireIronBaguette(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            float radius = (evo ? 6.8f : 4.7f + (BaguetteLevel - 1) * 0.55f) * AreaMultiplier * (awakened ? 1.25f : 1f);
            float dmg = (evo ? 82f : 38f + (BaguetteLevel - 1) * 11f) * DamageMultiplier;
            float kb = (evo ? 20f : 14f) * KnockbackMultiplier * (awakened ? 2f : 1f);

            Vector3 aim = _player != null ? _player.FacingDirection : Vector3.forward;
            Material mat = evo ? _excalVfxMat : _breadVfxMat;
            int swings = (evo ? 2 : 1) + Mathf.Min(1, BonusProjectiles);
            for (int s = 0; s < swings; s++)
            {
                Vector3 swingDir = Quaternion.Euler(0f, s * (360f / swings), 0f) * aim;
                Quaternion rot = Quaternion.LookRotation(swingDir) * Quaternion.Euler(0f, 0f, s % 2 == 0 ? 12f : -12f);
                Vector3 s0 = new Vector3(radius * 0.6f, 1.1f, radius * 0.6f);
                Vector3 s1 = new Vector3(radius * 1.14f, 1.35f, radius * 1.14f);
                Vector3 slashPos = origin + Vector3.up * (0.62f + s * 0.12f);
                float spin = s % 2 == 0 ? 260f : -260f;
                // 3D volumetric Voronoi blade + screen-space air distortion + directional sparks!
                SpawnVfx(ProceduralVfxMeshes.GetCrescentArc(), mat, slashPos, rot, s0, s1, spin, 0.28f);
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.PlayDistortionSlash(slashPos, rot, s0, s1, spin, 0.28f, evo ? Palette.AccentEvoGold : Palette.AccentBread);
                    FeelAndVfxManager.Instance.PlayDirectionalSparks(origin + swingDir * (radius * 0.55f) + Vector3.up * 0.65f,
                        Vector3.Cross(Vector3.up, swingDir), evo ? Palette.AccentEvoGold : Palette.AccentBread, evo ? 14 : 9, 1.25f, 1.05f);
                }
            }

            DamageInRadius(origin, radius, dmg, kb, DamageSourceId.WeaponBaguette);

            if (FeelAndVfxManager.Instance != null)
            {
                Color c = evo ? Palette.AccentEvoGold : Palette.AccentBread;
                if (evo)
                {
                    FeelAndVfxManager.Instance.PlayShockwaveRing(origin, 1.1f, radius * 1.95f, Palette.AccentEvoGold, Palette.VfxCoreWhite, 0.28f);
                    FeelAndVfxManager.Instance.PlayImpactCrown(origin, 0.9f, radius * 1.45f, 1.35f, Palette.AccentEvoGold, Palette.VfxCoreWhite, 0.24f);
                    FeelAndVfxManager.Instance.PlayTurbulentRibbonSwirl(origin + Vector3.up * 0.55f, Palette.AccentEvoGold, Palette.VfxCoreWhite, 8, radius * 0.45f, 1.15f, 2.2f);
                }
                FeelAndVfxManager.Instance.PlayStarGlitter(origin + aim * 1.8f + Vector3.up * 0.6f, c, evo ? 12 : 6, radius * 0.55f, 1.1f);
                FeelAndVfxManager.Instance.PlayImpactSmoke(origin + aim * 1.6f, c, 5, 0.85f);
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayPunch(origin + aim * 1.6f);
        }

        void FireGrannyWine(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            int bottles = (evo ? 3 : (WineLevel >= 4 ? 2 : 1)) + BonusProjectiles;
            float zoneR = (evo ? 3.8f : 2.5f + (WineLevel - 1) * 0.28f) * AreaMultiplier;
            float tickDmg = (evo ? 24f : 13f + (WineLevel - 1) * 4f) * DamageMultiplier * (awakened ? 1.3f : 1f);
            float duration = evo ? 4.4f : 3.0f + WineLevel * 0.25f;

            for (int i = 0; i < bottles; i++)
            {
                Vector3 target = origin + Quaternion.Euler(0f, i * (360f / bottles) + Random.Range(-25f, 25f), 0f) * Vector3.forward * Random.Range(3.5f, 7.8f);
                var proj = _projPool.Get();
                proj.SetupLobbedWine(origin, target, 0.52f, zoneR, tickDmg, duration, evo, SpawnHazardZone, ReleaseProj);
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.PlayLobLandingIndicator(target, zoneR, 0.52f, evo ? Palette.AccentHellfire : Palette.AccentWine);
                }
            }
        }

        void FireGiftBasket(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            Vector3 aim = GetAimDirection(origin);

            int baskets = (evo ? 2 : (BasketLevel >= 4 ? 2 : 1)) + BonusProjectiles;
            int bounces = evo ? 6 : 3 + BasketLevel;
            float dmg = (evo ? 40f : 24f + (BasketLevel - 1) * 6f) * DamageMultiplier * (awakened ? 1.3f : 1f);

            for (int b = 0; b < baskets; b++)
            {
                Vector3 dir = Quaternion.Euler(0f, (b - (baskets - 1) * 0.5f) * 28f, 0f) * aim;
                var proj = _projPool.Get();
                proj.SetupLinear(ProjectileMode.RicochetBasket, origin + dir * 0.7f, dir, evo ? 17.5f : 13.5f, dmg, 7f * KnockbackMultiplier, 0.88f * AreaMultiplier, 2.5f, bounces, evo, ReleaseProj);
            }

            if (evo && PickupManager.Instance != null)
            {
                PickupManager.Instance.AttractGemsInRadius(origin, 16f * AreaMultiplier);
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayWhip();
        }

        void FireHoodWhip(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            float radius = (evo ? 5.8f : 3.6f + (HoodLevel - 1) * 0.45f) * AreaMultiplier * (awakened ? 1.25f : 1f);
            float dmg = (evo ? 46f : 22f + (HoodLevel - 1) * 7f) * DamageMultiplier;
            float kb = (evo ? 14f : 9f) * KnockbackMultiplier * (awakened ? 2f : 1f);

            SpawnVfx(ProceduralVfxMeshes.GetHollowRing(), evo ? _danceVfxMat : _hoodVfxMat, origin + Vector3.up * 0.48f, Quaternion.identity,
                new Vector3(radius * 0.45f, 1f, radius * 0.45f), new Vector3(radius, 1f, radius), 420f, 0.24f);
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayDistortionWave(origin, radius * 0.6f, radius * 2.0f, 0.24f, Palette.AccentDanger);
                if (evo) FeelAndVfxManager.Instance.PlayStarGlitter(origin + Vector3.up * 0.65f, Palette.AccentEvoGold, 10, radius * 0.65f, 1.0f);
            }
            if (evo)
            {
                for (int b = 0; b < 4; b++)
                {
                    Quaternion rot = Quaternion.Euler(0f, b * 90f + Random.Range(-15f, 15f), 0f);
                    SpawnVfx(ProceduralVfxMeshes.GetCrescentArc(), _danceVfxMat, origin + Vector3.up * 0.58f, rot,
                        new Vector3(radius * 0.55f, 1f, radius * 0.55f), new Vector3(radius, 1.15f, radius), 540f, 0.24f);
                }
            }

            DamageInRadius(origin, radius, dmg, kb, DamageSourceId.WeaponHoodSweep);
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayWhip();
        }

        void FireSilverDaggers(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            Vector3 aim = GetAimDirection(origin);

            int knives = (evo ? 8 : (1 + (DaggerLevel + 1) / 2)) + BonusProjectiles;
            float dmg = (evo ? 32f : 19f + (DaggerLevel - 1) * 6f) * DamageMultiplier * (awakened ? 1.3f : 1f);
            float speed = evo ? 23f : 19f;
            int pierce = evo ? 4 : (DaggerLevel >= 4 ? 2 : 1);

            for (int k = 0; k < knives; k++)
            {
                float ang = evo
                    ? (k * (360f / knives) + Time.time * 95f)
                    : (k - (knives - 1) * 0.5f) * 11f;
                Vector3 dir = Quaternion.Euler(0f, ang, 0f) * aim;
                var proj = _projPool.Get();
                proj.SetupLinear(ProjectileMode.SilverDagger, origin + dir * 0.65f, dir, speed, dmg, 4.5f * KnockbackMultiplier, 0.58f * AreaMultiplier, 1.5f, 0, evo, ReleaseProj, pierce);
            }

            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayBladeSlash();
        }

        void FireAppleBombs(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            int bombs = (evo ? 3 : (AppleLevel >= 4 ? 2 : 1)) + BonusProjectiles;
            float blastR = (evo ? 4.4f : 2.9f + (AppleLevel - 1) * 0.32f) * AreaMultiplier;
            float dmg = (evo ? 68f : 34f + (AppleLevel - 1) * 10f) * DamageMultiplier * (awakened ? 1.3f : 1f);

            WolfEntity clusterTarget = FindNearestWolf(origin, 14f);
            Vector3 baseAim = clusterTarget != null ? (clusterTarget.transform.position - origin) : (_player != null ? _player.FacingDirection * 5f : Vector3.forward * 5f);
            baseAim.y = 0f;
            if (baseAim.sqrMagnitude < 1f) baseAim = Vector3.forward * 4.5f;

            for (int i = 0; i < bombs; i++)
            {
                Vector3 offset = i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * (360f / bombs), 0f) * Vector3.forward * 3.2f;
                Vector3 target = origin + Vector3.ClampMagnitude(baseAim, 8.5f) + offset;
                var proj = _projPool.Get();
                proj.SetupLobbedApple(origin, target, 0.46f, blastR, dmg, evo, OnAppleDetonated, ReleaseProj);
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.PlayLobLandingIndicator(target, blastR, 0.46f, evo ? Palette.AccentEvoGold : Palette.RedHoodPrimary);
                }
            }
        }

        void OnAppleDetonated(Vector3 center, float radius, float dmg, bool evo)
        {
            TriggerAreaBurst(center, radius, dmg, evo ? Palette.AccentAura : Palette.RedHoodPrimary, (evo ? 15f : 10f) * KnockbackMultiplier, DamageSourceId.WeaponAppleBomb, evo);
            if (evo)
            {
                for (int s = 0; s < 3; s++)
                {
                    Vector3 subPos = center + Quaternion.Euler(0f, s * 120f + Random.Range(0f, 40f), 0f) * Vector3.forward * (radius * 0.65f);
                    TriggerAreaBurst(subPos, radius * 0.58f, dmg * 0.45f, Palette.AccentDanger, 8f, DamageSourceId.WeaponAppleBomb, false);
                }
            }
        }

        void UpdateRoseOrbit(float dt, bool awakened, bool evo)
        {
            if (_roseOrbitRoot == null) return;
            if (!_roseOrbitRoot.gameObject.activeSelf) _roseOrbitRoot.gameObject.SetActive(true);

            int bladeCount = Mathf.Min(_roseBladeVisuals.Count, (evo ? 8 : (2 + RoseLevel / 2)) + BonusProjectiles);
            float orbitRadius = (evo ? 4.2f : 2.6f + (RoseLevel - 1) * 0.25f) * AreaMultiplier;
            float spinSpeed = (evo ? 260f : 175f + RoseLevel * 12f) * (awakened ? 1.35f : 1f);
            _roseAngle = (_roseAngle + spinSpeed * dt) % 360f;

            for (int i = 0; i < _roseBladeVisuals.Count; i++)
            {
                var tr = _roseBladeVisuals[i];
                if (i >= bladeCount)
                {
                    if (tr.gameObject.activeSelf) tr.gameObject.SetActive(false);
                    continue;
                }
                bool wasInactive = !tr.gameObject.activeSelf;
                if (wasInactive) tr.gameObject.SetActive(true);

                bool innerCounterRing = evo && (i % 2 == 1);
                float r = innerCounterRing ? orbitRadius * 0.65f : orbitRadius;
                float dirSign = innerCounterRing ? -1.2f : 1.0f;
                float ang = (_roseAngle * dirSign) + i * (360f / bladeCount);
                Vector3 localPos = Quaternion.Euler(0f, ang, 0f) * Vector3.forward * r;
                tr.localPosition = localPos;
                tr.localRotation = Quaternion.Euler(0f, ang + 90f, 0f);
                tr.localScale = Vector3.one * ((evo ? 1.35f : 1.05f) * AreaMultiplier);
                if (wasInactive)
                {
                    var trail = tr.GetComponent<TrailRenderer>();
                    if (trail != null) trail.Clear();
                }
                var rend = tr.GetComponent<Renderer>();
                if (rend != null) rend.sharedMaterial = evo ? _roseEvoBladeMat : _roseBladeMat;
            }

            _roseTickTimer -= dt;
            if (_roseTickTimer <= 0f)
            {
                _roseTickTimer = evo ? 0.22f : 0.30f;
                float dmg = (evo ? 26f : 14f + (RoseLevel - 1) * 4.5f) * DamageMultiplier * (awakened ? 1.3f : 1f);
                float hitR = 1.05f * AreaMultiplier;
                var wolves = EnemyManager.Instance.ActiveWolves;

                bool roseHitAny = false;
                for (int b = 0; b < bladeCount; b++)
                {
                    Vector3 bPos = _roseBladeVisuals[b].position;
                    bPos.y = 0f;
                    for (int i = wolves.Count - 1; i >= 0; i--)
                    {
                        if (i >= wolves.Count) continue;
                        var w = wolves[i];
                        Vector3 d = w.transform.position - bPos;
                        d.y = 0f;
                        float lim = hitR + w.HitRadius;
                        if (d.sqrMagnitude <= lim * lim)
                        {
                            float finalDmg = ComputeFinalHitDamage(w, dmg, out bool isCrit);
                            Vector3 push = (w.transform.position - transform.position);
                            push.y = 0f;
                            w.ApplyDamage(finalDmg, push.sqrMagnitude > 0.01f ? push.normalized : Vector3.forward, 5.5f * KnockbackMultiplier, true, isCrit, DamageSourceId.WeaponRoseThorns);
                            TryProcChainLightning(w, finalDmg);
                            roseHitAny = true;
                        }
                    }
                }
                if (roseHitAny)
                {
                    if (FeelAndVfxManager.Instance != null && Random.value < 0.45f)
                    {
                        FeelAndVfxManager.Instance.PlayBurst(_roseBladeVisuals[0].position, evo ? Palette.AccentEvoGold : Palette.RedHoodPrimary, 5, 0.85f, 0.78f, 1.9f);
                    }
                    if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayBladeSlash(transform.position);
                }
            }
        }

        void ApplyExplosionDamageAndDebuffs(Vector3 center, float radius, float dmg, float kb, DamageSourceId source)
        {
            if (_relics.Contains(RelicKind.RelicHotSpice) && EnemyManager.Instance != null)
            {
                var wolves = EnemyManager.Instance.ActiveWolves;
                for (int i = 0; i < wolves.Count; i++)
                {
                    var w = wolves[i];
                    if (w == null || w.IsDead) continue;
                    Vector3 d = w.transform.position - center;
                    d.y = 0f;
                    float lim = radius + w.HitRadius;
                    if (d.sqrMagnitude <= lim * lim)
                    {
                        w.ApplyVulnerable(5f);
                        w.ApplySlow(0.75f, 5f);
                    }
                }
            }
            DamageInRadius(center, radius, dmg, kb, source);
        }

        void TriggerAreaBurst(Vector3 center, float radius, float dmg, Color color, float kb, DamageSourceId source = DamageSourceId.RelicsAndEnv, bool isNova = false)
        {
            ApplyExplosionDamageAndDebuffs(center, radius, dmg, kb, source);
            if (FeelAndVfxManager.Instance != null)
            {
                Color coreCol = isNova ? Palette.AccentEvoGold : Palette.VfxCoreWhite;
                FeelAndVfxManager.Instance.PlayFireballExplosion(center, radius, color, coreCol, isNova);
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayExplosion(center);
        }

        void UpdateMirageClones(float dt)
        {
            float slashR = 2.15f * AreaMultiplier;
            float slashDmg = 24f * DamageMultiplier;
            var wolves = EnemyManager.Instance.ActiveWolves;

            for (int c = _mirageClones.Count - 1; c >= 0; c--)
            {
                var clone = _mirageClones[c];
                clone.Remaining -= dt;
                clone.SlashTimer -= dt;

                if (clone.SlashTimer <= 0f && clone.Remaining > 0f)
                {
                    clone.SlashTimer = 0.30f;
                    Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 20f);
                    SpawnVfx(ProceduralVfxMeshes.GetCrescentArc(), _tempestRingVfxMat, clone.Pos + Vector3.up * 0.68f, rot,
                        Vector3.one * (slashR * 0.45f), Vector3.one * slashR, 420f, 0.18f);

                    for (int i = wolves.Count - 1; i >= 0; i--)
                    {
                        if (i >= wolves.Count) continue;
                        var w = wolves[i];
                        if (w == null || w.IsDead) continue;
                        Vector3 d = w.transform.position - clone.Pos;
                        d.y = 0f;
                        float lim = slashR + w.HitRadius;
                        if (d.sqrMagnitude <= lim * lim)
                        {
                            float finalDmg = ComputeFinalHitDamage(w, slashDmg, out bool isCrit);
                            w.ApplyDamage(finalDmg, d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward, 4.5f, true, isCrit);
                        }
                    }
                }

                if (clone.Remaining <= 0f)
                {
                    _mirageClones.RemoveAt(c);
                    TriggerAreaBurst(clone.Pos, 2.45f * AreaMultiplier, 36f * DamageMultiplier, Palette.AccentMikiri, 8.5f * KnockbackMultiplier);
                }
                else
                {
                    _mirageClones[c] = clone;
                }
            }
        }

        void UpdateShoulderTackle(float dt, bool awakened, bool evo, float cdScale)
        {
            Vector3 curPos = transform.position;
            curPos.y = 0f;
            if (!_tacklePosInitialized)
            {
                _lastTackleTrackPos = curPos;
                _tacklePosInitialized = true;
            }

            float moved = Vector3.Distance(curPos, _lastTackleTrackPos);
            _lastTackleTrackPos = curPos;
            _tackleDistAccum += moved + dt * 1.45f;

            float reqDist = (evo ? 4.0f : Mathf.Max(4.5f, 6.8f - (TackleLevel - 1) * 0.52f)) * Mathf.Lerp(1f, cdScale, 0.65f);
            if (_tackleDistAccum >= reqDist)
            {
                _tackleDistAccum = 0f;
                FireShoulderTackle(awakened, evo);
            }
        }

        void FireShoulderTackle(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            Vector3 dir = _player != null && _player.Velocity.sqrMagnitude > 0.25f
                ? _player.Velocity.normalized
                : GetAimDirection(origin);
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            dir.Normalize();

            float range = (evo ? 6.2f : 4.4f + (TackleLevel - 1) * 0.42f) * AreaMultiplier;
            float dmg = (evo ? 88f : 42f + (TackleLevel - 1) * 12f) * DamageMultiplier * (awakened ? 1.3f : 1f);
            float kb = (evo ? 24f : 16.5f + TackleLevel) * KnockbackMultiplier * (awakened ? 1.6f : 1f);

            if (evo && _player != null)
            {
                _player.GrantIframe(0.24f);
            }

            Material mat = evo ? _excalVfxMat : _punchVfxMat;
            Quaternion coneRot = Quaternion.LookRotation(dir) * Quaternion.Euler(90f, 0f, 0f);
            SpawnVfx(ProceduralVfxMeshes.GetTornadoCone(), mat, origin + Vector3.up * 0.65f + dir * 1.3f, coneRot,
                new Vector3(1.0f, 0.9f, 1.0f) * AreaMultiplier, new Vector3(2.3f, 2.1f, 2.3f) * AreaMultiplier, 540f, 0.24f);
            Quaternion slashRot = Quaternion.LookRotation(dir);
            Vector3 s0 = Vector3.one * (range * 0.48f);
            Vector3 s1 = Vector3.one * (range * 1.0f);
            SpawnVfx(ProceduralVfxMeshes.GetCrescentArc(), mat, origin + Vector3.up * 0.65f + dir * 1.1f, slashRot, s0, s1, 0f, 0.24f);

            if (FeelAndVfxManager.Instance != null)
            {
                Color tc = evo ? Palette.AccentEvoGold : Palette.AccentAura;
                FeelAndVfxManager.Instance.PlayAfterimage(origin - dir * 0.45f, transform.rotation, tc, Palette.VfxCoreWhite, 0.26f);
                FeelAndVfxManager.Instance.PlayDistortionSlash(origin + Vector3.up * 0.65f + dir * 1.1f, slashRot, s0, s1, 0f, 0.24f, tc);
                FeelAndVfxManager.Instance.PlayDirectionalSparks(origin + Vector3.up * 0.65f + dir * 1.2f, dir, tc, 14, 1.35f, 1.1f);
                FeelAndVfxManager.Instance.PlayImpactSmoke(origin, tc, 5, 0.65f);
            }

            var wolves = EnemyManager.Instance.ActiveWolves;
            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                if (w == null || w.IsDead) continue;
                Vector3 delta = w.transform.position - origin;
                delta.y = 0f;
                float d = delta.magnitude;
                if (d <= range + w.HitRadius && (d < 1.35f || Vector3.Dot(delta / d, dir) > -0.05f))
                {
                    float finalDmg = ComputeFinalHitDamage(w, dmg, out bool isCrit);
                    w.ApplyDamage(finalDmg, dir, kb, true, isCrit, DamageSourceId.WeaponShoulderTackle);
                    TryProcChainLightning(w, finalDmg);
                }
            }

            if (evo)
            {
                TriggerAreaBurst(origin + dir * 2.2f, 2.9f * AreaMultiplier, dmg * 0.48f, Palette.AccentEvoGold, 14f * KnockbackMultiplier, DamageSourceId.WeaponShoulderTackle);
                TriggerAreaBurst(origin + dir * 4.4f, 3.3f * AreaMultiplier, dmg * 0.55f, Palette.AccentEvoGold, 16f * KnockbackMultiplier, DamageSourceId.WeaponShoulderTackle);
            }
            else if (SynthAudioManager.Instance != null)
            {
                SynthAudioManager.Instance.PlayPunch(origin + dir * 1.5f);
            }
        }

        void FireChainSickles(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            Vector3 aim = GetAimDirection(origin);

            int count = (evo ? 2 : (SickleLevel >= 4 ? 2 : 1)) + BonusProjectiles;
            float dmg = (evo ? 42f : 23f + (SickleLevel - 1) * 6.5f) * DamageMultiplier * (awakened ? 1.3f : 1f);
            float pullForce = (evo ? 17.5f : 13.5f) * KnockbackMultiplier;
            float hitR = (evo ? 1.25f : 0.92f) * AreaMultiplier;
            float speed = evo ? 17.5f : 14.5f;

            for (int i = 0; i < count; i++)
            {
                float spread = (i - (count - 1) * 0.5f) * (evo ? 24f : 18f);
                Vector3 dir = Quaternion.Euler(0f, spread, 0f) * aim;
                float curveSign = (i % 2 == 0) ? 1f : -1f;
                var proj = _projPool.Get();
                proj.SetupChainSickle(origin + dir * 0.65f, dir, speed, dmg, pullForce, hitR, evo ? 1.28f : 1.18f, curveSign, evo, ReleaseProj);
            }

            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayBladeSlash(origin);
        }

        void UpdateSilverShears(float dt, bool awakened, bool evo, float cdScale)
        {
            if (_shearsContainer == null) return;
            if (!_shearsContainer.gameObject.activeSelf) _shearsContainer.gameObject.SetActive(true);

            int activeCount = Mathf.Min(_shearsSlots.Count, (evo ? 2 : (ShearsLevel >= 4 ? 2 : 1)) + Mathf.Min(3, BonusProjectiles));
            float searchR = 11.5f * AreaMultiplier;
            float flySpeed = (evo ? 22f : 16.5f + ShearsLevel) * (awakened ? 1.3f : 1f);
            float snipAngle = Mathf.Sin(Time.time * (evo ? 26f : 19f)) * 28f;
            Vector3 playerPos = transform.position;

            for (int i = 0; i < _shearsSlots.Count; i++)
            {
                var slot = _shearsSlots[i];
                if (i >= activeCount)
                {
                    if (slot.Root.gameObject.activeSelf) slot.Root.gameObject.SetActive(false);
                    continue;
                }
                if (!slot.Root.gameObject.activeSelf)
                {
                    slot.Root.gameObject.SetActive(true);
                    slot.WorldPos = playerPos + Vector3.up * 0.85f;
                    if (slot.Trail != null) slot.Trail.Clear();
                }

                if (slot.Target == null || slot.Target.IsDead || (slot.Target.transform.position - playerPos).sqrMagnitude > searchR * searchR * 1.4f)
                {
                    slot.Target = FindShearsTarget(playerPos, searchR, i);
                }

                Vector3 desiredPos;
                if (slot.Target != null && !slot.Target.IsDead)
                {
                    float orbitJitter = Time.time * 5.5f + i * 2.1f;
                    Vector3 offset = new Vector3(Mathf.Cos(orbitJitter), 0f, Mathf.Sin(orbitJitter)) * 0.45f;
                    desiredPos = slot.Target.transform.position + offset + Vector3.up * 0.82f;
                }
                else
                {
                    float idleAng = (Time.time * 150f + i * (360f / activeCount)) * Mathf.Deg2Rad;
                    desiredPos = playerPos + new Vector3(Mathf.Cos(idleAng) * 2.2f, 0.88f, Mathf.Sin(idleAng) * 2.2f);
                }

                Vector3 moveDelta = desiredPos - slot.WorldPos;
                slot.WorldPos = Vector3.MoveTowards(slot.WorldPos, desiredPos, flySpeed * dt);
                slot.Root.position = slot.WorldPos;
                if (moveDelta.sqrMagnitude > 0.0004f)
                {
                    Vector3 flat = new Vector3(moveDelta.x, 0f, moveDelta.z);
                    if (flat.sqrMagnitude > 0.0004f)
                    {
                        slot.Root.rotation = Quaternion.Slerp(slot.Root.rotation, Quaternion.LookRotation(flat.normalized, Vector3.up), 1f - Mathf.Exp(-18f * dt));
                    }
                }

                slot.BladeA.localRotation = Quaternion.Euler(0f, 16f + snipAngle, 0f);
                slot.BladeB.localRotation = Quaternion.Euler(0f, -16f - snipAngle, 0f);
                float bladeScale = (evo ? 1.32f : 1.0f) * AreaMultiplier;
                slot.Root.localScale = Vector3.one * bladeScale;
                Material mat = evo ? _shearsEvoMat : _shearsSilverMat;
                if (slot.RendA != null) slot.RendA.sharedMaterial = mat;
                if (slot.RendB != null) slot.RendB.sharedMaterial = mat;
            }

            _shearsTickTimer -= dt;
            if (_shearsTickTimer <= 0f)
            {
                _shearsTickTimer = (evo ? 0.19f : Mathf.Max(0.23f, 0.40f - (ShearsLevel - 1) * 0.035f)) * cdScale;
                float dmg = (evo ? 29f : 16f + (ShearsLevel - 1) * 5f) * DamageMultiplier * (awakened ? 1.3f : 1f);
                float hitR = 1.35f * AreaMultiplier;
                var wolves = EnemyManager.Instance.ActiveWolves;
                bool snippedAny = false;

                for (int s = 0; s < activeCount; s++)
                {
                    Vector3 sp = _shearsSlots[s].WorldPos;
                    sp.y = 0f;
                    for (int i = wolves.Count - 1; i >= 0; i--)
                    {
                        if (i >= wolves.Count) continue;
                        var w = wolves[i];
                        if (w == null || w.IsDead) continue;
                        Vector3 d = w.transform.position - sp;
                        d.y = 0f;
                        float lim = hitR + w.HitRadius;
                        if (d.sqrMagnitude <= lim * lim)
                        {
                            float finalDmg = ComputeFinalHitDamage(w, dmg, out bool isCrit);
                            if (evo) w.ApplyBleed(dmg * 0.85f, 3.2f);
                            w.ApplyDamage(finalDmg, d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward, 3.0f, true, isCrit, DamageSourceId.WeaponSilverShears);
                            TryProcChainLightning(w, finalDmg);
                            snippedAny = true;
                        }
                    }
                }

                if (snippedAny)
                {
                    if (FeelAndVfxManager.Instance != null && Random.value < 0.6f)
                    {
                        Color sc = evo ? Palette.AccentEvoGold : Palette.AccentMikiri;
                        FeelAndVfxManager.Instance.PlayDirectionalSparks(_shearsSlots[0].WorldPos, Vector3.zero, sc, 6, 0.85f, 0.85f);
                        if (evo) FeelAndVfxManager.Instance.PlayStarGlitter(_shearsSlots[0].WorldPos, Palette.RedHoodPrimary, 4, 0.45f, 0.85f);
                    }
                    if (SynthAudioManager.Instance != null && Random.value < 0.65f)
                    {
                        SynthAudioManager.Instance.PlayBladeSlash(_shearsSlots[0].WorldPos);
                    }
                }
            }
        }

        WolfEntity FindShearsTarget(Vector3 origin, float maxRange, int slotIndex)
        {
            var wolves = EnemyManager.Instance.ActiveWolves;
            if (wolves.Count == 0) return null;
            float maxSq = maxRange * maxRange;
            WolfEntity best = null;
            float bestScore = -1f;

            for (int i = 0; i < wolves.Count; i++)
            {
                var w = wolves[i];
                if (w == null || w.IsDead) continue;
                Vector3 d = w.transform.position - origin;
                d.y = 0f;
                float sq = d.sqrMagnitude;
                if (sq > maxSq) continue;

                bool takenByEarlier = false;
                for (int s = 0; s < slotIndex && s < _shearsSlots.Count; s++)
                {
                    if (_shearsSlots[s].Target == w) { takenByEarlier = true; break; }
                }

                float score = w.CurrentHp + (w.IsEliteOrBoss ? 150f : 0f) - Mathf.Sqrt(sq) * 6f - (takenByEarlier ? 110f : 0f);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = w;
                }
            }
            return best;
        }

        void FireBerryTraps(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            Vector3 back = _player != null && _player.Velocity.sqrMagnitude > 0.2f
                ? -_player.Velocity.normalized
                : -(_player != null ? _player.FacingDirection : Vector3.forward);
            back.y = 0f;
            if (back.sqrMagnitude < 0.01f) back = -Vector3.forward;
            back.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, back);

            int traps = (evo ? 2 : (TrapLevel >= 4 ? 2 : 1)) + Mathf.Min(2, BonusProjectiles);
            float triggerR = (evo ? 1.85f : 1.45f + (TrapLevel - 1) * 0.12f) * AreaMultiplier;
            float blastDmg = (evo ? 74f : 38f + (TrapLevel - 1) * 11f) * DamageMultiplier * (awakened ? 1.3f : 1f);
            float maxArena = (_player != null ? _player.ArenaRadius : 28f) - 1.0f;

            for (int i = 0; i < traps; i++)
            {
                float lateral = (i - (traps - 1) * 0.5f) * 2.55f;
                Vector3 pos = origin + back * (1.85f + (i % 2) * 0.65f) + side * lateral;
                pos.y = 0f;
                if (pos.sqrMagnitude > maxArena * maxArena) pos = pos.normalized * maxArena;

                var zone = _zonePool.Get();
                zone.SetupBerryTrap(pos, triggerR, blastDmg, evo, z => _zonePool.Release(z));
            }
        }

        void FireFlamePillars(bool awakened, bool evo)
        {
            Vector3 origin = transform.position;
            int pillars = (evo ? 3 : (PillarLevel >= 4 ? 2 : 1)) + BonusProjectiles;
            float blastR = (evo ? 3.5f : 2.35f + (PillarLevel - 1) * 0.25f) * AreaMultiplier;
            float dmg = (evo ? 76f : 38f + (PillarLevel - 1) * 11f) * DamageMultiplier * (awakened ? 1.3f : 1f);

            var wolves = EnemyManager.Instance.ActiveWolves;
            for (int p = 0; p < pillars; p++)
            {
                WolfEntity target = FindPriorityPillarTarget(origin, 17f, p);
                Vector3 strikePos;
                if (target != null)
                {
                    strikePos = target.transform.position;
                }
                else
                {
                    float ang = (p * (360f / pillars) + Random.Range(-25f, 25f)) * Mathf.Deg2Rad;
                    strikePos = origin + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * Random.Range(3.8f, 7.5f);
                }
                strikePos.y = 0f;

                ApplyExplosionDamageAndDebuffs(strikePos, blastR, dmg, 11f * KnockbackMultiplier, DamageSourceId.WeaponFlamePillar);
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.PlayFlamePillarStrike(strikePos, blastR, evo);
                }
                if (SynthAudioManager.Instance != null)
                {
                    if (evo) SynthAudioManager.Instance.PlayLightning(strikePos);
                    SynthAudioManager.Instance.PlayExplosion(strikePos);
                }

                if (evo)
                {
                    float stunRSq = (blastR + 0.8f) * (blastR + 0.8f);
                    for (int i = 0; i < wolves.Count; i++)
                    {
                        var w = wolves[i];
                        if (w == null || w.IsDead) continue;
                        Vector3 d = w.transform.position - strikePos;
                        d.y = 0f;
                        if (d.sqrMagnitude <= stunRSq) w.ApplyStun(0.85f);
                    }

                    int chained = 0;
                    float chainRSq = 6.2f * 6.2f;
                    for (int i = wolves.Count - 1; i >= 0 && chained < 4; i--)
                    {
                        if (i >= wolves.Count) continue;
                        var w = wolves[i];
                        if (w == null || w.IsDead || w == target) continue;
                        Vector3 d = w.transform.position - strikePos;
                        d.y = 0f;
                        if (d.sqrMagnitude > 0.25f && d.sqrMagnitude <= chainRSq)
                        {
                            if (FeelAndVfxManager.Instance != null)
                            {
                                FeelAndVfxManager.Instance.PlayChainLightningArc(strikePos, w.transform.position, Palette.AccentEvoGold);
                            }
                            w.ApplyStun(0.45f);
                            float arcDmg = ComputeFinalHitDamage(w, dmg * 0.52f, out bool arcCrit);
                            w.ApplyDamage(arcDmg, d.normalized, 4.5f, true, arcCrit, DamageSourceId.WeaponFlamePillar);
                            chained++;
                        }
                    }
                    if (chained > 0 && SynthAudioManager.Instance != null)
                    {
                        SynthAudioManager.Instance.PlayLightning(strikePos);
                    }
                }
            }
        }

        WolfEntity FindPriorityPillarTarget(Vector3 origin, float maxRange, int strikeIndex)
        {
            var wolves = EnemyManager.Instance.ActiveWolves;
            if (wolves.Count == 0) return null;
            float maxSq = maxRange * maxRange;
            WolfEntity best = null;
            float bestScore = -1f;

            for (int i = 0; i < wolves.Count; i++)
            {
                var w = wolves[i];
                if (w == null || w.IsDead) continue;
                Vector3 d = w.transform.position - origin;
                d.y = 0f;
                float sq = d.sqrMagnitude;
                if (sq > maxSq) continue;

                float dist = Mathf.Sqrt(sq);
                float jitter = ((i * 37 + strikeIndex * 73) % 19) * 3.5f;
                float score = w.CurrentHp * 0.45f + dist * 4.2f + (w.IsEliteOrBoss ? 140f : 0f) + jitter;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = w;
                }
            }
            return best;
        }

        void DamageInRadiusNoRecurse(Vector3 origin, float radius, float dmg, float kb, DamageSourceId source = DamageSourceId.RelicsAndEnv)
        {
            if (EnemyManager.Instance == null) return;
            var wolves = EnemyManager.Instance.ActiveWolves;
            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                if (w == null || w.IsDead) continue;
                Vector3 delta = w.transform.position - origin;
                delta.y = 0f;
                if (delta.sqrMagnitude <= (radius + w.HitRadius) * (radius + w.HitRadius))
                {
                    Vector3 pushDir = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector3.forward;
                    w.ApplyDamage(dmg, pushDir, kb, true, false, source);
                }
            }
        }

        void UpdateFairyBootsTrail(float dt)
        {
            Vector3 cur = transform.position;
            cur.y = 0f;
            if (!_fairyBootPosInit)
            {
                _lastFairyBootPos = cur;
                _fairyBootPosInit = true;
                return;
            }
            float d = Vector3.Distance(cur, _lastFairyBootPos);
            _lastFairyBootPos = cur;
            _fairyBootDistAccum += d;
            if (_fairyBootDistAccum >= 2.65f)
            {
                _fairyBootDistAccum = 0f;
                Vector3 back = _player != null && _player.Velocity.sqrMagnitude > 0.1f
                    ? -_player.Velocity.normalized
                    : -transform.forward;
                Vector3 vortexPos = cur + back * 1.15f;
                float r = 2.6f * AreaMultiplier;
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.PlayVortexBurst(vortexPos, r * 1.1f, Palette.AccentHeal, Palette.AccentWind, 0.38f);
                    FeelAndVfxManager.Instance.PlayTurbulentRibbonSwirl(vortexPos + Vector3.up * 0.45f, Palette.AccentHeal, Palette.AccentWind, 5, r * 0.45f, 0.9f, 1.95f);
                }
                DamageInRadiusNoRecurse(vortexPos, r, 34f * DamageMultiplier, 7.5f * KnockbackMultiplier);
            }
        }

        public void TriggerGrannyJamNova(Vector3 center)
        {
            float r = 5.2f * AreaMultiplier;
            TriggerAreaBurst(center, r, 96f * DamageMultiplier, Palette.RedHoodPrimary, 14f * KnockbackMultiplier, DamageSourceId.RelicsAndEnv, true);
        }

        public void FireAuroraFrostLances(Vector3 origin)
        {
            const int count = 8;
            float dmg = 54f * DamageMultiplier;
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * (360f / count), 0f) * Vector3.forward;
                var proj = _projPool.Get();
                proj.SetupLinear(ProjectileMode.SilverDagger, origin + dir * 0.7f, dir, 22f, dmg, 7f, 0.78f * AreaMultiplier, 1.4f, 0, true, ReleaseProj, 5);
            }
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayFrostNovaEruption(origin, 2.8f);
            }
        }

        public void TriggerFrostHeartShatter(Vector3 pos)
        {
            float r = 2.9f * AreaMultiplier;
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayShockwaveRing(pos, 0.5f, r * 1.95f, Palette.FrostCrystal, Palette.VfxCoreWhite, 0.22f);
                FeelAndVfxManager.Instance.PlayDirectionalSparks(pos + Vector3.up * 0.5f, Vector3.zero, Palette.FrostCrystal, 10, 1.1f, 0.95f, 2.15f);
            }
            DamageInRadiusNoRecurse(pos, r, 38f * DamageMultiplier, 6f);
        }

        public void TriggerBloodChaliceFinale(Vector3 center)
        {
            float r = 6.6f * AreaMultiplier;
            TriggerAreaBurst(center, r, 145f * DamageMultiplier, Palette.RuinsEclipse, 18f * KnockbackMultiplier, DamageSourceId.RelicsAndEnv, true);
        }

        public void TriggerCursedBloodBurst(Vector3 pos)
        {
            if (_cursedBurstCooldown > 0f) return;
            _cursedBurstCooldown = 0.14f;
            float r = 3.1f * AreaMultiplier;
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayShockwaveRing(pos, 0.5f, r * 1.9f, Palette.AccentDanger, Palette.RuinsEclipse, 0.22f);
                FeelAndVfxManager.Instance.PlayDirectionalSparks(pos + Vector3.up * 0.55f, Vector3.zero, Palette.AccentDanger, 10, 1.15f, 1.0f, 2.15f);
            }
            if (EnemyManager.Instance == null) return;
            var wolves = EnemyManager.Instance.ActiveWolves;
            float dmg = 48f * DamageMultiplier;
            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                if (w == null || w.IsDead) continue;
                Vector3 d = w.transform.position - pos;
                d.y = 0f;
                if (d.sqrMagnitude <= (r + w.HitRadius) * (r + w.HitRadius))
                {
                    w.ApplyBleed(16f * DamageMultiplier, 3.0f);
                    w.ApplyDamage(dmg, d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward, 5.5f);
                }
            }
        }

        void DamageInRadius(Vector3 origin, float radius, float dmg, float kb, DamageSourceId source = DamageSourceId.RelicsAndEnv)
        {
            var wolves = EnemyManager.Instance.ActiveWolves;
            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                Vector3 delta = w.transform.position - origin;
                delta.y = 0f;
                if (delta.sqrMagnitude <= (radius + w.HitRadius) * (radius + w.HitRadius))
                {
                    Vector3 pushDir = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector3.forward;
                    float finalDmg = ComputeFinalHitDamage(w, dmg, out bool isCrit);
                    w.ApplyDamage(finalDmg, pushDir, kb, true, isCrit, source);
                    TryProcChainLightning(w, finalDmg);
                }
            }
        }

        Vector3 GetAimDirection(Vector3 origin)
        {
            Vector3 aim = _player != null ? _player.FacingDirection : transform.forward;
            WolfEntity nearest = FindNearestWolf(origin, 13f);
            if (nearest != null)
            {
                Vector3 toWolf = nearest.transform.position - origin;
                toWolf.y = 0f;
                if (toWolf.sqrMagnitude > 0.01f) aim = toWolf.normalized;
            }
            return aim;
        }

        WolfEntity FindNearestWolf(Vector3 origin, float maxRange)
        {
            WolfEntity best = null;
            float bestSq = maxRange * maxRange;
            var wolves = EnemyManager.Instance.ActiveWolves;
            for (int i = 0; i < wolves.Count; i++)
            {
                float sq = (wolves[i].transform.position - origin).sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = wolves[i];
                }
            }
            return best;
        }

        void SpawnHazardZone(Vector3 pos, float radius, float tickDmg, float duration, bool hellfire)
        {
            var zone = _zonePool.Get();
            zone.Setup(pos, radius, tickDmg, 0.4f, duration, hellfire, z => _zonePool.Release(z));
        }

        void ReleaseProj(ProjectileEntity proj) => _projPool.Release(proj);

        void SpawnVfx(Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 startScale, Vector3 endScale, float spinDegPerSec, float life)
        {
            var fx = _vfxPool.Get();
            fx.Play(mesh, mat, pos, rot, startScale, endScale, spinDegPerSec, life, ReleaseVfx);
        }

        void ReleaseVfx(VfxMeshEffect fx) => _vfxPool.Release(fx);
    }
}
