using System.Collections.Generic;

namespace BlockBlast.Core
{
    public static class BlockShapeCatalog
    {
        public const int PaletteSize = 7;

        public static IReadOnlyList<BlockShape> All { get; } = CreateDefaultCatalog();

        private static IReadOnlyList<BlockShape> CreateDefaultCatalog()
        {
            return new List<BlockShape>
            {
                // Single & lines
                Create("dot_1x1", new[] { "X" }, 1, 8),
                Create("line_1x2", new[] { "XX" }, 2, 12),
                Create("line_2x1", new[] { "X", "X" }, 2, 12),
                Create("line_1x3", new[] { "XXX" }, 3, 14),
                Create("line_3x1", new[] { "X", "X", "X" }, 3, 14),
                Create("line_1x4", new[] { "XXXX" }, 4, 10),
                Create("line_4x1", new[] { "X", "X", "X", "X" }, 4, 10),
                Create("line_1x5", new[] { "XXXXX" }, 5, 6),
                Create("line_5x1", new[] { "X", "X", "X", "X", "X" }, 5, 6),

                // Squares & rectangles
                Create("square_2x2", new[]
                {
                    "XX",
                    "XX"
                }, 6, 14),
                Create("square_3x3", new[]
                {
                    "XXX",
                    "XXX",
                    "XXX"
                }, 7, 5),
                Create("rect_2x3", new[]
                {
                    "XXX",
                    "XXX"
                }, 1, 7),
                Create("rect_3x2", new[]
                {
                    "XX",
                    "XX",
                    "XX"
                }, 1, 7),

                // Small 2x2 corners (3 cells)
                Create("corner_2x2_tl", new[]
                {
                    "XX",
                    "X."
                }, 2, 10),
                Create("corner_2x2_tr", new[]
                {
                    "XX",
                    ".X"
                }, 2, 10),
                Create("corner_2x2_bl", new[]
                {
                    "X.",
                    "XX"
                }, 2, 10),
                Create("corner_2x2_br", new[]
                {
                    ".X",
                    "XX"
                }, 2, 10),

                // Big 3x3 corners (5 cells)
                Create("corner_3x3_tl", new[]
                {
                    "XXX",
                    "X..",
                    "X.."
                }, 3, 6),
                Create("corner_3x3_tr", new[]
                {
                    "XXX",
                    "..X",
                    "..X"
                }, 3, 6),
                Create("corner_3x3_bl", new[]
                {
                    "X..",
                    "X..",
                    "XXX"
                }, 3, 6),
                Create("corner_3x3_br", new[]
                {
                    "..X",
                    "..X",
                    "XXX"
                }, 3, 6),

                // L & J tetrominoes
                Create("l_down", new[]
                {
                    "X.",
                    "X.",
                    "XX"
                }, 4, 9),
                Create("j_down", new[]
                {
                    ".X",
                    ".X",
                    "XX"
                }, 4, 9),
                Create("l_right", new[]
                {
                    "XXX",
                    "X.."
                }, 4, 9),
                Create("j_left", new[]
                {
                    "XXX",
                    "..X"
                }, 4, 9),

                // T tetrominoes
                Create("t_up", new[]
                {
                    ".X.",
                    "XXX"
                }, 5, 9),
                Create("t_down", new[]
                {
                    "XXX",
                    ".X."
                }, 5, 9),
                Create("t_left", new[]
                {
                    ".X",
                    "XX",
                    ".X"
                }, 5, 9),
                Create("t_right", new[]
                {
                    "X.",
                    "XX",
                    "X."
                }, 5, 9),

                // S & Z tetrominoes
                Create("s_horiz", new[]
                {
                    ".XX",
                    "XX."
                }, 6, 7),
                Create("z_horiz", new[]
                {
                    "XX.",
                    ".XX"
                }, 7, 7),
                Create("s_vert", new[]
                {
                    "X.",
                    "XX",
                    ".X"
                }, 6, 7),
                Create("z_vert", new[]
                {
                    ".X",
                    "XX",
                    "X."
                }, 7, 7)
            };
        }

        private static BlockShape Create(string id, string[] pattern, int colorId, int weight)
        {
            var cells = new List<GridPosition>();
            for (int r = 0; r < pattern.Length; r++)
            {
                string line = pattern[r];
                for (int c = 0; c < line.Length; c++)
                {
                    if (line[c] == 'X')
                    {
                        cells.Add(new GridPosition(r, c));
                    }
                }
            }

            return new BlockShape(id, cells, colorId, weight);
        }
    }
}
