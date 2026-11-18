using System;
using System.Collections.Generic;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public class MoveSolverRandomizedTests
    {
        [Fact]
        public void Solve_RandomFourteenTileRacks_ReturnsVerifierValidSolutions()
        {
            var random = new Random(1234);
            TileCounts table = TileCountsTextConverter.Parse(string.Empty);

            for (int testCase = 0; testCase < 300; testCase++)
            {
                string rackText = CreateRandomRackText(random, 14);
                TileCounts rack = TileCountsTextConverter.Parse(rackText);
                MoveSolverResult result = MoveSolver.Solve(table, rack);

                bool isValid = SolutionVerifier.IsValid(table, rack, result.Layouts, out string error);

                Assert.True(isValid, "Rack: " + rackText + ". " + error);
            }
        }

        [Fact]
        public void Solve_RandomSmallRacks_MatchesIndependentExhaustiveSolver()
        {
            var random = new Random(1234);
            TileCounts table = TileCountsTextConverter.Parse(string.Empty);

            for (int testCase = 0; testCase < 200; testCase++)
            {
                int rackSize = random.Next(6, 9);
                string rackText = CreateRandomRackText(random, rackSize);
                TileCounts rack = TileCountsTextConverter.Parse(rackText);
                MoveSolverResult result = MoveSolver.Solve(table, rack);
                int expectedTilesPlaced = FindMaximumTilesPlaceable(rackText);

                bool isValid = SolutionVerifier.IsValid(table, rack, result.Layouts, out string verifierError);

                Assert.True(isValid, "Rack: " + rackText + ". " + verifierError);
                Assert.Equal(expectedTilesPlaced, result.TilesPlacedFromRack);
            }
        }

        private static string CreateRandomRackText(Random random, int rackSize)
        {
            var availableTiles = new List<Tile>(104);
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    var tile = new Tile((TileColor)color, number);
                    availableTiles.Add(tile);
                    availableTiles.Add(tile);
                }
            }

            var tokens = new List<string>(rackSize);
            for (int index = 0; index < rackSize; index++)
            {
                int selectedIndex = random.Next(index, availableTiles.Count);
                Tile selectedTile = availableTiles[selectedIndex];
                availableTiles[selectedIndex] = availableTiles[index];
                availableTiles[index] = selectedTile;
                tokens.Add(selectedTile.ToString());
            }

            return string.Join(" ", tokens);
        }

        private static int FindMaximumTilesPlaceable(string rackText)
        {
            string[] tokens = rackText.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var tiles = new Tile[tokens.Length];
            for (int index = 0; index < tokens.Length; index++)
            {
                TileCounts singleTile = TileCountsTextConverter.Parse(tokens[index]);
                for (int color = 0; color < 4; color++)
                {
                    for (int number = 1; number <= 13; number++)
                    {
                        if (singleTile.Get((TileColor)color, number) > 0)
                        {
                            tiles[index] = new Tile((TileColor)color, number);
                        }
                    }
                }
            }

            int best = 0;
            int allTilesMask = (1 << tiles.Length) - 1;
            for (int subsetMask = 1; subsetMask <= allTilesMask; subsetMask++)
            {
                int subsetSize = CountBits(subsetMask);
                if (subsetSize <= best)
                {
                    continue;
                }

                if (CanPartitionIntoLayouts(tiles, subsetMask))
                {
                    best = subsetSize;
                }
            }

            return best;
        }

        private static bool CanPartitionIntoLayouts(Tile[] tiles, int remainingMask)
        {
            if (remainingMask == 0)
            {
                return true;
            }

            int firstTileIndex = FindLowestSetBitIndex(remainingMask);
            int firstTileMask = 1 << firstTileIndex;
            for (int candidateMask = remainingMask; candidateMask != 0; candidateMask = (candidateMask - 1) & remainingMask)
            {
                if ((candidateMask & firstTileMask) == 0 || !IsValidLayout(tiles, candidateMask))
                {
                    continue;
                }

                if (CanPartitionIntoLayouts(tiles, remainingMask ^ candidateMask))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsValidLayout(Tile[] tiles, int layoutMask)
        {
            int layoutSize = CountBits(layoutMask);
            if (layoutSize < 3 || layoutSize > 13)
            {
                return false;
            }

            bool isRun = layoutSize <= 13;
            bool isGroup = layoutSize <= 4;
            int runColor = -1;
            int groupNumber = -1;
            int firstNumber = 0;
            int lastNumber = 0;
            var numbersSeen = new bool[14];
            var colorsSeen = new bool[4];

            for (int tileIndex = 0; tileIndex < tiles.Length; tileIndex++)
            {
                if ((layoutMask & (1 << tileIndex)) == 0)
                {
                    continue;
                }

                Tile tile = tiles[tileIndex];
                int color = (int)tile.Color;
                int number = tile.Number;

                if (numbersSeen[number])
                {
                    isRun = false;
                }
                else
                {
                    numbersSeen[number] = true;
                }

                if (runColor == -1)
                {
                    runColor = color;
                    firstNumber = number;
                }
                else if (runColor != color)
                {
                    isRun = false;
                }

                if (number < firstNumber)
                {
                    firstNumber = number;
                }

                if (number > lastNumber)
                {
                    lastNumber = number;
                }

                if (colorsSeen[color])
                {
                    isGroup = false;
                }
                else
                {
                    colorsSeen[color] = true;
                }

                if (groupNumber == -1)
                {
                    groupNumber = number;
                }
                else if (groupNumber != number)
                {
                    isGroup = false;
                }
            }

            if (isRun && lastNumber - firstNumber + 1 != layoutSize)
            {
                isRun = false;
            }

            return isRun || isGroup;
        }

        private static int FindLowestSetBitIndex(int mask)
        {
            int index = 0;
            while ((mask & 1) == 0)
            {
                mask >>= 1;
                index++;
            }

            return index;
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
