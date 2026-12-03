using System.Collections.Generic;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public class MoveSolverTests
    {
        [Fact]
        public void Solve_FourConsecutiveTiles_ReturnsOneRunUsingAllTiles()
        {
            TileCounts table = TileCountsTextConverter.Parse(string.Empty);
            TileCounts rack = TileCountsTextConverter.Parse("1R 2R 3R 4R");

            var result = MoveSolver.Solve(table, rack);

            Assert.True(result.IsPossible);
            Assert.Equal(4, result.TilesPlacedFromRack);
            Assert.Single(result.Layouts);
            Assert.Equal(TileCountsTextConverter.Parse("1R 2R 3R 4R"), result.Layouts[0]);
            AssertValidSolution(table, rack, result.Layouts);
        }

        [Fact]
        public void Solve_ThreeDifferentColorsWithSameNumber_ReturnsOneGroup()
        {
            TileCounts table = TileCountsTextConverter.Parse(string.Empty);
            TileCounts rack = TileCountsTextConverter.Parse("5R 5B 5K");

            var result = MoveSolver.Solve(table, rack);

            Assert.True(result.IsPossible);
            Assert.Equal(3, result.TilesPlacedFromRack);
            Assert.Single(result.Layouts);
            Assert.Equal(TileCountsTextConverter.Parse("5R 5B 5K"), result.Layouts[0]);
            AssertValidSolution(table, rack, result.Layouts);
        }

        [Fact]
        public void Solve_SeparatedNumbersInSameColor_ReturnsImpossible()
        {
            TileCounts table = TileCountsTextConverter.Parse(string.Empty);
            TileCounts rack = TileCountsTextConverter.Parse("1R 2R 4R");

            var result = MoveSolver.Solve(table, rack);

            Assert.False(result.IsPossible);
            Assert.Equal(0, result.TilesPlacedFromRack);
            Assert.Empty(result.Layouts);
            AssertValidSolution(table, rack, result.Layouts);
        }

        [Fact]
        public void Solve_SequenceCannotWrapFromThirteenToOne()
        {
            TileCounts table = TileCountsTextConverter.Parse(string.Empty);
            TileCounts rack = TileCountsTextConverter.Parse("12R 13R 1R");

            var result = MoveSolver.Solve(table, rack);

            Assert.False(result.IsPossible);
            Assert.Equal(0, result.TilesPlacedFromRack);
            Assert.Empty(result.Layouts);
            AssertValidSolution(table, rack, result.Layouts);
        }

        [Fact]
        public void Solve_LargeTileCountsRemainDistinctInMemoizedSearch()
        {
            var table = new TileCounts();
            var rack = new TileCounts();
            rack.Add(new Tile(TileColor.Red, 1), 10);

            var result = MoveSolver.Solve(table, rack);

            Assert.False(result.IsPossible);
            Assert.Equal(0, result.TilesPlacedFromRack);
            Assert.Empty(result.Layouts);
        }

        [Fact]
        public void Solve_UsesRunAndLeavesUnusableTileOnRack()
        {
            TileCounts table = TileCountsTextConverter.Parse(string.Empty);
            TileCounts rack = TileCountsTextConverter.Parse("1R 2R 3R 7B");

            var result = MoveSolver.Solve(table, rack);

            Assert.True(result.IsPossible);
            Assert.Equal(3, result.TilesPlacedFromRack);
            Assert.Single(result.Layouts);
            Assert.Equal(TileCountsTextConverter.Parse("1R 2R 3R"), result.Layouts[0]);
            AssertValidSolution(table, rack, result.Layouts);
        }

        [Fact]
        public void Solve_TwoCopiesOfThreeConsecutiveTiles_ReturnsTwoRuns()
        {
            TileCounts table = TileCountsTextConverter.Parse(string.Empty);
            TileCounts rack = TileCountsTextConverter.Parse("1R 1R 2R 2R 3R 3R");

            var result = MoveSolver.Solve(table, rack);

            Assert.True(result.IsPossible);
            Assert.Equal(6, result.TilesPlacedFromRack);
            Assert.Equal(2, result.Layouts.Count);
            Assert.All(result.Layouts, layout => Assert.Equal(TileCountsTextConverter.Parse("1R 2R 3R"), layout));
            AssertValidSolution(table, rack, result.Layouts);
        }

        private static void AssertValidSolution(TileCounts table, TileCounts rack, IReadOnlyList<TileCounts> layouts)
        {
            bool isValid = SolutionVerifier.IsValid(table, rack, layouts, out string error);

            Assert.True(isValid, error);
        }
    }
}
