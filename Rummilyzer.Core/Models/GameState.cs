using System;
using System.Collections.Generic;

namespace Rummilyzer.Core.Models
{
    public class GameState
    {
        private readonly bool[] _hasMadeFirstLay;

        public Table Table { get; }
        public List<Rack> PlayerRacks { get; }
        public TileBag Bag { get; }
        public int CurrentPlayerIndex { get; private set; }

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

        private void ValidatePlayerIndex(int playerIndex)
        {
            if (playerIndex < 0 || playerIndex >= _hasMadeFirstLay.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(playerIndex), playerIndex, "Player index is invalid.");
            }
        }
    }
}
