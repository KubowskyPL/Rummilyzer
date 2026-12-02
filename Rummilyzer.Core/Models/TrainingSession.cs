using System;

namespace Rummilyzer.Core.Models
{
    public class TrainingSession
    {
        private readonly TileCounts _table;
        private readonly TileCounts _rack;
        private readonly bool _isFirstLay;

        public int Attempts { get; private set; }
        public MoveAnalysisResult LastResult { get; private set; }

        public TrainingSession(TileCounts table, TileCounts rack, bool isFirstLay = false)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (rack == null)
            {
                throw new ArgumentNullException(nameof(rack));
            }

            _table = table.Clone();
            _rack = rack.Clone();
            _isFirstLay = isFirstLay;
        }

        public MoveAnalysisResult SubmitMove(Move move)
        {
            MoveAnalysisResult result = MoveAnalyzer.Analyze(_table, _rack, move, _isFirstLay);
            Attempts++;
            LastResult = result;
            return result;
        }
    }
}
