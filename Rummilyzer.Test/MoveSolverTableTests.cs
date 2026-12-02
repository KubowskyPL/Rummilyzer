using System.Collections.Generic;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public class MoveSolverTableTests
    {
        [Fact]
        public void Solve_ExtendsTableRunByOneTile()
        {
            TileCounts table = TileCountsTextConverter.Parse("1R 2R 3R");
            TileCounts rack = TileCountsTextConverter.Parse("4R");

            MoveSolverResult result = MoveSolver.Solve(table, rack);

            Assert.True(result.IsPossible);
            Assert.Equal(1, result.TilesPlacedFromRack);
            Assert.Single(result.Layouts);
            Assert.Equal(TileCountsTextConverter.Parse("1R 2R 3R 4R"), result.Layouts[0]);
            AssertValidSolution(table, rack, result.Layouts);
        }

        [Fact]
        public void Solve_ExtendsTableRunByTwoTiles()
        {
            TileCounts table = TileCountsTextConverter.Parse("1R 2R 3R");
            TileCounts rack = TileCountsTextConverter.Parse("4R 5R");

            MoveSolverResult result = MoveSolver.Solve(table, rack);

            Assert.True(result.IsPossible);
            Assert.Equal(2, result.TilesPlacedFromRack);
            Assert.Single(result.Layouts);
            Assert.Equal(TileCountsTextConverter.Parse("1R 2R 3R 4R 5R"), result.Layouts[0]);
            AssertValidSolution(table, rack, result.Layouts);
        }

        [Fact]
        public void Solve_MergesAdjacentTableRunsAndUsesRackTileToBridgeThem()
        {
            TileCounts table = TileCountsTextConverter.Parse("1R 2R 3R 5R 6R 7R");
            TileCounts rack = TileCountsTextConverter.Parse("4R");

            MoveSolverResult result = MoveSolver.Solve(table, rack);

            Assert.True(result.IsPossible);
            Assert.Equal(1, result.TilesPlacedFromRack);
            Assert.Single(result.Layouts);
            Assert.Equal(TileCountsTextConverter.Parse("1R 2R 3R 4R 5R 6R 7R"), result.Layouts[0]);
            AssertValidSolution(table, rack, result.Layouts);
        }

        [Fact]
        public void Solve_UnusableRackTileCannotLeaveTableRunUntouched()
        {
            TileCounts table = TileCountsTextConverter.Parse("1R 2R 3R");
            TileCounts rack = TileCountsTextConverter.Parse("7B");

            MoveSolverResult result = MoveSolver.Solve(table, rack);

            Assert.False(result.IsPossible);
            Assert.Equal(0, result.TilesPlacedFromRack);
            Assert.Single(result.Layouts);
            Assert.Equal(TileCountsTextConverter.Parse("1R 2R 3R"), result.Layouts[0]);
            AssertValidSolution(table, rack, result.Layouts);
        }

        [Fact]
        public void Solve_RearrangesTableRunIntoGroupAndShorterRun()
        {
            TileCounts table = TileCountsTextConverter.Parse("5R 6R 7R 8R");
            TileCounts rack = TileCountsTextConverter.Parse("5B 5K");

            MoveSolverResult result = MoveSolver.Solve(table, rack);

            Assert.True(result.IsPossible);
            Assert.Equal(2, result.TilesPlacedFromRack);
            Assert.Equal(2, result.Layouts.Count);
            AssertContainsLayout(result.Layouts, "5R 5B 5K");
            AssertContainsLayout(result.Layouts, "6R 7R 8R");
            AssertValidSolution(table, rack, result.Layouts);
        }

        [Fact]
        public void Solve_RearrangesRunByMakingGroupFromItsLastTile()
        {
            TileCounts table = TileCountsTextConverter.Parse("3R 4R 5R 6R");
            TileCounts rack = TileCountsTextConverter.Parse("6B 6K");

            MoveSolverResult result = MoveSolver.Solve(table, rack);

            Assert.True(result.IsPossible);
            Assert.Equal(2, result.TilesPlacedFromRack);
            Assert.Equal(2, result.Layouts.Count);
            AssertContainsLayout(result.Layouts, "6R 6B 6K");
            AssertContainsLayout(result.Layouts, "3R 4R 5R");
            AssertValidSolution(table, rack, result.Layouts);
        }

        [Fact]
        public void Solve_ReturnsImpossibleWhenTableCannotBeLaidOutWithRackTiles()
        {
            TileCounts table = TileCountsTextConverter.Parse("1R 2R 3R 4R 5R 6R");
            TileCounts rack = TileCountsTextConverter.Parse("4B 4K");

            MoveSolverResult result = MoveSolver.Solve(table, rack);

            Assert.False(result.IsPossible);
            Assert.Equal(0, result.TilesPlacedFromRack);
            Assert.Single(result.Layouts);
            Assert.Equal(TileCountsTextConverter.Parse("1R 2R 3R 4R 5R 6R"), result.Layouts[0]);
            AssertValidSolution(table, rack, result.Layouts);
        }

        [Fact]
        public void Solve_WithEmptyTable_PreservesExistingBehavior()
        {
            TileCounts table = TileCountsTextConverter.Parse(string.Empty);
            TileCounts rack = TileCountsTextConverter.Parse("1R 2R 3R 4R");

            MoveSolverResult result = MoveSolver.Solve(table, rack);

            Assert.True(result.IsPossible);
            Assert.Equal(4, result.TilesPlacedFromRack);
            Assert.Single(result.Layouts);
            Assert.Equal(TileCountsTextConverter.Parse("1R 2R 3R 4R"), result.Layouts[0]);
            AssertValidSolution(table, rack, result.Layouts);
        }

        private static void AssertContainsLayout(IReadOnlyList<TileCounts> layouts, string expectedText)
        {
            TileCounts expected = TileCountsTextConverter.Parse(expectedText);
            Assert.Contains(layouts, layout => layout.Equals(expected));
        }

        private static void AssertValidSolution(TileCounts table, TileCounts rack, IReadOnlyList<TileCounts> layouts)
        {
            bool isValid = SolutionVerifier.IsValid(table, rack, layouts, out string error);

            Assert.True(isValid, error);
        }
    }
}
