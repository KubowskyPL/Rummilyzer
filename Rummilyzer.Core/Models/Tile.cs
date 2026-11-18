using System;

namespace Rummilyzer.Core.Models
{
    public enum TileColor
    {
        Red,
        Blue,
        Black,
        Orange
    }

    public readonly struct Tile : IEquatable<Tile>
    {
        public readonly TileColor Color;
        public readonly int Number;
        public readonly bool IsJoker;

        public Tile(TileColor color, int number, bool isJoker = false)
        {
            if (!isJoker && (number < 1 || number > 13))
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, "Tile number must be between 1 and 13.");
            }

            Color = isJoker ? TileColor.Red : color;
            Number = isJoker ? 0 : number;
            IsJoker = isJoker;
        }

        public bool Equals(Tile other)
        {
            return Color == other.Color && Number == other.Number && IsJoker == other.IsJoker;
        }

        public override bool Equals(object obj)
        {
            return obj is Tile other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hashCode = (int)Color;
                hashCode = (hashCode * 397) ^ Number;
                return (hashCode * 397) ^ IsJoker.GetHashCode();
            }
        }

        public override string ToString()
        {
            if (IsJoker)
            {
                return "J";
            }

            string colorCode;
            switch (Color)
            {
                case TileColor.Red:
                    colorCode = "R";
                    break;
                case TileColor.Blue:
                    colorCode = "B";
                    break;
                case TileColor.Black:
                    colorCode = "K";
                    break;
                case TileColor.Orange:
                    colorCode = "O";
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(Color), Color, null);
            }

            return Number.ToString() + colorCode;
        }
    }
}
