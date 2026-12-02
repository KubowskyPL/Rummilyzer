using System.Collections.Generic;

namespace Rummilyzer.Core.Models
{
    public static class TileLayoutRules
    {
        private static readonly List<TileCounts> NaturalLayouts = TileLayoutGenerator.GenerateAll();

        public static bool IsValid(TileCounts layout)
        {
            int maximumPoints;
            return TryGetMaximumPoints(layout, out maximumPoints);
        }

        public static bool TryGetMaximumPoints(TileCounts layout, out int maximumPoints)
        {
            maximumPoints = 0;
            if (layout == null || layout.Total() < 3 || layout.Total() > 13 || layout.JokerCount > 2)
            {
                return false;
            }

            foreach (TileCounts naturalLayout in NaturalLayouts)
            {
                if (!CanRepresent(naturalLayout, layout))
                {
                    continue;
                }

                int points = 0;
                for (int color = 0; color < 4; color++)
                {
                    for (int number = 1; number <= 13; number++)
                    {
                        points += naturalLayout.Get((TileColor)color, number) * number;
                    }
                }

                if (points > maximumPoints)
                {
                    maximumPoints = points;
                }
            }

            return maximumPoints > 0;
        }

        private static bool CanRepresent(TileCounts naturalLayout, TileCounts layout)
        {
            if (naturalLayout.Total() != layout.Total())
            {
                return false;
            }

            int missingTiles = 0;
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int actualCount = layout.Get((TileColor)color, number);
                    int naturalCount = naturalLayout.Get((TileColor)color, number);
                    if (actualCount > naturalCount)
                    {
                        return false;
                    }

                    missingTiles += naturalCount - actualCount;
                }
            }

            return missingTiles == layout.JokerCount;
        }
    }
}
