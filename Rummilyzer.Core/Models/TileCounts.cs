using System;

namespace Rummilyzer.Core.Models
{
    // Obiekt jest zmienialny; nie należy go modyfikować po użyciu jako klucza.
    public class TileCounts : IEquatable<TileCounts>
    {
        private readonly int[,] _counts = new int[4, 13];

        public int JokerCount { get; private set; }

        public bool Equals(TileCounts other)
        {
            if (ReferenceEquals(other, null) || JokerCount != other.JokerCount)
            {
                return false;
            }

            for (int color = 0; color < _counts.GetLength(0); color++)
            {
                for (int number = 0; number < _counts.GetLength(1); number++)
                {
                    if (_counts[color, number] != other._counts[color, number])
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as TileCounts);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hashCode = JokerCount;
                for (int color = 0; color < _counts.GetLength(0); color++)
                {
                    for (int number = 0; number < _counts.GetLength(1); number++)
                    {
                        hashCode = (hashCode * 397) ^ _counts[color, number];
                    }
                }

                return hashCode;
            }
        }

        public void Add(Tile tile, int amount = 1)
        {
            ValidateAmount(amount);
            if (amount == 0)
            {
                return;
            }

            if (tile.IsJoker)
            {
                JokerCount += amount;
                return;
            }

            ValidateTile(tile.Color, tile.Number);
            _counts[(int)tile.Color, tile.Number - 1] += amount;
        }

        public void Remove(Tile tile, int amount = 1)
        {
            ValidateAmount(amount);
            if (amount == 0)
            {
                return;
            }

            if (tile.IsJoker)
            {
                if (JokerCount < amount)
                {
                    throw new InvalidOperationException("There are not enough jokers to remove.");
                }

                JokerCount -= amount;
                return;
            }

            ValidateTile(tile.Color, tile.Number);
            int colorIndex = (int)tile.Color;
            int numberIndex = tile.Number - 1;
            if (_counts[colorIndex, numberIndex] < amount)
            {
                throw new InvalidOperationException("There are not enough matching tiles to remove.");
            }

            _counts[colorIndex, numberIndex] -= amount;
        }

        public int Get(TileColor color, int number)
        {
            ValidateTile(color, number);
            return _counts[(int)color, number - 1];
        }

        public int Get(Tile tile)
        {
            if (tile.IsJoker)
            {
                return JokerCount;
            }

            return Get(tile.Color, tile.Number);
        }

        public int Total()
        {
            int total = JokerCount;
            for (int color = 0; color < _counts.GetLength(0); color++)
            {
                for (int number = 0; number < _counts.GetLength(1); number++)
                {
                    total += _counts[color, number];
                }
            }

            return total;
        }

        public bool IsValidRun()
        {
            if (JokerCount != 0)
            {
                return false;
            }

            int total = Total();
            if (total < 3 || total > 13)
            {
                return false;
            }

            int runColor = -1;
            int firstNumber = 0;
            int lastNumber = 0;
            for (int color = 0; color < _counts.GetLength(0); color++)
            {
                for (int number = 0; number < _counts.GetLength(1); number++)
                {
                    int count = _counts[color, number];
                    if (count == 0)
                    {
                        continue;
                    }

                    if (count != 1 || (runColor != -1 && runColor != color))
                    {
                        return false;
                    }

                    if (runColor == -1)
                    {
                        runColor = color;
                        firstNumber = number + 1;
                    }

                    lastNumber = number + 1;
                }
            }

            return lastNumber - firstNumber + 1 == total;
        }

        public bool IsValidGroup()
        {
            if (JokerCount != 0)
            {
                return false;
            }

            int total = Total();
            if (total < 3 || total > 4)
            {
                return false;
            }

            int groupNumber = -1;
            int tileCount = 0;
            for (int color = 0; color < _counts.GetLength(0); color++)
            {
                for (int number = 0; number < _counts.GetLength(1); number++)
                {
                    int count = _counts[color, number];
                    if (count == 0)
                    {
                        continue;
                    }

                    if (count != 1 || (groupNumber != -1 && groupNumber != number))
                    {
                        return false;
                    }

                    groupNumber = number;
                    tileCount++;
                }
            }

            return tileCount == total;
        }

        public TileCounts Clone()
        {
            var clone = new TileCounts
            {
                JokerCount = JokerCount
            };

            for (int color = 0; color < _counts.GetLength(0); color++)
            {
                for (int number = 0; number < _counts.GetLength(1); number++)
                {
                    clone._counts[color, number] = _counts[color, number];
                }
            }

            return clone;
        }

        public bool IsEmpty()
        {
            return Total() == 0;
        }

        private static void ValidateAmount(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Amount cannot be negative.");
            }
        }

        private static void ValidateTile(TileColor color, int number)
        {
            if (number < 1 || number > 13)
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, "Tile number must be between 1 and 13.");
            }

            if ((int)color < 0 || (int)color > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(color), color, "Tile color is invalid.");
            }
        }
    }
}
