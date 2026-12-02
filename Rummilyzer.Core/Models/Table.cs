using System;
using System.Collections.Generic;

namespace Rummilyzer.Core.Models
{
    public class Table
    {
        private readonly List<TileCounts> _layouts = new List<TileCounts>();

        public IReadOnlyList<TileCounts> Layouts
        {
            get
            {
                var snapshot = new List<TileCounts>(_layouts.Count);
                foreach (TileCounts layout in _layouts)
                {
                    snapshot.Add(layout.Clone());
                }

                return snapshot;
            }
        }

        public TileCounts GetTileCounts()
        {
            var counts = new TileCounts();
            foreach (TileCounts layout in _layouts)
            {
                for (int color = 0; color < 4; color++)
                {
                    for (int number = 1; number <= 13; number++)
                    {
                        int amount = layout.Get((TileColor)color, number);
                        if (amount > 0)
                        {
                            counts.Add(new Tile((TileColor)color, number), amount);
                        }
                    }
                }

                if (layout.JokerCount > 0)
                {
                    counts.Add(new Tile(TileColor.Red, 0, true), layout.JokerCount);
                }
            }

            return counts;
        }

        public void ReplaceLayouts(IEnumerable<TileCounts> layouts)
        {
            List<TileCounts> replacements = CloneAndValidateLayouts(layouts);
            _layouts.Clear();
            _layouts.AddRange(replacements);
        }

        public void AddLayouts(IEnumerable<TileCounts> layouts)
        {
            if (layouts == null)
            {
                throw new ArgumentNullException(nameof(layouts));
            }

            var combined = new List<TileCounts>(_layouts.Count);
            foreach (TileCounts layout in _layouts)
            {
                combined.Add(layout.Clone());
            }

            foreach (TileCounts layout in layouts)
            {
                combined.Add(layout == null ? null : layout.Clone());
            }

            List<TileCounts> validated = CloneAndValidateLayouts(combined);
            _layouts.Clear();
            _layouts.AddRange(validated);
        }

        private static List<TileCounts> CloneAndValidateLayouts(IEnumerable<TileCounts> layouts)
        {
            if (layouts == null)
            {
                throw new ArgumentNullException(nameof(layouts));
            }

            var replacements = new List<TileCounts>();
            var totalTiles = new TileCounts();
            foreach (TileCounts layout in layouts)
            {
                if (layout == null || !TileLayoutRules.IsValid(layout))
                {
                    throw new ArgumentException("Every table layout must be a valid run or group.", nameof(layouts));
                }

                TileCounts copy = layout.Clone();
                AddCounts(totalTiles, copy);
                replacements.Add(copy);
            }

            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    if (totalTiles.Get((TileColor)color, number) > 2)
                    {
                        throw new ArgumentException("The table cannot contain more than two copies of a tile.", nameof(layouts));
                    }
                }
            }

            if (totalTiles.JokerCount > 2)
            {
                throw new ArgumentException("The table cannot contain more than two jokers.", nameof(layouts));
            }

            return replacements;
        }

        private static void AddCounts(TileCounts target, TileCounts source)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int count = source.Get((TileColor)color, number);
                    if (count > 0)
                    {
                        target.Add(new Tile((TileColor)color, number), count);
                    }
                }
            }

            if (source.JokerCount > 0)
            {
                target.Add(new Tile(TileColor.Red, 0, true), source.JokerCount);
            }
        }
    }
}
