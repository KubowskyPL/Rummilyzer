using System;
using System.Collections.Generic;

namespace Rummilyzer.Core.Models
{
    public class MoveSolverResult
    {
        public bool IsPossible;
        public List<TileCounts> Layouts;
        public int TilesPlacedFromRack;
    }

    public static class MoveSolver
    {
        private static readonly List<TileCounts> PossibleLayouts = CreatePossibleLayouts();

        public static MoveSolverResult Solve(TileCounts table, TileCounts rack)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (rack == null)
            {
                throw new ArgumentNullException(nameof(rack));
            }

            if (table.JokerCount != 0 || rack.JokerCount != 0)
            {
                throw new NotSupportedException("This solver does not support jokers.");
            }

            var remaining = table.Clone();
            AddCounts(remaining, rack);

            var search = new Search(table.Clone(), remaining, PossibleLayouts);
            search.Run();

            int tilesPlacedFromRack = Math.Max(0, search.BestTilesPlaced - table.Total());
            return new MoveSolverResult
            {
                IsPossible = tilesPlacedFromRack > 0,
                Layouts = search.BestLayouts,
                TilesPlacedFromRack = tilesPlacedFromRack
            };
        }

        private static List<TileCounts> CreatePossibleLayouts()
        {
            List<TileCounts> layouts = TileLayoutGenerator.GenerateAll();
            layouts.Sort((left, right) => right.Total().CompareTo(left.Total()));
            return layouts;
        }

        private static void AddCounts(TileCounts target, TileCounts source)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int amount = source.Get((TileColor)color, number);
                    if (amount > 0)
                    {
                        target.Add(new Tile((TileColor)color, number), amount);
                    }
                }
            }
        }

        private sealed class Search
        {
            private readonly TileCounts _table;
            private readonly TileCounts _remaining;
            private readonly TileCounts _used = new TileCounts();
            private readonly List<TileCounts> _possibleLayouts;
            private readonly List<TileCounts> _currentLayouts = new List<TileCounts>();

            public int BestTilesPlaced { get; private set; } = -1;
            public List<TileCounts> BestLayouts { get; private set; } = new List<TileCounts>();

            public Search(TileCounts table, TileCounts remaining, List<TileCounts> possibleLayouts)
            {
                _table = table;
                _remaining = remaining;
                _possibleLayouts = possibleLayouts;
            }

            public void Run()
            {
                SearchLayouts(0);
            }

            private void SearchLayouts(int tilesPlaced)
            {
                int maximumRackTiles = tilesPlaced + _remaining.Total() - _table.Total();
                if (maximumRackTiles <= BestRackTiles())
                {
                    return;
                }

                int firstColor;
                int firstNumber;
                if (!TryFindFirstTile(out firstColor, out firstNumber))
                {
                    if (AllTableTilesUsed())
                    {
                        SaveBest(tilesPlaced);
                    }

                    return;
                }

                foreach (TileCounts layout in _possibleLayouts)
                {
                    if (!ContainsTile(layout, firstColor, firstNumber) || !IsFirstTileInLayout(layout, firstColor, firstNumber))
                    {
                        continue;
                    }

                    if (!FitsInRemaining(layout))
                    {
                        continue;
                    }

                    Apply(layout, remove: true);
                    _currentLayouts.Add(layout);
                    SearchLayouts(tilesPlaced + layout.Total());
                    _currentLayouts.RemoveAt(_currentLayouts.Count - 1);
                    Apply(layout, remove: false);
                }

                var firstTile = new Tile((TileColor)firstColor, firstNumber);
                if (CanLeaveTileUnused(firstColor, firstNumber))
                {
                    _remaining.Remove(firstTile);
                    SearchLayouts(tilesPlaced);
                    _remaining.Add(firstTile);
                }
            }

            private int BestRackTiles()
            {
                return BestTilesPlaced < 0 ? -1 : BestTilesPlaced - _table.Total();
            }

            private bool TryFindFirstTile(out int firstColor, out int firstNumber)
            {
                for (int color = 0; color < 4; color++)
                {
                    for (int number = 1; number <= 13; number++)
                    {
                        if (_remaining.Get((TileColor)color, number) > 0)
                        {
                            firstColor = color;
                            firstNumber = number;
                            return true;
                        }
                    }
                }

                firstColor = -1;
                firstNumber = 0;
                return false;
            }

            private bool CanLeaveTileUnused(int color, int number)
            {
                int remainingCount = _remaining.Get((TileColor)color, number);
                int tableTilesNotUsed = _table.Get((TileColor)color, number) - _used.Get((TileColor)color, number);
                return remainingCount - 1 >= tableTilesNotUsed;
            }

            private bool AllTableTilesUsed()
            {
                for (int color = 0; color < 4; color++)
                {
                    for (int number = 1; number <= 13; number++)
                    {
                        if (_used.Get((TileColor)color, number) < _table.Get((TileColor)color, number))
                        {
                            return false;
                        }
                    }
                }

                return true;
            }

            private static bool ContainsTile(TileCounts layout, int color, int number)
            {
                return layout.Get((TileColor)color, number) > 0;
            }

            private static bool IsFirstTileInLayout(TileCounts layout, int color, int number)
            {
                for (int layoutColor = 0; layoutColor <= color; layoutColor++)
                {
                    int maximumNumber = layoutColor == color ? number : 13;
                    for (int layoutNumber = 1; layoutNumber <= maximumNumber; layoutNumber++)
                    {
                        if (layoutColor == color && layoutNumber == number)
                        {
                            return true;
                        }

                        if (layout.Get((TileColor)layoutColor, layoutNumber) > 0)
                        {
                            return false;
                        }
                    }
                }

                return false;
            }

            private bool FitsInRemaining(TileCounts layout)
            {
                for (int color = 0; color < 4; color++)
                {
                    for (int number = 1; number <= 13; number++)
                    {
                        if (layout.Get((TileColor)color, number) > _remaining.Get((TileColor)color, number))
                        {
                            return false;
                        }
                    }
                }

                return true;
            }

            private void Apply(TileCounts layout, bool remove)
            {
                for (int color = 0; color < 4; color++)
                {
                    for (int number = 1; number <= 13; number++)
                    {
                        int amount = layout.Get((TileColor)color, number);
                        if (amount == 0)
                        {
                            continue;
                        }

                        var tile = new Tile((TileColor)color, number);
                        if (remove)
                        {
                            _remaining.Remove(tile, amount);
                            _used.Add(tile, amount);
                        }
                        else
                        {
                            _remaining.Add(tile, amount);
                            _used.Remove(tile, amount);
                        }
                    }
                }
            }

            private void SaveBest(int tilesPlaced)
            {
                if (BestTilesPlaced >= 0 && tilesPlaced - _table.Total() <= BestRackTiles())
                {
                    return;
                }

                BestTilesPlaced = tilesPlaced;
                BestLayouts = new List<TileCounts>(_currentLayouts.Count);
                foreach (TileCounts layout in _currentLayouts)
                {
                    BestLayouts.Add(layout.Clone());
                }
            }
        }
    }
}
