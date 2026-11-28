using System.Collections.Generic;

namespace Hacaton.Core
{
    // Includes the uncommitted turn so cancellation behaves identically on peers.
    public sealed class GameSnapshot
    {
        public BoardState Board { get; }
        public BoardState TurnStart { get; }
        public bool PlacedPoint { get; }
        public IReadOnlyList<GridPoint> Path { get; }
        public PointColor CurrentPlayer { get; }
        public PointColor FinishOfferedBy { get; }
        public bool IsFinished { get; }
        public int CompletedTurns { get; }
        public string Message { get; }
        public bool IsBonusTurn { get; }

        public GameSnapshot(BoardState board, BoardState turnStart, bool placedPoint,
            IEnumerable<GridPoint> path, PointColor player, PointColor offeredBy,
            bool finished, int turns, string message, bool isBonusTurn = false)
        {
            Board = board.Clone(); TurnStart = turnStart == null ? null : turnStart.Clone();
            PlacedPoint = placedPoint; Path = new List<GridPoint>(path).AsReadOnly();
            CurrentPlayer = player; FinishOfferedBy = offeredBy; IsFinished = finished;
            CompletedTurns = turns; Message = message;
            IsBonusTurn = isBonusTurn;
        }
    }
}
