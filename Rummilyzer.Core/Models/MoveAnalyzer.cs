using System;
using System.Collections.Generic;

namespace Rummilyzer.Core.Models
{
    public static class MoveAnalyzer
    {
        public static MoveAnalysisResult Analyze(TileCounts table, TileCounts rack, Move playedMove, bool isFirstLay = false)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (rack == null)
            {
                throw new ArgumentNullException(nameof(rack));
            }

            MoveValidator.Validate(table, rack, playedMove, isFirstLay);
            Move scoredPlayedMove = MoveScoring.Create(playedMove, rack);
            List<Move> candidates = MoveEvaluator.GetBestMoves(table, rack, isFirstLay, int.MaxValue);
            Move recommendedMove = candidates.Count > 0 ? candidates[0] : null;
            int bestScore = recommendedMove == null ? int.MinValue : recommendedMove.Score;
            int rank = 1;
            var betterMoves = new List<Move>();
            foreach (Move candidate in candidates)
            {
                if (candidate.Score > scoredPlayedMove.Score)
                {
                    rank++;
                    betterMoves.Add(candidate);
                }
            }

            bool isOptimal = scoredPlayedMove.Score >= bestScore;
            return new MoveAnalysisResult(
                scoredPlayedMove,
                recommendedMove,
                scoredPlayedMove.Score,
                bestScore,
                rank,
                isOptimal,
                betterMoves);
        }
    }
}
