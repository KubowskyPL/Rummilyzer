using System;
using System.Collections.Generic;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public class GameStateMoveIntegrationTests
    {
        [Fact]
        public void GetBestMoves_UsesCurrentRackAndFirstLayRules()
        {
            GameState game = new GameState(2, new Random(1234));
            SetRack(game.PlayerRacks[0].Tiles, "10R 11R 12R 13R");
            game.Table.ReplaceLayouts(new[] { TileCountsTextConverter.Parse("1B 2B 3B") });

            List<Move> moves = game.GetBestMoves(3);

            Assert.NotEmpty(moves);
            Assert.All(moves, move => Assert.True(move.TilesPlayed > 0));
            Assert.Contains(moves, move => move.TilesFromRack.Equals(TileCountsTextConverter.Parse("10R 11R 12R")));
        }

        [Fact]
        public void ApplyMove_UsesCurrentPlayerFirstLayStateAutomatically()
        {
            GameState game = new GameState(2, new Random(1234));
            SetRack(game.PlayerRacks[0].Tiles, "10R 11R 12R 12B 4O");
            SetRack(game.PlayerRacks[1].Tiles, "9B 10B 11B 1K");
            Move firstMove = Assert.Single(game.GetBestMoves(1));
            game.ApplyMove(firstMove);

            Assert.True(game.HasMadeFirstLay(0));
            Assert.Equal(1, game.CurrentPlayerIndex);
            Assert.Equal(TileCountsTextConverter.Parse("10R 11R 12R"), game.Table.GetTileCounts());
            Assert.Equal(TileCountsTextConverter.Parse("12B 4O"), game.PlayerRacks[0].Tiles);

            Move secondMove = Assert.Single(game.GetBestMoves(1));
            game.ApplyMove(secondMove);

            Assert.True(game.HasMadeFirstLay(1));
            Assert.Equal(0, game.CurrentPlayerIndex);
            Assert.Equal(TileCountsTextConverter.Parse("10R 11R 12R 9B 10B 11B"), game.Table.GetTileCounts());

            Move tableMove = Assert.Single(game.GetBestMoves(1));
            Assert.Equal(TileCountsTextConverter.Parse("12B"), tableMove.TilesFromRack);
            game.ApplyMove(tableMove);

            Assert.Equal(TileCountsTextConverter.Parse("10R 11R 12R 9B 10B 11B 12B"), game.Table.GetTileCounts());
            Assert.Equal(1, game.CurrentPlayerIndex);
            Assert.Equal(3, game.History.Turns.Count);
        }

        [Fact]
        public void AnalyzeMove_ComparesCurrentPlayersAttemptWithoutMutatingGame()
        {
            GameState game = new GameState(2, new Random(1234));
            SetRack(game.PlayerRacks[0].Tiles, "10R 11R 12R 13R");
            TileCounts rackBefore = game.PlayerRacks[0].Tiles.Clone();
            Move attemptedMove = new Move(
                new List<TileCounts> { TileCountsTextConverter.Parse("10R 11R 12R") },
                TileCountsTextConverter.Parse("10R 11R 12R"),
                33,
                0);

            MoveAnalysisResult analysis = game.AnalyzeMove(attemptedMove);

            Assert.False(analysis.IsOptimal);
            Assert.True(analysis.BestScore > analysis.PlayedScore);
            Assert.Equal(0, game.CurrentPlayerIndex);
            Assert.Empty(game.Table.Layouts);
            Assert.Equal(rackBefore, game.PlayerRacks[0].Tiles);
            Assert.Empty(game.History.Turns);
        }

        [Fact]
        public void GetBestMoves_ReturnsNoMovesWhenGameIsFinished()
        {
            GameState game = new GameState(2, new Random(1234));
            SetRack(game.PlayerRacks[0].Tiles, "10R 11R 12R");
            game.ApplyMove(new Move(
                new List<TileCounts> { TileCountsTextConverter.Parse("10R 11R 12R") },
                TileCountsTextConverter.Parse("10R 11R 12R"),
                33,
                0), true);

            Assert.Empty(game.GetBestMoves());
        }

        private static void SetRack(TileCounts rack, string text)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int amount = rack.Get((TileColor)color, number);
                    if (amount > 0)
                    {
                        rack.Remove(new Tile((TileColor)color, number), amount);
                    }
                }
            }

            if (rack.JokerCount > 0)
            {
                rack.Remove(new Tile(TileColor.Red, 0, true), rack.JokerCount);
            }

            TileCounts parsed = TileCountsTextConverter.Parse(text);
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int amount = parsed.Get((TileColor)color, number);
                    if (amount > 0)
                    {
                        rack.Add(new Tile((TileColor)color, number), amount);
                    }
                }
            }

            if (parsed.JokerCount > 0)
            {
                rack.Add(new Tile(TileColor.Red, 0, true), parsed.JokerCount);
            }
        }
    }
}
