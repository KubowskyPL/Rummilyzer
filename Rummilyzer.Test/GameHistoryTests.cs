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
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
    }
}
