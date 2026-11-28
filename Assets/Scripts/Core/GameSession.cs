using System;
using System.Collections.Generic;

namespace Hacaton.Core
{
    public sealed class GameSession
    {
        private readonly List<GridPoint> path = new List<GridPoint>();
        private BoardState turnStart;
        private bool placedPoint;
        public BoardState Board { get; private set; }
        public PointColor CurrentPlayer { get; private set; }
        public IReadOnlyList<GridPoint> Path { get; }
        public bool IsFinished { get; private set; }
        public PointColor FinishOfferedBy { get; private set; }
        public int CompletedTurns { get; private set; }
        public bool IsBonusTurn { get; private set; }
        public string Message { get; private set; }
        public bool HasPendingAction { get { return path.Count > 0; } }
        public bool CanEndTurn { get { return placedPoint && path.Count == 1 && !IsFinished && FinishOfferedBy == PointColor.None; } }
        public double BlackArea { get { return AreaFor(PointColor.Black); } }
        public double RedArea { get { return AreaFor(PointColor.Red); } }
        public PointColor Winner { get { return BlackArea == RedArea ? PointColor.None : BlackArea > RedArea ? PointColor.Black : PointColor.Red; } }

        public GameSession(int size, PointColor firstPlayer = PointColor.Black)
            : this(new BoardState(size), firstPlayer) { }

        public GameSession(BoardState initialBoard, PointColor firstPlayer = PointColor.Black)
        {
            if (initialBoard == null) throw new ArgumentNullException(nameof(initialBoard));
            if (firstPlayer == PointColor.None) throw new ArgumentException("A player must have a color.");
            Board = initialBoard.Clone();
            CurrentPlayer = firstPlayer;
            Path = path.AsReadOnly();
            Message = "Поставьте точку или начните стену со своей точки.";
        }

        public GameSnapshot ExportSnapshot()
        {
            return new GameSnapshot(Board, turnStart, placedPoint, path, CurrentPlayer,
                FinishOfferedBy, IsFinished, CompletedTurns, Message, IsBonusTurn);
        }

        public void ApplySnapshot(GameSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            var updated = new BoardState(snapshot.Board.Size);
            updated.Treasures.UnionWith(snapshot.Board.Treasures);
            for (int y = 0; y <= updated.Size; y++) for (int x = 0; x <= updated.Size; x++)
            {
                var point = new GridPoint(x, y); updated.SetPoint(point, snapshot.Board.GetPoint(point));
            }
            // Reuse immutable territories when possible: unrelated network updates
            // must not restart their presentation animations.
            foreach (var incoming in snapshot.Board.Territories)
            {
                Territory retained = incoming;
                foreach (var existing in Board.Territories)
                    if (existing.Color == incoming.Color && Geometry.SameBoundary(existing.Boundary, incoming.Boundary))
                    { retained = existing; break; }
                updated.AddTerritory(retained);
            }
            Board = updated; turnStart = snapshot.TurnStart == null ? null : snapshot.TurnStart.Clone();
            placedPoint = snapshot.PlacedPoint; path.Clear(); path.AddRange(snapshot.Path);
            CurrentPlayer = snapshot.CurrentPlayer; FinishOfferedBy = snapshot.FinishOfferedBy;
            IsFinished = snapshot.IsFinished; CompletedTurns = snapshot.CompletedTurns; Message = snapshot.Message;
            IsBonusTurn = snapshot.IsBonusTurn;
        }

        public bool Click(GridPoint point)
        {
            if (IsFinished || FinishOfferedBy != PointColor.None) return Reject("Сначала ответьте на предложение завершить игру.");
            if (!Board.Contains(point)) return Reject("Точка за пределами поля.");
            PointColor color = Board.GetPoint(point);
            if (path.Count == 0)
            {
                if (color != PointColor.None && color != CurrentPlayer) return Reject("Это точка соперника.");
                if (InsideAnyTerritory(point)) return Reject("Нельзя играть внутри захваченной территории.");
                turnStart = Board.Clone();
                placedPoint = color == PointColor.None;
                if (placedPoint) Board.SetPoint(point, CurrentPlayer);
                path.Add(point);
                Message = placedPoint ? "Нажмите точку ещё раз, чтобы передать ход, или стройте стену." : "Выберите соседнюю свою точку для стены.";
                return true;
            }

            if (point == path[0])
            {
                if (path.Count == 1)
                {
                    if (!placedPoint) return Reject("Для передачи хода нужно поставить новую точку.");
                    CompleteTurn(false);
                    return true;
                }
                if (path.Count < 3) return Reject("Стена должна проходить минимум через три точки.");
                BoundaryResult result = BoundaryValidator.Validate(Board, path);
                if (!result.IsValid) return Reject(ErrorText(result.Error));
                ApplyCapture(result);
                CompleteTurn(true);
                return true;
            }

            if (color != CurrentPlayer) return Reject("Стена проходит только через свои точки.");
            if (path.Contains(point)) return Reject("Нельзя повторно проходить через точку стены.");
            GridPoint previous = path[path.Count - 1];
            if (!Geometry.AreNeighbors(previous, point)) return Reject("Выберите соседнюю точку, включая диагональную.");
            if (!EdgeIsAvailable(previous, point)) return Reject("Участок стены проходит внутри захваченной территории.");
            for (int i = 0; i + 1 < path.Count - 1; i++)
                if (Geometry.SegmentsIntersect(previous, point, path[i], path[i + 1])) return Reject("Стена не может пересекать себя.");
            path.Add(point);
            Message = "Продолжайте стену. Для замыкания нажмите начальную точку.";
            return true;
        }

