using System;
using System.Collections.Generic;

namespace BlockBlast.Core
{
    public sealed class TrayGenerator
    {
        private const int SolvableAttempts = 12;

        private readonly IReadOnlyList<BlockShape> _catalog;
        private readonly Random _random;
        private readonly int _totalWeight;

        public TrayGenerator(IReadOnlyList<BlockShape> catalog = null, int? seed = null)
        {
            _catalog = catalog ?? BlockShapeCatalog.All;
            if (_catalog.Count == 0)
            {
                throw new ArgumentException("Catalog cannot be empty.", nameof(catalog));
            }

            _random = seed.HasValue ? new Random(seed.Value) : new Random();

            int sum = 0;
            for (int i = 0; i < _catalog.Count; i++)
            {
                sum += _catalog[i].SpawnWeight;
            }
            _totalWeight = sum;
        }

        public BlockShape[] GenerateTray(BoardGrid board, int count = 3)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (count <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            var tray = new BlockShape[count];

            // Prefer a tray the player can fully place; deal the last roll if none is found.
            for (int attempt = 0; attempt < SolvableAttempts; attempt++)
            {
                RollTray(tray);
                if (BoardSolver.CanPlaceAll(board, tray))
                {
                    return tray;
                }
            }

            bool hasPlaceable = false;

            for (int i = 0; i < count; i++)
            {
                if (!hasPlaceable && board.CanPlaceAnywhere(tray[i]))
                {
                    hasPlaceable = true;
                }
            }

            // Anti-unfairness guarantee: if none of the generated pieces fit,
            // try replacing one slot with a placeable piece from the catalog.
            if (!hasPlaceable)
            {
                var placeable = new List<BlockShape>();
                for (int i = 0; i < _catalog.Count; i++)
                {
                    if (board.CanPlaceAnywhere(_catalog[i]))
                    {
                        placeable.Add(_catalog[i]);
                    }
                }

                if (placeable.Count > 0)
                {
                    int slot = _random.Next(0, count);
                    BlockShape fallback = placeable[_random.Next(0, placeable.Count)];
                    int color = _random.Next(1, BlockShapeCatalog.PaletteSize + 1);
                    tray[slot] = fallback.WithColor(color);
                }
            }

            return tray;
        }

        private void RollTray(BlockShape[] tray)
        {
            for (int i = 0; i < tray.Length; i++)
            {
                int color = _random.Next(1, BlockShapeCatalog.PaletteSize + 1);
                tray[i] = PickWeightedShape().WithColor(color);
            }
        }

        private BlockShape PickWeightedShape()
        {
            int roll = _random.Next(0, _totalWeight);
            int cumulative = 0;
            for (int i = 0; i < _catalog.Count; i++)
            {
                cumulative += _catalog[i].SpawnWeight;
                if (roll < cumulative)
                {
                    return _catalog[i];
                }
            }

            return _catalog[_catalog.Count - 1];
        }
    }
}
