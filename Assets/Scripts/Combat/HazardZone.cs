using UnityEngine;

namespace RedHoodSurvivor
{
    public enum HazardZoneMode
    {
        WineFire,
        Hellfire,
        BerryTrap,
        BrambleSnare
    }

    /// <summary>
    /// Pooled ground hazard & trap entity supporting Granny's Wine, Vintage Hellfire,
    /// Poison-Berry Traps (contact detonation + slow), and Evolved Bramble Snare fields (snare + HP leech).
    /// </summary>
    public class HazardZone : MonoBehaviour
    {
        private HazardZoneMode _mode;
        private float _radius;
        private float _damagePerTick;
        private float _tickInterval;
        private float _tickTimer;
        private float _sparkTimer;
        private float _remainingLife;
        private float _totalLife;
        private float _armTimer;
        private bool _evolvedTrap;
        private DamageSourceId _damageSource = DamageSourceId.WeaponWine;
        private System.Action<HazardZone> _onRelease;
        private MeshRenderer _renderer;
        private MeshRenderer _crestRenderer;
        private GameObject _berryClusterRoot;
        private Material _wineMat;
        private Material _hellfireMat;
        private Material _trapDiscMat;
        private Material _brambleDiscMat;
        private Material _wineCrestMat;
        private Material _hellfireCrestMat;
        private Material _trapCrestMat;
        private Material _brambleCrestMat;
        private Material _berryBulbMat;
        private Material _thornStemMat;

        void Awake()
        {
            _wineMat = ToonMaterialFactory.CreateVfx(Palette.AccentWine, Palette.AccentHellfire, 4, 3.2f, 0.32f, 1.55f, true);
            _hellfireMat = ToonMaterialFactory.CreateVfx(Palette.AccentHellfire, Palette.VfxCoreWhite, 4, 4.4f, 0.40f, 1.75f, true);
            _trapDiscMat = ToonMaterialFactory.CreateVfx(Palette.RedHoodPrimary, Palette.AccentWine, 1, 3.6f, 0.25f, 1.38f, true);
            _brambleDiscMat = ToonMaterialFactory.CreateVfx(Palette.AccentWine, Palette.AccentHeal, 4, 3.8f, 0.26f, 1.42f, true);

            _wineCrestMat = ToonMaterialFactory.CreateVfx(Palette.AccentWine, Palette.AccentEvoGold, 8, 2.2f, 0.56f, 1.65f, true);
            _hellfireCrestMat = ToonMaterialFactory.CreateVfx(Palette.AccentHellfire, Palette.VfxCoreWhite, 8, 3.0f, 0.62f, 1.75f, true);
            _trapCrestMat = ToonMaterialFactory.CreateVfx(Palette.RedHoodPrimary, Palette.AccentEvoGold, 8, 2.6f, 0.46f, 1.50f, true);
            _brambleCrestMat = ToonMaterialFactory.CreateVfx(Palette.AccentHeal, Palette.AccentHellfire, 8, 2.8f, 0.56f, 1.65f, true);

            _berryBulbMat = ToonMaterialFactory.CreateToon(Palette.RedHoodPrimary, 1.4f, 0.5f, Palette.AccentDanger * 0.9f);
            _thornStemMat = ToonMaterialFactory.CreateToon(new Color(0.18f, 0.34f, 0.20f), 1.8f, 0.2f);

            var disc = new GameObject("HazardDisc");
            disc.transform.SetParent(transform, false);
            disc.transform.localPosition = new Vector3(0f, 0.038f, 0f);
            var mf = disc.AddComponent<MeshFilter>();
            mf.sharedMesh = ProceduralVfxMeshes.GetSoftDisc();
            _renderer = disc.AddComponent<MeshRenderer>();
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;

            var crest = new GameObject("MagicCrestDisc");
            crest.transform.SetParent(transform, false);
            crest.transform.localPosition = new Vector3(0f, 0.054f, 0f);
            var cmf = crest.AddComponent<MeshFilter>();
            cmf.sharedMesh = ProceduralVfxMeshes.GetSoftDisc();
            _crestRenderer = crest.AddComponent<MeshRenderer>();
            _crestRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _crestRenderer.receiveShadows = false;

            _berryClusterRoot = new GameObject("BerryTrapVisual");
            _berryClusterRoot.transform.SetParent(transform, false);
            BuildBerryTrapVisual(_berryClusterRoot.transform);
            _berryClusterRoot.SetActive(false);
        }

