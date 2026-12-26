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
        private MeshRenderer _flameCrownRenderer;
        private GameObject _berryClusterRoot;
        private GameObject _thornWreathRoot;
        private GameObject _outerBrambleWreath;
        private Material _wineMat;
        private Material _hellfireMat;
        private Material _trapDiscMat;
        private Material _brambleDiscMat;
        private Material _wineFlameCrownMat;
        private Material _hellfireFlameCrownMat;
        private Material _berryBulbMat;
        private Material _evoBerryBulbMat;
        private Material _thornStemMat;
        private Material _brambleVineMat;

        void Awake()
        {
            // Mode 11: Organic spilled-wine liquid puddle with boiling bubbles & flame tongues (no geometric circles!)
            _wineMat = ToonMaterialFactory.CreateVfx(Palette.AccentWine, Palette.AccentAura, 11, 3.2f, 0.78f, 1.95f, false);
            _hellfireMat = ToonMaterialFactory.CreateVfx(Palette.AccentWine, Palette.AccentHellfire, 11, 4.6f, 0.84f, 2.25f, false);

            // Mode 12: Creeping thorny bramble tendrils & glowing toxic poison spore cells (no geometric circles!)
            _trapDiscMat = ToonMaterialFactory.CreateVfx(new Color(0.18f, 0.40f, 0.22f), Palette.AccentWine, 12, 2.4f, 0.74f, 1.75f, false);
            _brambleDiscMat = ToonMaterialFactory.CreateVfx(new Color(0.15f, 0.44f, 0.24f), Palette.AccentHeal, 12, 3.4f, 0.82f, 1.95f, false);

            // Mode 9: Subtle low 3D rising flame rim around burning wine/hellfire pools
            _wineFlameCrownMat = ToonMaterialFactory.CreateVfx(Palette.AccentDanger, Palette.AccentWine, 9, 5.4f, 0.44f, 1.95f, true);
            _hellfireFlameCrownMat = ToonMaterialFactory.CreateVfx(Palette.AccentHellfire, Palette.VfxCoreWhite, 9, 6.8f, 0.52f, 2.15f, true);

            _berryBulbMat = ToonMaterialFactory.CreateToon(Palette.RedHoodPrimary, 1.4f, 0.5f, Palette.AccentWine * 0.65f);
            _evoBerryBulbMat = ToonMaterialFactory.CreateToon(Palette.AccentWine, 1.4f, 0.55f, Palette.AccentHeal * 0.55f);
            _thornStemMat = ToonMaterialFactory.CreateToon(new Color(0.16f, 0.32f, 0.18f), 1.6f, 0.22f);
            _brambleVineMat = ToonMaterialFactory.CreateToon(new Color(0.24f, 0.16f, 0.26f), 1.7f, 0.32f, Palette.AccentHeal * 0.22f);

            var disc = new GameObject("HazardDisc");
            disc.transform.SetParent(transform, false);
            disc.transform.localPosition = new Vector3(0f, 0.038f, 0f);
            var mf = disc.AddComponent<MeshFilter>();
            mf.sharedMesh = ProceduralVfxMeshes.GetSoftDisc();
            _renderer = disc.AddComponent<MeshRenderer>();
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;

            var crown = new GameObject("FlameRimCrown");
            crown.transform.SetParent(transform, false);
            crown.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            var cmf = crown.AddComponent<MeshFilter>();
            cmf.sharedMesh = ProceduralVfxMeshes.GetImpactCrownMesh();
            _flameCrownRenderer = crown.AddComponent<MeshRenderer>();
            _flameCrownRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _flameCrownRenderer.receiveShadows = false;
            crown.SetActive(false);

            _thornWreathRoot = new GameObject("ThornVineWreath3D");
            _thornWreathRoot.transform.SetParent(transform, false);
            var wmf = _thornWreathRoot.AddComponent<MeshFilter>();
            wmf.sharedMesh = ProceduralVfxMeshes.GetThornVineRingMesh();
            var wmr = _thornWreathRoot.AddComponent<MeshRenderer>();
            wmr.sharedMaterial = _thornStemMat;
            _thornWreathRoot.SetActive(false);

            _outerBrambleWreath = new GameObject("OuterBrambleWreath3D");
            _outerBrambleWreath.transform.SetParent(transform, false);
            var omf = _outerBrambleWreath.AddComponent<MeshFilter>();
            omf.sharedMesh = ProceduralVfxMeshes.GetThornVineRingMesh();
            var omr = _outerBrambleWreath.AddComponent<MeshRenderer>();
            omr.sharedMaterial = _brambleVineMat;
            _outerBrambleWreath.SetActive(false);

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
            if (_thornWreathRoot != null) _thornWreathRoot.SetActive(false);
            if (_outerBrambleWreath != null) _outerBrambleWreath.SetActive(false);
            if (_renderer != null)
            {
                _renderer.sharedMaterial = hellfire ? _hellfireMat : _wineMat;
                _renderer.transform.localScale = new Vector3(radius, 1f, radius);
            }
            if (_flameCrownRenderer != null)
            {
                _flameCrownRenderer.gameObject.SetActive(true);
                _flameCrownRenderer.sharedMaterial = hellfire ? _hellfireFlameCrownMat : _wineFlameCrownMat;
                float crownH = hellfire ? 0.92f : 0.62f;
                _flameCrownRenderer.transform.localScale = new Vector3(radius * 0.82f, crownH, radius * 0.82f);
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

            if (_flameCrownRenderer != null) _flameCrownRenderer.gameObject.SetActive(false);
            if (_outerBrambleWreath != null) _outerBrambleWreath.SetActive(false);
            if (_berryClusterRoot != null)
            {
                _berryClusterRoot.SetActive(true);
                _berryClusterRoot.transform.localScale = Vector3.one * (evolved ? 1.25f : 1.0f);
                var bulbs = _berryClusterRoot.GetComponentsInChildren<Renderer>();
                for (int i = 0; i < bulbs.Length; i++)
                {
                    if (bulbs[i].name.StartsWith("Berry"))
                    {
                        bulbs[i].sharedMaterial = evolved ? _evoBerryBulbMat : _berryBulbMat;
                    }
                }
            }
            if (_thornWreathRoot != null)
            {
                _thornWreathRoot.SetActive(true);
                float wr = triggerRadius * 0.76f;
                _thornWreathRoot.transform.localScale = new Vector3(wr, evolved ? 1.25f : 1.0f, wr);
                _thornWreathRoot.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }
            if (_renderer != null)
            {
                _renderer.sharedMaterial = _trapDiscMat;
                _renderer.transform.localScale = new Vector3(triggerRadius, 1f, triggerRadius);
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
                    float r = _radius * (0.95f + Mathf.Sin(Time.time * 5.5f) * 0.05f);
                    _renderer.transform.localScale = new Vector3(r, 1f, r);
                }
                if (_thornWreathRoot != null)
                {
                    float wr = _radius * (0.76f + Mathf.Sin(Time.time * 6f) * 0.03f);
                    _thornWreathRoot.transform.localScale = new Vector3(wr, _evolvedTrap ? 1.25f : 1.0f, wr);
                }

                _sparkTimer -= dt;
                if (_sparkTimer <= 0f)
                {
                    _sparkTimer = 0.48f;
                    if (FeelAndVfxManager.Instance != null)
                    {
                        Color sporeCol = _evolvedTrap ? Palette.AccentHeal : Palette.AccentWine;
                        FeelAndVfxManager.Instance.PlayBurst(transform.position + Vector3.up * 0.22f, sporeCol, 3, 0.42f, 0.72f, 1.55f);
                    }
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

            float fade = Mathf.Clamp01(_remainingLife / Mathf.Min(0.6f, _totalLife));
            float pulse = 1f + Mathf.Sin(Time.time * 9f) * 0.04f;
            float curR = _radius * fade * pulse;
            if (_renderer != null)
            {
                _renderer.transform.localScale = new Vector3(curR, 1f, curR);
            }
            if (_mode == HazardZoneMode.WineFire || _mode == HazardZoneMode.Hellfire)
            {
                if (_flameCrownRenderer != null && _flameCrownRenderer.gameObject.activeSelf)
                {
                    float baseH = _mode == HazardZoneMode.Hellfire ? 0.92f : 0.62f;
                    float flicker = 0.88f + Mathf.Sin(Time.time * 17f + transform.position.x) * 0.16f;
                    _flameCrownRenderer.transform.localScale = new Vector3(curR * 0.82f, baseH * fade * flicker, curR * 0.82f);
                }
            }
            else if (_mode == HazardZoneMode.BrambleSnare)
            {
                if (_thornWreathRoot != null && _thornWreathRoot.activeSelf)
                {
                    _thornWreathRoot.transform.localScale = new Vector3(curR * 0.56f, 1.35f * fade, curR * 0.56f);
                }
                if (_outerBrambleWreath != null && _outerBrambleWreath.activeSelf)
                {
                    _outerBrambleWreath.transform.localScale = new Vector3(curR * 0.94f, 1.55f * fade, curR * 0.94f);
                }
            }

            _sparkTimer -= dt;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = _mode == HazardZoneMode.Hellfire ? 0.19f : (_mode == HazardZoneMode.WineFire ? 0.25f : 0.34f);
                if (FeelAndVfxManager.Instance != null)
                {
                    if (_mode == HazardZoneMode.WineFire)
                    {
                        FeelAndVfxManager.Instance.PlayTurbulentFirePlume(
                            transform.position + Vector3.up * 0.08f,
                            Palette.AccentDanger, Palette.AccentWine, 5, _radius * 0.62f, 0.78f, 0.88f, 1.95f);
                    }
                    else if (_mode == HazardZoneMode.Hellfire)
                    {
                        FeelAndVfxManager.Instance.PlayTurbulentFirePlume(
                            transform.position + Vector3.up * 0.08f,
                            Palette.AccentHellfire, Palette.VfxCoreWhite, 7, _radius * 0.68f, 0.95f, 1.05f, 2.25f);
                    }
                    else
                    {
                        FeelAndVfxManager.Instance.PlayTurbulentRibbonSwirl(
                            transform.position + Vector3.up * 0.18f,
                            Palette.AccentHeal, Palette.AccentWine, 4, _radius * 0.65f, 0.65f, 1.90f);
                    }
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
                FeelAndVfxManager.Instance.PlayBerryTrapDetonation(center, blastR, _evolvedTrap);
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
                if (_thornWreathRoot != null)
                {
                    _thornWreathRoot.SetActive(true);
                    _thornWreathRoot.transform.localScale = new Vector3(_radius * 0.56f, 1.35f, _radius * 0.56f);
                }
                if (_outerBrambleWreath != null)
                {
                    _outerBrambleWreath.SetActive(true);
                    _outerBrambleWreath.transform.localScale = new Vector3(_radius * 0.94f, 1.55f, _radius * 0.94f);
                    _outerBrambleWreath.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                }
            }
            else
            {
                if (_thornWreathRoot != null) _thornWreathRoot.SetActive(false);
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
