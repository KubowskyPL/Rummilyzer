using System.Linq;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests;

public class TileLayoutGeneratorTests
{
    [Fact]
    public void GenerateAll_ReturnsExactly329ValidUniqueLayoutsWithoutJokers()
    {
        var layouts = TileLayoutGenerator.GenerateAll();

        Assert.Equal(329, layouts.Count);
        Assert.Equal(264, layouts.Count(layout => layout.IsValidRun()));
        Assert.Equal(65, layouts.Count(layout => layout.IsValidGroup()));
        Assert.All(layouts, layout => Assert.Equal(0, layout.JokerCount));
        Assert.Equal(329, layouts.Select(TileCountsTextConverter.Format).Distinct().Count());
    }
}
