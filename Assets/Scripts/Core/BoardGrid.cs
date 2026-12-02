using System;
using System.Collections.Generic;

namespace BlockBlast.Core
{
    public readonly struct ClearPreview
    {
        public IReadOnlyList<int> Rows { get; }
        public IReadOnlyList<int> Cols { get; }

        public int TotalLines => Rows.Count + Cols.Count;

        public ClearPreview(IReadOnlyList<int> rows, IReadOnlyList<int> cols)
        {
            Rows = rows;
            Cols = cols;
        }
    }

    public readonly struct ClearLinesResult
    {
        public IReadOnlyList<GridPosition> ClearedCells { get; }
        public int GemsCollected { get; }

        public ClearLinesResult(IReadOnlyList<GridPosition> clearedCells, int gemsCollected)
        {
            ClearedCells = clearedCells;
            GemsCollected = gemsCollected;
        }
    }

    public sealed class BoardGrid
    {
        public const int DefaultSize = 8;

        public int Size { get; }
        private readonly int[,] _cells;
        private readonly int[,] _gems;

        public BoardGrid(int size = DefaultSize)
        {
            if (size <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(size), "Board size must be positive.");
            }

            Size = size;
            _cells = new int[size, size];
            _gems = new int[size, size];
        }

        public int GetCell(int row, int col)
        {
            if (!IsInBounds(row, col))
            {
                throw new ArgumentOutOfRangeException("Cell out of bounds: (" + row + ", " + col + ")");
            }

            return _cells[row, col];
        }

        public int GetGem(int row, int col)
        {
            if (!IsInBounds(row, col))
            {
                throw new ArgumentOutOfRangeException("Cell out of bounds: (" + row + ", " + col + ")");
            }

            return _gems[row, col];
        }

        public bool HasGem(int row, int col)
        {
            return GetGem(row, col) > 0;
        }

        public int RemainingGemCount
        {
            get
            {
                int count = 0;
                for (int r = 0; r < Size; r++)
                {
                    for (int c = 0; c < Size; c++)
                    {
                        if (_gems[r, c] > 0)
                        {
                            count++;
                        }
                    }
                }

                return count;
            }
        }

        public bool IsInBounds(int row, int col)
        {
            return row >= 0 && row < Size && col >= 0 && col < Size;
        }