        public bool EndTurn()
        {
            if (IsFinished || FinishOfferedBy != PointColor.None || !placedPoint || path.Count != 1)
                return Reject("Можно передать ход после постановки точки; незавершённую стену сначала отмените.");
            CompleteTurn(false);
            return true;
        }

        public bool ExpireTurn()
        {
            if (IsFinished || FinishOfferedBy != PointColor.None) return false;
            if (turnStart != null) Board = turnStart;
            CompleteTurn(false);
            if (!IsFinished) Message = "Время вышло. Ход передан сопернику.";
            return true;
        }

        public bool CancelTurn()
        {
            if (IsFinished || FinishOfferedBy != PointColor.None || turnStart == null) return false;
            Board = turnStart;
            ResetPending();
            Message = "Действия текущего хода отменены.";
            return true;
        }

        public bool OfferFinish(PointColor player)
        {
            if (IsFinished || player == PointColor.None || FinishOfferedBy != PointColor.None) return false;
            FinishOfferedBy = player;
            Message = "Соперник должен подтвердить завершение игры.";
            return true;
        }

        public bool RespondToFinish(PointColor player, bool accept)
        {
            if (IsFinished || player == PointColor.None || FinishOfferedBy == PointColor.None || player == FinishOfferedBy) return false;
            FinishOfferedBy = PointColor.None;
            if (accept)
            {
                // An uncommitted turn must not affect the final score or board.
                if (turnStart != null) Board = turnStart;
                ResetPending();
                IsFinished = true;
                Message = "Игра завершена по соглашению игроков.";
            }
            else Message = "Игра продолжается.";
            return true;
        }

        private void ApplyCapture(BoundaryResult result)
        {
            var boundary = path.ToArray();
            for (int i = result.CapturedTerritoryNumbers.Count - 1; i >= 0; i--)
                Board.RemoveTerritoryAt(result.CapturedTerritoryNumbers[i] - 1);
            for (int y = 0; y <= Board.Size; y++)
                for (int x = 0; x <= Board.Size; x++)
                {
                    var point = new GridPoint(x, y);
                    if (Board.GetPoint(point) != PointColor.None && Geometry.Locate(point, boundary) == PointLocation.Inside)
                        Board.SetPoint(point, CurrentPlayer);
                }
            Board.AddTerritory(new Territory(CurrentPlayer, boundary));
        }

        private void CompleteTurn(bool captured)
        {
            bool grantBonus = captured && !IsBonusTurn;
            CompletedTurns++;
            ResetPending();
            if (!grantBonus) CurrentPlayer = Opponent(CurrentPlayer);
            IsBonusTurn = grantBonus;
            // End once no free intersection remains outside captured territories.
            IsFinished = !HasFreeIntersection();
            Message = IsFinished ? "Доступных ходов больше нет." : grantBonus
                ? "Территория захвачена! У вас дополнительный ход."
                : captured ? "Территория захвачена. Дополнительный ход использован — ход соперника." : "Ход передан сопернику.";
        }

        private bool HasFreeIntersection()
        {
            for (int y=0;y<=Board.Size;y++)
                for (int x=0;x<=Board.Size;x++)
                {
                    var point=new GridPoint(x,y);
                    if(Board.GetPoint(point)==PointColor.None && !InsideAnyTerritory(point))return true;
                }
            return false;
        }

