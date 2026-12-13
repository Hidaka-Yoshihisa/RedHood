using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Multi-voice procedural audio synthesizer with per-SFX voice pooling, throttling,
    /// escalating pentatonic XP pickup arpeggios, layered weapon/action SE,
    /// and beat-synced dynamic procedural BGM (Forest / Awakening / Boss & Crimson Moon).
    /// </summary>
    public class SynthAudioManager : MonoBehaviour
    {
        public static SynthAudioManager Instance { get; private set; }

        [Range(0f, 1f)] public float MusicVol = 0.65f;
        [Range(0f, 1f)] public float SFXVol = 0.80f;

        private const int SfxVoiceCount = 6;
        private const int MilestoneVoiceCount = 2;
        private const int SampleRate = 44100;

        private AudioSource _ambientSource;
        private AudioSource _bgmNormalSource;
        private AudioSource _bgmAwakenedSource;
        private AudioSource _bgmBossSource;
        private AudioSource[] _sfxPool;
        private AudioSource[] _milestonePool;
        private int _sfxCursor;
        private int _milestoneCursor;

        private AudioClip _pickupClip;
        private AudioClip _pickupSparkleClip;
        private AudioClip _punchClip;
        private AudioClip _bladeSlashClip;
        private AudioClip _whipClip;
        private AudioClip _critClip;
        private AudioClip _lightningClip;
        private AudioClip _mikiriClip;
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
        private AudioClip _bgmNormalClip;
        private AudioClip _bgmAwakenedClip;
        private AudioClip _bgmBossClip;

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

        // Smooth BGM stem crossfade weights (0..1)
        private float _wAmbient = 1f;
        private float _wNormal;
        private float _wAwakened;
        private float _wBoss;

        public AudioClip PickupClip => _pickupClip;
        public AudioClip MilestoneClip => _milestoneClip;
        public AudioSource AmbientSource => _ambientSource;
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
            _bgmNormalSource = CreateSource("BgmNormalSource", true);
            _bgmAwakenedSource = CreateSource("BgmAwakenedSource", true);
            _bgmBossSource = CreateSource("BgmBossSource", true);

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

            _bgmNormalSource.clip = _bgmNormalClip;
            _bgmAwakenedSource.clip = _bgmAwakenedClip;
            _bgmBossSource.clip = _bgmBossClip;

            // Start all 3 dynamic BGM stems at exact same DSP time for seamless beat-synced crossfading
            double startDsp = AudioSettings.dspTime + 0.05;
            _bgmNormalSource.PlayScheduled(startDsp);
            _bgmAwakenedSource.PlayScheduled(startDsp);
            _bgmBossSource.PlayScheduled(startDsp);

            ApplyVolumes(instant: true);
        }

        void Update()
        {
            ApplyVolumes(instant: false);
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

        void ApplyVolumes(bool instant)
        {
            var loop = GameLoop.Instance;
            RunState state = loop != null ? loop.State : RunState.Title;
            bool inRun = state == RunState.Playing || state == RunState.Paused || state == RunState.LevelUp || state == RunState.ChestReward;
            bool paused = state == RunState.Paused || state == RunState.LevelUp || state == RunState.ChestReward;
            bool awakened = inRun && loop != null && loop.IsAwakened;
            bool bossOrHard = inRun && loop != null && (loop.BossSpawned || loop.ActiveDifficulty == DifficultyMode.CrimsonMoonHard);

            float targetAmb = inRun ? 0.16f : 1.0f;
            float targetNorm = inRun ? (awakened ? 0.25f : (bossOrHard ? 0.30f : 1.0f)) : 0f;
            float targetAwake = awakened ? 1.0f : 0f;
            float targetBoss = bossOrHard ? (awakened ? 0.45f : 1.0f) : 0f;

            float step = instant ? 1f : Time.unscaledDeltaTime * 2.8f;
            _wAmbient = Mathf.MoveTowards(_wAmbient, targetAmb, step);
            _wNormal = Mathf.MoveTowards(_wNormal, targetNorm, step);
            _wAwakened = Mathf.MoveTowards(_wAwakened, targetAwake, step);
            _wBoss = Mathf.MoveTowards(_wBoss, targetBoss, step);

            float duck = paused ? 0.48f : 1f; // -6 dB ducking in menus/modals
            float musicGain = MusicVol * duck;

            if (_ambientSource != null) _ambientSource.volume = musicGain * 0.34f * _wAmbient;
            if (_bgmNormalSource != null) _bgmNormalSource.volume = musicGain * 0.34f * _wNormal;
            if (_bgmAwakenedSource != null) _bgmAwakenedSource.volume = musicGain * 0.38f * _wAwakened;
            if (_bgmBossSource != null) _bgmBossSource.volume = musicGain * 0.36f * _wBoss;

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

        void PlaySfxVoice(AudioClip clip, float volumeScale, float pitch)
        {
            if (clip == null || _sfxPool == null || _sfxPool.Length == 0 || SFXVol <= 0.001f) return;
            var src = _sfxPool[_sfxCursor];
            _sfxCursor = (_sfxCursor + 1) % _sfxPool.Length;
            src.pitch = pitch;
            src.volume = SFXVol;
            src.PlayOneShot(clip, volumeScale);
        }

        void PlayMilestoneVoice(AudioClip clip, float volumeScale, float pitch = 1f)
        {
            if (clip == null || _milestonePool == null || _milestonePool.Length == 0 || SFXVol <= 0.001f) return;
            var src = _milestonePool[_milestoneCursor];
            _milestoneCursor = (_milestoneCursor + 1) % _milestonePool.Length;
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
            PlaySfxVoice(_pickupClip, 0.46f, pitch);
            if (_xpComboStep >= 5 && (_xpComboStep % 3 == 2))
            {
                PlaySfxVoice(_pickupSparkleClip, 0.30f, pitch * 0.75f);
            }
        }

        public void PlayPunch()
        {
            float now = Time.unscaledTime;
            if (now - _lastPunchTime < 0.055f) return;
            _lastPunchTime = now;
            PlaySfxVoice(_punchClip, 0.46f, Random.Range(0.91f, 1.11f));
        }

        public void PlayBladeSlash()
        {
            float now = Time.unscaledTime;
            if (now - _lastSlashTime < 0.048f) return;
            _lastSlashTime = now;
            PlaySfxVoice(_bladeSlashClip, 0.42f, Random.Range(0.94f, 1.12f));
        }

        public void PlayWhip()
        {
            float now = Time.unscaledTime;
            if (now - _lastWhipTime < 0.060f) return;
            _lastWhipTime = now;
            PlaySfxVoice(_whipClip, 0.46f, Random.Range(0.93f, 1.07f));
        }

        public void PlayCritHit()
        {
            float now = Time.unscaledTime;
            if (now - _lastCritTime < 0.055f) return;
            _lastCritTime = now;
            PlaySfxVoice(_critClip, 0.48f, Random.Range(0.96f, 1.08f));
        }

        public void PlayLightning()
        {
            float now = Time.unscaledTime;
            if (now - _lastLightningTime < 0.060f) return;
            _lastLightningTime = now;
            PlaySfxVoice(_lightningClip, 0.45f, Random.Range(0.90f, 1.14f));
        }

        public void PlayEnemyPop()
        {
            float now = Time.unscaledTime;
            if (now - _lastPopTime < 0.042f) return;
            _lastPopTime = now;
            PlaySfxVoice(_enemyPopClip, 0.30f, Random.Range(0.88f, 1.18f));
        }

        public void PlayExplosion()
        {
            float now = Time.unscaledTime;
            if (now - _lastExplosionTime < 0.075f) return;
            _lastExplosionTime = now;
            PlaySfxVoice(_explosionClip, 0.56f, Random.Range(0.88f, 1.10f));
        }

        public void PlayMikiri()
        {
            PlayMilestoneVoice(_mikiriClip, 0.90f, 1f);
        }

        public void PlayHitPlayer()
        {
            PlaySfxVoice(_hitPlayerClip, 0.72f, Random.Range(0.96f, 1.04f));
        }

        public void PlayMilestone()
        {
            PlayMilestoneVoice(_milestoneClip, 0.80f, 1f);
        }

        public void PlayAwakening()
        {
            PlayMilestoneVoice(_awakeningClip, 0.88f, 1f);
        }

        public void PlayChestOpen()
        {
            PlayMilestoneVoice(_chestOpenClip, 0.88f, 1f);
        }

        public void PlayEvolutionFanfare()
        {
            PlayMilestoneVoice(_evolutionClip, 0.92f, 1f);
        }

        public void PlayWolfHowl()
        {
            PlayMilestoneVoice(_wolfHowlClip, 0.78f, Random.Range(0.95f, 1.05f));
        }

        public void PlayUiClick()
        {
            PlaySfxVoice(_uiClickClip, 0.52f, Random.Range(0.97f, 1.03f));
        }

        void BuildAllClips()
        {
            _pickupClip = BuildBellPickupClip("PickupGemBell", 0.11f, 740f);
            _pickupSparkleClip = BuildTriadClip("PickupSparkle", new[] { 1174.66f, 1479.98f }, 0.055f, 0.30f);
            _punchClip = BuildPunchClip("PunchImpact", 0.12f, 215f, 48f);
            _bladeSlashClip = BuildBladeSlashClip("BladeSlash", 0.11f);
            _whipClip = BuildWhooshClip("HoodWhip", 0.14f, 420f, 1250f, 0.38f);
            _critClip = BuildCritHitClip("CritImpact", 0.13f);
            _lightningClip = BuildLightningClip("ChainLightning", 0.16f);
            _enemyPopClip = BuildSweepClip("EnemyPop", 0.075f, 340f, 110f, 0.34f);
            _mikiriClip = BuildMikiriLayeredClip("MikiriParryCounter", 0.42f);
            _hitPlayerClip = BuildHitPlayerClip("PlayerHit", 0.18f);
            _milestoneClip = BuildTriadClip("MilestoneSting", new[] { 587.33f, 739.99f, 880.00f }, 0.11f, 0.36f);
            _awakeningClip = BuildAwakeningClip("ShuraAwakening", 0.62f);
            _chestOpenClip = BuildTriadClip("ChestOpenRoll", new[] { 440f, 523.25f, 659.25f, 783.99f, 1046.5f }, 0.065f, 0.40f);
            _evolutionClip = BuildTriadClip("EvolutionFanfare", new[] { 587.33f, 739.99f, 880.00f, 1174.66f, 1479.98f }, 0.105f, 0.42f);
            _explosionClip = BuildExplosionClip("AppleBlast", 0.24f);
            _wolfHowlClip = BuildWolfHowlClip("BossWolfHowl", 0.95f);
            _uiClickClip = BuildUiClickClip("UiClick", 0.035f);

            _ambientClip = BuildForestWindBed("ForestAmbient", 6.0f);
            _bgmNormalClip = BuildBgmNormal("BgmNormalForest", 8.0f);
            _bgmAwakenedClip = BuildBgmAwakened("BgmShuraAwakened", 8.0f);
            _bgmBossClip = BuildBgmBoss("BgmCrimsonBoss", 8.0f);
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
                float s2 = Mathf.Sin(2f * Mathf.PI * (baseFreq * 2.0f) * t) * 0.42f;
                float s3 = Mathf.Sin(2f * Mathf.PI * (baseFreq * 3.01f) * t) * 0.18f;
                float env = FadeEnvelope(i, len, 0.005f) * Mathf.Exp(-u * 4.5f);
                data[i] = (s1 + s2 + s3) * 0.34f * env;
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
                float freq = Mathf.Lerp(2650f, 1280f, u * u);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float white = Random.value * 2f - 1f;
                float hpNoise = white - prev * 0.78f;
                prev = white;
                float ring = Mathf.Sin(phase) * 0.35f * Mathf.Exp(-u * 6.5f);
                float air = hpNoise * 0.32f * Mathf.Exp(-u * 5.0f);
                data[i] = Mathf.Clamp((ring + air) * FadeEnvelope(i, len, 0.005f), -0.9f, 0.9f);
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
                float white = Random.value * 2f - 1f;
                float smooth = Mathf.Lerp(0.14f, 0.42f, Mathf.Sin(u * Mathf.PI));
                lp = Mathf.Lerp(lp, white, smooth);
                float freq = Mathf.Lerp(f0, f1, Mathf.Sin(u * Mathf.PI));
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float tone = Mathf.Sin(phase) * 0.18f;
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
                subPhase += (2f * Mathf.PI * Mathf.Lerp(280f, 75f, u)) / SampleRate;
                float ping = (Mathf.Sin(2f * Mathf.PI * 1975.5f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * 2960f * t) * 0.35f) * Mathf.Exp(-u * 7f);
                float punch = Mathf.Sin(subPhase) * 0.45f * Mathf.Exp(-u * 10f);
                data[i] = Mathf.Clamp((ping + punch) * 0.52f * FadeEnvelope(i, len, 0.005f), -0.95f, 0.95f);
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
                float chirp = Mathf.Lerp(3200f, 380f, Mathf.Pow(u, 0.65f));
                phase += (2f * Mathf.PI * chirp) / SampleRate;
                float white = Random.value * 2f - 1f;
                float crackle = (white - prev * 0.85f) * (Mathf.Sin(u * Mathf.PI * 14f) > 0f ? 1f : 0.35f);
                prev = white;
                float zap = Mathf.Clamp(Mathf.Sin(phase) * 1.8f, -0.8f, 0.8f) * 0.32f;
                float env = Mathf.Exp(-u * 4.2f) * FadeEnvelope(i, len, 0.005f);
                data[i] = Mathf.Clamp((crackle * 0.48f + zap) * env, -0.95f, 0.95f);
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

                // Layer 1 (0.00s - 0.06s): Sharp metallic blade parry deflect
                if (t < 0.075f)
                {
                    float u1 = t / 0.075f;
                    float metal = Mathf.Sin(2f * Mathf.PI * 2349f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * 3520f * t) * 0.35f;
                    sample += metal * Mathf.Exp(-u1 * 9f) * 0.60f;
                }

                // Layer 2 (0.045s onward): Resonant clear chime triad + kinetic sub boom
                if (t >= 0.045f)
                {
                    float t2 = t - 0.045f;
                    float u2 = t2 / Mathf.Max(0.01f, duration - 0.045f);
                    subPhase += (2f * Mathf.PI * Mathf.Lerp(165f, 44f, u2)) / SampleRate;
                    float boom = Mathf.Sin(subPhase) * Mathf.Exp(-u2 * 6.5f) * 0.50f;
                    float bell = (Mathf.Sin(2f * Mathf.PI * 880f * t2) * 0.45f
                                + Mathf.Sin(2f * Mathf.PI * 1318.5f * t2) * 0.35f
                                + Mathf.Sin(2f * Mathf.PI * 1760f * t2) * 0.25f) * Mathf.Exp(-u2 * 4.2f) * 0.48f;
                    sample += boom + bell;
                }

                data[i] = Mathf.Clamp(sample * FadeEnvelope(i, len, 0.005f), -0.95f, 0.95f);
            }
            return CreateClip(clipName, data);
        }

        AudioClip BuildAwakeningClip(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float[] chord = { 293.66f, 440.00f, 587.33f, 880.00f, 1174.66f };
            float sweepPhase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / len;
                sweepPhase += (2f * Mathf.PI * Mathf.Lerp(140f, 587.33f, Mathf.Pow(u, 0.55f))) / SampleRate;
                float riser = Mathf.Sin(sweepPhase) * 0.26f * (1f - u * 0.5f);
                float harmonic = 0f;
                for (int c = 0; c < chord.Length; c++)
                {
                    float entry = Mathf.Clamp01((u - c * 0.07f) * 8f);
                    harmonic += Mathf.Sin(2f * Mathf.PI * chord[c] * t) * entry * (0.22f - c * 0.02f);
                }
                float env = FadeEnvelope(i, len, 0.006f) * Mathf.Pow(1f - u * 0.55f, 1.2f);
                data[i] = Mathf.Clamp((riser + harmonic) * env, -0.95f, 0.95f);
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
                phase += (2f * Mathf.PI * Mathf.Lerp(135f, 30f, Mathf.Pow(u, 0.7f))) / SampleRate;
                float sub = Mathf.Sin(phase) * Mathf.Exp(-u * 5.2f) * 0.68f;
                float white = Random.value * 2f - 1f;
                lp = Mathf.Lerp(lp, white, Mathf.Lerp(0.45f, 0.08f, u));
                float crackle = lp * Mathf.Exp(-u * 4.5f) * 0.52f;
                data[i] = Mathf.Clamp((sub + crackle) * FadeEnvelope(i, len, 0.005f), -0.95f, 0.95f);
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
                float breath = (Random.value * 2f - 1f) * 0.06f * arch;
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
                phase += (2f * Mathf.PI * Mathf.Lerp(220f, 68f, u)) / SampleRate;
                float raw = Mathf.Clamp(Mathf.Sin(phase) * 1.6f, -0.9f, 0.9f) * 0.50f;
                float crunch = (Random.value * 2f - 1f) * Mathf.Exp(-u * 10f) * 0.28f;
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
                float click = (Random.value * 2f - 1f) * Mathf.Exp(-u * 14f) * 0.22f;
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
                float noise = (Random.value * 2f - 1f) * Mathf.Exp(-t * 16f) * 0.34f;
                float body = Mathf.Sin(phase) * Mathf.Exp(-t * 8.5f) * 0.58f;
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
                float white = Random.value * 2f - 1f;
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
        /// 120 BPM (8.0s / 32 eighth-note steps) folk-battle forest loop in D minor pentatonic.
        /// </summary>
        AudioClip BuildBgmNormal(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float[] bassPattern = { 73.42f, 73.42f, 87.31f, 87.31f, 98.00f, 98.00f, 110.00f, 82.41f }; // D2 F2 G2 A2/E2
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
                float bassEnv = Mathf.Exp(-local * 3.8f);
                float bass = (Mathf.Sin(2f * Mathf.PI * bassFreq * sec) * 0.7f + Mathf.Sin(2f * Mathf.PI * bassFreq * 2f * sec) * 0.3f) * bassEnv * 0.22f;

                float lead = 0f;
                float lf = leadPattern[stepIdx];
                if (lf > 1f)
                {
                    float lEnv = Mathf.Exp(-local * 5.2f) * Mathf.Clamp01(local * 18f);
                    lead = (Mathf.Sin(2f * Mathf.PI * lf * sec) + Mathf.Sin(2f * Mathf.PI * lf * 2f * sec) * 0.25f) * lEnv * 0.16f;
                }

                // Soft kick on beats (even 8ths) + light wood click on off-beats
                float perc = 0f;
                if (stepIdx % 2 == 0)
                {
                    float kEnv = Mathf.Exp(-local * 14f);
                    perc = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 46f, local) * (local * stepSec)) * kEnv * 0.20f;
                }
                else
                {
                    float hEnv = Mathf.Exp(-local * 26f);
                    perc = (Mathf.Sin(i * 0.37f) * 0.5f + Mathf.Sin(i * 0.71f) * 0.5f) * hEnv * 0.05f;
                }

                data[i] = Mathf.Clamp((bass + lead + perc) * LoopFadeEnvelope(i, len, 0.015f), -0.85f, 0.85f);
            }
            return CreateClip(clipName, data);
        }

        /// <summary>
        /// 120 BPM (8.0s) high-octane Shura Awakening layer (blazing octave arpeggio + driving kick/snare).
        /// </summary>
        AudioClip BuildBgmAwakened(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float[] arp = { 587.33f, 698.46f, 880.00f, 1046.50f, 880.00f, 698.46f, 587.33f, 880.00f };
            const int steps = 64; // 16th-note pulse
            float stepSec = duration / steps;

            for (int i = 0; i < len; i++)
            {
                float sec = i / (float)SampleRate;
                int stepIdx = Mathf.Min(steps - 1, Mathf.FloorToInt(sec / stepSec));
                float local = (sec - stepIdx * stepSec) / stepSec;

                float af = arp[stepIdx % arp.Length];
                float aEnv = Mathf.Exp(-local * 5.0f) * Mathf.Clamp01(local * 20f);
                float sawish = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * af * sec) * 1.4f, -0.8f, 0.8f);
                float lead = sawish * aEnv * 0.17f;

                float bassF = (stepIdx / 16) % 2 == 0 ? 146.83f : 174.61f;
                float bass = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * bassF * sec) * 1.3f, -0.8f, 0.8f) * Mathf.Exp(-local * 4.2f) * 0.19f;

                float drum = 0f;
                if (stepIdx % 4 == 0)
                {
                    drum = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(145f, 44f, local) * (local * stepSec)) * Mathf.Exp(-local * 12f) * 0.28f;
                }
                else if (stepIdx % 4 == 2)
                {
                    drum = (Random.value * 2f - 1f) * Mathf.Exp(-local * 16f) * 0.14f;
                }

                data[i] = Mathf.Clamp((lead + bass + drum) * LoopFadeEnvelope(i, len, 0.015f), -0.88f, 0.88f);
            }
            return CreateClip(clipName, data);
        }

        /// <summary>
        /// 120 BPM (8.0s) ominous Boss & Crimson Moon Hard layer (Taiko war drums + dark Phrygian ostinato).
        /// </summary>
        AudioClip BuildBgmBoss(string clipName, float duration)
        {
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[len];
            float[] riff = { 73.42f, 73.42f, 77.78f, 73.42f, 87.31f, 77.78f, 110.00f, 103.83f }; // D2 Eb2 F2 A2 Ab2
            const int steps = 32;
            float stepSec = duration / steps;

            for (int i = 0; i < len; i++)
            {
                float sec = i / (float)SampleRate;
                int stepIdx = Mathf.Min(steps - 1, Mathf.FloorToInt(sec / stepSec));
                float local = (sec - stepIdx * stepSec) / stepSec;

                float rf = riff[stepIdx % riff.Length];
                float rEnv = Mathf.Exp(-local * 4.5f);
                float ostinato = Mathf.Clamp((Mathf.Sin(2f * Mathf.PI * rf * sec) + Mathf.Sin(2f * Mathf.PI * rf * 2f * sec) * 0.55f) * 1.25f, -0.85f, 0.85f) * rEnv * 0.22f;

                // Taiko war-drum pattern
                float taiko = 0f;
                if (stepIdx % 4 == 0 || stepIdx % 8 == 3 || stepIdx % 8 == 6)
                {
                    taiko = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(95f, 36f, local) * (local * stepSec)) * Mathf.Exp(-local * 8f) * 0.32f;
                }

                // Dark fifth pad
                float pad = (Mathf.Sin(2f * Mathf.PI * 146.83f * sec) + Mathf.Sin(2f * Mathf.PI * 220.0f * sec) * 0.7f + Mathf.Sin(2f * Mathf.PI * 311.13f * sec) * 0.35f) * 0.06f;

                data[i] = Mathf.Clamp((ostinato + taiko + pad) * LoopFadeEnvelope(i, len, 0.015f), -0.88f, 0.88f);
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
