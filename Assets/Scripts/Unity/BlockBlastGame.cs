using BlockBlast.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlockBlast.Unity
{
    public sealed class BlockBlastGame : MonoBehaviour
    {
        private BlockBlastEngine _engine;
        private ProceduralSpriteFactory _sprites;
        private ProceduralAudioService _audio;
        private HapticService _haptics;
        private VoiceAnnouncerService _voice;
        private AdMobService _adMob;

        private Canvas _canvas;
        private Image _backgroundImage;
        private Image _trayPanelImage;
        private RectTransform _safeAreaRoot;
        private BoardView _boardView;
        private GameHudView _hudView;
        private TrayPieceView[] _trayViews;
        private Rect _lastSafeArea;
        private int _unlockedLevel;

        // Drag preview cache (prevents per-pixel 60-120Hz Board rebuilds & GC spikes)
        private int _lastPreviewSlot = -1;
        private int _lastPreviewRow = int.MinValue;
        private int _lastPreviewCol = int.MinValue;
        private string _lastAdMobDiagnostic = string.Empty;

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            BlockPalette.ApplyTheme(SettingsService.Theme);

            EnsureEventSystem();
            EnsureCameraBackground();

            _sprites = new ProceduralSpriteFactory();
            _audio = gameObject.AddComponent<ProceduralAudioService>();
            _audio.Initialize();
            _haptics = new HapticService();
            _voice = new VoiceAnnouncerService();
            _adMob = gameObject.AddComponent<AdMobService>();
            _adMob.Initialize();

            int savedHighScore = SaveService.LoadHighScore();
            _unlockedLevel = SaveService.LoadUnlockedLevel(LevelCatalog.TotalLevels);
            _engine = new BlockBlastEngine(BoardGrid.DefaultSize, savedHighScore);
            _engine.StartAdventureLevel(_unlockedLevel);

            BuildUiHierarchy();
            RefreshAllViews();
        }

        private void Update()
        {
            if (_safeAreaRoot != null && Screen.safeArea != _lastSafeArea)
            {
                ApplySafeArea();
            }

            if (_hudView != null && _adMob != null)
            {
                string currentDiag = _adMob.DiagnosticSummary;
                if (currentDiag != _lastAdMobDiagnostic)
                {
                    _lastAdMobDiagnostic = currentDiag;
                    _hudView.UpdateAdMobDiagnostic(currentDiag);
                }
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_hudView != null && _hudView.IsModalOpen)
                {
                    _hudView.CloseAllMenus();
                }
                else if (_engine.IsGameOver)
                {
                    RestartGame();
                }
                else
                {
                    Application.Quit();
                }
            }
        }

        private void OnDestroy()
        {
            _sprites?.Dispose();
            _haptics?.Dispose();
            _voice?.Dispose();
        }

        private void EnsureCameraBackground()
        {
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = BlockPalette.Background;
            }
        }

        private void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                es.transform.SetParent(null, false);
            }
        }

        private void BuildUiHierarchy()
        {
            Font font = ProceduralSpriteFactory.GetBuiltinFont();

            var canvasGo = new GameObject("BlockBlastCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(canvasGo.transform, false);
            StretchFull(bgGo.GetComponent<RectTransform>());
            _backgroundImage = bgGo.GetComponent<Image>();
            _backgroundImage.color = BlockPalette.Background;
            _backgroundImage.raycastTarget = false;

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeGo.transform.SetParent(canvasGo.transform, false);
            _safeAreaRoot = safeGo.GetComponent<RectTransform>();
            ApplySafeArea();

            // Centered portrait play column (keeps HUD, Board, Power-Ups, and Tray aligned cleanly on any aspect ratio)
            var playColGo = new GameObject("PlayColumn", typeof(RectTransform), typeof(AspectRatioFitter));
            playColGo.transform.SetParent(_safeAreaRoot, false);
            var playColRt = playColGo.GetComponent<RectTransform>();
            StretchFull(playColRt);
            var colAspect = playColGo.GetComponent<AspectRatioFitter>();
            colAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            colAspect.aspectRatio = 9f / 16f;

            var topBarGo = new GameObject("TopHudRegion", typeof(RectTransform));
            topBarGo.transform.SetParent(playColRt, false);
            var topBarRt = topBarGo.GetComponent<RectTransform>();
            topBarRt.anchorMin = new Vector2(0f, 0.84f);
            topBarRt.anchorMax = new Vector2(1f, 0.99f);
            topBarRt.offsetMin = Vector2.zero;
            topBarRt.offsetMax = Vector2.zero;

            var boardSlotGo = new GameObject("BoardRegion", typeof(RectTransform));
            boardSlotGo.transform.SetParent(playColRt, false);
            var boardSlotRt = boardSlotGo.GetComponent<RectTransform>();
            boardSlotRt.anchorMin = new Vector2(0.04f, 0.36f);
            boardSlotRt.anchorMax = new Vector2(0.96f, 0.83f);
            boardSlotRt.offsetMin = Vector2.zero;
            boardSlotRt.offsetMax = Vector2.zero;

            var boardGo = new GameObject("BoardView", typeof(RectTransform), typeof(AspectRatioFitter), typeof(BoardView));
            boardGo.transform.SetParent(boardSlotRt, false);
            StretchFull(boardGo.GetComponent<RectTransform>());

            var aspect = boardGo.GetComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;

            _boardView = boardGo.GetComponent<BoardView>();
            _boardView.Initialize(_engine.Board.Size, _sprites, font);

            // Power-Up quick bar between Board and Tray
            var powerUpBarGo = new GameObject("PowerUpBarRegion", typeof(RectTransform));
            powerUpBarGo.transform.SetParent(playColRt, false);
            var powerUpBarRt = powerUpBarGo.GetComponent<RectTransform>();
            powerUpBarRt.anchorMin = new Vector2(0.04f, 0.29f);
            powerUpBarRt.anchorMax = new Vector2(0.96f, 0.35f);
            powerUpBarRt.offsetMin = Vector2.zero;
            powerUpBarRt.offsetMax = Vector2.zero;

            // Bottom strip (0.00..0.08) reserved for AdMob Adaptive Banner so fingers never mis-tap ads
            var trayPanelGo = new GameObject("TrayRegion", typeof(RectTransform), typeof(Image));
            trayPanelGo.transform.SetParent(playColRt, false);
            var trayPanelRt = trayPanelGo.GetComponent<RectTransform>();
            trayPanelRt.anchorMin = new Vector2(0.04f, 0.09f);
            trayPanelRt.anchorMax = new Vector2(0.96f, 0.28f);
            trayPanelRt.offsetMin = Vector2.zero;
            trayPanelRt.offsetMax = Vector2.zero;

            _trayPanelImage = trayPanelGo.GetComponent<Image>();
            _trayPanelImage.sprite = _sprites.RoundedPanelSprite;
            _trayPanelImage.type = Image.Type.Sliced;
            _trayPanelImage.color = BlockPalette.TrayPanel;
            _trayPanelImage.raycastTarget = false;

            // Nested Canvas on DragLayer isolates dragging mesh rebuilds from the rest of the UI
            var dragLayerGo = new GameObject("DragLayer", typeof(RectTransform), typeof(Canvas));
            dragLayerGo.transform.SetParent(canvasGo.transform, false);
            var dragLayerRt = dragLayerGo.GetComponent<RectTransform>();
            StretchFull(dragLayerRt);

            var overlayLayerGo = new GameObject("OverlayLayer", typeof(RectTransform));
            overlayLayerGo.transform.SetParent(canvasGo.transform, false);
            var overlayLayerRt = overlayLayerGo.GetComponent<RectTransform>();
            StretchFull(overlayLayerRt);

            _trayViews = new TrayPieceView[BlockBlastEngine.TraySize];
            float slotWidth = 1f / BlockBlastEngine.TraySize;
            for (int i = 0; i < BlockBlastEngine.TraySize; i++)
            {
                var slotGo = new GameObject("TraySlot_" + i, typeof(RectTransform), typeof(TrayPieceView));
                slotGo.transform.SetParent(trayPanelRt, false);
                var slotRt = slotGo.GetComponent<RectTransform>();
                slotRt.anchorMin = new Vector2(i * slotWidth, 0f);
                slotRt.anchorMax = new Vector2((i + 1) * slotWidth, 1f);
                slotRt.offsetMin = Vector2.zero;
                slotRt.offsetMax = Vector2.zero;

                var view = slotGo.GetComponent<TrayPieceView>();
                view.Initialize(
                    i,
                    _sprites,
                    dragLayerRt,
                    _canvas,
                    () => _boardView.GetCellSizeInCanvasUnits(),
                    () => _boardView.CellSpacing,
                    HandlePieceGrabbed,
                    HandlePieceDragged,
                    HandlePieceReleased,
                    HandlePieceCancelled);

                _trayViews[i] = view;
            }

            _hudView = gameObject.AddComponent<GameHudView>();
            _hudView.Initialize(
                topBarRt,
                powerUpBarRt,
                overlayLayerRt,
                _sprites,
                font,
                RestartGame,
                HandleReviveRequested,
                SelectClassicMode,
                SelectAdventureLevel,
                ProceedToNextLevel,
                HandleUsePowerUp,
                HandleBuyPowerUpWithCoins,
                HandleWatchAdForPowerUp,
                HandleWatchAdForCoins,
                HandleSettingsChanged,
                HandleResetProgress,
                HandleUiClick);
        }

        private void ApplySafeArea()
        {
            Rect safeArea = Screen.safeArea;
            _lastSafeArea = safeArea;

            if (Screen.width <= 0 || Screen.height <= 0)
            {
                StretchFull(_safeAreaRoot);
                return;
            }

            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            _safeAreaRoot.anchorMin = anchorMin;
            _safeAreaRoot.anchorMax = anchorMax;
            _safeAreaRoot.offsetMin = Vector2.zero;
            _safeAreaRoot.offsetMax = Vector2.zero;
        }

        private void HandleUiClick()
        {
            _audio?.PlayClick();
            _haptics?.LightTap();
        }

        private void HandlePieceGrabbed(TrayPieceView pieceView)
        {
            ResetDragPreviewCache();
            _audio?.PlayPickup();
            _haptics?.LightTap();
        }

        private void HandlePieceDragged(TrayPieceView pieceView, Vector2 liftedScreenPos)
        {
            Camera uiCam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            if (_boardView.TryGetAnchorCell(liftedScreenPos, pieceView.Shape, uiCam, out int row, out int col))
            {
                if (_lastPreviewSlot == pieceView.SlotIndex && _lastPreviewRow == row && _lastPreviewCol == col)
                {
                    return;
                }

                _lastPreviewSlot = pieceView.SlotIndex;
                _lastPreviewRow = row;
                _lastPreviewCol = col;

                PlacementPreview preview = _engine.PreviewPlacement(pieceView.SlotIndex, row, col);
                _boardView.RenderPreview(_engine.Board, pieceView.Shape, preview);
            }
            else if (_lastPreviewSlot != -1)
            {
                ResetDragPreviewCache();
                _boardView.RenderBoard(_engine.Board);
            }
        }

        private void HandlePieceReleased(TrayPieceView pieceView, Vector2 liftedScreenPos)
        {
            ResetDragPreviewCache();
            Camera uiCam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            if (_boardView.TryGetAnchorCell(liftedScreenPos, pieceView.Shape, uiCam, out int row, out int col) &&
                _engine.TryPlaceTrayPiece(pieceView.SlotIndex, row, col, out PlacementResult result))
            {
                if (result.ScoreDelta.IsNewHighScore)
                {
                    SaveService.SaveHighScore(_engine.Scoring.HighScore);
                }

                if (result.ClearedLines.TotalLines > 0)
                {
                    int coinReward = result.ClearedLines.TotalLines * (result.ScoreDelta.NewComboCount >= 2 ? 10 : 5);
                    SaveService.AddCoins(coinReward);
                }

                if (result.IsLevelCompleted && _engine.CurrentLevel != null)
                {
                    SaveService.AddCoins(50);
                    int nextUnlock = Mathf.Min(_engine.CurrentLevel.LevelNumber + 1, LevelCatalog.TotalLevels);
                    if (nextUnlock > _unlockedLevel)
                    {
                        _unlockedLevel = nextUnlock;
                        SaveService.SaveUnlockedLevel(_unlockedLevel, LevelCatalog.TotalLevels);
                    }
                }

                RefreshAllViews();

                Color burstAccent = BlockPalette.GetBlockColor(result.PlacedShape.ColorId);
                int clearCount = result.ClearedLines.TotalLines;
                int combo = result.ScoreDelta.NewComboCount;
                int shakeLevel = clearCount > 0 ? clearCount + Mathf.Max(0, combo - 1) : 0;

                _boardView.PlayPlacementFeedback(
                    result.PlacedCells,
                    result.ClearedCells,
                    burstAccent,
                    result.ScoreDelta.TotalAdded,
                    shakeLevel);

                TriggerFeedbackAndAnnouncer(result, burstAccent);
            }
            else
            {
                _boardView.RenderBoard(_engine.Board);
            }
        }

        private void TriggerFeedbackAndAnnouncer(PlacementResult result, Color accent)
        {
            int lines = result.ClearedLines.TotalLines;
            int combo = result.ScoreDelta.NewComboCount;

            if (result.IsLevelCompleted)
            {
                _audio?.PlayVictory();
                _haptics?.VictoryPulse();
                _hudView.ShowHypeCallout("STAGE CLEAR!", "+" + result.ScoreDelta.TotalAdded, BlockPalette.AccentGold);
                _voice?.Speak("Stage clear!", 1.12f, 1.05f);
                return;
            }

            if (result.IsGameOver)
            {
                _audio?.PlayGameOver();
                _haptics?.GameOverThud();
                _voice?.Speak("Game over", 0.92f, 0.98f);
                return;
            }

            if (lines == 0)
            {
                _audio?.PlayPlace();
                _haptics?.PlaceTick();
                return;
            }

            // Line clear feedback
            _audio?.PlayLineClear(combo, lines);
            if (result.GemsCollectedThisTurn > 0)
            {
                _audio?.PlayGem();
            }
            _haptics?.LineClearPunch(lines + Mathf.Max(0, combo - 1));

            // VIP Callout & Voice Announcer tiering
            if (result.ScoreDelta.AllClearBonus > 0)
            {
                _hudView.ShowHypeCallout("PERFECT CLEAR!", "+" + result.ScoreDelta.TotalAdded, BlockPalette.AccentGold);
                _voice?.Speak("Perfect clear! Unbelievable!", 1.15f, 1.04f);
            }
            else if (combo >= 5 || lines >= 5)
            {
                _hudView.ShowHypeCallout("NEON OVERDRIVE!", "COMBO x" + combo, BlockPalette.AccentPurple);
                _voice?.Speak("Unbelievable! Neon overdrive!", 1.18f, 1.08f);
            }
            else if (combo >= 4 || lines >= 4)
            {
                _hudView.ShowHypeCallout("UNBELIEVABLE!", "COMBO x" + combo, BlockPalette.AccentGold);
                _voice?.Speak("Unbelievable!", 1.15f, 1.05f);
            }
            else if (combo >= 3 || lines >= 3)
            {
                _hudView.ShowHypeCallout("EXCELLENT!", lines + " LINES  +" + result.ScoreDelta.TotalAdded, BlockPalette.AccentCyan);
                _voice?.Speak("Excellent!", 1.12f, 1.05f);
            }
            else if (combo == 2 || lines == 2)
            {
                _hudView.ShowHypeCallout("GREAT!", "COMBO x" + Mathf.Max(combo, lines), accent);
                _voice?.Speak("Great!", 1.08f, 1.06f);
            }
            else if (result.GemsCollectedThisTurn > 0)
            {
                _hudView.ShowComboBanner("+" + result.GemsCollectedThisTurn + " GEM  +" + result.ScoreDelta.TotalAdded);
            }
            else
            {
                _hudView.ShowComboBanner("CLEAN! +" + result.ScoreDelta.TotalAdded);
            }
        }

        private void HandlePieceCancelled(TrayPieceView pieceView)
        {
            ResetDragPreviewCache();
            _boardView.RenderBoard(_engine.Board);
        }

        private void ResetDragPreviewCache()
        {
            _lastPreviewSlot = -1;
            _lastPreviewRow = int.MinValue;
            _lastPreviewCol = int.MinValue;
        }

        private void HandleSettingsChanged()
        {
            BlockPalette.ApplyTheme(SettingsService.Theme);
            EnsureCameraBackground();
            if (_backgroundImage != null) _backgroundImage.color = BlockPalette.Background;
            if (_trayPanelImage != null) _trayPanelImage.color = BlockPalette.TrayPanel;
            _boardView?.ApplyTheme();
            _audio?.SyncMusicState();
            RefreshAllViews();
        }

        private void HandleResetProgress()
        {
            SaveService.ResetProgress();
            _unlockedLevel = 1;
            _engine = new BlockBlastEngine(BoardGrid.DefaultSize, 0);
            _engine.StartAdventureLevel(1);
            RefreshAllViews();
        }

        private void SelectClassicMode()
        {
            _engine.StartClassicGame();
            RefreshAllViews();
        }

        private void SelectAdventureLevel(int levelNumber)
        {
            if (levelNumber < 1 || levelNumber > _unlockedLevel)
            {
                return;
            }

            _engine.StartAdventureLevel(levelNumber);
            RefreshAllViews();
        }

        private void HandleUsePowerUp(PowerUpType type)
        {
            if (_engine.IsGameOver || _engine.IsLevelCompleted)
            {
                return;
            }

            if (SaveService.GetPowerUpCount(type) <= 0)
            {
                _hudView.OpenShop();
                return;
            }

            PowerUpResult result = _engine.UsePowerUp(type);
            if (!result.Succeeded)
            {
                _hudView.ShowComboBanner("BOARD IS EMPTY!");
                return;
            }

            SaveService.TryConsumePowerUp(type);

            if (result.IsLevelCompleted && _engine.CurrentLevel != null)
            {
                SaveService.AddCoins(50);
                int nextUnlock = Mathf.Min(_engine.CurrentLevel.LevelNumber + 1, LevelCatalog.TotalLevels);
                if (nextUnlock > _unlockedLevel)
                {
                    _unlockedLevel = nextUnlock;
                    SaveService.SaveUnlockedLevel(_unlockedLevel, LevelCatalog.TotalLevels);
                }
            }

            RefreshAllViews();

            if (type == PowerUpType.Reroll)
            {
                _audio?.PlayGem();
                _haptics?.PlaceTick();
                _hudView.ShowComboBanner("TRAY REFRESHED!");
            }
            else if (type == PowerUpType.Bomb)
            {
                _audio?.PlayLineClear(4, 3);
                _haptics?.LineClearPunch(5);
                Color bombColor = new Color(1f, 0.55f, 0.15f, 1f);
                _boardView.PlayPlacementFeedback(null, result.ClearedCells, bombColor, 0, 4);
                _hudView.ShowHypeCallout("NEON BOMB!", "3x3 BLAST!", bombColor);
                _voice?.Speak("Boom!", 1.12f, 1.08f);
            }
            else if (type == PowerUpType.Laser)
            {
                _audio?.PlayLineClear(5, 4);
                _haptics?.LineClearPunch(5);
                _boardView.PlayPlacementFeedback(null, result.ClearedCells, BlockPalette.AccentPurple, 0, 4);
                _hudView.ShowHypeCallout("LASER BLAST!", "LINE VAPORIZED!", BlockPalette.AccentPurple);
                _voice?.Speak("Laser blast!", 1.15f, 1.06f);
            }
        }

        private void HandleBuyPowerUpWithCoins(PowerUpType type)
        {
            int price = SaveService.GetPowerUpPrice(type);
            if (SaveService.TrySpendCoins(price))
            {
                SaveService.AddPowerUp(type, 1);
                _audio?.PlayGem();
                _haptics?.PlaceTick();
                RefreshAllViews();
                _hudView.ShowRewardPopup(
                    "PURCHASED!",
                    "+1 " + type.ToString().ToUpperInvariant(),
                    BlockPalette.AccentCyan,
                    _hudView.GetPowerUpIcon(type));
            }
            else
            {
                _hudView.ShowRewardPopup(
                    "NEED MORE COINS",
                    "WATCH AD FOR +" + SaveService.WatchAdCoinsReward + " FREE COINS!",
                    BlockPalette.AccentGold,
                    _hudView.ShopIcon);
            }
        }

        private void HandleWatchAdForPowerUp(PowerUpType type)
        {
            _adMob?.ShowRewardedAd(
                onRewardEarned: () =>
                {
                    SaveService.AddPowerUp(type, 1);
                    _audio?.PlayVictory();
                    _haptics?.VictoryPulse();
                    RefreshAllViews();
                    _hudView.ShowRewardPopup(
                        "REWARD CLAIMED!",
                        "+1 FREE " + type.ToString().ToUpperInvariant(),
                        BlockPalette.AccentGold,
                        _hudView.GetPowerUpIcon(type));
                    _voice?.Speak("Reward claimed!", 1.10f, 1.05f);
                },
                onFailedOrClosedEarly: reason =>
                {
                    _hudView.ShowRewardPopup(
                        "NO REWARD YET",
                        reason,
                        new Color(1f, 0.45f, 0.35f, 1f),
                        _hudView.GetPowerUpIcon(type));
                });
        }

        private void HandleWatchAdForCoins()
        {
            _adMob?.ShowRewardedAd(
                onRewardEarned: () =>
                {
                    SaveService.AddCoins(SaveService.WatchAdCoinsReward);
                    _audio?.PlayVictory();
                    _haptics?.VictoryPulse();
                    RefreshAllViews();
                    _hudView.ShowRewardPopup(
                        "REWARD CLAIMED!",
                        "+" + SaveService.WatchAdCoinsReward + " FREE COINS",
                        BlockPalette.AccentGold,
                        _hudView.ShopIcon);
                    _voice?.Speak("Bonus coins!", 1.12f, 1.05f);
                },
                onFailedOrClosedEarly: reason =>
                {
                    _hudView.ShowRewardPopup(
                        "NO REWARD YET",
                        reason,
                        new Color(1f, 0.45f, 0.35f, 1f),
                        _hudView.ShopIcon);
                });
        }

        private void HandleReviveRequested()
        {
            if (!_engine.CanRevive || _adMob == null)
            {
                return;
            }

            _adMob.ShowRewardedRevive(
                onRewardEarned: () =>
                {
                    var cleared = _engine.ReviveFromGameOver();
                    RefreshAllViews();
                    _audio?.PlayVictory();
                    _haptics?.VictoryPulse();
                    _boardView.PlayPlacementFeedback(null, cleared, BlockPalette.AccentGold, 0, 2);
                    _hudView.ShowHypeCallout("REVIVED!", "KEEP GOING!", BlockPalette.AccentGold);
                    _voice?.Speak("Back in action!", 1.10f, 1.05f);
                },
                onFailedOrClosedEarly: reason =>
                {
                    _hudView.ShowRewardPopup(
                        "REVIVE CANCELLED",
                        reason,
                        new Color(1f, 0.45f, 0.35f, 1f));
                });
        }

        private void ProceedToNextLevel()
        {
            _adMob?.NotifyRoundEndedAndMaybeShowInterstitial();

            if (_engine.CurrentLevel != null && _engine.CurrentLevel.LevelNumber < LevelCatalog.TotalLevels)
            {
                _engine.StartAdventureLevel(_engine.CurrentLevel.LevelNumber + 1);
            }
            else
            {
                _engine.StartClassicGame();
            }

            RefreshAllViews();
        }

        private void RestartGame()
        {
            if (_engine.IsGameOver || _engine.IsLevelCompleted)
            {
                _adMob?.NotifyRoundEndedAndMaybeShowInterstitial();
            }

            _engine.StartNewGame();
            RefreshAllViews();
        }

        private void RefreshAllViews()
        {
            _boardView.RenderBoard(_engine.Board);

            if (_engine.CurrentMode == GameMode.Adventure && _engine.CurrentLevel != null)
            {
                _hudView.UpdateAdventureHud(_engine.CurrentLevel, _engine.GetCurrentGoalProgress(), _engine.Scoring.Score);
                bool hasNext = _engine.CurrentLevel.LevelNumber < LevelCatalog.TotalLevels;
                _hudView.SetVictoryVisible(_engine.IsLevelCompleted, _engine.CurrentLevel, _engine.Scoring.Score, hasNext);
            }
            else
            {
                _hudView.UpdateClassicHud(_engine.Scoring.Score, _engine.Scoring.HighScore);
                _hudView.SetVictoryVisible(false, null, 0, false);
            }

            bool canRevive = _engine.CanRevive && (_adMob == null || _adMob.IsRewardedReady);
            _hudView.SetGameOverVisible(_engine.IsGameOver, _engine.Scoring.Score, _engine.Scoring.HighScore, canRevive);
            _hudView.UpdateInventoryAndCoins(
                SaveService.GetCoins(),
                SaveService.GetPowerUpCount(PowerUpType.Reroll),
                SaveService.GetPowerUpCount(PowerUpType.Bomb),
                SaveService.GetPowerUpCount(PowerUpType.Laser));
            _hudView.RefreshLevelSelect(
                _unlockedLevel,
                _engine.CurrentMode,
                _engine.CurrentLevel != null ? _engine.CurrentLevel.LevelNumber : 0);

            for (int i = 0; i < BlockBlastEngine.TraySize; i++)
            {
                BlockShape piece = _engine.GetTrayPiece(i);
                bool placeable = _engine.CanPlaceTrayPiece(i);
                _trayViews[i].SetShape(piece, placeable);
            }
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
