using System;

namespace Rummilyzer.Core.Models
{
    public class SimpleBot
    {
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

            int playerIndex = gameState.CurrentPlayerIndex;
            Rack rack = gameState.PlayerRacks[playerIndex];
            bool firstLay = !gameState.HasMadeFirstLay(playerIndex);
            TileCounts tableTiles = firstLay ? new TileCounts() : gameState.Table.GetTileCounts();
            var moves = MoveEvaluator.GetBestMoves(tableTiles, rack.Tiles, firstLay, 1);

            if (moves.Count > 0)
            {
                gameState.ApplyMove(moves[0], firstLay);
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
    }
}
