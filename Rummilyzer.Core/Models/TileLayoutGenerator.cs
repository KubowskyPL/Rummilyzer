using System.Collections.Generic;

namespace Rummilyzer.Core.Models
{
    public static class TileLayoutGenerator
    {
        public static List<TileCounts> GenerateAll()
        {
            var layouts = new List<TileCounts>();

            for (int color = 0; color < 4; color++)
            {
                for (int start = 1; start <= 13; start++)
                {
                    for (int length = 3; length <= 13 && start + length - 1 <= 13; length++)
                    {
                        var run = new TileCounts();
                        for (int number = start; number < start + length; number++)
                        {
                            run.Add(new Tile((TileColor)color, number));
                        }

                        layouts.Add(run);
                    }
                }
            }

            for (int number = 1; number <= 13; number++)
            {
                for (int omittedColor = -1; omittedColor < 4; omittedColor++)
                {
                    var group = new TileCounts();
                    for (int color = 0; color < 4; color++)
                    {
                        if (color != omittedColor)
                        {
                            group.Add(new Tile((TileColor)color, number));
                        }
                    }

                    layouts.Add(group);
                }
            }

            return layouts;
        }
    }
}
