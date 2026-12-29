using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace RedHoodSurvivor
{
    public enum EnemyProjKind
    {
        WindBlade,
        QuakeWave,
        SonicFang,
        CrimsonSlash,
        FrostShard,
        BloodBolt
    }

    /// <summary>
    /// Pooled manager for boss & elite ranged projectiles, lobbed poison bombs, falling icicles,
    /// indiscriminate blood-moon lightning, castle brazier cross-flames, and interactive stage zones.
    /// Supports Mikiri counter grazing on all enemy projectiles.
    /// </summary>
    public class EnemyAttackManager : MonoBehaviour
    {
        public static EnemyAttackManager Instance { get; private set; }

        private sealed class ActiveEnemyProj
        {
            public EnemyProjKind Kind;
            public Transform Visual;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public Vector3 PrevPos;
            public Vector3 Pos;
            public Vector3 Dir;
            public float Speed;
            public float Radius;
            public float Damage;
            public float RemainingLife;
            public bool ApplyChill;
            public bool Grazed;
            public bool HitPlayer;
        }

        private enum PendingStrikeKind
        {
            PoisonBombLob,
            IcicleFall,
            BloodLightning,
            BrazierCrossFlame
        }

        private struct PendingStrike
        {
            public PendingStrikeKind Kind;
            public Vector3 StartPos;
            public Vector3 TargetPos;
            public float Radius;
            public float Elapsed;
            public float Duration;
            public float WolfDamage;
            public float PlayerDamage;
            public bool Diagonal;
            public Transform FlyingVisual;
            public Transform[] CrossLaneVisuals;
        }

        private enum GroundFieldKind
        {
            PoisonMire,
            IceSpeedPatch,
            FairyLanternRing
        }

        private struct ActiveGroundField
        {
            public GroundFieldKind Kind;
            public Vector3 Pos;
            public float Radius;
            public float Remaining;
            public float Total;
            public float SparkTimer;
            public Transform DiscVisual;
        }

        private ObjectPool<ActiveEnemyProj> _projPool;
        private ObjectPool<Transform> _discPool;
        private ObjectPool<Transform> _lanePool;
        private ObjectPool<Transform> _orbPool;

        private readonly List<ActiveEnemyProj> _activeProjs = new List<ActiveEnemyProj>(64);
        private readonly List<PendingStrike> _pendingStrikes = new List<PendingStrike>(24);
        private readonly List<ActiveGroundField> _activeFields = new List<ActiveGroundField>(24);

        private Material _windBladeMat;
        private Material _quakeWaveMat;
        private Material _sonicFangMat;
        private Material _crimsonSlashMat;
        private Material _frostShardMat;
        private Material _bloodBoltMat;

        private Material _poisonMireMat;
        private Material _icePatchMat;
        private Material _fairyRingMat;
        private Material _crossTelegraphMat;
        private Material _poisonOrbMat;
        private Material _icicleDropMat;

        private RedHoodController _player;

        public static EnemyAttackManager EnsureInstance(Transform parent = null)
        {
            if (Instance != null) return Instance;
            var existing = FindAnyObjectByType<EnemyAttackManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }
            var go = new GameObject("EnemyAttackManager");
            if (parent != null) go.transform.SetParent(parent, false);
            return go.AddComponent<EnemyAttackManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _windBladeMat = ToonMaterialFactory.CreateVfx(Palette.AccentWind, Palette.VfxCoreWhite, 0, 7.2f, 0.94f, 2.75f, true);
            _quakeWaveMat = ToonMaterialFactory.CreateVfx(Palette.AccentAura, Palette.RedHoodPrimary, 0, 6.4f, 0.94f, 2.65f, true);
            _sonicFangMat = ToonMaterialFactory.CreateVfx(Palette.AccentWine, Palette.AccentHellfire, 0, 7.0f, 0.94f, 2.65f, true);
            _crimsonSlashMat = ToonMaterialFactory.CreateVfx(Palette.AccentDanger, Palette.AccentEvoGold, 0, 8.0f, 0.96f, 2.95f, true);
            _frostShardMat = ToonMaterialFactory.CreateVfx(Palette.FrostCrystal, Palette.VfxCoreWhite, 3, 8.0f, 0.95f, 2.65f, true);
            _bloodBoltMat = ToonMaterialFactory.CreateVfx(Palette.RuinsEclipse, Palette.AccentEvoGold, 3, 7.5f, 0.95f, 2.65f, true);

            _poisonMireMat = ToonMaterialFactory.CreateVfx(Palette.AccentWine, Palette.AccentHeal, 11, 3.0f, 0.72f, 1.80f, false);
            _icePatchMat = ToonMaterialFactory.CreateVfx(Palette.FrostCrystal, Palette.VfxCoreWhite, 4, 2.6f, 0.62f, 1.65f, true);
            _fairyRingMat = ToonMaterialFactory.CreateVfx(Palette.AccentHeal, Palette.AccentEvoGold, 4, 3.4f, 0.80f, 2.05f, true);
            _crossTelegraphMat = ToonMaterialFactory.CreateVfx(Palette.RuinsBrazierFlame, Palette.AccentEvoGold, 5, 5.2f, 0.76f, 1.55f, false);

            _poisonOrbMat = ToonMaterialFactory.CreateToon(Palette.AccentWine, 1.5f, 0.45f, Palette.AccentHeal * 0.55f);
            _icicleDropMat = ToonMaterialFactory.CreateVfx(Palette.FrostCrystal, Palette.VfxCoreWhite, 15, 3.0f, 0.94f, 2.45f, true);

            _projPool = new ObjectPool<ActiveEnemyProj>(
                createFunc: () =>
                {
                    var go = new GameObject("EnemyProj");
                    go.transform.SetParent(transform, false);
                    var mf = go.AddComponent<MeshFilter>();
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    go.SetActive(false);
                    return new ActiveEnemyProj { Visual = go.transform, Filter = mf, Renderer = mr };
                },
                actionOnGet: p => p.Visual.gameObject.SetActive(true),
                actionOnRelease: p => p.Visual.gameObject.SetActive(false),
                actionOnDestroy: p => { if (p?.Visual != null) Destroy(p.Visual.gameObject); },
                collectionCheck: false,
                defaultCapacity: 24,
                maxSize: 96
            );

            _discPool = new ObjectPool<Transform>(
                createFunc: () =>
                {
                    var go = new GameObject("FieldDisc");
                    go.transform.SetParent(transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = ProceduralVfxMeshes.GetSoftDisc();
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    go.SetActive(false);
                    return go.transform;
                },
                actionOnGet: t => t.gameObject.SetActive(true),
                actionOnRelease: t => t.gameObject.SetActive(false),
                actionOnDestroy: t => { if (t != null) Destroy(t.gameObject); },
                collectionCheck: false,
                defaultCapacity: 10,
                maxSize: 36
            );

            _lanePool = new ObjectPool<Transform>(
                createFunc: () =>
                {
                    var go = new GameObject("CrossTelegraphLane");
                    go.transform.SetParent(transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = ProceduralVfxMeshes.GetTelegraphQuad();
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = _crossTelegraphMat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    go.SetActive(false);
                    return go.transform;
                },
                actionOnGet: t => t.gameObject.SetActive(true),
                actionOnRelease: t => t.gameObject.SetActive(false),
                actionOnDestroy: t => { if (t != null) Destroy(t.gameObject); },
                collectionCheck: false,
                defaultCapacity: 8,
                maxSize: 24
            );

            _orbPool = new ObjectPool<Transform>(
                createFunc: () =>
                {
                    var go = new GameObject("StrikeDropMesh");
                    go.transform.SetParent(transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = ProceduralVfxMeshes.GetEnergyLance();
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    go.SetActive(false);
                    return go.transform;
                },
                actionOnGet: t => t.gameObject.SetActive(true),
                actionOnRelease: t => t.gameObject.SetActive(false),
                actionOnDestroy: t => { if (t != null) Destroy(t.gameObject); },
                collectionCheck: false,
                defaultCapacity: 8,
                maxSize: 28
            );
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ResetAll()
        {
            for (int i = _activeProjs.Count - 1; i >= 0; i--)
            {
                _projPool.Release(_activeProjs[i]);
            }
            _activeProjs.Clear();

            for (int i = _pendingStrikes.Count - 1; i >= 0; i--)
            {
                CleanupPendingStrike(_pendingStrikes[i]);
            }
            _pendingStrikes.Clear();

            for (int i = _activeFields.Count - 1; i >= 0; i--)
            {
                if (_activeFields[i].DiscVisual != null) _discPool.Release(_activeFields[i].DiscVisual);
            }
            _activeFields.Clear();
        }

        void CleanupPendingStrike(PendingStrike s)
        {
            if (s.FlyingVisual != null) _orbPool.Release(s.FlyingVisual);
            if (s.CrossLaneVisuals != null)
            {
                for (int i = 0; i < s.CrossLaneVisuals.Length; i++)
                {
                    if (s.CrossLaneVisuals[i] != null) _lanePool.Release(s.CrossLaneVisuals[i]);
                }
            }
        }

        public void FireProjectile(EnemyProjKind kind, Vector3 origin, Vector3 dir, float speed, float damage, float scale = 1f, float life = 2.6f)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
            dir.Normalize();

            var p = _projPool.Get();
            p.Kind = kind;
            p.Pos = new Vector3(origin.x, 0.72f, origin.z);
            p.PrevPos = p.Pos;
            p.Dir = dir;
            p.Speed = speed;
            p.Damage = damage;
            p.RemainingLife = life;
            p.Grazed = false;
            p.HitPlayer = false;
            p.ApplyChill = kind == EnemyProjKind.FrostShard;

            bool isCrescent = kind == EnemyProjKind.WindBlade
                           || kind == EnemyProjKind.QuakeWave
                           || kind == EnemyProjKind.SonicFang
                           || kind == EnemyProjKind.CrimsonSlash;

            p.Filter.sharedMesh = isCrescent ? ProceduralVfxMeshes.GetCrescentArc() : ProceduralVfxMeshes.GetEnergyLance();
            p.Renderer.sharedMaterial = kind switch
            {
                EnemyProjKind.WindBlade => _windBladeMat,
                EnemyProjKind.QuakeWave => _quakeWaveMat,
                EnemyProjKind.SonicFang => _sonicFangMat,
                EnemyProjKind.CrimsonSlash => _crimsonSlashMat,
                EnemyProjKind.FrostShard => _frostShardMat,
                _ => _bloodBoltMat
            };

            p.Radius = (isCrescent ? 0.82f : 0.52f) * scale;
            p.Visual.position = p.Pos;
            p.Visual.rotation = Quaternion.LookRotation(dir, Vector3.up);
            p.Visual.localScale = isCrescent
                ? new Vector3(1.45f * scale, 1.15f, 1.35f * scale)
                : new Vector3(0.55f * scale, 0.45f * scale, 1.45f * scale);

            _activeProjs.Add(p);
        }

        public void FireFanProjectiles(EnemyProjKind kind, Vector3 origin, Vector3 centerDir, int count, float totalSpreadDeg, float speed, float damage, float scale = 1f)
        {
            centerDir.y = 0f;
            if (centerDir.sqrMagnitude < 0.001f) centerDir = Vector3.forward;
            centerDir.Normalize();

            for (int i = 0; i < count; i++)
            {
                float t = count <= 1 ? 0f : (i / (float)(count - 1)) - 0.5f;
                Vector3 dir = Quaternion.Euler(0f, t * totalSpreadDeg, 0f) * centerDir;
                FireProjectile(kind, origin + dir * 0.85f, dir, speed, damage, scale);
            }
        }

        public void SpawnPoisonBombLob(Vector3 startPos, Vector3 targetPos, float radius, float flightDuration, float playerDmg)
        {
            targetPos = ClampArena(targetPos, 1.5f);
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayLobLandingIndicator(targetPos, radius, flightDuration, Palette.AccentWine);
            }

            var orb = _orbPool.Get();
            orb.GetComponent<MeshFilter>().sharedMesh = ProceduralCharMeshes.GetChibiHeadMesh();
            orb.GetComponent<MeshRenderer>().sharedMaterial = _poisonOrbMat;
            orb.localScale = Vector3.one * 0.72f;
            orb.position = startPos + Vector3.up * 1.3f;

            _pendingStrikes.Add(new PendingStrike
            {
                Kind = PendingStrikeKind.PoisonBombLob,
                StartPos = startPos + Vector3.up * 1.3f,
                TargetPos = targetPos,
                Radius = radius,
                Elapsed = 0f,
                Duration = Mathf.Max(0.35f, flightDuration),
                PlayerDamage = playerDmg,
                FlyingVisual = orb
            });
        }

        public void SpawnIcicleFall(Vector3 targetPos, float radius, float delay, float wolfDmg, float playerDmg)
        {
            targetPos = ClampArena(targetPos, 2.0f);
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayFrostNovaTelegraph(targetPos, radius * 2.0f, delay);
            }

            var icicle = _orbPool.Get();
            icicle.GetComponent<MeshFilter>().sharedMesh = ProceduralVfxMeshes.GetEnergyLance();
            icicle.GetComponent<MeshRenderer>().sharedMaterial = _icicleDropMat;
            icicle.localScale = new Vector3(0.75f, 0.75f, 2.1f);
            icicle.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            icicle.position = targetPos + Vector3.up * 11f;

            _pendingStrikes.Add(new PendingStrike
            {
                Kind = PendingStrikeKind.IcicleFall,
                StartPos = targetPos + Vector3.up * 11f,
                TargetPos = targetPos,
                Radius = radius,
                Elapsed = 0f,
                Duration = Mathf.Max(0.5f, delay),
                WolfDamage = wolfDmg,
                PlayerDamage = playerDmg,
                FlyingVisual = icicle
            });
        }

        public void SpawnBloodLightningStrike(Vector3 targetPos, float radius, float delay, float wolfDmg, float playerDmg)
        {
            targetPos = ClampArena(targetPos, 2.0f);
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayLobLandingIndicator(targetPos, radius, delay, Palette.RuinsEclipse);
            }

            _pendingStrikes.Add(new PendingStrike
            {
                Kind = PendingStrikeKind.BloodLightning,
                StartPos = targetPos,
                TargetPos = targetPos,
                Radius = radius,
                Elapsed = 0f,
                Duration = Mathf.Max(0.5f, delay),
                WolfDamage = wolfDmg,
                PlayerDamage = playerDmg
            });
        }

        public void SpawnBrazierCrossFlame(Vector3 origin, bool diagonal, float armLength, float delay, float wolfDmg, float playerDmg)
        {
            var lanes = new Transform[4];
            float baseYaw = diagonal ? 45f : 0f;
            for (int i = 0; i < 4; i++)
            {
                float yaw = baseYaw + i * 90f;
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                var lane = _lanePool.Get();
                lane.position = new Vector3(origin.x, 0.045f, origin.z) + dir * (armLength * 0.5f);
                lane.rotation = Quaternion.LookRotation(dir, Vector3.up);
                lane.localScale = new Vector3(1.65f, 1f, armLength);
                lanes[i] = lane;
            }

            _pendingStrikes.Add(new PendingStrike
            {
                Kind = PendingStrikeKind.BrazierCrossFlame,
                StartPos = origin,
                TargetPos = origin,
                Radius = armLength,
                Elapsed = 0f,
                Duration = Mathf.Max(0.6f, delay),
                WolfDamage = wolfDmg,
                PlayerDamage = playerDmg,
                Diagonal = diagonal,
                CrossLaneVisuals = lanes
            });
        }

        public void SpawnFairyLanternRing(Vector3 pos, float radius = 3.2f, float duration = 9.5f)
        {
            pos = ClampArena(pos, 3.0f);
            var disc = _discPool.Get();
            disc.GetComponent<MeshRenderer>().sharedMaterial = _fairyRingMat;
            disc.position = new Vector3(pos.x, 0.045f, pos.z);
            disc.localScale = new Vector3(radius, 1f, radius);

            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayImpactCrown(pos, 0.8f, radius * 1.6f, 1.5f, Palette.AccentHeal, Palette.AccentEvoGold, 0.35f, true);
                FeelAndVfxManager.Instance.SpawnFloatingText(pos + Vector3.up * 1.8f, L10n.Get("vfx.fairy_lantern", "妖精の灯火！ 踏んで祝福解放"), Palette.AccentHeal, 1.08f);
            }

            _activeFields.Add(new ActiveGroundField
            {
                Kind = GroundFieldKind.FairyLanternRing,
                Pos = pos,
                Radius = radius,
                Remaining = duration,
                Total = duration,
                SparkTimer = 0.2f,
                DiscVisual = disc
            });
        }

        public void SpawnPoisonMireField(Vector3 pos, float radius, float duration = 3.4f)
        {
            pos = ClampArena(pos, 1.5f);
            var disc = _discPool.Get();
            disc.GetComponent<MeshRenderer>().sharedMaterial = _poisonMireMat;
            disc.position = new Vector3(pos.x, 0.036f, pos.z);
            disc.localScale = new Vector3(radius, 1f, radius);

            _activeFields.Add(new ActiveGroundField
            {
                Kind = GroundFieldKind.PoisonMire,
                Pos = pos,
                Radius = radius,
                Remaining = duration,
                Total = duration,
                SparkTimer = 0.35f,
                DiscVisual = disc
            });
        }

        public void SpawnIceSpeedPatch(Vector3 pos, float radius, float duration = 5.2f)
        {
            pos = ClampArena(pos, 1.5f);
            var disc = _discPool.Get();
            disc.GetComponent<MeshRenderer>().sharedMaterial = _icePatchMat;
            disc.position = new Vector3(pos.x, 0.034f, pos.z);
            disc.localScale = new Vector3(radius, 1f, radius);

            _activeFields.Add(new ActiveGroundField
            {
                Kind = GroundFieldKind.IceSpeedPatch,
                Pos = pos,
                Radius = radius,
                Remaining = duration,
                Total = duration,
                SparkTimer = 0.45f,
                DiscVisual = disc
            });
        }

        public bool TryCheckProjectileGraze(Vector3 playerPos, bool playerMoving, float grazeBand)
        {
            if (!playerMoving || _activeProjs.Count == 0) return false;
            playerPos.y = 0f;

            for (int i = 0; i < _activeProjs.Count; i++)
            {
                var p = _activeProjs[i];
                if (p.Grazed || p.HitPlayer) continue;

                Vector3 pp = new Vector3(p.Pos.x, 0f, p.Pos.z);
                Vector3 toPlayer = playerPos - pp;
                float hitRadius = p.Radius + 0.45f;
                float dist = toPlayer.magnitude;
                if (dist <= hitRadius || dist > hitRadius + grazeBand * 1.35f) continue;

                // Trigger when projectile has reached or just passed closest approach to player
                float along = Vector3.Dot(pp - playerPos, p.Dir);
                if (along >= -0.35f)
                {
                    p.Grazed = true;
                    return true;
                }
            }
            return false;
        }

        void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Playing) return;
            if (_player == null) _player = FindAnyObjectByType<RedHoodController>();

            float dt = Time.deltaTime;
            TickProjectiles(dt);
            TickPendingStrikes(dt);
            TickGroundFields(dt);
        }

        void TickProjectiles(float dt)
        {
            Vector3 playerPos = _player != null ? _player.transform.position : Vector3.zero;
            playerPos.y = 0f;

            for (int i = _activeProjs.Count - 1; i >= 0; i--)
            {
                var p = _activeProjs[i];
                p.RemainingLife -= dt;
                if (p.RemainingLife <= 0f)
                {
                    _projPool.Release(p);
                    _activeProjs.RemoveAt(i);
                    continue;
                }

                p.PrevPos = p.Pos;
                p.Pos += p.Dir * (p.Speed * dt);
                p.Visual.position = p.Pos;

                if (_player != null && !p.HitPlayer)
                {
                    float hitR = p.Radius + 0.42f;
                    Vector3 a = new Vector3(p.PrevPos.x, 0f, p.PrevPos.z);
                    Vector3 b = new Vector3(p.Pos.x, 0f, p.Pos.z);
                    if (DistanceSqToSegment(playerPos, a, b) <= hitR * hitR)
                    {
                        p.HitPlayer = true;
                        if (_player.CanTakeDamage)
                        {
                            if (p.ApplyChill) _player.ApplyStageChill(1.5f);
                            _player.TakeDamage(p.Damage);
                        }
                        _projPool.Release(p);
                        _activeProjs.RemoveAt(i);
                    }
                }
            }
        }

        void TickPendingStrikes(float dt)
        {
            for (int i = _pendingStrikes.Count - 1; i >= 0; i--)
            {
                var s = _pendingStrikes[i];
                s.Elapsed += dt;
                float u = Mathf.Clamp01(s.Elapsed / s.Duration);

                if (s.Kind == PendingStrikeKind.PoisonBombLob && s.FlyingVisual != null)
                {
                    Vector3 pos = Vector3.Lerp(s.StartPos, s.TargetPos, u);
                    pos.y += Mathf.Sin(u * Mathf.PI) * 3.2f;
                    s.FlyingVisual.position = pos;
                    s.FlyingVisual.Rotate(Vector3.right, 340f * dt);
                }
                else if (s.Kind == PendingStrikeKind.IcicleFall && s.FlyingVisual != null)
                {
                    float dropU = Mathf.Clamp01((u - 0.55f) / 0.45f);
                    s.FlyingVisual.position = Vector3.Lerp(s.StartPos, s.TargetPos + Vector3.up * 0.4f, dropU * dropU);
                }

                if (u >= 1f)
                {
                    ExecutePendingStrike(s);
                    CleanupPendingStrike(s);
                    _pendingStrikes.RemoveAt(i);
                }
                else
                {
                    _pendingStrikes[i] = s;
                }
            }
        }

        void ExecutePendingStrike(PendingStrike s)
        {
            Vector3 c = s.TargetPos;
            c.y = 0f;

            if (s.Kind == PendingStrikeKind.PoisonBombLob)
            {
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.PlayBerryTrapDetonation(c, s.Radius, true);
                }
                if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayExplosion(c);
                DamagePlayerIfInside(c, s.Radius * 0.85f, s.PlayerDamage, true);
                SpawnPoisonMireField(c, s.Radius * 0.92f, 3.4f);
            }
            else if (s.Kind == PendingStrikeKind.IcicleFall)
            {
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.PlayFrostNovaEruption(c, s.Radius);
                }
                if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayExplosion(c);
                DamageWolvesInRadius(c, s.Radius, s.WolfDamage, true);
                DamagePlayerIfInside(c, s.Radius * 0.78f, s.PlayerDamage, true);
                SpawnIceSpeedPatch(c, s.Radius * 0.92f, 5.2f);
            }
            else if (s.Kind == PendingStrikeKind.BloodLightning)
            {
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.PlayFlamePillarStrike(c, s.Radius * 0.9f, true);
                }
                if (SynthAudioManager.Instance != null)
                {
                    SynthAudioManager.Instance.PlayLightning(c);
                    SynthAudioManager.Instance.PlayExplosion(c);
                }
                DamageWolvesInRadius(c, s.Radius, s.WolfDamage, false);
                DamagePlayerIfInside(c, s.Radius * 0.76f, s.PlayerDamage, false);
            }
            else if (s.Kind == PendingStrikeKind.BrazierCrossFlame)
            {
                float baseYaw = s.Diagonal ? 45f : 0f;
                if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayExplosion(c);

                for (int arm = 0; arm < 4; arm++)
                {
                    Vector3 dir = Quaternion.Euler(0f, baseYaw + arm * 90f, 0f) * Vector3.forward;
                    if (FeelAndVfxManager.Instance != null)
                    {
                        FeelAndVfxManager.Instance.PlayFlamePillarStrike(c + dir * (s.Radius * 0.36f), 1.85f, false);
                        FeelAndVfxManager.Instance.PlayFlamePillarStrike(c + dir * (s.Radius * 0.78f), 1.85f, false);
                    }

                    Vector3 segEnd = c + dir * s.Radius;
                    if (EnemyManager.Instance != null)
                    {
                        var wolves = EnemyManager.Instance.ActiveWolves;
                        for (int wIdx = wolves.Count - 1; wIdx >= 0; wIdx--)
                        {
                            if (wIdx >= wolves.Count) continue;
                            var w = wolves[wIdx];
                            if (w == null || w.IsDead) continue;
                            float lim = 1.05f + w.HitRadius;
                            if (DistanceSqToSegment(w.transform.position, c, segEnd) <= lim * lim)
                            {
                                w.ApplyDamage(s.WolfDamage, dir, 6f, source: DamageSourceId.RelicsAndEnv);
                            }
                        }
                    }

                    if (_player != null && _player.CanTakeDamage)
                    {
                        if (DistanceSqToSegment(_player.transform.position, c, segEnd) <= 1.05f * 1.05f)
                        {
                            _player.TakeDamage(s.PlayerDamage);
                        }
                    }
                }
            }
        }

        void TickGroundFields(float dt)
        {
            Vector3 playerPos = _player != null ? _player.transform.position : new Vector3(999f, 0f, 999f);
            playerPos.y = 0f;

            for (int i = _activeFields.Count - 1; i >= 0; i--)
            {
                var f = _activeFields[i];
                f.Remaining -= dt;
                if (f.Remaining <= 0f)
                {
                    if (f.DiscVisual != null) _discPool.Release(f.DiscVisual);
                    _activeFields.RemoveAt(i);
                    continue;
                }

                float fade = Mathf.Clamp01(f.Remaining / Mathf.Min(0.65f, f.Total));
                float pulse = 1f + Mathf.Sin(Time.time * 7f + i) * 0.04f;
                if (f.DiscVisual != null)
                {
                    float r = f.Radius * fade * pulse;
                    f.DiscVisual.localScale = new Vector3(r, 1f, r);
                    if (f.Kind == GroundFieldKind.FairyLanternRing)
                    {
                        f.DiscVisual.Rotate(Vector3.up, 48f * dt, Space.Self);
                    }
                }

                f.SparkTimer -= dt;
                if (f.SparkTimer <= 0f && FeelAndVfxManager.Instance != null)
                {
                    f.SparkTimer = 0.42f;
                    if (f.Kind == GroundFieldKind.FairyLanternRing)
                    {
                        FeelAndVfxManager.Instance.PlayStarGlitter(f.Pos + Vector3.up * 0.4f, Palette.AccentHeal, 4, f.Radius * 0.7f, 0.9f);
                    }
                    else if (f.Kind == GroundFieldKind.PoisonMire)
                    {
                        FeelAndVfxManager.Instance.PlayTurbulentFirePlume(f.Pos + Vector3.up * 0.08f, Palette.AccentWine, Palette.AccentHeal, 3, f.Radius * 0.55f, 0.65f, 0.8f, 1.75f);
                    }
                }

                if (_player != null)
                {
                    float dSq = (playerPos - new Vector3(f.Pos.x, 0f, f.Pos.z)).sqrMagnitude;
                    if (dSq <= f.Radius * f.Radius)
                    {
                        if (f.Kind == GroundFieldKind.PoisonMire)
                        {
                            _player.ApplyStageChill(0.35f);
                        }
                        else if (f.Kind == GroundFieldKind.IceSpeedPatch)
                        {
                            _player.ApplyIceSkateBoost(0.45f);
                        }
                        else if (f.Kind == GroundFieldKind.FairyLanternRing)
                        {
                            // Activate Fairy Lantern Blessing!
                            if (f.DiscVisual != null) _discPool.Release(f.DiscVisual);
                            _activeFields.RemoveAt(i);
                            TriggerFairyLanternBurst(f.Pos);
                            continue;
                        }
                    }
                }

                _activeFields[i] = f;
            }
        }

        void TriggerFairyLanternBurst(Vector3 pos)
        {
            if (_player != null) _player.Heal(12f);
            if (EnemyManager.Instance != null)
            {
                EnemyManager.Instance.NotifyFairyLanternActivated(8.0f);
            }
            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayShockwaveRing(pos, 0.8f, 10.5f, Palette.AccentHeal, Palette.AccentEvoGold, 0.36f, true);
                FeelAndVfxManager.Instance.PlayImpactCrown(pos, 0.9f, 6.4f, 2.0f, Palette.AccentHeal, Palette.VfxCoreWhite, 0.32f, true);
                FeelAndVfxManager.Instance.PlayTurbulentRibbonSwirl(pos + Vector3.up * 0.65f, Palette.AccentHeal, Palette.AccentEvoGold, 14, 1.5f, 1.25f, 2.25f);
                FeelAndVfxManager.Instance.SpawnFloatingText(pos + Vector3.up * 1.7f, L10n.Get("vfx.fairy_blessing", "妖精の祝福！ 俊足+26%＆見切り拡大！"), Palette.AccentHeal, 1.22f);
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayMilestone();
            DamageWolvesInRadius(pos, 5.8f, 115f, false);
        }

        void DamageWolvesInRadius(Vector3 center, float radius, float dmg, bool freeze)
        {
            if (EnemyManager.Instance == null || dmg <= 0f) return;
            var wolves = EnemyManager.Instance.ActiveWolves;
            for (int i = wolves.Count - 1; i >= 0; i--)
            {
                if (i >= wolves.Count) continue;
                var w = wolves[i];
                if (w == null || w.IsDead) continue;
                Vector3 d = w.transform.position - center;
                d.y = 0f;
                float r = radius + w.HitRadius;
                if (d.sqrMagnitude <= r * r)
                {
                    if (freeze) w.ApplyFrostFreeze(w.IsBoss ? 0.45f : 1.6f);
                    w.ApplyDamage(dmg, d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward, 9.0f, source: DamageSourceId.RelicsAndEnv);
                }
            }
        }

        void DamagePlayerIfInside(Vector3 center, float radius, float dmg, bool chill)
        {
            if (_player == null || !_player.CanTakeDamage || dmg <= 0f) return;
            Vector3 d = _player.transform.position - center;
            d.y = 0f;
            if (d.sqrMagnitude <= radius * radius)
            {
                if (chill) _player.ApplyStageChill(1.5f);
                _player.TakeDamage(dmg);
            }
        }

        Vector3 ClampArena(Vector3 pos, float margin)
        {
            pos.y = 0f;
            float maxR = (_player != null ? _player.ArenaRadius : 28f) - margin;
            if (pos.sqrMagnitude > maxR * maxR) pos = pos.normalized * maxR;
            return pos;
        }

        static float DistanceSqToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            p.y = 0f; a.y = 0f; b.y = 0f;
            Vector3 ab = b - a;
            float abSq = ab.sqrMagnitude;
            if (abSq < 0.00001f) return (p - a).sqrMagnitude;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / abSq);
            Vector3 proj = a + ab * t;
            return (p - proj).sqrMagnitude;
        }
    }
}
