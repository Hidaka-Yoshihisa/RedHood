using System;
using System.Collections;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Rendering.Universal;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Pooled VFX & Feel manager providing HDR spark bursts, unscaled confetti, world-space damage/crit text,
    /// HDR chain-lightning arcs, true 3D SkinnedMesh (BakeMesh) Mikiri & Shura Awakening ghost clones,
    /// pooled dynamic point-light flashes, ground scorch decals, URP Chromatic Aberration & Bloom impact spikes,
    /// Cinemachine impulses/FOV punches, and dynamic crowd-visibility opacity scaling.
    /// </summary>
    public class FeelAndVfxManager : MonoBehaviour
    {
        public static FeelAndVfxManager Instance { get; private set; }
        private const string ReducedVfxPrefsKey = "rh_vfx_reduced";

        [Header("Tunables")]
        public float ImpulseStrengthMikiri = 0.62f;
        public float ImpulseStrengthHit = 0.32f;
        public float ImpulseStrengthPunch = 0.068f;

        public bool ReducedVfx { get; private set; }
        public event Action<bool> ReducedVfxChanged;

        /// <summary>
        /// Automatically softens dense overlapping attack VFX while keeping Red Hood & enemy telegraphs crisp.
        /// </summary>
        public float DynamicAttackVfxAlpha
        {
            get
            {
                float userScale = ReducedVfx ? 0.50f : 0.88f;
                int active = VfxMeshEffect.ActiveCount;
                float crowdScale = active > 6 ? Mathf.Lerp(1.0f, 0.42f, Mathf.Clamp01((active - 6f) / 18f)) : 1.0f;
                return userScale * crowdScale;
            }
        }

        private ObjectPool<ParticleSystem> _burstPool;
        private ObjectPool<ParticleSystem> _streakPool;
        private ObjectPool<ParticleSystem> _glitterPool;
        private ObjectPool<ParticleSystem> _smokePool;
        private ObjectPool<ParticleSystem> _turbulentFlamePool;
        private ObjectPool<ParticleSystem> _turbulentRibbonPool;
        private ObjectPool<TextMeshPro> _floatingTextPool;
        private ObjectPool<VfxMeshEffect> _vfxMeshPool;
        private ObjectPool<LineRenderer> _lightningPool;
        private ObjectPool<Light> _flashLightPool;

        private Material _particleMat;
        private Material _starGlitterMat;
        private Material _streakMat;
        private Material _smokeMat;
        private Material _lightningMat;
        private Material _ringFxMat;
        private Material _vortexFxMat;
        private Material _slashFxMat;
        private Material _magicCircleFxMat;
        private Material _awakeMagicCircleMat;
        private Material _crownFxMat;
        private Material _fireballDomeMat;
        private Material _flameColumnMat;
        private Material _crystalSpikeMat;
        private Material _distortSlashMat;
        private Material _distortRingMat;
        private Material _afterimageFxMat;
        private Material _ghost3dFxMat;
        private Material _scorchFxMat;
        private Material _landingFxMat;

        private Transform _awakeningCircleVisual;

        // Ring buffer of reusable native Mesh objects for zero-GC 3D SkinnedMesh ghost baking
        private Mesh[] _bakedGhostMeshes;
        private int _bakedGhostCursor;

        private CinemachineImpulseSource _impulseSource;
        private ParticleSystem _ambientMotes;
        private ParticleSystem _awakeningEmbers;
        private RedHoodController _cachedPlayer;
        private SkinnedMeshRenderer _cachedPlayerSmr;

        // Runtime URP post-processing overrides (cloned VolumeProfile so disk asset stays clean)
        private Bloom _bloom;
        private ChromaticAberration _chromatic;
        private float _baseBloomIntensity = 0.46f;
        private float _postFxTimer;
        private float _postFxDuration = 0.22f;
        private float _caPeak;
        private float _bloomSpikePeak;

        private float _lastCritPopupTime = -10f;
        private float _lastDamagePopupTime = -10f;
        private float _lastDeathPopTime = -10f;
        private float _lastLightFlashTime = -10f;
        private float _lastScorchTime = -10f;
        private float _awakeAfterimageTimer;

        public int ActiveParticleSystemCount { get; private set; }
        public int LightningPoolCreatedCount { get; private set; }
        public int FlashLightPoolCreatedCount { get; private set; }
        public int FlashLightTriggerCount { get; private set; }
        public int BakedGhostTriggerCount { get; private set; }
        public int ScorchTriggerCount { get; private set; }
        public int MagicCircleTriggerCount { get; private set; }
        public int DistortionTriggerCount { get; private set; }
        public int ImpactCrownTriggerCount { get; private set; }
        public int StarGlitterTriggerCount { get; private set; }
        public int DirectionalStreakTriggerCount { get; private set; }
        public float CurrentChromaticAberration => _chromatic != null ? _chromatic.intensity.value : 0f;
        public float CurrentBloomIntensity => _bloom != null ? _bloom.intensity.value : 0f;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ReducedVfx = GameSettings.ReducedVfx;

            var activeUrp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (activeUrp != null)
            {
                activeUrp.supportsHDR = true;
                activeUrp.supportsCameraOpaqueTexture = true;
            }

            _impulseSource = GetComponent<CinemachineImpulseSource>();
            if (_impulseSource == null) _impulseSource = gameObject.AddComponent<CinemachineImpulseSource>();

            _particleMat = ToonMaterialFactory.CreateParticleMaterial(ProceduralVfxMeshes.GetSparkSpriteTexture(), 1.90f, true);
            _starGlitterMat = ToonMaterialFactory.CreateParticleMaterial(ProceduralVfxMeshes.GetFantasyStarTexture(), 2.20f, true);
            _streakMat = ToonMaterialFactory.CreateParticleMaterial(ProceduralVfxMeshes.GetStreakTexture(), 2.30f, true);
            _smokeMat = ToonMaterialFactory.CreateParticleMaterial(ProceduralVfxMeshes.GetSoftSmokeTexture(), 1.0f, false);
            _lightningMat = ToonMaterialFactory.CreateParticleMaterial(ProceduralVfxMeshes.GetStreakTexture(), 2.45f, true);

            _ringFxMat = ToonMaterialFactory.CreateVfx(Palette.AccentMikiri, Palette.VfxCoreWhite, 1, 5.5f, 0.94f, 2.85f, true);
            _vortexFxMat = ToonMaterialFactory.CreateVfx(Palette.AccentAura, Palette.VfxCoreWhite, 2, 6.5f, 0.90f, 2.90f, true);
            _slashFxMat = ToonMaterialFactory.CreateVfx(Palette.AccentDanger, Palette.VfxCoreWhite, 0, 7.5f, 0.96f, 3.10f, true);
            _magicCircleFxMat = ToonMaterialFactory.CreateVfx(Palette.AccentEvoGold, Palette.VfxCoreWhite, 8, 2.4f, 0.78f, 2.05f, true);
            _awakeMagicCircleMat = ToonMaterialFactory.CreateVfx(Palette.RedHoodPrimary, Palette.AccentEvoGold, 13, 3.6f, 0.62f, 1.90f, true);
            _crownFxMat = ToonMaterialFactory.CreateVfx(Palette.AccentAura, Palette.VfxCoreWhite, 9, 5.2f, 0.78f, 2.15f, true);
            _fireballDomeMat = ToonMaterialFactory.CreateVfx(Palette.RedHoodPrimary, Palette.AccentEvoGold, 10, 4.2f, 0.95f, 3.10f, false);
            _flameColumnMat = ToonMaterialFactory.CreateVfx(Palette.AccentDanger, Palette.AccentEvoGold, 2, 8.2f, 0.88f, 2.55f, true);
            _crystalSpikeMat = ToonMaterialFactory.CreateVfx(Palette.FrostCrystal, Palette.VfxCoreWhite, 15, 3.0f, 0.92f, 2.45f, true);
            _distortSlashMat = ToonMaterialFactory.CreateDistortion(Palette.AccentMikiri, Palette.VfxCoreWhite, 0, 0.048f, 4.8f, 0.90f);
            _distortRingMat = ToonMaterialFactory.CreateDistortion(Palette.AccentMikiri, Palette.VfxCoreWhite, 1, 0.044f, 4.2f, 0.88f);
            _afterimageFxMat = ToonMaterialFactory.CreateVfx(Palette.AccentMikiri, Palette.VfxCoreWhite, 1, 4.0f, 0.68f, 2.45f, true);
            _ghost3dFxMat = ToonMaterialFactory.CreateVfx(Palette.AccentMikiri, Palette.VfxCoreWhite, 6, 4.5f, 0.84f, 2.85f, true);
            _scorchFxMat = ToonMaterialFactory.CreateVfx(Palette.Shadow, Palette.AccentHellfire, 7, 2.2f, 0.68f, 2.35f, false);
            _landingFxMat = ToonMaterialFactory.CreateVfx(Palette.RedHoodPrimary, Palette.VfxCoreWhite, 14, 3.2f, 0.72f, 2.05f, true);

            _bakedGhostMeshes = new Mesh[10];
            for (int i = 0; i < _bakedGhostMeshes.Length; i++)
            {
                _bakedGhostMeshes[i] = new Mesh { name = $"PooledRedHoodGhost_{i}" };
                _bakedGhostMeshes[i].MarkDynamic();
            }

            _burstPool = new ObjectPool<ParticleSystem>(
                createFunc: CreatePooledBurst,
                actionOnGet: ps => ps.gameObject.SetActive(true),
                actionOnRelease: ps =>
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.gameObject.SetActive(false);
                },
                actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                collectionCheck: false,
                defaultCapacity: 24,
                maxSize: 64
            );

            _streakPool = new ObjectPool<ParticleSystem>(
                createFunc: CreatePooledStreak,
                actionOnGet: ps => ps.gameObject.SetActive(true),
                actionOnRelease: ps =>
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.gameObject.SetActive(false);
                },
                actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                collectionCheck: false,
                defaultCapacity: 18,
                maxSize: 56
            );

            _glitterPool = new ObjectPool<ParticleSystem>(
                createFunc: CreatePooledGlitter,
                actionOnGet: ps => ps.gameObject.SetActive(true),
                actionOnRelease: ps =>
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.gameObject.SetActive(false);
                },
                actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                collectionCheck: false,
                defaultCapacity: 18,
                maxSize: 56
            );

            _smokePool = new ObjectPool<ParticleSystem>(
                createFunc: CreatePooledSmoke,
                actionOnGet: ps => ps.gameObject.SetActive(true),
                actionOnRelease: ps =>
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.gameObject.SetActive(false);
                },
                actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                collectionCheck: false,
                defaultCapacity: 12,
                maxSize: 36
            );

            _turbulentFlamePool = new ObjectPool<ParticleSystem>(
                createFunc: CreatePooledTurbulentFlame,
                actionOnGet: ps => ps.gameObject.SetActive(true),
                actionOnRelease: ps =>
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.gameObject.SetActive(false);
                },
                actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                collectionCheck: false,
                defaultCapacity: 18,
                maxSize: 56
            );

            _turbulentRibbonPool = new ObjectPool<ParticleSystem>(
                createFunc: CreatePooledTurbulentRibbon,
                actionOnGet: ps => ps.gameObject.SetActive(true),
                actionOnRelease: ps =>
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.gameObject.SetActive(false);
                },
                actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                collectionCheck: false,
                defaultCapacity: 14,
                maxSize: 44
            );

            _floatingTextPool = new ObjectPool<TextMeshPro>(
                createFunc: CreatePooledText,
                actionOnGet: t => t.gameObject.SetActive(true),
                actionOnRelease: t => t.gameObject.SetActive(false),
                actionOnDestroy: t => { if (t != null) Destroy(t.gameObject); },
                collectionCheck: false,
                defaultCapacity: 28,
                maxSize: 72
            );

            _vfxMeshPool = new ObjectPool<VfxMeshEffect>(
                createFunc: () =>
                {
                    var go = new GameObject("FeelVfxMesh");
                    go.transform.SetParent(transform, false);
                    return go.AddComponent<VfxMeshEffect>();
                },
                actionOnGet: fx => fx.gameObject.SetActive(true),
                actionOnRelease: fx => fx.gameObject.SetActive(false),
                actionOnDestroy: fx => { if (fx != null) Destroy(fx.gameObject); },
                collectionCheck: false,
                defaultCapacity: 32,
                maxSize: 120
            );

            _lightningPool = new ObjectPool<LineRenderer>(
                createFunc: CreatePooledLightning,
                actionOnGet: lr => lr.gameObject.SetActive(true),
                actionOnRelease: lr => lr.gameObject.SetActive(false),
                actionOnDestroy: lr => { if (lr != null) Destroy(lr.gameObject); },
                collectionCheck: false,
                defaultCapacity: 8,
                maxSize: 28
            );

            _flashLightPool = new ObjectPool<Light>(
                createFunc: CreatePooledFlashLight,
                actionOnGet: l => l.gameObject.SetActive(true),
                actionOnRelease: l =>
                {
                    l.intensity = 0f;
                    l.gameObject.SetActive(false);
                },
                actionOnDestroy: l => { if (l != null) Destroy(l.gameObject); },
                collectionCheck: false,
                defaultCapacity: 6,
                maxSize: 16
            );

            CreateAmbientMotes();
            CreateAwakeningEmbers();
            CreateAwakeningMagicCircle();
        }

        void Start()
        {
            BindRuntimeVolumeOverrides();
        }

        void OnDestroy()
        {
            if (_bakedGhostMeshes != null)
            {
                for (int i = 0; i < _bakedGhostMeshes.Length; i++)
                {
                    if (_bakedGhostMeshes[i] != null) Destroy(_bakedGhostMeshes[i]);
                }
            }
            if (Instance == this) Instance = null;
        }

        void BindRuntimeVolumeOverrides()
        {
            var vol = FindAnyObjectByType<UnityEngine.Rendering.Volume>();
            if (vol == null) return;

            // Accessing vol.profile instantiates a runtime clone so Editor assets are never dirtied
            UnityEngine.Rendering.VolumeProfile runtimeProfile = vol.profile;
            if (runtimeProfile == null) return;

            if (runtimeProfile.TryGet(out _bloom) && _bloom != null)
            {
                _bloom.intensity.overrideState = true;
                _baseBloomIntensity = _bloom.intensity.value;
            }

            if (!runtimeProfile.TryGet(out _chromatic) || _chromatic == null)
            {
                _chromatic = runtimeProfile.Add<ChromaticAberration>(true);
            }
            _chromatic.active = true;
            _chromatic.intensity.overrideState = true;
            _chromatic.intensity.value = 0f;
        }

        void Update()
        {
            var loop = GameLoop.Instance;
            bool playingAwakened = loop != null && loop.State == RunState.Playing && loop.IsAwakened;

            if (_awakeningEmbers != null)
            {
                var em = _awakeningEmbers.emission;
                if (playingAwakened)
                {
                    EnsurePlayerCached();
                    if (_cachedPlayer != null)
                    {
                        _awakeningEmbers.transform.position = _cachedPlayer.transform.position + Vector3.up * 0.25f;
                        if (!em.enabled) em.enabled = true;
                        em.rateOverTime = ReducedVfx ? 16f : 36f;
                        if (!_awakeningEmbers.isPlaying) _awakeningEmbers.Play();

                        if (_awakeningCircleVisual != null)
                        {
                            if (!_awakeningCircleVisual.gameObject.activeSelf) _awakeningCircleVisual.gameObject.SetActive(true);
                            float beat = SynthAudioManager.Instance != null ? SynthAudioManager.Instance.BeatPulse * 0.14f : 0f;
                            float r = 2.45f + Mathf.Sin(Time.time * 6f) * 0.08f + beat;
                            _awakeningCircleVisual.position = _cachedPlayer.transform.position + Vector3.up * 0.045f;
                            _awakeningCircleVisual.localScale = new Vector3(r, 1f, r);
                            _awakeningCircleVisual.Rotate(Vector3.up, 78f * Time.deltaTime, Space.Self);
                        }

                        _awakeAfterimageTimer -= Time.deltaTime;
                        if (_awakeAfterimageTimer <= 0f && _cachedPlayer.Velocity.sqrMagnitude > 4.0f)
                        {
                            _awakeAfterimageTimer = ReducedVfx ? 0.16f : 0.09f;
                            PlayAfterimage(
                                _cachedPlayer.transform.position,
                                _cachedPlayer.transform.rotation,
                                Palette.RedHoodPrimary,
                                Palette.AccentAura,
                                0.25f);
                        }
                    }
                }
                else
                {
                    if (em.enabled) em.enabled = false;
                    if (_awakeningCircleVisual != null && _awakeningCircleVisual.gameObject.activeSelf)
                    {
                        _awakeningCircleVisual.gameObject.SetActive(false);
                    }
                    _awakeAfterimageTimer = 0f;
                }
            }

            UpdatePostProcessSpikesAndBeat(playingAwakened);
        }

        void UpdatePostProcessSpikesAndBeat(bool playingAwakened)
        {
            if (_bloom == null && _chromatic == null) return;

            float beatGlow = 0f;
            if (SynthAudioManager.Instance != null)
            {
                float bp = SynthAudioManager.Instance.BeatPulse;
                beatGlow = playingAwakened ? (bp * 0.22f) : (bp * 0.05f);
            }

            float spikeFactor = 0f;
            if (_postFxTimer > 0f)
            {
                _postFxTimer -= Time.unscaledDeltaTime;
                float u = 1f - Mathf.Clamp01(_postFxTimer / Mathf.Max(0.05f, _postFxDuration));
                spikeFactor = (1f - u) * (1f - u);
                if (_postFxTimer <= 0f)
                {
                    _postFxTimer = 0f;
                    _caPeak = 0f;
                    _bloomSpikePeak = 0f;
                }
            }

            float reducedScale = ReducedVfx ? 0.45f : 1.0f;
            if (_chromatic != null)
            {
                _chromatic.intensity.value = Mathf.Clamp(_caPeak * spikeFactor * reducedScale, 0f, 0.52f);
            }
            if (_bloom != null)
            {
                _bloom.intensity.value = Mathf.Min(1.02f, _baseBloomIntensity + (beatGlow + _bloomSpikePeak * spikeFactor) * reducedScale);
            }
        }

        public void TriggerImpactPostFx(float chromaticPeak = 0.58f, float bloomBoost = 0.72f, float fovDelta = -3.6f, float duration = 0.22f)
        {
            if (_chromatic == null && _bloom == null) BindRuntimeVolumeOverrides();

            bool shakeOn = GameSettings.ScreenShakeEnabled;
            _postFxDuration = Mathf.Max(0.08f, duration);
            _postFxTimer = Mathf.Max(_postFxTimer, _postFxDuration);
            _caPeak = Mathf.Max(_caPeak, shakeOn ? chromaticPeak : chromaticPeak * 0.5f);
            _bloomSpikePeak = Mathf.Max(_bloomSpikePeak, bloomBoost);

            if (shakeOn && CameraRigController.Instance != null && Mathf.Abs(fovDelta) > 0.05f)
            {
                float scaledFov = ReducedVfx ? fovDelta * 0.5f : fovDelta;
                CameraRigController.Instance.TriggerFovPunch(scaledFov, duration);
            }
        }

        void EnsurePlayerCached()
        {
            if (_cachedPlayer == null)
            {
                _cachedPlayer = FindAnyObjectByType<RedHoodController>();
                _cachedPlayerSmr = null;
            }
            if (_cachedPlayer != null && _cachedPlayerSmr == null)
            {
                _cachedPlayerSmr = _cachedPlayer.GetComponentInChildren<SkinnedMeshRenderer>();
            }
        }

        public void SetReducedVfx(bool reduced)
        {
            if (ReducedVfx == reduced) return;
            ReducedVfx = reduced;
            PlayerPrefs.SetInt(ReducedVfxPrefsKey, reduced ? 1 : 0);
            PlayerPrefs.Save();
            ReducedVfxChanged?.Invoke(ReducedVfx);
        }

        public void ToggleReducedVfx()
        {
            SetReducedVfx(!ReducedVfx);
        }

        ParticleSystem CreatePooledBurst()
        {
            ActiveParticleSystemCount++;
            var go = new GameObject("PooledVfxBurst");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.useUnscaledTime = true;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.30f, 0.54f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 5.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
            main.gravityModifier = 0.42f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = Palette.AccentXP;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _particleMat;
            return ps;
        }

        ParticleSystem CreatePooledStreak()
        {
            ActiveParticleSystemCount++;
            var go = new GameObject("PooledVfxStreaks");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.useUnscaledTime = true;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(7.5f, 15.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.13f, 0.26f);
            main.gravityModifier = 0.14f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = Palette.AccentEvoGold;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 36f;
            shape.radius = 0.20f;

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = true;
            limitVel.separateAxes = false;
            limitVel.limit = 1.6f;
            limitVel.dampen = 0.22f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 0.45f),
                    new GradientColorKey(new Color(1f, 0.85f, 0.55f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.92f, 0.5f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2.45f;
            renderer.velocityScale = 0.065f;
            renderer.sharedMaterial = _streakMat;
            return ps;
        }

        ParticleSystem CreatePooledGlitter()
        {
            ActiveParticleSystemCount++;
            var go = new GameObject("PooledStarGlitter");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.useUnscaledTime = true;
            main.duration = 0.85f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.78f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 3.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.46f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.26f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = Palette.AccentEvoGold;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.55f;

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = true;
            limitVel.separateAxes = false;
            limitVel.limit = 0.9f;
            limitVel.dampen = 0.18f;

            var rol = ps.rotationOverLifetime;
            rol.enabled = true;
            rol.separateAxes = false;
            rol.z = 2.4f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            var twinkle = new AnimationCurve(
                new Keyframe(0f, 0.15f),
                new Keyframe(0.20f, 1.05f),
                new Keyframe(0.50f, 0.62f),
                new Keyframe(0.75f, 0.96f),
                new Keyframe(1f, 0f));
            sol.size = new ParticleSystem.MinMaxCurve(1f, twinkle);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _starGlitterMat;
            return ps;
        }

        ParticleSystem CreatePooledSmoke()
        {
            ActiveParticleSystemCount++;
            var go = new GameObject("PooledImpactSmoke");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.useUnscaledTime = true;
            main.duration = 0.65f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.56f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.42f, 0.80f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.14f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.45f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = true;
            limitVel.separateAxes = false;
            limitVel.limit = 0.55f;
            limitVel.dampen = 0.28f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.55f, 1f, 1.35f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.85f, 0.2f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _smokeMat;
            return ps;
        }

        /// <summary>
        /// Buoyant rising fire & ember plume with 3D turbulence (ParticleSystem.noise) and swelling-to-zero flame curve.
        /// </summary>
        ParticleSystem CreatePooledTurbulentFlame()
        {
            ActiveParticleSystemCount++;
            var go = new GameObject("PooledTurbulentFlame");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.useUnscaledTime = true;
            main.duration = 0.75f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.62f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.54f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.52f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.65f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.separateAxes = false;
            noise.strength = 1.65f;
            noise.frequency = 0.85f;
            noise.scrollSpeed = 1.45f;
            noise.damping = true;
            noise.octaveCount = 2;
            noise.quality = ParticleSystemNoiseQuality.Medium;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            var flameSize = new AnimationCurve(
                new Keyframe(0f, 0.42f),
                new Keyframe(0.22f, 1.08f),
                new Keyframe(0.65f, 0.72f),
                new Keyframe(1f, 0f));
            sol.size = new ParticleSystem.MinMaxCurve(1f, flameSize);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(Palette.VfxCoreWhite, 0f),
                    new GradientColorKey(Color.white, 0.35f),
                    new GradientColorKey(Palette.RedHoodPrimary, 0.82f),
                    new GradientColorKey(Palette.Shadow, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.95f, 0.14f),
                    new GradientAlphaKey(0.75f, 0.58f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _particleMat;
            return ps;
        }

        /// <summary>
        /// Turbulent 3D swirling HDR sparks with smooth ribbon trails (inspired by advanced curl-turbulence particle workflows).
        /// </summary>
        ParticleSystem CreatePooledTurbulentRibbon()
        {
            ActiveParticleSystemCount++;
            var go = new GameObject("PooledTurbulentRibbon");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.useUnscaledTime = true;
            main.duration = 0.80f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.38f, 0.68f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.6f, 6.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.gravityModifier = -0.24f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.65f;

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = true;
            limitVel.separateAxes = false;
            limitVel.limit = 2.2f;
            limitVel.dampen = 0.18f;

            var noise = ps.noise;
            noise.enabled = true;
            noise.separateAxes = false;
            noise.strength = 2.45f;
            noise.frequency = 0.75f;
            noise.scrollSpeed = 1.85f;
            noise.damping = true;
            noise.octaveCount = 2;
            noise.quality = ParticleSystemNoiseQuality.Medium;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(Palette.VfxCoreWhite, 0f),
                    new GradientColorKey(Color.white, 0.45f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.95f, 0f),
                    new GradientAlphaKey(0.88f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var trails = ps.trails;
            trails.enabled = true;
            trails.mode = ParticleSystemTrailMode.PerParticle;
            trails.ratio = 0.65f;
            trails.lifetime = new ParticleSystem.MinMaxCurve(0.28f);
            trails.minVertexDistance = 0.09f;
            trails.worldSpace = true;
            trails.dieWithParticles = true;
            trails.sizeAffectsWidth = true;
            trails.inheritParticleColor = true;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _particleMat;
            renderer.trailMaterial = _streakMat;
            return ps;
        }

        LineRenderer CreatePooledLightning()
        {
            LightningPoolCreatedCount++;
            var go = new GameObject("PooledLightningArc");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = _lightningMat;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;
            lr.positionCount = 7;
            lr.startWidth = 0.24f;
            lr.endWidth = 0.12f;
            return lr;
        }

        Light CreatePooledFlashLight()
        {
            FlashLightPoolCreatedCount++;
            var go = new GameObject("PooledImpactLight");
            go.transform.SetParent(transform, false);
            var lt = go.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.shadows = LightShadows.None;
            lt.renderMode = LightRenderMode.ForcePixel;
            lt.range = 7.5f;
            lt.intensity = 0f;
            return lt;
        }

        TextMeshPro CreatePooledText()
        {
            var go = new GameObject("FloatingText");
            go.transform.SetParent(transform, false);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 4.6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Palette.UiText;
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = Palette.Outline;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            return tmp;
        }

        void CreateAmbientMotes()
        {
            var go = new GameObject("AmbientForestMotes");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 3.2f, 0f);
            _ambientMotes = go.AddComponent<ParticleSystem>();
            _ambientMotes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ambientMotes.main;
            main.loop = true;
            main.startLifetime = 6f;
            main.startSpeed = 0.38f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.20f);
            main.maxParticles = 28;
            main.startColor = new Color(Palette.SunDay.r * 1.45f, Palette.SunDay.g * 1.40f, Palette.SunDay.b * 1.25f, 0.48f);

            var emission = _ambientMotes.emission;
            emission.rateOverTime = 4.5f;

            var shape = _ambientMotes.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 3f, 36f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _starGlitterMat;
            _ambientMotes.Play();
        }

        void CreateAwakeningMagicCircle()
        {
            var go = new GameObject("ShuraAwakeningMagicCircle");
            go.transform.SetParent(transform, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = ProceduralVfxMeshes.GetSoftDisc();
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sharedMaterial = _awakeMagicCircleMat;
            go.SetActive(false);
            _awakeningCircleVisual = go.transform;
        }

        void CreateAwakeningEmbers()
        {
            var go = new GameObject("ShuraAwakeningEmbers");
            go.transform.SetParent(transform, false);
            _awakeningEmbers = go.AddComponent<ParticleSystem>();
            _awakeningEmbers.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _awakeningEmbers.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, 4.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.gravityModifier = -0.42f;
            main.maxParticles = 54;
            Color hdrCrimson = Palette.RedHoodPrimary * 1.85f;
            hdrCrimson.a = 0.95f;
            Color hdrAura = Palette.AccentAura * 2.15f;
            hdrAura.a = 0.95f;
            main.startColor = new ParticleSystem.MinMaxGradient(hdrCrimson, hdrAura);

            var emission = _awakeningEmbers.emission;
            emission.enabled = false;
            emission.rateOverTime = 32f;

            var shape = _awakeningEmbers.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.55f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var sol = _awakeningEmbers.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var noise = _awakeningEmbers.noise;
            noise.enabled = true;
            noise.separateAxes = false;
            noise.strength = 1.35f;
            noise.frequency = 0.85f;
            noise.scrollSpeed = 1.40f;
            noise.damping = true;
            noise.octaveCount = 2;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _starGlitterMat;
        }

        public void PlayTurbulentFirePlume(Vector3 pos, Color flameColor, Color coreColor, int count = 10, float radius = 0.7f, float speedScale = 1f, float sizeScale = 1f, float hdrBoost = 1.95f)
        {
            if (_turbulentFlamePool == null) return;
            int scaledCount = ReducedVfx ? Mathf.Max(3, Mathf.RoundToInt(count * 0.55f)) : count;
            var ps = _turbulentFlamePool.Get();
            ps.transform.position = pos;
            var shape = ps.shape;
            shape.radius = Mathf.Max(0.18f, radius);

            var main = ps.main;
            Color hdrFlame = new Color(flameColor.r * hdrBoost, flameColor.g * hdrBoost, flameColor.b * hdrBoost, 0.95f);
            Color hdrCore = new Color(coreColor.r * hdrBoost, coreColor.g * hdrBoost, coreColor.b * hdrBoost, 0.98f);
            main.startColor = new ParticleSystem.MinMaxGradient(hdrFlame, hdrCore);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f * speedScale, 3.8f * speedScale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.24f * sizeScale, 0.54f * sizeScale);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Emit(scaledCount);
            StartCoroutine(ReleasePoolParticleAfter(_turbulentFlamePool, ps, 0.72f));
        }

        public void PlayTurbulentRibbonSwirl(Vector3 pos, Color mainColor, Color accentColor, int count = 10, float radius = 0.75f, float speedScale = 1f, float hdrBoost = 2.15f)
        {
            if (_turbulentRibbonPool == null) return;
            int scaledCount = ReducedVfx ? Mathf.Max(3, Mathf.RoundToInt(count * 0.5f)) : count;
            var ps = _turbulentRibbonPool.Get();
            ps.transform.position = pos;
            var shape = ps.shape;
            shape.radius = Mathf.Max(0.20f, radius);

            var main = ps.main;
            Color hdrA = new Color(mainColor.r * hdrBoost, mainColor.g * hdrBoost, mainColor.b * hdrBoost, 1f);
            Color hdrB = new Color(accentColor.r * hdrBoost, accentColor.g * hdrBoost, accentColor.b * hdrBoost, 1f);
            main.startColor = new ParticleSystem.MinMaxGradient(hdrA, hdrB);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.6f * speedScale, 6.2f * speedScale);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Emit(scaledCount);
            StartCoroutine(ReleasePoolParticleAfter(_turbulentRibbonPool, ps, 0.78f));
        }

        /// <summary>
        /// True 3D Volumetric Voronoi Fireball Dome explosion (white-hot flash -> magma fissures + dark billowing toon smoke + turbulent embers, ZERO magic circle!).
        /// </summary>
        public void PlayFireballExplosion(Vector3 pos, float radius, Color fireColor, Color coreColor, bool isNova = false)
        {
            if (_vfxMeshPool == null) return;
            float r = Mathf.Max(1.1f, radius);
            float domeDur = isNova ? 0.44f : 0.34f;

            // Main 3D Voronoi Fireball Dome (Mode 10: white-hot core -> fiery cracks + dark billowing smoke lobes)
            var dome = _vfxMeshPool.Get();
            dome.Play(ProceduralVfxMeshes.GetFireballDomeMesh(), _fireballDomeMat,
                new Vector3(pos.x, 0.02f, pos.z),
                Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f),
                new Vector3(r * 0.28f, r * 0.24f, r * 0.28f),
                new Vector3(r * 1.08f, r * (isNova ? 1.04f : 0.92f), r * 1.08f),
                isNova ? 110f : 75f, domeDur, ReleaseVfxMesh, fireColor, coreColor, isNova);

            // Rapid inner white-gold ignition flash dome
            var innerFlash = _vfxMeshPool.Get();
            innerFlash.Play(ProceduralVfxMeshes.GetFireballDomeMesh(), _crownFxMat,
                new Vector3(pos.x, 0.02f, pos.z),
                Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f),
                new Vector3(r * 0.18f, r * 0.18f, r * 0.18f),
                new Vector3(r * 0.78f, r * 0.72f, r * 0.78f),
                -140f, 0.18f, ReleaseVfxMesh, coreColor, Palette.VfxCoreWhite, isNova);

            PlayImpactCrown(pos, r * 0.45f, r * 1.65f, Mathf.Clamp(r * 0.52f, 1.0f, 2.4f), fireColor, coreColor, 0.25f, isNova);
            PlayShockwaveRing(pos, r * 0.45f, r * 2.15f, fireColor, Palette.VfxCoreWhite, 0.26f, isNova);
            PlayDistortionWave(pos, r * 0.50f, r * 2.30f, 0.26f, fireColor);

            PlayTurbulentFirePlume(pos + Vector3.up * 0.16f, fireColor, coreColor, isNova ? 18 : 11, r * 0.48f, isNova ? 1.35f : 1.05f, isNova ? 1.30f : 1.05f, 2.25f);
            PlayDirectionalSparks(pos + Vector3.up * 0.45f, Vector3.zero, coreColor, isNova ? 18 : 12, isNova ? 1.35f : 1.15f, 1.05f, 2.30f);
            PlayImpactSmoke(pos, fireColor, isNova ? 10 : 6, r * 0.52f, Mathf.Clamp(r * 0.42f, 0.95f, 1.75f));
            if (isNova)
            {
                PlayTurbulentRibbonSwirl(pos + Vector3.up * 0.45f, Palette.AccentEvoGold, fireColor, 14, r * 0.55f, 1.35f, 2.35f);
            }
            PlayLightFlash(pos, fireColor, isNova ? 6.8f : 5.2f, r * 2.6f, 0.22f, isNova);
            PlayGroundScorch(pos, r * 0.88f, fireColor, 1.25f);
        }

        /// <summary>
        /// Wine bottle shatter: splashing burgundy droplets, glass shards, and instant purple/crimson flame ignition (no magic circle!).
        /// </summary>
        public void PlayWineBottleShatter(Vector3 pos, float zoneRadius, bool hellfire)
        {
            Color liquidCol = hellfire ? Palette.AccentHellfire : Palette.AccentWine;
            Color flameCol = hellfire ? Palette.VfxCoreWhite : Palette.AccentDanger;
            PlayImpactCrown(pos, 0.55f, zoneRadius * 1.45f, hellfire ? 1.35f : 1.05f, liquidCol, flameCol, 0.24f);
            PlayBurst(pos + Vector3.up * 0.25f, liquidCol, hellfire ? 14 : 10, 1.15f, 1.05f, 1.95f);
            PlayDirectionalSparks(pos + Vector3.up * 0.30f, Vector3.up, Palette.VfxCoreWhite, 8, 0.85f, 0.85f, 2.1f);
            PlayTurbulentFirePlume(pos + Vector3.up * 0.08f, liquidCol, flameCol, hellfire ? 12 : 8, zoneRadius * 0.55f, 1.0f, 1.05f, 2.15f);
            PlayLightFlash(pos, liquidCol, 4.4f, zoneRadius * 2.2f, 0.18f);
        }

        /// <summary>
        /// Poison-berry briar trap detonation: flying thorn needles, toxic purple-emerald spore cloud, and poison splash (no magic circle!).
        /// </summary>
        public void PlayBerryTrapDetonation(Vector3 pos, float blastRadius, bool evolved)
        {
            Color berryCol = evolved ? Palette.AccentWine : Palette.RedHoodPrimary;
            Color toxinCol = Palette.AccentHeal;
            PlayImpactCrown(pos, 0.65f, blastRadius * 1.50f, 1.30f, berryCol, toxinCol, 0.24f);
            PlayShockwaveRing(pos, 0.60f, blastRadius * 1.95f, toxinCol, berryCol, 0.24f);
            PlayDistortionWave(pos, 0.65f, blastRadius * 2.05f, 0.22f, berryCol);
            PlayBurst(pos + Vector3.up * 0.30f, berryCol, 12, 1.15f, 1.05f, 1.90f);
            PlayTurbulentFirePlume(pos + Vector3.up * 0.12f, Palette.AccentWine, toxinCol, evolved ? 12 : 8, blastRadius * 0.48f, 0.90f, 1.05f, 1.95f);
            PlayDirectionalSparks(pos + Vector3.up * 0.35f, Vector3.zero, berryCol, 12, 1.10f, 0.95f, 2.0f);
            PlayImpactSmoke(pos, Palette.AccentWine, 8, blastRadius * 0.48f, 1.20f);
            if (evolved)
            {
                PlayTurbulentRibbonSwirl(pos + Vector3.up * 0.35f, toxinCol, Palette.AccentWine, 10, blastRadius * 0.55f, 1.05f, 2.15f);
            }
            PlayLightFlash(pos, berryCol, 4.5f, blastRadius * 2.2f, 0.18f);
            PlayGroundScorch(pos, blastRadius * 0.78f, Palette.AccentWine, 1.15f);
        }

        /// <summary>
        /// Matchgirl's Crimson Flame Pillar (roaring vertical fire-tornado column) & Evolved Divine Crimson Thunder (sky-to-earth thunderfire column, ZERO magic circle!).
        /// </summary>
        public void PlayFlamePillarStrike(Vector3 pos, float blastRadius, bool isDivineThunder)
        {
            if (_vfxMeshPool == null) return;
            float r = Mathf.Max(1.4f, blastRadius);
            Color outerCol = isDivineThunder ? Palette.AccentDanger : Palette.RedHoodPrimary;
            Color innerCol = isDivineThunder ? Palette.AccentEvoGold : Palette.AccentAura;
            float height = isDivineThunder ? 7.4f : 5.8f;

            // Outer roaring helical flame/thunder sheath
            var outerColFx = _vfxMeshPool.Get();
            outerColFx.Play(ProceduralVfxMeshes.GetFlamePillarMesh(), _flameColumnMat,
                pos, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f),
                new Vector3(r * 0.42f, height * 0.65f, r * 0.42f),
                new Vector3(r * 0.98f, height, r * 0.98f),
                680f, isDivineThunder ? 0.40f : 0.36f, ReleaseVfxMesh, outerCol, innerCol, isDivineThunder);

            // Inner white-hot plasma/fire core column
            var innerColFx = _vfxMeshPool.Get();
            innerColFx.Play(ProceduralVfxMeshes.GetFlamePillarMesh(), _flameColumnMat,
                pos, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f),
                new Vector3(r * 0.20f, height * 0.80f, r * 0.20f),
                new Vector3(r * 0.48f, height * 1.12f, r * 0.48f),
                -840f, isDivineThunder ? 0.36f : 0.32f, ReleaseVfxMesh, innerCol, Palette.VfxCoreWhite, isDivineThunder);

            PlayImpactCrown(pos, r * 0.50f, r * 1.75f, isDivineThunder ? 2.2f : 1.75f, outerCol, Palette.VfxCoreWhite, 0.28f, isDivineThunder);
            PlayShockwaveRing(pos, r * 0.45f, r * 2.05f, innerCol, Palette.VfxCoreWhite, 0.26f, isDivineThunder);
            PlayDistortionWave(pos, r * 0.50f, r * 2.15f, 0.26f, innerCol);

            // Tall upward turbulent fire & ember plume
            PlayTurbulentFirePlume(pos + Vector3.up * 0.20f, outerCol, innerCol, isDivineThunder ? 18 : 14, r * 0.42f, 1.55f, 1.20f, 2.35f);
            PlayDirectionalSparks(pos + Vector3.up * 0.55f, Vector3.up, innerCol, isDivineThunder ? 18 : 12, 1.25f, 1.05f, 2.35f);
            PlayImpactSmoke(pos, outerCol, 6, r * 0.48f, 1.15f);

            if (isDivineThunder)
            {
                // Divine sky-to-earth jagged lightning bolts + turbulent electric ribbons ONLY for Evolved 天罰・赫雷神!
                PlayChainLightningArc(pos + new Vector3(0f, 9.2f, 0f), pos + Vector3.up * 0.12f, Palette.AccentEvoGold, true);
                PlayChainLightningArc(pos + new Vector3(0.55f, 8.6f, -0.35f), pos + new Vector3(-0.25f, 0.15f, 0.2f), Palette.AccentDanger, true);
                PlayTurbulentRibbonSwirl(pos + Vector3.up * 0.85f, Palette.AccentEvoGold, Palette.AccentDanger, 14, r * 0.50f, 1.45f, 2.45f);
            }

            PlayLightFlash(pos, innerCol, isDivineThunder ? 6.8f : 5.4f, r * 2.5f, 0.22f, isDivineThunder);
            PlayGroundScorch(pos, r * 0.85f, outerCol, 1.25f);
        }

        /// <summary>
        /// Stage 2 Glacial Frost Nova telegraph: freezing frost-ring & creeping snow mist (no arcane rune circle!).
        /// </summary>
        public void PlayFrostNovaTelegraph(Vector3 pos, float diameter, float duration)
        {
            if (_vfxMeshPool == null) return;
            var outerRing = _vfxMeshPool.Get();
            outerRing.Play(ProceduralVfxMeshes.GetHollowRing(), _landingFxMat,
                new Vector3(pos.x, 0.055f, pos.z), Quaternion.identity,
                new Vector3(diameter * 0.50f, 1f, diameter * 0.50f),
                new Vector3(diameter * 0.48f, 1f, diameter * 0.48f),
                36f, duration, ReleaseVfxMesh, Palette.FrostCrystal, Palette.VfxCoreWhite, true);

            var innerPulse = _vfxMeshPool.Get();
            innerPulse.Play(ProceduralVfxMeshes.GetHollowRing(), _ringFxMat,
                new Vector3(pos.x, 0.06f, pos.z), Quaternion.identity,
                new Vector3(0.6f, 1f, 0.6f),
                new Vector3(diameter * 0.50f, 1f, diameter * 0.50f),
                -70f, duration, ReleaseVfxMesh, Palette.FrostCrystal, Palette.VfxCoreWhite, true);

            PlayImpactSmoke(pos, Palette.FrostCrystal, 7, diameter * 0.32f, 1.35f);
        }

        /// <summary>
        /// Stage 2 Glacial Frost Nova eruption: 3D jagged ice crystal spikes bursting out of the snow + blizzard shards!
        /// </summary>
        public void PlayFrostNovaEruption(Vector3 pos, float radius)
        {
            if (_vfxMeshPool != null)
            {
                var spikesA = _vfxMeshPool.Get();
                spikesA.Play(ProceduralVfxMeshes.GetCrystalSpikeClusterMesh(), _crystalSpikeMat,
                    new Vector3(pos.x, 0.01f, pos.z),
                    Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f),
                    new Vector3(radius * 0.35f, 0.25f, radius * 0.35f),
                    new Vector3(radius * 0.78f, 2.35f, radius * 0.78f),
                    0f, 0.58f, ReleaseVfxMesh, Palette.FrostCrystal, Palette.VfxCoreWhite, true);

                var spikesB = _vfxMeshPool.Get();
                spikesB.Play(ProceduralVfxMeshes.GetCrystalSpikeClusterMesh(), _crystalSpikeMat,
                    new Vector3(pos.x, 0.01f, pos.z),
                    Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f),
                    new Vector3(radius * 0.55f, 0.18f, radius * 0.55f),
                    new Vector3(radius * 1.05f, 1.65f, radius * 1.05f),
                    0f, 0.50f, ReleaseVfxMesh, Palette.AccentMikiri, Palette.VfxCoreWhite, true);
            }

            PlayShockwaveRing(pos, 0.9f, radius * 2.15f, Palette.FrostCrystal, Palette.VfxCoreWhite, 0.34f, true);
            PlayImpactCrown(pos, 1.1f, radius * 1.65f, 2.1f, Palette.FrostCrystal, Palette.VfxCoreWhite, 0.36f, true);
            PlayDirectionalSparks(pos + Vector3.up * 0.55f, Vector3.zero, Palette.FrostCrystal, 18, 1.25f, 1.1f, 2.3f);
            PlayTurbulentRibbonSwirl(pos + Vector3.up * 0.5f, Palette.FrostCrystal, Palette.VfxCoreWhite, 12, radius * 0.45f, 1.2f, 2.2f);
            PlayImpactSmoke(pos, Palette.FrostCrystal, 8, radius * 0.5f, 1.35f);
            PlayLightFlash(pos, Palette.FrostCrystal, 6.2f, radius * 2.4f, 0.24f, true);
        }

        public void PlayBurst(Vector3 pos, Color color, int count = 10, float speedScale = 1f, float sizeScale = 1f, float hdrBoost = 1.65f)
        {
            int scaledCount = ReducedVfx ? Mathf.Max(3, Mathf.RoundToInt(count * 0.55f)) : count;
            var ps = _burstPool.Get();
            ps.transform.position = pos;
            var main = ps.main;
            Color hdrColor = new Color(color.r * hdrBoost, color.g * hdrBoost, color.b * hdrBoost, color.a);
            Color hotCore = new Color(
                Mathf.Lerp(hdrColor.r, Palette.VfxCoreWhite.r * hdrBoost, 0.55f),
                Mathf.Lerp(hdrColor.g, Palette.VfxCoreWhite.g * hdrBoost, 0.55f),
                Mathf.Lerp(hdrColor.b, Palette.VfxCoreWhite.b * hdrBoost, 0.55f),
                color.a);
            main.startColor = new ParticleSystem.MinMaxGradient(hdrColor, hotCore);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.3f * speedScale, 5.8f * speedScale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f * sizeScale, 0.36f * sizeScale);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Emit(scaledCount);
            StartCoroutine(ReleasePoolParticleAfter(_burstPool, ps, 0.7f));
        }

        public void PlayDirectionalSparks(Vector3 pos, Vector3 dir, Color color, int count = 10, float speedScale = 1f, float sizeScale = 1f, float hdrBoost = 1.95f)
        {
            if (_streakPool == null) return;
            DirectionalStreakTriggerCount++;
            int scaledCount = ReducedVfx ? Mathf.Max(3, Mathf.RoundToInt(count * 0.55f)) : count;
            var ps = _streakPool.Get();
            ps.transform.position = pos;
            var shape = ps.shape;
            if (dir.sqrMagnitude > 0.001f)
            {
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 36f;
                ps.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
            else
            {
                shape.shapeType = ParticleSystemShapeType.Sphere;
                ps.transform.rotation = Quaternion.identity;
            }
            var main = ps.main;
            Color hdr = new Color(color.r * hdrBoost, color.g * hdrBoost, color.b * hdrBoost, 1f);
            Color core = new Color(Palette.VfxCoreWhite.r * hdrBoost, Palette.VfxCoreWhite.g * hdrBoost, Palette.VfxCoreWhite.b * hdrBoost, 1f);
            main.startColor = new ParticleSystem.MinMaxGradient(hdr, core);
            main.startSpeed = new ParticleSystem.MinMaxCurve(7.5f * speedScale, 15.8f * speedScale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.13f * sizeScale, 0.27f * sizeScale);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Emit(scaledCount);
            StartCoroutine(ReleasePoolParticleAfter(_streakPool, ps, 0.45f));
        }

        public void PlayStarGlitter(Vector3 pos, Color color, int count = 8, float radius = 0.75f, float sizeScale = 1f, float hdrBoost = 1.85f)
        {
            if (_glitterPool == null) return;
            StarGlitterTriggerCount++;
            int scaledCount = ReducedVfx ? Mathf.Max(3, Mathf.RoundToInt(count * 0.55f)) : count;
            var ps = _glitterPool.Get();
            ps.transform.position = pos;
            var shape = ps.shape;
            shape.radius = Mathf.Max(0.2f, radius);
            var main = ps.main;
            Color hdr = new Color(color.r * hdrBoost, color.g * hdrBoost, color.b * hdrBoost, 1f);
            Color gold = new Color(Palette.AccentEvoGold.r * hdrBoost, Palette.AccentEvoGold.g * hdrBoost, Palette.AccentEvoGold.b * hdrBoost, 1f);
            main.startColor = new ParticleSystem.MinMaxGradient(hdr, gold);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f * sizeScale, 0.46f * sizeScale);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Emit(scaledCount);
            StartCoroutine(ReleasePoolParticleAfter(_glitterPool, ps, 0.90f));
        }

        public void PlayImpactSmoke(Vector3 pos, Color tint, int count = 6, float radius = 0.65f, float sizeScale = 1f)
        {
            if (_smokePool == null) return;
            int scaledCount = ReducedVfx ? Mathf.Max(2, Mathf.RoundToInt(count * 0.5f)) : count;
            var ps = _smokePool.Get();
            ps.transform.position = pos + Vector3.up * 0.12f;
            var shape = ps.shape;
            shape.radius = Mathf.Max(0.2f, radius);
            var main = ps.main;
            Color soft = Color.Lerp(tint, Palette.UiText, 0.45f);
            soft.a = ReducedVfx ? 0.22f : 0.34f;
            main.startColor = soft;
            main.startSize = new ParticleSystem.MinMaxCurve(0.42f * sizeScale, 0.82f * sizeScale);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Emit(scaledCount);
            StartCoroutine(ReleasePoolParticleAfter(_smokePool, ps, 0.70f));
        }

        public void PlayLightFlash(Vector3 pos, Color color, float intensity = 4.6f, float range = 7.5f, float duration = 0.16f, bool highPriority = false)
        {
            if (_flashLightPool == null) return;
            float now = Time.unscaledTime;
            if (!highPriority && now - _lastLightFlashTime < (ReducedVfx ? 0.085f : 0.040f)) return;
            _lastLightFlashTime = now;

            FlashLightTriggerCount++;
            var lt = _flashLightPool.Get();
            lt.transform.position = pos + Vector3.up * 0.95f;
            lt.color = color;
            lt.range = range;
            float peak = ReducedVfx ? intensity * 0.55f : intensity;
            lt.intensity = peak;
            StartCoroutine(AnimateFlashLight(lt, peak, Mathf.Max(0.06f, duration)));
        }

        IEnumerator AnimateFlashLight(Light lt, float peakIntensity, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                if (lt != null)
                {
                    lt.intensity = peakIntensity * (1f - Ease.OutCubic(u));
                }
                yield return null;
            }
            if (lt != null) _flashLightPool.Release(lt);
        }

        public void PlayGroundScorch(Vector3 pos, float radius, Color emberColor, float duration = 1.15f)
        {
            if (_vfxMeshPool == null) return;
            float now = Time.unscaledTime;
            if (now - _lastScorchTime < (ReducedVfx ? 0.14f : 0.06f)) return;
            _lastScorchTime = now;

            ScorchTriggerCount++;
            float r = Mathf.Max(0.9f, radius);
            var fx = _vfxMeshPool.Get();
            fx.Play(ProceduralVfxMeshes.GetSoftDisc(), _scorchFxMat,
                new Vector3(pos.x, 0.024f, pos.z),
                Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f),
                new Vector3(r * 0.78f, 1f, r * 0.78f),
                new Vector3(r * 1.02f, 1f, r * 1.02f),
                0f, duration, ReleaseVfxMesh, Palette.Shadow, emberColor, false);
        }

        public void SpawnFloatingText(Vector3 worldPos, string text, Color color, float scale = 1f)
        {
            var tmp = _floatingTextPool.Get();
            tmp.text = text;
            tmp.color = color;
            tmp.transform.position = worldPos;
            tmp.transform.localScale = Vector3.one * scale;
            if (Camera.main != null)
            {
                tmp.transform.rotation = Camera.main.transform.rotation;
            }
            StartCoroutine(AnimateFloatingText(tmp, worldPos, color));
        }

        IEnumerator ReleasePoolParticleAfter(ObjectPool<ParticleSystem> pool, ParticleSystem ps, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (ps != null && pool != null) pool.Release(ps);
        }

        IEnumerator AnimateFloatingText(TextMeshPro tmp, Vector3 startPos, Color baseColor)
        {
            float duration = 0.62f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float eased = Ease.OutCubic(u);
                tmp.transform.position = startPos + Vector3.up * (1.1f * eased);
                if (Camera.main != null) tmp.transform.rotation = Camera.main.transform.rotation;
                Color c = baseColor;
                c.a = 1f - u * u;
                tmp.color = c;
                yield return null;
            }
            _floatingTextPool.Release(tmp);
        }

        public void PlayMagicCircle(Vector3 pos, float startDiameter, float endDiameter, Color edgeColor, Color coreColor, float duration = 0.48f, float spinSpeed = 120f, bool bypassGuard = false)
        {
            if (_vfxMeshPool == null) return;
            MagicCircleTriggerCount++;
            var fx = _vfxMeshPool.Get();
            fx.Play(ProceduralVfxMeshes.GetSoftDisc(), _magicCircleFxMat,
                new Vector3(pos.x, 0.055f, pos.z),
                Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f),
                new Vector3(startDiameter * 0.5f, 1f, startDiameter * 0.5f),
                new Vector3(endDiameter * 0.5f, 1f, endDiameter * 0.5f),
                spinSpeed, duration, ReleaseVfxMesh, edgeColor, coreColor, bypassGuard);
        }

        public void PlayImpactCrown(Vector3 pos, float startDiameter, float endDiameter, float height, Color edgeColor, Color coreColor, float duration = 0.28f, bool bypassGuard = false)
        {
            if (_vfxMeshPool == null) return;
            ImpactCrownTriggerCount++;
            var fx = _vfxMeshPool.Get();
            fx.Play(ProceduralVfxMeshes.GetImpactCrownMesh(), _crownFxMat,
                new Vector3(pos.x, 0.03f, pos.z),
                Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f),
                new Vector3(startDiameter * 0.5f, height * 0.45f, startDiameter * 0.5f),
                new Vector3(endDiameter * 0.5f, height, endDiameter * 0.5f),
                210f, duration, ReleaseVfxMesh, edgeColor, coreColor, bypassGuard);
        }

        public void PlayDistortionSlash(Vector3 pos, Quaternion rot, Vector3 startScale, Vector3 endScale, float spinSpeed = 0f, float duration = 0.22f, Color? rimTint = null)
        {
            if (_vfxMeshPool == null || ReducedVfx) return;
            DistortionTriggerCount++;
            var fx = _vfxMeshPool.Get();
            fx.Play(ProceduralVfxMeshes.GetCrescentArc(), _distortSlashMat,
                pos, rot, startScale * 1.10f, endScale * 1.15f,
                spinSpeed, duration, ReleaseVfxMesh, rimTint ?? Palette.AccentMikiri, Palette.VfxCoreWhite, false);
        }

        public void PlayDistortionWave(Vector3 pos, float startDiameter, float endDiameter, float duration = 0.28f, Color? rimTint = null)
        {
            if (_vfxMeshPool == null || ReducedVfx) return;
            DistortionTriggerCount++;
            var fx = _vfxMeshPool.Get();
            fx.Play(ProceduralVfxMeshes.GetHollowRing(), _distortRingMat,
                pos + Vector3.up * 0.22f, Quaternion.identity,
                new Vector3(startDiameter * 0.5f, 1f, startDiameter * 0.5f),
                new Vector3(endDiameter * 0.5f, 1f, endDiameter * 0.5f),
                140f, duration, ReleaseVfxMesh, rimTint ?? Palette.AccentMikiri, Palette.VfxCoreWhite, true);
        }

        public void PlayShockwaveRing(Vector3 pos, float startDiameter, float endDiameter, Color edgeColor, Color coreColor, float duration = 0.34f, bool bypassGuard = false)
        {
            if (_vfxMeshPool == null) return;
            var fx = _vfxMeshPool.Get();
            fx.Play(ProceduralVfxMeshes.GetHollowRing(), _ringFxMat,
                pos + Vector3.up * 0.14f, Quaternion.identity,
                new Vector3(startDiameter * 0.5f, 1f, startDiameter * 0.5f),
                new Vector3(endDiameter * 0.5f, 1f, endDiameter * 0.5f),
                240f, duration, ReleaseVfxMesh, edgeColor, coreColor, bypassGuard);
        }

        public void PlayVortexBurst(Vector3 pos, float diameter, Color edgeColor, Color coreColor, float duration = 0.45f)
        {
            if (_vfxMeshPool == null) return;
            var fx = _vfxMeshPool.Get();
            fx.Play(ProceduralVfxMeshes.GetTornadoCone(), _vortexFxMat,
                pos + Vector3.up * 0.05f, Quaternion.identity,
                new Vector3(diameter * 0.3f, 0.8f, diameter * 0.3f),
                new Vector3(diameter * 0.65f, 1.55f, diameter * 0.65f),
                560f, duration, ReleaseVfxMesh, edgeColor, coreColor, true);
        }

        /// <summary>
        /// Spawns a real 3D posed SkinnedMesh Fresnel spirit ghost of Red Hood via zero-GC BakeMesh ring buffer!
        /// </summary>
        public void PlayAfterimage(Vector3 pos, Quaternion rot, Color edgeColor, Color coreColor, float duration = 0.28f)
        {
            if (_vfxMeshPool == null) return;
            EnsurePlayerCached();

            var combat = AutoAttackController.ActiveInstance;
            if (combat != null && combat.HasRelic(RelicKind.RelicMirageMirror))
            {
                duration = Mathf.Max(duration, 1.12f);
                coreColor = Palette.AccentEvoGold;
                combat.RegisterMirageClone(pos);
            }

            if (_cachedPlayer != null && _cachedPlayerSmr != null && _bakedGhostMeshes != null && _bakedGhostMeshes.Length > 0)
            {
                Mesh ghostMesh = _bakedGhostMeshes[_bakedGhostCursor];
                _bakedGhostCursor = (_bakedGhostCursor + 1) % _bakedGhostMeshes.Length;
                ghostMesh.Clear();
                _cachedPlayerSmr.BakeMesh(ghostMesh, true);
                BakedGhostTriggerCount++;

                Vector3 worldDelta = pos - _cachedPlayer.transform.position;
                Vector3 ghostPos = _cachedPlayerSmr.transform.position + worldDelta;
                Quaternion ghostRot = _cachedPlayerSmr.transform.rotation;

                var fx3d = _vfxMeshPool.Get();
                fx3d.Play(ghostMesh, _ghost3dFxMat,
                    ghostPos, ghostRot,
                    Vector3.one * 1.04f,
                    new Vector3(1.09f, 1.06f, 1.09f),
                    0f, duration, ReleaseVfxMesh, edgeColor, coreColor, true);
                return;
            }

            var fx = _vfxMeshPool.Get();
            fx.Play(ProceduralVfxMeshes.GetAfterimageSilhouette(), _afterimageFxMat,
                pos, rot,
                Vector3.one * 1.04f,
                new Vector3(1.16f, 1.06f, 1.16f),
                0f, duration, ReleaseVfxMesh, edgeColor, coreColor, true);
        }

        public void PlayLobLandingIndicator(Vector3 targetPos, float radius, float duration, Color color)
        {
            if (_vfxMeshPool == null) return;
            var fx = _vfxMeshPool.Get();
            float r = Mathf.Max(0.8f, radius);
            fx.Play(ProceduralVfxMeshes.GetHollowRing(), _landingFxMat,
                new Vector3(targetPos.x, 0.06f, targetPos.z), Quaternion.identity,
                new Vector3(r * 1.05f, 1f, r * 1.05f),
                new Vector3(r * 0.28f, 1f, r * 0.28f),
                120f, Mathf.Max(0.18f, duration), ReleaseVfxMesh, color, Palette.VfxCoreWhite, false);
        }

        public void PlayChainLightningArc(Vector3 from, Vector3 to, Color color, bool preserveY = false)
        {
            if (_lightningPool == null) return;
            var lr = _lightningPool.Get();
            if (!preserveY)
            {
                from.y = 0.72f;
                to.y = 0.72f;
            }
            Vector3 diff = to - from;
            Vector3 flatDiff = new Vector3(diff.x, 0f, diff.z);
            Vector3 perp = flatDiff.sqrMagnitude > 0.001f
                ? Vector3.Cross(Vector3.up, flatDiff.normalized)
                : Vector3.right;

            const int segments = 7;
            lr.positionCount = segments;
            for (int i = 0; i < segments; i++)
            {
                float t = (float)i / (segments - 1);
                Vector3 pt = Vector3.Lerp(from, to, t);
                if (i > 0 && i < segments - 1)
                {
                    float jitter = UnityEngine.Random.Range(-0.48f, 0.48f);
                    pt += perp * jitter + Vector3.up * UnityEngine.Random.Range(-0.18f, 0.24f);
                }
                lr.SetPosition(i, pt);
            }

            PlayLightFlash(Vector3.Lerp(from, to, 0.5f), color, 3.8f, 6.2f, 0.13f);
            StartCoroutine(AnimateLightningArc(lr, color));
        }

        IEnumerator AnimateLightningArc(LineRenderer lr, Color baseColor)
        {
            float dur = 0.17f;
            float elapsed = 0f;
            float baseW = ReducedVfx ? 0.15f : 0.24f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float a = 1f - u * u;
                Color startCol = Color.Lerp(Palette.VfxCoreWhite, baseColor, 0.25f) * 2.3f;
                startCol.a = a;
                Color endCol = baseColor * 2.1f;
                endCol.a = a * 0.88f;
                lr.startColor = startCol;
                lr.endColor = endCol;
                lr.startWidth = baseW * (1f - u * 0.65f);
                lr.endWidth = baseW * 0.55f * (1f - u * 0.65f);
                yield return null;
            }
            _lightningPool.Release(lr);
        }

        void ReleaseVfxMesh(VfxMeshEffect fx)
        {
            _vfxMeshPool.Release(fx);
        }

        public void PlayPickupFeedback(Vector3 pos, int xpAmount)
        {
            PlayStarGlitter(pos + Vector3.up * 0.35f, Palette.AccentXP, 6, 0.45f, 0.85f);
            SpawnFloatingText(pos + Vector3.up * 0.85f, $"+{xpAmount} XP", Palette.AccentXP, 0.82f);
        }

        public void PlayPunchFeedback(Vector3 pos)
        {
            PlayBurst(pos, Palette.RedHoodPrimary, 8, 1.2f, 0.95f, 1.85f);
            PlayDirectionalSparks(pos, Vector3.zero, Palette.AccentEvoGold, 8, 0.95f, 0.9f);
            PlayShockwaveRing(pos, 0.5f, 2.4f, Palette.RedHoodPrimary, Palette.VfxCoreWhite, 0.18f);
            PlayLightFlash(pos, Palette.RedHoodPrimary, 3.2f, 5.4f, 0.11f);
            FireImpulse(ImpulseStrengthPunch);
        }

        public void PlayCritFeedback(Vector3 pos, float dmg)
        {
            PlayDirectionalSparks(pos + Vector3.up * 0.65f, Vector3.zero, Palette.AccentEvoGold, 9, 1.05f, 1.0f, 2.2f);
            PlayStarGlitter(pos + Vector3.up * 0.65f, Palette.AccentEvoGold, 5, 0.55f, 0.95f, 2.1f);
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayCritHit(pos);

            if (!GameSettings.ShowDamageNumbers) return;

            float now = Time.unscaledTime;
            if (now - _lastCritPopupTime >= 0.065f)
            {
                _lastCritPopupTime = now;
                Vector3 jitter = new Vector3(UnityEngine.Random.Range(-0.4f, 0.4f), 1.25f, UnityEngine.Random.Range(-0.3f, 0.3f));
                SpawnFloatingText(pos + jitter, $"CRIT! {Mathf.RoundToInt(dmg)}", Palette.AccentEvoGold, 1.08f);
            }
        }

        public void PlayHitDamageNumber(Vector3 pos, float dmg)
        {
            if (!GameSettings.ShowDamageNumbers) return;
            float now = Time.unscaledTime;
            if (now - _lastDamagePopupTime < (ReducedVfx ? 0.11f : 0.065f)) return;
            _lastDamagePopupTime = now;
            Vector3 jitter = new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), 0.95f, UnityEngine.Random.Range(-0.25f, 0.25f));
            SpawnFloatingText(pos + jitter, $"{Mathf.RoundToInt(dmg)}", Palette.UiText, 0.72f);
        }

        public void PlayExecutionFeedback(Vector3 pos)
        {
            PlayImpactCrown(pos, 0.8f, 3.8f, 1.55f, Palette.RedHoodPrimary, Palette.VfxCoreWhite, 0.25f, true);
            PlayShockwaveRing(pos, 0.7f, 4.4f, Palette.AccentDanger, Palette.AccentEvoGold, 0.24f, true);
            PlayDistortionWave(pos, 0.8f, 5.2f, 0.24f, Palette.AccentDanger);
            PlayDirectionalSparks(pos + Vector3.up * 0.6f, Vector3.zero, Palette.AccentDanger, 16, 1.30f, 1.15f, 2.35f);
            PlayTurbulentRibbonSwirl(pos + Vector3.up * 0.65f, Palette.AccentDanger, Palette.AccentEvoGold, 8, 0.85f, 1.2f, 2.25f);
            PlayLightFlash(pos, Palette.AccentDanger, 5.6f, 8.5f, 0.18f);
            if (_vfxMeshPool != null)
            {
                var s1 = _vfxMeshPool.Get();
                s1.Play(ProceduralVfxMeshes.GetCrescentArc(), _slashFxMat, pos + Vector3.up * 0.68f,
                    Quaternion.Euler(0f, 35f, 34f), Vector3.one * 0.85f, Vector3.one * 2.55f, 0f, 0.22f, ReleaseVfxMesh, Palette.RedHoodPrimary, Palette.VfxCoreWhite, true);
                var s2 = _vfxMeshPool.Get();
                s2.Play(ProceduralVfxMeshes.GetCrescentArc(), _slashFxMat, pos + Vector3.up * 0.68f,
                    Quaternion.Euler(0f, 125f, -34f), Vector3.one * 0.85f, Vector3.one * 2.55f, 0f, 0.22f, ReleaseVfxMesh, Palette.AccentEvoGold, Palette.VfxCoreWhite, true);
            }
            SpawnFloatingText(pos + Vector3.up * 1.45f, L10n.Get("vfx.execute", "処刑！"), Palette.AccentDanger, 1.25f);
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayBladeSlash(pos);
        }

        public void PlayEnemyDeathPop(Vector3 pos, Color tint, bool isGolden, bool isBoss)
        {
            int count = isBoss ? 24 : (isGolden ? 16 : 8);
            float hdr = isBoss || isGolden ? 2.3f : 1.55f;
            PlayBurst(pos + Vector3.up * 0.5f, isGolden ? Palette.AccentEvoGold : tint, count, isBoss ? 1.65f : 1.18f, isBoss ? 1.38f : 1.0f, hdr);
            if (isBoss || isGolden)
            {
                PlayStarGlitter(pos + Vector3.up * 0.65f, Palette.AccentEvoGold, isBoss ? 18 : 10, isBoss ? 2.2f : 1.2f, 1.2f, 2.3f);
                PlayDirectionalSparks(pos + Vector3.up * 0.6f, Vector3.zero, Palette.AccentEvoGold, isBoss ? 22 : 12, 1.35f, 1.15f);
            }

            float now = Time.unscaledTime;
            if (isBoss || isGolden || now - _lastDeathPopTime >= 0.055f)
            {
                _lastDeathPopTime = now;
                float endD = isBoss ? 9.5f : (isGolden ? 5.0f : 2.2f);
                PlayShockwaveRing(pos, 0.45f, endD, isGolden ? Palette.AccentEvoGold : Palette.VfxCoreWhite, Palette.VfxCoreWhite, isBoss ? 0.38f : 0.18f, isBoss || isGolden);
                if (isBoss)
                {
                    PlayFireballExplosion(pos, 4.6f, Palette.RedHoodPrimary, Palette.AccentEvoGold, true);
                    PlayVortexBurst(pos, 4.8f, Palette.AccentEvoGold, Palette.VfxCoreWhite, 0.48f);
                    PlayLightFlash(pos, Palette.AccentEvoGold, 7.8f, 14f, 0.38f, true);
                    TriggerImpactPostFx(0.46f, 0.48f, -4.0f, 0.30f);
                    FireImpulse(0.62f);
                }
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayEnemyPop(pos);
        }

        public void PlayMikiriFeedback(Vector3 pos)
        {
            EnsurePlayerCached();
            Quaternion rot = _cachedPlayer != null ? _cachedPlayer.transform.rotation : Quaternion.identity;
            Vector3 backDir = _cachedPlayer != null && _cachedPlayer.Velocity.sqrMagnitude > 0.2f
                ? -_cachedPlayer.Velocity.normalized
                : -(_cachedPlayer != null ? _cachedPlayer.FacingDirection : Vector3.forward);

            // 3 staggered 3D BakeMesh cyan spirit ghosts!
            for (int i = 0; i < 3; i++)
            {
                PlayAfterimage(pos + backDir * (i * 0.58f), rot, Palette.AccentMikiri, Palette.VfxCoreWhite, 0.28f + i * 0.06f);
            }

            if (_vfxMeshPool != null)
            {
                var c1 = _vfxMeshPool.Get();
                c1.Play(ProceduralVfxMeshes.GetCrescentArc(), _slashFxMat, pos + Vector3.up * 0.72f,
                    rot * Quaternion.Euler(0f, 0f, 16f), Vector3.one * 1.4f, Vector3.one * 4.4f, 380f, 0.24f, ReleaseVfxMesh, Palette.AccentMikiri, Palette.VfxCoreWhite, true);
                var c2 = _vfxMeshPool.Get();
                c2.Play(ProceduralVfxMeshes.GetCrescentArc(), _slashFxMat, pos + Vector3.up * 0.78f,
                    rot * Quaternion.Euler(0f, 180f, -16f), Vector3.one * 1.4f, Vector3.one * 4.4f, -380f, 0.24f, ReleaseVfxMesh, Palette.AccentMikiri, Palette.VfxCoreWhite, true);
            }

            PlayTurbulentRibbonSwirl(pos + Vector3.up * 0.65f, Palette.AccentMikiri, Palette.VfxCoreWhite, 16, 1.4f, 1.35f, 2.45f);
            PlayImpactCrown(pos, 1.2f, 7.2f, 1.85f, Palette.AccentMikiri, Palette.VfxCoreWhite, 0.30f, true);
            PlayDistortionWave(pos, 1.4f, 12.2f, 0.32f, Palette.AccentMikiri);
            PlayDirectionalSparks(pos + Vector3.up * 0.65f, Vector3.zero, Palette.AccentMikiri, 20, 1.35f, 1.15f, 2.4f);
            PlayShockwaveRing(pos, 1.4f, 11.8f, Palette.AccentMikiri, Palette.VfxCoreWhite, 0.35f, true);
            PlayLightFlash(pos, Palette.AccentMikiri, 7.2f, 12.0f, 0.26f, true);
            PlayGroundScorch(pos, 2.8f, Palette.AccentMikiri, 1.1f);
            SpawnFloatingText(pos + Vector3.up * 1.45f, L10n.Get("vfx.mikiri", "見切り！"), Palette.AccentMikiri, 1.38f);
            TriggerImpactPostFx(0.38f, 0.42f, -3.4f, 0.22f);
            FireImpulse(ImpulseStrengthMikiri);
            if (GameShellUI.Instance != null) GameShellUI.Instance.TriggerEdgeFlash(Palette.AccentMikiri, 0.44f, 0.26f);
            if (GameLoop.Instance != null) GameLoop.Instance.RequestHitStop(0.065f);
        }

        public void PlayLevelUpConfetti(Vector3 pos)
        {
            if (_vfxMeshPool != null)
            {
                var beam = _vfxMeshPool.Get();
                beam.Play(ProceduralVfxMeshes.GetFlamePillarMesh(), _flameColumnMat,
                    pos, Quaternion.identity,
                    new Vector3(0.75f, 2.8f, 0.75f),
                    new Vector3(1.85f, 5.2f, 1.85f),
                    420f, 0.45f, ReleaseVfxMesh, Palette.AccentEvoGold, Palette.VfxCoreWhite, true);
            }
            PlayImpactCrown(pos, 0.9f, 4.6f, 1.7f, Palette.AccentXP, Palette.VfxCoreWhite, 0.36f, true);
            PlayShockwaveRing(pos, 0.9f, 5.8f, Palette.AccentEvoGold, Palette.VfxCoreWhite, 0.36f, true);
            PlayTurbulentRibbonSwirl(pos + Vector3.up * 0.75f, Palette.AccentEvoGold, Palette.AccentMikiri, 14, 1.25f, 1.25f, 2.25f);
            PlayStarGlitter(pos + Vector3.up * 0.9f, Palette.AccentXP, 18, 1.6f, 1.25f, 2.2f);
            PlayStarGlitter(pos + Vector3.up * 1.1f, Palette.AccentMikiri, 12, 1.5f, 1.15f, 2.1f);
            PlayDirectionalSparks(pos + Vector3.up * 0.8f, Vector3.up, Palette.AccentEvoGold, 16, 1.1f, 1.1f, 2.1f);
            PlayLightFlash(pos, Palette.AccentXP, 5.4f, 9.2f, 0.28f, true);
        }

        public void PlayDamageFeedback(Vector3 pos, float dmg)
        {
            PlayBurst(pos, Palette.AccentDanger, 12, 1.15f, 1.1f, 1.9f);
            PlayLightFlash(pos, Palette.AccentDanger, 4.2f, 6.5f, 0.16f, true);
            SpawnFloatingText(pos + Vector3.up * 0.8f, $"-{Mathf.RoundToInt(dmg)}", Palette.AccentDanger, 1.0f);
            TriggerImpactPostFx(0.32f, 0.22f, 2.0f, 0.16f);
            FireImpulse(ImpulseStrengthHit);
            if (GameShellUI.Instance != null) GameShellUI.Instance.TriggerDamageVignette();
        }

        public void FireImpulse(float strength)
        {
            if (!GameSettings.ScreenShakeEnabled) return;
            if (_impulseSource != null)
            {
                _impulseSource.GenerateImpulse(strength);
            }
        }
    }
}
