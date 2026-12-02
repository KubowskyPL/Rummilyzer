using System;
using System.Collections.Generic;

namespace Rummilyzer.Core.Models
{
    public class Table
    {
        public List<TileCounts> Layouts { get; } = new List<TileCounts>();

        public TileCounts GetTileCounts()
        {
            var counts = new TileCounts();
            foreach (TileCounts layout in Layouts)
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
            if (layouts == null)
            {
                throw new ArgumentNullException(nameof(layouts));
            }

            var replacements = new List<TileCounts>();
            foreach (TileCounts layout in layouts)
            {
                replacements.Add(layout.Clone());
            }

            Layouts.Clear();
            Layouts.AddRange(replacements);
        }
    }
}
