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

        private TextMeshProUGUI _titlePrompt;
        private TextMeshProUGUI _goalTimerText;
        private TextMeshProUGUI _levelText;
        private TextMeshProUGUI _hudRerollText;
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
        private TextMeshProUGUI _hubHeaderStatsText;
        private readonly UnityEngine.UI.Button[] _diffButtons = new UnityEngine.UI.Button[2];
        private readonly UnityEngine.UI.Image[] _diffCardBgs = new UnityEngine.UI.Image[2];
        private readonly UnityEngine.UI.Image[] _diffCardAccents = new UnityEngine.UI.Image[2];
        private readonly TextMeshProUGUI[] _diffCardTitles = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[] _diffCardBadges = new TextMeshProUGUI[2];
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
        private UnityEngine.UI.Button _pauseResumeBtn;
        private UnityEngine.UI.Button _pauseOptionsBtn;
        private UnityEngine.UI.Button _pauseHubBtn;
        private UnityEngine.UI.Button _pauseRestartBtn;

        // Options Modal
        private bool _optionsOpenedFromHub;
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
        private UnityEngine.UI.Button _optCloseBtn;
        private TextMeshProUGUI _optCloseLabel;

        // End Screen + Damage/DPS Breakdown (7 rows)
        private const int MaxBreakdownRows = 7;
        private TextMeshProUGUI _endHeadingText;
        private TextMeshProUGUI _endScoreText;
        private TextMeshProUGUI _endStatsText;
        private TextMeshProUGUI _endRankText;
        private TextMeshProUGUI _endEmptyDpsText;
        private readonly GameObject[] _dpsRowGroups = new GameObject[MaxBreakdownRows];
        private readonly TextMeshProUGUI[] _dpsRowNames = new TextMeshProUGUI[MaxBreakdownRows];
        private readonly UnityEngine.UI.Image[] _dpsRowFills = new UnityEngine.UI.Image[MaxBreakdownRows];
        private readonly TextMeshProUGUI[] _dpsRowValues = new TextMeshProUGUI[MaxBreakdownRows];
        private readonly List<DamageBreakdownRow> _breakdownCache = new List<DamageBreakdownRow>(18);
        private UnityEngine.UI.Button _endHubBtn;
        private UnityEngine.UI.Button _endRestartBtn;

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
            GameSettings.ApplyAll();

            var player = FindAnyObjectByType<RedHoodController>();
            if (player != null)
            {
                player.HpChanged += OnHpChanged;
            }

            RefreshVisibility(loop != null ? loop.State : RunState.Title);
            RefreshHubUI();
            RefreshHudRerollBadge();
            RefreshOptionsUI();
            RefreshPromptHints();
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

            if (Instance == this)
            {
                Instance = null;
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
                    ? "A / START ボタンで開始"
                    : "キー入力またはクリックで開始";
            }
            if (_hubOptionsLabel != null)
            {
                _hubOptionsLabel.text = _usingGamepad ? "オプション (X)" : "オプション設定";
            }
            if (_chestContinueLabel != null)
            {
                _chestContinueLabel.text = _usingGamepad ? "続ける (A / B)" : "続ける (SPACE / クリック)";
            }
            if (_optCloseLabel != null)
            {
                _optCloseLabel.text = _usingGamepad ? "閉じる (B)" : "閉じる (ESC)";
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

        public void RefreshHubUI()
        {
            var services = LiveServicesBootstrap.Instance;
            if (services == null || services.Progress == null) return;

            var p = services.Progress;
            p.EnsureDefaults();
            DifficultyMode selected = p.GetSelectedDifficulty();
            var selectedMeta = MetaProgressionDatabase.GetDifficulty(selected);

            if (_hubHeaderStatsText != null)
            {
                _hubHeaderStatsText.text = $"ハイスコア: {p.bestScore:N0}   ｜   クリア回数: {p.totalClears}回";
            }

            for (int i = 0; i < MetaProgressionDatabase.AllDifficulties.Length && i < 2; i++)
            {
                var d = MetaProgressionDatabase.AllDifficulties[i];
                bool unlocked = p.IsDifficultyUnlocked(d.Mode);
                bool active = selected == d.Mode;

                if (_diffCardTitles[i] != null)
                {
                    _diffCardTitles[i].text = $"[{i + 1}]  {d.Name}";
                    _diffCardTitles[i].color = unlocked ? Palette.UiText : Palette.UiTextMuted;
                }
                if (_diffCardBadges[i] != null)
                {
                    _diffCardBadges[i].text = active
                        ? "★ 選択中 ★"
                        : (unlocked ? "クリックで選択" : "通常モード1回クリアで解放");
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
                _hubDiffDetailText.text = $"{selectedMeta.Subtitle}\n{selectedMeta.RuleSummary}";
            }

            // 6 High-Score & Career Record Cards
            if (_recordValueTexts[0] != null) _recordValueTexts[0].text = $"{p.bestScore:N0}";
            if (_recordValueTexts[1] != null) _recordValueTexts[1].text = $"{p.bestKills:N0} 体";
            if (_recordValueTexts[2] != null) _recordValueTexts[2].text = $"{p.bestMikiri:N0} 回";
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
            if (_recordValueTexts[4] != null) _recordValueTexts[4].text = $"LV {p.bestLevel}";
            if (_recordValueTexts[5] != null) _recordValueTexts[5].text = $"{p.hardClears} 回 / 全{p.totalClears}回";

            if (_departBtnBg != null)
            {
                _departBtnBg.color = selected == DifficultyMode.CrimsonMoonHard
                    ? Palette.AccentDanger
                    : Palette.RedHoodPrimary;
            }
            if (_departBtnLabel != null)
            {
                string ctaHint = _usingGamepad ? "(A)" : "(SPACE)";
                _departBtnLabel.text = selected == DifficultyMode.CrimsonMoonHard
                    ? $"紅月ハードへ出撃！ {ctaHint}"
                    : $"満月の森へ出発！ {ctaHint}";
            }
        }

        void UpdateHudTimer(GameLoop loop)
        {
            float rem = Mathf.Max(0f, loop.TargetRunSeconds - loop.ElapsedSeconds);
            int min = Mathf.FloorToInt(rem / 60f);
            int sec = Mathf.FloorToInt(rem % 60f);
            bool hard = loop.ActiveDifficulty == DifficultyMode.CrimsonMoonHard;
            string prefix = hard ? "【紅月】 " : "";

            if (_goalTimerText != null)
            {
                _goalTimerText.text = loop.BossSpawned
                    ? $"{prefix}目標：大ボスを撃破せよ！"
                    : $"{prefix}生存目標 {min:00}:{sec:00}  ｜  大ボスを倒せ";
                _goalTimerText.color = hard ? Palette.AccentEvoGold : Palette.UiText;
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

            if (_optDisplayLabel != null) _optDisplayLabel.text = GameSettings.GetDisplayModeLabel();
            if (_optDisplayBg != null) _optDisplayBg.color = Color.Lerp(Palette.UiPanelLight, Palette.AccentMikiri, 0.25f);

            if (_optFpsLabel != null) _optFpsLabel.text = GameSettings.GetFpsCapLabel();
            if (_optFpsBg != null) _optFpsBg.color = Color.Lerp(Palette.UiPanelLight, Palette.AccentXP, 0.22f);

            SetToggleVisual(_optVsyncBg, _optVsyncLabel, GameSettings.VSyncEnabled, "ON", "OFF", Palette.AccentHeal);
            SetToggleVisual(_optVfxBg, _optVfxLabel, GameSettings.ReducedVfx, "控えめ（視認性重視）", "標準（迫力重視）", Palette.AccentHeal, Palette.AccentMikiri);
            SetToggleVisual(_optShakeBg, _optShakeLabel, GameSettings.ScreenShakeEnabled, "ON", "OFF", Palette.AccentHeal);
            SetToggleVisual(_optDmgNumsBg, _optDmgNumsLabel, GameSettings.ShowDamageNumbers, "表示", "非表示", Palette.AccentHeal);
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
            _hudRerollText.text = $"リロール残 {GameLoop.Instance.RerollsRemaining}";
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
                _statsText.text = $"撃破 {kills}   ｜   見切り {mikiri}";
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
            TriggerMilestoneBanner($"レベル {newLevel}！", Palette.AccentXP);
        }

        void OnAwakeningChanged(bool active)
        {
            if (active)
            {
                TriggerMilestoneBanner("戦闘民族覚醒！", Palette.AccentAura);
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
                    ? "最初の相棒を選べ！ 開幕武器選択 (1 / 2 / 3)"
                    : $"レベル {loop.Level}！ 強化を選択 (1 / 2 / 3)";
                _luHeaderText.color = opening ? Palette.AccentEvoGold : Palette.AccentXP;
            }
            if (_luSubHeaderText != null)
            {
                string rerollHint = _usingGamepad ? "[Y] ボタン" : "[R] キー";
                _luSubHeaderText.text = opening
                    ? $"選んだ武器でサバイバル開始！ 気に入らなければ {rerollHint} または下のボタンで引き直し可能"
                    : "LV5武器 ＋ 対応パッシブを揃えて宝箱を開けると超強力な進化武器が覚醒！";
            }

            for (int i = 0; i < 3; i++)
            {
                if (i < choices.Count)
                {
                    var opt = choices[i];
                    _choiceButtons[i].gameObject.SetActive(true);
                    if (_choiceCategories[i] != null)
                    {
                        string kindTag = opt.IsWeapon ? "武器" : "パッシブ";
                        string stateTag = opening ? "初期相棒" : (opt.IsOwned ? $"LV {opt.NextLevel} 強化" : "新規習得！");
                        _choiceCategories[i].text = $"【{kindTag}  ｜  {stateTag}】";
                        _choiceCategories[i].color = opt.IsOwned ? Palette.AccentXP : (opt.IsWeapon ? Palette.AccentEvoGold : Palette.AccentMikiri);
                    }
                    _choiceTitles[i].text = opening
                        ? $"[{i + 1}]  {opt.Title}"
                        : $"[{i + 1}]  {opt.Title} (LV {opt.NextLevel})";
                    _choiceDescs[i].text = opt.Subtitle;
                    _choiceSynergies[i].text = opt.SynergyHint;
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
                    ? $"{rrTag} 報酬を引き直す  （残り {rerolls} 回）"
                    : "引き直し回数なし  （残り 0 回）";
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
                TriggerMilestoneBanner("武器進化！", Palette.AccentEvoGold);
                if (FeelAndVfxManager.Instance != null)
                {
                    FeelAndVfxManager.Instance.TriggerImpactPostFx(0.42f, 0.45f, -3.2f, 0.28f);
                }
            }
            else if (reward.IsRelic)
            {
                TriggerMilestoneBanner("宝箱秘宝を獲得！", reward.Accent);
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

        async void ShowEndScreen(bool won)
        {
            var loop = GameLoop.Instance;
            bool hard = loop != null && loop.ActiveDifficulty == DifficultyMode.CrimsonMoonHard;
            int relics = AutoAttackController.ActiveInstance != null ? AutoAttackController.ActiveInstance.OwnedRelicCount : 0;

            if (_endHeadingText != null)
            {
                _endHeadingText.text = won
                    ? (hard ? "紅月ハード完全制覇！覇王討伐！" : "満月の森を制覇！大ボス撃破！")
                    : "森で力尽きた…";
                _endHeadingText.color = won ? Palette.AccentEvoGold : Palette.AccentDanger;
            }
            if (_endScoreText != null && loop != null)
            {
                string badge = loop.LastRunWasNewBestScore ? "   ★ NEW RECORD! ★" : "";
                _endScoreText.text = $"SCORE  {loop.LastRunScore:N0}{badge}";
                _endScoreText.color = loop.LastRunWasNewBestScore ? Palette.AccentEvoGold : Palette.AccentXP;
            }
            if (_endStatsText != null && loop != null)
            {
                int m = Mathf.FloorToInt(loop.ElapsedSeconds / 60f);
                int s = Mathf.FloorToInt(loop.ElapsedSeconds % 60f);
                string modeName = hard ? "紅月ハード (×1.5)" : "通常モード";
                float totalDmg = CombatDamageTracker.TotalRunDamage;
                _endStatsText.text =
                    $"難易度: {modeName}   ｜   時間: {m:00}:{s:00}   ｜   到達 LV {loop.Level}   ｜   総ダメージ: {totalDmg:N0}\n" +
                    $"撃破数: {loop.KillCount} 体   ｜   見切り成功: {loop.MikiriCount} 回   ｜   獲得秘宝: {relics} 個";
            }

            PopulateEndDamageBreakdown(loop);

            if (_endRankText != null) _endRankText.text = "戦績をセーブ中...";

            TriggerMilestoneBanner(won ? "勝利！" : "敗北…", won ? Palette.AccentXP : Palette.AccentDanger);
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
                    loop.ActiveDifficulty);

                var prog = LiveServicesBootstrap.Instance.Progress;
                if (_endRankText != null && prog != null)
                {
                    string unlockNote = (won && !hard && prog.totalClears == 1)
                        ? "【新解放：紅月ハード！】  ｜  "
                        : "";
                    _endRankText.text = $"{unlockNote}歴代ベスト: {prog.bestScore:N0}   ｜   最多撃破: {prog.bestKills}   ｜   {LiveServicesBootstrap.Instance.LastRankText}";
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
            var titleHeading = CreateStyledText("TitleText", titleScrim.transform, "修羅ずきん", 84f, Palette.RedHoodPrimary, TextAlignmentOptions.Center);
            titleHeading.characterSpacing = 6f;
            Stretch(titleHeading.rectTransform, new Vector2(0.05f, 0.36f), new Vector2(0.95f, 0.88f));
            var titleSub = CreateStyledText("TitleSub", titleScrim.transform, "LITTLE RED RAMPAGE", 30f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            titleSub.characterSpacing = 5f;
            Stretch(titleSub.rectTransform, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.36f));

            var promptScrim = CreatePanel("PromptScrim", _titlePanel.transform, new Vector2(0.22f, 0.14f), new Vector2(0.78f, 0.24f), new Color(Palette.UiPanel.r, Palette.UiPanel.g, Palette.UiPanel.b, 0.76f), true, false);
            _titlePrompt = CreateStyledText("PromptText", promptScrim.transform, "キー入力またはクリックで開始", 28f, Palette.UiText, TextAlignmentOptions.Center);
            _titlePrompt.characterSpacing = 2f;
            Stretch(_titlePrompt.rectTransform, Vector2.zero, Vector2.one);

            // 1b. Expedition Prep & High-Score Records Screen
            BuildHubPanel();

            // 2. Gameplay HUD
            _hudPanel = CreatePanel("HudPanel", transform, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0f), false, false);

            var goalBox = CreatePanel("GoalBox", _hudPanel.transform, new Vector2(0.29f, 0.905f), new Vector2(0.67f, 0.97f), Palette.UiPanel, true, false);
            _goalTimerText = CreateStyledText("GoalText", goalBox.transform, "生存目標 03:00  ｜  大ボスを倒せ", 23f, Palette.UiText, TextAlignmentOptions.Center);
            Stretch(_goalTimerText.rectTransform, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f));

            _bossBarGroup = CreatePanel("BossBarGroup", _hudPanel.transform, new Vector2(0.29f, 0.835f), new Vector2(0.67f, 0.895f), Palette.UiPanel, true, false);
            _bossBarFill = CreateBar("BossBarFill", _bossBarGroup.transform, new Vector2(0.02f, 0.15f), new Vector2(0.98f, 0.48f), Palette.AccentDanger);
            _bossNameText = CreateStyledText("BossName", _bossBarGroup.transform, "ボス", 20f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(_bossNameText.rectTransform, new Vector2(0.02f, 0.50f), new Vector2(0.98f, 0.96f));
            _bossBarGroup.SetActive(false);

            var leftCard = CreatePanel("StatusCard", _hudPanel.transform, new Vector2(0.02f, 0.79f), new Vector2(0.27f, 0.97f), Palette.UiPanel, true, false);
            _levelText = CreateStyledText("LevelText", leftCard.transform, "LV 1", 28f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(_levelText.rectTransform, new Vector2(0.06f, 0.72f), new Vector2(0.50f, 0.96f));

            _hudRerollText = CreateStyledText("HudRerollText", leftCard.transform, "リロール残 3", 16f, Palette.AccentMikiri, TextAlignmentOptions.Right);
            Stretch(_hudRerollText.rectTransform, new Vector2(0.48f, 0.72f), new Vector2(0.94f, 0.96f));

            var hpLabel = CreateStyledText("HpLabel", leftCard.transform, "HP", 18f, Palette.UiTextMuted, TextAlignmentOptions.Left);
            Stretch(hpLabel.rectTransform, new Vector2(0.06f, 0.50f), new Vector2(0.20f, 0.70f));
            _hpFill = CreateBar("HpFill", leftCard.transform, new Vector2(0.20f, 0.52f), new Vector2(0.94f, 0.68f), Palette.AccentHeal);

            var xpLabel = CreateStyledText("XpLabel", leftCard.transform, "XP", 18f, Palette.UiTextMuted, TextAlignmentOptions.Left);
            Stretch(xpLabel.rectTransform, new Vector2(0.06f, 0.29f), new Vector2(0.20f, 0.48f));
            _xpFill = CreateBar("XpFill", leftCard.transform, new Vector2(0.20f, 0.31f), new Vector2(0.94f, 0.46f), Palette.AccentXP);
            _xpFill.fillAmount = 0f;

            var spLabel = CreateStyledText("SpiritLabel", leftCard.transform, "闘気", 18f, Palette.UiTextMuted, TextAlignmentOptions.Left);
            Stretch(spLabel.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.20f, 0.27f));
            _spiritFill = CreateBar("SpiritFill", leftCard.transform, new Vector2(0.20f, 0.10f), new Vector2(0.94f, 0.25f), Palette.AccentMikiri);
            _spiritFill.fillAmount = 0f;

            var rightCard = CreatePanel("StatsCard", _hudPanel.transform, new Vector2(0.69f, 0.79f), new Vector2(0.98f, 0.97f), Palette.UiPanel, true, false);
            _statsText = CreateStyledText("StatsText", rightCard.transform, "撃破 0   ｜   見切り 0", 22f, Palette.UiText, TextAlignmentOptions.Right);
            Stretch(_statsText.rectTransform, new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.94f));

            _buildSummaryText = CreateStyledText("BuildSummaryText", rightCard.transform, "武器: 選択中", 16f, Palette.AccentXP, TextAlignmentOptions.Left);
            _buildSummaryText.enableAutoSizing = true;
            _buildSummaryText.fontSizeMin = 14f;
            _buildSummaryText.fontSizeMax = 16f;
            Stretch(_buildSummaryText.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.60f));

            // Milestone Banner
            _bannerText = CreateStyledText("MilestoneBanner", transform, "レベル 2！", 56f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(_bannerText.rectTransform, new Vector2(0.15f, 0.78f), new Vector2(0.85f, 0.89f));
            _bannerText.gameObject.SetActive(false);

            // 3. Level-Up & Opening Weapon 3-Choice Modal + Reroll (positioned cleanly below HUD cards at y <= 0.77)
            _levelUpPanel = CreatePanel("LevelUpPanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.76f), false, true);
            var luHeaderBox = CreatePanel("LuHeaderBox", _levelUpPanel.transform, new Vector2(0.14f, 0.65f), new Vector2(0.86f, 0.77f), Palette.UiPanel, true, false);
            _luHeaderText = CreateStyledText("LuHeader", luHeaderBox.transform, "レベルアップ！強化を選択 (1 / 2 / 3)", 31f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(_luHeaderText.rectTransform, new Vector2(0.04f, 0.44f), new Vector2(0.96f, 0.94f));
            _luSubHeaderText = CreateStyledText("LuSubHeader", luHeaderBox.transform, "LV5武器 ＋ 対応パッシブを揃えて宝箱を開けると超強力な進化武器が覚醒！", 16f, Palette.UiTextMuted, TextAlignmentOptions.Center);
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

                var cCat = CreateStyledText($"ChoiceCategory_{i}", card.transform, "【武器】", 15f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
                Stretch(cCat.rectTransform, new Vector2(0.06f, 0.77f), new Vector2(0.94f, 0.87f));
                _choiceCategories[i] = cCat;

                var cTitle = CreateStyledText($"ChoiceTitle_{i}", card.transform, "強化", 22f, Palette.UiText, TextAlignmentOptions.Center);
                cTitle.enableAutoSizing = true;
                cTitle.fontSizeMin = 15f;
                cTitle.fontSizeMax = 22f;
                Stretch(cTitle.rectTransform, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.76f));
                _choiceTitles[i] = cTitle;

                var descBox = CreatePanel($"ChoiceDescBox_{i}", card.transform, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.53f), Palette.UiPanel, true, false);
                var cDesc = CreateStyledText($"ChoiceDesc_{i}", descBox.transform, "説明", 18f, Palette.UiText, TextAlignmentOptions.Center);
                cDesc.enableAutoSizing = true;
                cDesc.fontSizeMin = 14f;
                cDesc.fontSizeMax = 18f;
                Stretch(cDesc.rectTransform, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.90f));
                _choiceDescs[i] = cDesc;

                var cSyn = CreateStyledText($"ChoiceSynergy_{i}", card.transform, "進化", 15.5f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
                cSyn.enableAutoSizing = true;
                cSyn.fontSizeMin = 14f;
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
            _rerollBtnLabel = CreateStyledText("RerollBtn_Label", rerollGo.transform, "[R] 報酬を引き直す  （残り 3 回）", 21f, Palette.UiText, TextAlignmentOptions.Center);
            Stretch(_rerollBtnLabel.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.82f));

            // 3b. Granny's Chest / Evolution / Exclusive Relic Modal
            _chestPanel = CreatePanel("ChestPanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.80f), false, true);
            var chestTrim = CreatePanel("ChestTrim", _chestPanel.transform, new Vector2(0.22f, 0.17f), new Vector2(0.78f, 0.76f), Palette.AccentEvoGold, true, false);
            _chestTrimImage = chestTrim.GetComponent<UnityEngine.UI.Image>();
            var chestBgCol = new Color(Palette.UiPanel.r, Palette.UiPanel.g, Palette.UiPanel.b, 1f);
            var chestBox = CreatePanel("ChestBox", chestTrim.transform, new Vector2(0.014f, 0.020f), new Vector2(0.986f, 0.980f), chestBgCol, true, false);

            _chestHeadingText = CreateStyledText("ChestHeading", chestBox.transform, "武器進化！", 36f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            Stretch(_chestHeadingText.rectTransform, new Vector2(0.06f, 0.76f), new Vector2(0.94f, 0.94f));

            _chestRecipeText = CreateStyledText("ChestRecipe", chestBox.transform, "百裂パンチラッシュ ＋ 連撃の心得", 21f, Palette.UiTextMuted, TextAlignmentOptions.Center);
            Stretch(_chestRecipeText.rectTransform, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.75f));

            _chestTitleText = CreateStyledText("ChestTitle", chestBox.transform, "流星・千烈拳", 42f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            Stretch(_chestTitleText.rectTransform, new Vector2(0.06f, 0.42f), new Vector2(0.94f, 0.61f));

            _chestDescText = CreateStyledText("ChestDesc", chestBox.transform, "進化効果の説明", 22f, Palette.UiText, TextAlignmentOptions.Center);
            _chestDescText.enableAutoSizing = true;
            _chestDescText.fontSizeMin = 16f;
            _chestDescText.fontSizeMax = 22f;
            Stretch(_chestDescText.rectTransform, new Vector2(0.07f, 0.23f), new Vector2(0.93f, 0.41f));

            CreateUiButton("ChestContinueBtn", chestBox.transform, "続ける (SPACE / クリック)", new Vector2(0.22f, 0.06f), new Vector2(0.78f, 0.20f), Palette.RedHoodPrimary, CloseChestModal);
            _chestContinueBtn = chestBox.transform.Find("ChestContinueBtn")?.GetComponent<UnityEngine.UI.Button>();
            _chestContinueLabel = chestBox.transform.Find("ChestContinueBtn/ChestContinueBtn_Label")?.GetComponent<TextMeshProUGUI>();
            if (_chestContinueBtn != null)
            {
                SetExplicitNav(_chestContinueBtn, null, null, null, null);
            }

            // 4. Pause Panel (clean 4-button vertical menu delegating settings to Options modal)
            _pausePanel = CreatePanel("PausePanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.74f), false, true);
            var pauseBox = CreatePanel("PauseBox", _pausePanel.transform, new Vector2(0.31f, 0.14f), new Vector2(0.69f, 0.86f), Palette.UiPanel, true, false);
            var pauseTitle = CreateStyledText("PauseTitle", pauseBox.transform, "一時停止", 42f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(pauseTitle.rectTransform, new Vector2(0.1f, 0.82f), new Vector2(0.9f, 0.96f));

            CreateUiButton("ResumeBtn", pauseBox.transform, "ゲーム再開", new Vector2(0.14f, 0.62f), new Vector2(0.86f, 0.76f), Color.Lerp(Palette.UiPanelLight, Palette.AccentHeal, 0.36f), () => GameLoop.Instance?.TogglePause());
            CreateUiButton("PauseOptionsBtn", pauseBox.transform, "オプション設定", new Vector2(0.14f, 0.44f), new Vector2(0.86f, 0.58f), Color.Lerp(Palette.UiPanelLight, Palette.AccentMikiri, 0.32f), () => OpenOptionsModal(fromHub: false));
            CreateUiButton("PauseHubBtn", pauseBox.transform, "出撃準備・戦績へ", new Vector2(0.14f, 0.26f), new Vector2(0.86f, 0.40f), Color.Lerp(Palette.UiPanelLight, Palette.AccentChest, 0.36f), () => GameLoop.Instance?.ReturnToHub());
            CreateUiButton("RestartBtn", pauseBox.transform, "最初からやり直す", new Vector2(0.14f, 0.08f), new Vector2(0.86f, 0.22f), Palette.RedHoodPrimary, () => GameLoop.Instance?.PlayAgainImmediate());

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
            _endHeadingText = CreateStyledText("EndHeading", endBox.transform, "勝利！", 38f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            Stretch(_endHeadingText.rectTransform, new Vector2(0.04f, 0.86f), new Vector2(0.96f, 0.97f));

            var scoreStrip = CreatePanel("EndScoreStrip", endBox.transform, new Vector2(0.04f, 0.74f), new Vector2(0.96f, 0.85f), Palette.UiPanelLight, true, false);
            _endScoreText = CreateStyledText("EndScore", scoreStrip.transform, "SCORE  0", 34f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            Stretch(_endScoreText.rectTransform, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f));

            _endStatsText = CreateStyledText("EndStats", endBox.transform, "リザルト", 20f, Palette.UiText, TextAlignmentOptions.Center);
            Stretch(_endStatsText.rectTransform, new Vector2(0.04f, 0.61f), new Vector2(0.96f, 0.73f));

            // Damage & DPS Breakdown Container
            var dpsBox = CreatePanel("EndDpsBox", endBox.transform, new Vector2(0.04f, 0.235f), new Vector2(0.96f, 0.595f), Palette.UiPanelLight, true, false);
            var dpsTitle = CreateStyledText("EndDpsTitle", dpsBox.transform, "武器・スキル別 ダメージ ＆ DPS 内訳", 19f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(dpsTitle.rectTransform, new Vector2(0.025f, 0.865f), new Vector2(0.975f, 0.975f));

            _endEmptyDpsText = CreateStyledText("EndDpsEmpty", dpsBox.transform, "ダメージ記録なし", 20f, Palette.UiTextMuted, TextAlignmentOptions.Center);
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

            _endRankText = CreateStyledText("EndRank", endBox.transform, "セーブ中...", 18f, Palette.AccentMikiri, TextAlignmentOptions.Center);
            Stretch(_endRankText.rectTransform, new Vector2(0.04f, 0.155f), new Vector2(0.96f, 0.225f));

            CreateUiButton("EndHubBtn", endBox.transform, "出撃準備・戦績へ", new Vector2(0.04f, 0.04f), new Vector2(0.48f, 0.14f), Palette.AccentChest, () => GameLoop.Instance?.ReturnToHub());
            CreateUiButton("EndRestartBtn", endBox.transform, "もう一度遊ぶ", new Vector2(0.52f, 0.04f), new Vector2(0.96f, 0.14f), Palette.RedHoodPrimary, () => GameLoop.Instance?.PlayAgainImmediate());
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

            var title = CreateStyledText("OptionsTitle", box.transform, "オプション設定", 38f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(title.rectTransform, new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.97f));

            // Left column: Audio
            var audioHdr = CreateStyledText("AudioHdr", box.transform, "サウンド設定", 23f, Palette.AccentMikiri, TextAlignmentOptions.Left);
            Stretch(audioHdr.rectTransform, new Vector2(0.04f, 0.76f), new Vector2(0.47f, 0.83f));

            _optMasterSlider = CreateLabeledVolumeSlider(box.transform, "マスター音量", new Vector2(0.04f, 0.62f), new Vector2(0.47f, 0.74f), GameSettings.MasterVolume, v => GameSettings.SetMasterVolume(v), out _optMasterValText);
            _optBgmSlider = CreateLabeledVolumeSlider(box.transform, "BGM音量", new Vector2(0.04f, 0.46f), new Vector2(0.47f, 0.58f), GameSettings.MusicVolume, v => GameSettings.SetMusicVolume(v), out _optBgmValText);
            _optSfxSlider = CreateLabeledVolumeSlider(box.transform, "SE音量", new Vector2(0.04f, 0.30f), new Vector2(0.47f, 0.42f), GameSettings.SfxVolume, v => GameSettings.SetSfxVolume(v), out _optSfxValText);

            var audioHint = CreateStyledText("AudioHint", box.transform, "スライダー選択中は左右キー／十字キーで音量調整", 15f, Palette.UiTextMuted, TextAlignmentOptions.Left);
            Stretch(audioHint.rectTransform, new Vector2(0.04f, 0.19f), new Vector2(0.47f, 0.27f));

            // Right column: Display & Comfort
            var gfxHdr = CreateStyledText("GfxHdr", box.transform, "映像・快適性設定", 23f, Palette.AccentEvoGold, TextAlignmentOptions.Left);
            Stretch(gfxHdr.rectTransform, new Vector2(0.53f, 0.76f), new Vector2(0.96f, 0.83f));

            _optDisplayBg = CreateOptionToggleRow(box.transform, "DisplayRow", "表示モード", new Vector2(0.53f, 0.65f), new Vector2(0.96f, 0.74f), () => GameSettings.CycleDisplayMode(), out _optDisplayBtn, out _optDisplayLabel);
            _optFpsBg = CreateOptionToggleRow(box.transform, "FpsRow", "FPS上限", new Vector2(0.53f, 0.55f), new Vector2(0.96f, 0.64f), () => GameSettings.CycleFpsCap(), out _optFpsBtn, out _optFpsLabel);
            _optVsyncBg = CreateOptionToggleRow(box.transform, "VsyncRow", "垂直同期 (VSync)", new Vector2(0.53f, 0.45f), new Vector2(0.96f, 0.54f), () => GameSettings.ToggleVSync(), out _optVsyncBtn, out _optVsyncLabel);
            _optVfxBg = CreateOptionToggleRow(box.transform, "VfxRow", "エフェクト密度", new Vector2(0.53f, 0.35f), new Vector2(0.96f, 0.44f), () => GameSettings.ToggleReducedVfx(), out _optVfxBtn, out _optVfxLabel);
            _optShakeBg = CreateOptionToggleRow(box.transform, "ShakeRow", "画面揺れ演出", new Vector2(0.53f, 0.25f), new Vector2(0.96f, 0.34f), () => GameSettings.ToggleScreenShake(), out _optShakeBtn, out _optShakeLabel);
            _optDmgNumsBg = CreateOptionToggleRow(box.transform, "DmgNumsRow", "ダメージ数値", new Vector2(0.53f, 0.15f), new Vector2(0.96f, 0.24f), () => GameSettings.ToggleShowDamageNumbers(), out _optDmgNumsBtn, out _optDmgNumsLabel);

            // Bottom actions
            CreateUiButton("OptResetBtn", box.transform, "初期設定に戻す", new Vector2(0.04f, 0.04f), new Vector2(0.36f, 0.125f), Palette.AccentChest, () => GameSettings.ResetDefaults(), 22f);
            CreateUiButton("OptCloseBtn", box.transform, "閉じる (ESC)", new Vector2(0.60f, 0.04f), new Vector2(0.96f, 0.125f), Palette.RedHoodPrimary, CloseOptionsModal, 24f);
            _optResetBtn = box.transform.Find("OptResetBtn")?.GetComponent<UnityEngine.UI.Button>();
            _optCloseBtn = box.transform.Find("OptCloseBtn")?.GetComponent<UnityEngine.UI.Button>();
            _optCloseLabel = box.transform.Find("OptCloseBtn/OptCloseBtn_Label")?.GetComponent<TextMeshProUGUI>();

            // Explicit Gamepad Navigation:
            // Sliders use ONLY Up/Down so Left/Right adjusts value cleanly without jumping away!
            SetExplicitNav(_optMasterSlider, _optResetBtn, _optBgmSlider, null, null);
            SetExplicitNav(_optBgmSlider, _optMasterSlider, _optSfxSlider, null, null);
            SetExplicitNav(_optSfxSlider, _optBgmSlider, _optResetBtn, null, null);

            SetExplicitNav(_optDisplayBtn, _optCloseBtn, _optFpsBtn, _optMasterSlider, _optMasterSlider);
            SetExplicitNav(_optFpsBtn, _optDisplayBtn, _optVsyncBtn, _optBgmSlider, _optBgmSlider);
            SetExplicitNav(_optVsyncBtn, _optFpsBtn, _optVfxBtn, _optBgmSlider, _optBgmSlider);
            SetExplicitNav(_optVfxBtn, _optVsyncBtn, _optShakeBtn, _optSfxSlider, _optSfxSlider);
            SetExplicitNav(_optShakeBtn, _optVfxBtn, _optDmgNumsBtn, _optSfxSlider, _optSfxSlider);
            SetExplicitNav(_optDmgNumsBtn, _optShakeBtn, _optCloseBtn, _optSfxSlider, _optSfxSlider);

            SetExplicitNav(_optResetBtn, _optSfxSlider, _optMasterSlider, _optCloseBtn, _optCloseBtn);
            SetExplicitNav(_optCloseBtn, _optDmgNumsBtn, _optDisplayBtn, _optResetBtn, _optResetBtn);

            _optionsPanel.SetActive(false);
        }

        UnityEngine.UI.Image CreateOptionToggleRow(Transform parent, string rowName, string caption, Vector2 anchorMin, Vector2 anchorMax, System.Action onClick, out UnityEngine.UI.Button btnOut, out TextMeshProUGUI labelOut)
        {
            var row = CreatePanel(rowName, parent, anchorMin, anchorMax, Palette.UiPanelLight, true, false);
            var lbl = CreateStyledText(rowName + "_Cap", row.transform, caption, 18f, Palette.UiText, TextAlignmentOptions.Left);
            Stretch(lbl.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.46f, 0.92f));
            var bg = CreateUiButtonWithLabel(rowName + "_Btn", row.transform, "", new Vector2(0.48f, 0.12f), new Vector2(0.97f, 0.88f), Palette.UiPanel, Palette.UiText, 16.5f, onClick, out labelOut);
            btnOut = bg.GetComponent<UnityEngine.UI.Button>();
            return bg;
        }

        UnityEngine.UI.Slider CreateLabeledVolumeSlider(Transform parent, string labelText, Vector2 anchorMin, Vector2 anchorMax, float initial, System.Action<float> onChanged, out TextMeshProUGUI valueTextOut)
        {
            var row = CreatePanel(labelText + "Row", parent, anchorMin, anchorMax, Palette.UiPanelLight, true, false);
            var lbl = CreateStyledText(labelText + "Lbl", row.transform, labelText, 19f, Palette.UiText, TextAlignmentOptions.Left);
            Stretch(lbl.rectTransform, new Vector2(0.04f, 0.56f), new Vector2(0.68f, 0.94f));

            valueTextOut = CreateStyledText(labelText + "Val", row.transform, $"{Mathf.RoundToInt(initial * 100f)}%", 19f, Palette.AccentXP, TextAlignmentOptions.Right);
            Stretch(valueTextOut.rectTransform, new Vector2(0.70f, 0.56f), new Vector2(0.96f, 0.94f));

            var sliderGo = new GameObject(labelText + "Slider", typeof(RectTransform), typeof(UnityEngine.UI.Slider));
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

            // Top-left header framing the 3D protagonist showcase
            var leftTop = CreatePanel("HubLeftTop", _hubPanel.transform, new Vector2(0.02f, 0.84f), new Vector2(0.38f, 0.96f), Palette.UiPanel, true, false);
            var hubTitle = CreateStyledText("HubTitle", leftTop.transform, "出撃準備", 28f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(hubTitle.rectTransform, new Vector2(0.06f, 0.50f), new Vector2(0.94f, 0.94f));
            _hubHeaderStatsText = CreateStyledText("HubHeaderStats", leftTop.transform, "ハイスコア: 0   ｜   クリア回数: 0回", 19f, Palette.UiText, TextAlignmentOptions.Left);
            Stretch(_hubHeaderStatsText.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.48f));

            // Bottom-left compact arrow-only 3D model rotation controls
            var leftBot = CreatePanel("HubLeftBot", _hubPanel.transform, new Vector2(0.08f, 0.04f), new Vector2(0.32f, 0.115f), Palette.UiPanel, true, false);
            CreateUiButton("TurnLeftBtn", leftBot.transform, "←", new Vector2(0.05f, 0.12f), new Vector2(0.47f, 0.88f), Palette.UiPanelLight, () => FindAnyObjectByType<RedHoodAnimator>()?.RotateHubPreview(-45f), 28f);
            CreateUiButton("TurnRightBtn", leftBot.transform, "→", new Vector2(0.53f, 0.12f), new Vector2(0.95f, 0.88f), Palette.UiPanelLight, () => FindAnyObjectByType<RedHoodAnimator>()?.RotateHubPreview(45f), 28f);

            // Right Expedition Prep & Trophy Panel
            var rightBox = CreatePanel("HubRightPanel", _hubPanel.transform, new Vector2(0.41f, 0.04f), new Vector2(0.98f, 0.96f), Palette.UiPanel, true, false);

            // Section 1: Difficulty Mode Selection
            var diffHdr = CreateStyledText("DiffHdr", rightBox.transform, "難易度モード選択  （1 / 2 キーで切替）", 22f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(diffHdr.rectTransform, new Vector2(0.03f, 0.90f), new Vector2(0.97f, 0.965f));

            for (int i = 0; i < 2; i++)
            {
                DifficultyMode modeCopy = (DifficultyMode)i;
                float xMin = i == 0 ? 0.03f : 0.51f;
                float xMax = i == 0 ? 0.49f : 0.97f;
                var cardGo = CreatePanel($"DiffCard_{i}", rightBox.transform, new Vector2(xMin, 0.72f), new Vector2(xMax, 0.89f), Palette.UiPanelLight, true, true);
                _diffCardBgs[i] = cardGo.GetComponent<UnityEngine.UI.Image>();
                var btn = cardGo.AddComponent<UnityEngine.UI.Button>();
                btn.colors = MakeSelectableColors();
                btn.onClick.AddListener(() => SelectDifficultyMode(modeCopy));
                _diffButtons[i] = btn;

                _diffCardAccents[i] = CreatePanel($"DiffAccent_{i}", cardGo.transform, new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.94f), Palette.RedHoodPrimary, false, false).GetComponent<UnityEngine.UI.Image>();

                var title = CreateStyledText($"DiffTitle_{i}", cardGo.transform, $"[{i + 1}] モード", 21f, Palette.UiText, TextAlignmentOptions.Center);
                title.enableAutoSizing = true;
                title.fontSizeMin = 15f;
                title.fontSizeMax = 21f;
                Stretch(title.rectTransform, new Vector2(0.05f, 0.44f), new Vector2(0.95f, 0.82f));
                _diffCardTitles[i] = title;

                var badge = CreateStyledText($"DiffBadge_{i}", cardGo.transform, "選択中", 16f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
                Stretch(badge.rectTransform, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.42f));
                _diffCardBadges[i] = badge;
            }

            var diffDetailBox = CreatePanel("DiffDetailBox", rightBox.transform, new Vector2(0.03f, 0.59f), new Vector2(0.97f, 0.70f), Palette.UiPanelLight, true, false);
            _hubDiffDetailText = CreateStyledText("DiffDetailText", diffDetailBox.transform, "", 16f, Palette.UiText, TextAlignmentOptions.Center);
            _hubDiffDetailText.enableAutoSizing = true;
            _hubDiffDetailText.fontSizeMin = 14f;
            _hubDiffDetailText.fontSizeMax = 16f;
            Stretch(_hubDiffDetailText.rectTransform, new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.92f));

            // Section 2: Career High-Score & Records (3x2 Grid)
            var recHdr = CreateStyledText("RecHdr", rightBox.transform, "歴代ハイスコア・討伐戦績", 22f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(recHdr.rectTransform, new Vector2(0.03f, 0.50f), new Vector2(0.97f, 0.565f));

            string[] recLabels =
            {
                "ベストスコア",
                "最多撃破数",
                "最多見切り成功",
                "最速クリアタイム",
                "最高到達レベル",
                "紅月ハード制覇"
            };
            Color[] recAccents =
            {
                Palette.AccentEvoGold,
                Palette.UiText,
                Palette.AccentMikiri,
                Palette.AccentHeal,
                Palette.AccentXP,
                Palette.AccentAura
            };

            for (int i = 0; i < 6; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float xMin = 0.03f + col * 0.32f;
                float xMax = xMin + 0.30f;
                float yMax = 0.485f - row * 0.155f;
                float yMin = yMax - 0.135f;

                var statCard = CreatePanel($"RecordCard_{i}", rightBox.transform, new Vector2(xMin, yMin), new Vector2(xMax, yMax), Palette.UiPanelLight, true, false);
                var cap = CreateStyledText($"RecordCap_{i}", statCard.transform, recLabels[i], 15f, Palette.UiTextMuted, TextAlignmentOptions.Center);
                cap.characterSpacing = 1.5f;
                Stretch(cap.rectTransform, new Vector2(0.05f, 0.58f), new Vector2(0.95f, 0.92f));

                var val = CreateStyledText($"RecordVal_{i}", statCard.transform, "0", 28f, recAccents[i], TextAlignmentOptions.Center);
                val.enableAutoSizing = true;
                val.fontSizeMin = 16f;
                val.fontSizeMax = 28f;
                Stretch(val.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.58f));
                _recordValueTexts[i] = val;
            }

            // Section 3: Primary Depart CTA + Options Button
            _departBtnBg = CreateUiButtonWithLabel(
                "DepartBtn",
                rightBox.transform,
                "満月の森へ出発！ (SPACE)",
                new Vector2(0.03f, 0.04f),
                new Vector2(0.71f, 0.155f),
                Palette.RedHoodPrimary,
                Palette.UiText,
                26f,
                () =>
                {
                    if (!_isTransitioning) StartCoroutine(TransitionAndStartRun());
                },
                out _departBtnLabel);
            _departBtn = _departBtnBg.GetComponent<UnityEngine.UI.Button>();

            var hubOptBg = CreateUiButtonWithLabel(
                "HubOptionsBtn",
                rightBox.transform,
                "オプション設定",
                new Vector2(0.73f, 0.04f),
                new Vector2(0.97f, 0.155f),
                Color.Lerp(Palette.UiPanelLight, Palette.AccentMikiri, 0.32f),
                Palette.UiText,
                21f,
                () => OpenOptionsModal(fromHub: true),
                out _hubOptionsLabel);
            _hubOptionsBtn = hubOptBg.GetComponent<UnityEngine.UI.Button>();

            SetExplicitNav(_diffButtons[0], _departBtn, _departBtn, _diffButtons[1], _diffButtons[1]);
            SetExplicitNav(_diffButtons[1], _hubOptionsBtn, _hubOptionsBtn, _diffButtons[0], _diffButtons[0]);
            SetExplicitNav(_departBtn, _diffButtons[0], _diffButtons[0], _hubOptionsBtn, _hubOptionsBtn);
            SetExplicitNav(_hubOptionsBtn, _diffButtons[1], _diffButtons[1], _departBtn, _departBtn);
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
