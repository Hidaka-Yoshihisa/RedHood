using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Pooled wolf entity supporting 9 distinct enemy archetypes (Swarm Pups, Lungers, Armored Brutes,
    /// weaving Shadow Stalkers, medium-range Howler Shamans, chest-dropping Golden Wolves, Mid-Boss & Alpha Boss).
    /// </summary>
    public class WolfEntity : MonoBehaviour
    {
        public enum AiPhase { Chase, Windup, Lunge }

        public WolfKind Kind { get; private set; }
        public float MaxHp { get; private set; }
        public float CurrentHp { get; private set; }
        public float MoveSpeed { get; private set; }
        public float ContactDamage { get; private set; }
        public float HitRadius { get; private set; }
        public int XpReward { get; private set; }
        public AiPhase Phase { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsMidBoss => Kind == WolfKind.LumberBruteMidBoss
                              || Kind == WolfKind.GrannyMidBoss
                              || Kind == WolfKind.TwinFangMidBoss;
        public bool IsBoss => IsMidBoss || Kind == WolfKind.AlphaBoss;
        public bool IsEliteOrBoss => IsBoss
                                  || Kind == WolfKind.ArmoredBrute
                                  || Kind == WolfKind.HowlerShaman
                                  || Kind == WolfKind.GoldenTreasureWolf
                                  || Kind == WolfKind.PackBannerLeader
                                  || Kind == WolfKind.FrostHound
                                  || Kind == WolfKind.ReaperWolf;
        public bool IsDangerActive => Phase == AiPhase.Windup || Phase == AiPhase.Lunge;
        public bool IsLunging => Phase == AiPhase.Lunge && !IsDead;
        public bool IsStunned => _stunTimer > 0f;
        public bool IsVulnerable => _vulnTimer > 0f;
        public bool HasCommanderBuff => _commanderBuffTimer > 0f;
        public Vector3 KnockbackVelocity => _knockbackVel;
        public bool IsFlyingFromKnockback => _knockbackVel.sqrMagnitude > 18f;
        public float BilliardCooldown { get; set; }

        public float TelegraphHalfWidth => Kind switch
        {
            WolfKind.LumberBruteMidBoss => HitRadius * 2.25f,
            WolfKind.FrostHound => HitRadius * 0.88f,
            _ => HitRadius
        };

        public float EffectiveLungeHitRadius => Kind == WolfKind.LumberBruteMidBoss
            ? TelegraphHalfWidth * 0.72f
            : HitRadius;

        public float LungeSpeed => Kind switch
        {
            WolfKind.FrostHound => 22.5f,
            WolfKind.ReaperWolf => 20.6f,
            WolfKind.TwinFangMidBoss => 20.2f,
            WolfKind.AlphaBoss => 20f,
            WolfKind.ShadowStalker => 18.8f,
            WolfKind.HowlerShaman => 17.5f,
            WolfKind.LumberBruteMidBoss => 17.2f,
            _ => 16.2f
        };

        public float LungeDuration => Kind switch
        {
            WolfKind.FrostHound => 0.60f,
            WolfKind.AlphaBoss => 0.56f,
            WolfKind.HowlerShaman => 0.52f,
            WolfKind.LumberBruteMidBoss => 0.52f,
            WolfKind.TwinFangMidBoss => 0.50f,
            WolfKind.ReaperWolf => 0.48f,
            _ => 0.45f
        };

        public float LungeDistance => LungeSpeed * LungeDuration;
        public Vector3 LungeStartPos { get; private set; }
        public Vector3 LungeDir => _lungeDir;
        public Vector3 PrevPosition { get; private set; }
        public bool PlayerWasInTelegraph { get; private set; }
        public bool HitPlayerThisLunge { get; private set; }
        public bool HasBeenGrazedThisLunge { get; set; }

        private WolfRig _rig;
        private WolfKind _builtKind;
        private bool _hasVisual;
        private Vector3 _knockbackVel;
        private Vector3 _lungeDir;
        private float _phaseTimer;
        private float _lungeCooldown;
        private float _animTime;
        private float _weaveSeed;
        private float _hitFlashTimer;
        private Color _hitFlashColor = Palette.VfxCoreWhite;
        private float _stunTimer;
        private float _slowTimer;
        private float _slowFactor = 1f;
        private float _vulnTimer;
        private float _bleedTimer;
        private float _bleedTickTimer;
        private float _bleedDps;
        private float _commanderBuffTimer;
        private float _auraPulseTimer;
        private float _auraRingVfxTimer;
        private float _shadowBlinkTimer;
        private float _bossEntranceGuardTimer;
        private Renderer[] _bodyRenderers;
        private MaterialPropertyBlock _hitMpb;
        private bool _flashApplied;
        private static readonly int EmissionColorProp = Shader.PropertyToID("_EmissionColor");
        private System.Action<WolfEntity> _onKilled;

        public void Initialize(WolfKind kind, float hpScale, float speedMult, float dmgMult, System.Action<WolfEntity> onKilled)
        {
            Kind = kind;
            _onKilled = onKilled;
            IsDead = false;
            Phase = AiPhase.Chase;
            _knockbackVel = Vector3.zero;
            _lungeCooldown = UnityEngine.Random.Range(1.8f, 3.6f);
            _weaveSeed = UnityEngine.Random.Range(0f, 10f);
            _hitFlashTimer = 0f;
            _stunTimer = 0f;
            _slowTimer = 0f;
            _slowFactor = 1f;
            _vulnTimer = 0f;
            _bleedTimer = 0f;
            _bleedTickTimer = 0f;
            _bleedDps = 0f;
            _commanderBuffTimer = 0f;
            _auraPulseTimer = 0.2f;
            _auraRingVfxTimer = 0.4f;
            _shadowBlinkTimer = UnityEngine.Random.Range(2.0f, 3.2f);
            _bossEntranceGuardTimer = (kind == WolfKind.AlphaBoss || kind == WolfKind.LumberBruteMidBoss || kind == WolfKind.GrannyMidBoss || kind == WolfKind.TwinFangMidBoss) ? 1.8f : 0f;
            BilliardCooldown = 0f;
            PlayerWasInTelegraph = false;
            HitPlayerThisLunge = false;
            HasBeenGrazedThisLunge = false;
            LungeStartPos = transform.position;
            PrevPosition = transform.position;

            if (!_hasVisual || _builtKind != kind)
            {
                ClearVisualChildren();
                _rig = WolfVisualBuilder.BuildVisual(transform, kind);
                _builtKind = kind;
                _hasVisual = true;
                CacheBodyRenderers();
            }
            if (_hitMpb == null) _hitMpb = new MaterialPropertyBlock();
            ClearHitFlashEmission();

            switch (kind)
            {
                case WolfKind.SwarmPup:
                    MaxHp = 13f * hpScale;
                    MoveSpeed = 5.3f * speedMult;
                    ContactDamage = 7f * dmgMult;
                    HitRadius = 0.48f;
                    XpReward = 1;
                    break;

                case WolfKind.Lunge:
                    MaxHp = 34f * hpScale;
                    MoveSpeed = 4.6f * speedMult;
                    ContactDamage = 13f * dmgMult;
                    HitRadius = 0.72f;
                    XpReward = 3;
                    break;

                case WolfKind.ArmoredBrute:
                    MaxHp = 96f * hpScale;
                    MoveSpeed = 3.2f * speedMult;
                    ContactDamage = 18f * dmgMult;
                    HitRadius = 0.96f;
                    XpReward = 7;
                    break;

                case WolfKind.ShadowStalker:
                    MaxHp = 42f * hpScale;
                    MoveSpeed = 5.5f * speedMult;
                    ContactDamage = 15f * dmgMult;
                    HitRadius = 0.68f;
                    XpReward = 4;
                    break;

                case WolfKind.HowlerShaman:
                    MaxHp = 64f * hpScale;
                    MoveSpeed = 4.2f * speedMult;
                    ContactDamage = 16f * dmgMult;
                    HitRadius = 0.80f;
                    XpReward = 5;
                    break;

                case WolfKind.GoldenTreasureWolf:
                    MaxHp = 135f * hpScale;
                    MoveSpeed = 4.5f * speedMult;
                    ContactDamage = 12f * dmgMult;
                    HitRadius = 0.85f;
                    XpReward = 16;
                    break;

                case WolfKind.GrannyMidBoss:
                    MaxHp = 3000f * hpScale;
                    MoveSpeed = 4.2f * speedMult;
                    ContactDamage = 22f * dmgMult;
                    HitRadius = 1.45f;
                    XpReward = 28;
                    break;

                case WolfKind.LumberBruteMidBoss:
                    MaxHp = 2200f * hpScale;
                    MoveSpeed = 3.9f * speedMult;
                    ContactDamage = 24f * dmgMult;
                    HitRadius = 1.52f;
                    XpReward = 28;
                    break;

                case WolfKind.TwinFangMidBoss:
                    MaxHp = 2150f * hpScale;
                    MoveSpeed = 5.1f * speedMult;
                    ContactDamage = 20f * dmgMult;
                    HitRadius = 1.25f;
                    XpReward = 20;
                    break;

                case WolfKind.BomberPup:
                    MaxHp = 19f * hpScale;
                    MoveSpeed = 5.6f * speedMult;
                    ContactDamage = 15f * dmgMult;
                    HitRadius = 0.56f;
                    XpReward = 3;
                    break;

                case WolfKind.PackBannerLeader:
                    MaxHp = 88f * hpScale;
                    MoveSpeed = 3.8f * speedMult;
                    ContactDamage = 16f * dmgMult;
                    HitRadius = 0.88f;
                    XpReward = 8;
                    break;

                case WolfKind.FrostHound:
                    MaxHp = 54f * hpScale;
                    MoveSpeed = 4.5f * speedMult;
                    ContactDamage = 15f * dmgMult;
                    HitRadius = 0.74f;
                    XpReward = 5;
                    break;

                case WolfKind.ReaperWolf:
                    MaxHp = 78f * hpScale;
                    MoveSpeed = 5.4f * speedMult;
                    ContactDamage = 19f * dmgMult;
                    HitRadius = 0.76f;
                    XpReward = 7;
                    break;

                case WolfKind.AlphaBoss:
                    MaxHp = 11500f * hpScale;
                    MoveSpeed = 4.9f * speedMult;
                    ContactDamage = 28f * dmgMult;
                    HitRadius = 1.85f;
                    XpReward = 80;
                    break;

                default:
                    MaxHp = 22f * hpScale;
                    MoveSpeed = 3.9f * speedMult;
                    ContactDamage = 10f * dmgMult;
                    HitRadius = 0.64f;
                    XpReward = 2;
                    break;
            }
            CurrentHp = MaxHp;

            if (_rig != null && _rig.TelegraphLine != null)
            {
                _rig.TelegraphLine.gameObject.SetActive(false);
                _rig.TelegraphLine.localPosition = new Vector3(0f, 0.03f, LungeDistance * 0.5f);
                _rig.TelegraphLine.localScale = new Vector3(TelegraphHalfWidth * 2f, 0.02f, LungeDistance);
            }
        }

        public void SyncInitialLungeCooldown(float seconds)
        {
            _lungeCooldown = seconds;
        }

        public void ApplyStun(float seconds)
        {
            if (IsDead || seconds <= 0f) return;
            float dur = IsBoss ? seconds * 0.45f : seconds;
            _stunTimer = Mathf.Max(_stunTimer, dur);
            if (Phase == AiPhase.Windup)
            {
                Phase = AiPhase.Chase;
                _lungeCooldown = Mathf.Max(_lungeCooldown, 1.4f);
                if (_rig != null && _rig.TelegraphLine != null) _rig.TelegraphLine.gameObject.SetActive(false);
            }
        }

        public void ApplySlow(float speedMultiplier, float seconds)
        {
            if (IsDead || seconds <= 0f) return;
            float clamped = Mathf.Clamp(speedMultiplier, 0.35f, 1f);
            if (_slowTimer <= 0f || clamped < _slowFactor)
            {
                _slowFactor = clamped;
            }
            _slowTimer = Mathf.Max(_slowTimer, seconds);
        }

        public void ApplyVulnerable(float seconds)
        {
            if (IsDead || seconds <= 0f) return;
            _vulnTimer = Mathf.Max(_vulnTimer, seconds);
        }

        public void ApplyBleed(float dps, float seconds)
        {
            if (IsDead || seconds <= 0f || dps <= 0f) return;
            _bleedDps = Mathf.Max(_bleedDps, dps);
            _bleedTimer = Mathf.Max(_bleedTimer, seconds);
            if (_bleedTickTimer <= 0f) _bleedTickTimer = 0.35f;
        }

        public void ApplyCommanderBuff(float seconds)
        {
            if (IsDead || seconds <= 0f) return;
            _commanderBuffTimer = Mathf.Max(_commanderBuffTimer, seconds);
        }

        void ClearVisualChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
            _bodyRenderers = null;
        }

        void CacheBodyRenderers()
        {
            var list = new System.Collections.Generic.List<Renderer>(12);
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (_rig != null && _rig.TelegraphLine != null && r.transform.IsChildOf(_rig.TelegraphLine)) continue;
                list.Add(r);
            }
            _bodyRenderers = list.ToArray();
        }

        void ApplyHitFlashEmission(Color emission)
        {
            if (_bodyRenderers == null || _hitMpb == null) return;
            for (int i = 0; i < _bodyRenderers.Length; i++)
            {
                var r = _bodyRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_hitMpb);
                _hitMpb.SetColor(EmissionColorProp, emission);
                r.SetPropertyBlock(_hitMpb);
            }
            _flashApplied = true;
        }

        void ClearHitFlashEmission()
        {
            if (!_flashApplied || _bodyRenderers == null || _hitMpb == null) return;
            for (int i = 0; i < _bodyRenderers.Length; i++)
            {
                var r = _bodyRenderers[i];
                if (r == null) continue;
                r.SetPropertyBlock(null);
            }
            _flashApplied = false;
        }

        public void TickWolf(float dt, RedHoodController player)
        {
            if (IsDead || player == null) return;

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            Vector3 dir = dist > 0.001f ? toPlayer / dist : Vector3.forward;

            float baseScale = (_rig != null && _rig.BasePivotScale > 0.01f)
                ? _rig.BasePivotScale
                : WolfVisualBuilder.GetScaleForKind(Kind);
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= dt;
                float flashU = Mathf.Clamp01(_hitFlashTimer / 0.085f);
                if (_rig != null && _rig.BodyPivot != null)
                {
                    float pulse = _rig.UsesBipedModel ? 0.075f : 0.14f;
                    _rig.BodyPivot.localScale = Vector3.one * baseScale * (1f + pulse * flashU);
                }
                ApplyHitFlashEmission(_hitFlashColor * flashU);
            }
            else
            {
                if (_rig != null && _rig.BodyPivot != null)
                {
                    _rig.BodyPivot.localScale = Vector3.one * baseScale;
                }
                if (_flashApplied) ClearHitFlashEmission();
            }

            if (_knockbackVel.sqrMagnitude > 0.01f)
            {
                transform.position += _knockbackVel * dt;
                _knockbackVel = Vector3.Lerp(_knockbackVel, Vector3.zero, 1f - Mathf.Exp(-10f * dt));
            }

            if (BilliardCooldown > 0f) BilliardCooldown -= dt;
            if (_vulnTimer > 0f) _vulnTimer -= dt;
            if (_commanderBuffTimer > 0f) _commanderBuffTimer -= dt;
            if (_slowTimer > 0f)
            {
                _slowTimer -= dt;
                if (_slowTimer <= 0f) _slowFactor = 1f;
            }

            if (_bleedTimer > 0f)
            {
                _bleedTimer -= dt;
                _bleedTickTimer -= dt;
                if (_bleedTickTimer <= 0f)
                {
                    _bleedTickTimer = 0.45f;
                    ApplyDamage(_bleedDps * 0.45f, Vector3.zero, 0f, true, false, DamageSourceId.WeaponSilverShears);
                    if (IsDead) return;
                    if (FeelAndVfxManager.Instance != null)
                    {
                        FeelAndVfxManager.Instance.PlayBurst(transform.position + Vector3.up * 0.55f, Palette.RedHoodPrimary, 4, 0.8f, 0.7f, 1.8f);
                    }
                }
            }

            if (Kind == WolfKind.PackBannerLeader && _stunTimer <= 0f && EnemyManager.Instance != null)
            {
                _auraPulseTimer -= dt;
                _auraRingVfxTimer -= dt;
                if (_auraPulseTimer <= 0f)
                {
                    _auraPulseTimer = 0.45f;
                    var wolves = EnemyManager.Instance.ActiveWolves;
                    float rSq = 6.5f * 6.5f;
                    Vector3 myPos = transform.position;
                    for (int i = 0; i < wolves.Count; i++)
                    {
                        var ally = wolves[i];
                        if (ally == null || ally.IsDead) continue;
                        Vector3 d = ally.transform.position - myPos;
                        d.y = 0f;
                        if (d.sqrMagnitude <= rSq) ally.ApplyCommanderBuff(0.75f);
                    }
                }
                if (_auraRingVfxTimer <= 0f)
                {
                    _auraRingVfxTimer = 1.85f;
                    if (FeelAndVfxManager.Instance != null)
                    {
                        FeelAndVfxManager.Instance.PlayShockwaveRing(transform.position, 0.9f, 6.4f, Palette.AccentAura, Palette.RedHoodPrimary, 0.30f);
                    }
                }
            }

            if (_bossEntranceGuardTimer > 0f) _bossEntranceGuardTimer -= dt;

            if (_stunTimer > 0f)
            {
                _stunTimer -= dt;
                ClampWolfToArena(player);
                AnimateGait(dt, 0.05f, baseScale);
                return;
            }

            float effectiveSpeed = MoveSpeed * _slowFactor * (_commanderBuffTimer > 0f ? 1.25f : 1f);

            bool canTelegraph = Kind == WolfKind.Lunge
                             || Kind == WolfKind.ShadowStalker
                             || Kind == WolfKind.HowlerShaman
                             || Kind == WolfKind.FrostHound
                             || Kind == WolfKind.ReaperWolf
                             || Kind == WolfKind.LumberBruteMidBoss
                             || Kind == WolfKind.GrannyMidBoss
                             || Kind == WolfKind.TwinFangMidBoss
                             || Kind == WolfKind.AlphaBoss;

            if (Phase == AiPhase.Chase)
            {
                _lungeCooldown -= dt;
                Vector3 moveDir = dir;

                if (Kind == WolfKind.ReaperWolf)
                {
                    _shadowBlinkTimer -= dt;
                    if (_shadowBlinkTimer <= 0f && dist > 4.6f)
                    {
                        _shadowBlinkTimer = 4.6f;
                        Vector3 oldPos = transform.position;
                        Vector3 flankSide = Vector3.Cross(Vector3.up, player.FacingDirection) * ((_weaveSeed > 5f) ? 1f : -1f);
                        Vector3 blinkPos = player.transform.position - player.FacingDirection * 3.8f + flankSide * 2.8f;
                        blinkPos.y = 0f;
                        float lim = Mathf.Max(4f, player.ArenaRadius - 0.8f);
                        if (blinkPos.sqrMagnitude > lim * lim) blinkPos = blinkPos.normalized * lim;
                        transform.position = blinkPos;

                        if (FeelAndVfxManager.Instance != null)
                        {
                            FeelAndVfxManager.Instance.PlayBurst(oldPos + Vector3.up * 0.5f, Palette.AccentHellfire, 10, 1.1f, 1.0f, 2.0f);
                            FeelAndVfxManager.Instance.PlayBurst(blinkPos + Vector3.up * 0.5f, Palette.AccentDanger, 12, 1.2f, 1.05f, 2.1f);
                            FeelAndVfxManager.Instance.PlayShockwaveRing(blinkPos, 0.4f, 3.2f, Palette.AccentDanger, Palette.AccentHellfire, 0.20f);
                        }

                        Vector3 postBlinkToPlayer = player.transform.position - blinkPos;
                        postBlinkToPlayer.y = 0f;
                        dist = postBlinkToPlayer.magnitude;
                        dir = dist > 0.001f ? postBlinkToPlayer / dist : Vector3.forward;
                        _lungeCooldown = 0f;
                    }
                }

                if (Kind == WolfKind.ShadowStalker && dist > 2.6f)
                {
                    Vector3 perp = Vector3.Cross(Vector3.up, dir);
                    float weave = Mathf.Sin((Time.time + _weaveSeed) * 4.8f) * 0.65f;
                    moveDir = (dir + perp * weave).normalized;
                }
                else if (Kind == WolfKind.HowlerShaman && dist < 7.8f && dist > 3.2f)
                {
                    Vector3 perp = Vector3.Cross(Vector3.up, dir) * ((_weaveSeed > 5f) ? 1f : -1f);
                    moveDir = (dir * 0.35f + perp * 0.85f).normalized;
                }
                else if (Kind == WolfKind.FrostHound && dist < 9.5f && dist > 3.4f)
                {
                    Vector3 perp = Vector3.Cross(Vector3.up, dir) * ((_weaveSeed > 5f) ? 1f : -1f);
                    float radial = dist < 5.6f ? -0.45f : 0.20f;
                    moveDir = (dir * radial + perp * 0.90f).normalized;
                }

                transform.position += moveDir * (effectiveSpeed * dt);
                FaceDirection(dir, dt);

                float triggerRange = Kind == WolfKind.FrostHound ? 13.5f : (Kind == WolfKind.HowlerShaman ? 12.0f : 10.8f);
                if (canTelegraph && _lungeCooldown <= 0f && dist < triggerRange && dist > 2.0f)
                {
                    Phase = AiPhase.Windup;
                    _phaseTimer = Kind switch
                    {
                        WolfKind.ReaperWolf => 0.56f,
                        WolfKind.ShadowStalker => 0.58f,
                        WolfKind.TwinFangMidBoss => 0.62f,
                        WolfKind.AlphaBoss => 0.64f,
                        WolfKind.FrostHound => 0.72f,
                        WolfKind.HowlerShaman => 0.76f,
                        WolfKind.LumberBruteMidBoss => 0.88f,
                        _ => 0.82f
                    };
                    _lungeDir = dir;
                    transform.rotation = Quaternion.LookRotation(_lungeDir, Vector3.up);
                    LungeStartPos = transform.position;
                    PrevPosition = transform.position;
                    HitPlayerThisLunge = false;
                    HasBeenGrazedThisLunge = false;
                    PlayerWasInTelegraph = IsPointInTelegraph(player.transform.position);
                    if (_rig != null && _rig.TelegraphLine != null) _rig.TelegraphLine.gameObject.SetActive(true);
                }
            }
            else if (Phase == AiPhase.Windup)
            {
                if (!PlayerWasInTelegraph && IsPointInTelegraph(player.transform.position))
                {
                    PlayerWasInTelegraph = true;
                }
                _phaseTimer -= dt;
                if (_phaseTimer <= 0f)
                {
                    Phase = AiPhase.Lunge;
                    _phaseTimer = LungeDuration;
                    LungeStartPos = transform.position;
                    PrevPosition = transform.position;
                    if (_rig != null && _rig.TelegraphLine != null) _rig.TelegraphLine.gameObject.SetActive(false);
                    if (Kind == WolfKind.FrostHound && FeelAndVfxManager.Instance != null)
                    {
                        FeelAndVfxManager.Instance.PlayBurst(transform.position + Vector3.up * 0.5f, Palette.AccentMikiri, 10, 1.3f, 0.95f, 2.0f);
                    }
                }
            }
            else if (Phase == AiPhase.Lunge)
            {
                PrevPosition = transform.position;
                transform.position += _lungeDir * (LungeSpeed * dt);
                _phaseTimer -= dt;
                if (_phaseTimer <= 0f)
                {
                    if (Kind == WolfKind.LumberBruteMidBoss && FeelAndVfxManager.Instance != null)
                    {
                        FeelAndVfxManager.Instance.PlayShockwaveRing(transform.position, 1.0f, 5.8f, Palette.AccentDanger, Palette.VfxCoreWhite, 0.25f);
                        FeelAndVfxManager.Instance.PlayGroundScorch(transform.position, 2.4f, Palette.AccentDanger, 1.1f);
                    }
                    Phase = AiPhase.Chase;
                    _lungeCooldown = Kind switch
                    {
                        WolfKind.TwinFangMidBoss => 2.2f,
                        WolfKind.ReaperWolf => 2.3f,
                        WolfKind.ShadowStalker => 2.3f,
                        WolfKind.AlphaBoss => 2.3f,
                        WolfKind.FrostHound => 2.6f,
                        WolfKind.LumberBruteMidBoss => 2.8f,
                        WolfKind.HowlerShaman => 2.9f,
                        _ => 3.3f
                    };
                }
            }

            ClampWolfToArena(player);

            AnimateGait(dt, Phase == AiPhase.Windup ? 0.2f : 1f, baseScale);

            float hitSum = (Phase == AiPhase.Lunge ? EffectiveLungeHitRadius : HitRadius) + 0.45f;
            float playerDistSq = Phase == AiPhase.Lunge
                ? DistanceSqPointToSegmentXZ(player.transform.position, PrevPosition, transform.position)
                : (player.transform.position - transform.position).sqrMagnitude;

            if (playerDistSq <= hitSum * hitSum)
            {
                if (Phase == AiPhase.Lunge) HitPlayerThisLunge = true;
                if (player.CanTakeDamage)
                {
                    player.TakeDamage(ContactDamage);
                    var combat = player.GetComponent<AutoAttackController>();
                    if (combat != null && combat.ContactThornsDamage > 0.1f)
                    {
                        ApplyDamage(combat.ContactThornsDamage, -dir, 9f);
                    }
                    if (Kind == WolfKind.BomberPup && !IsDead)
                    {
                        ApplyDamage(CurrentHp + 999f, -dir, 6f, false, false);
                    }
                }
            }
        }

        void ClampWolfToArena(RedHoodController player)
        {
            Vector3 p = transform.position;
            p.y = 0f;
            float maxR = Mathf.Max(4f, player.ArenaRadius - 0.3f);
            if (p.sqrMagnitude > maxR * maxR)
            {
                p = p.normalized * maxR;
            }
            transform.position = p;
        }

        public bool IsPointInTelegraph(Vector3 point)
        {
            Vector3 rel = point - LungeStartPos;
            rel.y = 0f;
            Vector3 dir = _lungeDir.sqrMagnitude > 0.001f ? _lungeDir : transform.forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return false;
            dir.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            float along = Vector3.Dot(rel, dir);
            float perp = Mathf.Abs(Vector3.Dot(rel, right));
            return along >= -HitRadius && along <= LungeDistance + HitRadius && perp <= TelegraphHalfWidth + 0.45f;
        }

        static float DistanceSqPointToSegmentXZ(Vector3 p, Vector3 a, Vector3 b)
        {
            p.y = 0f; a.y = 0f; b.y = 0f;
            Vector3 ab = b - a;
            float abSq = ab.sqrMagnitude;
            if (abSq < 0.000001f) return (p - a).sqrMagnitude;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / abSq);
            Vector3 proj = a + ab * t;
            return (p - proj).sqrMagnitude;
        }

        void FaceDirection(Vector3 dir, float dt)
        {
            if (dir.sqrMagnitude < 0.001f) return;
            Quaternion target = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-12f * dt));
        }

        void AnimateGait(float dt, float factor, float scale)
        {
            if (_rig == null || _rig.BodyPivot == null) return;

            if (_rig.UsesBipedModel)
            {
                AnimateBipedBoss(dt, factor);
                return;
            }

            _animTime += dt * 11f * factor;
            float bob = Mathf.Abs(Mathf.Sin(_animTime)) * 0.09f * factor;
            Vector3 bp = _rig.BodyPivot.localPosition;
            bp.y = _rig.BasePivotY + bob;
            _rig.BodyPivot.localPosition = bp;

            if (_rig.Legs != null && _rig.Legs.Length == 4)
            {
                float swing = Mathf.Sin(_animTime) * 32f * factor;
                _rig.Legs[0].localRotation = Quaternion.Euler(swing, 0f, 4f);
                _rig.Legs[1].localRotation = Quaternion.Euler(-swing, 0f, -4f);
                _rig.Legs[2].localRotation = Quaternion.Euler(-swing, 0f, 4f);
                _rig.Legs[3].localRotation = Quaternion.Euler(swing, 0f, -4f);
            }
            if (_rig.Tail != null)
            {
                _rig.Tail.localRotation = Quaternion.Euler(55f, Mathf.Sin(_animTime * 0.6f) * 14f, 0f);
            }
        }

        void AnimateBipedBoss(float dt, float factor)
        {
            float baseRate = Kind == WolfKind.TwinFangMidBoss ? 8.8f : (Kind == WolfKind.AlphaBoss ? 6.4f : 7.0f);
            bool lunging = Phase == AiPhase.Lunge;
            bool winding = Phase == AiPhase.Windup;
            bool stunned = _stunTimer > 0f;

            float rate = stunned ? 2.4f : (lunging ? baseRate * 1.55f : (winding ? 4.5f : baseRate * factor));
            _animTime += dt * rate;
            float s = Mathf.Sin(_animTime);
            float c = Mathf.Cos(_animTime);

            float bobAmp = stunned ? 0.02f : (winding ? -0.10f : (lunging ? 0.09f : 0.065f * factor));
            float bobY = winding ? bobAmp : Mathf.Abs(s) * bobAmp;
            Vector3 bp = _rig.BodyPivot.localPosition;
            bp.y = _rig.BasePivotY + bobY;
            _rig.BodyPivot.localPosition = bp;

            if (stunned)
            {
                float sway = Mathf.Sin(_animTime) * 10f;
                _rig.Hips.SetAngles(6f, 0f, sway * 0.4f);
                _rig.Spine.SetAngles(10f, sway * 0.6f, sway * 0.5f);
                _rig.Spine01.SetAngles(6f, 0f, 0f);
                _rig.HeadBone.SetAngles(14f, -sway, 0f);
                _rig.LeftUpLeg.SetAngles(0f, 0f, 0f);
                _rig.LeftLeg.SetAngles(0f, 0f, 0f);
                _rig.RightUpLeg.SetAngles(0f, 0f, 0f);
                _rig.RightLeg.SetAngles(0f, 0f, 0f);
                _rig.LeftArm.SetAngles(12f, 0f, 18f);
                _rig.RightArm.SetAngles(12f, 0f, -18f);
                _rig.LeftForeArm.SetAngles(-22f, 0f, 0f);
                _rig.RightForeArm.SetAngles(-22f, 0f, 0f);
                return;
            }

            if (winding)
            {
                // Telegraph crouch & roar stance (arms pulled wide back, torso crouched forward)
                float tremble = Mathf.Sin(Time.time * 42f) * 2.5f;
                _rig.Hips.SetAngles(10f, tremble, 0f);
                _rig.Spine.SetAngles(14f, 0f, 0f);
                _rig.Spine01.SetAngles(8f, 0f, 0f);
                _rig.HeadBone.SetAngles(-14f, tremble * 1.4f, 0f);

                _rig.LeftUpLeg.SetAngles(-20f, 0f, -4f);
                _rig.LeftLeg.SetAngles(36f, 0f, 0f);
                _rig.RightUpLeg.SetAngles(-20f, 0f, 4f);
                _rig.RightLeg.SetAngles(36f, 0f, 0f);

                _rig.LeftArm.SetAngles(-34f, -14f, -12f);
                _rig.RightArm.SetAngles(-34f, 14f, 12f);
                _rig.LeftForeArm.SetAngles(-42f, 0f, 0f);
                _rig.RightForeArm.SetAngles(-42f, 0f, 0f);
                return;
            }

            // Active bipedal stride (Chase or fierce Lunge sprint)
            float strideAmp = lunging ? 42f : 32f * factor;
            float legL = s * strideAmp;
            float legR = -s * strideAmp;
            float kneeL = Mathf.Max(0f, -c) * (lunging ? 54f : 42f) + (lunging ? 12f : 6f);
            float kneeR = Mathf.Max(0f, c) * (lunging ? 54f : 42f) + (lunging ? 12f : 6f);

            float torsoPitch = lunging ? 26f : 11f;
            float torsoYaw = s * (lunging ? 12f : 8f);
            float hipRoll = s * (lunging ? 3.5f : 2.5f);

            _rig.Hips.SetAngles(torsoPitch * 0.25f, -torsoYaw * 0.45f, hipRoll);
            _rig.Spine.SetAngles(torsoPitch * 0.45f, torsoYaw * 0.75f, -hipRoll * 0.5f);
            _rig.Spine01.SetAngles(torsoPitch * 0.30f, torsoYaw * 0.45f, 0f);
            _rig.HeadBone.SetAngles(-torsoPitch * 0.55f, -torsoYaw * 0.65f, 0f);

            _rig.LeftUpLeg.SetAngles(-legL, 0f, 0f);
            _rig.LeftLeg.SetAngles(kneeL, 0f, 0f);
            _rig.RightUpLeg.SetAngles(-legR, 0f, 0f);
            _rig.RightLeg.SetAngles(kneeR, 0f, 0f);

            // Bring arms naturally down from 45° A-pose into clawed combat stride (opposite legs)
            float armBaseDown = 22f;
            float armSwing = lunging ? 38f : 26f * factor;
            float armForwardBias = lunging ? 22f : 8f;
            _rig.LeftArm.SetAngles(armForwardBias + s * armSwing, 0f, armBaseDown);
            _rig.RightArm.SetAngles(armForwardBias - s * armSwing, 0f, -armBaseDown);
            _rig.LeftForeArm.SetAngles(-(lunging ? 48f : 34f) + Mathf.Max(0f, s) * 14f, 0f, 0f);
            _rig.RightForeArm.SetAngles(-(lunging ? 48f : 34f) + Mathf.Max(0f, -s) * 14f, 0f, 0f);
        }

        public void ApplyDamage(float amount, Vector3 knockbackDir, float knockbackForce, bool allowExecute = true, bool isCrit = false, DamageSourceId source = DamageSourceId.RelicsAndEnv)
        {
            if (IsDead) return;
            if (_vulnTimer > 0f) amount *= 1.30f;

            // Boss durability: brief entrance guard so bosses always enter the arena cleanly + per-hit cap against instant melt
            if (IsBoss && amount > 0f)
            {
                if (_bossEntranceGuardTimer > 0f)
                {
                    amount *= 0.25f;
                }
                float maxSingleHit = MaxHp * (Kind == WolfKind.AlphaBoss ? 0.06f : 0.09f);
                if (amount > maxSingleHit)
                {
                    amount = maxSingleHit;
                }
            }

            float dealt = Mathf.Min(Mathf.Max(0f, CurrentHp), Mathf.Max(0f, amount));
            if (dealt > 0f) CombatDamageTracker.RecordDamage(source, dealt);
            CurrentHp -= amount;
            _hitFlashTimer = 0.085f;
            _hitFlashColor = isCrit ? Palette.AccentEvoGold * 1.35f : Palette.VfxCoreWhite * 0.90f;
            ApplyHitFlashEmission(_hitFlashColor);

            if (FeelAndVfxManager.Instance != null)
            {
                if (isCrit) FeelAndVfxManager.Instance.PlayCritFeedback(transform.position, amount);
                else FeelAndVfxManager.Instance.PlayHitDamageNumber(transform.position, amount);
            }

            // RelicExecutioner check on non-boss enemies below 20% HP
            if (allowExecute && !IsBoss && CurrentHp > 0f && CurrentHp <= MaxHp * 0.20f)
            {
                var combat = AutoAttackController.ActiveInstance;
                if (combat != null && combat.HasExecutionerRelic)
                {
                    CombatDamageTracker.RecordDamage(DamageSourceId.RelicsAndEnv, CurrentHp);
                    CurrentHp = 0f;
                    combat.NotifyRelicExecution(transform.position);
                }
            }

            float resistance = Kind == WolfKind.AlphaBoss ? 0.12f : (IsBoss ? 0.18f : (Kind == WolfKind.ArmoredBrute ? 0.30f : 1f));
            if (knockbackDir.sqrMagnitude > 0.0001f)
            {
                _knockbackVel += knockbackDir.normalized * (knockbackForce * resistance);
            }

            if (CurrentHp <= 0f)
            {
                IsDead = true;
                if (_rig != null && _rig.TelegraphLine != null) _rig.TelegraphLine.gameObject.SetActive(false);
                _onKilled?.Invoke(this);
            }
        }
    }
}
