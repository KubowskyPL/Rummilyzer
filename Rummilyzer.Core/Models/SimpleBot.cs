using System;
using System.Collections.Generic;

namespace Rummilyzer.Core.Models
{
    public class SimpleBot
    {
        private readonly BotDifficulty _difficulty;
        private readonly Random _random;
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
            _random = random;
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

            int maximumMoves = _difficulty == BotDifficulty.Random ? 5 : 1;
            List<Move> moves = gameState.GetBestMoves(maximumMoves);
            if (moves.Count == 0)
            {
                return null;
            }

            return _difficulty == BotDifficulty.Random
                ? moves[_random.Next(moves.Count)]
                : moves[0];
        }
    }
}
