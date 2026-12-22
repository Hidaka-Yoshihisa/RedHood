using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace RedHoodSurvivor
{
    /// <summary>
    /// ScreenSpace-Overlay uGUI shell + HUD built strictly from Palette tokens and styled TMP text.
    /// Includes full Options modal, End Screen per-weapon damage/DPS breakdown,
    /// and complete Gamepad UI navigation with a dynamic golden focus frame.
    /// </summary>
    public class GameShellUI : MonoBehaviour
    {
        public static GameShellUI Instance { get; private set; }

        private Canvas _canvas;
        private GameObject _titlePanel;
        private GameObject _hubPanel;
        private GameObject _hudPanel;
        private GameObject _levelUpPanel;
        private GameObject _chestPanel;
        private GameObject _pausePanel;
        private GameObject _optionsPanel;
        private GameObject _endPanel;
        private UnityEngine.UI.Image _fadeOverlay;
        private UnityEngine.UI.Image _flashOverlay;
        private UnityEngine.UI.Image _statusVignette;
        private UnityEngine.UI.Image _edgeFlashVignette;
        private UnityEngine.UI.Image _focusFrame;
        private Coroutine _edgeFlashRoutine;

        private TextMeshProUGUI _titleHeadingText;
        private TextMeshProUGUI _titleSubText;
        private TextMeshProUGUI _titlePrompt;
        private TextMeshProUGUI _goalTimerText;
        private TextMeshProUGUI _levelText;
        private TextMeshProUGUI _hudRerollText;
        private TextMeshProUGUI _hpLabelText;
        private TextMeshProUGUI _xpLabelText;
        private TextMeshProUGUI _spiritLabelText;
        private TextMeshProUGUI _statsText;
        private TextMeshProUGUI _buildSummaryText;
        private TextMeshProUGUI _bossNameText;
        private GameObject _bossBarGroup;
        private UnityEngine.UI.Image _bossBarFill;

        private UnityEngine.UI.Image _hpFill;
        private UnityEngine.UI.Image _xpFill;
        private UnityEngine.UI.Image _spiritFill;
        private TextMeshProUGUI _bannerText;

        // Expedition Prep & High-Score Hub UI
        private TextMeshProUGUI _hubTitleText;
        private UnityEngine.UI.Button _hubLangBtn;
        private TextMeshProUGUI _hubLangLabel;
        private TextMeshProUGUI _hubHeaderStatsText;
        private TextMeshProUGUI _stageHdrText;
        private readonly UnityEngine.UI.Button[] _stageButtons = new UnityEngine.UI.Button[3];
        private readonly UnityEngine.UI.Image[] _stageCardBgs = new UnityEngine.UI.Image[3];
        private readonly UnityEngine.UI.Image[] _stageCardAccents = new UnityEngine.UI.Image[3];
        private readonly TextMeshProUGUI[] _stageCardTitles = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _stageCardBadges = new TextMeshProUGUI[3];
        private TextMeshProUGUI _diffHdrText;
        private TextMeshProUGUI _recHdrText;
        private readonly TextMeshProUGUI[] _recordCaptionTexts = new TextMeshProUGUI[6];
        private readonly UnityEngine.UI.Button[] _diffButtons = new UnityEngine.UI.Button[3];
        private readonly UnityEngine.UI.Image[] _diffCardBgs = new UnityEngine.UI.Image[3];
        private readonly UnityEngine.UI.Image[] _diffCardAccents = new UnityEngine.UI.Image[3];
        private readonly TextMeshProUGUI[] _diffCardTitles = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _diffCardBadges = new TextMeshProUGUI[3];
        private TextMeshProUGUI _hubDiffDetailText;
        private readonly TextMeshProUGUI[] _recordValueTexts = new TextMeshProUGUI[6];
        private UnityEngine.UI.Button _departBtn;
        private UnityEngine.UI.Image _departBtnBg;
        private TextMeshProUGUI _departBtnLabel;
        private UnityEngine.UI.Button _hubOptionsBtn;
        private TextMeshProUGUI _hubOptionsLabel;

        // Level-Up & Opening Weapon Choice
        private TextMeshProUGUI _luHeaderText;
        private TextMeshProUGUI _luSubHeaderText;
        private readonly UnityEngine.UI.Button[] _choiceButtons = new UnityEngine.UI.Button[3];
        private readonly TextMeshProUGUI[] _choiceCategories = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _choiceTitles = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _choiceDescs = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _choiceSynergies = new TextMeshProUGUI[3];
        private readonly UnityEngine.UI.Image[] _choiceAccents = new UnityEngine.UI.Image[3];
        private UnityEngine.UI.Button _rerollButton;
        private UnityEngine.UI.Image _rerollBtnBg;
        private UnityEngine.UI.Image _rerollBtnAccent;
        private TextMeshProUGUI _rerollBtnLabel;

        // Chest / Evolution / Relic Modal
        private UnityEngine.UI.Image _chestTrimImage;
        private TextMeshProUGUI _chestHeadingText;
        private TextMeshProUGUI _chestTitleText;
        private TextMeshProUGUI _chestRecipeText;
        private TextMeshProUGUI _chestDescText;
        private UnityEngine.UI.Button _chestContinueBtn;
        private TextMeshProUGUI _chestContinueLabel;

        // Pause Menu
        private TextMeshProUGUI _pauseTitleText;
        private UnityEngine.UI.Button _pauseResumeBtn;
        private TextMeshProUGUI _pauseResumeLabel;
        private UnityEngine.UI.Button _pauseOptionsBtn;
        private TextMeshProUGUI _pauseOptionsLabel;
        private UnityEngine.UI.Button _pauseHubBtn;
        private TextMeshProUGUI _pauseHubLabel;
        private UnityEngine.UI.Button _pauseRestartBtn;
        private TextMeshProUGUI _pauseRestartLabel;

        // Options Modal
        private bool _optionsOpenedFromHub;
        private TextMeshProUGUI _optTitleText;
        private TextMeshProUGUI _optAudioHdrText;
        private TextMeshProUGUI _optMasterCapText;
        private TextMeshProUGUI _optBgmCapText;
        private TextMeshProUGUI _optSfxCapText;
        private TextMeshProUGUI _optAudioHintText;
        private TextMeshProUGUI _optLangCapText;
        private UnityEngine.UI.Button _optLangBtn;
        private UnityEngine.UI.Image _optLangBg;
        private TextMeshProUGUI _optLangLabel;
        private TextMeshProUGUI _optGfxHdrText;
        private TextMeshProUGUI _optDisplayCapText;
        private TextMeshProUGUI _optFpsCapText;
        private TextMeshProUGUI _optVsyncCapText;
        private TextMeshProUGUI _optVfxCapText;
        private TextMeshProUGUI _optShakeCapText;
        private TextMeshProUGUI _optDmgNumsCapText;
        private UnityEngine.UI.Slider _optMasterSlider;
        private TextMeshProUGUI _optMasterValText;
        private UnityEngine.UI.Slider _optBgmSlider;
        private TextMeshProUGUI _optBgmValText;
        private UnityEngine.UI.Slider _optSfxSlider;
        private TextMeshProUGUI _optSfxValText;
        private UnityEngine.UI.Button _optDisplayBtn;
        private UnityEngine.UI.Image _optDisplayBg;
        private TextMeshProUGUI _optDisplayLabel;
        private UnityEngine.UI.Button _optFpsBtn;
        private UnityEngine.UI.Image _optFpsBg;
        private TextMeshProUGUI _optFpsLabel;
        private UnityEngine.UI.Button _optVsyncBtn;
        private UnityEngine.UI.Image _optVsyncBg;
        private TextMeshProUGUI _optVsyncLabel;
        private UnityEngine.UI.Button _optVfxBtn;
        private UnityEngine.UI.Image _optVfxBg;
        private TextMeshProUGUI _optVfxLabel;
        private UnityEngine.UI.Button _optShakeBtn;
        private UnityEngine.UI.Image _optShakeBg;
        private TextMeshProUGUI _optShakeLabel;
        private UnityEngine.UI.Button _optDmgNumsBtn;
        private UnityEngine.UI.Image _optDmgNumsBg;
        private TextMeshProUGUI _optDmgNumsLabel;
        private UnityEngine.UI.Button _optResetBtn;
        private TextMeshProUGUI _optResetLabel;
        private UnityEngine.UI.Button _optCloseBtn;
        private TextMeshProUGUI _optCloseLabel;

        // End Screen + Damage/DPS Breakdown (7 rows)
        private const int MaxBreakdownRows = 7;
        private bool _lastEndWon;
        private TextMeshProUGUI _endHeadingText;
        private TextMeshProUGUI _endScoreText;
        private TextMeshProUGUI _endStatsText;
        private TextMeshProUGUI _endDpsTitleText;
        private TextMeshProUGUI _endRankText;
        private TextMeshProUGUI _endEmptyDpsText;
        private readonly GameObject[] _dpsRowGroups = new GameObject[MaxBreakdownRows];
        private readonly TextMeshProUGUI[] _dpsRowNames = new TextMeshProUGUI[MaxBreakdownRows];
        private readonly UnityEngine.UI.Image[] _dpsRowFills = new UnityEngine.UI.Image[MaxBreakdownRows];
        private readonly TextMeshProUGUI[] _dpsRowValues = new TextMeshProUGUI[MaxBreakdownRows];
        private readonly List<DamageBreakdownRow> _breakdownCache = new List<DamageBreakdownRow>(18);
        private UnityEngine.UI.Button _endHubBtn;
        private TextMeshProUGUI _endHubLabel;
        private UnityEngine.UI.Button _endRestartBtn;
        private TextMeshProUGUI _endRestartLabel;

        private bool _usingGamepad;
        private float _targetHpFill = 1f;
        private float _targetXpFill;
        private float _targetSpiritFill;
        private Coroutine _xpTweenRoutine;
        private Coroutine _hpTweenRoutine;
        private Coroutine _bannerRoutine;
        private bool _isTransitioning;

        public bool IsOptionsOpen => _optionsPanel != null && _optionsPanel.activeSelf;
        public float CurrentXpFillAmount => _xpFill != null ? _xpFill.fillAmount : 0f;
        public string ActiveBannerMessage => _bannerText != null && _bannerText.gameObject.activeSelf ? _bannerText.text : "";
        public int VisibleDpsRowCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < MaxBreakdownRows; i++)
                {
                    if (_dpsRowGroups[i] != null && _dpsRowGroups[i].activeSelf) c++;
                }
                return c;
            }
        }
        public string GetDpsRowSummary(int index)
        {
            if (index < 0 || index >= MaxBreakdownRows || _dpsRowNames[index] == null) return "";
            return $"{_dpsRowNames[index].text} | {_dpsRowValues[index].text}";
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildUiHierarchy();
        }

        void Start()
        {
            var loop = GameLoop.Instance;
            if (loop != null)
            {
                loop.StateChanged += OnStateChanged;
                loop.XpChanged += OnXpChanged;
                loop.StatsChanged += OnStatsChanged;
                loop.SpiritChanged += OnSpiritChanged;
                loop.LevelUpTriggered += OnLevelUpTriggered;
                loop.ChoicesChanged += OnChoicesChanged;
                loop.ChestOpened += OnChestOpened;
                loop.AwakeningChanged += OnAwakeningChanged;
            }

            if (LiveServicesBootstrap.Instance != null)
            {
                LiveServicesBootstrap.Instance.ProgressChanged += RefreshHubUI;
            }
            GameSettings.SettingsChanged += RefreshOptionsUI;
            L10n.LocaleChanged += OnLocaleChanged;
            GameSettings.ApplyAll();

            var player = FindAnyObjectByType<RedHoodController>();
            if (player != null)
            {
                player.HpChanged += OnHpChanged;
            }

            RefreshVisibility(loop != null ? loop.State : RunState.Title);
            RefreshAllLocalizedLabels();
            FocusDefaultForCurrentState();
            Canvas.ForceUpdateCanvases();
        }

        void OnDestroy()
        {
            var loop = GameLoop.Instance;
            if (loop != null)
            {
                loop.StateChanged -= OnStateChanged;
                loop.XpChanged -= OnXpChanged;
                loop.StatsChanged -= OnStatsChanged;
                loop.SpiritChanged -= OnSpiritChanged;
                loop.LevelUpTriggered -= OnLevelUpTriggered;
                loop.ChoicesChanged -= OnChoicesChanged;
                loop.ChestOpened -= OnChestOpened;
                loop.AwakeningChanged -= OnAwakeningChanged;
            }

            if (LiveServicesBootstrap.Instance != null)
            {
                LiveServicesBootstrap.Instance.ProgressChanged -= RefreshHubUI;
            }
            GameSettings.SettingsChanged -= RefreshOptionsUI;
            L10n.LocaleChanged -= OnLocaleChanged;

            if (Instance == this)
            {
                Instance = null;
            }
        }

        void OnLocaleChanged()
        {
            RefreshAllLocalizedLabels();
            Canvas.ForceUpdateCanvases();
        }

        public void RefreshAllLocalizedLabels()
        {
            if (_titleHeadingText != null) _titleHeadingText.text = L10n.Get("ui.title.main", "修羅ずきん");
            if (_titleSubText != null) _titleSubText.text = L10n.Get("ui.title.sub", "LITTLE RED RAMPAGE");
            if (_hubTitleText != null) _hubTitleText.text = L10n.Get("ui.hub.title", "出撃準備");
            if (_hubLangLabel != null) _hubLangLabel.text = L10n.Get("ui.hub.lang_btn", "日本語 / EN");
            if (_recHdrText != null) _recHdrText.text = L10n.Get("ui.hub.rec_hdr", "歴代ハイスコア・討伐戦績");

            for (int i = 0; i < 6; i++)
            {
                if (_recordCaptionTexts[i] != null)
                {
                    _recordCaptionTexts[i].text = L10n.Get($"ui.hub.rec_{i}", _recordCaptionTexts[i].text);
                }
            }

            if (_hpLabelText != null) _hpLabelText.text = L10n.Get("ui.hud.hp", "HP");
            if (_xpLabelText != null) _xpLabelText.text = L10n.Get("ui.hud.xp", "XP");
            if (_spiritLabelText != null) _spiritLabelText.text = L10n.Get("ui.hud.spirit", "闘気");

            if (_pauseTitleText != null) _pauseTitleText.text = L10n.Get("ui.pause.title", "一時停止");
            if (_pauseResumeLabel != null) _pauseResumeLabel.text = L10n.Get("ui.pause.resume", "ゲーム再開");
            if (_pauseOptionsLabel != null) _pauseOptionsLabel.text = L10n.Get("ui.pause.options", "オプション設定");
            if (_pauseHubLabel != null) _pauseHubLabel.text = L10n.Get("ui.pause.hub", "出撃準備・戦績へ");
            if (_pauseRestartLabel != null) _pauseRestartLabel.text = L10n.Get("ui.pause.restart", "最初からやり直す");

            if (_optTitleText != null) _optTitleText.text = L10n.Get("ui.opt.title", "オプション設定");
            if (_optAudioHdrText != null) _optAudioHdrText.text = L10n.Get("ui.opt.audio_hdr", "サウンド設定");
            if (_optMasterCapText != null) _optMasterCapText.text = L10n.Get("ui.opt.master", "マスター音量");
            if (_optBgmCapText != null) _optBgmCapText.text = L10n.Get("ui.opt.bgm", "BGM音量");
            if (_optSfxCapText != null) _optSfxCapText.text = L10n.Get("ui.opt.sfx", "SE音量");
            if (_optAudioHintText != null) _optAudioHintText.text = L10n.Get("ui.opt.audio_hint", "スライダー選択中は左右キー／十字キーで音量調整");
            if (_optLangCapText != null) _optLangCapText.text = L10n.Get("ui.opt.lang_cap", "言語 / Language");
            if (_optGfxHdrText != null) _optGfxHdrText.text = L10n.Get("ui.opt.gfx_hdr", "映像・快適性設定");
            if (_optDisplayCapText != null) _optDisplayCapText.text = L10n.Get("ui.opt.display", "表示モード");
            if (_optFpsCapText != null) _optFpsCapText.text = L10n.Get("ui.opt.fps", "FPS上限");
            if (_optVsyncCapText != null) _optVsyncCapText.text = L10n.Get("ui.opt.vsync", "垂直同期 (VSync)");
            if (_optVfxCapText != null) _optVfxCapText.text = L10n.Get("ui.opt.vfx", "エフェクト密度");
            if (_optShakeCapText != null) _optShakeCapText.text = L10n.Get("ui.opt.shake", "画面揺れ演出");
            if (_optDmgNumsCapText != null) _optDmgNumsCapText.text = L10n.Get("ui.opt.dmg_nums", "ダメージ数値");
            if (_optResetLabel != null) _optResetLabel.text = L10n.Get("ui.opt.reset", "初期設定に戻す");

            if (_endDpsTitleText != null) _endDpsTitleText.text = L10n.Get("ui.end.dps_title", "武器・スキル別 ダメージ ＆ DPS 内訳");
            if (_endEmptyDpsText != null) _endEmptyDpsText.text = L10n.Get("ui.end.dps_empty", "ダメージ記録なし");
            if (_endHubLabel != null) _endHubLabel.text = L10n.Get("ui.end.hub_btn", "出撃準備・戦績へ");
            if (_endRestartLabel != null) _endRestartLabel.text = L10n.Get("ui.end.restart_btn", "もう一度遊ぶ");

            RefreshPromptHints();
            RefreshOptionsUI();
            RefreshHudRerollBadge();
            UpdateBuildSummary();

            var loop = GameLoop.Instance;
            if (loop != null)
            {
                OnStatsChanged(loop.KillCount, loop.MikiriCount);
                if (loop.State == RunState.Playing || loop.State == RunState.Paused)
                {
                    UpdateHudTimer(loop);
                }
                else if (loop.State == RunState.Won || loop.State == RunState.Lost)
                {
                    RefreshEndScreenTextOnly(loop, _lastEndWon);
                }
            }
        }

        void Update()
        {
            DetectActiveInputDevice();

            var loop = GameLoop.Instance;
            if (loop == null) return;

            if (IsOptionsOpen)
            {
                EnsureFocusIfLost();
                bool closePressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                                 || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
                if (closePressed)
                {
                    CloseOptionsModal();
                }
                return;
            }

            if (loop.State == RunState.Title)
            {
                if (_titlePrompt != null)
                {
                    float a = 0.5f + 0.5f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 1.25f));
                    Color c = Palette.UiText;
                    c.a = a;
                    _titlePrompt.color = c;
                }

                bool anyPress = (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                             || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                             || (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame));
                if (anyPress && !_isTransitioning)
                {
                    if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
                    StartCoroutine(TransitionToHub());
                }
            }
            else if (loop.State == RunState.Hub)
            {
                EnsureFocusIfLost();
                if (Keyboard.current != null)
                {
                    if (Keyboard.current.digit1Key.wasPressedThisFrame) SelectDifficultyMode(DifficultyMode.Normal);
                    else if (Keyboard.current.digit2Key.wasPressedThisFrame) SelectDifficultyMode(DifficultyMode.CrimsonMoonHard);
                    else if (Keyboard.current.digit3Key.wasPressedThisFrame) SelectDifficultyMode(DifficultyMode.Endless);
                    else if (Keyboard.current.qKey.wasPressedThisFrame) CycleStage(-1);
                    else if (Keyboard.current.eKey.wasPressedThisFrame) CycleStage(1);
                    else if ((Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame) && !_isTransitioning)
                    {
                        if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
                        StartCoroutine(TransitionAndStartRun());
                    }
                }
                if (Gamepad.current != null)
                {
                    if (Gamepad.current.leftShoulder.wasPressedThisFrame) FindAnyObjectByType<RedHoodAnimator>()?.RotateHubPreview(-45f);
                    else if (Gamepad.current.rightShoulder.wasPressedThisFrame) FindAnyObjectByType<RedHoodAnimator>()?.RotateHubPreview(45f);
                    else if (Gamepad.current.buttonWest.wasPressedThisFrame) OpenOptionsModal(fromHub: true);
                }
            }
            else if (loop.State == RunState.Playing)
            {
                UpdateHudTimer(loop);
                UpdateBuildSummary();
                UpdateStatusVignette(loop);
            }
            else if (loop.State == RunState.LevelUp)
            {
                EnsureFocusIfLost();
                if (Keyboard.current != null)
                {
                    if (Keyboard.current.digit1Key.wasPressedThisFrame) SelectUpgrade(0);
                    else if (Keyboard.current.digit2Key.wasPressedThisFrame) SelectUpgrade(1);
                    else if (Keyboard.current.digit3Key.wasPressedThisFrame) SelectUpgrade(2);
                    else if (Keyboard.current.rKey.wasPressedThisFrame) TryReroll();
                }
                if (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame)
                {
                    TryReroll();
                }
            }
            else if (loop.State == RunState.ChestReward)
            {
                EnsureFocusIfLost();
                bool closeChest = (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                               || (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.buttonEast.wasPressedThisFrame));
                if (closeChest)
                {
                    CloseChestModal();
                }
            }
            else if (loop.State == RunState.Paused)
            {
                EnsureFocusIfLost();
                if (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
                {
                    if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
                    loop.TogglePause();
                }
            }
            else if (loop.State == RunState.Won || loop.State == RunState.Lost)
            {
                EnsureFocusIfLost();
            }
        }

        void LateUpdate()
        {
            UpdateFocusFrame();
        }

        void DetectActiveInputDevice()
        {
            bool prev = _usingGamepad;
            var pad = Gamepad.current;
            if (pad != null)
            {
                bool padActive = pad.buttonSouth.wasPressedThisFrame
                              || pad.buttonEast.wasPressedThisFrame
                              || pad.buttonWest.wasPressedThisFrame
                              || pad.buttonNorth.wasPressedThisFrame
                              || pad.dpad.ReadValue().sqrMagnitude > 0.25f
                              || pad.leftStick.ReadValue().sqrMagnitude > 0.25f
                              || pad.leftShoulder.wasPressedThisFrame
                              || pad.rightShoulder.wasPressedThisFrame
                              || pad.startButton.wasPressedThisFrame;
                if (padActive) _usingGamepad = true;
            }
            bool kbOrMouse = (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                          || (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame));
            if (kbOrMouse) _usingGamepad = false;

            if (prev != _usingGamepad)
            {
                RefreshPromptHints();
            }
        }

        void RefreshPromptHints()
        {
            if (_titlePrompt != null)
            {
                _titlePrompt.text = _usingGamepad
                    ? L10n.Get("ui.title.prompt_pad", "A / START ボタンで開始")
                    : L10n.Get("ui.title.prompt_kb", "キー入力またはクリックで開始");
            }
            if (_stageHdrText != null)
            {
                _stageHdrText.text = _usingGamepad
                    ? L10n.Get("ui.hub.stage_hdr_pad", "ステージ選択")
                    : L10n.Get("ui.hub.stage_hdr", "ステージ選択  （Q / E キーで切替）");
            }
            if (_diffHdrText != null)
            {
                _diffHdrText.text = _usingGamepad
                    ? L10n.Get("ui.hub.diff_hdr_pad", "ゲームモード選択")
                    : L10n.Get("ui.hub.diff_hdr", "ゲームモード選択  （1 / 2 / 3 キーで切替）");
            }
            if (_hubOptionsLabel != null)
            {
                _hubOptionsLabel.text = _usingGamepad
                    ? L10n.Get("ui.hub.options_pad", "オプション (X)")
                    : L10n.Get("ui.hub.options_kb", "オプション設定");
            }
            if (_chestContinueLabel != null)
            {
                _chestContinueLabel.text = _usingGamepad
                    ? L10n.Get("ui.chest.continue_pad", "続ける (A / B)")
                    : L10n.Get("ui.chest.continue_kb", "続ける (SPACE / クリック)");
            }
            if (_optCloseLabel != null)
            {
                _optCloseLabel.text = _usingGamepad
                    ? L10n.Get("ui.opt.close_pad", "閉じる (B)")
                    : L10n.Get("ui.opt.close_kb", "閉じる (ESC)");
            }
            RefreshHubUI();
            if (GameLoop.Instance != null && GameLoop.Instance.State == RunState.LevelUp)
            {
                PopulateLevelUpCards();
            }
        }

        void EnsureFocusIfLost()
        {
            var es = EventSystem.current;
            if (es == null) return;
            if (es.currentSelectedGameObject != null && es.currentSelectedGameObject.activeInHierarchy) return;

            bool wantsFocus = (Gamepad.current != null && (
                                  Gamepad.current.dpad.ReadValue().sqrMagnitude > 0.2f
                               || Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.2f
                               || Gamepad.current.buttonSouth.wasPressedThisFrame))
                           || (Keyboard.current != null && (
                                  Keyboard.current.upArrowKey.wasPressedThisFrame
                               || Keyboard.current.downArrowKey.wasPressedThisFrame
                               || Keyboard.current.leftArrowKey.wasPressedThisFrame
                               || Keyboard.current.rightArrowKey.wasPressedThisFrame
                               || Keyboard.current.tabKey.wasPressedThisFrame));
            if (wantsFocus)
            {
                FocusDefaultForCurrentState();
            }
        }

        void FocusDefaultForCurrentState()
        {
            var es = EventSystem.current;
            if (es == null) return;

            GameObject target = null;
            if (IsOptionsOpen && _optCloseBtn != null)
            {
                target = _optMasterSlider != null ? _optMasterSlider.gameObject : _optCloseBtn.gameObject;
            }
            else if (GameLoop.Instance != null)
            {
                switch (GameLoop.Instance.State)
                {
                    case RunState.Hub:
                        target = _departBtn != null ? _departBtn.gameObject : null;
                        break;
                    case RunState.LevelUp:
                        if (_choiceButtons[0] != null && _choiceButtons[0].gameObject.activeSelf) target = _choiceButtons[0].gameObject;
                        else if (_rerollButton != null) target = _rerollButton.gameObject;
                        break;
                    case RunState.ChestReward:
                        target = _chestContinueBtn != null ? _chestContinueBtn.gameObject : null;
                        break;
                    case RunState.Paused:
                        target = _pauseResumeBtn != null ? _pauseResumeBtn.gameObject : null;
                        break;
                    case RunState.Won:
                    case RunState.Lost:
                        target = _endRestartBtn != null ? _endRestartBtn.gameObject : null;
                        break;
                }
            }

            if (target != null && target.activeInHierarchy)
            {
                es.SetSelectedGameObject(null);
                es.SetSelectedGameObject(target);
            }
        }

        void UpdateFocusFrame()
        {
            if (_focusFrame == null) return;
            var es = EventSystem.current;
            var loop = GameLoop.Instance;
            bool menuOpen = IsOptionsOpen || (loop != null && loop.State != RunState.Title && loop.State != RunState.Playing);
            if (!menuOpen || es == null || es.currentSelectedGameObject == null || !es.currentSelectedGameObject.activeInHierarchy)
            {
                if (_focusFrame.gameObject.activeSelf) _focusFrame.gameObject.SetActive(false);
                return;
            }

            var selObj = es.currentSelectedGameObject;
            var selRt = selObj.GetComponent<RectTransform>();
            if (selRt == null || !selObj.transform.IsChildOf(transform))
            {
                if (_focusFrame.gameObject.activeSelf) _focusFrame.gameObject.SetActive(false);
                return;
            }

            if (!_focusFrame.gameObject.activeSelf) _focusFrame.gameObject.SetActive(true);
            var fRt = _focusFrame.rectTransform;
            Vector3[] corners = new Vector3[4];
            selRt.GetWorldCorners(corners);
            Vector3 centerWorld = (corners[0] + corners[2]) * 0.5f;
            float pad = 8f;
            Vector2 localMin = transform.InverseTransformPoint(corners[0]);
            Vector2 localMax = transform.InverseTransformPoint(corners[2]);
            fRt.position = centerWorld;
            fRt.sizeDelta = new Vector2(Mathf.Abs(localMax.x - localMin.x) + pad * 2f, Mathf.Abs(localMax.y - localMin.y) + pad * 2f);

            float pulse = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 7.5f);
            Color fc = Palette.AccentEvoGold;
            fc.a = pulse;
            _focusFrame.color = fc;
        }

        public void OpenOptionsModal(bool fromHub)
        {
            if (_optionsPanel == null) return;
            _optionsOpenedFromHub = fromHub;
            _optionsPanel.SetActive(true);
            if (fromHub && _hubPanel != null) _hubPanel.SetActive(false);
            if (!fromHub && _pausePanel != null) _pausePanel.SetActive(false);
            RefreshOptionsUI();
            FocusDefaultForCurrentState();
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
        }

        public void CloseOptionsModal()
        {
            if (_optionsPanel == null || !_optionsPanel.activeSelf) return;
            GameSettings.SavePrefs();
            _optionsPanel.SetActive(false);
            if (_optionsOpenedFromHub && _hubPanel != null && GameLoop.Instance != null && GameLoop.Instance.State == RunState.Hub)
            {
                _hubPanel.SetActive(true);
                if (EventSystem.current != null && _hubOptionsBtn != null)
                {
                    EventSystem.current.SetSelectedGameObject(_hubOptionsBtn.gameObject);
                }
            }
            else if (!_optionsOpenedFromHub && _pausePanel != null && GameLoop.Instance != null && GameLoop.Instance.State == RunState.Paused)
            {
                _pausePanel.SetActive(true);
                if (EventSystem.current != null && _pauseOptionsBtn != null)
                {
                    EventSystem.current.SetSelectedGameObject(_pauseOptionsBtn.gameObject);
                }
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
        }

        IEnumerator TransitionToHub()
        {
            _isTransitioning = true;
            yield return Ease.Tween(0.16f, a => SetFadeAlpha(a), Ease.OutCubic, true);
            GameLoop.Instance?.OpenHub();
            yield return Ease.Tween(0.20f, a => SetFadeAlpha(1f - a), Ease.OutCubic, true);
            _isTransitioning = false;
        }

        IEnumerator TransitionAndStartRun()
        {
            _isTransitioning = true;
            yield return Ease.Tween(0.18f, a => SetFadeAlpha(a), Ease.OutCubic, true);
            GameLoop.Instance?.StartRun();
            yield return Ease.Tween(0.22f, a => SetFadeAlpha(1f - a), Ease.OutCubic, true);
            _isTransitioning = false;
        }

        void SetFadeAlpha(float a)
        {
            if (_fadeOverlay == null) return;
            Color c = Palette.Shadow;
            c.a = Mathf.Clamp01(a);
            _fadeOverlay.color = c;
        }

        public void SelectDifficultyMode(DifficultyMode mode)
        {
            var services = LiveServicesBootstrap.Instance;
            if (services == null) return;
            if (services.TrySelectDifficulty(mode))
            {
                if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
                RefreshHubUI();
            }
        }

        public void SelectStage(StageId stage)
        {
            var services = LiveServicesBootstrap.Instance;
            if (services == null) return;
            if (services.TrySelectStage(stage))
            {
                if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
                RefreshHubUI();
            }
        }

        public void CycleStage(int delta)
        {
            var services = LiveServicesBootstrap.Instance;
            if (services == null || services.Progress == null) return;
            int count = MetaProgressionDatabase.AllStages.Length;
            int cur = (int)services.Progress.GetSelectedStage();
            int next = (cur + delta + count) % count;
            SelectStage((StageId)next);
        }

        public void RefreshHubUI()
        {
            var services = LiveServicesBootstrap.Instance;
            if (services == null || services.Progress == null) return;

            var p = services.Progress;
            p.EnsureDefaults();
            DifficultyMode selectedMode = p.GetSelectedDifficulty();
            StageId selectedStage = p.GetSelectedStage();
            var selectedMeta = MetaProgressionDatabase.GetDifficulty(selectedMode);
            var stageMeta = MetaProgressionDatabase.GetStage(selectedStage);

            if (_hubHeaderStatsText != null)
            {
                _hubHeaderStatsText.text = L10n.Format("ui.hub.header_stats", "ハイスコア: {0}   ｜   クリア回数: {1}回", $"{p.bestScore:N0}", p.totalClears);
            }

            // 3 Stage Cards
            for (int i = 0; i < MetaProgressionDatabase.AllStages.Length && i < 3; i++)
            {
                var s = MetaProgressionDatabase.AllStages[i];
                bool active = selectedStage == s.Id;
                bool cleared = p.IsStageCleared(s.Id);

                if (_stageCardTitles[i] != null)
                {
                    _stageCardTitles[i].text = s.Name;
                    _stageCardTitles[i].color = Palette.UiText;
                }
                if (_stageCardBadges[i] != null)
                {
                    _stageCardBadges[i].text = active
                        ? L10n.Get("ui.hub.diff_selected", "★ 選択中 ★")
                        : (cleared
                            ? L10n.Get("ui.hub.stage_cleared", "✓ 制覇済み")
                            : L10n.Get("ui.hub.diff_click", "クリックで選択"));
                    _stageCardBadges[i].color = active
                        ? Palette.AccentEvoGold
                        : (cleared ? Palette.AccentHeal : Palette.UiTextMuted);
                }
                if (_stageCardAccents[i] != null)
                {
                    _stageCardAccents[i].color = s.Accent;
                }
                if (_stageCardBgs[i] != null)
                {
                    if (active)
                    {
                        Color activeCol = Color.Lerp(Palette.UiPanelLight, s.Accent, 0.34f);
                        activeCol.a = 0.98f;
                        _stageCardBgs[i].color = activeCol;
                    }
                    else
                    {
                        _stageCardBgs[i].color = Palette.UiPanelLight;
                    }
                }
            }

            // 3 Mode Cards (Normal / Crimson Hard / Endless)
            for (int i = 0; i < MetaProgressionDatabase.AllDifficulties.Length && i < 3; i++)
            {
                var d = MetaProgressionDatabase.AllDifficulties[i];
                bool unlocked = p.IsDifficultyUnlocked(d.Mode);
                bool active = selectedMode == d.Mode;

                if (_diffCardTitles[i] != null)
                {
                    _diffCardTitles[i].text = $"[{i + 1}] {d.Name}";
                    _diffCardTitles[i].color = unlocked ? Palette.UiText : Palette.UiTextMuted;
                }
                if (_diffCardBadges[i] != null)
                {
                    _diffCardBadges[i].text = active
                        ? L10n.Get("ui.hub.diff_selected", "★ 選択中 ★")
                        : (unlocked
                            ? L10n.Get("ui.hub.diff_click", "クリックで選択")
                            : L10n.Get("ui.hub.diff_locked", "通常モード1回クリアで解放"));
                    _diffCardBadges[i].color = active
                        ? Palette.AccentEvoGold
                        : (unlocked ? Palette.UiTextMuted : Palette.AccentDanger);
                }
                if (_diffCardAccents[i] != null)
                {
                    _diffCardAccents[i].color = unlocked ? d.Accent : Palette.UiBorder;
                }
                if (_diffCardBgs[i] != null)
                {
                    if (active)
                    {
                        Color activeCol = Color.Lerp(Palette.UiPanelLight, d.Accent, 0.36f);
                        activeCol.a = 0.98f;
                        _diffCardBgs[i].color = activeCol;
                    }
                    else
                    {
                        _diffCardBgs[i].color = unlocked ? Palette.UiPanelLight : Palette.Shadow;
                    }
                }
            }

            if (_hubDiffDetailText != null)
            {
                _hubDiffDetailText.text = $"{stageMeta.Name}: {stageMeta.GimmickSummary}\n{selectedMeta.Name}: {selectedMeta.RuleSummary}";
            }

            // 6 High-Score & Career Record Cards
            if (_recordValueTexts[0] != null) _recordValueTexts[0].text = $"{p.bestScore:N0}";
            if (_recordValueTexts[1] != null) _recordValueTexts[1].text = L10n.Format("ui.hub.unit_kills", "{0} 体", $"{p.bestKills:N0}");
            if (_recordValueTexts[2] != null) _recordValueTexts[2].text = L10n.Format("ui.hub.unit_count", "{0} 回", $"{p.bestMikiri:N0}");
            if (_recordValueTexts[3] != null)
            {
                if (p.bestClearSeconds > 0.1f)
                {
                    int cm = Mathf.FloorToInt(p.bestClearSeconds / 60f);
                    int cs = Mathf.FloorToInt(p.bestClearSeconds % 60f);
                    _recordValueTexts[3].text = $"{cm:00}:{cs:00}";
                }
                else
                {
                    _recordValueTexts[3].text = "--:--";
                }
            }
            if (_recordValueTexts[4] != null)
            {
                if (p.bestEndlessSeconds > 0.5f)
                {
                    int em = Mathf.FloorToInt(p.bestEndlessSeconds / 60f);
                    int es = Mathf.FloorToInt(p.bestEndlessSeconds % 60f);
                    int eloop = Mathf.Max(1, p.bestEndlessLoop);
                    _recordValueTexts[4].text = $"{em:00}:{es:00} (L{eloop})";
                }
                else
                {
                    _recordValueTexts[4].text = "--:--";
                }
            }
            if (_recordValueTexts[5] != null) _recordValueTexts[5].text = L10n.Format("ui.hub.hard_clears_fmt", "{0} 回 / 全{1}回", p.hardClears, p.totalClears);

            if (_departBtnBg != null)
            {
                _departBtnBg.color = selectedMode switch
                {
                    DifficultyMode.CrimsonMoonHard => Palette.AccentDanger,
                    DifficultyMode.Endless => Color.Lerp(Palette.RedHoodPrimary, Palette.AccentAura, 0.55f),
                    _ => Palette.RedHoodPrimary
                };
            }
            if (_departBtnLabel != null)
            {
                string ctaHint = _usingGamepad ? "(A)" : "(SPACE)";
                _departBtnLabel.text = selectedMode switch
                {
                    DifficultyMode.CrimsonMoonHard => L10n.Format("ui.hub.depart_stage_hard", "【紅月】{0} へ出撃！ {1}", stageMeta.Name, ctaHint),
                    DifficultyMode.Endless => L10n.Format("ui.hub.depart_stage_endless", "【無限】{0} へ挑戦！ {1}", stageMeta.Name, ctaHint),
                    _ => L10n.Format("ui.hub.depart_stage_normal", "{0} へ出発！ {1}", stageMeta.Name, ctaHint)
                };
            }
        }

        void UpdateHudTimer(GameLoop loop)
        {
            var stageMeta = MetaProgressionDatabase.GetStage(loop.ActiveStage);
            string sigilTag = loop.IsInBloodSigil ? L10n.Get("ui.hud.sigil_buff", "  ★魔力陣+20%") : "";

            if (_goalTimerText != null)
            {
                if (loop.IsEndlessMode)
                {
                    int emin = Mathf.FloorToInt(loop.ElapsedSeconds / 60f);
                    int esec = Mathf.FloorToInt(loop.ElapsedSeconds % 60f);
                    _goalTimerText.text = L10n.Format(
                        "ui.hud.goal_endless",
                        "【エンドレス · LOOP {0}】 {1:00}:{2:00}  ｜  {3}{4}",
                        loop.EndlessLoopCount, emin, esec, stageMeta.ShortTag, sigilTag);
                    _goalTimerText.color = loop.IsInBloodSigil ? Palette.AccentAura : Palette.AccentEvoGold;
                }
                else
                {
                    float rem = Mathf.Max(0f, loop.TargetRunSeconds - loop.ElapsedSeconds);
                    int min = Mathf.FloorToInt(rem / 60f);
                    int sec = Mathf.FloorToInt(rem % 60f);
                    bool hard = loop.ActiveDifficulty == DifficultyMode.CrimsonMoonHard;
                    string prefix = hard
                        ? L10n.Get("ui.hud.hard_prefix", "【紅月】 ")
                        : $"[{stageMeta.ShortTag}] ";
                    _goalTimerText.text = loop.BossSpawned
                        ? L10n.Format("ui.hud.goal_boss", "{0}目標：大ボスを撃破せよ！", prefix) + sigilTag
                        : L10n.Format("ui.hud.goal_survive", "{0}生存目標 {1:00}:{2:00}  ｜  大ボスを倒せ", prefix, min, sec) + sigilTag;
                    _goalTimerText.color = loop.IsInBloodSigil ? Palette.AccentAura : (hard ? Palette.AccentEvoGold : Palette.UiText);
                }
            }

            if (_bossBarGroup != null)
            {
                _bossBarGroup.SetActive(loop.BossSpawned);
                if (loop.BossSpawned)
                {
                    _bossNameText.text = loop.ActiveBossName;
                    _bossBarFill.fillAmount = loop.BossHpRatio;
                }
            }
        }

        void OnStateChanged(RunState state)
        {
            if (_optionsPanel != null && _optionsPanel.activeSelf)
            {
                _optionsPanel.SetActive(false);
            }
            RefreshVisibility(state);

            if (state == RunState.Hub)
            {
                RefreshHubUI();
                ClearStatusVignette();
            }
            else if (state == RunState.LevelUp)
            {
                PopulateLevelUpCards();
            }
            else if (state == RunState.Paused)
            {
                RefreshOptionsUI();
            }
            else if (state == RunState.Playing)
            {
                UpdateBuildSummary();
                RefreshHudRerollBadge();
                if (GameLoop.Instance != null) UpdateHudTimer(GameLoop.Instance);
            }
            else if (state == RunState.Won || state == RunState.Lost)
            {
                ClearStatusVignette();
                ShowEndScreen(state == RunState.Won);
            }

            FocusDefaultForCurrentState();
        }

        public void TriggerDamageVignette()
        {
            TriggerEdgeFlash(Palette.AccentDanger, 0.56f, 0.28f);
        }

        public void TriggerEdgeFlash(Color color, float peakAlpha, float duration)
        {
            if (_edgeFlashVignette == null) return;
            if (_edgeFlashRoutine != null) StopCoroutine(_edgeFlashRoutine);
            _edgeFlashRoutine = StartCoroutine(EdgeFlashSequence(color, peakAlpha, duration));
        }

        IEnumerator EdgeFlashSequence(Color color, float peakAlpha, float duration)
        {
            yield return Ease.Tween(duration, t =>
            {
                if (_edgeFlashVignette == null) return;
                Color c = color;
                c.a = Mathf.Lerp(peakAlpha, 0f, t);
                _edgeFlashVignette.color = c;
            }, Ease.OutCubic, true);
        }

        void UpdateStatusVignette(GameLoop loop)
        {
            if (_statusVignette == null) return;
            bool lowHp = _targetHpFill > 0f && _targetHpFill <= 0.30f;
            if (loop.IsAwakened)
            {
                float pulse = 0.16f + 0.12f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f));
                Color c = Color.Lerp(Palette.RedHoodPrimary, Palette.AccentAura, 0.45f);
                c.a = pulse;
                _statusVignette.color = c;
            }
            else if (lowHp)
            {
                float pulse = 0.16f + 0.20f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f));
                Color c = Palette.AccentDanger;
                c.a = pulse;
                _statusVignette.color = c;
            }
            else
            {
                ClearStatusVignette();
            }
        }

        void ClearStatusVignette()
        {
            if (_statusVignette == null) return;
            Color c = _statusVignette.color;
            if (c.a > 0.001f)
            {
                c.a = 0f;
                _statusVignette.color = c;
            }
        }

        void RefreshOptionsUI()
        {
            if (_optMasterSlider != null) _optMasterSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            if (_optMasterValText != null) _optMasterValText.text = $"{Mathf.RoundToInt(GameSettings.MasterVolume * 100f)}%";
            if (_optBgmSlider != null) _optBgmSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
            if (_optBgmValText != null) _optBgmValText.text = $"{Mathf.RoundToInt(GameSettings.MusicVolume * 100f)}%";
            if (_optSfxSlider != null) _optSfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
            if (_optSfxValText != null) _optSfxValText.text = $"{Mathf.RoundToInt(GameSettings.SfxVolume * 100f)}%";

            if (_optLangLabel != null) _optLangLabel.text = GameSettings.GetLanguageLabel();
            if (_optLangBg != null) _optLangBg.color = Color.Lerp(Palette.UiPanelLight, Palette.AccentEvoGold, 0.28f);

            if (_optDisplayLabel != null) _optDisplayLabel.text = GameSettings.GetDisplayModeLabel();
            if (_optDisplayBg != null) _optDisplayBg.color = Color.Lerp(Palette.UiPanelLight, Palette.AccentMikiri, 0.25f);

            if (_optFpsLabel != null) _optFpsLabel.text = GameSettings.GetFpsCapLabel();
            if (_optFpsBg != null) _optFpsBg.color = Color.Lerp(Palette.UiPanelLight, Palette.AccentXP, 0.22f);

            string onStr = L10n.Get("ui.opt.on", "ON");
            string offStr = L10n.Get("ui.opt.off", "OFF");
            SetToggleVisual(_optVsyncBg, _optVsyncLabel, GameSettings.VSyncEnabled, onStr, offStr, Palette.AccentHeal);
            SetToggleVisual(_optVfxBg, _optVfxLabel, GameSettings.ReducedVfx,
                L10n.Get("ui.opt.vfx_reduced", "控えめ（視認性重視）"),
                L10n.Get("ui.opt.vfx_standard", "標準（迫力重視）"),
                Palette.AccentHeal, Palette.AccentMikiri);
            SetToggleVisual(_optShakeBg, _optShakeLabel, GameSettings.ScreenShakeEnabled, onStr, offStr, Palette.AccentHeal);
            SetToggleVisual(_optDmgNumsBg, _optDmgNumsLabel, GameSettings.ShowDamageNumbers,
                L10n.Get("ui.opt.show", "表示"),
                L10n.Get("ui.opt.hide", "非表示"),
                Palette.AccentHeal);
        }

        static void SetToggleVisual(UnityEngine.UI.Image bg, TextMeshProUGUI lbl, bool state, string onText, string offText, Color onAccent, Color? offAccent = null)
        {
            if (lbl != null) lbl.text = state ? onText : offText;
            if (bg != null)
            {
                Color tint = state ? onAccent : (offAccent ?? Palette.UiBorder);
                Color c = Color.Lerp(Palette.UiPanelLight, tint, state ? 0.34f : 0.18f);
                c.a = 0.98f;
                bg.color = c;
            }
        }

        void OnChoicesChanged()
        {
            RefreshHudRerollBadge();
            if (GameLoop.Instance != null && GameLoop.Instance.State == RunState.LevelUp)
            {
                PopulateLevelUpCards();
            }
        }

        void RefreshHudRerollBadge()
        {
            if (_hudRerollText == null || GameLoop.Instance == null) return;
            _hudRerollText.text = L10n.Format("ui.hud.reroll_badge", "リロール残 {0}", GameLoop.Instance.RerollsRemaining);
            _hudRerollText.color = GameLoop.Instance.RerollsRemaining > 0 ? Palette.AccentMikiri : Palette.UiTextMuted;
        }

        void UpdateBuildSummary()
        {
            if (_buildSummaryText == null) return;
            var combat = FindAnyObjectByType<AutoAttackController>();
            if (combat != null)
            {
                _buildSummaryText.text = combat.GetBuildSummaryText();
            }
        }

        void RefreshVisibility(RunState state)
        {
            if (_titlePanel != null) _titlePanel.SetActive(state == RunState.Title);
            if (_hubPanel != null) _hubPanel.SetActive(state == RunState.Hub);
            if (_hudPanel != null) _hudPanel.SetActive(state == RunState.Playing || state == RunState.LevelUp || state == RunState.ChestReward || state == RunState.Paused);
            if (_levelUpPanel != null) _levelUpPanel.SetActive(state == RunState.LevelUp);
            if (_chestPanel != null) _chestPanel.SetActive(state == RunState.ChestReward);
            if (_pausePanel != null) _pausePanel.SetActive(state == RunState.Paused);
            if (_optionsPanel != null && state != RunState.Hub && state != RunState.Paused) _optionsPanel.SetActive(false);
            if (_endPanel != null) _endPanel.SetActive(state == RunState.Won || state == RunState.Lost);
        }

        void OnHpChanged(float cur, float max)
        {
            _targetHpFill = max > 0f ? Mathf.Clamp01(cur / max) : 0f;
            if (_hpFill == null) return;
            if (_hpTweenRoutine != null) StopCoroutine(_hpTweenRoutine);
            float start = _hpFill.fillAmount;
            _hpTweenRoutine = StartCoroutine(Ease.Tween(0.25f, t =>
            {
                if (_hpFill != null) _hpFill.fillAmount = Mathf.Lerp(start, _targetHpFill, t);
            }, Ease.OutCubic, true));
        }

        void OnXpChanged(float cur, float next)
        {
            _targetXpFill = next > 0f ? Mathf.Clamp01(cur / next) : 0f;
            if (_xpFill == null) return;
            if (_xpTweenRoutine != null) StopCoroutine(_xpTweenRoutine);
            float start = _xpFill.fillAmount;
            _xpTweenRoutine = StartCoroutine(Ease.Tween(0.30f, t =>
            {
                if (_xpFill != null) _xpFill.fillAmount = Mathf.Lerp(start, _targetXpFill, t);
            }, Ease.OutCubic, true));

            if (_levelText != null && GameLoop.Instance != null)
            {
                _levelText.text = $"LV {GameLoop.Instance.Level}";
            }
        }

        void OnStatsChanged(int kills, int mikiri)
        {
            if (_statsText != null)
            {
                _statsText.text = L10n.Format("ui.hud.stats", "撃破 {0}   ｜   見切り {1}", kills, mikiri);
            }
        }

        void OnSpiritChanged(float spirit, bool awakened)
        {
            _targetSpiritFill = Mathf.Clamp01(spirit / 100f);
            if (_spiritFill != null)
            {
                _spiritFill.fillAmount = _targetSpiritFill;
                _spiritFill.color = awakened ? Palette.AccentAura : Palette.AccentMikiri;
            }
        }

        void OnLevelUpTriggered(int newLevel)
        {
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayMilestone();
            if (FeelAndVfxManager.Instance != null)
            {
                var p = FindAnyObjectByType<RedHoodController>();
                FeelAndVfxManager.Instance.PlayLevelUpConfetti(p != null ? p.transform.position : Vector3.zero);
            }
            TriggerMilestoneBanner(L10n.Format("ui.banner.level_up", "レベル {0}！", newLevel), Palette.AccentXP);
        }

        void OnAwakeningChanged(bool active)
        {
            if (active)
            {
                TriggerMilestoneBanner(L10n.Get("ui.banner.awakening", "戦闘民族覚醒！"), Palette.AccentAura);
            }
        }

        public void TriggerMilestoneBanner(string text, Color accent)
        {
            if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
            _bannerRoutine = StartCoroutine(MilestoneSequence(text, accent));
        }

        IEnumerator MilestoneSequence(string text, Color accent)
        {
            if (_flashOverlay != null)
            {
                StartCoroutine(Ease.Tween(0.14f, t =>
                {
                    Color c = accent;
                    c.a = Mathf.Lerp(0.45f, 0f, t);
                    _flashOverlay.color = c;
                }, Ease.OutCubic, true));
            }

            yield return new WaitForSecondsRealtime(0.05f);
            if (_bannerText != null)
            {
                _bannerText.text = text;
                _bannerText.color = accent;
                _bannerText.gameObject.SetActive(true);
                yield return Ease.Tween(0.32f, t =>
                {
                    _bannerText.transform.localScale = Vector3.one * Mathf.Lerp(0.1f, 1f, t);
                }, Ease.OutBack, true);

                yield return new WaitForSecondsRealtime(0.95f);

                yield return Ease.Tween(0.20f, t =>
                {
                    _bannerText.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0f, t);
                }, Ease.OutCubic, true);
                _bannerText.gameObject.SetActive(false);
            }
        }

        void PopulateLevelUpCards()
        {
            var loop = GameLoop.Instance;
            var choices = loop?.CurrentChoices;
            if (choices == null) return;

            bool opening = loop.IsOpeningWeaponChoice;
            if (_luHeaderText != null)
            {
                _luHeaderText.text = opening
                    ? L10n.Get("ui.lu.opening_header", "最初の相棒を選べ！ 開幕武器選択 (1 / 2 / 3)")
                    : L10n.Format("ui.lu.normal_header", "レベル {0}！ 強化を選択 (1 / 2 / 3)", loop.Level);
                _luHeaderText.color = opening ? Palette.AccentEvoGold : Palette.AccentXP;
            }
            if (_luSubHeaderText != null)
            {
                string rerollHint = _usingGamepad
                    ? L10n.Get("ui.lu.reroll_hint_pad", "[Y] ボタン")
                    : L10n.Get("ui.lu.reroll_hint_kb", "[R] キー");
                _luSubHeaderText.text = opening
                    ? L10n.Format("ui.lu.opening_sub", "選んだ武器でサバイバル開始！ 気に入らなければ {0} または下のボタンで引き直し可能", rerollHint)
                    : L10n.Get("ui.lu.normal_sub", "LV5武器 ＋ 対応パッシブを揃えて宝箱を開けると超強力な進化武器が覚醒！");
            }

            var combat = FindAnyObjectByType<AutoAttackController>();
            var passivePartners = new List<UpgradeMeta>(3);

            for (int i = 0; i < 3; i++)
            {
                if (i < choices.Count)
                {
                    var opt = choices[i];
                    var meta = WeaponDatabase.Get(opt.Kind);
                    _choiceButtons[i].gameObject.SetActive(true);
                    if (_choiceCategories[i] != null)
                    {
                        string kindTag = opt.IsWeapon
                            ? L10n.Get("ui.lu.kind_weapon", "武器")
                            : L10n.Get("ui.lu.kind_passive", "パッシブ");
                        string stateTag = opening
                            ? L10n.Get("ui.lu.state_starter", "初期相棒")
                            : (opt.IsOwned
                                ? L10n.Format("ui.lu.state_upgrade", "LV {0} 強化", opt.NextLevel)
                                : L10n.Get("ui.lu.state_new", "新規習得！"));
                        _choiceCategories[i].text = L10n.Format("ui.lu.cat_fmt", "【{0}  ｜  {1}】", kindTag, stateTag);
                        _choiceCategories[i].color = opt.IsOwned ? Palette.AccentXP : (opt.IsWeapon ? Palette.AccentEvoGold : Palette.AccentMikiri);
                    }
                    _choiceTitles[i].text = opening
                        ? $"[{i + 1}]  {meta.Name}"
                        : $"[{i + 1}]  {meta.Name} (LV {opt.NextLevel})";
                    _choiceDescs[i].text = meta.Description;

                    string liveHint;
                    if (meta.IsWeapon)
                    {
                        var partner = WeaponDatabase.Get(meta.SynergyPartner);
                        liveHint = opening
                            ? L10n.Format("ui.synergy.pair", "進化ペア：＋ {0}  →  {1}", partner.Name, meta.EvolvedName)
                            : (opt.IsSynergyMatch
                                ? L10n.Format("ui.synergy.active", "シナジー成立！（＋ {0}）", partner.Name)
                                : L10n.Format("ui.synergy.req", "進化条件：＋ {0}", partner.Name));
                    }
                    else
                    {
                        WeaponDatabase.GetPartnerWeaponsForPassive(meta.Kind, passivePartners);
                        string sep = L10n.Get("ui.synergy.sep", "／");
                        string names = "";
                        for (int p = 0; p < passivePartners.Count; p++)
                        {
                            var pw = passivePartners[p];
                            if (opt.IsSynergyMatch && combat != null && combat.GetLevel(pw.Kind) <= 0) continue;
                            if (names.Length > 0) names += sep;
                            names += pw.Name;
                        }
                        if (string.IsNullOrEmpty(names))
                        {
                            for (int p = 0; p < passivePartners.Count; p++)
                            {
                                if (names.Length > 0) names += sep;
                                names += passivePartners[p].Name;
                            }
                        }
                        liveHint = opt.IsSynergyMatch
                            ? L10n.Format("ui.synergy.active", "シナジー成立！（＋ {0}）", names)
                            : L10n.Format("ui.synergy.req", "進化条件：＋ {0}", names);
                    }

                    _choiceSynergies[i].text = liveHint;
                    _choiceSynergies[i].color = opt.IsSynergyMatch ? Palette.AccentEvoGold : Palette.UiTextMuted;
                    _choiceAccents[i].color = opt.Accent;
                }
                else
                {
                    _choiceButtons[i].gameObject.SetActive(false);
                }
            }

            int rerolls = loop.RerollsRemaining;
            if (_rerollButton != null)
            {
                _rerollButton.interactable = rerolls > 0;
            }
            if (_rerollBtnBg != null)
            {
                Color activeBg = Color.Lerp(Palette.UiPanelLight, Palette.AccentMikiri, 0.22f);
                activeBg.a = 0.98f;
                _rerollBtnBg.color = rerolls > 0 ? activeBg : Palette.Shadow;
            }
            if (_rerollBtnAccent != null)
            {
                _rerollBtnAccent.color = rerolls > 0 ? Palette.AccentMikiri : Palette.UiBorder;
            }
            if (_rerollBtnLabel != null)
            {
                string rrTag = _usingGamepad ? "[Y]" : "[R]";
                _rerollBtnLabel.text = rerolls > 0
                    ? L10n.Format("ui.lu.reroll_btn", "{0} 報酬を引き直す  （残り {1} 回）", rrTag, rerolls)
                    : L10n.Get("ui.lu.reroll_none", "引き直し回数なし  （残り 0 回）");
                _rerollBtnLabel.color = rerolls > 0 ? Palette.UiText : Palette.UiTextMuted;
            }
        }

        public void TryReroll()
        {
            if (GameLoop.Instance != null && GameLoop.Instance.TryRerollChoices())
            {
                if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
            }
        }

        void OnChestOpened(ChestRewardResult reward)
        {
            if (reward == null) return;
            if (_chestTrimImage != null) _chestTrimImage.color = reward.Accent;
            if (_chestHeadingText != null)
            {
                _chestHeadingText.text = reward.Heading;
                _chestHeadingText.color = reward.Accent;
            }
            if (_chestTitleText != null)
            {
                _chestTitleText.text = reward.Title;
                _chestTitleText.color = (reward.IsEvolution || reward.IsRelic) ? reward.Accent : Palette.UiText;
            }
            if (_chestRecipeText != null) _chestRecipeText.text = reward.RecipeLine;
            if (_chestDescText != null) _chestDescText.text = reward.Description;

            if (reward.IsEvolution)
            {
                TriggerMilestoneBanner(L10n.Get("ui.banner.evolution", "武器進化！"), Palette.AccentEvoGold);
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.TriggerImpactPostFx(0.42f, 0.45f, -3.2f, 0.28f);
                }
            }
            else if (reward.IsRelic)
            {
                TriggerMilestoneBanner(L10n.Get("ui.banner.relic", "宝箱秘宝を獲得！"), reward.Accent);
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.TriggerImpactPostFx(0.30f, 0.32f, -2.2f, 0.22f);
                }
            }
        }

        public void CloseChestModal()
        {
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
            UpdateBuildSummary();
            RefreshHudRerollBadge();
            GameLoop.Instance?.CloseChestReward();
        }

        public void SelectUpgrade(int index)
        {
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
            GameLoop.Instance?.ApplyUpgradeChoice(index);
        }

        void RefreshEndScreenTextOnly(GameLoop loop, bool won)
        {
            bool hard = loop != null && loop.ActiveDifficulty == DifficultyMode.CrimsonMoonHard;
            bool endless = loop != null && loop.IsEndlessMode;
            var stageMeta = MetaProgressionDatabase.GetStage(loop != null ? loop.ActiveStage : StageId.FullMoonForest);
            int relics = AutoAttackController.ActiveInstance != null ? AutoAttackController.ActiveInstance.OwnedRelicCount : 0;

            if (_endHeadingText != null)
            {
                if (endless && loop != null)
                {
                    int em = Mathf.FloorToInt(loop.ElapsedSeconds / 60f);
                    int es = Mathf.FloorToInt(loop.ElapsedSeconds % 60f);
                    _endHeadingText.text = L10n.Format("ui.end.endless_record", "エンドレス記録達成！ LOOP {0} ({1:00}:{2:00})", loop.EndlessLoopCount, em, es);
                    _endHeadingText.color = Palette.AccentEvoGold;
                }
                else
                {
                    _endHeadingText.text = won
                        ? (hard
                            ? L10n.Format("ui.end.win_stage_hard", "紅月ハード制覇！ {0} 大ボス討伐！", stageMeta.Name)
                            : L10n.Format("ui.end.win_stage_normal", "{0} を制覇！ 大ボス撃破！", stageMeta.Name))
                        : L10n.Get("ui.end.lost", "森で力尽きた…");
                    _endHeadingText.color = won ? Palette.AccentEvoGold : Palette.AccentDanger;
                }
            }
            if (_endScoreText != null && loop != null)
            {
                string badge = loop.LastRunWasNewBestScore ? L10n.Get("ui.end.new_record", "   ★ NEW RECORD! ★") : "";
                _endScoreText.text = $"SCORE  {loop.LastRunScore:N0}{badge}";
                _endScoreText.color = loop.LastRunWasNewBestScore ? Palette.AccentEvoGold : Palette.AccentXP;
            }
            if (_endStatsText != null && loop != null)
            {
                int m = Mathf.FloorToInt(loop.ElapsedSeconds / 60f);
                int s = Mathf.FloorToInt(loop.ElapsedSeconds % 60f);
                string modeName = endless
                    ? L10n.Format("ui.end.mode_endless", "エンドレス (LOOP {0})", loop.EndlessLoopCount)
                    : (hard
                        ? L10n.Get("ui.end.mode_hard", "紅月ハード (×1.5)")
                        : L10n.Get("ui.end.mode_normal", "通常モード"));
                float totalDmg = CombatDamageTracker.TotalRunDamage;
                _endStatsText.text = L10n.Format(
                    "ui.end.stats_stage",
                    "{0} · {1}   ｜   時間: {2:00}:{3:00}   ｜   到達 LV {4}   ｜   総ダメージ: {5}\n撃破数: {6} 体   ｜   見切り成功: {7} 回   ｜   獲得秘宝: {8} 個",
                    stageMeta.Name, modeName, m, s, loop.Level, $"{totalDmg:N0}", loop.KillCount, loop.MikiriCount, relics);
            }

            PopulateEndDamageBreakdown(loop);

            if (LiveServicesBootstrap.Instance != null && _endRankText != null)
            {
                var prog = LiveServicesBootstrap.Instance.Progress;
                if (prog != null)
                {
                    string unlockNote = (won && !hard && !endless && prog.totalClears == 1)
                        ? L10n.Get("ui.end.unlock_hard", "【新解放：紅月ハード！】  ｜  ")
                        : "";
                    _endRankText.text = L10n.Format(
                        "ui.end.rank_summary",
                        "{0}歴代ベスト: {1}   ｜   最多撃破: {2}   ｜   {3}",
                        unlockNote, $"{prog.bestScore:N0}", prog.bestKills, LiveServicesBootstrap.Instance.LastRankText);
                }
            }
        }

        async void ShowEndScreen(bool won)
        {
            _lastEndWon = won;
            var loop = GameLoop.Instance;
            bool hard = loop != null && loop.ActiveDifficulty == DifficultyMode.CrimsonMoonHard;
            bool endless = loop != null && loop.IsEndlessMode;

            RefreshEndScreenTextOnly(loop, won);

            if (_endRankText != null) _endRankText.text = L10n.Get("ui.end.saving", "戦績をセーブ中...");

            if (endless)
            {
                TriggerMilestoneBanner(L10n.Get("ui.banner.endless_end", "エンドレス記録達成！"), Palette.AccentEvoGold);
            }
            else
            {
                TriggerMilestoneBanner(
                    won ? L10n.Get("ui.banner.victory", "勝利！") : L10n.Get("ui.banner.defeat", "敗北…"),
                    won ? Palette.AccentXP : Palette.AccentDanger);
            }
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayMilestone();

            if (LiveServicesBootstrap.Instance != null && loop != null)
            {
                await LiveServicesBootstrap.Instance.RecordRunEndAsync(
                    loop.LastRunScore,
                    loop.KillCount,
                    loop.Level,
                    loop.MikiriCount,
                    loop.ElapsedSeconds,
                    won,
                    loop.ActiveDifficulty,
                    loop.ActiveStage,
                    loop.EndlessLoopCount);

                var prog = LiveServicesBootstrap.Instance.Progress;
                if (_endRankText != null && prog != null)
                {
                    string unlockNote = (won && !hard && !endless && prog.totalClears == 1)
                        ? L10n.Get("ui.end.unlock_hard", "【新解放：紅月ハード！】  ｜  ")
                        : "";
                    _endRankText.text = L10n.Format(
                        "ui.end.rank_summary",
                        "{0}歴代ベスト: {1}   ｜   最多撃破: {2}   ｜   {3}",
                        unlockNote, $"{prog.bestScore:N0}", prog.bestKills, LiveServicesBootstrap.Instance.LastRankText);
                }
            }
        }

        void BuildUiHierarchy()
        {
            _canvas = gameObject.GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            var scaler = gameObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (gameObject.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }

            // 1. Title screen (open 3D forest backdrop)
            _titlePanel = CreatePanel("TitlePanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.08f), false, false);
            var titleScrim = CreatePanel("TitleScrim", _titlePanel.transform, new Vector2(0.22f, 0.68f), new Vector2(0.78f, 0.94f), new Color(Palette.UiPanel.r, Palette.UiPanel.g, Palette.UiPanel.b, 0.84f), true, false);
            CreatePanel("TitleAccentTop", titleScrim.transform, new Vector2(0.08f, 0.90f), new Vector2(0.92f, 0.94f), Palette.RedHoodPrimary, false, false);
            _titleHeadingText = CreateStyledText("TitleText", titleScrim.transform, L10n.Get("ui.title.main", "修羅ずきん"), 84f, Palette.RedHoodPrimary, TextAlignmentOptions.Center);
            _titleHeadingText.characterSpacing = 6f;
            _titleHeadingText.enableAutoSizing = true;
            _titleHeadingText.fontSizeMin = 38f;
            _titleHeadingText.fontSizeMax = 84f;
            Stretch(_titleHeadingText.rectTransform, new Vector2(0.05f, 0.36f), new Vector2(0.95f, 0.88f));
            _titleSubText = CreateStyledText("TitleSub", titleScrim.transform, L10n.Get("ui.title.sub", "LITTLE RED RAMPAGE"), 30f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            _titleSubText.characterSpacing = 5f;
            _titleSubText.enableAutoSizing = true;
            _titleSubText.fontSizeMin = 18f;
            _titleSubText.fontSizeMax = 30f;
            Stretch(_titleSubText.rectTransform, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.36f));

            var promptScrim = CreatePanel("PromptScrim", _titlePanel.transform, new Vector2(0.22f, 0.14f), new Vector2(0.78f, 0.24f), new Color(Palette.UiPanel.r, Palette.UiPanel.g, Palette.UiPanel.b, 0.76f), true, false);
            _titlePrompt = CreateStyledText("PromptText", promptScrim.transform, L10n.Get("ui.title.prompt_kb", "キー入力またはクリックで開始"), 28f, Palette.UiText, TextAlignmentOptions.Center);
            _titlePrompt.characterSpacing = 2f;
            _titlePrompt.enableAutoSizing = true;
            _titlePrompt.fontSizeMin = 16f;
            _titlePrompt.fontSizeMax = 28f;
            Stretch(_titlePrompt.rectTransform, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f));

            // 1b. Expedition Prep & High-Score Records Screen
            BuildHubPanel();

            // 2. Gameplay HUD
            _hudPanel = CreatePanel("HudPanel", transform, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0f), false, false);

            var goalBox = CreatePanel("GoalBox", _hudPanel.transform, new Vector2(0.29f, 0.905f), new Vector2(0.67f, 0.97f), Palette.UiPanel, true, false);
            _goalTimerText = CreateStyledText("GoalText", goalBox.transform, L10n.Format("ui.hud.goal_survive", "{0}生存目標 {1:00}:{2:00}  ｜  大ボスを倒せ", "", 3, 0), 23f, Palette.UiText, TextAlignmentOptions.Center);
            _goalTimerText.enableAutoSizing = true;
            _goalTimerText.fontSizeMin = 14f;
            _goalTimerText.fontSizeMax = 23f;
            Stretch(_goalTimerText.rectTransform, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f));

            _bossBarGroup = CreatePanel("BossBarGroup", _hudPanel.transform, new Vector2(0.29f, 0.835f), new Vector2(0.67f, 0.895f), Palette.UiPanel, true, false);
            _bossBarFill = CreateBar("BossBarFill", _bossBarGroup.transform, new Vector2(0.02f, 0.15f), new Vector2(0.98f, 0.48f), Palette.AccentDanger);
            _bossNameText = CreateStyledText("BossName", _bossBarGroup.transform, L10n.Get("ui.hud.boss_fallback", "ボス"), 20f, Palette.AccentXP, TextAlignmentOptions.Center);
            _bossNameText.enableAutoSizing = true;
            _bossNameText.fontSizeMin = 13f;
            _bossNameText.fontSizeMax = 20f;
            Stretch(_bossNameText.rectTransform, new Vector2(0.02f, 0.50f), new Vector2(0.98f, 0.96f));
            _bossBarGroup.SetActive(false);

            var leftCard = CreatePanel("StatusCard", _hudPanel.transform, new Vector2(0.02f, 0.79f), new Vector2(0.27f, 0.97f), Palette.UiPanel, true, false);
            _levelText = CreateStyledText("LevelText", leftCard.transform, "LV 1", 28f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(_levelText.rectTransform, new Vector2(0.06f, 0.72f), new Vector2(0.50f, 0.96f));

            _hudRerollText = CreateStyledText("HudRerollText", leftCard.transform, L10n.Format("ui.hud.reroll_badge", "リロール残 {0}", 3), 16f, Palette.AccentMikiri, TextAlignmentOptions.Right);
            _hudRerollText.enableAutoSizing = true;
            _hudRerollText.fontSizeMin = 12f;
            _hudRerollText.fontSizeMax = 16f;
            Stretch(_hudRerollText.rectTransform, new Vector2(0.48f, 0.72f), new Vector2(0.94f, 0.96f));

            _hpLabelText = CreateStyledText("HpLabel", leftCard.transform, L10n.Get("ui.hud.hp", "HP"), 18f, Palette.UiTextMuted, TextAlignmentOptions.Left);
            _hpLabelText.enableAutoSizing = true;
            _hpLabelText.fontSizeMin = 12f;
            _hpLabelText.fontSizeMax = 18f;
            Stretch(_hpLabelText.rectTransform, new Vector2(0.06f, 0.50f), new Vector2(0.22f, 0.70f));
            _hpFill = CreateBar("HpFill", leftCard.transform, new Vector2(0.23f, 0.52f), new Vector2(0.94f, 0.68f), Palette.AccentHeal);

            _xpLabelText = CreateStyledText("XpLabel", leftCard.transform, L10n.Get("ui.hud.xp", "XP"), 18f, Palette.UiTextMuted, TextAlignmentOptions.Left);
            _xpLabelText.enableAutoSizing = true;
            _xpLabelText.fontSizeMin = 12f;
            _xpLabelText.fontSizeMax = 18f;
            Stretch(_xpLabelText.rectTransform, new Vector2(0.06f, 0.29f), new Vector2(0.22f, 0.48f));
            _xpFill = CreateBar("XpFill", leftCard.transform, new Vector2(0.23f, 0.31f), new Vector2(0.94f, 0.46f), Palette.AccentXP);
            _xpFill.fillAmount = 0f;

            _spiritLabelText = CreateStyledText("SpiritLabel", leftCard.transform, L10n.Get("ui.hud.spirit", "闘気"), 18f, Palette.UiTextMuted, TextAlignmentOptions.Left);
            _spiritLabelText.enableAutoSizing = true;
            _spiritLabelText.fontSizeMin = 11f;
            _spiritLabelText.fontSizeMax = 18f;
            Stretch(_spiritLabelText.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.22f, 0.27f));
            _spiritFill = CreateBar("SpiritFill", leftCard.transform, new Vector2(0.23f, 0.10f), new Vector2(0.94f, 0.25f), Palette.AccentMikiri);
            _spiritFill.fillAmount = 0f;

            var rightCard = CreatePanel("StatsCard", _hudPanel.transform, new Vector2(0.69f, 0.79f), new Vector2(0.98f, 0.97f), Palette.UiPanel, true, false);
            _statsText = CreateStyledText("StatsText", rightCard.transform, L10n.Format("ui.hud.stats", "撃破 {0}   ｜   見切り {1}", 0, 0), 22f, Palette.UiText, TextAlignmentOptions.Right);
            _statsText.enableAutoSizing = true;
            _statsText.fontSizeMin = 14f;
            _statsText.fontSizeMax = 22f;
            Stretch(_statsText.rectTransform, new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.94f));

            _buildSummaryText = CreateStyledText("BuildSummaryText", rightCard.transform, "", 16f, Palette.AccentXP, TextAlignmentOptions.Left);
            _buildSummaryText.enableAutoSizing = true;
            _buildSummaryText.fontSizeMin = 12f;
            _buildSummaryText.fontSizeMax = 16f;
            Stretch(_buildSummaryText.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.60f));

            // Milestone Banner
            _bannerText = CreateStyledText("MilestoneBanner", transform, "", 56f, Palette.AccentXP, TextAlignmentOptions.Center);
            _bannerText.enableAutoSizing = true;
            _bannerText.fontSizeMin = 28f;
            _bannerText.fontSizeMax = 56f;
            Stretch(_bannerText.rectTransform, new Vector2(0.15f, 0.78f), new Vector2(0.85f, 0.89f));
            _bannerText.gameObject.SetActive(false);

            // 3. Level-Up & Opening Weapon 3-Choice Modal + Reroll (positioned cleanly below HUD cards at y <= 0.77)
            _levelUpPanel = CreatePanel("LevelUpPanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.76f), false, true);
            var luHeaderBox = CreatePanel("LuHeaderBox", _levelUpPanel.transform, new Vector2(0.14f, 0.65f), new Vector2(0.86f, 0.77f), Palette.UiPanel, true, false);
            _luHeaderText = CreateStyledText("LuHeader", luHeaderBox.transform, "", 31f, Palette.AccentXP, TextAlignmentOptions.Center);
            _luHeaderText.enableAutoSizing = true;
            _luHeaderText.fontSizeMin = 18f;
            _luHeaderText.fontSizeMax = 31f;
            Stretch(_luHeaderText.rectTransform, new Vector2(0.04f, 0.44f), new Vector2(0.96f, 0.94f));
            _luSubHeaderText = CreateStyledText("LuSubHeader", luHeaderBox.transform, "", 16f, Palette.UiTextMuted, TextAlignmentOptions.Center);
            _luSubHeaderText.enableAutoSizing = true;
            _luSubHeaderText.fontSizeMin = 12f;
            _luSubHeaderText.fontSizeMax = 16f;
            Stretch(_luSubHeaderText.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.43f));

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float xMin = 0.13f + i * 0.255f;
                var card = CreatePanel($"ChoiceCard_{i}", _levelUpPanel.transform, new Vector2(xMin, 0.185f), new Vector2(xMin + 0.23f, 0.625f), Palette.UiPanelLight, true, true);
                var btn = card.AddComponent<UnityEngine.UI.Button>();
                btn.colors = MakeSelectableColors();
                btn.onClick.AddListener(() => SelectUpgrade(idx));
                _choiceButtons[i] = btn;

                var accentBar = CreatePanel($"Accent_{i}", card.transform, new Vector2(0.06f, 0.90f), new Vector2(0.94f, 0.955f), Palette.RedHoodPrimary, false, false).GetComponent<UnityEngine.UI.Image>();
                _choiceAccents[i] = accentBar;

                var cCat = CreateStyledText($"ChoiceCategory_{i}", card.transform, "", 15f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
                cCat.enableAutoSizing = true;
                cCat.fontSizeMin = 12f;
                cCat.fontSizeMax = 15f;
                Stretch(cCat.rectTransform, new Vector2(0.06f, 0.77f), new Vector2(0.94f, 0.87f));
                _choiceCategories[i] = cCat;

                var cTitle = CreateStyledText($"ChoiceTitle_{i}", card.transform, "", 22f, Palette.UiText, TextAlignmentOptions.Center);
                cTitle.enableAutoSizing = true;
                cTitle.fontSizeMin = 14f;
                cTitle.fontSizeMax = 22f;
                Stretch(cTitle.rectTransform, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.76f));
                _choiceTitles[i] = cTitle;

                var descBox = CreatePanel($"ChoiceDescBox_{i}", card.transform, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.53f), Palette.UiPanel, true, false);
                var cDesc = CreateStyledText($"ChoiceDesc_{i}", descBox.transform, "", 18f, Palette.UiText, TextAlignmentOptions.Center);
                cDesc.enableAutoSizing = true;
                cDesc.fontSizeMin = 13f;
                cDesc.fontSizeMax = 18f;
                Stretch(cDesc.rectTransform, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.90f));
                _choiceDescs[i] = cDesc;

                var cSyn = CreateStyledText($"ChoiceSynergy_{i}", card.transform, "", 15.5f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
                cSyn.enableAutoSizing = true;
                cSyn.fontSizeMin = 12f;
                cSyn.fontSizeMax = 15.5f;
                Stretch(cSyn.rectTransform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.21f));
                _choiceSynergies[i] = cSyn;
            }

            var rerollGo = CreatePanel("RerollBtn", _levelUpPanel.transform, new Vector2(0.32f, 0.055f), new Vector2(0.68f, 0.155f), Palette.UiPanelLight, true, true);
            _rerollBtnBg = rerollGo.GetComponent<UnityEngine.UI.Image>();
            _rerollButton = rerollGo.AddComponent<UnityEngine.UI.Button>();
            _rerollButton.colors = MakeSelectableColors();
            _rerollButton.onClick.AddListener(TryReroll);
            _rerollBtnAccent = CreatePanel("RerollAccent", rerollGo.transform, new Vector2(0.05f, 0.85f), new Vector2(0.95f, 0.94f), Palette.AccentMikiri, false, false).GetComponent<UnityEngine.UI.Image>();
            _rerollBtnLabel = CreateStyledText("RerollBtn_Label", rerollGo.transform, "", 21f, Palette.UiText, TextAlignmentOptions.Center);
            _rerollBtnLabel.enableAutoSizing = true;
            _rerollBtnLabel.fontSizeMin = 14f;
            _rerollBtnLabel.fontSizeMax = 21f;
            Stretch(_rerollBtnLabel.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.82f));

            // 3b. Granny's Chest / Evolution / Exclusive Relic Modal
            _chestPanel = CreatePanel("ChestPanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.80f), false, true);
            var chestTrim = CreatePanel("ChestTrim", _chestPanel.transform, new Vector2(0.22f, 0.17f), new Vector2(0.78f, 0.76f), Palette.AccentEvoGold, true, false);
            _chestTrimImage = chestTrim.GetComponent<UnityEngine.UI.Image>();
            var chestBgCol = new Color(Palette.UiPanel.r, Palette.UiPanel.g, Palette.UiPanel.b, 1f);
            var chestBox = CreatePanel("ChestBox", chestTrim.transform, new Vector2(0.014f, 0.020f), new Vector2(0.986f, 0.980f), chestBgCol, true, false);

            _chestHeadingText = CreateStyledText("ChestHeading", chestBox.transform, "", 36f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            _chestHeadingText.enableAutoSizing = true;
            _chestHeadingText.fontSizeMin = 20f;
            _chestHeadingText.fontSizeMax = 36f;
            Stretch(_chestHeadingText.rectTransform, new Vector2(0.06f, 0.76f), new Vector2(0.94f, 0.94f));

            _chestRecipeText = CreateStyledText("ChestRecipe", chestBox.transform, "", 21f, Palette.UiTextMuted, TextAlignmentOptions.Center);
            _chestRecipeText.enableAutoSizing = true;
            _chestRecipeText.fontSizeMin = 13f;
            _chestRecipeText.fontSizeMax = 21f;
            Stretch(_chestRecipeText.rectTransform, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.75f));

            _chestTitleText = CreateStyledText("ChestTitle", chestBox.transform, "", 42f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            _chestTitleText.enableAutoSizing = true;
            _chestTitleText.fontSizeMin = 22f;
            _chestTitleText.fontSizeMax = 42f;
            Stretch(_chestTitleText.rectTransform, new Vector2(0.06f, 0.42f), new Vector2(0.94f, 0.61f));

            _chestDescText = CreateStyledText("ChestDesc", chestBox.transform, "", 22f, Palette.UiText, TextAlignmentOptions.Center);
            _chestDescText.enableAutoSizing = true;
            _chestDescText.fontSizeMin = 15f;
            _chestDescText.fontSizeMax = 22f;
            Stretch(_chestDescText.rectTransform, new Vector2(0.07f, 0.23f), new Vector2(0.93f, 0.41f));

            CreateUiButton("ChestContinueBtn", chestBox.transform, L10n.Get("ui.chest.continue_kb", "続ける (SPACE / クリック)"), new Vector2(0.22f, 0.06f), new Vector2(0.78f, 0.20f), Palette.RedHoodPrimary, CloseChestModal);
            _chestContinueBtn = chestBox.transform.Find("ChestContinueBtn")?.GetComponent<UnityEngine.UI.Button>();
            _chestContinueLabel = chestBox.transform.Find("ChestContinueBtn/ChestContinueBtn_Label")?.GetComponent<TextMeshProUGUI>();
            if (_chestContinueBtn != null)
            {
                SetExplicitNav(_chestContinueBtn, null, null, null, null);
            }

            // 4. Pause Panel (clean 4-button vertical menu delegating settings to Options modal)
            _pausePanel = CreatePanel("PausePanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.74f), false, true);
            var pauseBox = CreatePanel("PauseBox", _pausePanel.transform, new Vector2(0.31f, 0.14f), new Vector2(0.69f, 0.86f), Palette.UiPanel, true, false);
            _pauseTitleText = CreateStyledText("PauseTitle", pauseBox.transform, L10n.Get("ui.pause.title", "一時停止"), 42f, Palette.AccentXP, TextAlignmentOptions.Center);
            _pauseTitleText.enableAutoSizing = true;
            _pauseTitleText.fontSizeMin = 24f;
            _pauseTitleText.fontSizeMax = 42f;
            Stretch(_pauseTitleText.rectTransform, new Vector2(0.1f, 0.82f), new Vector2(0.9f, 0.96f));

            CreateUiButtonWithLabel("ResumeBtn", pauseBox.transform, L10n.Get("ui.pause.resume", "ゲーム再開"), new Vector2(0.14f, 0.62f), new Vector2(0.86f, 0.76f), Color.Lerp(Palette.UiPanelLight, Palette.AccentHeal, 0.36f), Palette.UiText, 26f, () => GameLoop.Instance?.TogglePause(), out _pauseResumeLabel);
            CreateUiButtonWithLabel("PauseOptionsBtn", pauseBox.transform, L10n.Get("ui.pause.options", "オプション設定"), new Vector2(0.14f, 0.44f), new Vector2(0.86f, 0.58f), Color.Lerp(Palette.UiPanelLight, Palette.AccentMikiri, 0.32f), Palette.UiText, 26f, () => OpenOptionsModal(fromHub: false), out _pauseOptionsLabel);
            CreateUiButtonWithLabel("PauseHubBtn", pauseBox.transform, L10n.Get("ui.pause.hub", "出撃準備・戦績へ"), new Vector2(0.14f, 0.26f), new Vector2(0.86f, 0.40f), Color.Lerp(Palette.UiPanelLight, Palette.AccentChest, 0.36f), Palette.UiText, 26f, () => GameLoop.Instance?.ReturnToHub(), out _pauseHubLabel);
            CreateUiButtonWithLabel("RestartBtn", pauseBox.transform, L10n.Get("ui.pause.restart", "最初からやり直す"), new Vector2(0.14f, 0.08f), new Vector2(0.86f, 0.22f), Palette.RedHoodPrimary, Palette.UiText, 26f, () => GameLoop.Instance?.PlayAgainImmediate(), out _pauseRestartLabel);

            _pauseResumeBtn = pauseBox.transform.Find("ResumeBtn")?.GetComponent<UnityEngine.UI.Button>();
            _pauseOptionsBtn = pauseBox.transform.Find("PauseOptionsBtn")?.GetComponent<UnityEngine.UI.Button>();
            _pauseHubBtn = pauseBox.transform.Find("PauseHubBtn")?.GetComponent<UnityEngine.UI.Button>();
            _pauseRestartBtn = pauseBox.transform.Find("RestartBtn")?.GetComponent<UnityEngine.UI.Button>();
            SetExplicitNav(_pauseResumeBtn, _pauseRestartBtn, _pauseOptionsBtn, null, null);
            SetExplicitNav(_pauseOptionsBtn, _pauseResumeBtn, _pauseHubBtn, null, null);
            SetExplicitNav(_pauseHubBtn, _pauseOptionsBtn, _pauseRestartBtn, null, null);
            SetExplicitNav(_pauseRestartBtn, _pauseHubBtn, _pauseResumeBtn, null, null);

            // 4b. Dedicated Options Modal
            BuildOptionsPanel();

            // 5. End Screen (Won / Lost + Score Trophy + 7-row Weapon Damage / DPS Breakdown)
            _endPanel = CreatePanel("EndPanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.82f), false, true);
            var endBox = CreatePanel("EndBox", _endPanel.transform, new Vector2(0.12f, 0.055f), new Vector2(0.88f, 0.945f), Palette.UiPanel, true, false);
            _endHeadingText = CreateStyledText("EndHeading", endBox.transform, "", 38f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            _endHeadingText.enableAutoSizing = true;
            _endHeadingText.fontSizeMin = 22f;
            _endHeadingText.fontSizeMax = 38f;
            Stretch(_endHeadingText.rectTransform, new Vector2(0.04f, 0.86f), new Vector2(0.96f, 0.97f));

            var scoreStrip = CreatePanel("EndScoreStrip", endBox.transform, new Vector2(0.04f, 0.74f), new Vector2(0.96f, 0.85f), Palette.UiPanelLight, true, false);
            _endScoreText = CreateStyledText("EndScore", scoreStrip.transform, "SCORE  0", 34f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            _endScoreText.enableAutoSizing = true;
            _endScoreText.fontSizeMin = 20f;
            _endScoreText.fontSizeMax = 34f;
            Stretch(_endScoreText.rectTransform, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f));

            _endStatsText = CreateStyledText("EndStats", endBox.transform, "", 20f, Palette.UiText, TextAlignmentOptions.Center);
            _endStatsText.enableAutoSizing = true;
            _endStatsText.fontSizeMin = 13f;
            _endStatsText.fontSizeMax = 20f;
            Stretch(_endStatsText.rectTransform, new Vector2(0.04f, 0.61f), new Vector2(0.96f, 0.73f));

            // Damage & DPS Breakdown Container
            var dpsBox = CreatePanel("EndDpsBox", endBox.transform, new Vector2(0.04f, 0.235f), new Vector2(0.96f, 0.595f), Palette.UiPanelLight, true, false);
            _endDpsTitleText = CreateStyledText("EndDpsTitle", dpsBox.transform, L10n.Get("ui.end.dps_title", "武器・スキル別 ダメージ ＆ DPS 内訳"), 19f, Palette.AccentXP, TextAlignmentOptions.Left);
            _endDpsTitleText.enableAutoSizing = true;
            _endDpsTitleText.fontSizeMin = 13f;
            _endDpsTitleText.fontSizeMax = 19f;
            Stretch(_endDpsTitleText.rectTransform, new Vector2(0.025f, 0.865f), new Vector2(0.975f, 0.975f));

            _endEmptyDpsText = CreateStyledText("EndDpsEmpty", dpsBox.transform, L10n.Get("ui.end.dps_empty", "ダメージ記録なし"), 20f, Palette.UiTextMuted, TextAlignmentOptions.Center);
            Stretch(_endEmptyDpsText.rectTransform, new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.7f));
            _endEmptyDpsText.gameObject.SetActive(false);

            for (int r = 0; r < MaxBreakdownRows; r++)
            {
                float yTop = 0.845f - r * 0.116f;
                float yBot = yTop - 0.100f;
                var rowGo = CreatePanel($"DpsRow_{r}", dpsBox.transform, new Vector2(0.02f, yBot), new Vector2(0.98f, yTop), new Color(Palette.UiPanel.r, Palette.UiPanel.g, Palette.UiPanel.b, 0.86f), false, false);
                _dpsRowGroups[r] = rowGo;

                var rName = CreateStyledText($"DpsName_{r}", rowGo.transform, "", 16.5f, Palette.UiText, TextAlignmentOptions.Left);
                rName.enableAutoSizing = true;
                rName.fontSizeMin = 13f;
                rName.fontSizeMax = 16.5f;
                Stretch(rName.rectTransform, new Vector2(0.015f, 0.08f), new Vector2(0.35f, 0.92f));
                _dpsRowNames[r] = rName;

                var rFill = CreateBar($"DpsBar_{r}", rowGo.transform, new Vector2(0.36f, 0.22f), new Vector2(0.71f, 0.78f), Palette.RedHoodPrimary);
                rFill.fillAmount = 0f;
                _dpsRowFills[r] = rFill;

                var rVal = CreateStyledText($"DpsVal_{r}", rowGo.transform, "", 16f, Palette.AccentXP, TextAlignmentOptions.Right);
                rVal.enableAutoSizing = true;
                rVal.fontSizeMin = 13f;
                rVal.fontSizeMax = 16f;
                Stretch(rVal.rectTransform, new Vector2(0.72f, 0.08f), new Vector2(0.985f, 0.92f));
                _dpsRowValues[r] = rVal;

                rowGo.SetActive(false);
            }

            _endRankText = CreateStyledText("EndRank", endBox.transform, L10n.Get("ui.end.saving", "戦績をセーブ中..."), 18f, Palette.AccentMikiri, TextAlignmentOptions.Center);
            _endRankText.enableAutoSizing = true;
            _endRankText.fontSizeMin = 13f;
            _endRankText.fontSizeMax = 18f;
            Stretch(_endRankText.rectTransform, new Vector2(0.04f, 0.155f), new Vector2(0.96f, 0.225f));

            CreateUiButtonWithLabel("EndHubBtn", endBox.transform, L10n.Get("ui.end.hub_btn", "出撃準備・戦績へ"), new Vector2(0.04f, 0.04f), new Vector2(0.48f, 0.14f), Palette.AccentChest, Palette.UiText, 26f, () => GameLoop.Instance?.ReturnToHub(), out _endHubLabel);
            CreateUiButtonWithLabel("EndRestartBtn", endBox.transform, L10n.Get("ui.end.restart_btn", "もう一度遊ぶ"), new Vector2(0.52f, 0.04f), new Vector2(0.96f, 0.14f), Palette.RedHoodPrimary, Palette.UiText, 26f, () => GameLoop.Instance?.PlayAgainImmediate(), out _endRestartLabel);
            _endHubBtn = endBox.transform.Find("EndHubBtn")?.GetComponent<UnityEngine.UI.Button>();
            _endRestartBtn = endBox.transform.Find("EndRestartBtn")?.GetComponent<UnityEngine.UI.Button>();
            SetExplicitNav(_endHubBtn, null, null, _endRestartBtn, _endRestartBtn);
            SetExplicitNav(_endRestartBtn, null, null, _endHubBtn, _endHubBtn);

            // Screen-edge vignette overlays (non-blocking, purely visual feedback)
            _statusVignette = CreateVignetteImage("StatusVignette", _hudPanel.transform);
            _edgeFlashVignette = CreateVignetteImage("EdgeFlashVignette", _hudPanel.transform);

            // Flash & Fade overlays
            _flashOverlay = CreatePanel("FlashOverlay", transform, Vector2.zero, Vector2.one, new Color(Palette.AccentXP.r, Palette.AccentXP.g, Palette.AccentXP.b, 0f), false, false).GetComponent<UnityEngine.UI.Image>();
            _fadeOverlay = CreatePanel("FadeOverlay", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0f), false, false).GetComponent<UnityEngine.UI.Image>();

            // Dynamic Golden Focus Highlight Frame (drawn on top, non-raycast)
            var focusGo = new GameObject("GamepadFocusFrame", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            focusGo.transform.SetParent(transform, false);
            _focusFrame = focusGo.GetComponent<UnityEngine.UI.Image>();
            _focusFrame.sprite = UiSpriteFactory.FocusOutline();
            _focusFrame.type = UnityEngine.UI.Image.Type.Sliced;
            _focusFrame.color = Palette.AccentEvoGold;
            _focusFrame.raycastTarget = false;
            focusGo.SetActive(false);

            // Wire Level-Up explicit navigation now that buttons exist
            SetExplicitNav(_choiceButtons[0], _rerollButton, _rerollButton, _choiceButtons[2], _choiceButtons[1]);
            SetExplicitNav(_choiceButtons[1], _rerollButton, _rerollButton, _choiceButtons[0], _choiceButtons[2]);
            SetExplicitNav(_choiceButtons[2], _rerollButton, _rerollButton, _choiceButtons[1], _choiceButtons[0]);
            SetExplicitNav(_rerollButton, _choiceButtons[1], _choiceButtons[1], null, null);
        }

        void PopulateEndDamageBreakdown(GameLoop loop)
        {
            float elapsed = loop != null ? loop.ElapsedSeconds : 1f;
            CombatDamageTracker.GetSortedBreakdown(elapsed, AutoAttackController.ActiveInstance, _breakdownCache);

            if (_endEmptyDpsText != null)
            {
                _endEmptyDpsText.gameObject.SetActive(_breakdownCache.Count == 0);
            }

            for (int i = 0; i < MaxBreakdownRows; i++)
            {
                if (_dpsRowGroups[i] == null) continue;
                if (i < _breakdownCache.Count)
                {
                    var row = _breakdownCache[i];
                    _dpsRowGroups[i].SetActive(true);
                    _dpsRowNames[i].text = $"{i + 1}. {row.DisplayName}";
                    _dpsRowNames[i].color = i == 0 ? Palette.AccentEvoGold : Palette.UiText;
                    _dpsRowFills[i].fillAmount = row.BarFillRatio;
                    _dpsRowFills[i].color = row.Accent;
                    _dpsRowValues[i].text = $"{row.TotalDamage:N0} ({row.ShareRatio * 100f:0.0}%)  |  {row.Dps:N0}/s";
                }
                else
                {
                    _dpsRowGroups[i].SetActive(false);
                }
            }
        }

        void BuildOptionsPanel()
        {
            _optionsPanel = CreatePanel("OptionsPanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.82f), false, true);
            var box = CreatePanel("OptionsBox", _optionsPanel.transform, new Vector2(0.14f, 0.10f), new Vector2(0.86f, 0.90f), Palette.UiPanel, true, false);

            _optTitleText = CreateStyledText("OptionsTitle", box.transform, L10n.Get("ui.opt.title", "オプション設定"), 38f, Palette.AccentXP, TextAlignmentOptions.Center);
            _optTitleText.enableAutoSizing = true;
            _optTitleText.fontSizeMin = 22f;
            _optTitleText.fontSizeMax = 38f;
            Stretch(_optTitleText.rectTransform, new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.97f));

            // Left column: Audio + Language
            _optAudioHdrText = CreateStyledText("AudioHdr", box.transform, L10n.Get("ui.opt.audio_hdr", "サウンド設定"), 23f, Palette.AccentMikiri, TextAlignmentOptions.Left);
            Stretch(_optAudioHdrText.rectTransform, new Vector2(0.04f, 0.76f), new Vector2(0.47f, 0.83f));

            _optMasterSlider = CreateLabeledVolumeSlider(box.transform, "MasterVol", L10n.Get("ui.opt.master", "マスター音量"), new Vector2(0.04f, 0.62f), new Vector2(0.47f, 0.74f), GameSettings.MasterVolume, v => GameSettings.SetMasterVolume(v), out _optMasterCapText, out _optMasterValText);
            _optBgmSlider = CreateLabeledVolumeSlider(box.transform, "BgmVol", L10n.Get("ui.opt.bgm", "BGM音量"), new Vector2(0.04f, 0.46f), new Vector2(0.47f, 0.58f), GameSettings.MusicVolume, v => GameSettings.SetMusicVolume(v), out _optBgmCapText, out _optBgmValText);
            _optSfxSlider = CreateLabeledVolumeSlider(box.transform, "SfxVol", L10n.Get("ui.opt.sfx", "SE音量"), new Vector2(0.04f, 0.30f), new Vector2(0.47f, 0.42f), GameSettings.SfxVolume, v => GameSettings.SetSfxVolume(v), out _optSfxCapText, out _optSfxValText);

            _optAudioHintText = CreateStyledText("AudioHint", box.transform, L10n.Get("ui.opt.audio_hint", "スライダー選択中は左右キー／十字キーで音量調整"), 14.5f, Palette.UiTextMuted, TextAlignmentOptions.Left);
            _optAudioHintText.enableAutoSizing = true;
            _optAudioHintText.fontSizeMin = 11f;
            _optAudioHintText.fontSizeMax = 14.5f;
            Stretch(_optAudioHintText.rectTransform, new Vector2(0.04f, 0.248f), new Vector2(0.47f, 0.292f));

            _optLangBg = CreateOptionToggleRow(box.transform, "LangRow", L10n.Get("ui.opt.lang_cap", "言語 / Language"), new Vector2(0.04f, 0.15f), new Vector2(0.47f, 0.24f), () => GameSettings.ToggleLanguage(), out _optLangCapText, out _optLangBtn, out _optLangLabel);

            // Right column: Display & Comfort
            _optGfxHdrText = CreateStyledText("GfxHdr", box.transform, L10n.Get("ui.opt.gfx_hdr", "映像・快適性設定"), 23f, Palette.AccentEvoGold, TextAlignmentOptions.Left);
            Stretch(_optGfxHdrText.rectTransform, new Vector2(0.53f, 0.76f), new Vector2(0.96f, 0.83f));

            _optDisplayBg = CreateOptionToggleRow(box.transform, "DisplayRow", L10n.Get("ui.opt.display", "表示モード"), new Vector2(0.53f, 0.65f), new Vector2(0.96f, 0.74f), () => GameSettings.CycleDisplayMode(), out _optDisplayCapText, out _optDisplayBtn, out _optDisplayLabel);
            _optFpsBg = CreateOptionToggleRow(box.transform, "FpsRow", L10n.Get("ui.opt.fps", "FPS上限"), new Vector2(0.53f, 0.55f), new Vector2(0.96f, 0.64f), () => GameSettings.CycleFpsCap(), out _optFpsCapText, out _optFpsBtn, out _optFpsLabel);
            _optVsyncBg = CreateOptionToggleRow(box.transform, "VsyncRow", L10n.Get("ui.opt.vsync", "垂直同期 (VSync)"), new Vector2(0.53f, 0.45f), new Vector2(0.96f, 0.54f), () => GameSettings.ToggleVSync(), out _optVsyncCapText, out _optVsyncBtn, out _optVsyncLabel);
            _optVfxBg = CreateOptionToggleRow(box.transform, "VfxRow", L10n.Get("ui.opt.vfx", "エフェクト密度"), new Vector2(0.53f, 0.35f), new Vector2(0.96f, 0.44f), () => GameSettings.ToggleReducedVfx(), out _optVfxCapText, out _optVfxBtn, out _optVfxLabel);
            _optShakeBg = CreateOptionToggleRow(box.transform, "ShakeRow", L10n.Get("ui.opt.shake", "画面揺れ演出"), new Vector2(0.53f, 0.25f), new Vector2(0.96f, 0.34f), () => GameSettings.ToggleScreenShake(), out _optShakeCapText, out _optShakeBtn, out _optShakeLabel);
            _optDmgNumsBg = CreateOptionToggleRow(box.transform, "DmgNumsRow", L10n.Get("ui.opt.dmg_nums", "ダメージ数値"), new Vector2(0.53f, 0.15f), new Vector2(0.96f, 0.24f), () => GameSettings.ToggleShowDamageNumbers(), out _optDmgNumsCapText, out _optDmgNumsBtn, out _optDmgNumsLabel);

            // Bottom actions
            CreateUiButtonWithLabel("OptResetBtn", box.transform, L10n.Get("ui.opt.reset", "初期設定に戻す"), new Vector2(0.04f, 0.04f), new Vector2(0.36f, 0.125f), Palette.AccentChest, Palette.UiText, 22f, () => GameSettings.ResetDefaults(), out _optResetLabel);
            CreateUiButtonWithLabel("OptCloseBtn", box.transform, L10n.Get("ui.opt.close_kb", "閉じる (ESC)"), new Vector2(0.60f, 0.04f), new Vector2(0.96f, 0.125f), Palette.RedHoodPrimary, Palette.UiText, 24f, CloseOptionsModal, out _optCloseLabel);
            _optResetBtn = box.transform.Find("OptResetBtn")?.GetComponent<UnityEngine.UI.Button>();
            _optCloseBtn = box.transform.Find("OptCloseBtn")?.GetComponent<UnityEngine.UI.Button>();

            // Explicit Gamepad Navigation:
            // Sliders use ONLY Up/Down so Left/Right adjusts value cleanly without jumping away!
            SetExplicitNav(_optMasterSlider, _optResetBtn, _optBgmSlider, null, null);
            SetExplicitNav(_optBgmSlider, _optMasterSlider, _optSfxSlider, null, null);
            SetExplicitNav(_optSfxSlider, _optBgmSlider, _optLangBtn, null, null);
            SetExplicitNav(_optLangBtn, _optSfxSlider, _optResetBtn, _optDmgNumsBtn, _optDmgNumsBtn);

            SetExplicitNav(_optDisplayBtn, _optCloseBtn, _optFpsBtn, _optMasterSlider, _optMasterSlider);
            SetExplicitNav(_optFpsBtn, _optDisplayBtn, _optVsyncBtn, _optBgmSlider, _optBgmSlider);
            SetExplicitNav(_optVsyncBtn, _optFpsBtn, _optVfxBtn, _optBgmSlider, _optBgmSlider);
            SetExplicitNav(_optVfxBtn, _optVsyncBtn, _optShakeBtn, _optSfxSlider, _optSfxSlider);
            SetExplicitNav(_optShakeBtn, _optVfxBtn, _optDmgNumsBtn, _optSfxSlider, _optSfxSlider);
            SetExplicitNav(_optDmgNumsBtn, _optShakeBtn, _optCloseBtn, _optLangBtn, _optLangBtn);

            SetExplicitNav(_optResetBtn, _optLangBtn, _optMasterSlider, _optCloseBtn, _optCloseBtn);
            SetExplicitNav(_optCloseBtn, _optDmgNumsBtn, _optDisplayBtn, _optResetBtn, _optResetBtn);

            _optionsPanel.SetActive(false);
        }

        UnityEngine.UI.Image CreateOptionToggleRow(Transform parent, string rowName, string caption, Vector2 anchorMin, Vector2 anchorMax, System.Action onClick, out TextMeshProUGUI captionOut, out UnityEngine.UI.Button btnOut, out TextMeshProUGUI labelOut)
        {
            var row = CreatePanel(rowName, parent, anchorMin, anchorMax, Palette.UiPanelLight, true, false);
            captionOut = CreateStyledText(rowName + "_Cap", row.transform, caption, 18f, Palette.UiText, TextAlignmentOptions.Left);
            captionOut.enableAutoSizing = true;
            captionOut.fontSizeMin = 12f;
            captionOut.fontSizeMax = 18f;
            Stretch(captionOut.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.46f, 0.92f));
            var bg = CreateUiButtonWithLabel(rowName + "_Btn", row.transform, "", new Vector2(0.48f, 0.12f), new Vector2(0.97f, 0.88f), Palette.UiPanel, Palette.UiText, 16.5f, onClick, out labelOut);
            btnOut = bg.GetComponent<UnityEngine.UI.Button>();
            return bg;
        }

        UnityEngine.UI.Slider CreateLabeledVolumeSlider(Transform parent, string keyName, string labelText, Vector2 anchorMin, Vector2 anchorMax, float initial, System.Action<float> onChanged, out TextMeshProUGUI captionOut, out TextMeshProUGUI valueTextOut)
        {
            var row = CreatePanel(keyName + "Row", parent, anchorMin, anchorMax, Palette.UiPanelLight, true, false);
            captionOut = CreateStyledText(keyName + "Lbl", row.transform, labelText, 19f, Palette.UiText, TextAlignmentOptions.Left);
            captionOut.enableAutoSizing = true;
            captionOut.fontSizeMin = 13f;
            captionOut.fontSizeMax = 19f;
            Stretch(captionOut.rectTransform, new Vector2(0.04f, 0.56f), new Vector2(0.68f, 0.94f));

            valueTextOut = CreateStyledText(keyName + "Val", row.transform, $"{Mathf.RoundToInt(initial * 100f)}%", 19f, Palette.AccentXP, TextAlignmentOptions.Right);
            Stretch(valueTextOut.rectTransform, new Vector2(0.70f, 0.56f), new Vector2(0.96f, 0.94f));

            var sliderGo = new GameObject(keyName + "Slider", typeof(RectTransform), typeof(UnityEngine.UI.Slider));
            sliderGo.transform.SetParent(row.transform, false);
            Stretch(sliderGo.GetComponent<RectTransform>(), new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.50f));

            CreatePanel("Bg", sliderGo.transform, new Vector2(0f, 0.30f), new Vector2(1f, 0.70f), Palette.Shadow, false, true);
            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            Stretch(fillArea.GetComponent<RectTransform>(), new Vector2(0f, 0.30f), new Vector2(1f, 0.70f));
            var fill = CreatePanel("Fill", fillArea.transform, Vector2.zero, Vector2.one, Palette.AccentXP, false, false);

            var handleArea = new GameObject("HandleArea", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            Stretch(handleArea.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            var handle = CreatePanel("Handle", handleArea.transform, new Vector2(0f, 0f), new Vector2(0.055f, 1f), Palette.UiText, true, true);

            var slider = sliderGo.GetComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handle.GetComponent<UnityEngine.UI.Image>();
            slider.colors = MakeSelectableColors();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = initial;
            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));
            return slider;
        }

        static UnityEngine.UI.ColorBlock MakeSelectableColors()
        {
            var cb = UnityEngine.UI.ColorBlock.defaultColorBlock;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.10f, 1.04f, 1f);
            cb.selectedColor = new Color(1.15f, 1.12f, 0.98f, 1f);
            cb.pressedColor = new Color(0.84f, 0.80f, 0.78f, 1f);
            cb.disabledColor = new Color(0.55f, 0.52f, 0.58f, 0.75f);
            cb.fadeDuration = 0.08f;
            return cb;
        }

        static void SetExplicitNav(UnityEngine.UI.Selectable sel, UnityEngine.UI.Selectable up, UnityEngine.UI.Selectable down, UnityEngine.UI.Selectable left, UnityEngine.UI.Selectable right)
        {
            if (sel == null) return;
            var nav = sel.navigation;
            nav.mode = UnityEngine.UI.Navigation.Mode.Explicit;
            nav.selectOnUp = up;
            nav.selectOnDown = down;
            nav.selectOnLeft = left;
            nav.selectOnRight = right;
            sel.navigation = nav;
        }

        void BuildHubPanel()
        {
            _hubPanel = CreatePanel("HubPanel", transform, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0f), false, false);

            // Top-left header framing the 3D protagonist showcase + quick JP/EN toggle
            var leftTop = CreatePanel("HubLeftTop", _hubPanel.transform, new Vector2(0.02f, 0.84f), new Vector2(0.38f, 0.96f), Palette.UiPanel, true, false);
            _hubTitleText = CreateStyledText("HubTitle", leftTop.transform, L10n.Get("ui.hub.title", "出撃準備"), 28f, Palette.AccentXP, TextAlignmentOptions.Left);
            _hubTitleText.enableAutoSizing = true;
            _hubTitleText.fontSizeMin = 16f;
            _hubTitleText.fontSizeMax = 28f;
            Stretch(_hubTitleText.rectTransform, new Vector2(0.06f, 0.50f), new Vector2(0.67f, 0.94f));

            var hubLangBg = CreateUiButtonWithLabel(
                "HubLangBtn",
                leftTop.transform,
                L10n.Get("ui.hub.lang_btn", "日本語 / EN"),
                new Vector2(0.69f, 0.54f),
                new Vector2(0.96f, 0.90f),
                Color.Lerp(Palette.UiPanelLight, Palette.AccentEvoGold, 0.28f),
                Palette.UiText,
                16f,
                () => GameSettings.ToggleLanguage(),
                out _hubLangLabel);
            _hubLangBtn = hubLangBg.GetComponent<UnityEngine.UI.Button>();

            _hubHeaderStatsText = CreateStyledText("HubHeaderStats", leftTop.transform, "", 19f, Palette.UiText, TextAlignmentOptions.Left);
            _hubHeaderStatsText.enableAutoSizing = true;
            _hubHeaderStatsText.fontSizeMin = 13f;
            _hubHeaderStatsText.fontSizeMax = 19f;
            Stretch(_hubHeaderStatsText.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.48f));

            // Bottom-left compact arrow-only 3D model rotation controls
            var leftBot = CreatePanel("HubLeftBot", _hubPanel.transform, new Vector2(0.08f, 0.04f), new Vector2(0.32f, 0.115f), Palette.UiPanel, true, false);
            CreateUiButton("TurnLeftBtn", leftBot.transform, "←", new Vector2(0.05f, 0.12f), new Vector2(0.47f, 0.88f), Palette.UiPanelLight, () => FindAnyObjectByType<RedHoodAnimator>()?.RotateHubPreview(-45f), 28f);
            CreateUiButton("TurnRightBtn", leftBot.transform, "→", new Vector2(0.53f, 0.12f), new Vector2(0.95f, 0.88f), Palette.UiPanelLight, () => FindAnyObjectByType<RedHoodAnimator>()?.RotateHubPreview(45f), 28f);

            // Right Expedition Prep & Trophy Panel
            var rightBox = CreatePanel("HubRightPanel", _hubPanel.transform, new Vector2(0.41f, 0.04f), new Vector2(0.98f, 0.96f), Palette.UiPanel, true, false);

            // Section 1: Stage Selection (3 Biomes with Live 3D Preview)
            _stageHdrText = CreateStyledText("StageHdr", rightBox.transform, L10n.Get("ui.hub.stage_hdr", "ステージ選択  （Q / E キーで切替）"), 19f, Palette.AccentXP, TextAlignmentOptions.Left);
            _stageHdrText.enableAutoSizing = true;
            _stageHdrText.fontSizeMin = 13f;
            _stageHdrText.fontSizeMax = 19f;
            Stretch(_stageHdrText.rectTransform, new Vector2(0.03f, 0.925f), new Vector2(0.97f, 0.975f));

            for (int i = 0; i < 3; i++)
            {
                StageId stageCopy = (StageId)i;
                float xMin = 0.03f + i * 0.32f;
                float xMax = xMin + 0.30f;
                var cardGo = CreatePanel($"StageCard_{i}", rightBox.transform, new Vector2(xMin, 0.815f), new Vector2(xMax, 0.920f), Palette.UiPanelLight, true, true);
                _stageCardBgs[i] = cardGo.GetComponent<UnityEngine.UI.Image>();
                var btn = cardGo.AddComponent<UnityEngine.UI.Button>();
                btn.colors = MakeSelectableColors();
                btn.onClick.AddListener(() => SelectStage(stageCopy));
                _stageButtons[i] = btn;

                _stageCardAccents[i] = CreatePanel($"StageAccent_{i}", cardGo.transform, new Vector2(0.05f, 0.85f), new Vector2(0.95f, 0.94f), Palette.AccentHeal, false, false).GetComponent<UnityEngine.UI.Image>();

                var title = CreateStyledText($"StageTitle_{i}", cardGo.transform, "", 19f, Palette.UiText, TextAlignmentOptions.Center);
                title.enableAutoSizing = true;
                title.fontSizeMin = 12f;
                title.fontSizeMax = 19f;
                Stretch(title.rectTransform, new Vector2(0.04f, 0.42f), new Vector2(0.96f, 0.82f));
                _stageCardTitles[i] = title;

                var badge = CreateStyledText($"StageBadge_{i}", cardGo.transform, "", 14f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
                badge.enableAutoSizing = true;
                badge.fontSizeMin = 11f;
                badge.fontSizeMax = 14f;
                Stretch(badge.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.40f));
                _stageCardBadges[i] = badge;
            }

            // Section 2: Game Mode Selection (Normal / Crimson Hard / Endless)
            _diffHdrText = CreateStyledText("DiffHdr", rightBox.transform, L10n.Get("ui.hub.diff_hdr", "ゲームモード選択  （1 / 2 / 3 キーで切替）"), 19f, Palette.AccentXP, TextAlignmentOptions.Left);
            _diffHdrText.enableAutoSizing = true;
            _diffHdrText.fontSizeMin = 13f;
            _diffHdrText.fontSizeMax = 19f;
            Stretch(_diffHdrText.rectTransform, new Vector2(0.03f, 0.755f), new Vector2(0.97f, 0.805f));

            for (int i = 0; i < 3; i++)
            {
                DifficultyMode modeCopy = (DifficultyMode)i;
                float xMin = 0.03f + i * 0.32f;
                float xMax = xMin + 0.30f;
                var cardGo = CreatePanel($"DiffCard_{i}", rightBox.transform, new Vector2(xMin, 0.640f), new Vector2(xMax, 0.750f), Palette.UiPanelLight, true, true);
                _diffCardBgs[i] = cardGo.GetComponent<UnityEngine.UI.Image>();
                var btn = cardGo.AddComponent<UnityEngine.UI.Button>();
                btn.colors = MakeSelectableColors();
                btn.onClick.AddListener(() => SelectDifficultyMode(modeCopy));
                _diffButtons[i] = btn;

                _diffCardAccents[i] = CreatePanel($"DiffAccent_{i}", cardGo.transform, new Vector2(0.05f, 0.85f), new Vector2(0.95f, 0.94f), Palette.RedHoodPrimary, false, false).GetComponent<UnityEngine.UI.Image>();

                var title = CreateStyledText($"DiffTitle_{i}", cardGo.transform, "", 19f, Palette.UiText, TextAlignmentOptions.Center);
                title.enableAutoSizing = true;
                title.fontSizeMin = 12f;
                title.fontSizeMax = 19f;
                Stretch(title.rectTransform, new Vector2(0.04f, 0.42f), new Vector2(0.96f, 0.82f));
                _diffCardTitles[i] = title;

                var badge = CreateStyledText($"DiffBadge_{i}", cardGo.transform, "", 14f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
                badge.enableAutoSizing = true;
                badge.fontSizeMin = 10.5f;
                badge.fontSizeMax = 14f;
                Stretch(badge.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.40f));
                _diffCardBadges[i] = badge;
            }

            var diffDetailBox = CreatePanel("DiffDetailBox", rightBox.transform, new Vector2(0.03f, 0.530f), new Vector2(0.97f, 0.628f), Palette.UiPanelLight, true, false);
            _hubDiffDetailText = CreateStyledText("DiffDetailText", diffDetailBox.transform, "", 15f, Palette.UiText, TextAlignmentOptions.Center);
            _hubDiffDetailText.enableAutoSizing = true;
            _hubDiffDetailText.fontSizeMin = 11f;
            _hubDiffDetailText.fontSizeMax = 15f;
            Stretch(_hubDiffDetailText.rectTransform, new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.92f));

            // Section 3: Career High-Score & Records (3x2 Grid)
            _recHdrText = CreateStyledText("RecHdr", rightBox.transform, L10n.Get("ui.hub.rec_hdr", "歴代ハイスコア・討伐戦績"), 19f, Palette.AccentXP, TextAlignmentOptions.Left);
            _recHdrText.enableAutoSizing = true;
            _recHdrText.fontSizeMin = 13f;
            _recHdrText.fontSizeMax = 19f;
            Stretch(_recHdrText.rectTransform, new Vector2(0.03f, 0.470f), new Vector2(0.97f, 0.520f));

            string[] recKeys =
            {
                "ui.hub.rec_0",
                "ui.hub.rec_1",
                "ui.hub.rec_2",
                "ui.hub.rec_3",
                "ui.hub.rec_4",
                "ui.hub.rec_5"
            };
            Color[] recAccents =
            {
                Palette.AccentEvoGold,
                Palette.UiText,
                Palette.AccentMikiri,
                Palette.AccentHeal,
                Palette.AccentAura,
                Palette.AccentXP
            };

            for (int i = 0; i < 6; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float xMin = 0.03f + col * 0.32f;
                float xMax = xMin + 0.30f;
                float yMax = 0.462f - row * 0.148f;
                float yMin = yMax - 0.132f;

                var statCard = CreatePanel($"RecordCard_{i}", rightBox.transform, new Vector2(xMin, yMin), new Vector2(xMax, yMax), Palette.UiPanelLight, true, false);
                var cap = CreateStyledText($"RecordCap_{i}", statCard.transform, L10n.Get(recKeys[i], ""), 14.5f, Palette.UiTextMuted, TextAlignmentOptions.Center);
                cap.characterSpacing = 1.0f;
                cap.enableAutoSizing = true;
                cap.fontSizeMin = 11f;
                cap.fontSizeMax = 14.5f;
                Stretch(cap.rectTransform, new Vector2(0.05f, 0.58f), new Vector2(0.95f, 0.92f));
                _recordCaptionTexts[i] = cap;

                var val = CreateStyledText($"RecordVal_{i}", statCard.transform, "0", 26f, recAccents[i], TextAlignmentOptions.Center);
                val.enableAutoSizing = true;
                val.fontSizeMin = 14f;
                val.fontSizeMax = 26f;
                Stretch(val.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.58f));
                _recordValueTexts[i] = val;
            }

            // Section 4: Primary Depart CTA + Options Button
            _departBtnBg = CreateUiButtonWithLabel(
                "DepartBtn",
                rightBox.transform,
                L10n.Format("ui.hub.depart_normal", "満月の森へ出発！ {0}", "(SPACE)"),
                new Vector2(0.03f, 0.035f),
                new Vector2(0.71f, 0.155f),
                Palette.RedHoodPrimary,
                Palette.UiText,
                25f,
                () =>
                {
                    if (!_isTransitioning) StartCoroutine(TransitionAndStartRun());
                },
                out _departBtnLabel);
            _departBtn = _departBtnBg.GetComponent<UnityEngine.UI.Button>();

            var hubOptBg = CreateUiButtonWithLabel(
                "HubOptionsBtn",
                rightBox.transform,
                L10n.Get("ui.hub.options_kb", "オプション設定"),
                new Vector2(0.73f, 0.035f),
                new Vector2(0.97f, 0.155f),
                Color.Lerp(Palette.UiPanelLight, Palette.AccentMikiri, 0.32f),
                Palette.UiText,
                21f,
                () => OpenOptionsModal(fromHub: true),
                out _hubOptionsLabel);
            _hubOptionsBtn = hubOptBg.GetComponent<UnityEngine.UI.Button>();

            // Explicit Gamepad Navigation across Lang, 3 Stages, 3 Modes, Depart, and Options
            SetExplicitNav(_hubLangBtn, _departBtn, _stageButtons[0], _stageButtons[2], _stageButtons[0]);

            SetExplicitNav(_stageButtons[0], _hubLangBtn, _diffButtons[0], _hubLangBtn, _stageButtons[1]);
            SetExplicitNav(_stageButtons[1], _hubLangBtn, _diffButtons[1], _stageButtons[0], _stageButtons[2]);
            SetExplicitNav(_stageButtons[2], _hubLangBtn, _diffButtons[2], _stageButtons[1], _hubLangBtn);

            SetExplicitNav(_diffButtons[0], _stageButtons[0], _departBtn, _diffButtons[2], _diffButtons[1]);
            SetExplicitNav(_diffButtons[1], _stageButtons[1], _departBtn, _diffButtons[0], _diffButtons[2]);
            SetExplicitNav(_diffButtons[2], _stageButtons[2], _hubOptionsBtn, _diffButtons[1], _diffButtons[0]);

            SetExplicitNav(_departBtn, _diffButtons[0], _stageButtons[0], _hubOptionsBtn, _hubOptionsBtn);
            SetExplicitNav(_hubOptionsBtn, _diffButtons[2], _stageButtons[2], _departBtn, _departBtn);
        }

        GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color, bool rounded, bool interactive = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Stretch(rt, anchorMin, anchorMax);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = rounded ? UiSpriteFactory.RoundedPanel() : UiSpriteFactory.Solid();
            img.type = rounded ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = color;
            img.raycastTarget = interactive;
            return go;
        }

        UnityEngine.UI.Image CreateBar(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color fillColor)
        {
            var bg = CreatePanel(name + "_Bg", parent, anchorMin, anchorMax, Palette.Shadow, false, false);
            var fillGo = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            fillGo.transform.SetParent(bg.transform, false);
            Stretch(fillGo.GetComponent<RectTransform>(), new Vector2(0.02f, 0.10f), new Vector2(0.98f, 0.90f));
            var img = fillGo.GetComponent<UnityEngine.UI.Image>();
            img.sprite = UiSpriteFactory.Solid();
            img.type = UnityEngine.UI.Image.Type.Filled;
            img.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            img.fillOrigin = 0;
            img.fillAmount = 1f;
            img.color = fillColor;
            img.raycastTarget = false;
            return img;
        }

        TextMeshProUGUI CreateStyledText(string name, Transform parent, string text, float fontSize, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 0.5f;
            tmp.color = color;
            tmp.alignment = align;
            tmp.outlineWidth = 0.18f;
            tmp.outlineColor = Palette.Outline;
            tmp.raycastTarget = false;
            return tmp;
        }

        UnityEngine.UI.Image CreateUiButton(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Color bgColor, System.Action onClick, float fontSize = 26f)
        {
            return CreateUiButtonWithLabel(name, parent, label, anchorMin, anchorMax, bgColor, Palette.UiText, fontSize, onClick, out _);
        }

        UnityEngine.UI.Image CreateUiButtonWithLabel(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Color bgColor, Color textColor, float fontSize, System.Action onClick, out TextMeshProUGUI labelOut)
        {
            var panel = CreatePanel(name, parent, anchorMin, anchorMax, bgColor, true, true);
            var img = panel.GetComponent<UnityEngine.UI.Image>();
            var btn = panel.AddComponent<UnityEngine.UI.Button>();
            btn.colors = MakeSelectableColors();
            btn.onClick.AddListener(() =>
            {
                if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
                onClick?.Invoke();
            });
            labelOut = CreateStyledText(name + "_Label", panel.transform, label, fontSize, textColor, TextAlignmentOptions.Center);
            labelOut.enableAutoSizing = true;
            labelOut.fontSizeMin = 14f;
            labelOut.fontSizeMax = fontSize;
            Stretch(labelOut.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
            return img;
        }

        void CreateVolumeSlider(Transform parent, string labelText, Vector2 anchorMin, Vector2 anchorMax, float initial, System.Action<float> onChanged)
        {
            var row = CreatePanel(labelText + "Row", parent, anchorMin, anchorMax, Palette.UiPanelLight, true, false);
            var lbl = CreateStyledText(labelText + "Lbl", row.transform, labelText, 22f, Palette.UiText, TextAlignmentOptions.Left);
            Stretch(lbl.rectTransform, new Vector2(0.05f, 0.1f), new Vector2(0.32f, 0.9f));

            var sliderGo = new GameObject(labelText + "Slider", typeof(RectTransform), typeof(UnityEngine.UI.Slider));
            sliderGo.transform.SetParent(row.transform, false);
            Stretch(sliderGo.GetComponent<RectTransform>(), new Vector2(0.35f, 0.25f), new Vector2(0.94f, 0.75f));

            CreatePanel("Bg", sliderGo.transform, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), Palette.Shadow, false, true);
            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            Stretch(fillArea.GetComponent<RectTransform>(), new Vector2(0f, 0.3f), new Vector2(1f, 0.7f));
            var fill = CreatePanel("Fill", fillArea.transform, Vector2.zero, Vector2.one, Palette.AccentXP, false, false);

            var handleArea = new GameObject("HandleArea", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            Stretch(handleArea.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            var handle = CreatePanel("Handle", handleArea.transform, new Vector2(0f, 0f), new Vector2(0.06f, 1f), Palette.UiText, true, true);

            var slider = sliderGo.GetComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = initial;
            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));
        }

        UnityEngine.UI.Image CreateVignetteImage(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            go.transform.SetAsFirstSibling(); // Draw behind HUD cards so text stays 100% readable!
            Stretch(go.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = UiSpriteFactory.VignetteOverlay();
            img.type = UnityEngine.UI.Image.Type.Simple;
            img.color = new Color(Palette.AccentDanger.r, Palette.AccentDanger.g, Palette.AccentDanger.b, 0f);
            img.raycastTarget = false;
            return img;
        }

        static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