        void BuildBerryTrapVisual(Transform root)
        {
            CreateTrapPrim("ThornBase", PrimitiveType.Cylinder, root, new Vector3(0f, 0.06f, 0f), new Vector3(0.68f, 0.04f, 0.68f), _thornStemMat);
            CreateTrapPrim("BerryMain", PrimitiveType.Sphere, root, new Vector3(0f, 0.24f, 0f), new Vector3(0.32f, 0.30f, 0.32f), _berryBulbMat);
            CreateTrapPrim("BerryL", PrimitiveType.Sphere, root, new Vector3(-0.18f, 0.17f, 0.10f), new Vector3(0.24f, 0.22f, 0.24f), _berryBulbMat);
            CreateTrapPrim("BerryR", PrimitiveType.Sphere, root, new Vector3(0.18f, 0.17f, -0.08f), new Vector3(0.24f, 0.22f, 0.24f), _berryBulbMat);
        }

        static void CreateTrapPrim(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        public void Setup(Vector3 pos, float radius, float damagePerTick, float tickInterval, float duration, bool hellfire, System.Action<HazardZone> onRelease)
        {
            pos.y = 0f;
            transform.position = pos;
            _mode = hellfire ? HazardZoneMode.Hellfire : HazardZoneMode.WineFire;
            _radius = radius;
            _damagePerTick = damagePerTick;
            _tickInterval = Mathf.Max(0.12f, tickInterval);
            _tickTimer = 0.05f;
            _sparkTimer = 0.12f;
            _remainingLife = duration;
            _totalLife = Mathf.Max(0.1f, duration);
            _armTimer = 0f;
            _evolvedTrap = false;
            _damageSource = DamageSourceId.WeaponWine;
            _onRelease = onRelease;

            if (_berryClusterRoot != null) _berryClusterRoot.SetActive(false);
            if (_renderer != null)
            {
                _renderer.sharedMaterial = hellfire ? _hellfireMat : _wineMat;
                _renderer.transform.localScale = new Vector3(radius, 1f, radius);
            }
            if (_crestRenderer != null)
            {
                _crestRenderer.sharedMaterial = hellfire ? _hellfireCrestMat : _wineCrestMat;
                _crestRenderer.transform.localScale = new Vector3(radius * 0.96f, 1f, radius * 0.96f);
            }
        }

        public void SetupBerryTrap(Vector3 pos, float triggerRadius, float blastDamage, bool evolved, System.Action<HazardZone> onRelease)
        {
            pos.y = 0f;
            transform.position = pos;
            _mode = HazardZoneMode.BerryTrap;
            _radius = triggerRadius;
            _damagePerTick = blastDamage;
            _tickInterval = 0.08f;
            _tickTimer = 0.08f;
            _sparkTimer = 0.30f;
            _remainingLife = 9.0f;
            _totalLife = 9.0f;
            _armTimer = 0.14f;
            _evolvedTrap = evolved;
            _damageSource = DamageSourceId.WeaponBerryTrap;
            _onRelease = onRelease;

            if (_berryClusterRoot != null)
            {
                _berryClusterRoot.SetActive(true);
                _berryClusterRoot.transform.localScale = Vector3.one * (evolved ? 1.25f : 1.0f);
            }
            if (_renderer != null)
            {
                _renderer.sharedMaterial = _trapDiscMat;
                _renderer.transform.localScale = new Vector3(triggerRadius, 1f, triggerRadius);
            }
            if (_crestRenderer != null)
            {
                _crestRenderer.sharedMaterial = _trapCrestMat;
                _crestRenderer.transform.localScale = new Vector3(triggerRadius * 0.94f, 1f, triggerRadius * 0.94f);
            }
        }

        void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing) return;

            float dt = Time.deltaTime;
            _remainingLife -= dt;

