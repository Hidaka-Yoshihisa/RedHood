using System;
using UnityEngine;

namespace RedHoodSurvivor
{
    public enum DisplayModeSetting
    {
        BorderlessFullscreen = 0,
        Windowed1280x720 = 1,
        ExclusiveFullscreen = 2
    }

    public enum FpsCapSetting
    {
        Fps60 = 0,
        Fps120 = 1,
        Unlimited = 2
    }

    /// <summary>
    /// Centralized, PlayerPrefs-persisted options manager for audio, display,
    /// performance, and accessibility settings. Static utility (not a MonoBehaviour).
    /// </summary>
    public static class GameSettings
    {
        private const string KeyMasterVol = "rh_opt_master_vol";
        private const string KeyBgmVol = "rh_opt_bgm_vol";
        private const string KeySfxVol = "rh_opt_sfx_vol";
        private const string KeyDisplayMode = "rh_opt_display_mode";
        private const string KeyFpsCap = "rh_opt_fps_cap";
        private const string KeyVSync = "rh_opt_vsync";
        private const string KeyReducedVfx = "rh_vfx_reduced";
        private const string KeyShake = "rh_opt_shake";
        private const string KeyDmgNums = "rh_opt_dmg_nums";
        private const string KeyLanguage = "rh_opt_language";

        private static bool _loaded;
        private static float _masterVol = 1.0f;
        private static float _bgmVol = 0.68f;
        private static float _sfxVol = 0.82f;
        private static int _displayMode;
        private static int _fpsCap;
        private static bool _vsync = true;
        private static bool _reducedVfx;
        private static bool _screenShake = true;
        private static bool _showDmgNums = true;

        public static event Action SettingsChanged;

