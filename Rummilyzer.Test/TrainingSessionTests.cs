using System.Collections.Generic;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public class TrainingSessionTests
    {
        [Fact]
        public void SubmitMove_ReportsOptimalityAndTracksAttempts()
        {
            TileCounts rack = TileCountsTextConverter.Parse("1R 2R 3R 4R");
            var session = new TrainingSession(new TileCounts(), rack);
            Move move = CreateMove("1R 2R 3R 4R");

            MoveAnalysisResult result = session.SubmitMove(move);

            Assert.True(result.IsOptimal);
            Assert.Equal(1, session.Attempts);
            Assert.Same(result, session.LastResult);
        }

        [Fact]
        public void SubmitMove_InvalidAttemptDoesNotReplaceLastSuccessfulResult()
        {
            var session = new TrainingSession(new TileCounts(), TileCountsTextConverter.Parse("1R 2R 3R 4R"));
            MoveAnalysisResult firstResult = session.SubmitMove(CreateMove("1R 2R 3R 4R"));

            Assert.Throws<System.ArgumentException>(() => session.SubmitMove(CreateMove("1R 2R 4R")));

            Assert.Equal(1, session.Attempts);
            Assert.Same(firstResult, session.LastResult);
        }

        [Fact]
        public void Constructor_CopiesPuzzleState()
        {
            TileCounts rack = TileCountsTextConverter.Parse("1R 2R 3R 4R");
            var session = new TrainingSession(new TileCounts(), rack);
            rack.Remove(new Tile(TileColor.Red, 1));

            MoveAnalysisResult result = session.SubmitMove(CreateMove("1R 2R 3R 4R"));

            Assert.True(result.IsOptimal);
        }

        private static Move CreateMove(string layoutText)
        {
            TileCounts layout = TileCountsTextConverter.Parse(layoutText);
            return new Move(new List<TileCounts> { layout }, layout, 0, 0);
        }
    }
}
