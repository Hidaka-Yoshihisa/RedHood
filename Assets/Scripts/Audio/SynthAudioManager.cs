using System;
using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Multi-voice hybrid audio synthesizer & asset loader featuring:
    /// - Automatic external AI audio override from Resources/Audio/<key> with procedural synth fallback
    /// - Gothic fairytale music-box Title/Hub BGM + beat-synced 120 BPM Forest / Awakening / Boss BGM stems
    /// - Live DSP BeatPulse (0..1) driving world & aura visuals on the exact musical beat
    /// - Automatic sidechain BGM ducking on major SE impacts + world-space stereo panning
    /// </summary>
    public class SynthAudioManager : MonoBehaviour
    {
        public static SynthAudioManager Instance { get; private set; }

        [Range(0f, 1f)] public float MusicVol = 0.68f;
        [Range(0f, 1f)] public float SFXVol = 0.82f;

        private const int SfxVoiceCount = 10;
        private const int MilestoneVoiceCount = 3;
        private const int SampleRate = 44100;
        private const double BgmBeatsPerSecond = 2.0; // 120 BPM = 2.0 quarter-note beats/sec

        private AudioSource _ambientSource;
        private AudioSource _bgmTitleHubSource;
        private AudioSource _bgmNormalSource;
        private AudioSource _bgmMidBossSource;
        private AudioSource _bgmBossSource;
        private AudioSource _bgmResultWinSource;
        private AudioSource _bgmResultLoseSource;
        private AudioSource[] _sfxPool;
        private AudioSource[] _milestonePool;
        private int _sfxCursor;
        private int _milestoneCursor;

        private AudioClip _pickupClip;
        private AudioClip _pickupSparkleClip;
        private AudioClip[] _punchClips;
        private AudioClip[] _heavyClips;
        private AudioClip[] _slashClips;
        private AudioClip[] _whipClips;
        private AudioClip[] _mikiriFlashClips;
        private AudioClip[] _mikiriBurstClips;
        private AudioClip _lightningClip;
        private AudioClip _hitPlayerClip;
        private AudioClip _milestoneClip;
        private AudioClip _awakeningClip;
        private AudioClip _chestOpenClip;
        private AudioClip _evolutionClip;
        private AudioClip _explosionClip;
        private AudioClip _wolfHowlClip;
        private AudioClip _enemyPopClip;
        private AudioClip _uiClickClip;

        private AudioClip _ambientClip;
        private AudioClip _bgmTitleHubClip;
        private AudioClip _bgmNormalClip;
        private AudioClip _bgmMidBossClip;
        private AudioClip _bgmBossClip;
        private AudioClip _bgmResultWinClip;
        private AudioClip _bgmResultLoseClip;
        private bool _usingExternalBgm;

        private int _lastPunchIdx = -1;
        private int _lastHeavyIdx = -1;
        private int _lastSlashIdx = -1;
        private int _lastWhipIdx = -1;
        private int _lastMikiriIdx = -1;

        // Per-SE minimum intervals to prevent harsh stacking during 300-wolf combat
        private float _lastPickupTime = -10f;
        private float _lastPunchTime = -10f;
        private float _lastSlashTime = -10f;
        private float _lastWhipTime = -10f;
        private float _lastExplosionTime = -10f;
        private float _lastCritTime = -10f;
        private float _lastLightningTime = -10f;
        private float _lastPopTime = -10f;

        // Pentatonic XP pickup combo tracker
        private int _xpComboStep;
        private float _lastXpStreakTime = -10f;
        private static readonly float[] PentatonicPitch =
        {
            0.780f, 0.875f, 0.982f, 1.168f, 1.312f,
            1.560f, 1.750f, 1.964f, 2.080f
        };

        // Smooth BGM crossfade weights (0..1)
        private float _wAmbient = 1f;
        private float _wTitleHub = 1f;
        private float _wNormal;
        private float _wMidBoss;
        private float _wBoss;
        private float _wResultWin;
        private float _wResultLose;

        // Beat-sync & automatic sidechain BGM ducking
        private double _bgmStartDsp;
        private float _sidechainDuckTimer;
        private float _sidechainDuckHold = 0.22f;
        private float _sidechainDuckTarget = 0.50f;

        public float BeatPulse { get; private set; }
        public float CurrentDuckMultiplier { get; private set; } = 1f;
        public float LastStereoPan { get; private set; }
        public int LoadedExternalBgmCount { get; private set; }
        public int LoadedExternalSfxCount { get; private set; }
        public string ActiveBgmTrackName { get; private set; } = "TitleHub";

        public AudioClip PickupClip => _pickupClip;
        public AudioClip MilestoneClip => _milestoneClip;
        public AudioSource AmbientSource => _ambientSource;
        public AudioSource TitleHubBgmSource => _bgmTitleHubSource;
        public AudioSource SfxSource => _sfxPool != null && _sfxPool.Length > 0 ? _sfxPool[0] : null;
        public int SfxPoolSize => _sfxPool != null ? _sfxPool.Length : 0;
        public int CurrentXpComboStep => _xpComboStep;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _ambientSource = CreateSource("AmbientSource", true);
            _bgmTitleHubSource = CreateSource("BgmTitleHubSource", true);
            _bgmNormalSource = CreateSource("BgmNormalSource", true);
            _bgmMidBossSource = CreateSource("BgmMidBossSource", true);
            _bgmBossSource = CreateSource("BgmBossSource", true);
            _bgmResultWinSource = CreateSource("BgmResultWinSource", true);
            _bgmResultLoseSource = CreateSource("BgmResultLoseSource", true);

            _sfxPool = new AudioSource[SfxVoiceCount];
            for (int i = 0; i < SfxVoiceCount; i++)
            {
                _sfxPool[i] = CreateSource($"SFXVoice_{i}", false);
            }

            _milestonePool = new AudioSource[MilestoneVoiceCount];
            for (int i = 0; i < MilestoneVoiceCount; i++)
            {
                _milestonePool[i] = CreateSource($"MilestoneVoice_{i}", false);
            }

            BuildAllClips();

            _ambientSource.clip = _ambientClip;
            _ambientSource.Play();

            _bgmTitleHubSource.clip = _bgmTitleHubClip;
            _bgmNormalSource.clip = _bgmNormalClip;
            _bgmMidBossSource.clip = _bgmMidBossClip;
            _bgmBossSource.clip = _bgmBossClip;
            _bgmResultWinSource.clip = _bgmResultWinClip;
            _bgmResultLoseSource.clip = _bgmResultLoseClip;

            _bgmStartDsp = AudioSettings.dspTime + 0.05;
            _bgmTitleHubSource.Play();

            GameSettings.EnsureLoaded();
            MusicVol = GameSettings.MusicVolume;
            SFXVol = GameSettings.SfxVolume;
            AudioListener.volume = GameSettings.MasterVolume;

            ApplyVolumes(instant: true);
        }

        void Update()
        {
            double elapsedDsp = Math.Max(0.0, AudioSettings.dspTime - _bgmStartDsp);
            double beatPos = elapsedDsp * BgmBeatsPerSecond;
            float beatFrac = (float)(beatPos - Math.Floor(beatPos));
            BeatPulse = Mathf.Exp(-beatFrac * 4.2f);

            if (_sidechainDuckTimer > 0f)
            {
                _sidechainDuckTimer -= Time.unscaledDeltaTime;
                float u = 1f - Mathf.Clamp01(_sidechainDuckTimer / Mathf.Max(0.05f, _sidechainDuckHold));
                CurrentDuckMultiplier = Mathf.Lerp(_sidechainDuckTarget, 1f, u * u);
                if (_sidechainDuckTimer <= 0f)
                {
                    _sidechainDuckTimer = 0f;
                    CurrentDuckMultiplier = 1f;
                }
            }
            else
            {
                CurrentDuckMultiplier = 1f;
            }

            ApplyVolumes(instant: false);
        }

        public void TriggerSidechainDuck(float minGain = 0.48f, float duration = 0.24f)
        {
            _sidechainDuckTarget = Mathf.Min(_sidechainDuckTimer > 0f ? _sidechainDuckTarget : 1f, Mathf.Clamp(minGain, 0.25f, 0.9f));
            _sidechainDuckHold = Mathf.Max(0.08f, duration);
            _sidechainDuckTimer = Mathf.Max(_sidechainDuckTimer, _sidechainDuckHold);
            CurrentDuckMultiplier = Mathf.Min(CurrentDuckMultiplier, _sidechainDuckTarget);
        }

        AudioSource CreateSource(string childName, bool loop)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            return src;
        }

        public void SetMasterVolume(float v)
        {
            AudioListener.volume = Mathf.Clamp01(v);
        }

        public void SetMusicVolume(float v)
        {
            MusicVol = Mathf.Clamp01(v);
            ApplyVolumes(instant: true);
        }

        public void SetSfxVolume(float v)
        {
            SFXVol = Mathf.Clamp01(v);
            ApplyVolumes(instant: true);
        }

        static void SyncStreamingChannel(AudioSource src, float weight, float volume, bool pauseInsteadOfStop)
        {
            if (src == null || src.clip == null) return;
            src.volume = volume;
            if (weight > 0.002f)
            {
                if (!src.isPlaying)
                {
                    if (pauseInsteadOfStop && src.time > 0.05f) src.UnPause();
                    else src.Play();
                }
            }
            else if (src.isPlaying)
            {
                if (pauseInsteadOfStop) src.Pause();
                else src.Stop();
            }
        }

        void ApplyVolumes(bool instant)
        {
            var loop = GameLoop.Instance;
            RunState state = loop != null ? loop.State : RunState.Title;
            bool inTitleOrHub = state == RunState.Title || state == RunState.Hub;
            bool inWon = state == RunState.Won;
            bool inLost = state == RunState.Lost;
            bool inRun = state == RunState.Playing || state == RunState.Paused || state == RunState.LevelUp || state == RunState.ChestReward;
            bool paused = state == RunState.Paused || state == RunState.LevelUp || state == RunState.ChestReward;
            bool awakened = inRun && loop != null && loop.IsAwakened;
            bool alphaBoss = inRun && loop != null && loop.BossSpawned && loop.BossIsAlpha;
            bool midBoss = inRun && loop != null && loop.BossSpawned && !loop.BossIsAlpha;

            bool wantBoss = alphaBoss || awakened;
            bool wantMidBoss = !wantBoss && midBoss;
            bool wantNormal = inRun && !wantBoss && !wantMidBoss;

            ActiveBgmTrackName = inTitleOrHub ? "TitleHub"
                : (inWon ? "ResultWin"
                : (inLost ? "ResultLose"
                : (wantBoss ? "BossClimax"
                : (wantMidBoss ? "MidBoss" : "BattleNormal"))));

            float targetAmb = _usingExternalBgm ? (inRun ? 0.06f : 0.14f) : (inRun ? 0.16f : 0.72f);
            float targetTitle = inTitleOrHub ? 1f : 0f;
            float targetNorm = wantNormal ? 1f : 0f;
            float targetMid = wantMidBoss ? 1f : 0f;
            float targetBoss = wantBoss ? 1f : 0f;
            float targetWin = inWon ? 1f : 0f;
            float targetLose = inLost ? 1f : 0f;

            float step = instant ? 1f : Time.unscaledDeltaTime * 2.1f;
            _wAmbient = Mathf.MoveTowards(_wAmbient, targetAmb, step);
            _wTitleHub = Mathf.MoveTowards(_wTitleHub, targetTitle, step);
            _wNormal = Mathf.MoveTowards(_wNormal, targetNorm, step);
            _wMidBoss = Mathf.MoveTowards(_wMidBoss, targetMid, step);
            _wBoss = Mathf.MoveTowards(_wBoss, targetBoss, step);
            _wResultWin = Mathf.MoveTowards(_wResultWin, targetWin, step);
            _wResultLose = Mathf.MoveTowards(_wResultLose, targetLose, step);

            float menuDuck = paused ? 0.46f : 1f;
            float musicGain = MusicVol * menuDuck * CurrentDuckMultiplier;
            float bgmScale = _usingExternalBgm ? 0.62f : 0.44f;

            if (_ambientSource != null) _ambientSource.volume = musicGain * 0.30f * _wAmbient;
            SyncStreamingChannel(_bgmTitleHubSource, _wTitleHub, musicGain * bgmScale * _wTitleHub, pauseInsteadOfStop: false);
            SyncStreamingChannel(_bgmNormalSource, _wNormal, musicGain * bgmScale * _wNormal, pauseInsteadOfStop: true);
            SyncStreamingChannel(_bgmMidBossSource, _wMidBoss, musicGain * (bgmScale * 1.04f) * _wMidBoss, pauseInsteadOfStop: false);
            SyncStreamingChannel(_bgmBossSource, _wBoss, musicGain * (bgmScale * 1.08f) * _wBoss, pauseInsteadOfStop: false);
            SyncStreamingChannel(_bgmResultWinSource, _wResultWin, musicGain * bgmScale * _wResultWin, pauseInsteadOfStop: false);
            SyncStreamingChannel(_bgmResultLoseSource, _wResultLose, musicGain * bgmScale * _wResultLose, pauseInsteadOfStop: false);

            if (_sfxPool != null)
            {
                for (int i = 0; i < _sfxPool.Length; i++)
                {
                    if (_sfxPool[i] != null) _sfxPool[i].volume = SFXVol;
                }
            }
            if (_milestonePool != null)
            {
                for (int i = 0; i < _milestonePool.Length; i++)
                {
                    if (_milestonePool[i] != null) _milestonePool[i].volume = SFXVol;
                }
            }
        }

        float ComputeStereoPan(Vector3? worldPos)
        {
            if (!worldPos.HasValue) return 0f;
            Camera cam = Camera.main;
            if (cam == null) return 0f;
            Vector3 rel = worldPos.Value - cam.transform.position;
            float lateral = Vector3.Dot(rel, cam.transform.right);
            return Mathf.Clamp(lateral * 0.048f, -0.42f, 0.42f);
        }

        void PlaySfxVoice(AudioClip clip, float volumeScale, float pitch, Vector3? worldPos = null)
        {
            if (clip == null || _sfxPool == null || _sfxPool.Length == 0 || SFXVol <= 0.001f) return;
            var src = _sfxPool[_sfxCursor];
            _sfxCursor = (_sfxCursor + 1) % _sfxPool.Length;
            float pan = ComputeStereoPan(worldPos);
            LastStereoPan = pan;
            src.panStereo = pan;
            src.pitch = pitch;
            src.volume = SFXVol;
            src.PlayOneShot(clip, volumeScale);
        }

        void PlayMilestoneVoice(AudioClip clip, float volumeScale, float pitch = 1f)
        {
            if (clip == null || _milestonePool == null || _milestonePool.Length == 0 || SFXVol <= 0.001f) return;
            var src = _milestonePool[_milestoneCursor];
            _milestoneCursor = (_milestoneCursor + 1) % _milestonePool.Length;
            src.panStereo = 0f;
            src.pitch = pitch;
            src.volume = SFXVol;
            src.PlayOneShot(clip, volumeScale);
        }

        public void PlayPickup()
        {
            float now = Time.unscaledTime;
            if (now - _lastPickupTime < 0.032f) return;
            _lastPickupTime = now;

            if (now - _lastXpStreakTime <= 0.48f)
            {
                _xpComboStep = Mathf.Min(_xpComboStep + 1, PentatonicPitch.Length - 1);
            }
            else
            {
                _xpComboStep = 0;
            }
            _lastXpStreakTime = now;

            float pitch = PentatonicPitch[_xpComboStep];
            PlaySfxVoice(_pickupClip, 0.48f, pitch);
            if (_xpComboStep >= 5 && (_xpComboStep % 3 == 2))
            {
                PlaySfxVoice(_pickupSparkleClip, 0.32f, pitch * 0.75f);
            }
        }

        static AudioClip PickVariation(AudioClip[] clips, ref int lastIdx)
        {
            if (clips == null || clips.Length == 0) return null;
            if (clips.Length == 1) return clips[0];
            int idx = UnityEngine.Random.Range(0, clips.Length);
            if (idx == lastIdx) idx = (idx + 1) % clips.Length;
            lastIdx = idx;
            return clips[idx];
        }

        public void PlayPunch(Vector3? worldPos = null)
        {
            float now = Time.unscaledTime;
            if (now - _lastPunchTime < 0.060f) return;
            _lastPunchTime = now;
            PlaySfxVoice(PickVariation(_punchClips, ref _lastPunchIdx), 0.56f, UnityEngine.Random.Range(0.93f, 1.09f), worldPos);
        }

        public void PlayBladeSlash(Vector3? worldPos = null)
        {
            float now = Time.unscaledTime;
            if (now - _lastSlashTime < 0.055f) return;
            _lastSlashTime = now;
            PlaySfxVoice(PickVariation(_slashClips, ref _lastSlashIdx), 0.50f, UnityEngine.Random.Range(0.94f, 1.10f), worldPos);
        }

        public void PlayWhip(Vector3? worldPos = null)
        {
            float now = Time.unscaledTime;
            if (now - _lastWhipTime < 0.070f) return;
            _lastWhipTime = now;
            PlaySfxVoice(PickVariation(_whipClips, ref _lastWhipIdx), 0.56f, UnityEngine.Random.Range(0.94f, 1.06f), worldPos);
        }

        public void PlayCritHit(Vector3? worldPos = null)
        {
            float now = Time.unscaledTime;
            if (now - _lastCritTime < 0.065f) return;
            _lastCritTime = now;
            PlaySfxVoice(PickVariation(_heavyClips, ref _lastHeavyIdx), 0.62f, UnityEngine.Random.Range(0.95f, 1.07f), worldPos);
        }

        public void PlayLightning(Vector3? worldPos = null)
        {
            float now = Time.unscaledTime;
            if (now - _lastLightningTime < 0.060f) return;
            _lastLightningTime = now;
            PlaySfxVoice(_lightningClip, 0.48f, UnityEngine.Random.Range(0.90f, 1.14f), worldPos);
        }

        public void PlayEnemyPop(Vector3? worldPos = null)
        {
            float now = Time.unscaledTime;
            if (now - _lastPopTime < 0.042f) return;
            _lastPopTime = now;
            PlaySfxVoice(_enemyPopClip, 0.32f, UnityEngine.Random.Range(0.88f, 1.18f), worldPos);
        }

        public void PlayExplosion(Vector3? worldPos = null)
        {
            float now = Time.unscaledTime;
            if (now - _lastExplosionTime < 0.080f) return;
            _lastExplosionTime = now;
            TriggerSidechainDuck(0.66f, 0.16f);
            AudioClip heavy = PickVariation(_heavyClips, ref _lastHeavyIdx);
            if (heavy != null) PlaySfxVoice(heavy, 0.56f, UnityEngine.Random.Range(0.86f, 1.02f), worldPos);
            PlaySfxVoice(_explosionClip, 0.44f, UnityEngine.Random.Range(0.88f, 1.08f), worldPos);
        }

        public void PlayMikiri()
        {
            TriggerSidechainDuck(0.38f, 0.32f);
            AudioClip flash = PickVariation(_mikiriFlashClips, ref _lastMikiriIdx);
            int burstIdx = _mikiriBurstClips != null && _mikiriBurstClips.Length > 0
                ? (_lastMikiriIdx >= 0 ? _lastMikiriIdx % _mikiriBurstClips.Length : 0)
                : -1;
            PlayMilestoneVoice(flash, 0.92f, UnityEngine.Random.Range(0.97f, 1.03f));
            if (burstIdx >= 0 && _mikiriBurstClips[burstIdx] != null)
            {
                PlayMilestoneVoice(_mikiriBurstClips[burstIdx], 0.78f, UnityEngine.Random.Range(0.97f, 1.03f));
            }
        }

        public void PlayHitPlayer()
        {
            TriggerSidechainDuck(0.58f, 0.20f);
            PlaySfxVoice(_hitPlayerClip, 0.74f, UnityEngine.Random.Range(0.96f, 1.04f));
        }

        public void PlayMilestone()
        {
            TriggerSidechainDuck(0.60f, 0.22f);
            PlayMilestoneVoice(_milestoneClip, 0.82f, 1f);
        }

        public void PlayAwakening()
        {
            TriggerSidechainDuck(0.36f, 0.40f);
            if (_mikiriBurstClips != null && _mikiriBurstClips.Length > 0 && _mikiriBurstClips[0] != null)
            {
                PlayMilestoneVoice(_mikiriBurstClips[0], 0.72f, 0.92f);
            }
            PlayMilestoneVoice(_awakeningClip, 0.86f, 1f);
        }

        public void PlayChestOpen()
        {
            TriggerSidechainDuck(0.55f, 0.26f);
            PlayMilestoneVoice(_chestOpenClip, 0.90f, 1f);
        }

        public void PlayEvolutionFanfare()
        {
            TriggerSidechainDuck(0.40f, 0.40f);
            PlayMilestoneVoice(_evolutionClip, 0.95f, 1f);
        }

        public void PlayWolfHowl()
        {
            TriggerSidechainDuck(0.56f, 0.30f);
            PlayMilestoneVoice(_wolfHowlClip, 0.82f, UnityEngine.Random.Range(0.95f, 1.05f));
        }

        public void PlayUiClick()
        {
            PlaySfxVoice(_uiClickClip, 0.52f, UnityEngine.Random.Range(0.97f, 1.03f));
        }

        AudioClip LoadBgmOrBuild(string resourceSubPath, Func<AudioClip> synthFallback)
        {
            AudioClip external = Resources.Load<AudioClip>("Audio/" + resourceSubPath);
            if (external != null)
            {
                LoadedExternalBgmCount++;
                return external;
            }
            return synthFallback();
        }

        AudioClip[] LoadSfxVariationsOrBuild(string[] resourceSubPaths, Func<AudioClip> synthFallback)
        {
            var list = new System.Collections.Generic.List<AudioClip>(resourceSubPaths.Length);
            for (int i = 0; i < resourceSubPaths.Length; i++)
            {
                AudioClip c = Resources.Load<AudioClip>("Audio/" + resourceSubPaths[i]);
                if (c != null)
                {
                    list.Add(c);
                    LoadedExternalSfxCount++;
                }
            }
            if (list.Count > 0) return list.ToArray();
            return new[] { synthFallback() };
        }

        static AudioClip LoadOrBuild(string resourceName, Func<AudioClip> synthFallback)
        {
            AudioClip external = Resources.Load<AudioClip>("Audio/" + resourceName);
            if (external != null) return external;
            return synthFallback();
        }

        void BuildAllClips()
        {
            LoadedExternalBgmCount = 0;
            LoadedExternalSfxCount = 0;

            _pickupClip = LoadOrBuild("SFX/se_xp_pickup", () => BuildBellPickupClip("PickupGemBell", 0.12f, 740f));
            _pickupSparkleClip = BuildTriadClip("PickupSparkle", new[] { 1174.66f, 1479.98f }, 0.055f, 0.32f);

            _punchClips = LoadSfxVariationsOrBuild(
                new[] { "SFX/se_punch_01", "SFX/se_punch_02", "SFX/se_punch_03", "SFX/se_punch_04" },
                () => BuildPunchClip("PunchImpact", 0.13f, 225f, 46f));
            _heavyClips = LoadSfxVariationsOrBuild(
                new[] { "SFX/se_heavy_01", "SFX/se_heavy_02" },
                () => BuildCritHitClip("CritImpact", 0.14f));
            _slashClips = LoadSfxVariationsOrBuild(
                new[] { "SFX/se_slash_01", "SFX/se_slash_02", "SFX/se_slash_03", "SFX/se_slash_04", "SFX/se_slash_05" },
                () => BuildBladeSlashClip("BladeSlash", 0.12f));
            _whipClips = LoadSfxVariationsOrBuild(
                new[] { "SFX/se_whip_01", "SFX/se_whip_02" },
                () => BuildWhooshClip("HoodWhip", 0.14f, 420f, 1280f, 0.40f));
            _mikiriFlashClips = LoadSfxVariationsOrBuild(
                new[] { "SFX/se_mikiri_flash_01", "SFX/se_mikiri_flash_02" },
                () => BuildMikiriLayeredClip("MikiriParryCounter", 0.46f));
            _mikiriBurstClips = LoadSfxVariationsOrBuild(
                new[] { "SFX/se_mikiri_burst_01", "SFX/se_mikiri_burst_02" },
                () => null);

            _lightningClip = LoadOrBuild("SFX/se_lightning", () => BuildLightningClip("ChainLightning", 0.17f));
            _enemyPopClip = LoadOrBuild("SFX/se_enemy_pop", () => BuildSweepClip("EnemyPop", 0.08f, 350f, 108f, 0.35f));
            _hitPlayerClip = LoadOrBuild("SFX/se_player_hit", () => BuildHitPlayerClip("PlayerHit", 0.18f));
            _milestoneClip = LoadOrBuild("SFX/se_level_up", () => BuildTriadClip("MilestoneSting", new[] { 587.33f, 739.99f, 880.00f }, 0.11f, 0.38f));
            _awakeningClip = LoadOrBuild("SFX/se_shura_awakening", () => BuildAwakeningClip("ShuraAwakening", 0.66f));
            _chestOpenClip = LoadOrBuild("SFX/se_chest_open", () => BuildTriadClip("ChestOpenRoll", new[] { 440f, 523.25f, 659.25f, 783.99f, 1046.5f }, 0.068f, 0.42f));
            _evolutionClip = LoadOrBuild("SFX/se_weapon_evolution", () => BuildTriadClip("EvolutionFanfare", new[] { 587.33f, 739.99f, 880.00f, 1174.66f, 1479.98f }, 0.108f, 0.44f));
            _explosionClip = LoadOrBuild("SFX/se_explosion", () => BuildExplosionClip("AppleBlast", 0.26f));
            _wolfHowlClip = LoadOrBuild("SFX/se_wolf_howl", () => BuildWolfHowlClip("BossWolfHowl", 0.95f));
            _uiClickClip = LoadOrBuild("SFX/se_ui_click", () => BuildUiClickClip("UiClick", 0.035f));

            _ambientClip = BuildForestWindBed("ForestAmbient", 6.0f);
            _bgmTitleHubClip = LoadBgmOrBuild("BGM/bgm_title_hub", () => BuildBgmTitleHub("BgmTitleHub", 8.0f));
            _bgmNormalClip = LoadBgmOrBuild("BGM/bgm_battle_normal", () => BuildBgmNormal("BgmNormalForest", 8.0f));
            _bgmMidBossClip = LoadBgmOrBuild("BGM/bgm_midboss", () => BuildBgmAwakened("BgmMidBossFallback", 8.0f));
            _bgmBossClip = LoadBgmOrBuild("BGM/bgm_boss", () => BuildBgmBoss("BgmCrimsonBoss", 8.0f));
            _bgmResultWinClip = LoadBgmOrBuild("BGM/bgm_result_win", () => BuildBgmTitleHub("BgmResultWinFallback", 8.0f));
            _bgmResultLoseClip = LoadBgmOrBuild("BGM/bgm_result_lose", () => BuildBgmTitleHub("BgmResultLoseFallback", 8.0f));
            _usingExternalBgm = LoadedExternalBgmCount > 0;
        }

        AudioClip BuildBellPickupClip(string clipName, float duration, float baseFreq)
        {
            int len = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / len;
                float s1 = Mathf.Sin(2f * Mathf.PI * baseFreq * t);
                float s2 = Mathf.Sin(2f * Mathf.PI * (baseFreq * 2.0f) * t) * 0.44f;
                float s3 = Mathf.Sin(2f * Mathf.PI * (baseFreq * 3.01f) * t) * 0.22f;
                float env = FadeEnvelope(i, len, 0.005f) * Mathf.Exp(-u * 4.5f);
                data[i] = (s1 + s2 + s3) * 0.35f * env;
            }
            return CreateClip(clipName, data);
        }

        AudioClip BuildBladeSlashClip(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float phase = 0f;
            float prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float u = (float)i / len;
                float freq = Mathf.Lerp(2800f, 1220f, u * u);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float white = UnityEngine.Random.value * 2f - 1f;
                float hpNoise = white - prev * 0.78f;
                prev = white;
                float ring = Mathf.Sin(phase) * 0.36f * Mathf.Exp(-u * 6.2f);
                float air = hpNoise * 0.34f * Mathf.Exp(-u * 5.0f);
                data[i] = Mathf.Clamp((ring + air) * FadeEnvelope(i, len, 0.005f), -0.92f, 0.92f);
            }
            return CreateClip(clipName, data);
        }

        AudioClip BuildWhooshClip(string clipName, float duration, float f0, float f1, float amp)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float u = (float)i / len;
                float white = UnityEngine.Random.value * 2f - 1f;
                float smooth = Mathf.Lerp(0.14f, 0.44f, Mathf.Sin(u * Mathf.PI));
                lp = Mathf.Lerp(lp, white, smooth);
                float freq = Mathf.Lerp(f0, f1, Mathf.Sin(u * Mathf.PI));
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float tone = Mathf.Sin(phase) * 0.20f;
                float swell = Mathf.Sin(u * Mathf.PI);
                data[i] = (lp * 0.82f + tone) * amp * swell * FadeEnvelope(i, len, 0.005f);
            }
            return CreateClip(clipName, data);
        }

        AudioClip BuildCritHitClip(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float subPhase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / len;
                subPhase += (2f * Mathf.PI * Mathf.Lerp(290f, 68f, u)) / SampleRate;
                float ping = (Mathf.Sin(2f * Mathf.PI * 1975.5f * t) * 0.56f + Mathf.Sin(2f * Mathf.PI * 2960f * t) * 0.38f) * Mathf.Exp(-u * 6.8f);
                float punch = Mathf.Sin(subPhase) * 0.48f * Mathf.Exp(-u * 9.5f);
                data[i] = Mathf.Clamp((ping + punch) * 0.55f * FadeEnvelope(i, len, 0.005f), -0.95f, 0.95f);
            }
            return CreateClip(clipName, data);
        }

        AudioClip BuildLightningClip(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float phase = 0f;
            float prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float u = (float)i / len;
                float chirp = Mathf.Lerp(3350f, 360f, Mathf.Pow(u, 0.65f));
                phase += (2f * Mathf.PI * chirp) / SampleRate;
                float white = UnityEngine.Random.value * 2f - 1f;
                float crackle = (white - prev * 0.85f) * (Mathf.Sin(u * Mathf.PI * 14f) > 0f ? 1f : 0.35f);
                prev = white;
                float zap = Mathf.Clamp(Mathf.Sin(phase) * 1.85f, -0.82f, 0.82f) * 0.34f;
                float env = Mathf.Exp(-u * 4.2f) * FadeEnvelope(i, len, 0.005f);
                data[i] = Mathf.Clamp((crackle * 0.50f + zap) * env, -0.95f, 0.95f);
            }
            return CreateClip(clipName, data);
        }

        AudioClip BuildMikiriLayeredClip(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float subPhase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float sample = 0f;

                // Layer 1 (0.00s - 0.075s): Razor-sharp katana parry glint
                if (t < 0.075f)
                {
                    float u1 = t / 0.075f;
                    float metal = Mathf.Sin(2f * Mathf.PI * 2349f * t) * 0.55f
                                + Mathf.Sin(2f * Mathf.PI * 3520f * t) * 0.35f
                                + Mathf.Sin(2f * Mathf.PI * 4698f * t) * 0.18f;
                    sample += metal * Mathf.Exp(-u1 * 8.5f) * 0.62f;
                }

                // Layer 2 (0.04s onward): Time-freeze sub-bass drop + resonant cyan bell chord + wind rush
                if (t >= 0.040f)
                {
                    float t2 = t - 0.040f;
                    float u2 = t2 / Mathf.Max(0.01f, duration - 0.040f);
                    subPhase += (2f * Mathf.PI * Mathf.Lerp(175f, 40f, Mathf.Pow(u2, 0.7f))) / SampleRate;
                    float boom = Mathf.Sin(subPhase) * Mathf.Exp(-u2 * 5.8f) * 0.56f;
                    float bell = (Mathf.Sin(2f * Mathf.PI * 880f * t2) * 0.45f
                                + Mathf.Sin(2f * Mathf.PI * 1318.5f * t2) * 0.35f
                                + Mathf.Sin(2f * Mathf.PI * 1760f * t2) * 0.25f) * Mathf.Exp(-u2 * 4.0f) * 0.48f;
                    float wind = (UnityEngine.Random.value * 2f - 1f) * Mathf.Exp(-u2 * 9f) * 0.14f;
                    sample += boom + bell + wind;
                }

                data[i] = Mathf.Clamp(sample * FadeEnvelope(i, len, 0.005f), -0.96f, 0.96f);
            }
            return CreateClip(clipName, data);
        }

        AudioClip BuildAwakeningClip(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float[] chord = { 293.66f, 440.00f, 587.33f, 880.00f, 1174.66f };
            float sweepPhase = 0f;
            float taikoPhase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / len;
                sweepPhase += (2f * Mathf.PI * Mathf.Lerp(140f, 587.33f, Mathf.Pow(u, 0.55f))) / SampleRate;
                taikoPhase += (2f * Mathf.PI * Mathf.Lerp(120f, 38f, Mathf.Clamp01(u * 3f))) / SampleRate;
                float taiko = Mathf.Sin(taikoPhase) * Mathf.Exp(-u * 6.5f) * 0.48f;
                float riser = Mathf.Sin(sweepPhase) * 0.24f * (1f - u * 0.5f);
                float harmonic = 0f;
                for (int c = 0; c < chord.Length; c++)
                {
                    float entry = Mathf.Clamp01((u - c * 0.065f) * 8f);
                    harmonic += Mathf.Sin(2f * Mathf.PI * chord[c] * t) * entry * (0.22f - c * 0.02f);
                }
                float flameRoar = (UnityEngine.Random.value * 2f - 1f) * Mathf.Exp(-u * 4.2f) * 0.16f;
                float env = FadeEnvelope(i, len, 0.006f) * Mathf.Pow(1f - u * 0.52f, 1.15f);
                data[i] = Mathf.Clamp((taiko + riser + harmonic + flameRoar) * env, -0.96f, 0.96f);
            }
            return CreateClip(clipName, data);
        }

        AudioClip BuildExplosionClip(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float phase = 0f;
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float u = (float)i / len;
                phase += (2f * Mathf.PI * Mathf.Lerp(145f, 30f, Mathf.Pow(u, 0.68f))) / SampleRate;
                float sub = Mathf.Sin(phase) * Mathf.Exp(-u * 4.8f) * 0.72f;
                float white = UnityEngine.Random.value * 2f - 1f;
                lp = Mathf.Lerp(lp, white, Mathf.Lerp(0.48f, 0.08f, u));
                float crackle = lp * Mathf.Exp(-u * 4.2f) * 0.54f;
                data[i] = Mathf.Clamp((sub + crackle) * FadeEnvelope(i, len, 0.005f), -0.96f, 0.96f);
            }
            return CreateClip(clipName, data);
        }

        AudioClip BuildWolfHowlClip(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float u = (float)i / len;
                float arch = Mathf.Sin(u * Mathf.PI);
                float vibrato = Mathf.Sin(u * Mathf.PI * 16f) * 14f * arch;
                float freq = Mathf.Lerp(210f, 520f, Mathf.Pow(arch, 0.65f)) + vibrato;
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float body = Mathf.Sin(phase) * 0.45f + Mathf.Sin(phase * 2.0f) * 0.22f + Mathf.Sin(phase * 3.0f) * 0.10f;
                float breath = (UnityEngine.Random.value * 2f - 1f) * 0.06f * arch;
                float env = Mathf.Pow(arch, 0.8f) * FadeEnvelope(i, len, 0.02f);
                data[i] = Mathf.Clamp((body + breath) * 0.55f * env, -0.9f, 0.9f);
            }
            return CreateClip(clipName, data);
        }

        AudioClip BuildHitPlayerClip(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float u = (float)i / len;
                phase += (2f * Mathf.PI * Mathf.Lerp(220f, 65f, u)) / SampleRate;
                float raw = Mathf.Clamp(Mathf.Sin(phase) * 1.65f, -0.9f, 0.9f) * 0.52f;
                float crunch = (UnityEngine.Random.value * 2f - 1f) * Mathf.Exp(-u * 10f) * 0.30f;
                data[i] = Mathf.Clamp((raw + crunch) * (1f - u * 0.7f) * FadeEnvelope(i, len, 0.005f), -0.95f, 0.95f);
            }
            return CreateClip(clipName, data);
        }

        AudioClip BuildUiClickClip(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / len;
                float pop = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(1150f, 720f, u) * t) * 0.45f;
                float click = (UnityEngine.Random.value * 2f - 1f) * Mathf.Exp(-u * 14f) * 0.22f;
                data[i] = (pop + click) * Mathf.Exp(-u * 6f) * FadeEnvelope(i, len, 0.004f);
            }
            return CreateClip(clipName, data);
        }

        AudioClip BuildSweepClip(string clipName, float duration, float f0, float f1, float amp)
        {
            int len = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = Mathf.Lerp(f0, f1, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float env = FadeEnvelope(i, len, 0.005f) * (1f - t * 0.65f);
                data[i] = Mathf.Sin(phase) * amp * env;
            }
            return CreateClip(clipName, data);
        }

        AudioClip BuildPunchClip(string clipName, float duration, float f0, float f1)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = Mathf.Lerp(f0, f1, Mathf.Pow(t, 0.7f));
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float noise = (UnityEngine.Random.value * 2f - 1f) * Mathf.Exp(-t * 16f) * 0.36f;
                float body = Mathf.Sin(phase) * Mathf.Exp(-t * 8.2f) * 0.60f;
                data[i] = Mathf.Clamp((body + noise) * FadeEnvelope(i, len, 0.005f), -0.95f, 0.95f);
            }
            return CreateClip(clipName, data);
        }

        AudioClip BuildTriadClip(string clipName, float[] notes, float noteDur, float amp)
        {
            int noteSamples = Mathf.RoundToInt(noteDur * SampleRate);
            int total = noteSamples * notes.Length;
            float[] data = new float[total];
            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                int offset = n * noteSamples;
                int span = Mathf.Min(total - offset, Mathf.RoundToInt(noteDur * 1.45f * SampleRate));
                for (int i = 0; i < span; i++)
                {
                    float t = (float)i / span;
                    float sec = i / (float)SampleRate;
                    float s = Mathf.Sin(2f * Mathf.PI * freq * sec) + Mathf.Sin(2f * Mathf.PI * freq * 2f * sec) * 0.28f;
                    float warm = Mathf.Clamp(s * 1.15f, -0.85f, 0.85f);
                    float env = FadeEnvelope(i, span, 0.005f) * Mathf.Exp(-t * 2.2f);
                    data[offset + i] += warm * amp * env * 0.55f;
                }
            }
            return CreateClip(clipName, data);
        }

        AudioClip BuildForestWindBed(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float brown = 0f;
            for (int i = 0; i < len; i++)
            {
                float white = UnityEngine.Random.value * 2f - 1f;
                brown = Mathf.Clamp((brown + white * 0.024f) * 0.996f, -0.7f, 0.7f);
                float t = (float)i / len;
                float sec = i / (float)SampleRate;
                float swell = 0.72f + 0.28f * Mathf.Sin(t * Mathf.PI * 2f);
                float pad = (Mathf.Sin(2f * Mathf.PI * 146.83f * sec) + Mathf.Sin(2f * Mathf.PI * 220.0f * sec) * 0.6f) * 0.045f * swell;
                data[i] = (brown * 0.20f * swell + pad) * LoopFadeEnvelope(i, len, 0.04f);
            }
            return CreateClip(clipName, data);
        }

        /// <summary>
        /// 120 BPM (8.0s) Gothic Fairytale Music-Box & Celtic Harp/Cello Pizzicato theme for Title & Hub.
        /// </summary>
        AudioClip BuildBgmTitleHub(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            // D minor gothic music-box melody (D5, A4, F5, E5, D5, C5, Bb4, A4 ...)
            float[] musicBox =
            {
                587.33f, 440.00f, 698.46f, 659.25f, 587.33f, 523.25f, 466.16f, 440.00f,
                523.25f, 392.00f, 587.33f, 523.25f, 466.16f, 440.00f, 349.23f, 0f,
                587.33f, 440.00f, 698.46f, 880.00f, 783.99f, 698.46f, 659.25f, 587.33f,
                523.25f, 466.16f, 440.00f, 392.00f, 349.23f, 329.63f, 293.66f, 0f
            };
            float[] celloRoots = { 146.83f, 116.54f, 130.81f, 110.00f }; // Dm - Bb - C - Am

            const int steps = 32;
            float stepSec = duration / steps;

            for (int i = 0; i < len; i++)
            {
                float sec = i / (float)SampleRate;
                int stepIdx = Mathf.Min(steps - 1, Mathf.FloorToInt(sec / stepSec));
                float local = (sec - stepIdx * stepSec) / stepSec;

                // Cello warm bowed pad + pizzicato on bar starts
                int bar = (stepIdx / 8) % celloRoots.Length;
                float rootF = celloRoots[bar];
                float pad = (Mathf.Sin(2f * Mathf.PI * rootF * sec) * 0.65f
                           + Mathf.Sin(2f * Mathf.PI * rootF * 1.5f * sec) * 0.32f
                           + Mathf.Sin(2f * Mathf.PI * rootF * 2.0f * sec) * 0.18f) * 0.10f;

                float pizz = 0f;
                if (stepIdx % 4 == 0)
                {
                    pizz = Mathf.Sin(2f * Mathf.PI * rootF * sec) * Mathf.Exp(-local * 5.2f) * 0.18f;
                }

                // Antique music-box chime tine with bell overtone
                float chime = 0f;
                float mf = musicBox[stepIdx];
                if (mf > 1f)
                {
                    float cEnv = Mathf.Exp(-local * 3.4f) * Mathf.Clamp01(local * 28f);
                    chime = (Mathf.Sin(2f * Mathf.PI * mf * sec) * 0.72f
                           + Mathf.Sin(2f * Mathf.PI * mf * 2.0f * sec) * 0.24f
                           + Mathf.Sin(2f * Mathf.PI * mf * 4.02f * sec) * 0.12f * Mathf.Exp(-local * 8f)) * cEnv * 0.20f;
                }

                data[i] = Mathf.Clamp((pad + pizz + chime) * LoopFadeEnvelope(i, len, 0.02f), -0.85f, 0.85f);
            }
            return CreateClip(clipName, data);
        }

        /// <summary>
        /// 120 BPM (8.0s / 32 eighth-note steps) Celtic folk-rock battle forest loop in D minor.
        /// </summary>
        AudioClip BuildBgmNormal(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float[] bassPattern = { 73.42f, 73.42f, 87.31f, 87.31f, 98.00f, 98.00f, 110.00f, 82.41f };
            float[] leadPattern =
            {
                293.66f, 0f, 349.23f, 440.00f, 392.00f, 349.23f, 329.63f, 293.66f,
                349.23f, 0f, 440.00f, 523.25f, 440.00f, 392.00f, 349.23f, 0f,
                293.66f, 349.23f, 440.00f, 0f, 587.33f, 523.25f, 440.00f, 392.00f,
                440.00f, 392.00f, 349.23f, 329.63f, 293.66f, 0f, 220.00f, 0f
            };

            const int steps = 32;
            float stepSec = duration / steps;
            for (int i = 0; i < len; i++)
            {
                float sec = i / (float)SampleRate;
                int stepIdx = Mathf.Min(steps - 1, Mathf.FloorToInt(sec / stepSec));
                float local = (sec - stepIdx * stepSec) / stepSec;

                float bassFreq = bassPattern[(stepIdx / 4) % bassPattern.Length];
                float bassEnv = Mathf.Exp(-local * 3.6f);
                float bass = (Mathf.Sin(2f * Mathf.PI * bassFreq * sec) * 0.72f
                            + Mathf.Sin(2f * Mathf.PI * bassFreq * 2f * sec) * 0.34f) * bassEnv * 0.24f;

                float lead = 0f;
                float lf = leadPattern[stepIdx];
                if (lf > 1f)
                {
                    float vibrato = Mathf.Sin(sec * 28f) * 2.2f;
                    float lEnv = Mathf.Exp(-local * 4.4f) * Mathf.Clamp01(local * 18f);
                    float raw = Mathf.Sin(2f * Mathf.PI * (lf + vibrato) * sec)
                              + Mathf.Sin(2f * Mathf.PI * (lf + vibrato) * 2f * sec) * 0.38f
                              + Mathf.Sin(2f * Mathf.PI * (lf + vibrato) * 3f * sec) * 0.16f;
                    lead = Mathf.Clamp(raw * 1.15f, -0.9f, 0.9f) * lEnv * 0.18f;
                }

                // Harmony fifth chord stab on off-beats
                float chord = 0f;
                if (stepIdx % 4 == 2)
                {
                    float cEnv = Mathf.Exp(-local * 7.0f);
                    chord = (Mathf.Sin(2f * Mathf.PI * bassFreq * 4f * sec) + Mathf.Sin(2f * Mathf.PI * bassFreq * 6f * sec) * 0.7f) * cEnv * 0.08f;
                }

                float perc = 0f;
                if (stepIdx % 2 == 0)
                {
                    float kEnv = Mathf.Exp(-local * 13f);
                    perc = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(118f, 45f, local) * (local * stepSec)) * kEnv * 0.23f;
                }
                else
                {
                    float hEnv = Mathf.Exp(-local * 24f);
                    perc = (Mathf.Sin(i * 0.37f) * 0.5f + Mathf.Sin(i * 0.71f) * 0.5f) * hEnv * 0.06f;
                }

                data[i] = Mathf.Clamp((bass + lead + chord + perc) * LoopFadeEnvelope(i, len, 0.015f), -0.88f, 0.88f);
            }
            return CreateClip(clipName, data);
        }

        /// <summary>
        /// 120 BPM (8.0s) high-octane Shura Awakening layer (blazing shamisen/lead octave arpeggio + driving kick/snare).
        /// </summary>
        AudioClip BuildBgmAwakened(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float[] arp = { 587.33f, 698.46f, 880.00f, 1046.50f, 880.00f, 698.46f, 587.33f, 880.00f };
            const int steps = 64;
            float stepSec = duration / steps;

            for (int i = 0; i < len; i++)
            {
                float sec = i / (float)SampleRate;
                int stepIdx = Mathf.Min(steps - 1, Mathf.FloorToInt(sec / stepSec));
                float local = (sec - stepIdx * stepSec) / stepSec;

                float af = arp[stepIdx % arp.Length];
                float aEnv = Mathf.Exp(-local * 5.0f) * Mathf.Clamp01(local * 22f);
                float sawish = Mathf.Clamp((Mathf.Sin(2f * Mathf.PI * af * sec) + Mathf.Sin(2f * Mathf.PI * af * 2f * sec) * 0.45f) * 1.45f, -0.85f, 0.85f);
                float lead = sawish * aEnv * 0.18f;

                float bassF = (stepIdx / 16) % 2 == 0 ? 146.83f : 174.61f;
                float bass = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * bassF * sec) * 1.35f, -0.82f, 0.82f) * Mathf.Exp(-local * 4.0f) * 0.21f;

                float drum = 0f;
                if (stepIdx % 4 == 0)
                {
                    drum = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(150f, 44f, local) * (local * stepSec)) * Mathf.Exp(-local * 11.5f) * 0.30f;
                }
                else if (stepIdx % 4 == 2)
                {
                    drum = (UnityEngine.Random.value * 2f - 1f) * Mathf.Exp(-local * 15f) * 0.15f;
                }

                data[i] = Mathf.Clamp((lead + bass + drum) * LoopFadeEnvelope(i, len, 0.015f), -0.90f, 0.90f);
            }
            return CreateClip(clipName, data);
        }

        /// <summary>
        /// 120 BPM (8.0s) ominous Boss & Crimson Moon Hard layer (Taiko war drums + pipe-organ fifths + Phrygian ostinato).
        /// </summary>
        AudioClip BuildBgmBoss(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float[] riff = { 73.42f, 73.42f, 77.78f, 73.42f, 87.31f, 77.78f, 110.00f, 103.83f };
            const int steps = 32;
            float stepSec = duration / steps;

            for (int i = 0; i < len; i++)
            {
                float sec = i / (float)SampleRate;
                int stepIdx = Mathf.Min(steps - 1, Mathf.FloorToInt(sec / stepSec));
                float local = (sec - stepIdx * stepSec) / stepSec;

                float rf = riff[stepIdx % riff.Length];
                float rEnv = Mathf.Exp(-local * 4.2f);
                float ostinato = Mathf.Clamp((Mathf.Sin(2f * Mathf.PI * rf * sec) + Mathf.Sin(2f * Mathf.PI * rf * 2f * sec) * 0.58f + Mathf.Sin(2f * Mathf.PI * rf * 3f * sec) * 0.25f) * 1.3f, -0.86f, 0.86f) * rEnv * 0.23f;

                float taiko = 0f;
                if (stepIdx % 4 == 0 || stepIdx % 8 == 3 || stepIdx % 8 == 6)
                {
                    taiko = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(98f, 36f, local) * (local * stepSec)) * Mathf.Exp(-local * 7.8f) * 0.34f;
                }

                float organ = (Mathf.Sin(2f * Mathf.PI * 146.83f * sec)
                             + Mathf.Sin(2f * Mathf.PI * 220.0f * sec) * 0.72f
                             + Mathf.Sin(2f * Mathf.PI * 293.66f * sec) * 0.45f
                             + Mathf.Sin(2f * Mathf.PI * 311.13f * sec) * 0.32f) * 0.068f;

                data[i] = Mathf.Clamp((ostinato + taiko + organ) * LoopFadeEnvelope(i, len, 0.015f), -0.90f, 0.90f);
            }
            return CreateClip(clipName, data);
        }

        static AudioClip CreateClip(string clipName, float[] data)
        {
            var clip = AudioClip.Create(clipName, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float FadeEnvelope(int i, int len, float fadeSec)
        {
            int fadeSamples = Mathf.Max(1, Mathf.RoundToInt(fadeSec * SampleRate));
            float fi = i < fadeSamples ? (float)i / fadeSamples : 1f;
            float fo = (len - 1 - i) < fadeSamples ? (float)(len - 1 - i) / fadeSamples : 1f;
            return Mathf.Clamp01(Mathf.Min(fi, fo));
        }

        static float LoopFadeEnvelope(int i, int len, float fadeSec)
        {
            int fadeSamples = Mathf.Max(1, Mathf.RoundToInt(fadeSec * SampleRate));
            if (i < fadeSamples) return (float)i / fadeSamples;
            if (len - 1 - i < fadeSamples) return (float)(len - 1 - i) / fadeSamples;
            return 1f;
        }
    }
}
