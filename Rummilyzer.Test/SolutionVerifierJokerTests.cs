using System.Collections.Generic;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public class SolutionVerifierJokerTests
    {
        [Fact]
        public void IsValid_AcceptsRunWithRackJoker()
        {
            TileCounts rack = TileCountsTextConverter.Parse("1R 3R J");
            IReadOnlyList<TileCounts> layouts = new List<TileCounts>
            {
                TileCountsTextConverter.Parse("1R 3R J")
            };

            bool valid = SolutionVerifier.IsValid(new TileCounts(), rack, layouts, out string error);

            Assert.True(valid, error);
        }

        [Fact]
        public void IsValid_AcceptsTableJokerThatRemainsInRearrangedLayout()
        {
            TileCounts table = TileCountsTextConverter.Parse("1R 3R J");
            TileCounts rack = TileCountsTextConverter.Parse("2R");
            IReadOnlyList<TileCounts> layouts = new List<TileCounts>
            {
                TileCountsTextConverter.Parse("1R 2R 3R J")
            };

            bool valid = SolutionVerifier.IsValid(table, rack, layouts, out string error);

            Assert.True(valid, error);
        }
    }
}
