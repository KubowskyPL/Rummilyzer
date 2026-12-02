using System;
using System.Collections.Generic;

namespace Rummilyzer.Core.Models
{
    public class MonteCarloMoveSelector
    {
        private readonly Random _random;
        private readonly int _simulationCount;

        public MonteCarloMoveSelector(Random random, int simulationCount = 32)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            if (simulationCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(simulationCount));
            }

            _random = random;
            _simulationCount = simulationCount;
        }

        public Move SelectMove(GameState gameState)
        {
            if (gameState == null)
            {
                throw new ArgumentNullException(nameof(gameState));
            }

            List<Move> candidates = gameState.GetBestMoves(5);
            if (candidates.Count == 0)
            {
                return null;
            }

            TileCounts currentRack = gameState.PlayerRacks[gameState.CurrentPlayerIndex].Tiles;
            bool firstLayAfterMove = !gameState.HasMadeFirstLay(gameState.CurrentPlayerIndex);
            Move bestMove = candidates[0];
            double bestExpectedScore = double.NegativeInfinity;

            foreach (Move candidate in candidates)
            {
                TileCounts rackAfterMove = currentRack.Clone();
                RemoveCounts(rackAfterMove, candidate.TilesFromRack);
                TileCounts tableAfterMove = SumLayouts(candidate.Layouts);
                double futureScore = EstimateNextTurnScore(tableAfterMove, rackAfterMove, !firstLayAfterMove);
                double expectedScore = candidate.Score + futureScore;

                if (expectedScore > bestExpectedScore)
                {
                    bestExpectedScore = expectedScore;
                    bestMove = candidate;
                }
            }

            return bestMove;
        }

        private double EstimateNextTurnScore(TileCounts table, TileCounts rack, bool hasMadeFirstLay)
        {
            TileCounts unseenTiles = CreateUnseenTiles(table, rack);
            int unseenCount = unseenTiles.Total();
            if (unseenCount == 0)
            {
                return 0;
            }

            double totalScore = 0;
            for (int simulation = 0; simulation < _simulationCount; simulation++)
            {
                TileCounts simulatedRack = rack.Clone();
                simulatedRack.Add(DrawRandom(unseenTiles, unseenCount));
                List<Move> nextMoves = MoveEvaluator.GetBestMoves(table, simulatedRack, !hasMadeFirstLay, 1);
                if (nextMoves.Count > 0)
                {
                    totalScore += nextMoves[0].Score;
                }
            }

            return totalScore / _simulationCount * 0.35;
        }

        private static TileCounts CreateUnseenTiles(TileCounts table, TileCounts rack)
        {
            var unseen = new TileCounts();
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    unseen.Add(new Tile((TileColor)color, number), 2);
                }
            }

            unseen.Add(new Tile(TileColor.Red, 0, true), 2);
            RemoveCounts(unseen, table);
            RemoveCounts(unseen, rack);
            return unseen;
        }

        private Tile DrawRandom(TileCounts tileCounts, int total)
        {
            int index = _random.Next(total);
            if (index < tileCounts.JokerCount)
            {
                return new Tile(TileColor.Red, 0, true);
            }

            index -= tileCounts.JokerCount;
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int count = tileCounts.Get((TileColor)color, number);
                    if (index < count)
                    {
                        return new Tile((TileColor)color, number);
                    }

                    index -= count;
                }
            }

            throw new InvalidOperationException("The unseen tile counts are inconsistent.");
        }

        private static TileCounts SumLayouts(IReadOnlyList<TileCounts> layouts)
        {
            var table = new TileCounts();
            foreach (TileCounts layout in layouts)
            {
                AddCounts(table, layout);
            }

            return table;
        }

        private static void RemoveCounts(TileCounts target, TileCounts tiles)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int amount = tiles.Get((TileColor)color, number);
                    if (amount > 0)
                    {
                        target.Remove(new Tile((TileColor)color, number), amount);
                    }
                }
            }

            if (tiles.JokerCount > 0)
            {
                target.Remove(new Tile(TileColor.Red, 0, true), tiles.JokerCount);
            }
        }

        private static void AddCounts(TileCounts target, TileCounts tiles)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int amount = tiles.Get((TileColor)color, number);
                    if (amount > 0)
                    {
                        target.Add(new Tile((TileColor)color, number), amount);
                    }
                }
            }

            if (tiles.JokerCount > 0)
            {
                target.Add(new Tile(TileColor.Red, 0, true), tiles.JokerCount);
            }
        }
    }
}
