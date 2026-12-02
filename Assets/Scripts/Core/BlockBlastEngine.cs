using System;
using System.Collections.Generic;

namespace BlockBlast.Core
{
    public readonly struct PlacementPreview
    {
        public bool IsValid { get; }
        public IReadOnlyList<GridPosition> Cells { get; }
        public ClearPreview LinesToClear { get; }

        public PlacementPreview(bool isValid, IReadOnlyList<GridPosition> cells, ClearPreview linesToClear)
        {
            IsValid = isValid;
            Cells = cells;
            LinesToClear = linesToClear;
        }
    }

    public readonly struct PlacementResult
    {
        public bool Succeeded { get; }
        public int SlotIndex { get; }
        public BlockShape PlacedShape { get; }
        public IReadOnlyList<GridPosition> PlacedCells { get; }
        public ClearPreview ClearedLines { get; }
        public IReadOnlyList<GridPosition> ClearedCells { get; }
        public int GemsCollectedThisTurn { get; }
        public ScoreDelta ScoreDelta { get; }
        public bool TrayRefilled { get; }
        public bool IsLevelCompleted { get; }
        public bool IsGameOver { get; }

        public PlacementResult(
            bool succeeded,
            int slotIndex,
            BlockShape placedShape,
            IReadOnlyList<GridPosition> placedCells,
            ClearPreview clearedLines,
            IReadOnlyList<GridPosition> clearedCells,
            int gemsCollectedThisTurn,
            ScoreDelta scoreDelta,
            bool trayRefilled,
            bool isLevelCompleted,
            bool isGameOver)
        {
            Succeeded = succeeded;
            SlotIndex = slotIndex;
            PlacedShape = placedShape;
            PlacedCells = placedCells;
            ClearedLines = clearedLines;
            ClearedCells = clearedCells;
            GemsCollectedThisTurn = gemsCollectedThisTurn;
            ScoreDelta = scoreDelta;
            TrayRefilled = trayRefilled;
            IsLevelCompleted = isLevelCompleted;
            IsGameOver = isGameOver;
        }

        public static PlacementResult Failed(int slotIndex)
        {
            return new PlacementResult(
                false,
                slotIndex,
                null,
                Array.Empty<GridPosition>(),
                new ClearPreview(Array.Empty<int>(), Array.Empty<int>()),
                Array.Empty<GridPosition>(),
                0,
                default,
                false,
                false,
                false);
        }
    }

    public sealed class BlockBlastEngine
    {
        public const int TraySize = 3;

        public BoardGrid Board { get; }
        public ScoreSystem Scoring { get; }
        public GameMode CurrentMode { get; private set; }
        public LevelDefinition CurrentLevel { get; private set; }
        public int GemsCollected { get; private set; }
        public bool IsLevelCompleted { get; private set; }
        public bool IsGameOver { get; private set; }
        public bool HasUsedRevive { get; private set; }

        private readonly TrayGenerator _trayGenerator;
        private readonly BlockShape[] _tray = new BlockShape[TraySize];

        public BlockBlastEngine(int boardSize = BoardGrid.DefaultSize, int initialHighScore = 0, int? seed = null)
        {
            Board = new BoardGrid(boardSize);
            Scoring = new ScoreSystem(initialHighScore);
            _trayGenerator = new TrayGenerator(BlockShapeCatalog.All, seed);
            StartClassicGame();
        }

        public BlockShape GetTrayPiece(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= TraySize)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
            }