        public bool IsEmpty()
        {
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    if (_cells[r, c] != 0)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        public int OccupiedCount
        {
            get
            {
                int count = 0;
                for (int r = 0; r < Size; r++)
                {
                    for (int c = 0; c < Size; c++)
                    {
                        if (_cells[r, c] != 0)
                        {
                            count++;
                        }
                    }
                }

                return count;
            }
        }

        public void Reset()
        {
            Array.Clear(_cells, 0, _cells.Length);
            Array.Clear(_gems, 0, _gems.Length);
        }

        public int LoadPattern(string[] pattern)
        {
            if (pattern == null || pattern.Length != Size)
            {
                throw new ArgumentException("Pattern row count must match board size.", nameof(pattern));
            }

            Reset();
            int gemCount = 0;

            for (int r = 0; r < Size; r++)
            {
                string rowText = pattern[r];
                if (rowText == null || rowText.Length != Size)
                {
                    throw new ArgumentException("Pattern column count must match board size at row " + r, nameof(pattern));
                }

                for (int c = 0; c < Size; c++)
                {
                    char ch = rowText[c];
                    if (ch >= '1' && ch <= '7')
                    {
                        _cells[r, c] = ch - '0';
                    }
                    else if (ch >= 'A' && ch <= 'G')
                    {
                        int id = (ch - 'A') + 1;
                        _cells[r, c] = id;
                        _gems[r, c] = id;
                        gemCount++;
                    }
                }
            }

            return gemCount;
        }

        public bool CanPlace(BlockShape shape, int anchorRow, int anchorCol)
        {
            if (shape == null)
            {
                return false;
            }

            for (int i = 0; i < shape.Cells.Count; i++)
            {
                int r = anchorRow + shape.Cells[i].Row;
                int c = anchorCol + shape.Cells[i].Col;
                if (!IsInBounds(r, c) || _cells[r, c] != 0)
                {
                    return false;
                }
            }

            return true;
        }

        public bool CanPlaceAnywhere(BlockShape shape)
        {
            if (shape == null)
            {
                return false;
            }

            int maxRow = Size - shape.Height;
            int maxCol = Size - shape.Width;
            for (int r = 0; r <= maxRow; r++)
            {
                for (int c = 0; c <= maxCol; c++)
                {
                    if (CanPlace(shape, r, c))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public IReadOnlyList<GridPosition> Place(BlockShape shape, int anchorRow, int anchorCol)
        {
            if (!CanPlace(shape, anchorRow, anchorCol))
            {
                throw new InvalidOperationException("Cannot place shape at (" + anchorRow + ", " + anchorCol + ").");
            }

            var placed = new GridPosition[shape.Cells.Count];
            for (int i = 0; i < shape.Cells.Count; i++)
            {
                int r = anchorRow + shape.Cells[i].Row;
                int c = anchorCol + shape.Cells[i].Col;
                _cells[r, c] = shape.ColorId;
                placed[i] = new GridPosition(r, c);
            }

            return placed;
        }

        public ClearPreview FindCompletedLines()
        {
            var fullRows = new List<int>();
            var fullCols = new List<int>();

            for (int r = 0; r < Size; r++)
            {
                bool rowFull = true;
                for (int c = 0; c < Size; c++)
                {
                    if (_cells[r, c] == 0)
                    {
                        rowFull = false;
                        break;
                    }
                }

                if (rowFull)
                {
                    fullRows.Add(r);
                }
            }

            for (int c = 0; c < Size; c++)
            {
                bool colFull = true;
                for (int r = 0; r < Size; r++)
                {
                    if (_cells[r, c] == 0)
                    {
                        colFull = false;
                        break;
                    }
                }

                if (colFull)
                {
                    fullCols.Add(c);
                }
            }

            return new ClearPreview(fullRows, fullCols);
        }

        public ClearPreview PreviewCompletedLines(BlockShape shape, int anchorRow, int anchorCol)
        {
            if (!CanPlace(shape, anchorRow, anchorCol))
            {
                return new ClearPreview(Array.Empty<int>(), Array.Empty<int>());
            }

            var rowCounts = new int[Size];
            var colCounts = new int[Size];

            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    if (_cells[r, c] != 0)
                    {
                        rowCounts[r]++;
                        colCounts[c]++;
                    }
                }
            }

            for (int i = 0; i < shape.Cells.Count; i++)
            {
                int r = anchorRow + shape.Cells[i].Row;
                int c = anchorCol + shape.Cells[i].Col;
                rowCounts[r]++;
                colCounts[c]++;
            }

            var fullRows = new List<int>();
            var fullCols = new List<int>();

            for (int i = 0; i < Size; i++)
            {
                if (rowCounts[i] == Size) fullRows.Add(i);
                if (colCounts[i] == Size) fullCols.Add(i);
            }

            return new ClearPreview(fullRows, fullCols);
        }

        public ClearLinesResult ClearLinesWithGems(ClearPreview lines)
        {
            var cleared = new List<GridPosition>();
            var visited = new bool[Size, Size];
            int gemsCollected = 0;

            for (int i = 0; i < lines.Rows.Count; i++)
            {
                int r = lines.Rows[i];
                for (int c = 0; c < Size; c++)
                {
                    if (!visited[r, c] && _cells[r, c] != 0)
                    {
                        visited[r, c] = true;
                        _cells[r, c] = 0;
                        if (_gems[r, c] > 0)
                        {
                            _gems[r, c] = 0;
                            gemsCollected++;
                        }
                        cleared.Add(new GridPosition(r, c));
                    }
                }
            }

            for (int i = 0; i < lines.Cols.Count; i++)
            {
                int c = lines.Cols[i];
                for (int r = 0; r < Size; r++)
                {
                    if (!visited[r, c] && _cells[r, c] != 0)
                    {
                        visited[r, c] = true;
                        _cells[r, c] = 0;
                        if (_gems[r, c] > 0)
                        {
                            _gems[r, c] = 0;
                            gemsCollected++;
                        }
                        cleared.Add(new GridPosition(r, c));
                    }
                }
            }

            return new ClearLinesResult(cleared, gemsCollected);
        }

        public IReadOnlyList<GridPosition> ClearLines(ClearPreview lines)
        {
            return ClearLinesWithGems(lines).ClearedCells;
        }

        public IReadOnlyList<GridPosition> ClearCenterAreaForRevive(int startRow, int endRow, int startCol, int endCol)
        {
            var cleared = new List<GridPosition>();
            for (int r = Math.Max(0, startRow); r <= Math.Min(Size - 1, endRow); r++)
            {
                for (int c = Math.Max(0, startCol); c <= Math.Min(Size - 1, endCol); c++)
                {
                    if (_cells[r, c] != 0 && _gems[r, c] == 0)
                    {
                        _cells[r, c] = 0;
                        cleared.Add(new GridPosition(r, c));
                    }
                }
            }

            return cleared;
        }

        public ClearLinesResult BlastDensest3x3()
        {
            int bestRow = -1;
            int bestCol = -1;
            int bestScore = 0;

            for (int cr = 0; cr < Size; cr++)
            {
                for (int cc = 0; cc < Size; cc++)
                {
                    int score = 0;
                    for (int r = Math.Max(0, cr - 1); r <= Math.Min(Size - 1, cr + 1); r++)
                    {
                        for (int c = Math.Max(0, cc - 1); c <= Math.Min(Size - 1, cc + 1); c++)
                        {
                            if (_cells[r, c] != 0)
                            {
                                // Prioritize clusters with gems slightly higher
                                score += _gems[r, c] > 0 ? 3 : 1;
                            }
                        }
                    }

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestRow = cr;
                        bestCol = cc;
                    }
                }
            }

            if (bestScore == 0)
            {
                return new ClearLinesResult(Array.Empty<GridPosition>(), 0);
            }

            var cleared = new List<GridPosition>();
            int gemsCollected = 0;

            for (int r = Math.Max(0, bestRow - 1); r <= Math.Min(Size - 1, bestRow + 1); r++)
            {
                for (int c = Math.Max(0, bestCol - 1); c <= Math.Min(Size - 1, bestCol + 1); c++)
                {
                    if (_cells[r, c] != 0)
                    {
                        _cells[r, c] = 0;
                        if (_gems[r, c] > 0)
                        {
                            _gems[r, c] = 0;
                            gemsCollected++;
                        }
                        cleared.Add(new GridPosition(r, c));
                    }
                }
            }

            return new ClearLinesResult(cleared, gemsCollected);
        }

        public ClearLinesResult BlastDensestLine()
        {
            bool bestIsRow = true;
            int bestIndex = -1;
            int bestScore = 0;

            for (int r = 0; r < Size; r++)
            {
                int score = 0;
                for (int c = 0; c < Size; c++)
                {
                    if (_cells[r, c] != 0) score += _gems[r, c] > 0 ? 3 : 1;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestIsRow = true;
                    bestIndex = r;
                }
            }

            for (int c = 0; c < Size; c++)
            {
                int score = 0;
                for (int r = 0; r < Size; r++)
                {
                    if (_cells[r, c] != 0) score += _gems[r, c] > 0 ? 3 : 1;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestIsRow = false;
                    bestIndex = c;
                }
            }

            if (bestScore == 0 || bestIndex < 0)
            {
                return new ClearLinesResult(Array.Empty<GridPosition>(), 0);
            }

            ClearPreview target = bestIsRow
                ? new ClearPreview(new[] { bestIndex }, Array.Empty<int>())
                : new ClearPreview(Array.Empty<int>(), new[] { bestIndex });

            return ClearLinesWithGems(target);
        }
    }
}
