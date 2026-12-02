using System.Collections.Generic;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public class MoveAnalyzerTests
    {
        [Fact]
        public void Analyze_IdentifiesOptimalMove()
        {
            TileCounts rack = TileCountsTextConverter.Parse("1R 2R 3R 4R");
            Move move = CreateMove("1R 2R 3R 4R");

            MoveAnalysisResult result = MoveAnalyzer.Analyze(new TileCounts(), rack, move);

            Assert.True(result.IsOptimal);
            Assert.Equal(1, result.Rank);
            Assert.Equal(result.BestScore, result.PlayedScore);
            Assert.Equal(move.TilesFromRack, result.PlayedMove.TilesFromRack);
            Assert.Contains("najlepszych", result.Feedback);
        }

        [Fact]
        public void Analyze_RanksSuboptimalMoveAndReturnsBetterAlternatives()
        {
            TileCounts rack = TileCountsTextConverter.Parse("1R 2R 3R 4R");
            Move move = CreateMove("2R 3R 4R");

            MoveAnalysisResult result = MoveAnalyzer.Analyze(new TileCounts(), rack, move);

            Assert.False(result.IsOptimal);
            Assert.True(result.Rank > 1);
            Assert.True(result.BestScore > result.PlayedScore);
            Assert.NotEmpty(result.BetterMoves);
            Assert.Contains("wyższej ocenie", result.Feedback);
        }

        [Fact]
        public void Analyze_RejectsIllegalPlayedMove()
        {
            TileCounts rack = TileCountsTextConverter.Parse("1R 2R 4R");
            Move move = CreateMove("1R 2R 4R");

            Assert.Throws<System.ArgumentException>(() => MoveAnalyzer.Analyze(new TileCounts(), rack, move));
        }

        [Fact]
        public void Analyze_UsesFirstLayThresholdWhenRequested()
        {
            TileCounts rack = TileCountsTextConverter.Parse("10R 11R 12R");
            Move move = CreateMove("10R 11R 12R");

            MoveAnalysisResult result = MoveAnalyzer.Analyze(new TileCounts(), rack, move, true);

            Assert.True(result.IsOptimal);
            Assert.Equal(33, result.PlayedScore - 300);
        }

        private static Move CreateMove(string layoutText)
        {
            TileCounts layout = TileCountsTextConverter.Parse(layoutText);
            return new Move(new List<TileCounts> { layout }, layout, 0, 0);
        }
    }
}
