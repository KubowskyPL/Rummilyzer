using System;
using System.Collections.Generic;

namespace Rummilyzer.Core.Models
{
    public class SimpleBot
    {
        private readonly BotDifficulty _difficulty;
        private readonly MonteCarloMoveSelector _monteCarloSelector;

        public SimpleBot()
            : this(BotDifficulty.Greedy, new Random())
        {
        }

        public SimpleBot(BotDifficulty difficulty, Random random, int simulationCount = 32)
        {
            if (difficulty < BotDifficulty.Random || difficulty > BotDifficulty.MonteCarlo)
            {
                throw new ArgumentOutOfRangeException(nameof(difficulty));
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            _difficulty = difficulty;
            if (difficulty == BotDifficulty.MonteCarlo)
            {
                _monteCarloSelector = new MonteCarloMoveSelector(random, simulationCount);
            }
        }

        public bool PlayTurn(GameState gameState)
        {
            if (gameState == null)
            {
                throw new ArgumentNullException(nameof(gameState));
            }

            if (gameState.IsFinished)
            {
                return true;
            }

            Move move = SelectMove(gameState);

            if (move != null)
            {
                gameState.ApplyMove(move);
            }
            else
            {
                gameState.PassOrDraw();
            }

            return gameState.IsFinished;
        }

        public int PlayGame(GameState gameState, int maximumTurns = 10000)
        {
            if (gameState == null)
            {
                throw new ArgumentNullException(nameof(gameState));
            }

            if (maximumTurns < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumTurns));
            }

            int turns = 0;
            while (!gameState.IsFinished && turns < maximumTurns)
            {
                PlayTurn(gameState);
                turns++;
            }

            return turns;
        }

