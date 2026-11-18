using System.Linq;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests;

public class GameStateTests
{
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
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
    public void Constructor_DealsBagAndRacksWithTwoOfEveryTileAndTwoJokers()
    {
        var gameState = new GameState(2, new System.Random(1234));
        var random = new System.Random(5678);
        var allTiles = new TileCounts();

        foreach (Rack rack in gameState.PlayerRacks)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    var tile = new Tile((TileColor)color, number);
                    allTiles.Add(tile, rack.Tiles.Get(tile));
                }
            }

            allTiles.Add(new Tile(TileColor.Red, 0, true), rack.Tiles.JokerCount);
        }

        while (gameState.Bag.Total() > 0)
        {
            allTiles.Add(gameState.Bag.DrawRandom(random));
        }

        for (int color = 0; color < 4; color++)
        {
            for (int number = 1; number <= 13; number++)
            {
                Assert.Equal(2, allTiles.Get((TileColor)color, number));
            }
        }

        Assert.Equal(2, allTiles.JokerCount);
        Assert.Equal(106, allTiles.Total());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void Constructor_PlayerCountOutsideTwoToFour_Throws(int playerCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameState(playerCount, new System.Random(1234)));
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
