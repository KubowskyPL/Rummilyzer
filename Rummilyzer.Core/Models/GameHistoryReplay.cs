using System;
using System.Collections.Generic;

namespace Rummilyzer.Core.Models
{
    public class GameHistoryReplay
    {
        private readonly List<List<TileCounts>> _tablesBefore = new List<List<TileCounts>>();
        private readonly List<List<TileCounts>> _tablesAfter = new List<List<TileCounts>>();
        private readonly List<GameHistoryTurn> _turns;

        public int CurrentTurnIndex { get; private set; }
        public int TurnCount
        {
            get { return _turns.Count; }
        }

        public bool CanStepBackward
        {
            get { return CurrentTurnIndex > 0; }
        }

        public bool CanStepForward
        {
            get { return CurrentTurnIndex < _turns.Count; }
        }

        public IReadOnlyList<TileCounts> CurrentTable { get; private set; }

        public GameHistoryReplay(GameHistory history)
        {
            if (history == null)
            {
                throw new ArgumentNullException(nameof(history));
            }

            if (history.Turns == null)
            {
                throw new ArgumentException("The history must contain a turns list.", nameof(history));
            }

            _turns = new List<GameHistoryTurn>(history.Turns.Count);
            List<TileCounts> previousTable = null;
            foreach (GameHistoryTurn turn in history.Turns)
            {
                if (turn == null || turn.TableBefore == null || turn.TableAfter == null || turn.PlayerIndex < 0)
                {
                    throw new ArgumentException("The history contains an invalid turn.", nameof(history));
                }

                List<TileCounts> before = ParseLayouts(turn.TableBefore);
                List<TileCounts> after = ParseLayouts(turn.TableAfter);
                if (previousTable != null && !LayoutsEqual(previousTable, before))
                {
                    throw new ArgumentException("The table before a turn must match the previous turn's table after.", nameof(history));
                }

                previousTable = after;
                _tablesBefore.Add(before);
                _tablesAfter.Add(after);
                _turns.Add(CloneTurn(turn));
            }

            CurrentTable = _tablesBefore.Count == 0
                ? new List<TileCounts>()
                : CloneLayouts(_tablesBefore[0]);
        }

        public bool StepForward()
        {
            if (!CanStepForward)
            {
                return false;
            }

            CurrentTable = CloneLayouts(_tablesAfter[CurrentTurnIndex]);
            CurrentTurnIndex++;
            return true;
        }

        public bool StepBackward()
        {
            if (!CanStepBackward)
            {
                return false;
            }

            CurrentTurnIndex--;
            CurrentTable = CloneLayouts(_tablesBefore[CurrentTurnIndex]);
            return true;
        }

        public void Seek(int turnIndex)
        {
            if (turnIndex < 0 || turnIndex > _turns.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(turnIndex));
            }

            CurrentTurnIndex = turnIndex;
            CurrentTable = turnIndex == 0
                ? (_tablesBefore.Count == 0 ? new List<TileCounts>() : CloneLayouts(_tablesBefore[0]))
                : CloneLayouts(_tablesAfter[turnIndex - 1]);
        }

        public GameHistoryTurn GetTurn(int turnIndex)
        {
            if (turnIndex < 0 || turnIndex >= _turns.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(turnIndex));
            }

            return CloneTurn(_turns[turnIndex]);
        }

        private static List<TileCounts> ParseLayouts(IReadOnlyList<string> layouts)
        {
            var parsed = new List<TileCounts>(layouts.Count);
            foreach (string layoutText in layouts)
            {
                TileCounts layout = TileCountsTextConverter.Parse(layoutText);
                if (!TileLayoutRules.IsValid(layout))
                {
                    throw new ArgumentException("The history contains an invalid table layout.", nameof(layouts));
                }

                parsed.Add(layout);
            }

            var table = new Table();
            table.ReplaceLayouts(parsed);
            return CloneLayouts(table.Layouts);
        }

        private static bool LayoutsEqual(IReadOnlyList<TileCounts> left, IReadOnlyList<TileCounts> right)
        {
            if (left.Count != right.Count)
            {
                return false;
            }

            for (int index = 0; index < left.Count; index++)
            {
                if (!left[index].Equals(right[index]))
                {
                    return false;
                }
            }

            return true;
        }

        private static List<TileCounts> CloneLayouts(IReadOnlyList<TileCounts> layouts)
        {
            var clone = new List<TileCounts>(layouts.Count);
            foreach (TileCounts layout in layouts)
            {
                clone.Add(layout.Clone());
            }

            return clone;
        }

        private static GameHistoryTurn CloneTurn(GameHistoryTurn turn)
        {
            return new GameHistoryTurn
            {
                PlayerIndex = turn.PlayerIndex,
                TableBefore = new List<string>(turn.TableBefore),
                TableAfter = new List<string>(turn.TableAfter),
                TilesPlayed = turn.TilesPlayed,
                Action = turn.Action,
                TilesDrawn = turn.TilesDrawn
            };
        }
    }
}
