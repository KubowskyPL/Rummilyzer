using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public class SimpleBotTests
    {
        [Fact]
        public void PlayTurn_AppliesFirstLayAndRecordsHistory()
        {
            var game = new GameState(2, new System.Random(1234));
            TileCounts rack = game.PlayerRacks[0].Tiles;
            Clear(rack);
            rack.Add(new Tile(TileColor.Red, 10));
            rack.Add(new Tile(TileColor.Red, 11));
            rack.Add(new Tile(TileColor.Red, 12));
            rack.Add(new Tile(TileColor.Blue, 4));

            bool finished = new SimpleBot().PlayTurn(game);

            Assert.False(finished);
            Assert.True(game.HasMadeFirstLay(0));
            Assert.Single(game.Table.Layouts);
            Assert.Equal(TileCountsTextConverter.Parse("10R 11R 12R"), game.Table.Layouts[0]);
            Assert.Single(game.History.Turns);
            Assert.Equal("10R 11R 12R", game.History.Turns[0].TilesPlayed);
            Assert.Equal(1, game.CurrentPlayerIndex);
        }

        [Fact]
        public void PlayGame_TwoBotsFinishADealtGame()
        {
            var game = new GameState(2, new System.Random(1234));
            int turns = new SimpleBot().PlayGame(game, 10000);

            Assert.True(game.IsFinished);
            Assert.InRange(turns, 1, 10000);
            Assert.NotEmpty(game.History.Turns);
        }

        [Fact]
        public void MonteCarloBot_AppliesAValidFirstLay()
        {
            var game = new GameState(2, new System.Random(1234));
            Clear(game.PlayerRacks[0].Tiles);
            game.PlayerRacks[0].Tiles.Add(new Tile(TileColor.Red, 10));
            game.PlayerRacks[0].Tiles.Add(new Tile(TileColor.Red, 11));
            game.PlayerRacks[0].Tiles.Add(new Tile(TileColor.Red, 12));
            game.PlayerRacks[0].Tiles.Add(new Tile(TileColor.Blue, 4));

            bool finished = new SimpleBot(BotDifficulty.MonteCarlo, new System.Random(5678), 4).PlayTurn(game);

            Assert.False(finished);
            Assert.True(game.HasMadeFirstLay(0));
            Assert.Single(game.History.Turns);
            Assert.Equal("10R 11R 12R", game.History.Turns[0].TilesPlayed);
        }

        [Fact]
        public void EasyBot_PlaysTheMostTilesAmongAvailableMoves()
        {
            var game = new GameState(2, new System.Random(1234));
            TileCounts rack = game.PlayerRacks[0].Tiles;
            Clear(rack);
            rack.Add(new Tile(TileColor.Red, 4));
            rack.Add(new Tile(TileColor.Red, 5));
            rack.Add(new Tile(TileColor.Red, 6));
            rack.Add(new Tile(TileColor.Red, 13));
            rack.Add(new Tile(TileColor.Blue, 13));
            rack.Add(new Tile(TileColor.Black, 13));
            rack.Add(new Tile(TileColor.Orange, 1));

            int maximumTilesPlayed = 0;
            foreach (Move move in game.GetBestMoves(rack.Total() + 1))
            {
                maximumTilesPlayed = System.Math.Max(maximumTilesPlayed, move.TilesPlayed);
            }

            var easyBot = new SimpleBot(BotDifficulty.Random, new System.Random(5678));
            easyBot.PlayTurn(game);

            TileCounts tilesPlayed = TileCountsTextConverter.Parse(game.History.Turns[0].TilesPlayed);
            Assert.Equal(maximumTilesPlayed, tilesPlayed.Total());
        }

        [Fact]
        public void EasyBot_AddsRackTileToAnExistingRun()
        {
            var game = new GameState(2, new System.Random(1234));
            TileCounts firstRack = game.PlayerRacks[0].Tiles;
            Clear(firstRack);
            firstRack.Add(new Tile(TileColor.Red, 10));
            firstRack.Add(new Tile(TileColor.Red, 11));
            firstRack.Add(new Tile(TileColor.Red, 12));
            firstRack.Add(new Tile(TileColor.Orange, 7));
            Move openingMove = Assert.Single(game.GetBestMoves(1));
            game.ApplyMove(openingMove);

            TileCounts secondRack = game.PlayerRacks[1].Tiles;
            Clear(secondRack);
            secondRack.Add(new Tile(TileColor.Blue, 10));
            secondRack.Add(new Tile(TileColor.Blue, 11));
            secondRack.Add(new Tile(TileColor.Blue, 12));
            secondRack.Add(new Tile(TileColor.Orange, 8));
            Move secondOpeningMove = Assert.Single(game.GetBestMoves(1));
            game.ApplyMove(secondOpeningMove);
            game.PlayerRacks[0].Tiles.Add(new Tile(TileColor.Red, 9));
            game.PlayerRacks[0].Tiles.Add(new Tile(TileColor.Black, 1));
            game.PlayerRacks[0].Tiles.Add(new Tile(TileColor.Black, 2));
            game.PlayerRacks[0].Tiles.Add(new Tile(TileColor.Black, 3));

            new SimpleBot(BotDifficulty.Random, new System.Random(5678)).PlayTurn(game);

            Assert.Equal(3, game.Table.Layouts.Count);
            Assert.Equal("9R 10R 11R 12R", TileCountsTextConverter.Format(game.Table.Layouts[0]));
            Assert.Equal("10B 11B 12B", TileCountsTextConverter.Format(game.Table.Layouts[1]));
            Assert.Equal("1K 2K 3K", TileCountsTextConverter.Format(game.Table.Layouts[2]));
            Assert.Equal("9R 1K 2K 3K", game.History.Turns[2].TilesPlayed);
        }

        [Fact]
        public void EasyBots_PlayFullGamesWithoutInvalidMoves()
        {
            for (int seed = 0; seed < 3; seed++)
            {
                var game = new GameState(2, new System.Random(seed));
                var bots = new[]
                {
                    new SimpleBot(BotDifficulty.Random, new System.Random(seed + 100)),
                    new SimpleBot(BotDifficulty.Random, new System.Random(seed + 200))
                };

                int turns = new SimpleBot().PlayGame(game, bots, 5000);

                Assert.True(game.IsFinished || turns == 5000);
                Assert.NotEmpty(game.History.Turns);
            }
        }

        [Fact]
        public void PlayGame_DifferentBotDifficultiesCanPlayAgainstEachOther()
        {
            var game = new GameState(2, new System.Random(1234));
            while (game.Bag.Total() > 0)
            {
                game.Bag.DrawRandom(new System.Random(game.Bag.Total()));
            }

            foreach (Rack rack in game.PlayerRacks)
            {
                Clear(rack.Tiles);
                rack.Tiles.Add(new Tile(TileColor.Red, 1));
                rack.Tiles.Add(new Tile(TileColor.Blue, 2));
            }

            var bots = new[]
            {
                new SimpleBot(BotDifficulty.Random, new System.Random(1)),
                new SimpleBot(BotDifficulty.MonteCarlo, new System.Random(2), 2)
            };
            int turns = new SimpleBot().PlayGame(game, bots, 10);

            Assert.Equal(2, turns);
            Assert.True(game.IsFinished);
            Assert.Null(game.WinnerPlayerIndex);
            Assert.Equal(new[] { "Pass", "Pass" }, game.History.Turns.ConvertAll(turn => turn.Action));
        }

        [Fact]
        public void SimpleBot_RejectsInvalidDifficultyAndMonteCarloCount()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                new SimpleBot((BotDifficulty)99, new System.Random(1)));
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                new SimpleBot(BotDifficulty.MonteCarlo, new System.Random(1), 0));
        }

        [Fact]
        public void PlayGame_BotsPassUntilEmptyBagAndGameEnds()
        {
            var game = new GameState(2, new System.Random(1234));
            var drainRandom = new System.Random(4321);
            while (game.Bag.Total() > 0)
            {
                game.Bag.DrawRandom(drainRandom);
            }

            foreach (Rack rack in game.PlayerRacks)
            {
                TileCounts tiles = rack.Tiles;
                for (int color = 0; color < 4; color++)
                {
                    for (int number = 1; number <= 13; number++)
                    {
                        int amount = tiles.Get((TileColor)color, number);
                        if (amount > 0)
                        {
                            tiles.Remove(new Tile((TileColor)color, number), amount);
                        }
                    }
                }

                if (tiles.JokerCount > 0)
                {
                    tiles.Remove(new Tile(TileColor.Red, 0, true), tiles.JokerCount);
                }

                tiles.Add(new Tile(TileColor.Red, 1));
                tiles.Add(new Tile(TileColor.Blue, 2));
            }

            var bot = new SimpleBot();
            int turns = bot.PlayGame(game);

            Assert.True(game.IsFinished);
            Assert.Equal(2, turns);
            Assert.Null(game.WinnerPlayerIndex);
            Assert.Equal(2, game.History.Turns.Count);
            Assert.All(game.History.Turns, turn => Assert.Equal(string.Empty, turn.TilesPlayed));
        }

        private static void Clear(TileCounts tiles)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int amount = tiles.Get((TileColor)color, number);
                    if (amount > 0)
                    {
                        tiles.Remove(new Tile((TileColor)color, number), amount);
                    }
                }
            }

            if (tiles.JokerCount > 0)
            {
                tiles.Remove(new Tile(TileColor.Red, 0, true), tiles.JokerCount);
            }
        }
    }
}
