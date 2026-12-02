using System;
using System.Collections.Generic;

namespace BlockBlast.Core
{
    public sealed class BlockShape
    {
        public string Id { get; }
        public int ColorId { get; }
        public int SpawnWeight { get; }
        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<GridPosition> Cells { get; }

        public int CellCount => Cells.Count;

        public BlockShape(string id, IReadOnlyList<GridPosition> cells, int colorId, int spawnWeight = 10)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Shape id cannot be empty.", nameof(id));
            }

            if (cells == null || cells.Count == 0)
            {
                throw new ArgumentException("Shape must contain at least one cell.", nameof(cells));
            }

            if (colorId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(colorId), "ColorId must be positive.");
            }

            if (spawnWeight <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(spawnWeight), "SpawnWeight must be positive.");
            }

            // Normalize offsets so minimum row and col are 0
            int minRow = int.MaxValue;
            int minCol = int.MaxValue;
            for (int i = 0; i < cells.Count; i++)
            {
                if (cells[i].Row < minRow) minRow = cells[i].Row;
                if (cells[i].Col < minCol) minCol = cells[i].Col;
            }

            var normalized = new GridPosition[cells.Count];
            int maxRow = 0;
            int maxCol = 0;
            for (int i = 0; i < cells.Count; i++)
            {
                int r = cells[i].Row - minRow;
                int c = cells[i].Col - minCol;
                normalized[i] = new GridPosition(r, c);
                if (r > maxRow) maxRow = r;
                if (c > maxCol) maxCol = c;
            }

            Id = id;
            ColorId = colorId;
            SpawnWeight = spawnWeight;
            Cells = normalized;
            Height = maxRow + 1;
            Width = maxCol + 1;
        }

        public BlockShape WithColor(int colorId)
        {
            return new BlockShape(Id, Cells, colorId, SpawnWeight);
        }
    }
}
