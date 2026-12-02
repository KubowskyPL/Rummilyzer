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
    public void PassOrDraw_RecordsTheDrawnTileInHistory()
    {
        var gameState = new GameState(2, new System.Random(1234));
        int bagCountBefore = gameState.Bag.Total();

        gameState.PassOrDraw();

        GameHistoryTurn turn = Assert.Single(gameState.History.Turns);
        Assert.Equal("Draw", turn.Action);
        Assert.Equal(1, TileCountsTextConverter.Parse(turn.TilesDrawn).Total());
        Assert.Equal(bagCountBefore - 1, gameState.Bag.Total());
        Assert.Equal(1, gameState.CurrentPlayerIndex);

        GameHistory restored = GameHistoryJson.Deserialize(GameHistoryJson.Serialize(gameState.History));
        GameHistoryTurn restoredTurn = Assert.Single(restored.Turns);
        Assert.Equal(turn.Action, restoredTurn.Action);
        Assert.Equal(turn.TilesDrawn, restoredTurn.TilesDrawn);
        Assert.Equal("Draw", new GameHistoryReplay(restored).GetTurn(0).Action);
    }

    [Fact]
    public void FirstLayFlags_AreTrackedSeparatelyForEachPlayer()
    {
        var gameState = new GameState(2, new System.Random(1234));
        PrepareFirstLay(gameState.PlayerRacks[0].Tiles, TileColor.Red);
        PrepareFirstLay(gameState.PlayerRacks[1].Tiles, TileColor.Blue);

        Assert.False(gameState.HasMadeFirstLay(0));
        Assert.False(gameState.HasMadeFirstLay(1));

        gameState.ApplyMove(CreateFirstLay(TileColor.Red), true);

        Assert.True(gameState.HasMadeFirstLay(0));
        Assert.False(gameState.HasMadeFirstLay(1));

        gameState.ApplyMove(CreateFirstLay(TileColor.Blue), true);

        Assert.True(gameState.HasMadeFirstLay(0));
        Assert.True(gameState.HasMadeFirstLay(1));
    }

    private static void PrepareFirstLay(TileCounts rack, TileColor color)
    {
        for (int tileColor = 0; tileColor < 4; tileColor++)
        {
            for (int number = 1; number <= 13; number++)
            {
                int amount = rack.Get((TileColor)tileColor, number);
                if (amount > 0)
                {
                    rack.Remove(new Tile((TileColor)tileColor, number), amount);
                }
            }
        }

        if (rack.JokerCount > 0)
        {
            rack.Remove(new Tile(TileColor.Red, 0, true), rack.JokerCount);
        }

        rack.Add(new Tile(color, 10));
        rack.Add(new Tile(color, 11));
        rack.Add(new Tile(color, 12));
        rack.Add(new Tile(TileColor.Black, 1));
    }

    private static Move CreateFirstLay(TileColor color)
    {
        var layouts = new System.Collections.Generic.List<TileCounts>
        {
            new TileCounts()
        };
        layouts[0].Add(new Tile(color, 10));
        layouts[0].Add(new Tile(color, 11));
        layouts[0].Add(new Tile(color, 12));
        var tilesFromRack = layouts[0].Clone();
        return new Move(layouts, tilesFromRack, 0, 0);
    }
}