        public int PlayGame(GameState gameState, IReadOnlyList<SimpleBot> bots, int maximumTurns = 10000)
        {
            if (gameState == null)
            {
                throw new ArgumentNullException(nameof(gameState));
            }

            if (bots == null)
            {
                throw new ArgumentNullException(nameof(bots));
            }

            if (bots.Count != gameState.PlayerRacks.Count)
            {
                throw new ArgumentException("There must be one bot for each player.", nameof(bots));
            }

            for (int player = 0; player < bots.Count; player++)
            {
                if (bots[player] == null)
                {
                    throw new ArgumentException("The bot list cannot contain null entries.", nameof(bots));
                }
            }

            if (maximumTurns < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumTurns));
            }

            int turns = 0;
            while (!gameState.IsFinished && turns < maximumTurns)
            {
                bots[gameState.CurrentPlayerIndex].PlayTurn(gameState);
                turns++;
            }

            return turns;
        }

        private Move SelectMove(GameState gameState)
        {
            if (_difficulty == BotDifficulty.MonteCarlo)
            {
                return _monteCarloSelector.SelectMove(gameState);
            }

            if (_difficulty == BotDifficulty.Random)
            {
                return SelectQuickMove(gameState);
            }

            List<Move> moves = gameState.GetBestMoves(1);
            return moves.Count == 0 ? null : moves[0];
        }

        private static Move SelectQuickMove(GameState gameState)
        {
            int playerIndex = gameState.CurrentPlayerIndex;
            if (!gameState.HasMadeFirstLay(playerIndex))
            {
                List<Move> openingMoves = gameState.GetBestMoves(1);
                return openingMoves.Count == 0 ? null : openingMoves[0];
            }

            TileCounts rack = gameState.PlayerRacks[playerIndex].Tiles;
            List<Move> rackMoves = MoveEvaluator.GetBestMoves(new TileCounts(), rack, false, 1);
            Move bestRackMove = rackMoves.Count == 0 ? null : rackMoves[0];
            TileCounts tableTiles = gameState.Table.GetTileCounts();
            Move bestExtensionMove = FindTableExtensionMove(gameState.Table.Layouts, tableTiles, rack);

            var quickMoves = new List<Move>(3);
            if (bestExtensionMove != null)
            {
                quickMoves.Add(bestExtensionMove);
            }

            if (bestRackMove != null)
            {
                var layouts = new List<TileCounts>(gameState.Table.Layouts.Count + bestRackMove.Layouts.Count);
                layouts.AddRange(gameState.Table.Layouts);
                layouts.AddRange(bestRackMove.Layouts);
                var tableMove = new Move(layouts, bestRackMove.TilesFromRack, bestRackMove.PointsPlayed, bestRackMove.Score);
                if (IsLegalMove(tableTiles, rack, tableMove))
                {
                    quickMoves.Add(tableMove);
                }
            }

            if (bestExtensionMove != null && bestRackMove != null)
            {
                var layouts = new List<TileCounts>(bestExtensionMove.Layouts.Count + bestRackMove.Layouts.Count);
                layouts.AddRange(bestExtensionMove.Layouts);
                layouts.AddRange(bestRackMove.Layouts);
                TileCounts tilesFromRack = bestExtensionMove.TilesFromRack.Clone();
                AddCounts(tilesFromRack, bestRackMove.TilesFromRack);
                if (ContainsCounts(rack, tilesFromRack))
                {
                    int points = GetPoints(tilesFromRack);
                    TileCounts remainingRack = rack.Clone();
                    RemoveCounts(remainingRack, tilesFromRack);
                    int score = tilesFromRack.Total() * 100 + points - remainingRack.Total() * 5 + (remainingRack.JokerCount > 0 ? 25 : 0);
                    var combinedMove = new Move(layouts, tilesFromRack, points, score);
                    if (IsLegalMove(tableTiles, rack, combinedMove))
                    {
                        quickMoves.Add(combinedMove);
                    }
                }
            }

            if (quickMoves.Count == 0)
            {
                return null;
            }

            Move bestQuickMove = quickMoves[0];
            for (int index = 1; index < quickMoves.Count; index++)
            {
                if (quickMoves[index].TilesPlayed > bestQuickMove.TilesPlayed)
                {
                    bestQuickMove = quickMoves[index];
                }
            }

            return bestQuickMove;
        }

        private static Move FindTableExtensionMove(IReadOnlyList<TileCounts> tableLayouts, TileCounts tableTiles, TileCounts rack)
        {
            Move bestMove = null;
            for (int layoutIndex = 0; layoutIndex < tableLayouts.Count; layoutIndex++)
            {
                TileCounts extendedLayout = tableLayouts[layoutIndex].Clone();
                var addedTiles = new TileCounts();
                bool addedTile;
                do
                {
                    addedTile = false;
                    for (int color = 0; color < 4; color++)
                    {
                        for (int number = 1; number <= 13; number++)
                        {
                            Tile tile = new Tile((TileColor)color, number);
                            if (rack.Get(tile) <= addedTiles.Get(tile) || extendedLayout.Total() >= 13)
                            {
                                continue;
                            }

                            TileCounts candidate = extendedLayout.Clone();
                            candidate.Add(tile);
                            if (TileLayoutRules.IsValid(candidate))
                            {
                                extendedLayout = candidate;
                                addedTiles.Add(tile);
                                addedTile = true;
                            }
                        }
                    }

                    if (rack.JokerCount > addedTiles.JokerCount && extendedLayout.Total() < 13)
                    {
                        Tile joker = new Tile(TileColor.Red, 0, true);
                        TileCounts candidate = extendedLayout.Clone();
                        candidate.Add(joker);
                        if (TileLayoutRules.IsValid(candidate))
                        {
                            extendedLayout = candidate;
                            addedTiles.Add(joker);
                            addedTile = true;
                        }
                    }
                }
                while (addedTile);

                if (addedTiles.IsEmpty() || (bestMove != null && addedTiles.Total() < bestMove.TilesPlayed))
                {
                    continue;
                }

                var layouts = new List<TileCounts>(tableLayouts.Count);
                for (int index = 0; index < tableLayouts.Count; index++)
                {
                    layouts.Add(index == layoutIndex ? extendedLayout : tableLayouts[index]);
                }

                var candidateMove = new Move(layouts, addedTiles, GetPoints(addedTiles), addedTiles.Total() * 100 + GetPoints(addedTiles));
                if (!IsLegalMove(tableTiles, rack, candidateMove))
                {
                    continue;
                }

                bestMove = candidateMove;
            }

            return bestMove;
        }

        private static int GetPoints(TileCounts tiles)
        {
            int points = 0;
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    points += tiles.Get((TileColor)color, number) * number;
                }
            }

            return points;
        }

        private static bool IsLegalMove(TileCounts table, TileCounts rack, Move move)
        {
            try
            {
                MoveValidator.Validate(table, rack, move, false);
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        private static bool ContainsCounts(TileCounts available, TileCounts required)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    if (available.Get((TileColor)color, number) < required.Get((TileColor)color, number))
                    {
                        return false;
                    }
                }
            }

            return available.JokerCount >= required.JokerCount;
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

        private static void RemoveCounts(TileCounts target, TileCounts source)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int count = source.Get((TileColor)color, number);
                    if (count > 0)
                    {
                        target.Remove(new Tile((TileColor)color, number), count);
                    }
                }
            }

            if (source.JokerCount > 0)
            {
                target.Remove(new Tile(TileColor.Red, 0, true), source.JokerCount);
            }
        }
    }
}
