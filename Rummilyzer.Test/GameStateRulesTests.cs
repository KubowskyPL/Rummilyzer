using System;
using System.Collections.Generic;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public class GameStateRulesTests
    {
        [Fact]
        public void ApplyMove_RejectsFirstLayBelowThirtyPointsWithoutChangingGameState()
        {
            GameState game = CreateGameWithRack("1R 2R 3R");
            Move move = CreateMove("1R 2R 3R", "1R 2R 3R");

            Assert.Throws<ArgumentException>(() => game.ApplyMove(move, true));

            Assert.Equal(TileCountsTextConverter.Parse("1R 2R 3R"), game.PlayerRacks[0].Tiles);
            Assert.Empty(game.Table.Layouts);
            Assert.False(game.HasMadeFirstLay(0));
            Assert.Equal(0, game.CurrentPlayerIndex);
            Assert.Empty(game.History.Turns);
        }

        [Fact]
        public void ApplyMove_RejectsInvalidLayoutWithoutChangingGameState()
        {
            GameState game = CreateGameWithRack("1R 2R 4R");
            Move move = CreateMove("1R 2R 4R", "1R 2R 4R");

            Assert.Throws<ArgumentException>(() => game.ApplyMove(move, true));

            Assert.Equal(TileCountsTextConverter.Parse("1R 2R 4R"), game.PlayerRacks[0].Tiles);
            Assert.Empty(game.Table.Layouts);
            Assert.Empty(game.History.Turns);
        }

        [Fact]
        public void ApplyMove_RejectsMoveThatOmitsExistingTableTile()
        {
            GameState game = CreateGameWithRack(string.Empty);
            CompleteFirstLaysForBothPlayers(game);
            Clear(game.PlayerRacks[0].Tiles);
            game.PlayerRacks[0].Tiles.Add(new Tile(TileColor.Red, 13));
            Move move = CreateMove("11R 12R 13R", "13R");

            Assert.Throws<ArgumentException>(() => game.ApplyMove(move, false));

            Assert.Equal(TileCountsTextConverter.Parse("13R"), game.PlayerRacks[0].Tiles);
            Assert.Equal(2, game.Table.Layouts.Count);
            Assert.Equal(0, game.CurrentPlayerIndex);
            Assert.Equal(2, game.History.Turns.Count);
        }

        [Fact]
        public void ApplyMove_AcceptsLegalFirstLayAndAdvancesTurn()
        {
            GameState game = CreateGameWithRack("10R 11R 12R 4B");
            Move move = CreateMove("10R 11R 12R", "10R 11R 12R");

            game.ApplyMove(move, true);

            Assert.True(game.HasMadeFirstLay(0));
            Assert.Equal(1, game.CurrentPlayerIndex);
            Assert.Equal(TileCountsTextConverter.Parse("10R 11R 12R"), game.Table.GetTileCounts());
            Assert.Equal(TileCountsTextConverter.Parse("4B"), game.PlayerRacks[0].Tiles);
            Assert.Single(game.History.Turns);
        }

        [Fact]
        public void ApplyMove_AcceptsLegalTableExtensionAndDeclaresWinnerWhenRackIsEmpty()
        {
            GameState game = CreateGameWithRack(string.Empty);
            CompleteFirstLaysForBothPlayers(game);
            Clear(game.PlayerRacks[0].Tiles);
            game.PlayerRacks[0].Tiles.Add(new Tile(TileColor.Red, 13));
            var layouts = new List<TileCounts>
            {
                TileCountsTextConverter.Parse("10R 11R 12R 13R"),
                TileCountsTextConverter.Parse("10B 11B 12B")
            };
            Move move = new Move(layouts, TileCountsTextConverter.Parse("13R"), 13, 0);

            game.ApplyMove(move, false);

            Assert.True(game.IsFinished);
            Assert.Equal(0, game.WinnerPlayerIndex);
            Assert.Equal(TileCountsTextConverter.Parse("10R 11R 12R 13R 10B 11B 12B"), game.Table.GetTileCounts());
            Assert.Equal(0, game.PlayerRacks[0].Tiles.Total());
            Assert.Equal(3, game.History.Turns.Count);
            Assert.Throws<InvalidOperationException>(() => game.PassOrDraw());
        }

        [Fact]
        public void PassOrDraw_DrawsOneTileAndAdvancesWithoutCompletingFirstLay()
        {
            GameState game = CreateGameWithRack(string.Empty);
            int rackBefore = game.PlayerRacks[0].Tiles.Total();
            int bagBefore = game.Bag.Total();

            game.PassOrDraw();

            Assert.Equal(rackBefore + 1, game.PlayerRacks[0].Tiles.Total());
            Assert.Equal(bagBefore - 1, game.Bag.Total());
            Assert.Equal(1, game.CurrentPlayerIndex);
            Assert.False(game.HasMadeFirstLay(0));
            Assert.Single(game.History.Turns);
        }

        private static GameState CreateGameWithRack(string rackText)
        {
            var game = new GameState(2, new Random(1234));
            TileCounts rack = game.PlayerRacks[0].Tiles;
            Clear(rack);
            AddCounts(rack, TileCountsTextConverter.Parse(rackText));
            return game;
        }

        private static void CompleteFirstLaysForBothPlayers(GameState game)
        {
            Clear(game.PlayerRacks[0].Tiles);
            Clear(game.PlayerRacks[1].Tiles);
            game.PlayerRacks[0].Tiles.Add(new Tile(TileColor.Red, 10));
            game.PlayerRacks[0].Tiles.Add(new Tile(TileColor.Red, 11));
            game.PlayerRacks[0].Tiles.Add(new Tile(TileColor.Red, 12));
            game.PlayerRacks[0].Tiles.Add(new Tile(TileColor.Black, 1));
            game.PlayerRacks[1].Tiles.Add(new Tile(TileColor.Blue, 10));
            game.PlayerRacks[1].Tiles.Add(new Tile(TileColor.Blue, 11));
            game.PlayerRacks[1].Tiles.Add(new Tile(TileColor.Blue, 12));
            game.PlayerRacks[1].Tiles.Add(new Tile(TileColor.Black, 2));
            game.ApplyMove(CreateMove("10R 11R 12R", "10R 11R 12R"), true);
            game.ApplyMove(CreateMove("10B 11B 12B", "10B 11B 12B"), true);
        }

        private static Move CreateMove(string layoutText, string tilesFromRackText)
        {
            return new Move(
                new List<TileCounts> { TileCountsTextConverter.Parse(layoutText) },
                TileCountsTextConverter.Parse(tilesFromRackText),
                0,
                0);
        }

        private static void Clear(TileCounts counts)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int amount = counts.Get((TileColor)color, number);
                    if (amount > 0)
                    {
                        counts.Remove(new Tile((TileColor)color, number), amount);
                    }
                }
            }

            if (counts.JokerCount > 0)
            {
                counts.Remove(new Tile(TileColor.Red, 0, true), counts.JokerCount);
            }
        }

        private static void AddCounts(TileCounts target, TileCounts source)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int amount = source.Get((TileColor)color, number);
                    if (amount > 0)
                    {
                        target.Add(new Tile((TileColor)color, number), amount);
                    }
                }
            }

            if (source.JokerCount > 0)
            {
                target.Add(new Tile(TileColor.Red, 0, true), source.JokerCount);
            }
        }
    }
}
