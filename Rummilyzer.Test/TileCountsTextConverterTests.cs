using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests;

public class TileCountsTextConverterTests
{
    [Fact]
    public void Parse_ConvertsTilesAndJokersToCounts()
    {
        TileCounts counts = TileCountsTextConverter.Parse("1R 2R 3R 5B J");

        Assert.Equal(1, counts.Get(TileColor.Red, 1));
        Assert.Equal(1, counts.Get(TileColor.Red, 2));
        Assert.Equal(1, counts.Get(TileColor.Red, 3));
        Assert.Equal(1, counts.Get(TileColor.Blue, 5));
        Assert.Equal(1, counts.JokerCount);
        Assert.Equal(5, counts.Total());
    }

    [Fact]
    public void Parse_IgnoresExtraWhitespaceAndCountsRepeatedTiles()
    {
        TileCounts counts = TileCountsTextConverter.Parse("  10O\t10O   J J ");

        Assert.Equal(2, counts.Get(TileColor.Orange, 10));
        Assert.Equal(2, counts.JokerCount);
        Assert.Equal(4, counts.Total());
    }

    [Fact]
    public void Format_ReturnsCanonicalTileText()
    {
        TileCounts counts = TileCountsTextConverter.Parse("J 5B 3R 1R 2R 5B 2K 4O");

        string text = TileCountsTextConverter.Format(counts);

        Assert.Equal("1R 2R 3R 5B 5B 2K 4O J", text);
    }

    [Fact]
    public void ParseAndFormat_EmptyTextProducesEmptyCountsAndText()
    {
        TileCounts counts = TileCountsTextConverter.Parse("  \t ");

        Assert.True(counts.IsEmpty());
        Assert.Equal(string.Empty, TileCountsTextConverter.Format(counts));
    }

    [Fact]
    public void ParseFormatParse_PreservesAllTileCounts()
    {
        TileCounts original = TileCountsTextConverter.Parse("J 1R 1R 13O 5B 5B 7K J");
        string formatted = TileCountsTextConverter.Format(original);
        TileCounts roundTripped = TileCountsTextConverter.Parse(formatted);

        Assert.Equal(original.Total(), roundTripped.Total());
        Assert.Equal(original.JokerCount, roundTripped.JokerCount);
        for (int color = 0; color < 4; color++)
        {
            for (int number = 1; number <= 13; number++)
            {
                Assert.Equal(original.Get((TileColor)color, number), roundTripped.Get((TileColor)color, number));
            }
        }
    }

    [Theory]
    [InlineData("0R")]
    [InlineData("14R")]
    [InlineData("R")]
    [InlineData("1X")]
    [InlineData("JR")]
    [InlineData("1r")]
    [InlineData("1.5R")]
    [InlineData("JJJ")]
    public void Parse_InvalidTileToken_ThrowsFormatException(string text)
    {
        Assert.Throws<FormatException>(() => TileCountsTextConverter.Parse(text));
    }

    [Fact]
    public void Parse_NullText_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => TileCountsTextConverter.Parse(null));
    }

    [Fact]
    public void Format_NullCounts_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => TileCountsTextConverter.Format(null));
    }
}
