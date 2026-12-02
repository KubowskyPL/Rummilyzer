using System.Collections.Generic;

namespace Rummilyzer.Core.Models
{
    public class MoveAnalysisResult
    {
        public Move PlayedMove { get; }
        public Move RecommendedMove { get; }
        public int PlayedScore { get; }
        public int BestScore { get; }
        public int Rank { get; }
        public bool IsOptimal { get; }
        public IReadOnlyList<Move> BetterMoves { get; }
        public string Feedback { get; }

        public MoveAnalysisResult(Move playedMove, Move recommendedMove, int playedScore, int bestScore, int rank, bool isOptimal, IReadOnlyList<Move> betterMoves)
        {
            PlayedMove = playedMove;
            RecommendedMove = recommendedMove;
            PlayedScore = playedScore;
            BestScore = bestScore;
            Rank = rank;
            IsOptimal = isOptimal;
            BetterMoves = betterMoves;
            Feedback = isOptimal
                ? "Zagranie jest jednym z najlepszych dostępnych ruchów."
                : "Dostępny był ruch o wyższej ocenie.";
        }
    }
}
