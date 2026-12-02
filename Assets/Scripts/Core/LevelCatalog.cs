using System;
using System.Collections.Generic;

namespace BlockBlast.Core
{
    public static class LevelCatalog
    {
        public static IReadOnlyList<LevelDefinition> All { get; } = CreateLevels();

        public static int TotalLevels => All.Count;

        public static LevelDefinition GetLevel(int levelNumber)
        {
            if (levelNumber < 1 || levelNumber > All.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(levelNumber), "Level must be between 1 and " + All.Count);
            }

            return All[levelNumber - 1];
        }

        // Pattern legend:
        // '.' = empty
        // '1'..'7' = pre-placed colored block
        // 'A'..'G' = pre-placed colored block (color 1..7) containing a collectible Gem
        private static IReadOnlyList<LevelDefinition> CreateLevels()
        {
            return new List<LevelDefinition>
            {
                // Level 1: Warm-up gem clear (4 gems)
                new LevelDefinition(1, "First Spark", LevelGoalType.CollectGems, 4, new[]
                {
                    "........",
                    "........",
                    "..A..B..",
                    "...11...",
                    "...11...",
                    "..C..D..",
                    "........",
                    "........"
                }),

                // Level 2: Score sprint on light frame
                new LevelDefinition(2, "Neon Gate", LevelGoalType.ScoreTarget, 350, new[]
                {
                    "22....22",
                    "2......2",
                    "........",
                    "...33...",
                    "...33...",
                    "........",
                    "2......2",
                    "22....22"
                }),

                // Level 3: Clear 4 lines with center diamond
                new LevelDefinition(3, "Crystal Core", LevelGoalType.ClearLines, 4, new[]
                {
                    "........",
                    "...44...",
                    "..4..4..",
                    ".4....4.",
                    ".4....4.",
                    "..4..4..",
                    "...44...",
                    "........"
                }),

                // Level 4: 6 gems in twin columns
                new LevelDefinition(4, "Twin Pillars", LevelGoalType.CollectGems, 6, new[]
                {
                    "........",
                    "..A..B..",
                    "..1..2..",
                    "..C..D..",
                    "..1..2..",
                    "..E..F..",
                    "........",
                    "........"
                }),

                // Level 5: Score 500 on diagonal ribbon
                new LevelDefinition(5, "Diagonal Rush", LevelGoalType.ScoreTarget, 500, new[]
                {
                    "55......",
                    ".55.....",
                    "..55....",
                    "...55...",
                    "....55..",
                    ".....55.",
                    "......55",
                    "........"
                }),

                // Level 6: 6 gems in corners & center
                new LevelDefinition(6, "Star Vault", LevelGoalType.CollectGems, 6, new[]
                {
                    "A......B",
                    ".3....3.",
                    "........",
                    "...CD...",
                    "...33...",
                    "........",
                    ".3....3.",
                    "E......F"
                }),

                // Level 7: Clear 6 lines on checkerboard
                new LevelDefinition(7, "Pixel Check", LevelGoalType.ClearLines, 6, new[]
                {
                    "........",
                    ".6.6.6..",
                    "..6.6.6.",
                    ".6.6.6..",
                    "..6.6.6.",
                    ".6.6.6..",
                    "........",
                    "........"
                }),

                // Level 8: 8 gems in cross formation
                new LevelDefinition(8, "Cyber Cross", LevelGoalType.CollectGems, 8, new[]
                {
                    "...A....",
                    "...1....",
                    "...B....",
                    "C1...1D.",
                    ".E1.1F..",
                    "...G....",
                    "...1....",
                    "...A...."
                }),

                // Level 9: Score 700 on twin boxes
                new LevelDefinition(9, "Dual Chambers", LevelGoalType.ScoreTarget, 700, new[]
                {
                    "........",
                    ".222....",
                    ".2.2....",
                    ".222....",
                    "....555.",
                    "....5.5.",
                    "....555.",
                    "........"
                }),

                // Level 10: 8 gems in outer ring
                new LevelDefinition(10, "Orbital Ring", LevelGoalType.CollectGems, 8, new[]
                {
                    ".A....B.",
                    "1.2222.1",
                    ".2....2.",
                    "C2....2D",
                    "E2....2F",
                    ".2....2.",
                    "1.2222.1",
                    ".G....A."
                }),

                // Level 11: Clear 8 lines on staircase
                new LevelDefinition(11, "Neon Stairs", LevelGoalType.ClearLines, 8, new[]
                {
                    "777.....",
                    ".777....",
                    "..777...",
                    "...777..",
                    "....777.",
                    ".....777",
                    "........",
                    "........"
                }),

                // Level 12: 9 gems in 3x3 grid
                new LevelDefinition(12, "Matrix Nine", LevelGoalType.CollectGems, 9, new[]
                {
                    "........",
                    ".A..B..C",
                    "........",
                    ".D..E..F",
                    "........",
                    ".G..A..B",
                    "........",
                    "..3..3.."
                }),

                // Level 13: Score 900 on X fortress
                new LevelDefinition(13, "X Fortress", LevelGoalType.ScoreTarget, 900, new[]
                {
                    "4......4",
                    ".4....4.",
                    "..4..4..",
                    "...44...",
                    "...44...",
                    "..4..4..",
                    ".4....4.",
                    "4......4"
                }),

                // Level 14: 10 gems in heart pattern
                new LevelDefinition(14, "Heart Circuit", LevelGoalType.CollectGems, 10, new[]
                {
                    "........",
                    ".AB..CD.",
                    "6..66..6",
                    "E......F",
                    ".6....6.",
                    "..G..A..",
                    "...BC...",
                    "........"
                }),

                // Level 15: Clear 10 lines on bars
                new LevelDefinition(15, "Laser Grid", LevelGoalType.ClearLines, 10, new[]
                {
                    "111..111",
                    "........",
                    "..2222..",
                    "3......3",
                    "3......3",
                    "..2222..",
                    "........",
                    "111..111"
                }),

                // Level 16: 10 gems in spiral
                new LevelDefinition(16, "Vortex Core", LevelGoalType.CollectGems, 10, new[]
                {
                    "A11111..",
                    ".....1B.",
                    ".C22.1..",
                    ".2.D.1E.",
                    ".2F..1..",
                    ".22221G.",
                    "........",
                    "..A..B.C"
                }),

                // Level 17: Score 1100 on hourglass
                new LevelDefinition(17, "Time Glass", LevelGoalType.ScoreTarget, 1100, new[]
                {
                    ".555555.",
                    "..5..5..",
                    "...55...",
                    "....5...",
                    "...5....",
                    "...55...",
                    "..5..5..",
                    ".555555."
                }),

                // Level 18: 12 gems in double diamond
                new LevelDefinition(18, "Prism Vault", LevelGoalType.CollectGems, 12, new[]
                {
                    "...AB...",
                    "..3..3..",
                    ".C....D.",
                    "E..33..A",
                    "B..33..E",
                    ".F....G.",
                    "..3..3..",
                    "...AB..."
                }),

                // Level 19: Clear 12 lines on citadel
                new LevelDefinition(19, "Dark Citadel", LevelGoalType.ClearLines, 12, new[]
                {
                    "66.66.66",
                    "6......6",
                    "..4444..",
                    "6.4..4.6",
                    "6.4..4.6",
                    "..4444..",
                    "6......6",
                    "66.66.66"
                }),

                // Level 20: Finale — 16 gems crown
                new LevelDefinition(20, "Neon Crown", LevelGoalType.CollectGems, 16, new[]
                {
                    "A..BC..D",
                    "77.77.77",
                    ".E....F.",
                    "..1GG1..",
                    "..1AA1..",
                    ".B....C.",
                    "77.77.77",
                    "D..EF..G"
                })
            };
        }
    }
}