            if (_mode == HazardZoneMode.BerryTrap)
            {
                if (_remainingLife <= 0f)
                {
                    DetonateBerryTrap();
                    return;
                }

                if (_armTimer > 0f) _armTimer -= dt;
                float bob = 1f + Mathf.Sin(Time.time * 8f) * 0.08f;
                if (_berryClusterRoot != null)
                {
                    _berryClusterRoot.transform.localScale = Vector3.one * ((_evolvedTrap ? 1.25f : 1.0f) * bob);
                }
                if (_renderer != null)
                {
                    float r = _radius * (0.95f + Mathf.Sin(Time.time * 7f) * 0.06f);
                    _renderer.transform.localScale = new Vector3(r, 1f, r);
                }
                if (_crestRenderer != null)
                {
                    float r = _radius * 0.94f;
                    _crestRenderer.transform.localScale = new Vector3(r, 1f, r);
                    _crestRenderer.transform.Rotate(Vector3.up, 34f * dt, Space.Self);
                }

                if (_armTimer <= 0f)
                {
                    _tickTimer -= dt;
                    if (_tickTimer <= 0f)
                    {
                        _tickTimer = 0.08f;
                        if (HasWolfInTrapRadius())
                        {
                            DetonateBerryTrap();
                        }
                    }
                }
                return;
            }

            if (_remainingLife <= 0f)
            {
                _onRelease?.Invoke(this);
                return;
            }

            if (_renderer != null)
            {
                float fade = Mathf.Clamp01(_remainingLife / Mathf.Min(0.6f, _totalLife));
                float pulse = 1f + Mathf.Sin(Time.time * 9f) * 0.04f;
                float r = _radius * fade * pulse;
                _renderer.transform.localScale = new Vector3(r, 1f, r);
                if (_crestRenderer != null)
                {
                    _crestRenderer.transform.localScale = new Vector3(r * 0.96f, 1f, r * 0.96f);
                    _crestRenderer.transform.Rotate(Vector3.up, 42f * dt, Space.Self);
                }
            }

            _sparkTimer -= dt;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = _mode == HazardZoneMode.Hellfire ? 0.24f : 0.36f;
                if (FeelAndVfxManager.Instance != null)
                {
                    Vector2 rnd = UnityEngine.Random.insideUnitCircle * (_radius * 0.72f);
                    Color c = _mode == HazardZoneMode.BrambleSnare
                        ? Palette.AccentHeal
                        : (_mode == HazardZoneMode.Hellfire ? Palette.AccentHellfire : Palette.AccentWine);
                    FeelAndVfxManager.Instance.PlayStarGlitter(transform.position + new Vector3(rnd.x, 0.22f, rnd.y), c, 3, 0.35f, 0.80f);
                }
            }

