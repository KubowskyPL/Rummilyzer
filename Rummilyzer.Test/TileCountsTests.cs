using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests;

public class TileCountsTests
{
    [Fact]
    public void AddAndGet_TracksTileCounts()
    {
        var counts = new TileCounts();
        var tile = new Tile(TileColor.Red, 5);

        counts.Add(tile);
        counts.Add(tile, 2);

        Assert.Equal(3, counts.Get(TileColor.Red, 5));
        Assert.Equal(3, counts.Get(tile));
        Assert.Equal(3, counts.Total());
        Assert.False(counts.IsEmpty());
    }

    [Fact]
    public void AddAndGet_TracksJokers()
    {
        var counts = new TileCounts();
        var joker = new Tile(TileColor.Red, 0, true);

        counts.Add(joker, 2);

        Assert.Equal(2, counts.JokerCount);
        Assert.Equal(2, counts.Get(joker));
        Assert.Equal(2, counts.Total());
    }

    [Fact]
    public void Remove_DecrementsTileAndJokerCounts()
    {
        var counts = new TileCounts();
        var tile = new Tile(TileColor.Blue, 13);
        var joker = new Tile(TileColor.Black, 1, true);
        counts.Add(tile, 2);
        counts.Add(joker);

        counts.Remove(tile);
        counts.Remove(joker);

        Assert.Equal(1, counts.Get(tile));
        Assert.Equal(0, counts.JokerCount);
        Assert.Equal(1, counts.Total());
    }

    [Fact]
    public void Remove_MoreThanAvailable_ThrowsWithoutChangingCounts()
    {
        var counts = new TileCounts();
        var tile = new Tile(TileColor.Red, 5);
        counts.Add(tile);

        Assert.Throws<InvalidOperationException>(() => counts.Remove(tile, 2));
        Assert.Equal(1, counts.Get(tile));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(14)]
    [InlineData(-1)]
    public void Get_NumberOutsideOneToThirteen_Throws(int number)
    {
        var counts = new TileCounts();

        Assert.Throws<ArgumentOutOfRangeException>(() => counts.Get(TileColor.Red, number));
    }

    [Fact]
    public void AddAndRemove_NegativeAmount_Throw()
    {
        var counts = new TileCounts();
        var tile = new Tile(TileColor.Red, 5);

        Assert.Throws<ArgumentOutOfRangeException>(() => counts.Add(tile, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => counts.Remove(tile, -1));
        Assert.True(counts.IsEmpty());
    }

    [Fact]
    public void Clone_CopiesCountsIndependently()
    {
        var counts = new TileCounts();
        var tile = new Tile(TileColor.Orange, 7);
        var joker = new Tile(TileColor.Red, 0, true);
        counts.Add(tile, 2);
        counts.Add(joker);

        TileCounts clone = counts.Clone();
        clone.Remove(tile);
        clone.Remove(joker);

        Assert.Equal(2, counts.Get(tile));
        Assert.Equal(1, counts.JokerCount);
        Assert.Equal(1, clone.Get(tile));
        Assert.Equal(0, clone.JokerCount);
    }

    [Fact]
    public void IsEmpty_ReturnsTrueForNewOrClearedCounts()
    {
        var counts = new TileCounts();
        var tile = new Tile(TileColor.Black, 1);

        Assert.True(counts.IsEmpty());
        counts.Add(tile);
        Assert.False(counts.IsEmpty());
        counts.Remove(tile);
        Assert.True(counts.IsEmpty());
    }

    [Theory]
    [InlineData("1R 2R 3R")]
    [InlineData("11R 12R 13R")]
    [InlineData("1B 2B 3B 4B 5B 6B 7B 8B 9B 10B 11B 12B 13B")]
    public void IsValidRun_ReturnsTrueForConsecutiveSameColorTiles(string text)
    {
        TileCounts counts = TileCountsTextConverter.Parse(text);

        Assert.True(counts.IsValidRun());
        Assert.False(counts.IsValidGroup());
    }

    [Theory]
    [InlineData("1R 2R")]
    [InlineData("1R 2R 4R")]
    [InlineData("1R 2B 3R")]
    [InlineData("12R 13R 1R")]
    [InlineData("1R 1R 2R")]
    [InlineData("1R 1R 2R 2R 3R 3R")]
    [InlineData("1R 2R 3R J")]
    public void IsValidRun_ReturnsFalseForInvalidRun(string text)
    {
        TileCounts counts = TileCountsTextConverter.Parse(text);

        Assert.False(counts.IsValidRun());
    }

    [Theory]
    [InlineData("5R 5B 5K")]
    [InlineData("13R 13B 13K 13O")]
    public void IsValidGroup_ReturnsTrueForSameNumberAndDifferentColors(string text)
    {
        TileCounts counts = TileCountsTextConverter.Parse(text);

        Assert.True(counts.IsValidGroup());
        Assert.False(counts.IsValidRun());
    }

    [Theory]
    [InlineData("5R 5B")]
    [InlineData("5R 5B 5K 5O 5R")]
    [InlineData("5R 5B 6K")]
    [InlineData("5R 5R 5B")]
    [InlineData("5R 5B 5K J")]
    public void IsValidGroup_ReturnsFalseForInvalidGroup(string text)
    {
        TileCounts counts = TileCountsTextConverter.Parse(text);

        Assert.False(counts.IsValidGroup());
    }

    [Fact]
    public void EmptyCounts_AreNotAValidRunOrGroup()
    {
        var counts = new TileCounts();

        Assert.False(counts.IsValidRun());
        Assert.False(counts.IsValidGroup());
    }

    [Fact]
    public void EqualTileCounts_AreEqual()
    {
        TileCounts first = TileCountsTextConverter.Parse("1R 1R 2B J");
        TileCounts second = TileCountsTextConverter.Parse("J 2B 1R 1R");

        Assert.True(first.Equals(second));
    }

    [Fact]
    public void EqualTileCounts_HaveEqualHashCodes()
    {
        TileCounts first = TileCountsTextConverter.Parse("1R 1R 2B J");
        TileCounts second = TileCountsTextConverter.Parse("J 2B 1R 1R");

        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void DifferentTileCounts_AreNotEqual()
    {
        TileCounts first = TileCountsTextConverter.Parse("1R 2B");
        TileCounts second = TileCountsTextConverter.Parse("1R 3B");

        Assert.False(first.Equals(second));
    }
}
