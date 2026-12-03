using System;
using System.Collections.Generic;
using BlockBlast.Core;

namespace BlockBlast.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static int _failed;

        private static int Main()
        {
            Run("BlockShape_NormalizesOffsets", TestShapeNormalization);
            Run("BoardGrid_PlacementAndBounds", TestPlacementAndBounds);
            Run("BoardGrid_RowAndColClearAndIntersection", TestRowAndColClear);
            Run("BoardGrid_PreviewCompletedLinesDoesNotMutate", TestPreviewDoesNotMutate);
            Run("ScoreSystem_ComboMultiLineAndAllClear", TestScoringRules);
            Run("TrayGenerator_GuaranteesPlaceableWhenSpaceExists", TestTrayAntiUnfairness);
            Run("BoardSolver_UsesLineClearsToFitLaterPieces", TestSolverUsesLineClears);
            Run("TrayGenerator_DealsFullyPlaceableTrayOnCrowdedBoard", TestTraySolvableOnCrowdedBoard);
            Run("BlockBlastEngine_FullTurnRefillAndGameOver", TestEngineTurnAndGameOver);
            Run("LevelCatalog_All20LevelsValidAndPlayable", TestAll20AdventureLevels);
            Run("BoardGrid_GemCollectionOnLineClear", TestGemCollectionOnLineClear);
            Run("BlockBlastEngine_AdventureModeSwitchAndProgress", TestAdventureModeSwitchAndProgress);
            Run("BoardGrid_ReviveClearsCenterWithoutDeletingGems", TestRevivePreservesGems);
            Run("BlockBlastEngine_PowerUpsBombLaserAndReroll", TestPowerUps);

            Console.WriteLine();
            Console.WriteLine("TOTAL: " + (_passed + _failed) + " | PASSED: " + _passed + " | FAILED: " + _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("[FAIL] " + name + " -> " + ex.Message);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }

        private static void TestShapeNormalization()
        {
            var shape = new BlockShape(
                "offset_l",
                new[] { new GridPosition(2, 3), new GridPosition(3, 3), new GridPosition(3, 4) },
                2);

            Assert(shape.Width == 2, "Expected width 2, got " + shape.Width);
            Assert(shape.Height == 2, "Expected height 2, got " + shape.Height);
            Assert(shape.Cells[0] == new GridPosition(0, 0), "Expected normalized (0,0)");
            Assert(shape.Cells[2] == new GridPosition(1, 1), "Expected normalized (1,1)");
        }

        private static void TestPlacementAndBounds()
        {
            var board = new BoardGrid(8);
            var sq = new BlockShape("sq2", new[]
            {
                new GridPosition(0, 0), new GridPosition(0, 1),
                new GridPosition(1, 0), new GridPosition(1, 1)
            }, 3);

            Assert(board.CanPlace(sq, 0, 0), "Should place at (0,0)");
            Assert(board.CanPlace(sq, 6, 6), "Should place at (6,6)");
            Assert(!board.CanPlace(sq, 7, 6), "Should reject out of bounds row");
            Assert(!board.CanPlace(sq, 6, 7), "Should reject out of bounds col");
            Assert(!board.CanPlace(sq, -1, 0), "Should reject negative row");

            board.Place(sq, 2, 2);
            Assert(!board.CanPlace(sq, 2, 2), "Should reject overlapping placement");
            Assert(!board.CanPlace(sq, 3, 3), "Should reject partial overlap");
            Assert(board.OccupiedCount == 4, "Expected 4 occupied cells");
        }

        private static void TestRowAndColClear()
        {
            var board = new BoardGrid(4);
            var dot = new BlockShape("dot", new[] { new GridPosition(0, 0) }, 1);

            for (int c = 0; c < 4; c++)
            {
                if (c != 2) board.Place(dot, 1, c);
            }
            for (int r = 0; r < 4; r++)
            {
                if (r != 1) board.Place(dot, r, 2);
            }

            board.Place(dot, 1, 2);
            ClearPreview lines = board.FindCompletedLines();
            Assert(lines.Rows.Count == 1 && lines.Rows[0] == 1, "Expected row 1 completed");
            Assert(lines.Cols.Count == 1 && lines.Cols[0] == 2, "Expected col 2 completed");
            Assert(lines.TotalLines == 2, "Expected 2 total lines");

            IReadOnlyList<GridPosition> cleared = board.ClearLines(lines);
            Assert(cleared.Count == 7, "Expected 7 unique cleared cells, got " + cleared.Count);
            Assert(board.IsEmpty(), "Board should be empty after clearing cross");
        }

        private static void TestPreviewDoesNotMutate()
        {
            var board = new BoardGrid(4);
            var dot = new BlockShape("dot", new[] { new GridPosition(0, 0) }, 1);
            board.Place(dot, 0, 0);
            board.Place(dot, 0, 1);
            board.Place(dot, 0, 2);

            ClearPreview preview = board.PreviewCompletedLines(dot, 0, 3);
            Assert(preview.Rows.Count == 1 && preview.Rows[0] == 0, "Preview should detect row 0 clear");
            Assert(board.GetCell(0, 3) == 0, "Preview must not mutate board state");
        }

        private static void TestScoringRules()
        {
            var scoring = new ScoreSystem(0);

            ScoreDelta d1 = scoring.ApplyTurn(4, 1, false);
            Assert(d1.TotalAdded == 14, "Expected 14, got " + d1.TotalAdded);
            Assert(scoring.ComboCount == 1, "Expected combo 1");

            ScoreDelta d2 = scoring.ApplyTurn(3, 2, true);
            Assert(d2.ClearPoints == 60, "Expected 60 clear points, got " + d2.ClearPoints);
            Assert(d2.AllClearBonus == 300, "Expected 300 all-clear bonus");
            Assert(d2.TotalAdded == 363, "Expected 363, got " + d2.TotalAdded);
            Assert(scoring.Score == 377, "Expected total score 377, got " + scoring.Score);

            ScoreDelta d3 = scoring.ApplyTurn(2, 0, false);
            Assert(d3.TotalAdded == 2, "Expected 2 placement points");
            Assert(scoring.HighScore == 379, "Expected HighScore 379");

            for (int i = 1; i < ScoreSystem.ComboGraceMoves; i++)
            {
                scoring.ApplyTurn(1, 0, false);
            }

            Assert(scoring.ComboCount == 0, "Combo must be gone after the grace window");
        }

        private static void TestTrayAntiUnfairness()
        {
            var board = new BoardGrid(4);
            var dot = new BlockShape("dot", new[] { new GridPosition(0, 0) }, 1);
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    if (!(r == 3 && c == 3))
                    {
                        board.Place(dot, r, c);
                    }
                }
            }

            var generator = new TrayGenerator(BlockShapeCatalog.All, seed: 42);
            BlockShape[] tray = generator.GenerateTray(board, 3);

            bool anyFits = false;
            for (int i = 0; i < tray.Length; i++)
            {
                if (board.CanPlaceAnywhere(tray[i]))
                {
                    anyFits = true;
                    break;
                }
            }

            Assert(anyFits, "TrayGenerator must include at least one placeable piece when catalog has one");
        }

        private static void TestSolverUsesLineClears()
        {
            var board = new BoardGrid(8);
            board.LoadPattern(new[]
            {
                "1111111.", "11111.11", "1111.111", "111.1111",
                "11.11111", "1.111111", ".1111111", "1111111."
            });

            var dot = new BlockShape("dot", new[] { new GridPosition(0, 0) }, 1);
            var bar = new BlockShape("bar", new[] { new GridPosition(0, 0), new GridPosition(0, 1), new GridPosition(0, 2) }, 1);

            Assert(!board.CanPlaceAnywhere(bar), "Bar must not fit before any clear");
            Assert(BoardSolver.CanPlaceAll(board, new[] { bar, dot }), "Dot clears row 0, which opens room for the bar");
            Assert(!BoardSolver.CanPlaceAll(board, new[] { bar }), "Bar alone cannot be placed");
        }

        private static void TestTraySolvableOnCrowdedBoard()
        {
            var board = new BoardGrid(8);
            board.LoadPattern(new[]
            {
                "11.11.11", "1.11.11.", ".11.11.1", "11.11.11",
                "1.11....", ".11.....", "11......", "1......."
            });

            var generator = new TrayGenerator(BlockShapeCatalog.All, seed: 5);
            for (int i = 0; i < 50; i++)
            {
                Assert(BoardSolver.CanPlaceAll(board, generator.GenerateTray(board, 3)), "Unsolvable tray at roll " + i);
            }
        }

        private static void TestEngineTurnAndGameOver()
        {
            var engine = new BlockBlastEngine(boardSize: 8, initialHighScore: 50, seed: 123);
            Assert(!engine.IsGameOver, "New game must not be game over");

            int placedCount = 0;
            for (int slot = 0; slot < BlockBlastEngine.TraySize; slot++)
            {
                BlockShape piece = engine.GetTrayPiece(slot);
                Assert(piece != null, "Initial tray slot should not be null");

                bool placed = false;
                for (int r = 0; r < engine.Board.Size && !placed; r++)
                {
                    for (int c = 0; c < engine.Board.Size && !placed; c++)
                    {
                        if (engine.TryPlaceTrayPiece(slot, r, c, out PlacementResult result))
                        {
                            placed = true;
                            placedCount++;
                            if (slot == BlockBlastEngine.TraySize - 1)
                            {
                                Assert(result.TrayRefilled, "Tray must refill after placing 3rd piece");
                            }
                        }
                    }
                }

                Assert(placed, "Should be able to place piece from initial tray");
            }

            Assert(placedCount == 3, "Expected 3 placements");
            for (int slot = 0; slot < BlockBlastEngine.TraySize; slot++)
            {
                Assert(engine.GetTrayPiece(slot) != null, "Refilled tray slot should not be null");
            }
        }

        private static void TestAll20AdventureLevels()
        {
            Assert(LevelCatalog.TotalLevels == 20, "Expected 20 levels, got " + LevelCatalog.TotalLevels);

            var engine = new BlockBlastEngine(8, 0, seed: 99);
            for (int lv = 1; lv <= LevelCatalog.TotalLevels; lv++)
            {
                LevelDefinition def = LevelCatalog.GetLevel(lv);
                Assert(def.LevelNumber == lv, "Level number mismatch at " + lv);

                engine.StartAdventureLevel(lv);
                Assert(engine.CurrentMode == GameMode.Adventure, "Expected Adventure mode");
                Assert(!engine.IsGameOver, "Level " + lv + " started in Game Over state");
                Assert(!engine.IsLevelCompleted, "Level " + lv + " started already completed");

                ClearPreview initialCompleted = engine.Board.FindCompletedLines();
                Assert(initialCompleted.TotalLines == 0, "Level " + lv + " has pre-completed full lines at start");

                if (def.GoalType == LevelGoalType.CollectGems)
                {
                    Assert(
                        engine.Board.RemainingGemCount == def.TargetValue,
                        "Level " + lv + " gem count (" + engine.Board.RemainingGemCount + ") != TargetValue (" + def.TargetValue + ")");
                }
            }
        }

        private static void TestGemCollectionOnLineClear()
        {
            var board = new BoardGrid(8);
            int gems = board.LoadPattern(new[]
            {
                "A11111B.",
                "........",
                "........",
                "........",
                "........",
                "........",
                "........",
                "........"
            });

            Assert(gems == 2, "Expected 2 gems loaded, got " + gems);
            Assert(board.HasGem(0, 0) && board.HasGem(0, 6), "Gems should be at (0,0) and (0,6)");

            var dot = new BlockShape("dot", new[] { new GridPosition(0, 0) }, 3);
            board.Place(dot, 0, 7);

            ClearPreview completed = board.FindCompletedLines();
            Assert(completed.Rows.Count == 1 && completed.Rows[0] == 0, "Row 0 should be full");

            ClearLinesResult clearResult = board.ClearLinesWithGems(completed);
            Assert(clearResult.GemsCollected == 2, "Expected 2 gems collected, got " + clearResult.GemsCollected);
            Assert(board.RemainingGemCount == 0, "Board should have 0 remaining gems");
        }

        private static void TestAdventureModeSwitchAndProgress()
        {
            var engine = new BlockBlastEngine(8, 0, seed: 7);
            engine.StartAdventureLevel(1);
            Assert(engine.CurrentLevel.LevelNumber == 1, "Expected Level 1");
            Assert(engine.GetCurrentGoalProgress() == 0, "Expected 0 initial progress");

            engine.StartClassicGame();
            Assert(engine.CurrentMode == GameMode.Classic, "Expected Classic mode");
            Assert(engine.CurrentLevel == null, "Classic mode should have null CurrentLevel");
            Assert(engine.Board.IsEmpty(), "Classic mode should start with an empty board");
        }

        private static void TestRevivePreservesGems()
        {
            var board = new BoardGrid(8);
            board.LoadPattern(new[]
            {
                "........",
                "........",
                "..1111..",
                "..1A11..",
                "..11B1..",
                "..1111..",
                "........",
                "........"
            });

            IReadOnlyList<GridPosition> cleared = board.ClearCenterAreaForRevive(2, 5, 2, 5);
            // 16 cells in 4x4 center minus 2 gem cells = 14 non-gem cells cleared
            Assert(cleared.Count == 14, "Expected 14 non-gem cells cleared, got " + cleared.Count);
            Assert(board.RemainingGemCount == 2, "Revive must preserve collectible gem cells");
            Assert(board.HasGem(3, 3) && board.HasGem(4, 4), "Gem positions must remain intact");
        }

        private static void TestPowerUps()
        {
            var engine = new BlockBlastEngine(8, 0, seed: 55);
            engine.StartAdventureLevel(1); // 4 gems + 4 center blocks

            // Reroll should succeed and keep 3 non-null pieces
            PowerUpResult reroll = engine.UsePowerUp(PowerUpType.Reroll);
            Assert(reroll.Succeeded, "Reroll should succeed");
            for (int i = 0; i < BlockBlastEngine.TraySize; i++)
            {
                Assert(engine.GetTrayPiece(i) != null, "Tray slot should not be null after reroll");
            }

            // Bomb should blast densest 3x3 and collect gems inside it
            int beforeOccupied = engine.Board.OccupiedCount;
            PowerUpResult bomb = engine.UsePowerUp(PowerUpType.Bomb);
            Assert(bomb.Succeeded, "Bomb should succeed on non-empty board");
            Assert(bomb.ClearedCells.Count > 0, "Bomb should clear cells");
            Assert(engine.Board.OccupiedCount < beforeOccupied, "Occupied count must drop after Bomb");

            // Laser should clear densest line
            int beforeLaser = engine.Board.OccupiedCount;
            PowerUpResult laser = engine.UsePowerUp(PowerUpType.Laser);
            Assert(laser.Succeeded, "Laser should succeed while blocks remain");
            Assert(laser.ClearedCells.Count > 0, "Laser should clear cells");
            Assert(engine.Board.OccupiedCount < beforeLaser, "Occupied count must drop after Laser");
        }
    }
}
