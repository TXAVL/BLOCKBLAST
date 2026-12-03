using System.Collections.Generic;

namespace BlockBlast.Core
{
    // Bitboard search: answers "can every piece of this tray still be placed, in some order?"
    public static class BoardSolver
    {
        private const int Side = 8;
        private const int DefaultNodeBudget = 20000;

        public static bool CanPlaceAll(BoardGrid board, IReadOnlyList<BlockShape> pieces, int nodeBudget = DefaultNodeBudget)
        {
            if (board == null || pieces == null || board.Size != Side)
            {
                return false;
            }

            ulong occupied = 0UL;
            for (int r = 0; r < Side; r++)
            {
                for (int c = 0; c < Side; c++)
                {
                    if (board.GetCell(r, c) != 0)
                    {
                        occupied |= 1UL << (r * Side + c);
                    }
                }
            }

            int remaining = (1 << pieces.Count) - 1;
            return Search(occupied, pieces, remaining, ref nodeBudget);
        }

        private static bool Search(ulong occupied, IReadOnlyList<BlockShape> pieces, int remaining, ref int budget)
        {
            if (remaining == 0)
            {
                return true;
            }

            for (int i = 0; i < pieces.Count; i++)
            {
                if ((remaining & (1 << i)) == 0)
                {
                    continue;
                }

                BlockShape shape = pieces[i];
                ulong mask = 0UL;
                for (int k = 0; k < shape.Cells.Count; k++)
                {
                    mask |= 1UL << (shape.Cells[k].Row * Side + shape.Cells[k].Col);
                }

                for (int r = 0; r <= Side - shape.Height; r++)
                {
                    for (int c = 0; c <= Side - shape.Width; c++)
                    {
                        ulong placed = mask << (r * Side + c);
                        if ((occupied & placed) != 0UL)
                        {
                            continue;
                        }

                        if (--budget < 0)
                        {
                            return false;
                        }

                        if (Search(ClearFullLines(occupied | placed), pieces, remaining & ~(1 << i), ref budget))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static ulong ClearFullLines(ulong occupied)
        {
            ulong toClear = 0UL;
            for (int i = 0; i < Side; i++)
            {
                ulong row = 0xFFUL << (i * Side);
                ulong col = 0x0101010101010101UL << i;
                if ((occupied & row) == row) toClear |= row;
                if ((occupied & col) == col) toClear |= col;
            }

            return occupied & ~toClear;
        }
    }
}
