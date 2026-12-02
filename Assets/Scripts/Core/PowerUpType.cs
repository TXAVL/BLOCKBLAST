using System;
using System.Collections.Generic;

namespace BlockBlast.Core
{
    public enum PowerUpType
    {
        Reroll = 0,
        Bomb = 1,
        Laser = 2
    }

    public readonly struct PowerUpResult
    {
        public bool Succeeded { get; }
        public PowerUpType Type { get; }
        public IReadOnlyList<GridPosition> ClearedCells { get; }
        public int GemsCollected { get; }
        public bool IsLevelCompleted { get; }

        public PowerUpResult(
            bool succeeded,
            PowerUpType type,
            IReadOnlyList<GridPosition> clearedCells,
            int gemsCollected,
            bool isLevelCompleted)
        {
            Succeeded = succeeded;
            Type = type;
            ClearedCells = clearedCells;
            GemsCollected = gemsCollected;
            IsLevelCompleted = isLevelCompleted;
        }

        public static PowerUpResult Failed(PowerUpType type)
        {
            return new PowerUpResult(false, type, Array.Empty<GridPosition>(), 0, false);
        }
    }
}
