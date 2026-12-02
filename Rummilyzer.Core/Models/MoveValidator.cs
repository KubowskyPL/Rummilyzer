using System;

namespace Rummilyzer.Core.Models
{
    public static class MoveValidator
    {
        public static void Validate(TileCounts table, TileCounts rack, Move move, bool isFirstLay)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (rack == null)
            {
                throw new ArgumentNullException(nameof(rack));
            }

            if (move == null)
            {
                throw new ArgumentNullException(nameof(move));
            }

            if (move.Layouts == null || move.TilesFromRack == null)
            {
                throw new ArgumentException("A move must include layouts and rack tiles.", nameof(move));
            }

            TileCounts used = new TileCounts();
            int firstLayPoints = 0;
            foreach (TileCounts layout in move.Layouts)
            {
                int representedPoints;
                if (!TileLayoutRules.TryGetMaximumPoints(layout, out representedPoints))
                {
                    throw new ArgumentException("A move contains an invalid layout.", nameof(move));
                }

                AddCounts(used, layout);
                if (isFirstLay)
                {
                    firstLayPoints += representedPoints;
                }
            }

            TileCounts expectedRackTiles = new TileCounts();
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int usedCount = used.Get((TileColor)color, number);
                    int tableCount = isFirstLay ? 0 : table.Get((TileColor)color, number);
                    int rackCount = rack.Get((TileColor)color, number);
                    if (usedCount < tableCount || usedCount > tableCount + rackCount)
                    {
                        throw new ArgumentException("The move does not preserve table tiles or uses unavailable tiles.", nameof(move));
                    }

                    int usedFromRack = usedCount - tableCount;
                    if (usedFromRack > 0)
                    {
                        expectedRackTiles.Add(new Tile((TileColor)color, number), usedFromRack);
                    }
                }
            }

            int tableJokers = isFirstLay ? 0 : table.JokerCount;
            if (used.JokerCount < tableJokers || used.JokerCount > tableJokers + rack.JokerCount)
            {
                throw new ArgumentException("The move does not preserve table jokers or uses unavailable jokers.", nameof(move));
            }

            int usedRackJokers = used.JokerCount - tableJokers;
            if (usedRackJokers > 0)
            {
                expectedRackTiles.Add(new Tile(TileColor.Red, 0, true), usedRackJokers);
            }

            if (!expectedRackTiles.Equals(move.TilesFromRack) || expectedRackTiles.IsEmpty())
            {
                throw new ArgumentException("The move must use exactly its declared rack tiles and play at least one tile.", nameof(move));
            }

            if (isFirstLay && firstLayPoints < 30)
            {
                throw new ArgumentException("The first lay must be worth at least 30 points.", nameof(move));
            }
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
