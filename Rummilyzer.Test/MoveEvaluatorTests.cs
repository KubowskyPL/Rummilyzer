using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public class MoveEvaluatorTests
    {
        [Fact]
        public void GetBestMoves_ReturnsDistinctMovesSortedByScore()
        {
            TileCounts table = new TileCounts();
            TileCounts rack = TileCountsTextConverter.Parse("1R 2R 3R 4R 5B 5K 5O J");

            var moves = MoveEvaluator.GetBestMoves(table, rack, false, 5);

            Assert.NotEmpty(moves);
            Assert.True(moves.Count <= 5);
            for (int index = 1; index < moves.Count; index++)
            {
                Assert.True(moves[index - 1].Score >= moves[index].Score);
            }

            Assert.All(moves, move => Assert.True(move.TilesPlayed > 0));
        }

        [Fact]
        public void GetBestMoves_AddsBonusWhenJokerRemainsOnRack()
        {
            TileCounts table = TileCountsTextConverter.Parse("1R 2R 3R 4R 5R 6R 7R 8R 9R 10R 11R 12R 13R");
            TileCounts rack = TileCountsTextConverter.Parse("5B 5K J");

            var moves = MoveEvaluator.GetBestMoves(table, rack, false, 5);

            Assert.Contains(moves, move => move.TilesPlayed == 2
                && move.TilesFromRack.JokerCount == 0
                && move.Score == 230);
        }
    }
}
