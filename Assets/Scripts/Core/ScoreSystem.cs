using System;

namespace BlockBlast.Core
{
    public readonly struct ScoreDelta
    {
        public int PlacementPoints { get; }
        public int ClearPoints { get; }
        public int AllClearBonus { get; }
        public int TotalAdded => PlacementPoints + ClearPoints + AllClearBonus;
        public int NewComboCount { get; }
        public bool IsNewHighScore { get; }

        public ScoreDelta(
            int placementPoints,
            int clearPoints,
            int allClearBonus,
            int newComboCount,
            bool isNewHighScore)
        {
            PlacementPoints = placementPoints;
            ClearPoints = clearPoints;
            AllClearBonus = allClearBonus;
            NewComboCount = newComboCount;
            IsNewHighScore = isNewHighScore;
        }
    }

    public sealed class ScoreSystem
    {
        public const int BasePointsPerLine = 10;
        public const int AllClearBonusPoints = 300;
        public const int ComboGraceMoves = 3;

        public int Score { get; private set; }
        public int HighScore { get; private set; }
        public int ComboCount { get; private set; }
        public int TotalLinesCleared { get; private set; }
        public int MovesSinceClear { get; private set; }

        public ScoreSystem(int initialHighScore = 0)
        {
            HighScore = Math.Max(0, initialHighScore);
        }

        public void ResetRun()
        {
            Score = 0;
            ComboCount = 0;
            TotalLinesCleared = 0;
            MovesSinceClear = 0;
        }

        public ScoreDelta ApplyTurn(int placedCells, int linesCleared, bool boardEmptyAfterClear)
        {
            if (placedCells < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(placedCells));
            }

            if (linesCleared < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(linesCleared));
            }

            int placementPoints = placedCells;
            int clearPoints = 0;
            int allClearBonus = 0;

            if (linesCleared > 0)
            {
                ComboCount++;
                MovesSinceClear = 0;
                TotalLinesCleared += linesCleared;

                // Quadratic multi-line reward scaled by combo streak
                int multiLineFactor = linesCleared * (linesCleared + 1) / 2;
                clearPoints = BasePointsPerLine * multiLineFactor * ComboCount;

                if (boardEmptyAfterClear)
                {
                    allClearBonus = AllClearBonusPoints;
                }
            }
            else
            {
                MovesSinceClear++;
                if (ShouldBreakCombo())
                {
                    ComboCount = 0;
                }
            }

            int previousHigh = HighScore;
            Score += placementPoints + clearPoints + allClearBonus;

            bool isNewHigh = false;
            if (Score > HighScore)
            {
                HighScore = Score;
                isNewHigh = Score > previousHigh;
            }

            return new ScoreDelta(placementPoints, clearPoints, allClearBonus, ComboCount, isNewHigh);
        }

        // Called after a placement that cleared nothing. MovesSinceClear already counts it.
        private bool ShouldBreakCombo()
        {
            // TODO(human): decide when a combo streak dies (see ComboGraceMoves, MovesSinceClear, ComboCount).
            return true;
        }
    }
}
