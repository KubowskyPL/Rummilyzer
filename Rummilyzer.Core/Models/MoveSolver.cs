using System;
using System.Collections.Generic;
using System.Text;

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
        private const int TileTypeCount = 53;
        private static readonly Dictionary<int, List<LayoutOption>> LayoutsByFirstTile = CreateLayoutsByFirstTile();

        public static MoveSolverResult Solve(TileCounts table, TileCounts rack)
        {
            return Solve(table, rack, false);
        }

        public static MoveSolverResult Solve(TileCounts table, TileCounts rack, bool isFirstLay)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (rack == null)
            {
                throw new ArgumentNullException(nameof(rack));
            }

            TileCounts requiredTable = isFirstLay ? new TileCounts() : table.Clone();
            TileCounts remaining = requiredTable.Clone();
            AddCounts(remaining, rack);
            if (isFirstLay)
            {
                remaining = rack.Clone();
            }

            var search = new Search(requiredTable, remaining, isFirstLay ? 30 : 0);
            SearchResult best = search.Run();
            List<TileCounts> layouts = best.IsValid ? CloneLayouts(best.Layouts) : new List<TileCounts>();
            int tilesPlaced = best.IsValid ? best.TilesPlaced : 0;
            int tilesPlacedFromRack = Math.Max(0, tilesPlaced - requiredTable.Total());

            return new MoveSolverResult
            {
                IsPossible = tilesPlacedFromRack > 0,
                Layouts = layouts,
                TilesPlacedFromRack = tilesPlacedFromRack
            };
        }

        private static Dictionary<int, List<LayoutOption>> CreateLayoutsByFirstTile()
        {
            var byFirstTile = new Dictionary<int, List<LayoutOption>>();
            var uniqueLayouts = new Dictionary<string, LayoutOption>();
            List<TileCounts> naturalLayouts = TileLayoutGenerator.GenerateAll();

            foreach (TileCounts naturalLayout in naturalLayouts)
            {
                int points = GetPoints(naturalLayout);
                AddLayout(uniqueLayouts, naturalLayout.Clone(), points);

                List<Tile> tiles = GetNaturalTiles(naturalLayout);
                for (int first = 0; first < tiles.Count; first++)
                {
                    TileCounts oneJoker = naturalLayout.Clone();
                    oneJoker.Remove(tiles[first]);
                    oneJoker.Add(new Tile(TileColor.Red, 0, true));
                    AddLayout(uniqueLayouts, oneJoker, points);

                    for (int second = first + 1; second < tiles.Count; second++)
                    {
                        TileCounts twoJokers = oneJoker.Clone();
                        twoJokers.Remove(tiles[second]);
                        twoJokers.Add(new Tile(TileColor.Red, 0, true));
                        AddLayout(uniqueLayouts, twoJokers, points);
                    }
                }
            }

            foreach (LayoutOption option in uniqueLayouts.Values)
            {
                int firstTile = GetFirstTileIndex(option.Tiles);
                List<LayoutOption> options;
                if (!byFirstTile.TryGetValue(firstTile, out options))
                {
                    options = new List<LayoutOption>();
                    byFirstTile.Add(firstTile, options);
                }

                options.Add(option);
            }

            foreach (List<LayoutOption> options in byFirstTile.Values)
            {
                options.Sort((left, right) => right.Tiles.Total().CompareTo(left.Tiles.Total()));
            }

            return byFirstTile;
        }

        private static void AddLayout(Dictionary<string, LayoutOption> layouts, TileCounts tiles, int points)
        {
            string key = TileCountsTextConverter.Format(tiles);
            LayoutOption existing;
            if (!layouts.TryGetValue(key, out existing) || points > existing.Points)
            {
                layouts[key] = new LayoutOption(tiles, points);
            }
        }

        private static List<Tile> GetNaturalTiles(TileCounts counts)
        {
            var tiles = new List<Tile>();
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    if (counts.Get((TileColor)color, number) > 0)
                    {
                        tiles.Add(new Tile((TileColor)color, number));
                    }
                }
            }

            return tiles;
        }

        private static int GetPoints(TileCounts counts)
        {
            int points = 0;
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    points += counts.Get((TileColor)color, number) * number;
                }
            }

            return points;
        }

        private static int GetFirstTileIndex(TileCounts counts)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    if (counts.Get((TileColor)color, number) > 0)
                    {
                        return color * 13 + number - 1;
                    }
                }
            }

            return TileTypeCount - 1;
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

            if (source.JokerCount > 0)
            {
                target.Add(new Tile(TileColor.Red, 0, true), source.JokerCount);
            }
        }

        private static List<TileCounts> CloneLayouts(List<TileCounts> layouts)
        {
            var clone = new List<TileCounts>(layouts.Count);
            foreach (TileCounts layout in layouts)
            {
                clone.Add(layout.Clone());
            }

            return clone;
        }

        private sealed class LayoutOption
        {
            public TileCounts Tiles { get; }
            public int Points { get; }

            public LayoutOption(TileCounts tiles, int points)
            {
                Tiles = tiles;
                Points = points;
            }
        }

        private sealed class SearchResult
        {
            public bool IsValid { get; }
            public int TilesPlaced { get; }
            public List<TileCounts> Layouts { get; }

            public SearchResult(bool isValid, int tilesPlaced, List<TileCounts> layouts)
            {
                IsValid = isValid;
                TilesPlaced = tilesPlaced;
                Layouts = layouts;
            }
        }

        private sealed class Search
        {
            private readonly int _minimumPoints;
            private readonly Dictionary<string, SearchResult> _memo = new Dictionary<string, SearchResult>();

            public Search(TileCounts requiredTable, TileCounts remaining, int minimumPoints)
            {
                _remaining = remaining;
                _need = requiredTable.Clone();
                _minimumPoints = minimumPoints;
            }

            private TileCounts _remaining;
            private TileCounts _need;

            public SearchResult Run()
            {
                return SearchLayouts(_minimumPoints);
            }

            private SearchResult SearchLayouts(int pointsNeeded)
            {
                string key = BuildKey(_remaining, _need, pointsNeeded);
                SearchResult cached;
                if (_memo.TryGetValue(key, out cached))
                {
                    return cached;
                }

                if (_remaining.IsEmpty())
                {
                    bool valid = _need.IsEmpty() && pointsNeeded <= 0;
                    var terminal = new SearchResult(valid, 0, new List<TileCounts>());
                    _memo[key] = terminal;
                    return terminal;
                }

                int selectedTile = FindFirstAvailableTile(_remaining);
                SearchResult best = InvalidResult();
                List<LayoutOption> candidates;
                if (LayoutsByFirstTile.TryGetValue(selectedTile, out candidates))
                {
                    foreach (LayoutOption option in candidates)
                    {
                        if (!Fits(_remaining, option.Tiles))
                        {
                            continue;
                        }

                        TileCounts previousRemaining = _remaining;
                        TileCounts previousNeed = _need;
                        _remaining = _remaining.Clone();
                        _need = _need.Clone();
                        ApplyLayout(_remaining, _need, option.Tiles);

                        SearchResult rest = SearchLayouts(Math.Max(0, pointsNeeded - option.Points));
                        _remaining = previousRemaining;
                        _need = previousNeed;

                        if (!rest.IsValid)
                        {
                            continue;
                        }

                        int totalPlaced = option.Tiles.Total() + rest.TilesPlaced;
                        if (!best.IsValid || totalPlaced > best.TilesPlaced)
                        {
                            var layouts = new List<TileCounts>(rest.Layouts.Count + 1) { option.Tiles };
                            layouts.AddRange(rest.Layouts);
                            best = new SearchResult(true, totalPlaced, layouts);
                        }
                    }
                }

                int available = GetCount(_remaining, selectedTile);
                int required = GetCount(_need, selectedTile);
                if (available > required)
                {
                    TileCounts previousRemaining = _remaining;
                    _remaining = _remaining.Clone();
                    RemoveAt(_remaining, selectedTile);
                    SearchResult rest = SearchLayouts(pointsNeeded);
                    _remaining = previousRemaining;
                    if (rest.IsValid && (!best.IsValid || rest.TilesPlaced > best.TilesPlaced))
                    {
                        best = rest;
                    }
                }

                _memo[key] = best;
                return best;
            }

            private static SearchResult InvalidResult()
            {
                return new SearchResult(false, 0, new List<TileCounts>());
            }

            private static string BuildKey(TileCounts remaining, TileCounts need, int pointsNeeded)
            {
                // Stały układ znaków ogranicza alokacje w najczęściej wykonywanej części wyszukiwania.
                var key = new char[1 + TileTypeCount * 2];
                int index = 0;
                key[index++] = (char)pointsNeeded;

                for (int color = 0; color < 4; color++)
                {
                    for (int number = 1; number <= 13; number++)
                    {
                        int count = remaining.Get((TileColor)color, number);
                        if (count > 9)
                        {
                            return BuildReadableKey(remaining, need, pointsNeeded);
                        }

                        key[index++] = (char)('0' + count);
                    }
                }

                if (remaining.JokerCount > 9)
                {
                    return BuildReadableKey(remaining, need, pointsNeeded);
                }

                key[index++] = (char)('0' + remaining.JokerCount);
                for (int color = 0; color < 4; color++)
                {
                    for (int number = 1; number <= 13; number++)
                    {
                        int count = need.Get((TileColor)color, number);
                        if (count > 9)
                        {
                            return BuildReadableKey(remaining, need, pointsNeeded);
                        }

                        key[index++] = (char)('0' + count);
                    }
                }

                if (need.JokerCount > 9)
                {
                    return BuildReadableKey(remaining, need, pointsNeeded);
                }

                key[index] = (char)('0' + need.JokerCount);
                return new string(key);
            }

            private static string BuildReadableKey(TileCounts remaining, TileCounts need, int pointsNeeded)
            {
                var builder = new StringBuilder();
                builder.Append(pointsNeeded).Append('|');
                for (int color = 0; color < 4; color++)
                {
                    for (int number = 1; number <= 13; number++)
                    {
                        builder.Append(remaining.Get((TileColor)color, number)).Append(',');
                    }
                }

                builder.Append(remaining.JokerCount).Append('|');
                for (int color = 0; color < 4; color++)
                {
                    for (int number = 1; number <= 13; number++)
                    {
                        builder.Append(need.Get((TileColor)color, number)).Append(',');
                    }
                }

                builder.Append(need.JokerCount);
                return builder.ToString();
            }

            private static int FindFirstAvailableTile(TileCounts counts)
            {
                for (int color = 0; color < 4; color++)
                {
                    for (int number = 1; number <= 13; number++)
                    {
                        if (counts.Get((TileColor)color, number) > 0)
                        {
                            return color * 13 + number - 1;
                        }
                    }
                }

                return TileTypeCount - 1;
            }

            private static int GetCount(TileCounts counts, int tileIndex)
            {
                if (tileIndex == TileTypeCount - 1)
                {
                    return counts.JokerCount;
                }

                int color = tileIndex / 13;
                int number = tileIndex % 13 + 1;
                return counts.Get((TileColor)color, number);
            }

            private static void RemoveAt(TileCounts counts, int tileIndex)
            {
                if (tileIndex == TileTypeCount - 1)
                {
                    counts.Remove(new Tile(TileColor.Red, 0, true));
                    return;
                }

                int color = tileIndex / 13;
                int number = tileIndex % 13 + 1;
                counts.Remove(new Tile((TileColor)color, number));
            }

            private static bool Fits(TileCounts available, TileCounts layout)
            {
                if (layout.JokerCount > available.JokerCount)
                {
                    return false;
                }

                for (int color = 0; color < 4; color++)
                {
                    for (int number = 1; number <= 13; number++)
                    {
                        if (layout.Get((TileColor)color, number) > available.Get((TileColor)color, number))
                        {
                            return false;
                        }
                    }
                }

                return true;
            }

            private static void ApplyLayout(TileCounts remaining, TileCounts need, TileCounts layout)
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
                        remaining.Remove(tile, amount);
                        int requiredAmount = need.Get((TileColor)color, number);
                        if (requiredAmount > 0)
                        {
                            need.Remove(tile, Math.Min(amount, requiredAmount));
                        }
                    }
                }

                if (layout.JokerCount > 0)
                {
                    var joker = new Tile(TileColor.Red, 0, true);
                    remaining.Remove(joker, layout.JokerCount);
                    if (need.JokerCount > 0)
                    {
                        need.Remove(joker, Math.Min(layout.JokerCount, need.JokerCount));
                    }
                }
            }
        }
    }
}
