using System;
using System.Collections.Generic;

namespace Rummilyzer.Core.Models
{
    public class GameState
    {
        private readonly bool[] _hasMadeFirstLay;
        private readonly Random _random;
        private int _consecutivePasses;

        public Table Table { get; }
        public List<Rack> PlayerRacks { get; }
        public TileBag Bag { get; }
        public int CurrentPlayerIndex { get; private set; }
        public bool IsFinished { get; private set; }
        public int? WinnerPlayerIndex { get; private set; }
        public GameHistory History { get; } = new GameHistory();

        public GameState(int playerCount, Random random)
        {
            if (playerCount < 2 || playerCount > 4)
            {
                throw new ArgumentOutOfRangeException(nameof(playerCount), playerCount, "Player count must be between 2 and 4.");
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            _random = random;
            Table = new Table();
            Bag = new TileBag();
            PlayerRacks = new List<Rack>(playerCount);
            _hasMadeFirstLay = new bool[playerCount];

            for (int player = 0; player < playerCount; player++)
            {
                PlayerRacks.Add(new Rack());
            }

            for (int tile = 0; tile < 14; tile++)
            {
                for (int player = 0; player < playerCount; player++)
                {
                    PlayerRacks[player].Tiles.Add(Bag.DrawRandom(random));
                }
            }
        }

        public bool HasMadeFirstLay(int playerIndex)
        {
            ValidatePlayerIndex(playerIndex);
            return _hasMadeFirstLay[playerIndex];
        }

        public void MarkFirstLayCompleted(int playerIndex)
        {
            ValidatePlayerIndex(playerIndex);
            _hasMadeFirstLay[playerIndex] = true;
        }

        public void ApplyMove(Move move, bool isFirstLay)
        {
            if (move == null)
            {
                throw new ArgumentNullException(nameof(move));
            }

            if (IsFinished)
            {
                throw new InvalidOperationException("The game is already finished.");
            }

            int playerIndex = CurrentPlayerIndex;
            if (isFirstLay != !_hasMadeFirstLay[playerIndex])
            {
                throw new InvalidOperationException("The first-lay state does not match the current player.");
            }

            Rack rack = PlayerRacks[playerIndex];
            List<TileCounts> tableBefore = CloneLayouts(Table.Layouts);
            RemoveTiles(rack.Tiles, move.TilesFromRack);

            if (isFirstLay)
            {
                foreach (TileCounts layout in move.Layouts)
                {
                    Table.Layouts.Add(layout.Clone());
                }

                MarkFirstLayCompleted(playerIndex);
            }
            else
            {
                Table.ReplaceLayouts(move.Layouts);
            }

            History.RecordTurn(playerIndex, tableBefore, Table.Layouts, move.TilesFromRack);
            _consecutivePasses = 0;

            if (rack.Tiles.IsEmpty())
            {
                WinnerPlayerIndex = playerIndex;
                IsFinished = true;
                return;
            }

            AdvancePlayer();
        }

        public void PassOrDraw()
        {
            if (IsFinished)
            {
                throw new InvalidOperationException("The game is already finished.");
            }

            int playerIndex = CurrentPlayerIndex;
            if (Bag.Total() > 0)
            {
                PlayerRacks[playerIndex].Tiles.Add(Bag.DrawRandom(_random));
                _consecutivePasses = 0;
            }
            else
            {
                _consecutivePasses++;
                if (_consecutivePasses >= PlayerRacks.Count)
                {
                    IsFinished = true;
                    History.RecordTurn(playerIndex, Table.Layouts, Table.Layouts, new TileCounts());
                    return;
                }
            }

            History.RecordTurn(playerIndex, Table.Layouts, Table.Layouts, new TileCounts());
            AdvancePlayer();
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

        private static void RemoveTiles(TileCounts target, TileCounts tiles)
        {
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    int amount = tiles.Get((TileColor)color, number);
                    if (amount > 0)
                    {
                        target.Remove(new Tile((TileColor)color, number), amount);
                    }
                }
            }

            if (tiles.JokerCount > 0)
            {
                target.Remove(new Tile(TileColor.Red, 0, true), tiles.JokerCount);
            }
        }

        private void AdvancePlayer()
        {
            CurrentPlayerIndex = (CurrentPlayerIndex + 1) % PlayerRacks.Count;
        }

        private void ValidatePlayerIndex(int playerIndex)
        {
            if (playerIndex < 0 || playerIndex >= _hasMadeFirstLay.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(playerIndex), playerIndex, "Player index is invalid.");
            }
        }
    }
}
