using System;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public class TableRulesTests
    {
        [Fact]
        public void ReplaceLayouts_RejectsInvalidLayoutAndPreservesCurrentTable()
        {
            var table = new Table();
            table.ReplaceLayouts(new[] { TileCountsTextConverter.Parse("1R 2R 3R") });

            Assert.Throws<ArgumentException>(() => table.ReplaceLayouts(new[]
            {
                TileCountsTextConverter.Parse("1R 2R 4R")
            }));

            Assert.Equal(TileCountsTextConverter.Parse("1R 2R 3R"), table.GetTileCounts());
        }

        [Fact]
        public void ReplaceLayouts_RejectsMoreThanTwoCopiesOfAnyTile()
        {
            var table = new Table();
            TileCounts run = TileCountsTextConverter.Parse("1R 2R 3R");

            Assert.Throws<ArgumentException>(() => table.ReplaceLayouts(new[] { run, run, run }));

            Assert.Empty(table.Layouts);
        }

        [Fact]
        public void Layouts_ReturnsSnapshotsThatCannotMutateTableState()
        {
            var table = new Table();
            table.ReplaceLayouts(new[] { TileCountsTextConverter.Parse("1R 2R 3R") });

            table.Layouts[0].Remove(new Tile(TileColor.Red, 1));

            Assert.Equal(TileCountsTextConverter.Parse("1R 2R 3R"), table.GetTileCounts());
        }
    }
}
