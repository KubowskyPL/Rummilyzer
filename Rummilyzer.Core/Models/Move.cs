using System.Collections.Generic;

namespace Rummilyzer.Core.Models
{
    public class Move
    {
        public List<TileCounts> Layouts { get; }
        public TileCounts TilesFromRack { get; }
        public int TilesPlayed { get; }
        public int PointsPlayed { get; }
        public int Score { get; }

        public Move(List<TileCounts> layouts, TileCounts tilesFromRack, int pointsPlayed, int score)
        {
            Layouts = new List<TileCounts>(layouts.Count);
            foreach (TileCounts layout in layouts)
            {
                Layouts.Add(layout.Clone());
            }

            TilesFromRack = tilesFromRack.Clone();
            TilesPlayed = TilesFromRack.Total();
            PointsPlayed = pointsPlayed;
            Score = score;
        }
    }
}
