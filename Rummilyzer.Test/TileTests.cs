using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests;

public class TileTests
{
    [Fact]
    public void TwoTilesWithSameValues_AreEqual()
    {
        var first = new Tile(TileColor.Red, 5);
        var second = new Tile(TileColor.Red, 5);

        Assert.True(first.Equals(second));
        Assert.Equal(first, second);
    }

    [Fact]
    public void TilesWithDifferentValues_AreNotEqual()
    {
        var tile = new Tile(TileColor.Red, 5);

        Assert.False(tile.Equals(new Tile(TileColor.Blue, 5)));
        Assert.False(tile.Equals(new Tile(TileColor.Red, 6)));
        Assert.False(tile.Equals(new Tile(TileColor.Red, 5, true)));
        Assert.False(tile.Equals((object?)null));
    }

    [Fact]
    public void EqualTiles_HaveEqualHashCodes()
    {
        var first = new Tile(TileColor.Black, 12);
        var second = new Tile(TileColor.Black, 12);

        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Theory]
    [InlineData(TileColor.Red, "5R")]
    [InlineData(TileColor.Blue, "5B")]
    [InlineData(TileColor.Black, "5K")]
    [InlineData(TileColor.Orange, "5O")]
    public void ToString_FormatsNumberAndColor(TileColor color, string expected)
    {
        var tile = new Tile(color, 5);

        Assert.Equal(expected, tile.ToString());
    }

    [Fact]
    public void ToString_FormatsJokerAsJ()
    {
        var joker = new Tile(TileColor.Red, 5, true);

        Assert.Equal("J", joker.ToString());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(14)]
    public void Constructor_NumberOutsideOneToThirteen_Throws(int number)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Tile(TileColor.Red, number));
    }

    [Fact]
    public void JokersWithDifferentColorAndNumber_AreEqual()
    {
        var first = new Tile(TileColor.Red, 1, true);
        var second = new Tile(TileColor.Orange, 13, true);

        Assert.Equal(first, second);
    }
}
