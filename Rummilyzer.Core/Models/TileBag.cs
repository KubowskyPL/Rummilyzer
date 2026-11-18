using System;

namespace Rummilyzer.Core.Models
{
    public class TileBag
    {
        private readonly TileCounts _tiles = new TileCounts();

        public TileBag()
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    _tiles.Add(new Tile((TileColor)color, number), 2);
                }
            }

            _tiles.Add(new Tile(TileColor.Red, 0, true), 2);
        }

        public int Total()
        {
            return _tiles.Total();
        }

        public Tile DrawRandom(Random random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            int total = _tiles.Total();
            if (total == 0)
            {
                throw new InvalidOperationException("The tile bag is empty.");
            }

            int index = random.Next(total);
            if (index < _tiles.JokerCount)
            {
                var joker = new Tile(TileColor.Red, 0, true);
                _tiles.Remove(joker);
                return joker;
            }

            index -= _tiles.JokerCount;
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int count = _tiles.Get((TileColor)color, number);
                    if (index < count)
                    {
                        var tile = new Tile((TileColor)color, number);
                        _tiles.Remove(tile);
                        return tile;
                    }

                    index -= count;
                }
            }

            throw new InvalidOperationException("The tile bag counts are inconsistent.");
        }
    }
}
