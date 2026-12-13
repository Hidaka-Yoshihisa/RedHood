using System;
using System.Collections;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Pool;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Pooled VFX manager providing spark bursts, unscaled confetti, world-space damage/crit text,
    /// jagged chain-lightning arcs, Mikiri & Shura Awakening afterimages, flame embers,
    /// lobbed landing rings, Cinemachine impulses, and dynamic crowd-visibility opacity scaling.
    /// </summary>
    public class FeelAndVfxManager : MonoBehaviour
    {
        public static FeelAndVfxManager Instance { get; private set; }
        private const string ReducedVfxPrefsKey = "rh_vfx_reduced";

        [Header("Tunables")]
        public float ImpulseStrengthMikiri = 0.58f;
        public float ImpulseStrengthHit = 0.30f;
        public float ImpulseStrengthPunch = 0.065f;

        public bool ReducedVfx { get; private set; }
        public event Action<bool> ReducedVfxChanged;

        /// <summary>
        /// Automatically softens dense overlapping attack VFX while keeping Red Hood & enemy telegraphs crisp.
        /// </summary>
        public float DynamicAttackVfxAlpha
        {
            get
            {
                float userScale = ReducedVfx ? 0.56f : 1.0f;
                int active = VfxMeshEffect.ActiveCount;
                float crowdScale = active > 14 ? Mathf.Lerp(1.0f, 0.66f, Mathf.Clamp01((active - 14f) / 24f)) : 1.0f;
                return userScale * crowdScale;
            }
        }

        private ObjectPool<ParticleSystem> _burstPool;
        private ObjectPool<TextMeshPro> _floatingTextPool;
        private ObjectPool<VfxMeshEffect> _vfxMeshPool;
        private ObjectPool<LineRenderer> _lightningPool;

        private Material _particleMat;
        private Material _lightningMat;
        private Material _ringFxMat;
        private Material _vortexFxMat;
        private Material _slashFxMat;
        private Material _afterimageFxMat;
        private Material _landingFxMat;

        private CinemachineImpulseSource _impulseSource;
        private ParticleSystem _ambientMotes;
        private ParticleSystem _awakeningEmbers;
        private RedHoodController _cachedPlayer;

        private float _lastCritPopupTime = -10f;
        private float _lastDamagePopupTime = -10f;
        private float _lastDeathPopTime = -10f;
        private float _awakeAfterimageTimer;

        public int ActiveParticleSystemCount { get; private set; }
        public int LightningPoolCreatedCount { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ReducedVfx = PlayerPrefs.GetInt(ReducedVfxPrefsKey, 0) == 1;

            _impulseSource = GetComponent<CinemachineImpulseSource>();
            if (_impulseSource == null) _impulseSource = gameObject.AddComponent<CinemachineImpulseSource>();

            Shader spriteShader = Shader.Find("Sprites/Default");
            _particleMat = new Material(spriteShader);
            _particleMat.mainTexture = ProceduralVfxMeshes.GetSparkSpriteTexture();

            _lightningMat = new Material(spriteShader);

            _ringFxMat = ToonMaterialFactory.CreateVfx(Palette.AccentMikiri, Palette.VfxCoreWhite, 1, 5f, 0.92f);
            _vortexFxMat = ToonMaterialFactory.CreateVfx(Palette.AccentAura, Palette.VfxCoreWhite, 2, 6f, 0.85f);
            _slashFxMat = ToonMaterialFactory.CreateVfx(Palette.AccentDanger, Palette.VfxCoreWhite, 0, 7f, 0.96f);
            _afterimageFxMat = ToonMaterialFactory.CreateVfx(Palette.AccentMikiri, Palette.VfxCoreWhite, 1, 4f, 0.66f);
            _landingFxMat = ToonMaterialFactory.CreateVfx(Palette.RedHoodPrimary, Palette.VfxCoreWhite, 1, 4f, 0.52f);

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
                defaultCapacity: 18,
                maxSize: 64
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

            CreateAmbientMotes();
            CreateAwakeningEmbers();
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
                    if (_cachedPlayer == null) _cachedPlayer = FindAnyObjectByType<RedHoodController>();
                    if (_cachedPlayer != null)
                    {
                        _awakeningEmbers.transform.position = _cachedPlayer.transform.position + Vector3.up * 0.25f;
                        if (!em.enabled) em.enabled = true;
                        em.rateOverTime = ReducedVfx ? 14f : 32f;
                        if (!_awakeningEmbers.isPlaying) _awakeningEmbers.Play();

                        _awakeAfterimageTimer -= Time.deltaTime;
                        if (_awakeAfterimageTimer <= 0f && _cachedPlayer.Velocity.sqrMagnitude > 4.0f)
                        {
                            _awakeAfterimageTimer = ReducedVfx ? 0.16f : 0.095f;
                            PlayAfterimage(
                                _cachedPlayer.transform.position,
                                _cachedPlayer.transform.rotation,
                                Palette.RedHoodPrimary,
                                Palette.AccentAura,
                                0.24f);
                        }
                    }
                }
                else
                {
                    if (em.enabled) em.enabled = false;
                    _awakeAfterimageTimer = 0f;
                }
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
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
            main.gravityModifier = 0.45f;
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
            lr.startWidth = 0.22f;
            lr.endWidth = 0.12f;
            return lr;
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
            main.startSpeed = 0.35f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.18f);
            main.maxParticles = 24;
            main.startColor = new Color(Palette.SunDay.r, Palette.SunDay.g, Palette.SunDay.b, 0.42f);

            var emission = _ambientMotes.emission;
            emission.rateOverTime = 4f;

            var shape = _ambientMotes.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 3f, 36f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _particleMat;
            _ambientMotes.Play();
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
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 3.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.gravityModifier = -0.35f; // Rises upward like Shura flames
            main.maxParticles = 48;
            main.startColor = new ParticleSystem.MinMaxGradient(Palette.RedHoodPrimary, Palette.AccentAura);

            var emission = _awakeningEmbers.emission;
            emission.enabled = false;
            emission.rateOverTime = 28f;

            var shape = _awakeningEmbers.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.55f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var sol = _awakeningEmbers.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _particleMat;
        }

        public void PlayBurst(Vector3 pos, Color color, int count = 10, float speedScale = 1f, float sizeScale = 1f)
        {
            int scaledCount = ReducedVfx ? Mathf.Max(3, Mathf.RoundToInt(count * 0.55f)) : count;
            var ps = _burstPool.Get();
            ps.transform.position = pos;
            var main = ps.main;
            main.startColor = color;
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f * speedScale, 5.2f * speedScale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f * sizeScale, 0.34f * sizeScale);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Emit(scaledCount);
            StartCoroutine(ReleaseParticleAfter(ps, 0.7f));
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

        IEnumerator ReleaseParticleAfter(ParticleSystem ps, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (ps != null) _burstPool.Release(ps);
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

        public void PlayAfterimage(Vector3 pos, Quaternion rot, Color edgeColor, Color coreColor, float duration = 0.28f)
        {
            if (_vfxMeshPool == null) return;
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

        public void PlayChainLightningArc(Vector3 from, Vector3 to, Color color)
        {
            if (_lightningPool == null) return;
            var lr = _lightningPool.Get();
            from.y = 0.72f;
            to.y = 0.72f;
            Vector3 diff = to - from;
            Vector3 perp = diff.sqrMagnitude > 0.001f
                ? Vector3.Cross(Vector3.up, diff.normalized)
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

            StartCoroutine(AnimateLightningArc(lr, color));
        }

        IEnumerator AnimateLightningArc(LineRenderer lr, Color baseColor)
        {
            float dur = 0.16f;
            float elapsed = 0f;
            float baseW = ReducedVfx ? 0.14f : 0.22f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float a = 1f - u * u;
                Color startCol = Color.Lerp(Palette.VfxCoreWhite, baseColor, 0.35f);
                startCol.a = a;
                Color endCol = baseColor;
                endCol.a = a * 0.85f;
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
            PlayBurst(pos + Vector3.up * 0.35f, Palette.AccentXP, 8, 0.9f, 0.88f);
            SpawnFloatingText(pos + Vector3.up * 0.85f, $"+{xpAmount} XP", Palette.AccentXP, 0.82f);
        }

        public void PlayPunchFeedback(Vector3 pos)
        {
            PlayBurst(pos, Palette.RedHoodPrimary, 8, 1.15f, 1.0f);
            PlayShockwaveRing(pos, 0.5f, 2.2f, Palette.RedHoodPrimary, Palette.VfxCoreWhite, 0.18f);
            FireImpulse(ImpulseStrengthPunch);
        }

        public void PlayCritFeedback(Vector3 pos, float dmg)
        {
            PlayBurst(pos + Vector3.up * 0.65f, Palette.AccentEvoGold, 7, 1.35f, 1.05f);
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayCritHit();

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
            float now = Time.unscaledTime;
            if (now - _lastDamagePopupTime < (ReducedVfx ? 0.11f : 0.065f)) return;
            _lastDamagePopupTime = now;
            Vector3 jitter = new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), 0.95f, UnityEngine.Random.Range(-0.25f, 0.25f));
            SpawnFloatingText(pos + jitter, $"{Mathf.RoundToInt(dmg)}", Palette.UiText, 0.72f);
        }

        public void PlayExecutionFeedback(Vector3 pos)
        {
            PlayShockwaveRing(pos, 0.45f, 4.0f, Palette.AccentDanger, Palette.VfxCoreWhite, 0.20f, true);
            PlayBurst(pos + Vector3.up * 0.55f, Palette.RedHoodPrimary, 12, 1.45f, 1.15f);
            if (_vfxMeshPool != null)
            {
                // Crossed crimson execution X-slash
                var s1 = _vfxMeshPool.Get();
                s1.Play(ProceduralVfxMeshes.GetCrescentArc(), _slashFxMat, pos + Vector3.up * 0.65f,
                    Quaternion.Euler(0f, 35f, 22f), Vector3.one * 0.8f, Vector3.one * 2.2f, 0f, 0.20f, ReleaseVfxMesh, Palette.RedHoodPrimary, Palette.VfxCoreWhite, true);
                var s2 = _vfxMeshPool.Get();
                s2.Play(ProceduralVfxMeshes.GetCrescentArc(), _slashFxMat, pos + Vector3.up * 0.65f,
                    Quaternion.Euler(0f, 125f, -22f), Vector3.one * 0.8f, Vector3.one * 2.2f, 0f, 0.20f, ReleaseVfxMesh, Palette.AccentDanger, Palette.VfxCoreWhite, true);
            }
            SpawnFloatingText(pos + Vector3.up * 1.45f, "処刑！", Palette.AccentDanger, 1.25f);
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayBladeSlash();
        }

        public void PlayEnemyDeathPop(Vector3 pos, Color tint, bool isGolden, bool isBoss)
        {
            int count = isBoss ? 26 : (isGolden ? 18 : 8);
            PlayBurst(pos + Vector3.up * 0.5f, isGolden ? Palette.AccentEvoGold : tint, count, isBoss ? 1.6f : 1.15f, isBoss ? 1.35f : 1.0f);

            float now = Time.unscaledTime;
            if (isBoss || isGolden || now - _lastDeathPopTime >= 0.06f)
            {
                _lastDeathPopTime = now;
                float endD = isBoss ? 8.5f : (isGolden ? 4.8f : 2.1f);
                PlayShockwaveRing(pos, 0.45f, endD, isGolden ? Palette.AccentEvoGold : Palette.VfxCoreWhite, Palette.VfxCoreWhite, isBoss ? 0.36f : 0.18f, isBoss || isGolden);
                if (isBoss)
                {
                    PlayVortexBurst(pos, 4.4f, Palette.AccentEvoGold, Palette.VfxCoreWhite, 0.45f);
                    FireImpulse(0.55f);
                }
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayEnemyPop();
        }

        public void PlayMikiriFeedback(Vector3 pos)
        {
            if (_cachedPlayer == null) _cachedPlayer = FindAnyObjectByType<RedHoodController>();
            Quaternion rot = _cachedPlayer != null ? _cachedPlayer.transform.rotation : Quaternion.identity;
            Vector3 backDir = _cachedPlayer != null && _cachedPlayer.Velocity.sqrMagnitude > 0.2f
                ? -_cachedPlayer.Velocity.normalized
                : -(_cachedPlayer != null ? _cachedPlayer.FacingDirection : Vector3.forward);

            // 3 staggered cyan afterimage ghosts!
            for (int i = 0; i < 3; i++)
            {
                PlayAfterimage(pos + backDir * (i * 0.58f), rot, Palette.AccentMikiri, Palette.VfxCoreWhite, 0.24f + i * 0.06f);
            }

            PlayBurst(pos + Vector3.up * 0.5f, Palette.AccentMikiri, 20, 1.6f, 1.35f);
            PlayShockwaveRing(pos, 1.4f, 11.4f, Palette.AccentMikiri, Palette.VfxCoreWhite, 0.34f, true);
            SpawnFloatingText(pos + Vector3.up * 1.45f, "見切り！", Palette.AccentMikiri, 1.38f);
            FireImpulse(ImpulseStrengthMikiri);
            if (GameShellUI.Instance != null) GameShellUI.Instance.TriggerEdgeFlash(Palette.AccentMikiri, 0.44f, 0.26f);
            if (GameLoop.Instance != null) GameLoop.Instance.RequestHitStop(0.065f);
        }

        public void PlayLevelUpConfetti(Vector3 pos)
        {
            PlayBurst(pos + Vector3.up * 1.0f, Palette.AccentXP, 20, 1.6f, 1.35f);
            PlayBurst(pos + Vector3.up * 1.0f, Palette.RedHoodPrimary, 16, 1.4f, 1.25f);
            PlayBurst(pos + Vector3.up * 1.0f, Palette.AccentMikiri, 14, 1.5f, 1.25f);
        }

        public void PlayDamageFeedback(Vector3 pos, float dmg)
        {
            PlayBurst(pos, Palette.AccentDanger, 12, 1.1f, 1.1f);
            SpawnFloatingText(pos + Vector3.up * 0.8f, $"-{Mathf.RoundToInt(dmg)}", Palette.AccentDanger, 1.0f);
            FireImpulse(ImpulseStrengthHit);
            if (GameShellUI.Instance != null) GameShellUI.Instance.TriggerDamageVignette();
        }

        public void FireImpulse(float strength)
        {
            if (_impulseSource != null)
            {
                _impulseSource.GenerateImpulse(strength);
            }
        }
    }
}