        public bool HasAnyLegalMove()
        {
            for (int y = 0; y <= Board.Size; y++)
                for (int x = 0; x <= Board.Size; x++)
                {
                    var point = new GridPoint(x, y);
                    if (Board.GetPoint(point) == PointColor.None && !InsideAnyTerritory(point)) return true;
                }
            // Exact search is used only when no point can be placed. Enumerate
            // simple cycles, pruning forbidden edges and segment intersections.
            // Only the active player can act; the rules provide no pass without
            // placing a new point. End the game if that player has no legal move.
            for (int y = 0; y <= Board.Size; y++)
                for (int x = 0; x <= Board.Size; x++)
                {
                    var start = new GridPoint(x, y);
                    if (Board.GetPoint(start) != CurrentPlayer || InsideAnyTerritory(start)) continue;
                    var cycle = new List<GridPoint> { start };
                    var used = new HashSet<GridPoint> { start };
                    if (FindLegalCycle(start, cycle, used)) return true;
                }
            return false;
        }

        private bool FindLegalCycle(GridPoint start, List<GridPoint> cycle, HashSet<GridPoint> used)
        {
            GridPoint last = cycle[cycle.Count - 1];
            if (cycle.Count >= 3 && Geometry.AreNeighbors(last, start) && BoundaryValidator.Validate(Board, cycle).IsValid) return true;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var next = new GridPoint(last.X + dx, last.Y + dy);
                    if (!Board.Contains(next) || used.Contains(next) || Board.GetPoint(next) != Board.GetPoint(start)) continue;
                    // Start is the lexicographically smallest vertex of each enumerated cycle.
                    if (next.Y < start.Y || (next.Y == start.Y && next.X < start.X)) continue;
                    if (!EdgeIsAvailable(last, next)) continue;
                    bool crossing = false;
                    for (int i = 0; i + 1 < cycle.Count - 1; i++)
                        if (Geometry.SegmentsIntersect(last, next, cycle[i], cycle[i + 1])) { crossing = true; break; }
                    if (crossing) continue;
                    cycle.Add(next); used.Add(next);
                    if (FindLegalCycle(start, cycle, used)) return true;
                    used.Remove(next); cycle.RemoveAt(cycle.Count - 1);
                }
            return false;
        }

        private bool InsideAnyTerritory(GridPoint point)
        {
            foreach (Territory territory in Board.Territories)
                if (Geometry.Locate(point, territory.Boundary) == PointLocation.Inside) return true;
            return false;
        }

        private bool EdgeIsAvailable(GridPoint a, GridPoint b)
        {
            foreach (Territory territory in Board.Territories)
                for (int t = 0; t <= 4; t++)
                    if (Geometry.LocateQuarter(a.X * 4 + (b.X - a.X) * t, a.Y * 4 + (b.Y - a.Y) * t,
                        territory.Boundary) == PointLocation.Inside) return false;
            return true;
        }

        private double AreaFor(PointColor color)
        {
            double area = 0;
            foreach (Territory territory in Board.Territories) if (territory.Color == color) area += territory.Area;
            foreach (var cell in Board.Treasures)
            {
                // A unit grid cell is divided into four equal triangles. Unit
                // horizontal/vertical/diagonal walls never split their interiors.
                int quarters=0;
                int[] dx={2,3,2,1},dy={1,2,3,2};
                for(int k=0;k<4;k++)foreach(var t in Board.Territories)
                    if(t.Color==color&&Geometry.LocateQuarter(cell.X*4+dx[k],cell.Y*4+dy[k],t.Boundary)==PointLocation.Inside){quarters++;break;}
                if(quarters==4)area+=4;
                else if(quarters==2)area+=1.5;
                else if(quarters>0)area+=quarters*0.75;
            }
            return area;
        }

        private void ResetPending() { path.Clear(); turnStart = null; placedPoint = false; }
        private bool Reject(string message) { Message = message; return false; }
        public static PointColor Opponent(PointColor color) { return color == PointColor.Black ? PointColor.Red : PointColor.Black; }
        public static string ErrorText(BoundaryError error)
        {
            switch (error)
            {
                case BoundaryError.NotNeighbors: return "Все точки стены должны быть соседними.";
                case BoundaryError.NoPoint: return "Стена проходит через пустое пересечение.";
                case BoundaryError.DifferentColors: return "Стена должна проходить через точки одного цвета.";
                case BoundaryError.SelfIntersection: return "Стена пересекает себя или повторяет точку.";
                case BoundaryError.Duplicate: return "Такая территория уже существует.";
                case BoundaryError.Inside: return "Стена проходит внутри захваченной территории.";
                default: return "OK";
            }
        }
    }
}
