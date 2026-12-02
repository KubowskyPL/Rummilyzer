using System.Collections.Generic;
using System.IO;
using Rummilyzer.Core.Models;

namespace Rummilyzer.Tests
{
    public class GameHistoryTests
    {
        [Fact]
        public void JsonFileRoundTrip_PreservesTurnPlayerAndTableLayouts()
        {
            var history = new GameHistory();
            history.RecordTurn(
                1,
                new List<TileCounts> { TileCountsTextConverter.Parse("1R 2R 3R") },
                new List<TileCounts>
                {
                    TileCountsTextConverter.Parse("1R 2R 3R"),
                    TileCountsTextConverter.Parse("5B 6B 7B")
                },
                TileCountsTextConverter.Parse("5B 6B 7B"));

            string path = Path.Combine(Path.GetTempPath(), System.Guid.NewGuid().ToString("N") + ".json");
            try
            {
                GameHistoryJson.Save(path, history);
                GameHistory restored = GameHistoryJson.Load(path);

                Assert.Single(restored.Turns);
                Assert.Equal(1, restored.Turns[0].PlayerIndex);
                Assert.Equal(new[] { "1R 2R 3R" }, restored.Turns[0].TableBefore);
                Assert.Equal(new[] { "1R 2R 3R", "5B 6B 7B" }, restored.Turns[0].TableAfter);
                Assert.Equal("5B 6B 7B", restored.Turns[0].TilesPlayed);
                Assert.Equal("Play", restored.Turns[0].Action);
                Assert.Equal(string.Empty, restored.Turns[0].TilesDrawn);
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }

        [Fact]
        public void Replay_StepsForwardBackwardAndSeeksAcrossTurns()
        {
            var history = new GameHistory();
            history.RecordTurn(
                0,
                new List<TileCounts>(),
                new List<TileCounts> { TileCountsTextConverter.Parse("1R 2R 3R") },
                TileCountsTextConverter.Parse("1R 2R 3R"));
            history.RecordTurn(
                1,
                new List<TileCounts> { TileCountsTextConverter.Parse("1R 2R 3R") },
                new List<TileCounts>
                {
                    TileCountsTextConverter.Parse("1R 2R 3R"),
                    TileCountsTextConverter.Parse("5B 6B 7B")
                },
                TileCountsTextConverter.Parse("5B 6B 7B"));

            var replay = new GameHistoryReplay(history);

            Assert.Equal(0, replay.CurrentTurnIndex);
            Assert.Empty(replay.CurrentTable);
            Assert.True(replay.StepForward());
            Assert.Equal(1, replay.CurrentTurnIndex);
            Assert.Single(replay.CurrentTable);
            Assert.Equal("1R 2R 3R", TileCountsTextConverter.Format(replay.CurrentTable[0]));
            Assert.True(replay.StepForward());
            Assert.Equal(2, replay.CurrentTurnIndex);
            Assert.Equal(2, replay.CurrentTable.Count);
            Assert.False(replay.StepForward());

            replay.Seek(0);
            Assert.Empty(replay.CurrentTable);
            Assert.True(replay.StepForward());
            Assert.True(replay.StepBackward());
            Assert.Equal(0, replay.CurrentTurnIndex);
            Assert.Empty(replay.CurrentTable);
        }

        [Fact]
        public void Replay_RejectsDiscontinuousTableSnapshots()
        {
            var history = new GameHistory();
            history.RecordTurn(
                0,
                new List<TileCounts>(),
                new List<TileCounts> { TileCountsTextConverter.Parse("1R 2R 3R") },
                TileCountsTextConverter.Parse("1R 2R 3R"));
            history.RecordTurn(
                1,
                new List<TileCounts>(),
                new List<TileCounts> { TileCountsTextConverter.Parse("5B 6B 7B") },
                TileCountsTextConverter.Parse("5B 6B 7B"));

            Assert.Throws<System.ArgumentException>(() => new GameHistoryReplay(history));
        }
    }
}