            return _tray[slotIndex];
        }

        public bool CanPlaceTrayPiece(int slotIndex)
        {
            if (IsLevelCompleted || IsGameOver || slotIndex < 0 || slotIndex >= TraySize)
            {
                return false;
            }

            BlockShape shape = _tray[slotIndex];
            return shape != null && Board.CanPlaceAnywhere(shape);
        }

        public void StartNewGame()
        {
            if (CurrentMode == GameMode.Adventure && CurrentLevel != null)
            {
                StartAdventureLevel(CurrentLevel.LevelNumber);
            }
            else
            {
                StartClassicGame();
            }
        }

        public void StartClassicGame()
        {
            CurrentMode = GameMode.Classic;
            CurrentLevel = null;
            Board.Reset();
            Scoring.ResetRun();
            GemsCollected = 0;
            IsLevelCompleted = false;
            IsGameOver = false;
            HasUsedRevive = false;
            RefillTray();
            UpdateEndState();
        }

        public void StartAdventureLevel(int levelNumber)
        {
            LevelDefinition level = LevelCatalog.GetLevel(levelNumber);
            CurrentMode = GameMode.Adventure;
            CurrentLevel = level;
            Board.LoadPattern(level.InitialBoardPattern);
            Scoring.ResetRun();
            GemsCollected = 0;
            IsLevelCompleted = false;
            IsGameOver = false;
            HasUsedRevive = false;
            RefillTray();
            UpdateEndState();
        }

        public bool CanRevive => IsGameOver && !IsLevelCompleted && !HasUsedRevive;

        public IReadOnlyList<GridPosition> ReviveFromGameOver()
        {
            if (!CanRevive)
            {
                return Array.Empty<GridPosition>();
            }

            HasUsedRevive = true;
            // Clear center 4x4 non-gem blocks to open breathing room and deal a fresh placeable tray
            int start = Math.Max(0, (Board.Size / 2) - 2);
            int end = Math.Min(Board.Size - 1, start + 3);
            IReadOnlyList<GridPosition> cleared = Board.ClearCenterAreaForRevive(start, end, start, end);
            RefillTray();
            UpdateEndState();
            return cleared;
        }

        public PowerUpResult UsePowerUp(PowerUpType type)
        {
            if (IsGameOver || IsLevelCompleted)
            {
                return PowerUpResult.Failed(type);
            }

            switch (type)
            {
                case PowerUpType.Reroll:
                    RefillTray();
                    UpdateEndState();
                    return new PowerUpResult(true, type, Array.Empty<GridPosition>(), 0, IsLevelCompleted);

                case PowerUpType.Bomb:
                {
                    ClearLinesResult blast = Board.BlastDensest3x3();
                    if (blast.ClearedCells.Count == 0)
                    {
                        return PowerUpResult.Failed(type);
                    }

                    GemsCollected += blast.GemsCollected;
                    Scoring.ApplyTurn(0, 1, Board.IsEmpty());
                    UpdateEndState();
                    return new PowerUpResult(true, type, blast.ClearedCells, blast.GemsCollected, IsLevelCompleted);
                }

                case PowerUpType.Laser:
                {
                    ClearLinesResult laser = Board.BlastDensestLine();
                    if (laser.ClearedCells.Count == 0)
                    {
                        return PowerUpResult.Failed(type);
                    }

                    GemsCollected += laser.GemsCollected;
                    Scoring.ApplyTurn(0, 1, Board.IsEmpty());
                    UpdateEndState();
                    return new PowerUpResult(true, type, laser.ClearedCells, laser.GemsCollected, IsLevelCompleted);
                }

                default:
                    return PowerUpResult.Failed(type);
            }
        }

        public int GetCurrentGoalProgress()
        {
            if (CurrentMode != GameMode.Adventure || CurrentLevel == null)
            {
                return Scoring.Score;
            }

            switch (CurrentLevel.GoalType)
            {
                case LevelGoalType.CollectGems:
                    return GemsCollected;
                case LevelGoalType.ClearLines:
                    return Scoring.TotalLinesCleared;
                case LevelGoalType.ScoreTarget:
                default:
                    return Scoring.Score;
            }
        }

        public PlacementPreview PreviewPlacement(int slotIndex, int anchorRow, int anchorCol)
        {
            if (IsGameOver || IsLevelCompleted || slotIndex < 0 || slotIndex >= TraySize)
            {
                return new PlacementPreview(
                    false,
                    Array.Empty<GridPosition>(),
                    new ClearPreview(Array.Empty<int>(), Array.Empty<int>()));
            }

            BlockShape shape = _tray[slotIndex];
            if (shape == null || !Board.CanPlace(shape, anchorRow, anchorCol))
            {
                return new PlacementPreview(
                    false,
                    Array.Empty<GridPosition>(),
                    new ClearPreview(Array.Empty<int>(), Array.Empty<int>()));
            }

            var targetCells = new GridPosition[shape.Cells.Count];
            for (int i = 0; i < shape.Cells.Count; i++)
            {
                targetCells[i] = new GridPosition(anchorRow + shape.Cells[i].Row, anchorCol + shape.Cells[i].Col);
            }

            ClearPreview clearPreview = Board.PreviewCompletedLines(shape, anchorRow, anchorCol);
            return new PlacementPreview(true, targetCells, clearPreview);
        }

        public bool TryPlaceTrayPiece(int slotIndex, int anchorRow, int anchorCol, out PlacementResult result)
        {
            if (IsGameOver || IsLevelCompleted || slotIndex < 0 || slotIndex >= TraySize)
            {
                result = PlacementResult.Failed(slotIndex);
                return false;
            }

            BlockShape shape = _tray[slotIndex];
            if (shape == null || !Board.CanPlace(shape, anchorRow, anchorCol))
            {
                result = PlacementResult.Failed(slotIndex);
                return false;
            }

            IReadOnlyList<GridPosition> placedCells = Board.Place(shape, anchorRow, anchorCol);
            _tray[slotIndex] = null;

            ClearPreview completed = Board.FindCompletedLines();
            ClearLinesResult clearResult = completed.TotalLines > 0
                ? Board.ClearLinesWithGems(completed)
                : new ClearLinesResult(Array.Empty<GridPosition>(), 0);

            GemsCollected += clearResult.GemsCollected;

            bool boardEmpty = completed.TotalLines > 0 && Board.IsEmpty();
            ScoreDelta scoreDelta = Scoring.ApplyTurn(placedCells.Count, completed.TotalLines, boardEmpty);

            bool trayRefilled = false;
            if (!CheckAdventureVictory() && IsTrayEmpty())
            {
                RefillTray();
                trayRefilled = true;
            }

            UpdateEndState();

            result = new PlacementResult(
                true,
                slotIndex,
                shape,
                placedCells,
                completed,
                clearResult.ClearedCells,
                clearResult.GemsCollected,
                scoreDelta,
                trayRefilled,
                IsLevelCompleted,
                IsGameOver);
            return true;
        }

        private bool IsTrayEmpty()
        {
            for (int i = 0; i < TraySize; i++)
            {
                if (_tray[i] != null)
                {
                    return false;
                }
            }

            return true;
        }

        private void RefillTray()
        {
            BlockShape[] nextPieces = _trayGenerator.GenerateTray(Board, TraySize);
            for (int i = 0; i < TraySize; i++)
            {
                _tray[i] = nextPieces[i];
            }
        }

        private bool CheckAdventureVictory()
        {
            if (CurrentMode != GameMode.Adventure || CurrentLevel == null)
            {
                return false;
            }

            return GetCurrentGoalProgress() >= CurrentLevel.TargetValue;
        }

        private void UpdateEndState()
        {
            if (CheckAdventureVictory())
            {
                IsLevelCompleted = true;
                IsGameOver = false;
                return;
            }

            IsLevelCompleted = false;
            for (int i = 0; i < TraySize; i++)
            {
                if (_tray[i] != null && Board.CanPlaceAnywhere(_tray[i]))
                {
                    IsGameOver = false;
                    return;
                }
            }

            IsGameOver = true;
        }
    }
}
