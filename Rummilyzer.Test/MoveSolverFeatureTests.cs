using System.Diagnostics;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public class MoveSolverFeatureTests
    {
        [Fact]
        public void Solve_FirstLay_IgnoresTableAndRequiresThirtyPoints()
        {
            TileCounts table = TileCountsTextConverter.Parse("9B 10B 11B");
            TileCounts rack = TileCountsTextConverter.Parse("10R 11R 12R");

            MoveSolverResult valid = MoveSolver.Solve(table, rack, true);
            MoveSolverResult belowThreshold = MoveSolver.Solve(table, TileCountsTextConverter.Parse("1R 2R 3R 4R"), true);

            Assert.True(valid.IsPossible);
            Assert.Equal(3, valid.TilesPlacedFromRack);
            Assert.Single(valid.Layouts);
            Assert.Equal(TileCountsTextConverter.Parse("10R 11R 12R"), valid.Layouts[0]);
            Assert.False(belowThreshold.IsPossible);
            Assert.Equal(0, belowThreshold.TilesPlacedFromRack);
        }

        [Fact]
        public void Solve_UsesRackJokerAsMissingTile()
        {
            TileCounts rack = TileCountsTextConverter.Parse("1R 3R J");

            MoveSolverResult result = MoveSolver.Solve(new TileCounts(), rack);

            Assert.True(result.IsPossible);
            Assert.Equal(3, result.TilesPlacedFromRack);
            Assert.Single(result.Layouts);
            Assert.Equal(TileCountsTextConverter.Parse("1R 3R J"), result.Layouts[0]);
            Assert.True(SolutionVerifier.IsValid(new TileCounts(), rack, result.Layouts, out string error), error);
        }

        [Fact]
        public void Solve_CanReuseTableJokerInRearrangedLayout()
        {
            TileCounts table = TileCountsTextConverter.Parse("1R 3R J");
            TileCounts rack = TileCountsTextConverter.Parse("2R");

            MoveSolverResult result = MoveSolver.Solve(table, rack);

            Assert.True(result.IsPossible);
            Assert.Equal(1, result.TilesPlacedFromRack);
            Assert.Single(result.Layouts);
            Assert.Equal(TileCountsTextConverter.Parse("1R 2R 3R J"), result.Layouts[0]);
            Assert.True(SolutionVerifier.IsValid(table, rack, result.Layouts, out string error), error);
        }

        [Fact]
        public void Solve_FullRackAndLargeTable_CompletesWithinReasonableTime()
        {
            TileCounts table = TileCountsTextConverter.Parse("1R 2R 3R 4R 5R 6R 7R 8R 5B 6B 7B");
            TileCounts rack = TileCountsTextConverter.Parse("1B 2B 3B 4B 8B 9B 10B 11B 12B 13B 1K 2K 3K 4K");
            var stopwatch = Stopwatch.StartNew();

            MoveSolverResult result = MoveSolver.Solve(table, rack);

            stopwatch.Stop();
            Assert.True(result.IsPossible);
            Assert.True(stopwatch.Elapsed < System.TimeSpan.FromSeconds(30), $"Solver took {stopwatch.Elapsed}.");
        }
    }
}
