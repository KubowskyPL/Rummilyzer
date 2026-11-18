using System.Linq;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests;

public class GameStateTests
{
    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    public void Constructor_DealsFourteenTilesAndPreservesAll106Tiles(int playerCount)
    {
        var gameState = new GameState(playerCount, new System.Random(1234));

        int tableTileCount = gameState.Table.Layouts.Sum(layout => layout.Total());
        int rackTileCount = gameState.PlayerRacks.Sum(rack => rack.Tiles.Total());
        int totalTileCount = tableTileCount + rackTileCount + gameState.Bag.Total();

        Assert.Equal(106, totalTileCount);
        Assert.Equal(playerCount, gameState.PlayerRacks.Count);
        Assert.All(gameState.PlayerRacks, rack => Assert.Equal(14, rack.Tiles.Total()));
        Assert.Equal(106 - (playerCount * 14), gameState.Bag.Total());
        Assert.Equal(0, gameState.CurrentPlayerIndex);
    }

    [Fact]
    public void FirstLayFlags_AreTrackedSeparatelyForEachPlayer()
    {
        var gameState = new GameState(2, new System.Random(1234));

        Assert.False(gameState.HasMadeFirstLay(0));
        Assert.False(gameState.HasMadeFirstLay(1));

        gameState.MarkFirstLayCompleted(1);

        Assert.False(gameState.HasMadeFirstLay(0));
        Assert.True(gameState.HasMadeFirstLay(1));
    }
}
