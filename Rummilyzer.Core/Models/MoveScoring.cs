using System;

namespace Rummilyzer.Core.Models
{
    internal static class MoveScoring
    {
        public static Move Create(MoveSolverResult result, TileCounts table, TileCounts rack, bool isFirstLay)
        {
            TileCounts used = SumLayouts(result.Layouts);
            TileCounts fromRack = new TileCounts();
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int usedCount = used.Get((TileColor)color, number);
                    int tableCount = isFirstLay ? 0 : table.Get((TileColor)color, number);
                    int fromRackCount = Math.Max(0, usedCount - tableCount);
                    if (fromRackCount > 0)
                    {
                        fromRack.Add(new Tile((TileColor)color, number), fromRackCount);
                    }
                }
            }

            int usedJokers = Math.Max(0, used.JokerCount - (isFirstLay ? 0 : table.JokerCount));
            if (usedJokers > 0)
            {
                fromRack.Add(new Tile(TileColor.Red, 0, true), usedJokers);
            }

            return Create(result.Layouts, rack, fromRack);
        }

        public static Move Create(Move move, TileCounts rack)
        {
            if (move == null)
            {
                throw new ArgumentNullException(nameof(move));
            }

            if (rack == null)
            {
                throw new ArgumentNullException(nameof(rack));
            }

            return Create(move.Layouts, rack, move.TilesFromRack);
        }

        private static Move Create(System.Collections.Generic.IReadOnlyList<TileCounts> layouts, TileCounts rack, TileCounts fromRack)
        {
            int points = 0;
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    points += fromRack.Get((TileColor)color, number) * number;
                }
            }

            TileCounts leftOnRack = rack.Clone();
            RemoveCounts(leftOnRack, fromRack);
            int jokerBonus = leftOnRack.JokerCount > 0 ? 25 : 0;
            int playedFromRack = fromRack.Total();
            int score = playedFromRack * 100 + points - leftOnRack.Total() * 5 + jokerBonus;
            return new Move(new System.Collections.Generic.List<TileCounts>(layouts), fromRack, points, score);
        }

        private static TileCounts SumLayouts(System.Collections.Generic.IReadOnlyList<TileCounts> layouts)
        {
            var total = new TileCounts();
            foreach (TileCounts layout in layouts)
            {
                AddCounts(total, layout);
            }

            return total;
        }

        private static void RemoveCounts(TileCounts target, TileCounts source)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int amount = source.Get((TileColor)color, number);
                    if (amount > 0)
                    {
                        target.Remove(new Tile((TileColor)color, number), amount);
                    }
                }
            }

            if (source.JokerCount > 0)
            {
                target.Remove(new Tile(TileColor.Red, 0, true), source.JokerCount);
            }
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

            if (source.JokerCount > 0)
            {
                target.Add(new Tile(TileColor.Red, 0, true), source.JokerCount);
            }
        }
    }
}
