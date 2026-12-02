using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rummilyzer.Core.Models
{
    public class GameHistoryTurn
    {
        public int PlayerIndex { get; set; }
        public List<string> TableBefore { get; set; }
        public List<string> TableAfter { get; set; }
        public string TilesPlayed { get; set; }
        public string Action { get; set; }
        public string TilesDrawn { get; set; }
    }

    public class GameHistory
    {
        public List<GameHistoryTurn> Turns { get; set; } = new List<GameHistoryTurn>();

        public void RecordTurn(int playerIndex, IReadOnlyList<TileCounts> tableBefore, IReadOnlyList<TileCounts> tableAfter, TileCounts tilesPlayed)
        {
            RecordTurn(playerIndex, tableBefore, tableAfter, tilesPlayed, "Play", new TileCounts());
        }

        public void RecordTurn(int playerIndex, IReadOnlyList<TileCounts> tableBefore, IReadOnlyList<TileCounts> tableAfter, TileCounts tilesPlayed, string action, TileCounts tilesDrawn)
        {
            if (playerIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerIndex));
            }

            if (tilesPlayed == null)
            {
                throw new ArgumentNullException(nameof(tilesPlayed));
            }

            if (string.IsNullOrWhiteSpace(action))
            {
                throw new ArgumentException("An action name is required.", nameof(action));
            }

            if (tilesDrawn == null)
            {
                throw new ArgumentNullException(nameof(tilesDrawn));
            }

            Turns.Add(new GameHistoryTurn
            {
                PlayerIndex = playerIndex,
                TableBefore = FormatLayouts(tableBefore),
                TableAfter = FormatLayouts(tableAfter),
                TilesPlayed = TileCountsTextConverter.Format(tilesPlayed),
                Action = action,
                TilesDrawn = TileCountsTextConverter.Format(tilesDrawn)
            });
        }

        private static List<string> FormatLayouts(IReadOnlyList<TileCounts> layouts)
        {
            if (layouts == null)
            {
                throw new ArgumentNullException(nameof(layouts));
            }

            var formatted = new List<string>(layouts.Count);
            foreach (TileCounts layout in layouts)
            {
                formatted.Add(TileCountsTextConverter.Format(layout));
            }

            return formatted;
        }
    }

    [JsonSerializable(typeof(GameHistory))]
    internal partial class GameHistoryJsonContext : JsonSerializerContext
    {
    }

    public static class GameHistoryJson
    {
        public static string Serialize(GameHistory history)
        {
            if (history == null)
            {
                throw new ArgumentNullException(nameof(history));
            }

            return JsonSerializer.Serialize(history, GameHistoryJsonContext.Default.GameHistory);
        }

        public static GameHistory Deserialize(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            GameHistory history = JsonSerializer.Deserialize(json, GameHistoryJsonContext.Default.GameHistory);
            if (history == null || history.Turns == null)
            {
                throw new FormatException("The game history JSON does not contain a valid turns list.");
            }

            return history;
        }

        public static void Save(string path, GameHistory history)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            File.WriteAllText(path, Serialize(history));
        }

        public static GameHistory Load(string path)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            return Deserialize(File.ReadAllText(path));
        }
    }
}
