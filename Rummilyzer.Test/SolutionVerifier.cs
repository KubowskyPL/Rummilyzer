using System;
using System.Collections.Generic;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public static class SolutionVerifier
    {
        public static bool IsValid(TileCounts table, TileCounts rack, IReadOnlyList<TileCounts> resultLayouts, out string error)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (rack == null)
            {
                throw new ArgumentNullException(nameof(rack));
            }

            if (resultLayouts == null)
            {
                throw new ArgumentNullException(nameof(resultLayouts));
            }

            var usedTiles = new TileCounts();
            for (int layoutIndex = 0; layoutIndex < resultLayouts.Count; layoutIndex++)
            {
                TileCounts layout = resultLayouts[layoutIndex];
                if (layout == null)
                {
                    error = "The result contains a null layout.";
                    return false;
                }

                if (!IsValidLayout(layout))
                {
                    error = "Layout " + layoutIndex + " is neither a valid run nor a valid group.";
                    return false;
                }

                AddCounts(usedTiles, layout);
            }

            int usedRackTileCount = 0;
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int usedCount = usedTiles.Get((TileColor)color, number);
                    int tableCount = table.Get((TileColor)color, number);
                    int availableCount = tableCount + rack.Get((TileColor)color, number);

                    if (usedCount < tableCount)
                    {
                        error = "The solution does not use every tile from the table.";
                        return false;
                    }

                    if (usedCount > availableCount)
                    {
                        error = "The solution uses more tiles than are available.";
                        return false;
                    }

                    usedRackTileCount += usedCount - tableCount;
                }
            }

            if (usedTiles.JokerCount < table.JokerCount)
            {
                error = "The solution does not use every joker from the table.";
                return false;
            }

            if (usedTiles.JokerCount > table.JokerCount + rack.JokerCount)
            {
                error = "The solution uses more jokers than are available.";
                return false;
            }

            usedRackTileCount += usedTiles.JokerCount - table.JokerCount;
            if (usedRackTileCount != usedTiles.Total() - table.Total())
            {
                error = "The number of used rack tiles does not match the solution total minus the table total.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        private static bool IsValidLayout(TileCounts layout)
        {
            if (layout.JokerCount == 0)
            {
                return layout.IsValidRun() || layout.IsValidGroup();
            }

            int total = layout.Total();
            if (layout.JokerCount > 2 || total < 3 || total > 13)
            {
                return false;
            }

            if (IsValidRunWithJokers(layout, total) || IsValidGroupWithJokers(layout, total))
            {
                return true;
            }

            return false;
        }

        private static bool IsValidRunWithJokers(TileCounts layout, int total)
        {
            int runColor = -1;
            int tileCount = 0;
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int count = layout.Get((TileColor)color, number);
                    if (count == 0)
                    {
                        continue;
                    }

                    if (count != 1 || (runColor != -1 && runColor != color))
                    {
                        return false;
                    }

                    runColor = color;
                    tileCount++;
                }
            }

            if (tileCount == 0 || tileCount + layout.JokerCount != total)
            {
                return false;
            }

            for (int start = 1; start + total - 1 <= 13; start++)
            {
                bool fits = true;
                for (int number = 1; number <= 13; number++)
                {
                    if (layout.Get((TileColor)runColor, number) > 0 && (number < start || number >= start + total))
                    {
                        fits = false;
                        break;
                    }
                }

                if (fits)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsValidGroupWithJokers(TileCounts layout, int total)
        {
            int groupNumber = -1;
            int naturalTiles = 0;
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int count = layout.Get((TileColor)color, number);
                    if (count == 0)
                    {
                        continue;
                    }

                    if (count != 1 || (groupNumber != -1 && groupNumber != number))
                    {
                        return false;
                    }

                    groupNumber = number;
                    naturalTiles++;
                }
            }

            return naturalTiles > 0 && naturalTiles + layout.JokerCount == total && total <= 4;
        }

        private static void AddCounts(TileCounts target, TileCounts source)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int count = source.Get((TileColor)color, number);
                    if (count > 0)
                    {
                        target.Add(new Tile((TileColor)color, number), count);
                    }
                }
            }

            if (source.JokerCount > 0)
            {
                target.Add(new Tile(TileColor.Red, 0, true), source.JokerCount);
            }
        }
    }
}
