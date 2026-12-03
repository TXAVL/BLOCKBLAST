using System;
using System.Collections;
using BlockBlast.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBlast.Unity
{
    public sealed class GameHudView : MonoBehaviour
    {
        private Text _bestText;
        private Text _scoreText;
        private Text _subtitleText;
        private float _shownScore;
        private int _targetScore;

        private GameObject _homePanel;
        private Text _homeAdventureLabel;
        private int _unlockedLevel = 1;
        private Text _gameOverTitleText;
        private Text _comboBannerText;

        private Text _rerollBtnLabel;
        private Text _bombBtnLabel;
        private Text _laserBtnLabel;
        private Text _shopCoinBtnLabel;

        private RectTransform _calloutRoot;
        private Text _calloutHeadlineText;
        private Text _calloutSubText;
        private Coroutine _calloutRoutine;
        private Coroutine _comboRoutine;

        private GameObject _gameOverPanel;
        private Text _gameOverScoreText;
        private Text _gameOverBestText;
        private GameObject _reviveButtonObj;

        private GameObject _victoryPanel;
        private Text _victoryTitleText;
        private Text _victoryDetailText;
        private Text _nextLevelButtonLabel;

        private GameObject _levelSelectPanel;
        private Button[] _levelButtons;
        private Image[] _levelButtonImages;
        private Text[] _levelButtonLabels;

        private GameObject _settingsPanel;
        private Text _sfxValueLabel;
        private Text _musicValueLabel;
        private Text _voiceValueLabel;
        private Text _hapticsValueLabel;
        private Text _shakeValueLabel;
        private Text _themeValueLabel;
        private Text _resetButtonLabel;
        private Text _adMobStatusLabel;
        private bool _resetArmed;

        private GameObject _shopPanel;
        private Text _shopBalanceText;
        private Text _shopRerollOwnedText;
        private Text _shopBombOwnedText;
        private Text _shopLaserOwnedText;

        private GameObject _rewardToastPanel;
        private Image _rewardToastAccentBar;
        private Image _rewardToastIcon;
        private Text _rewardToastTitle;
        private Text _rewardToastDetail;
        private Coroutine _rewardToastRoutine;
        private ProceduralSpriteFactory _sprites;

        public bool IsModalOpen =>
            (_levelSelectPanel != null && _levelSelectPanel.activeSelf) ||
            (_settingsPanel != null && _settingsPanel.activeSelf) ||
            (_shopPanel != null && _shopPanel.activeSelf) ||
            (_gameOverPanel != null && _gameOverPanel.activeSelf) ||
            (_victoryPanel != null && _victoryPanel.activeSelf);

        public bool IsHomeOpen => _homePanel != null && _homePanel.activeSelf;

        public void ShowHome()
        {
            if (_homePanel != null) _homePanel.SetActive(true);
        }

        public void Initialize(
            RectTransform topBarParent,
            RectTransform powerUpBarParent,
            RectTransform overlayParent,
            ProceduralSpriteFactory sprites,
            Font font,
            Action onRestartClicked,
            Action onReviveClicked,
            Action onSelectClassicClicked,
            Action<int> onSelectLevelClicked,
            Action onNextLevelClicked,
            Action<PowerUpType> onUsePowerUpClicked,
            Action<PowerUpType> onBuyPowerUpCoinsClicked,
            Action<PowerUpType> onWatchAdForPowerUpClicked,
            Action onWatchAdForCoinsClicked,
            Action onSettingsChanged,
            Action onResetProgressConfirmed,
            Action onUiClick)
        {
            _sprites = sprites;

            BuildTopBar(
                topBarParent,
                sprites,
                font,
                () => { onUiClick?.Invoke(); onRestartClicked?.Invoke(); },
                () => { onUiClick?.Invoke(); ShowHome(); },
                () => { onUiClick?.Invoke(); OpenSettings(); });

            BuildPowerUpBar(
                powerUpBarParent,
                sprites,
                font,
                type => { onUiClick?.Invoke(); onUsePowerUpClicked?.Invoke(type); },
                () => { onUiClick?.Invoke(); OpenShop(); });

            BuildCenterCallout(overlayParent, font);

            BuildGameOverOverlay(
                overlayParent,
                sprites,
                font,
                () => { onUiClick?.Invoke(); onRestartClicked?.Invoke(); },
                () => { onUiClick?.Invoke(); onReviveClicked?.Invoke(); },
                () => { onUiClick?.Invoke(); SetLevelSelectVisible(true); });

            BuildVictoryOverlay(
                overlayParent,
                sprites,
                font,
                () => { onUiClick?.Invoke(); onNextLevelClicked?.Invoke(); },
                () => { onUiClick?.Invoke(); SetLevelSelectVisible(true); });

            // Built before the other modals so they all render above the home screen
            BuildHomeOverlay(
                overlayParent,
                sprites,
                font,
                () => { onUiClick?.Invoke(); _homePanel.SetActive(false); onSelectLevelClicked?.Invoke(_unlockedLevel); },
                () => { onUiClick?.Invoke(); _homePanel.SetActive(false); onSelectClassicClicked?.Invoke(); },
                () => { onUiClick?.Invoke(); SetLevelSelectVisible(true); },
                () => { onUiClick?.Invoke(); OpenSettings(); });

            BuildLevelSelectOverlay(
                overlayParent,
                sprites,
                font,
                () => { onUiClick?.Invoke(); _homePanel.SetActive(false); onSelectClassicClicked?.Invoke(); },
                lv => { onUiClick?.Invoke(); _homePanel.SetActive(false); onSelectLevelClicked?.Invoke(lv); },
                onUiClick);

            BuildSettingsOverlay(
                overlayParent,
                sprites,
                font,
                onSettingsChanged,
                onResetProgressConfirmed,
                onUiClick);

            BuildShopOverlay(
                overlayParent,
                sprites,
                font,
                type => { onUiClick?.Invoke(); onBuyPowerUpCoinsClicked?.Invoke(type); },
                type => { onUiClick?.Invoke(); onWatchAdForPowerUpClicked?.Invoke(type); },
                () => { onUiClick?.Invoke(); onWatchAdForCoinsClicked?.Invoke(); },
                onUiClick);

            // Rendered last so Reward Claimed / Ad Notice popup always appears ABOVE Shop & Game Over modals
            BuildRewardToastPopup(overlayParent, sprites, font, onUiClick);
        }

        public void UpdateClassicHud(int score, int bestScore, int combo)
        {
            SetScores(score, bestScore);
            _subtitleText.text = combo > 0 ? "COMBO x" + combo : string.Empty;
            _subtitleText.color = BlockPalette.AccentGold;
        }

        public void UpdateAdventureHud(LevelDefinition level, int currentProgress, int score, int bestScore)
        {
            SetScores(score, bestScore);
            _subtitleText.text = "LV." + level.LevelNumber + " " + level.Title.ToUpperInvariant()
                + "   " + FormatGoalProgress(level.GoalType, currentProgress, level.TargetValue);
            _subtitleText.color = BlockPalette.TextPrimary;
        }

        private void SetScores(int score, int bestScore)
        {
            _bestText.text = bestScore.ToString();
            _targetScore = score;
            if (score <= _shownScore)
            {
                _shownScore = score;
                _scoreText.text = score.ToString();
            }
        }

        // Roll the big score up toward its target instead of jumping
        private void Update()
        {
            if (_scoreText == null || _shownScore >= _targetScore) return;

            float speed = Mathf.Max(60f, (_targetScore - _shownScore) * 6f);
            _shownScore = Mathf.MoveTowards(_shownScore, _targetScore, speed * Time.unscaledDeltaTime);
            _scoreText.text = Mathf.FloorToInt(_shownScore).ToString();
        }

        public void UpdateInventoryAndCoins(int coins, int rerolls, int bombs, int lasers)
        {
            if (_rerollBtnLabel != null) _rerollBtnLabel.text = rerolls > 0 ? "x" + rerolls : "+";
            if (_bombBtnLabel != null) _bombBtnLabel.text = bombs > 0 ? "x" + bombs : "+";
            if (_laserBtnLabel != null) _laserBtnLabel.text = lasers > 0 ? "x" + lasers : "+";
            if (_shopCoinBtnLabel != null) _shopCoinBtnLabel.text = coins + "C";

            if (_shopBalanceText != null) _shopBalanceText.text = coins + " C";
            if (_shopRerollOwnedText != null) _shopRerollOwnedText.text = "x" + rerolls;
            if (_shopBombOwnedText != null) _shopBombOwnedText.text = "x" + bombs;
            if (_shopLaserOwnedText != null) _shopLaserOwnedText.text = "x" + lasers;
        }

        public void ShowRewardPopup(string title, string detail, Color accent, Sprite icon = null)
        {
            if (_rewardToastPanel == null) return;
            if (_rewardToastRoutine != null) StopCoroutine(_rewardToastRoutine);
            _rewardToastRoutine = StartCoroutine(ShowRewardToastCoroutine(title, detail, accent, icon));
        }

        public Sprite GetPowerUpIcon(PowerUpType type)
        {
            if (_sprites == null) return null;
            switch (type)
            {
                case PowerUpType.Reroll: return _sprites.IconReroll;
                case PowerUpType.Bomb: return _sprites.IconBomb;
                case PowerUpType.Laser: return _sprites.IconLaser;
                default: return _sprites.IconShop;
            }
        }

        public Sprite ShopIcon => _sprites != null ? _sprites.IconShop : null;

        public void UpdateAdMobDiagnostic(string status)
        {
            if (_adMobStatusLabel != null && !string.IsNullOrEmpty(status))
            {
                _adMobStatusLabel.text = status;
            }
        }

        public void RefreshLevelSelect(int unlockedLevel, GameMode activeMode, int activeLevelNumber)
        {
            _unlockedLevel = unlockedLevel;
            if (_homeAdventureLabel != null) _homeAdventureLabel.text = "ADVENTURE  LV." + unlockedLevel;
            if (_homePanel != null) _homePanel.GetComponent<Image>().color = Opaque(BlockPalette.Background);
            if (_levelButtons == null) return;

            for (int i = 0; i < _levelButtons.Length; i++)
            {
                int lv = i + 1;
                bool unlocked = lv <= unlockedLevel;
                bool isCurrent = activeMode == GameMode.Adventure && activeLevelNumber == lv;
                bool isCleared = lv < unlockedLevel;

                _levelButtons[i].interactable = unlocked;

                if (isCurrent)
                {
                    _levelButtonImages[i].color = BlockPalette.AccentCyan;
                    _levelButtonLabels[i].color = BlockPalette.Background;
                }
                else if (isCleared)
                {
                    _levelButtonImages[i].color = new Color(0.13f, 0.40f, 0.32f, 1f);
                    _levelButtonLabels[i].color = BlockPalette.TextPrimary;
                }
                else if (unlocked)
                {
                    _levelButtonImages[i].color = BlockPalette.AccentGold;
                    _levelButtonLabels[i].color = BlockPalette.Background;
                }
                else
                {
                    _levelButtonImages[i].color = BlockPalette.EmptyCell;
                    _levelButtonLabels[i].color = BlockPalette.TextMuted;
                }

                _levelButtonLabels[i].text = unlocked ? lv.ToString() : "X";
            }
        }

        public void ShowComboBanner(string message)
        {
            if (_comboBannerText == null || string.IsNullOrEmpty(message)) return;
            if (_comboRoutine != null) StopCoroutine(_comboRoutine);
            _comboRoutine = StartCoroutine(ShowComboCoroutine(message));
        }

        public void ShowHypeCallout(string headline, string subtext, Color accent)
        {
            if (_calloutRoot == null || string.IsNullOrEmpty(headline)) return;
            if (_calloutRoutine != null) StopCoroutine(_calloutRoutine);
            _calloutRoutine = StartCoroutine(HypeCalloutCoroutine(headline, subtext, accent));
        }

        public void CloseAllMenus()
        {
            SetLevelSelectVisible(false);
            SetSettingsVisible(false);
            SetShopVisible(false);
        }

        public void OpenShop()
        {
            SetShopVisible(true);
        }

        public void SetShopVisible(bool visible)
        {
            if (_shopPanel != null) _shopPanel.SetActive(visible);
        }

        public void SetGameOverVisible(bool visible, int finalScore, int bestScore, bool canRevive, bool isNewBest)
        {
            if (_gameOverPanel == null) return;
            _gameOverPanel.SetActive(visible);
            if (visible)
            {
                _gameOverTitleText.text = isNewBest ? "NEW BEST!" : "NO MORE SPACE";
                _gameOverTitleText.color = isNewBest ? BlockPalette.AccentGold : BlockPalette.TextPrimary;
                _gameOverScoreText.text = finalScore.ToString();
                _gameOverBestText.text = "BEST  " + bestScore;
                if (_reviveButtonObj != null) _reviveButtonObj.SetActive(canRevive);
            }
        }

        public void SetVictoryVisible(bool visible, LevelDefinition level, int score, bool hasNextLevel)
        {
            if (_victoryPanel == null) return;
            _victoryPanel.SetActive(visible);
            if (visible && level != null)
            {
                _victoryTitleText.text = "STAGE " + level.LevelNumber + " CLEAR!";
                _victoryDetailText.text = level.Title.ToUpperInvariant() + "  |  SCORE " + score + "  (+50C)";
                _nextLevelButtonLabel.text = hasNextLevel ? "NEXT STAGE" : "PLAY CLASSIC";
            }
        }

        public void SetLevelSelectVisible(bool visible)
        {
            if (_levelSelectPanel != null) _levelSelectPanel.SetActive(visible);
        }

        public void SetSettingsVisible(bool visible)
        {
            if (_settingsPanel != null)
            {
                _settingsPanel.SetActive(visible);
                if (!visible)
                {
                    _resetArmed = false;
                    if (_resetButtonLabel != null) _resetButtonLabel.text = "RESET PROGRESS";
                }
            }
        }

        private void OpenSettings()
        {
            _resetArmed = false;
            RefreshSettingsLabels();
            SetSettingsVisible(true);
        }

        private void RefreshSettingsLabels()
        {
            if (_sfxValueLabel != null) _sfxValueLabel.text = SettingsService.SfxEnabled ? "SFX: ON" : "SFX: OFF";
            if (_musicValueLabel != null) _musicValueLabel.text = SettingsService.MusicEnabled ? "MUSIC: ON" : "MUSIC: OFF";
            if (_voiceValueLabel != null) _voiceValueLabel.text = SettingsService.VoiceEnabled ? "VOICE: ON" : "VOICE: OFF";
            if (_hapticsValueLabel != null) _hapticsValueLabel.text = SettingsService.HapticsEnabled ? "HAPTICS: ON" : "HAPTICS: OFF";
            if (_shakeValueLabel != null) _shakeValueLabel.text = SettingsService.ScreenShakeEnabled ? "SHAKE: ON" : "SHAKE: OFF";
            if (_themeValueLabel != null) _themeValueLabel.text = "THEME: " + SettingsService.GetThemeDisplayName(SettingsService.Theme);
            if (_resetButtonLabel != null) _resetButtonLabel.text = _resetArmed ? "TAP AGAIN TO RESET" : "RESET PROGRESS";
        }

        private static string FormatGoalProgress(LevelGoalType goalType, int current, int target)
        {
            int shown = Mathf.Min(current, target);
            switch (goalType)
            {
                case LevelGoalType.CollectGems: return "GEMS " + shown + "/" + target;
                case LevelGoalType.ClearLines: return "LINES " + shown + "/" + target;
                case LevelGoalType.ScoreTarget:
                default: return shown + "/" + target;
            }
        }

        private void BuildTopBar(
            RectTransform parent,
            ProceduralSpriteFactory sprites,
            Font font,
            Action onRestartClicked,
            Action onLevelsClicked,
            Action onSettingsClicked)
        {
            var crownGo = new GameObject("Crown", typeof(RectTransform), typeof(Image));
            crownGo.transform.SetParent(parent, false);
            var crownRt = crownGo.GetComponent<RectTransform>();
            crownRt.anchorMin = new Vector2(0.03f, 0.68f);
            crownRt.anchorMax = new Vector2(0.12f, 0.96f);
            crownRt.offsetMin = Vector2.zero;
            crownRt.offsetMax = Vector2.zero;
            var crown = crownGo.GetComponent<Image>();
            crown.sprite = sprites.CrownSprite;
            crown.color = BlockPalette.AccentGold;
            crown.preserveAspect = true;
            crown.raycastTarget = false;

            _bestText = CreateLabel(parent, "0", font, 40, BlockPalette.AccentGold, new Vector2(0.14f, 0.68f), new Vector2(0.55f, 0.96f));
            _bestText.alignment = TextAnchor.MiddleLeft;

            _scoreText = CreateLabel(parent, "0", font, 104, BlockPalette.TextPrimary, new Vector2(0.05f, 0.24f), new Vector2(0.95f, 0.68f));
            _scoreText.verticalOverflow = VerticalWrapMode.Overflow;
            var shadow = _scoreText.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            shadow.effectDistance = new Vector2(0f, -6f);

            _subtitleText = CreateLabel(parent, string.Empty, font, 26, BlockPalette.TextPrimary, new Vector2(0.03f, 0.12f), new Vector2(0.97f, 0.25f));

            CreateIconOnlyButton(parent, "HomeButton", sprites, sprites.IconLevels, BlockPalette.HudCard, BlockPalette.AccentGold,
                new Vector2(0.63f, 0.68f), new Vector2(0.735f, 0.96f), onLevelsClicked);

            CreateIconOnlyButton(parent, "RestartButton", sprites, sprites.IconRestart, BlockPalette.HudCard, BlockPalette.AccentCyan,
                new Vector2(0.75f, 0.68f), new Vector2(0.855f, 0.96f), onRestartClicked);

            CreateIconOnlyButton(parent, "SettingsButton", sprites, sprites.IconSettings, BlockPalette.HudCard, BlockPalette.TextPrimary,
                new Vector2(0.87f, 0.68f), new Vector2(0.975f, 0.96f), onSettingsClicked);

            _comboBannerText = CreateLabel(parent, string.Empty, font, 30, BlockPalette.AccentCyan, new Vector2(0.05f, 0f), new Vector2(0.95f, 0.12f));
            _comboBannerText.color = new Color(BlockPalette.AccentCyan.r, BlockPalette.AccentCyan.g, BlockPalette.AccentCyan.b, 0f);
        }

        private void BuildPowerUpBar(
            RectTransform parent,
            ProceduralSpriteFactory sprites,
            Font font,
            Action<PowerUpType> onUsePowerUpClicked,
            Action onShopClicked)
        {
            Color bombOrange = new Color(1f, 0.55f, 0.15f, 1f);

            CreateIconBadgeButton(parent, "PowerUp_Reroll", sprites, sprites.IconReroll, "x1", font,
                BlockPalette.HudCard, BlockPalette.AccentCyan, BlockPalette.TextPrimary,
                new Vector2(0.00f, 0.06f), new Vector2(0.235f, 0.94f),
                () => onUsePowerUpClicked?.Invoke(PowerUpType.Reroll), out _rerollBtnLabel);

            CreateIconBadgeButton(parent, "PowerUp_Bomb", sprites, sprites.IconBomb, "x1", font,
                BlockPalette.HudCard, bombOrange, BlockPalette.TextPrimary,
                new Vector2(0.255f, 0.06f), new Vector2(0.490f, 0.94f),
                () => onUsePowerUpClicked?.Invoke(PowerUpType.Bomb), out _bombBtnLabel);

            CreateIconBadgeButton(parent, "PowerUp_Laser", sprites, sprites.IconLaser, "x1", font,
                BlockPalette.HudCard, BlockPalette.AccentPurple, BlockPalette.TextPrimary,
                new Vector2(0.510f, 0.06f), new Vector2(0.745f, 0.94f),
                () => onUsePowerUpClicked?.Invoke(PowerUpType.Laser), out _laserBtnLabel);

            CreateIconBadgeButton(parent, "PowerUp_Shop", sprites, sprites.IconShop, "100C", font,
                BlockPalette.AccentGold, BlockPalette.Background, BlockPalette.Background,
                new Vector2(0.765f, 0.06f), new Vector2(1.00f, 0.94f),
                () => onShopClicked?.Invoke(), out _shopCoinBtnLabel);
        }

        private void BuildShopOverlay(
            RectTransform parent,
            ProceduralSpriteFactory sprites,
            Font font,
            Action<PowerUpType> onBuyCoins,
            Action<PowerUpType> onWatchAdPowerUp,
            Action onWatchAdCoins,
            Action onUiClick)
        {
            _shopPanel = CreateOverlayBackdrop(parent, "ShopOverlay");

            // Centered 9:16 column so Shop looks crisp on both portrait phones and wide Editor screens
            var colGo = new GameObject("ShopColumn", typeof(RectTransform), typeof(AspectRatioFitter));
            colGo.transform.SetParent(_shopPanel.transform, false);
            var colRt = colGo.GetComponent<RectTransform>();
            colRt.anchorMin = Vector2.zero;
            colRt.anchorMax = Vector2.one;
            colRt.offsetMin = Vector2.zero;
            colRt.offsetMax = Vector2.zero;
            var colAspect = colGo.GetComponent<AspectRatioFitter>();
            colAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            colAspect.aspectRatio = 9f / 16f;

            var modal = CreateCard(colRt, "ShopModal", sprites, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.90f));
            modal.GetComponent<Image>().color = BlockPalette.BoardFrame;

            // Neon top accent glow strip
            var topGlow = CreateCard(modal, "TopGlow", sprites, new Vector2(0.04f, 0.975f), new Vector2(0.96f, 0.992f));
            topGlow.GetComponent<Image>().color = BlockPalette.AccentCyan;

            // Header: Title + Coin Pill + Close button
            var titleText = CreateLabel(modal, "VIP SHOP", font, 38, BlockPalette.TextPrimary, new Vector2(0.05f, 0.89f), new Vector2(0.48f, 0.97f));
            titleText.alignment = TextAnchor.MiddleLeft;

            var coinPill = CreateCard(modal, "CoinPill", sprites, new Vector2(0.49f, 0.90f), new Vector2(0.81f, 0.96f));
            coinPill.GetComponent<Image>().color = BlockPalette.HudCard;
            var coinIconGo = new GameObject("CoinIcon", typeof(RectTransform), typeof(Image));
            coinIconGo.transform.SetParent(coinPill, false);
            var coinIconRt = coinIconGo.GetComponent<RectTransform>();
            coinIconRt.anchorMin = new Vector2(0.08f, 0.16f);
            coinIconRt.anchorMax = new Vector2(0.32f, 0.84f);
            coinIconRt.offsetMin = Vector2.zero;
            coinIconRt.offsetMax = Vector2.zero;
            var coinIconImg = coinIconGo.GetComponent<Image>();
            coinIconImg.sprite = sprites.IconShop;
            coinIconImg.color = BlockPalette.AccentGold;
            coinIconImg.preserveAspect = true;
            coinIconImg.raycastTarget = false;
            _shopBalanceText = CreateLabel(coinPill, "100 C", font, 26, BlockPalette.AccentGold, new Vector2(0.32f, 0f), new Vector2(0.96f, 1f));

            CreateActionButton(modal, "X", sprites, font, BlockPalette.EmptyCell, BlockPalette.TextPrimary,
                new Vector2(0.84f, 0.90f), new Vector2(0.95f, 0.96f), () => { onUiClick?.Invoke(); SetShopVisible(false); }, out _, 28);

            // Featured Free Coins Card (Gold Neon highlight)
            var freeCard = CreateCard(modal, "FreeCoinsCard", sprites, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.87f));
            freeCard.GetComponent<Image>().color = new Color(0.22f, 0.17f, 0.06f, 1f);
            var freeStripe = CreateCard(freeCard, "GoldStripe", sprites, new Vector2(0f, 0.08f), new Vector2(0.025f, 0.92f));
            freeStripe.GetComponent<Image>().color = BlockPalette.AccentGold;

            var freeIconBg = CreateCard(freeCard, "FreeIconBg", sprites, new Vector2(0.05f, 0.16f), new Vector2(0.23f, 0.84f));
            freeIconBg.GetComponent<Image>().color = new Color(0.34f, 0.25f, 0.06f, 1f);
            AddIconToRect(freeIconBg, sprites.IconShop, BlockPalette.AccentGold);

            var freeTitle = CreateLabel(freeCard, "FREE COINS PACK", font, 26, BlockPalette.AccentGold, new Vector2(0.26f, 0.52f), new Vector2(0.66f, 0.88f));
            freeTitle.alignment = TextAnchor.MiddleLeft;
            var freeSub = CreateLabel(freeCard, "+" + SaveService.WatchAdCoinsReward + " Coins per Ad", font, 20, BlockPalette.TextPrimary, new Vector2(0.26f, 0.14f), new Vector2(0.66f, 0.52f));
            freeSub.alignment = TextAnchor.MiddleLeft;

            CreateActionButton(freeCard, "WATCH AD", sprites, font, BlockPalette.AccentGold, BlockPalette.Background,
                new Vector2(0.67f, 0.18f), new Vector2(0.96f, 0.82f), () => onWatchAdCoins?.Invoke(), out _, 24);

            // Section Divider Label
            var secLabel = CreateLabel(modal, "POWER-UP ARSENAL", font, 22, BlockPalette.TextMuted, new Vector2(0.05f, 0.655f), new Vector2(0.95f, 0.71f));
            secLabel.alignment = TextAnchor.MiddleLeft;

            Color bombOrange = new Color(1f, 0.55f, 0.15f, 1f);

            // Row 1: REROLL
            BuildShopItemRow(modal, sprites, font, 0.45f, 0.645f,
                "REROLL", "Swap all 3 tray pieces",
                sprites.IconReroll, BlockPalette.AccentCyan,
                SaveService.RerollPrice, PowerUpType.Reroll,
                out _shopRerollOwnedText, onBuyCoins, onWatchAdPowerUp);

            // Row 2: NEON BOMB
            BuildShopItemRow(modal, sprites, font, 0.245f, 0.435f,
                "NEON BOMB", "Blast densest 3x3 + Gems",
                sprites.IconBomb, bombOrange,
                SaveService.BombPrice, PowerUpType.Bomb,
                out _shopBombOwnedText, onBuyCoins, onWatchAdPowerUp);

            // Row 3: LASER BLAST
            BuildShopItemRow(modal, sprites, font, 0.04f, 0.23f,
                "LASER BLAST", "Clear densest line + Gems",
                sprites.IconLaser, BlockPalette.AccentPurple,
                SaveService.LaserPrice, PowerUpType.Laser,
                out _shopLaserOwnedText, onBuyCoins, onWatchAdPowerUp);

            _shopPanel.SetActive(false);
        }

        private void BuildShopItemRow(
            RectTransform parent,
            ProceduralSpriteFactory sprites,
            Font font,
            float yMin,
            float yMax,
            string title,
            string desc,
            Sprite iconSprite,
            Color accentColor,
            int coinPrice,
            PowerUpType type,
            out Text ownedBadgeLabel,
            Action<PowerUpType> onBuyCoins,
            Action<PowerUpType> onWatchAdPowerUp)
        {
            var card = CreateCard(parent, "ShopItem_" + type, sprites, new Vector2(0.05f, yMin), new Vector2(0.95f, yMax));
            card.GetComponent<Image>().color = BlockPalette.HudCard;

            // Left neon accent stripe
            var stripe = CreateCard(card, "AccentStripe", sprites, new Vector2(0f, 0.10f), new Vector2(0.022f, 0.90f));
            stripe.GetComponent<Image>().color = accentColor;

            // Square Icon Box with owned badge
            var iconBox = CreateCard(card, "IconBox", sprites, new Vector2(0.045f, 0.15f), new Vector2(0.235f, 0.85f));
            iconBox.GetComponent<Image>().color = BlockPalette.EmptyCell;
            AddIconToRect(iconBox, iconSprite, accentColor);

            var badgeBg = CreateCard(iconBox, "OwnedBadge", sprites, new Vector2(0.45f, 0f), new Vector2(1.05f, 0.36f));
            badgeBg.GetComponent<Image>().color = accentColor;
            ownedBadgeLabel = CreateLabel(badgeBg, "x1", font, 19, BlockPalette.Background, Vector2.zero, Vector2.one);

            // Title & short description
            var titleLbl = CreateLabel(card, title, font, 27, BlockPalette.TextPrimary, new Vector2(0.26f, 0.52f), new Vector2(0.65f, 0.88f));
            titleLbl.alignment = TextAnchor.MiddleLeft;
            var descLbl = CreateLabel(card, desc, font, 19, BlockPalette.TextMuted, new Vector2(0.26f, 0.14f), new Vector2(0.65f, 0.52f));
            descLbl.alignment = TextAnchor.MiddleLeft;

            // Right side stacked buttons: Buy with Coins (top) & Free Ad (bottom)
            CreateActionButton(card, coinPrice + " C", sprites, font, BlockPalette.AccentCyan, BlockPalette.Background,
                new Vector2(0.67f, 0.53f), new Vector2(0.96f, 0.88f),
                () => onBuyCoins?.Invoke(type), out _, 22);

            CreateActionButton(card, "FREE (AD)", sprites, font, accentColor, BlockPalette.Background,
                new Vector2(0.67f, 0.12f), new Vector2(0.96f, 0.47f),
                () => onWatchAdPowerUp?.Invoke(type), out _, 21);
        }

        private void BuildRewardToastPopup(
            RectTransform overlayParent,
            ProceduralSpriteFactory sprites,
            Font font,
            Action onUiClick)
        {
            _rewardToastPanel = CreateOverlayBackdrop(overlayParent, "RewardToastOverlay");

            var colGo = new GameObject("ToastColumn", typeof(RectTransform), typeof(AspectRatioFitter));
            colGo.transform.SetParent(_rewardToastPanel.transform, false);
            var colRt = colGo.GetComponent<RectTransform>();
            colRt.anchorMin = Vector2.zero;
            colRt.anchorMax = Vector2.one;
            colRt.offsetMin = Vector2.zero;
            colRt.offsetMax = Vector2.zero;
            var colAspect = colGo.GetComponent<AspectRatioFitter>();
            colAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            colAspect.aspectRatio = 9f / 16f;

            var card = CreateCard(colRt, "RewardCard", sprites, new Vector2(0.10f, 0.34f), new Vector2(0.90f, 0.66f));
            card.GetComponent<Image>().color = BlockPalette.BoardFrame;

            var accentBarRt = CreateCard(card, "AccentBar", sprites, new Vector2(0.05f, 0.94f), new Vector2(0.95f, 0.985f));
            _rewardToastAccentBar = accentBarRt.GetComponent<Image>();

            var iconGo = new GameObject("RewardIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(card, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.36f, 0.58f);
            iconRt.anchorMax = new Vector2(0.64f, 0.88f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;
            _rewardToastIcon = iconGo.GetComponent<Image>();
            _rewardToastIcon.preserveAspect = true;
            _rewardToastIcon.raycastTarget = false;

            _rewardToastTitle = CreateLabel(card, "REWARD CLAIMED!", font, 38, BlockPalette.AccentGold, new Vector2(0.06f, 0.40f), new Vector2(0.94f, 0.58f));
            _rewardToastDetail = CreateLabel(card, "+150 COINS", font, 30, BlockPalette.TextPrimary, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.40f));

            CreateActionButton(card, "AWESOME!", sprites, font, BlockPalette.AccentCyan, BlockPalette.Background,
                new Vector2(0.22f, 0.06f), new Vector2(0.78f, 0.21f), () =>
                {
                    onUiClick?.Invoke();
                    _rewardToastPanel.SetActive(false);
                }, out _, 28);

            _rewardToastPanel.SetActive(false);
        }

        private IEnumerator ShowRewardToastCoroutine(string title, string detail, Color accent, Sprite icon)
        {
            _rewardToastPanel.SetActive(true);
            _rewardToastTitle.text = title;
            _rewardToastTitle.color = accent;
            _rewardToastDetail.text = detail;
            _rewardToastAccentBar.color = accent;

            if (icon != null)
            {
                _rewardToastIcon.enabled = true;
                _rewardToastIcon.sprite = icon;
                _rewardToastIcon.color = accent;
            }
            else
            {
                _rewardToastIcon.enabled = false;
            }

            // Auto-close after 2.4 seconds if player doesn't tap AWESOME!
            yield return new WaitForSecondsRealtime(2.4f);
            if (_rewardToastPanel != null)
            {
                _rewardToastPanel.SetActive(false);
            }
        }

        private static void AddIconToRect(RectTransform parent, Sprite icon, Color color)
        {
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(parent, false);
            var rt = iconGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.18f, 0.18f);
            rt.anchorMax = new Vector2(0.82f, 0.82f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = iconGo.GetComponent<Image>();
            img.sprite = icon;
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        private void BuildCenterCallout(RectTransform overlayParent, Font font)
        {
            var go = new GameObject("HypeCalloutRoot", typeof(RectTransform));
            go.transform.SetParent(overlayParent, false);
            _calloutRoot = go.GetComponent<RectTransform>();
            _calloutRoot.anchorMin = new Vector2(0.05f, 0.48f);
            _calloutRoot.anchorMax = new Vector2(0.95f, 0.66f);
            _calloutRoot.offsetMin = Vector2.zero;
            _calloutRoot.offsetMax = Vector2.zero;

            _calloutHeadlineText = CreateLabel(_calloutRoot, string.Empty, font, 72, BlockPalette.AccentGold, new Vector2(0f, 0.34f), new Vector2(1f, 1f));
            _calloutSubText = CreateLabel(_calloutRoot, string.Empty, font, 34, BlockPalette.TextPrimary, new Vector2(0f, 0f), new Vector2(1f, 0.38f));

            var outline = _calloutHeadlineText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(4f, -4f);

            _calloutRoot.gameObject.SetActive(false);
        }

        private static Color Opaque(Color color)
        {
            color.a = 1f;
            return color;
        }

        private void BuildHomeOverlay(
            RectTransform parent,
            ProceduralSpriteFactory sprites,
            Font font,
            Action onAdventure,
            Action onClassic,
            Action onStages,
            Action onSettings)
        {
            _homePanel = CreateOverlayBackdrop(parent, "HomeOverlay");
            _homePanel.GetComponent<Image>().color = Opaque(BlockPalette.Background);
            var root = _homePanel.GetComponent<RectTransform>();

            // Logo: a row of beveled tiles over the title
            for (int i = 0; i < 5; i++)
            {
                var tileGo = new GameObject("LogoTile_" + i, typeof(RectTransform), typeof(Image));
                tileGo.transform.SetParent(root, false);
                var rt = tileGo.GetComponent<RectTransform>();
                float x = 0.20f + i * 0.12f;
                float lift = i % 2 == 0 ? 0f : 0.025f;
                rt.anchorMin = new Vector2(x, 0.75f + lift);
                rt.anchorMax = new Vector2(x + 0.11f, 0.82f + lift);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                var img = tileGo.GetComponent<Image>();
                img.sprite = sprites.BlockTileSprite;
                img.color = BlockPalette.GetBlockColor(i + 1);
                img.preserveAspect = true;
                img.raycastTarget = false;
            }

            CreateLabel(root, "NEON BLAST", font, 96, BlockPalette.TextPrimary, new Vector2(0.03f, 0.63f), new Vector2(0.97f, 0.74f));

            CreateActionButton(root, "ADVENTURE", sprites, font, new Color(0.96f, 0.53f, 0.12f, 1f), Color.white,
                new Vector2(0.18f, 0.40f), new Vector2(0.82f, 0.49f), onAdventure, out _homeAdventureLabel, 40);
            CreateActionButton(root, "CLASSIC", sprites, font, new Color(0.20f, 0.72f, 0.29f, 1f), Color.white,
                new Vector2(0.18f, 0.29f), new Vector2(0.82f, 0.38f), onClassic, out _, 40);
            CreateActionButton(root, "ALL STAGES", sprites, font, BlockPalette.HudCard, BlockPalette.TextPrimary,
                new Vector2(0.18f, 0.19f), new Vector2(0.49f, 0.26f), onStages, out _, 28);
            CreateActionButton(root, "SETTINGS", sprites, font, BlockPalette.HudCard, BlockPalette.TextPrimary,
                new Vector2(0.51f, 0.19f), new Vector2(0.82f, 0.26f), onSettings, out _, 28);
        }

        private void BuildGameOverOverlay(
            RectTransform parent,
            ProceduralSpriteFactory sprites,
            Font font,
            Action onRestartClicked,
            Action onReviveClicked,
            Action onLevelsClicked)
        {
            _gameOverPanel = CreateOverlayBackdrop(parent, "GameOverOverlay");
            var modal = CreateCard(_gameOverPanel.GetComponent<RectTransform>(), "Modal", sprites, new Vector2(0.09f, 0.22f), new Vector2(0.91f, 0.78f));

            _gameOverTitleText = CreateLabel(modal, "NO MORE SPACE", font, 52, BlockPalette.TextPrimary, new Vector2(0.05f, 0.76f), new Vector2(0.95f, 0.94f));
            _gameOverScoreText = CreateLabel(modal, "0", font, 72, BlockPalette.AccentCyan, new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.76f));
            _gameOverBestText = CreateLabel(modal, "BEST  0", font, 32, BlockPalette.AccentGold, new Vector2(0.05f, 0.50f), new Vector2(0.95f, 0.62f));

            Button reviveBtn = CreateActionButton(modal, "REVIVE (WATCH AD)", sprites, font, BlockPalette.AccentGold, BlockPalette.Background,
                new Vector2(0.12f, 0.34f), new Vector2(0.88f, 0.47f), () => onReviveClicked?.Invoke());
            _reviveButtonObj = reviveBtn.gameObject;

            CreateActionButton(modal, "RETRY", sprites, font, BlockPalette.AccentCyan, BlockPalette.Background,
                new Vector2(0.12f, 0.19f), new Vector2(0.88f, 0.31f), () => onRestartClicked?.Invoke());

            CreateActionButton(modal, "MODES / LEVELS", sprites, font, BlockPalette.EmptyCell, BlockPalette.TextPrimary,
                new Vector2(0.12f, 0.05f), new Vector2(0.88f, 0.16f), () =>
                {
                    _gameOverPanel.SetActive(false);
                    onLevelsClicked?.Invoke();
                });

            _gameOverPanel.SetActive(false);
        }

        private void BuildVictoryOverlay(
            RectTransform parent,
            ProceduralSpriteFactory sprites,
            Font font,
            Action onNextLevelClicked,
            Action onLevelsClicked)
        {
            _victoryPanel = CreateOverlayBackdrop(parent, "VictoryOverlay");
            var modal = CreateCard(_victoryPanel.GetComponent<RectTransform>(), "VictoryModal", sprites, new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.72f));

            _victoryTitleText = CreateLabel(modal, "STAGE CLEAR!", font, 50, BlockPalette.AccentGold, new Vector2(0.05f, 0.68f), new Vector2(0.95f, 0.92f));
            _victoryDetailText = CreateLabel(modal, string.Empty, font, 28, BlockPalette.TextPrimary, new Vector2(0.05f, 0.48f), new Vector2(0.95f, 0.66f));

            CreateActionButton(modal, "NEXT STAGE", sprites, font, BlockPalette.AccentCyan, BlockPalette.Background,
                new Vector2(0.14f, 0.24f), new Vector2(0.86f, 0.40f), () => onNextLevelClicked?.Invoke(), out _nextLevelButtonLabel);

            CreateActionButton(modal, "ALL LEVELS", sprites, font, BlockPalette.EmptyCell, BlockPalette.TextPrimary,
                new Vector2(0.14f, 0.07f), new Vector2(0.86f, 0.20f), () =>
                {
                    _victoryPanel.SetActive(false);
                    onLevelsClicked?.Invoke();
                });

            _victoryPanel.SetActive(false);
        }

        private void BuildLevelSelectOverlay(
            RectTransform parent,
            ProceduralSpriteFactory sprites,
            Font font,
            Action onSelectClassicClicked,
            Action<int> onSelectLevelClicked,
            Action onUiClick)
        {
            _levelSelectPanel = CreateOverlayBackdrop(parent, "LevelSelectOverlay");
            var modal = CreateCard(_levelSelectPanel.GetComponent<RectTransform>(), "LevelModal", sprites, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.90f));

            CreateLabel(modal, "NEON BLAST VIP", font, 42, BlockPalette.TextPrimary, new Vector2(0.05f, 0.89f), new Vector2(0.82f, 0.98f));

            CreateActionButton(modal, "X", sprites, font, BlockPalette.EmptyCell, BlockPalette.TextPrimary,
                new Vector2(0.84f, 0.90f), new Vector2(0.96f, 0.97f), () => { onUiClick?.Invoke(); SetLevelSelectVisible(false); });

            CreateActionButton(modal, "CLASSIC ENDLESS", sprites, font, BlockPalette.AccentCyan, BlockPalette.Background,
                new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.87f), () =>
                {
                    SetLevelSelectVisible(false);
                    onSelectClassicClicked?.Invoke();
                });

            CreateLabel(modal, "ADVENTURE (20 STAGES)", font, 28, BlockPalette.AccentGold, new Vector2(0.05f, 0.70f), new Vector2(0.95f, 0.77f));

            int total = LevelCatalog.TotalLevels;
            _levelButtons = new Button[total];
            _levelButtonImages = new Image[total];
            _levelButtonLabels = new Text[total];

            const int cols = 4;
            const int rows = 5;
            float gridLeft = 0.06f;
            float gridRight = 0.94f;
            float gridBottom = 0.05f;
            float gridTop = 0.69f;
            float cellW = (gridRight - gridLeft) / cols;
            float cellH = (gridTop - gridBottom) / rows;
            float padX = 0.015f;
            float padY = 0.012f;

            for (int i = 0; i < total; i++)
            {
                int lv = i + 1;
                int r = i / cols;
                int c = i % cols;

                float xMin = gridLeft + c * cellW + padX;
                float xMax = gridLeft + (c + 1) * cellW - padX;
                float yMax = gridTop - r * cellH - padY;
                float yMin = gridTop - (r + 1) * cellH + padY;

                int capturedLevel = lv;
                Button btn = CreateActionButton(
                    modal,
                    lv.ToString(),
                    sprites,
                    font,
                    BlockPalette.EmptyCell,
                    BlockPalette.TextPrimary,
                    new Vector2(xMin, yMin),
                    new Vector2(xMax, yMax),
                    () =>
                    {
                        SetLevelSelectVisible(false);
                        onSelectLevelClicked?.Invoke(capturedLevel);
                    },
                    out Text label);

                _levelButtons[i] = btn;
                _levelButtonImages[i] = btn.GetComponent<Image>();
                _levelButtonLabels[i] = label;
            }

            _levelSelectPanel.SetActive(false);
        }

        private void BuildSettingsOverlay(
            RectTransform parent,
            ProceduralSpriteFactory sprites,
            Font font,
            Action onSettingsChanged,
            Action onResetProgressConfirmed,
            Action onUiClick)
        {
            _settingsPanel = CreateOverlayBackdrop(parent, "SettingsOverlay");
            var modal = CreateCard(_settingsPanel.GetComponent<RectTransform>(), "SettingsModal", sprites, new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.86f));

            CreateLabel(modal, "VIP SETTINGS", font, 42, BlockPalette.AccentCyan, new Vector2(0.06f, 0.88f), new Vector2(0.80f, 0.97f));
            CreateActionButton(modal, "X", sprites, font, BlockPalette.EmptyCell, BlockPalette.TextPrimary,
                new Vector2(0.82f, 0.89f), new Vector2(0.95f, 0.96f), () => { onUiClick?.Invoke(); SetSettingsVisible(false); });

            CreateActionButton(modal, "SFX: ON", sprites, font, BlockPalette.EmptyCell, BlockPalette.TextPrimary,
                new Vector2(0.08f, 0.76f), new Vector2(0.92f, 0.85f), () =>
                {
                    SettingsService.SfxEnabled = !SettingsService.SfxEnabled;
                    onUiClick?.Invoke();
                    RefreshSettingsLabels();
                    onSettingsChanged?.Invoke();
                }, out _sfxValueLabel);

            CreateActionButton(modal, "MUSIC: ON", sprites, font, BlockPalette.EmptyCell, BlockPalette.TextPrimary,
                new Vector2(0.08f, 0.65f), new Vector2(0.92f, 0.74f), () =>
                {
                    SettingsService.MusicEnabled = !SettingsService.MusicEnabled;
                    onUiClick?.Invoke();
                    RefreshSettingsLabels();
                    onSettingsChanged?.Invoke();
                }, out _musicValueLabel);

            CreateActionButton(modal, "VOICE: ON", sprites, font, BlockPalette.EmptyCell, BlockPalette.TextPrimary,
                new Vector2(0.08f, 0.54f), new Vector2(0.92f, 0.63f), () =>
                {
                    SettingsService.VoiceEnabled = !SettingsService.VoiceEnabled;
                    onUiClick?.Invoke();
                    RefreshSettingsLabels();
                    onSettingsChanged?.Invoke();
                }, out _voiceValueLabel);

            CreateActionButton(modal, "HAPTICS: ON", sprites, font, BlockPalette.EmptyCell, BlockPalette.TextPrimary,
                new Vector2(0.08f, 0.43f), new Vector2(0.92f, 0.52f), () =>
                {
                    SettingsService.HapticsEnabled = !SettingsService.HapticsEnabled;
                    onUiClick?.Invoke();
                    RefreshSettingsLabels();
                    onSettingsChanged?.Invoke();
                }, out _hapticsValueLabel);

            CreateActionButton(modal, "SHAKE: ON", sprites, font, BlockPalette.EmptyCell, BlockPalette.TextPrimary,
                new Vector2(0.08f, 0.32f), new Vector2(0.92f, 0.41f), () =>
                {
                    SettingsService.ScreenShakeEnabled = !SettingsService.ScreenShakeEnabled;
                    onUiClick?.Invoke();
                    RefreshSettingsLabels();
                    onSettingsChanged?.Invoke();
                }, out _shakeValueLabel);

            CreateActionButton(modal, "THEME: NEON CYBER", sprites, font, BlockPalette.AccentPurple, BlockPalette.TextPrimary,
                new Vector2(0.08f, 0.20f), new Vector2(0.92f, 0.30f), () =>
                {
                    int next = ((int)SettingsService.Theme + 1) % 4;
                    SettingsService.Theme = (NeonTheme)next;
                    onUiClick?.Invoke();
                    RefreshSettingsLabels();
                    onSettingsChanged?.Invoke();
                }, out _themeValueLabel);

            CreateActionButton(modal, "RESET PROGRESS", sprites, font, new Color(0.55f, 0.14f, 0.20f, 1f), BlockPalette.TextPrimary,
                new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.16f), () =>
                {
                    onUiClick?.Invoke();
                    if (!_resetArmed)
                    {
                        _resetArmed = true;
                        RefreshSettingsLabels();
                    }
                    else
                    {
                        _resetArmed = false;
                        SetSettingsVisible(false);
                        onResetProgressConfirmed?.Invoke();
                    }
                }, out _resetButtonLabel);

            _adMobStatusLabel = CreateLabel(modal, "AdMob: ...", font, 17, BlockPalette.TextMuted, new Vector2(0.05f, 0.01f), new Vector2(0.95f, 0.075f));

            RefreshSettingsLabels();
            _settingsPanel.SetActive(false);
        }

        private IEnumerator HypeCalloutCoroutine(string headline, string subtext, Color accent)
        {
            _calloutRoot.gameObject.SetActive(true);
            _calloutHeadlineText.text = headline;
            _calloutHeadlineText.color = accent;
            _calloutSubText.text = subtext ?? string.Empty;

            float popIn = 0.18f;
            float hold = 0.65f;
            float fadeOut = 0.28f;

            float elapsed = 0f;
            while (elapsed < popIn)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / popIn);
                _calloutRoot.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.15f, t);
                yield return null;
            }

            _calloutRoot.localScale = Vector3.one;
            yield return new WaitForSeconds(hold);

            elapsed = 0f;
            Color headStart = accent;
            Color subStart = BlockPalette.TextPrimary;
            while (elapsed < fadeOut)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / fadeOut);
                _calloutRoot.localScale = Vector3.one * Mathf.Lerp(1.0f, 1.25f, t);

                headStart.a = 1f - t;
                subStart.a = 1f - t;
                _calloutHeadlineText.color = headStart;
                _calloutSubText.color = subStart;
                yield return null;
            }

            _calloutSubText.color = BlockPalette.TextPrimary;
            _calloutRoot.gameObject.SetActive(false);
        }

        private IEnumerator ShowComboCoroutine(string message)
        {
            _comboBannerText.text = message;
            Color c = BlockPalette.AccentCyan;
            c.a = 1f;
            _comboBannerText.color = c;

            yield return new WaitForSeconds(0.9f);

            float duration = 0.35f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                c.a = Mathf.Lerp(1f, 0f, elapsed / duration);
                _comboBannerText.color = c;
                yield return null;
            }

            c.a = 0f;
            _comboBannerText.color = c;
        }

        private static GameObject CreateOverlayBackdrop(RectTransform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = BlockPalette.OverlayBackdrop;
            return go;
        }

        private static void CreateIconOnlyButton(
            RectTransform parent,
            string name,
            ProceduralSpriteFactory sprites,
            Sprite iconSprite,
            Color bgColor,
            Color iconColor,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bgImg = go.GetComponent<Image>();
            bgImg.sprite = sprites.RoundedPanelSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = bgColor;

            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(rt, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.18f, 0.18f);
            iconRt.anchorMax = new Vector2(0.82f, 0.82f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;

            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.color = iconColor;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
        }

        private static void CreateIconBadgeButton(
            RectTransform parent,
            string name,
            ProceduralSpriteFactory sprites,
            Sprite iconSprite,
            string badgeText,
            Font font,
            Color bgColor,
            Color iconColor,
            Color textColor,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Action onClick,
            out Text badgeLabel)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bgImg = go.GetComponent<Image>();
            bgImg.sprite = sprites.RoundedPanelSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = bgColor;

            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(rt, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.08f, 0.14f);
            iconRt.anchorMax = new Vector2(0.46f, 0.86f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;

            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.color = iconColor;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            badgeLabel = CreateLabel(rt, badgeText, font, 26, textColor, new Vector2(0.44f, 0.05f), new Vector2(0.95f, 0.95f));
        }

        private static Button CreateActionButton(
            RectTransform parent,
            string text,
            ProceduralSpriteFactory sprites,
            Font font,
            Color bgColor,
            Color textColor,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Action onClick)
        {
            return CreateActionButton(parent, text, sprites, font, bgColor, textColor, anchorMin, anchorMax, onClick, out _, 30);
        }

        private static Button CreateActionButton(
            RectTransform parent,
            string text,
            ProceduralSpriteFactory sprites,
            Font font,
            Color bgColor,
            Color textColor,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Action onClick,
            out Text label,
            int fontSize = 30)
        {
            var go = new GameObject("Btn_" + text, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = go.GetComponent<Image>();
            img.sprite = sprites.RoundedPanelSprite;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            var btn = go.GetComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            label = CreateLabel(rt, text, font, fontSize, textColor, Vector2.zero, Vector2.one);
            return btn;
        }

        private static RectTransform CreateCard(
            RectTransform parent,
            string name,
            ProceduralSpriteFactory sprites,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = go.GetComponent<Image>();
            img.sprite = sprites.RoundedPanelSprite;
            img.type = Image.Type.Sliced;
            img.color = BlockPalette.HudCard;
            return rt;
        }

        private static Text CreateLabel(
            RectTransform parent,
            string text,
            Font font,
            int fontSize,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            var go = new GameObject("Label_" + text, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var label = go.GetComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.raycastTarget = false;
            return label;
        }
    }
}
