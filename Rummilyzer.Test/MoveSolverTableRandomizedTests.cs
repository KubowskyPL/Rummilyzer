using System;
using System.Collections.Generic;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public class MoveSolverTableRandomizedTests
    {
        [Fact]
        public void Solve_RandomTablesAndRacks_MatchesIndependentExhaustiveSolver()
        {
            var random = new Random(1234);
            List<TileCounts> possibleLayouts = TileLayoutGenerator.GenerateAll();

            for (int testCase = 0; testCase < 200; testCase++)
            {
                TileCounts table = CreateRandomTable(random, possibleLayouts);
                TileCounts rack = CreateRandomRack(random, table, random.Next(3, 7));
                string tableText = TileCountsTextConverter.Format(table);
                string rackText = TileCountsTextConverter.Format(rack);

                MoveSolverResult result = MoveSolver.Solve(table, rack);
                int expectedTilesPlaced = FindMaximumTilesPlaceable(table, rack);
                bool expectedIsPossible = expectedTilesPlaced > 0;
                string context = "Table: " + tableText + ". Rack: " + rackText + ". ";

                Assert.Equal(expectedTilesPlaced, result.TilesPlacedFromRack);
                Assert.Equal(expectedIsPossible, result.IsPossible);

                bool isValid = SolutionVerifier.IsValid(table, rack, result.Layouts, out string error);
                Assert.True(isValid, context + error);
            }
        }

        private static TileCounts CreateRandomTable(Random random, List<TileCounts> possibleLayouts)
        {
            var table = new TileCounts();
            int layoutCount = random.Next(1, 3);
            int addedLayouts = 0;
            int attempts = 0;

            while (addedLayouts < layoutCount)
            {
                if (attempts++ >= 1000)
                {
                    throw new InvalidOperationException("Could not generate a table with tiles within the two-copy limit.");
                }

                TileCounts candidate = possibleLayouts[random.Next(possibleLayouts.Count)];
                var combined = table.Clone();
                AddCounts(combined, candidate);
                if (!WithinTwoCopies(combined))
                {
                    continue;
                }

                table = combined;
                addedLayouts++;
            }

            return table;
        }

        private static TileCounts CreateRandomRack(Random random, TileCounts table, int rackSize)
        {
            var remainingPhysicalTiles = new List<Tile>(104);
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    var tile = new Tile((TileColor)color, number);
                    remainingPhysicalTiles.Add(tile);
                    remainingPhysicalTiles.Add(tile);
                }
            }

            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int tableCount = table.Get((TileColor)color, number);
                    for (int copy = 0; copy < tableCount; copy++)
                    {
                        remainingPhysicalTiles.Remove(new Tile((TileColor)color, number));
                    }
                }
            }

            var rack = new TileCounts();
            for (int index = 0; index < rackSize; index++)
            {
                int selectedIndex = random.Next(remainingPhysicalTiles.Count);
                rack.Add(remainingPhysicalTiles[selectedIndex]);
                remainingPhysicalTiles.RemoveAt(selectedIndex);
            }

            return rack;
        }

        private static int FindMaximumTilesPlaceable(TileCounts table, TileCounts rack)
        {
            Tile[] tableTiles = Expand(table);
            Tile[] rackTiles = Expand(rack);
            int best = 0;
            int subsetLimit = 1 << rackTiles.Length;

            for (int subsetMask = 0; subsetMask < subsetLimit; subsetMask++)
            {
                int subsetSize = CountBits(subsetMask);
                if (subsetSize <= best)
                {
                    continue;
                }

                var combinedTiles = new Tile[tableTiles.Length + subsetSize];
                Array.Copy(tableTiles, combinedTiles, tableTiles.Length);
                int destinationIndex = tableTiles.Length;
                for (int rackIndex = 0; rackIndex < rackTiles.Length; rackIndex++)
                {
                    if ((subsetMask & (1 << rackIndex)) != 0)
                    {
                        combinedTiles[destinationIndex++] = rackTiles[rackIndex];
                    }
                }

                if (CanPartitionIntoLayouts(combinedTiles))
                {
                    best = subsetSize;
                }
            }

            return best;
        }

        private static bool CanPartitionIntoLayouts(Tile[] tiles)
        {
            List<ulong> layouts = GenerateValidLayouts(tiles);
            var layoutsByTile = new List<ulong>[tiles.Length];
            for (int tileIndex = 0; tileIndex < tiles.Length; tileIndex++)
            {
                layoutsByTile[tileIndex] = new List<ulong>();
            }

            foreach (ulong layoutMask in layouts)
            {
                for (int tileIndex = 0; tileIndex < tiles.Length; tileIndex++)
                {
                    if ((layoutMask & (1UL << tileIndex)) != 0)
                    {
                        layoutsByTile[tileIndex].Add(layoutMask);
                    }
                }
            }

            ulong allTilesMask = (1UL << tiles.Length) - 1;
            return CanPartition(layoutsByTile, allTilesMask, new HashSet<ulong>());
        }

        private static List<ulong> GenerateValidLayouts(Tile[] tiles)
        {
            var positionsByTileType = new List<int>[4, 14];
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    positionsByTileType[color, number] = new List<int>();
                }
            }

            for (int index = 0; index < tiles.Length; index++)
            {
                positionsByTileType[(int)tiles[index].Color, tiles[index].Number].Add(index);
            }

            var layouts = new List<ulong>();
            for (int color = 0; color < 4; color++)
            {
                for (int start = 1; start <= 13; start++)
                {
                    for (int length = 3; length <= 13 && start + length - 1 <= 13; length++)
                    {
                        var choices = new List<List<int>>(length);
                        bool available = true;
                        for (int number = start; number < start + length; number++)
                        {
                            List<int> positions = positionsByTileType[color, number];
                            if (positions.Count == 0)
                            {
                                available = false;
                                break;
                            }

                            choices.Add(positions);
                        }

                        if (available)
                        {
                            AddLayoutVariants(choices, 0, 0, layouts);
                        }
                    }
                }
            }

            for (int number = 1; number <= 13; number++)
            {
                for (int colorMask = 0; colorMask < 16; colorMask++)
                {
                    int colorCount = CountBits(colorMask);
                    if (colorCount < 3 || colorCount > 4)
                    {
                        continue;
                    }

                    var choices = new List<List<int>>(colorCount);
                    bool available = true;
                    for (int color = 0; color < 4; color++)
                    {
                        if ((colorMask & (1 << color)) == 0)
                        {
                            continue;
                        }

                        List<int> positions = positionsByTileType[color, number];
                        if (positions.Count == 0)
                        {
                            available = false;
                            break;
                        }

                        choices.Add(positions);
                    }

                    if (available)
                    {
                        AddLayoutVariants(choices, 0, 0, layouts);
                    }
                }
            }

            return layouts;
        }

        private static void AddLayoutVariants(List<List<int>> choices, int choiceIndex, ulong layoutMask, List<ulong> layouts)
        {
            if (choiceIndex == choices.Count)
            {
                layouts.Add(layoutMask);
                return;
            }

            foreach (int tileIndex in choices[choiceIndex])
            {
                AddLayoutVariants(choices, choiceIndex + 1, layoutMask | (1UL << tileIndex), layouts);
            }
        }

        private static bool CanPartition(List<ulong>[] layoutsByTile, ulong remainingMask, HashSet<ulong> knownImpossible)
        {
            if (remainingMask == 0)
            {
                return true;
            }

            if (knownImpossible.Contains(remainingMask))
            {
                return false;
            }

            ulong firstTileMask = remainingMask & (~remainingMask + 1UL);
            int firstTileIndex = 0;
            while ((firstTileMask & (1UL << firstTileIndex)) == 0)
            {
                firstTileIndex++;
            }

            foreach (ulong layoutMask in layoutsByTile[firstTileIndex])
            {
                if ((layoutMask & remainingMask) != layoutMask)
                {
                    continue;
                }

                if (CanPartition(layoutsByTile, remainingMask ^ layoutMask, knownImpossible))
                {
                    return true;
                }
            }

            knownImpossible.Add(remainingMask);
            return false;
        }

        private static Tile[] Expand(TileCounts counts)
        {
            var tiles = new List<Tile>(counts.Total());
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int amount = counts.Get((TileColor)color, number);
                    for (int copy = 0; copy < amount; copy++)
                    {
                        tiles.Add(new Tile((TileColor)color, number));
                    }
                }
            }

            return tiles.ToArray();
        }

        private static void AddCounts(TileCounts target, TileCounts source)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int amount = source.Get((TileColor)color, number);
                    if (amount > 0)
                    {
                        target.Add(new Tile((TileColor)color, number), amount);
                    }
                }
            }
        }

        private static bool WithinTwoCopies(TileCounts counts)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    if (counts.Get((TileColor)color, number) > 2)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static int CountBits(int value)
        {
            int count = 0;
            while (value != 0)
            {
                count += value & 1;
                value >>= 1;
            }

            return count;
        }
    }
}
