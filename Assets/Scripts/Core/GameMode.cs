using System;

namespace BlockBlast.Core
{
    public enum GameMode
    {
        Classic = 0,
        Adventure = 1
    }

    public enum LevelGoalType
    {
        CollectGems = 0,
        ScoreTarget = 1,
        ClearLines = 2
    }

    public sealed class LevelDefinition
    {
        public int LevelNumber { get; }
        public string Title { get; }
        public LevelGoalType GoalType { get; }
        public int TargetValue { get; }
        public string[] InitialBoardPattern { get; }

        public LevelDefinition(
            int levelNumber,
            string title,
            LevelGoalType goalType,
            int targetValue,
            string[] initialBoardPattern)
        {
            if (levelNumber <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(levelNumber));
            }

            if (targetValue <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(targetValue));
            }

            if (initialBoardPattern == null || initialBoardPattern.Length != BoardGrid.DefaultSize)
            {
                throw new ArgumentException("InitialBoardPattern must have exactly 8 rows.", nameof(initialBoardPattern));
            }

            for (int r = 0; r < initialBoardPattern.Length; r++)
            {
                if (initialBoardPattern[r] == null || initialBoardPattern[r].Length != BoardGrid.DefaultSize)
                {
                    throw new ArgumentException("Row " + r + " must have exactly 8 columns.", nameof(initialBoardPattern));
                }
            }

            LevelNumber = levelNumber;
            Title = string.IsNullOrWhiteSpace(title) ? "Level " + levelNumber : title;
            GoalType = goalType;
            TargetValue = targetValue;
            InitialBoardPattern = initialBoardPattern;
        }
    }
}
