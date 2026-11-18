using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public class LayoutValidationOracleTests
    {
        [Fact]
        public void RunAndGroupValidation_MatchesIndependentOracleForAllSetsOfUpToFourTiles()
        {
            var counts = new TileCounts();
            int checkedSets = 0;

            EnumerateTileCounts(counts, 0, 0, ref checkedSets);

            Assert.Equal(392148, checkedSets);
        }

        private static void EnumerateTileCounts(TileCounts counts, int tileIndex, int total, ref int checkedSets)
        {
            if (tileIndex == 52)
            {
                CheckAllJokerCounts(counts, total, ref checkedSets);
                return;
            }

            TileColor color = (TileColor)(tileIndex / 13);
            int number = tileIndex % 13 + 1;
            for (int amount = 0; amount <= 2 && total + amount <= 4; amount++)
            {
                if (amount > 0)
                {
                    counts.Add(new Tile(color, number), amount);
                }

                EnumerateTileCounts(counts, tileIndex + 1, total + amount, ref checkedSets);

                if (amount > 0)
                {
                    counts.Remove(new Tile(color, number), amount);
                }
            }
        }

        private static void CheckAllJokerCounts(TileCounts counts, int tileTotal, ref int checkedSets)
        {
            for (int jokerCount = 0; jokerCount <= 2 && tileTotal + jokerCount <= 4; jokerCount++)
            {
                if (jokerCount > 0)
                {
                    counts.Add(new Tile(TileColor.Red, 0, true), jokerCount);
                }

                Assert.Equal(IsValidRunByRules(counts), counts.IsValidRun());
                Assert.Equal(IsValidGroupByRules(counts), counts.IsValidGroup());
                checkedSets++;

                if (jokerCount > 0)
                {
                    counts.Remove(new Tile(TileColor.Red, 0, true), jokerCount);
                }
            }
        }

        private static bool IsValidRunByRules(TileCounts counts)
        {
            int total = counts.Total();
            if (counts.JokerCount != 0 || total < 3 || total > 13)
            {
                return false;
            }

            int runColor = -1;
            int previousNumber = 0;
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int amount = counts.Get((TileColor)color, number);
                    if (amount == 0)
                    {
                        continue;
                    }

                    if (amount != 1)
                    {
                        return false;
                    }

                    if (runColor == -1)
                    {
                        runColor = color;
                    }
                    else if (runColor != color || number != previousNumber + 1)
                    {
                        return false;
                    }

                    previousNumber = number;
                }
            }

            return true;
        }

        private static bool IsValidGroupByRules(TileCounts counts)
        {
            int total = counts.Total();
            if (counts.JokerCount != 0 || total < 3 || total > 4)
            {
                return false;
            }

            int groupNumber = -1;
            int colorCount = 0;
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int amount = counts.Get((TileColor)color, number);
                    if (amount == 0)
                    {
                        continue;
                    }

                    if (amount != 1 || (groupNumber != -1 && groupNumber != number))
                    {
                        return false;
                    }

                    groupNumber = number;
                    colorCount++;
                }
            }

            return colorCount == total;
        }
    }
}
