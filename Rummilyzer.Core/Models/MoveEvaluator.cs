using System;
using System.Collections.Generic;

namespace Rummilyzer.Core.Models
{
    public static class MoveEvaluator
    {
        public static List<Move> GetBestMoves(TileCounts table, TileCounts rack, bool isFirstLay = false, int maximumMoves = 5)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (rack == null)
            {
                throw new ArgumentNullException(nameof(rack));
            }

            if (maximumMoves < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumMoves));
            }

            var moves = new List<Move>();
            if (maximumMoves == 0)
            {
                return moves;
            }

            var signatures = new HashSet<string>();
            AddMove(MoveSolver.Solve(table, rack, isFirstLay), table, rack, isFirstLay, moves, signatures);
            if (maximumMoves == 1)
            {
                return moves;
            }

            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    Tile tile = new Tile((TileColor)color, number);
                    if (rack.Get(tile) == 0)
                    {
                        continue;
                    }

                    TileCounts reducedRack = rack.Clone();
                    reducedRack.Remove(tile);
                    AddMove(MoveSolver.Solve(table, reducedRack, isFirstLay), table, rack, isFirstLay, moves, signatures);
                }
            }

            if (rack.JokerCount > 0)
            {
                TileCounts reducedRack = rack.Clone();
                reducedRack.Remove(new Tile(TileColor.Red, 0, true));
                AddMove(MoveSolver.Solve(table, reducedRack, isFirstLay), table, rack, isFirstLay, moves, signatures);
            }

            moves.Sort((left, right) => right.Score.CompareTo(left.Score));
            if (moves.Count > maximumMoves)
            {
                moves.RemoveRange(maximumMoves, moves.Count - maximumMoves);
            }

            return moves;
        }

        private static void AddMove(MoveSolverResult result, TileCounts table, TileCounts rack, bool isFirstLay, List<Move> moves, HashSet<string> signatures)
        {
            if (!result.IsPossible)
            {
                return;
            }

            Move move = MoveScoring.Create(result, table, rack, isFirstLay);
            string signature = GetSignature(result.Layouts);
            if (signatures.Add(signature))
            {
                moves.Add(move);
            }
        }

        private static string GetSignature(IReadOnlyList<TileCounts> layouts)
        {
            var signature = new System.Text.StringBuilder();
            foreach (TileCounts layout in layouts)
            {
                signature.Append(TileCountsTextConverter.Format(layout)).Append('|');
            }

            return signature.ToString();
        }
    }
}