        public static float MasterVolume { get { EnsureLoaded(); return _masterVol; } }
        public static float MusicVolume { get { EnsureLoaded(); return _bgmVol; } }
        public static float SfxVolume { get { EnsureLoaded(); return _sfxVol; } }
        public static DisplayModeSetting DisplayMode { get { EnsureLoaded(); return (DisplayModeSetting)_displayMode; } }
        public static FpsCapSetting FpsCap { get { EnsureLoaded(); return (FpsCapSetting)_fpsCap; } }
        public static bool VSyncEnabled { get { EnsureLoaded(); return _vsync; } }
        public static bool ReducedVfx { get { EnsureLoaded(); return _reducedVfx; } }
        public static bool ScreenShakeEnabled { get { EnsureLoaded(); return _screenShake; } }
        public static bool ShowDamageNumbers { get { EnsureLoaded(); return _showDmgNums; } }

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            _masterVol = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMasterVol, 1.0f));
            _bgmVol = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyBgmVol, 0.68f));
            _sfxVol = Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfxVol, 0.82f));
            _displayMode = Mathf.Clamp(PlayerPrefs.GetInt(KeyDisplayMode, 0), 0, 2);
            _fpsCap = Mathf.Clamp(PlayerPrefs.GetInt(KeyFpsCap, 0), 0, 2);
            _vsync = PlayerPrefs.GetInt(KeyVSync, 1) == 1;
            _reducedVfx = PlayerPrefs.GetInt(KeyReducedVfx, 0) == 1;
            _screenShake = PlayerPrefs.GetInt(KeyShake, 1) == 1;
            _showDmgNums = PlayerPrefs.GetInt(KeyDmgNums, 1) == 1;
        }

        public static void SetMasterVolume(float v)
        {
            EnsureLoaded();
            _masterVol = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat(KeyMasterVol, _masterVol);
            AudioListener.volume = _masterVol;
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.SetMasterVolume(_masterVol);
            SettingsChanged?.Invoke();
        }

        public static void SetMusicVolume(float v)
        {
            EnsureLoaded();
            _bgmVol = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat(KeyBgmVol, _bgmVol);
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.SetMusicVolume(_bgmVol);
            SettingsChanged?.Invoke();
        }

        public static void SetSfxVolume(float v)
        {
            EnsureLoaded();
            _sfxVol = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat(KeySfxVol, _sfxVol);
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.SetSfxVolume(_sfxVol);
            SettingsChanged?.Invoke();
        }

        public static void CycleDisplayMode()
        {
            EnsureLoaded();
            _displayMode = (_displayMode + 1) % 3;
            PlayerPrefs.SetInt(KeyDisplayMode, _displayMode);
            PlayerPrefs.Save();
            ApplyDisplayMode();
            SettingsChanged?.Invoke();
        }

        public static void CycleFpsCap()
        {
            EnsureLoaded();
            _fpsCap = (_fpsCap + 1) % 3;
            PlayerPrefs.SetInt(KeyFpsCap, _fpsCap);
            PlayerPrefs.Save();
            ApplyPerformanceSettings();
            SettingsChanged?.Invoke();
        }

        public static void ToggleVSync()
        {
            EnsureLoaded();
            _vsync = !_vsync;
            PlayerPrefs.SetInt(KeyVSync, _vsync ? 1 : 0);
            PlayerPrefs.Save();
            ApplyPerformanceSettings();
            SettingsChanged?.Invoke();
        }

        public static void SetReducedVfx(bool reduced)
        {
            EnsureLoaded();
            _reducedVfx = reduced;
            PlayerPrefs.SetInt(KeyReducedVfx, _reducedVfx ? 1 : 0);
            PlayerPrefs.Save();
            if (FeelAndVfxManager.Instance != null && FeelAndVfxManager.Instance.ReducedVfx != _reducedVfx)
            {
                FeelAndVfxManager.Instance.SetReducedVfx(_reducedVfx);
            }
            SettingsChanged?.Invoke();
        }

        public static void ToggleReducedVfx()
        {
            EnsureLoaded();
            SetReducedVfx(!_reducedVfx);
        }

        public static void ToggleScreenShake()
        {
            EnsureLoaded();
            _screenShake = !_screenShake;
            PlayerPrefs.SetInt(KeyShake, _screenShake ? 1 : 0);
            PlayerPrefs.Save();
            SettingsChanged?.Invoke();
        }

        public static void ToggleShowDamageNumbers()
        {
            EnsureLoaded();
            _showDmgNums = !_showDmgNums;
            PlayerPrefs.SetInt(KeyDmgNums, _showDmgNums ? 1 : 0);
            PlayerPrefs.Save();
            SettingsChanged?.Invoke();
        }

        public static void ToggleLanguage()
        {
            L10n.ToggleLocale();
            PlayerPrefs.SetString(KeyLanguage, L10n.CurrentCode);
            PlayerPrefs.Save();
            SettingsChanged?.Invoke();
        }

        public static void SetLanguage(string code)
        {
            if (L10n.SetLocale(code))
            {
                PlayerPrefs.SetString(KeyLanguage, L10n.CurrentCode);
                PlayerPrefs.Save();
                SettingsChanged?.Invoke();
            }
        }

        public static void ApplyLanguage()
        {
            string saved = PlayerPrefs.GetString(KeyLanguage, "");
            if (!string.IsNullOrEmpty(saved))
            {
                L10n.SetLocale(saved);
            }
            else
            {
                L10n.EnsureInitialized();
            }
        }

        public static string GetLanguageLabel()
        {
            return L10n.IsEnglish
                ? L10n.Get("ui.opt.lang_en", "English")
                : L10n.Get("ui.opt.lang_ja", "日本語");
        }

        public static void SavePrefs()
        {
            PlayerPrefs.Save();
        }

        public static void ApplyAll()
        {
            EnsureLoaded();
            AudioListener.volume = _masterVol;
            if (SynthAudioManager.Instance != null)
            {
                SynthAudioManager.Instance.SetMasterVolume(_masterVol);
                SynthAudioManager.Instance.SetMusicVolume(_bgmVol);
                SynthAudioManager.Instance.SetSfxVolume(_sfxVol);
            }
            if (FeelAndVfxManager.Instance != null && FeelAndVfxManager.Instance.ReducedVfx != _reducedVfx)
            {
                FeelAndVfxManager.Instance.SetReducedVfx(_reducedVfx);
            }
            ApplyPerformanceSettings();
            ApplyDisplayMode();
            ApplyLanguage();
        }

        public static void ApplyPerformanceSettings()
        {
            EnsureLoaded();
            QualitySettings.vSyncCount = _vsync ? 1 : 0;
            Application.targetFrameRate = _fpsCap switch
            {
                0 => 60,
                1 => 120,
                _ => -1
            };
        }

        public static void ApplyDisplayMode()
        {
            EnsureLoaded();
#if !UNITY_EDITOR
            switch ((DisplayModeSetting)_displayMode)
            {
                case DisplayModeSetting.BorderlessFullscreen:
                {
                    int w = Display.main != null ? Display.main.systemWidth : Screen.currentResolution.width;
                    int h = Display.main != null ? Display.main.systemHeight : Screen.currentResolution.height;
                    Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
                    break;
                }
                case DisplayModeSetting.Windowed1280x720:
                    Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
                    break;
                case DisplayModeSetting.ExclusiveFullscreen:
                {
                    int w = Display.main != null ? Display.main.systemWidth : Screen.currentResolution.width;
                    int h = Display.main != null ? Display.main.systemHeight : Screen.currentResolution.height;
                    Screen.SetResolution(w, h, FullScreenMode.ExclusiveFullScreen);
                    break;
                }
            }
#endif
        }

        public static void ResetDefaults()
        {
            _loaded = true;
            _masterVol = 1.0f;
            _bgmVol = 0.68f;
            _sfxVol = 0.82f;
            _displayMode = 0;
            _fpsCap = 0;
            _vsync = true;
            _reducedVfx = false;
            _screenShake = true;
            _showDmgNums = true;

            PlayerPrefs.SetFloat(KeyMasterVol, _masterVol);
            PlayerPrefs.SetFloat(KeyBgmVol, _bgmVol);
            PlayerPrefs.SetFloat(KeySfxVol, _sfxVol);
            PlayerPrefs.SetInt(KeyDisplayMode, _displayMode);
            PlayerPrefs.SetInt(KeyFpsCap, _fpsCap);
            PlayerPrefs.SetInt(KeyVSync, 1);
            PlayerPrefs.SetInt(KeyReducedVfx, 0);
            PlayerPrefs.SetInt(KeyShake, 1);
            PlayerPrefs.SetInt(KeyDmgNums, 1);
            PlayerPrefs.Save();

            ApplyAll();
            SettingsChanged?.Invoke();
        }

        public static string GetDisplayModeLabel()
        {
            EnsureLoaded();
            return (DisplayModeSetting)_displayMode switch
            {
                DisplayModeSetting.Windowed1280x720 => L10n.Get("ui.opt.display_windowed", "ウィンドウ (1280×720)"),
                DisplayModeSetting.ExclusiveFullscreen => L10n.Get("ui.opt.display_fullscreen", "フルスクリーン"),
                _ => L10n.Get("ui.opt.display_borderless", "ボーダーレス全画面")
            };
        }

        public static string GetFpsCapLabel()
        {
            EnsureLoaded();
            return (FpsCapSetting)_fpsCap switch
            {
                FpsCapSetting.Fps120 => "120 FPS",
                FpsCapSetting.Unlimited => L10n.Get("ui.opt.fps_unlimited", "無制限"),
                _ => "60 FPS"
            };
        }
    }
}