            _tickTimer -= dt;
            if (_tickTimer <= 0f)
            {
                _tickTimer = _tickInterval;
                ApplyZoneDamage();
            }
        }

        bool HasWolfInTrapRadius()
        {
            if (EnemyManager.Instance == null) return false;
            var wolves = EnemyManager.Instance.ActiveWolves;
            Vector3 center = transform.position;
            for (int i = 0; i < wolves.Count; i++)
            {
                var w = wolves[i];
                if (w == null || w.IsDead) continue;
                Vector3 d = w.transform.position - center;
                d.y = 0f;
                float r = _radius * 0.95f + w.HitRadius;
                if (d.sqrMagnitude <= r * r) return true;
            }
            return false;
        }

        void DetonateBerryTrap()
        {
            Vector3 center = transform.position;
            float blastR = _radius * 1.65f;
            float blastDmg = _damagePerTick;
            var combat = AutoAttackController.ActiveInstance;
            bool hotSpice = combat != null && combat.HasRelic(RelicKind.RelicHotSpice);

            if (FeelAndVfxManager.Instance != null)
            {
                Color c = _evolvedTrap ? Palette.AccentWine : Palette.RedHoodPrimary;
                FeelAndVfxManager.Instance.PlayMagicCircle(center, 0.8f, blastR * 2.0f, c, Palette.AccentHeal, 0.34f, 165f);
                FeelAndVfxManager.Instance.PlayImpactCrown(center, 0.7f, blastR * 1.5f, 1.35f, c, Palette.VfxCoreWhite, 0.24f);
                FeelAndVfxManager.Instance.PlayDistortionWave(center, 0.7f, blastR * 2.1f, 0.24f, c);
                FeelAndVfxManager.Instance.PlayDirectionalSparks(center + Vector3.up * 0.4f, Vector3.zero, c, 12, 1.15f, 1.0f);
                FeelAndVfxManager.Instance.PlayStarGlitter(center + Vector3.up * 0.5f, Palette.AccentHeal, 7, blastR * 0.45f, 1.0f);
                FeelAndVfxManager.Instance.PlayLightFlash(center, c, 4.6f, blastR * 2.3f, 0.18f);
                FeelAndVfxManager.Instance.PlayGroundScorch(center, blastR * 0.78f, Palette.AccentWine, 1.1f);
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayExplosion(center);

            if (EnemyManager.Instance != null)
            {
                var wolves = EnemyManager.Instance.ActiveWolves;
                for (int i = wolves.Count - 1; i >= 0; i--)
                {
                    if (i >= wolves.Count) continue;
                    var w = wolves[i];
                    if (w == null || w.IsDead) continue;
                    Vector3 d = w.transform.position - center;
                    d.y = 0f;
                    float r = blastR + w.HitRadius;
                    if (d.sqrMagnitude <= r * r)
                    {
                        w.ApplySlow(0.45f, 3.8f);
                        if (hotSpice) w.ApplyVulnerable(5f);
                        bool isCrit = false;
                        float finalDmg = combat != null ? combat.ComputeFinalHitDamage(w, blastDmg, out isCrit) : blastDmg;
                        Vector3 push = d.sqrMagnitude > 0.001f ? d.normalized : Vector3.forward;
                        w.ApplyDamage(finalDmg, push, 7.5f, true, isCrit, _damageSource);
                    }
                }
            }

            if (_berryClusterRoot != null) _berryClusterRoot.SetActive(false);

            if (_evolvedTrap)
            {
                _mode = HazardZoneMode.BrambleSnare;
                _radius = blastR * 0.92f;
                _damagePerTick = blastDmg * 0.34f;
                _tickInterval = 0.45f;
                _tickTimer = 0.35f;
                _remainingLife = 3.4f;
                _totalLife = 3.4f;
                if (_renderer != null)
                {
                    _renderer.sharedMaterial = _brambleDiscMat;
                    _renderer.transform.localScale = new Vector3(_radius, 1f, _radius);
                }
                if (_crestRenderer != null)
                {
                    _crestRenderer.sharedMaterial = _brambleCrestMat;
                    _crestRenderer.transform.localScale = new Vector3(_radius * 0.96f, 1f, _radius * 0.96f);
                }
            }
            else
            {
                _onRelease?.Invoke(this);
            }
        }

        void ApplyZoneDamage()
        {
            if (EnemyManager.Instance == null) return;
            var wolves = EnemyManager.Instance.ActiveWolves;
            Vector3 center = transform.position;
            var combat = AutoAttackController.ActiveInstance;
            bool hotSpice = combat != null && combat.HasRelic(RelicKind.RelicHotSpice);
            bool hitAny = false;

            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                if (w == null || w.IsDead) continue;
                Vector3 delta = w.transform.position - center;
                delta.y = 0f;
                float r = _radius + w.HitRadius;
                if (delta.sqrMagnitude <= r * r)
                {
                    if (_mode == HazardZoneMode.BrambleSnare)
                    {
                        w.ApplySlow(0.38f, 0.85f);
                    }
                    else if (hotSpice)
                    {
                        w.ApplySlow(0.75f, 5f);
                    }
                    if (hotSpice) w.ApplyVulnerable(5f);

                    Vector3 push = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector3.forward;
                    float kb = _mode == HazardZoneMode.BrambleSnare ? 0.5f : 1.5f;
                    w.ApplyDamage(_damagePerTick, push, kb, true, false, _damageSource);
                    hitAny = true;
                }
            }

            if (hitAny && _mode == HazardZoneMode.BrambleSnare && combat != null)
            {
                combat.NotifyBrambleLeech();
            }
        }
    }
}
