using System.Collections.Generic;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public class SolutionVerifierTests
    {
        [Fact]
        public void IsValid_ReturnsTrueForValidSolutionAndUsesRackDifference()
        {
            TileCounts table = TileCountsTextConverter.Parse("1R 2R 3R");
            TileCounts rack = TileCountsTextConverter.Parse("4R 5R 6R");
            IReadOnlyList<TileCounts> layouts = new List<TileCounts>
            {
                TileCountsTextConverter.Parse("1R 2R 3R"),
                TileCountsTextConverter.Parse("4R 5R 6R")
            };

            bool isValid = SolutionVerifier.IsValid(table, rack, layouts, out string error);

            Assert.True(isValid, error);
            Assert.Equal(string.Empty, error);
        }

        [Fact]
        public void IsValid_ReturnsFalseForInvalidLayout()
        {
            TileCounts table = new TileCounts();
            TileCounts rack = TileCountsTextConverter.Parse("1R 2R 4R");
            IReadOnlyList<TileCounts> layouts = new List<TileCounts>
            {
                TileCountsTextConverter.Parse("1R 2R 4R")
            };

            bool isValid = SolutionVerifier.IsValid(table, rack, layouts, out string error);

            Assert.False(isValid);
            Assert.Contains("neither a valid run nor a valid group", error);
        }

        [Fact]
        public void IsValid_ReturnsFalseWhenATableTileIsOmitted()
        {
            TileCounts table = TileCountsTextConverter.Parse("1R 2R 3R");
            TileCounts rack = TileCountsTextConverter.Parse("4R");
            IReadOnlyList<TileCounts> layouts = new List<TileCounts>
            {
                TileCountsTextConverter.Parse("2R 3R 4R")
            };

            bool isValid = SolutionVerifier.IsValid(table, rack, layouts, out string error);

            Assert.False(isValid);
            Assert.Contains("does not use every tile from the table", error);
        }

        [Fact]
        public void IsValid_ReturnsFalseWhenSolutionUsesSameTilesMoreOftenThanAvailable()
        {
            TileCounts table = new TileCounts();
            TileCounts rack = TileCountsTextConverter.Parse("1R 2R 3R");
            IReadOnlyList<TileCounts> layouts = new List<TileCounts>
            {
                TileCountsTextConverter.Parse("1R 2R 3R"),
                TileCountsTextConverter.Parse("1R 2R 3R")
            };

            bool isValid = SolutionVerifier.IsValid(table, rack, layouts, out string error);

            Assert.False(isValid);
            Assert.Contains("more tiles than are available", error);
        }

        [Fact]
        public void IsValid_ReturnsFalseWhenSolutionUsesUnavailableTile()
        {
            TileCounts table = TileCountsTextConverter.Parse("1R 2R 3R");
            TileCounts rack = TileCountsTextConverter.Parse("4R 5R 6R");
            IReadOnlyList<TileCounts> layouts = new List<TileCounts>
            {
                TileCountsTextConverter.Parse("1R 2R 3R"),
                TileCountsTextConverter.Parse("4R 5R 6R"),
                TileCountsTextConverter.Parse("7R 8R 9R")
            };

            bool isValid = SolutionVerifier.IsValid(table, rack, layouts, out string error);

            Assert.False(isValid);
            Assert.Contains("more tiles than are available", error);
        }
    }
}
