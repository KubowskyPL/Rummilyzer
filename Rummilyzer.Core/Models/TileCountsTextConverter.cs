using System;
using System.Globalization;
using System.Text;

namespace Rummilyzer.Core.Models
{
    public static class TileCountsTextConverter
    {
        public static TileCounts Parse(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var counts = new TileCounts();
            string[] tokens = text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            foreach (string token in tokens)
            {
                if (token == "J")
                {
                    counts.Add(new Tile(TileColor.Red, 0, true));
                    continue;
                }

                if (token.Length < 2)
                {
                    throw InvalidToken(token);
                }

                TileColor color;
                switch (token[token.Length - 1])
                {
                    case 'R':
                        color = TileColor.Red;
                        break;
                    case 'B':
                        color = TileColor.Blue;
                        break;
                    case 'K':
                        color = TileColor.Black;
                        break;
                    case 'O':
                        color = TileColor.Orange;
                        break;
                    default:
                        throw InvalidToken(token);
                }

                int number;
                if (!int.TryParse(token.Substring(0, token.Length - 1), NumberStyles.None, CultureInfo.InvariantCulture, out number)
                    || number < 1
                    || number > 13)
                {
                    throw InvalidToken(token);
                }

                counts.Add(new Tile(color, number));
            }

            return counts;
        }

        public static string Format(TileCounts counts)
        {
            if (counts == null)
            {
                throw new ArgumentNullException(nameof(counts));
            }

            var builder = new StringBuilder();
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    AppendTiles(builder, new Tile((TileColor)color, number), counts.Get((TileColor)color, number));
                }
            }

            AppendTiles(builder, new Tile(TileColor.Red, 0, true), counts.JokerCount);
            return builder.ToString();
        }

        private static void AppendTiles(StringBuilder builder, Tile tile, int count)
        {
            string tileText = tile.ToString();
            for (int i = 0; i < count; i++)
            {
                if (builder.Length > 0)
                {
                    builder.Append(' ');
                }

                builder.Append(tileText);
            }
        }

        private static FormatException InvalidToken(string token)
        {
            return new FormatException("Invalid tile token: '" + token + "'.");
        }
    }
}
