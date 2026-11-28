// Generated from the same C# core used by Unity. Run Export-Submission.ps1 to update.
using Hacaton.Core;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System;

namespace Hacaton.Core
{
    public enum PointColor { None, Black, Red }

    [Serializable]
    public struct GridPoint : IEquatable<GridPoint>
    {
        public int X { get; }
        public int Y { get; }
        public GridPoint(int x, int y) { X = x; Y = y; }
        public bool Equals(GridPoint other) { return X == other.X && Y == other.Y; }
        public override bool Equals(object obj) { return obj is GridPoint && Equals((GridPoint)obj); }
        public override int GetHashCode() { return (X * 397) ^ Y; }
        public override string ToString() { return X + " " + Y; }
        public static bool operator ==(GridPoint a, GridPoint b) { return a.Equals(b); }
        public static bool operator !=(GridPoint a, GridPoint b) { return !a.Equals(b); }
    }

    public sealed class Territory
    {
        public IReadOnlyList<GridPoint> Boundary { get; }
        public PointColor Color { get; }
        public double Area { get { return Geometry.TwiceArea(Boundary) / 2.0; } }

        public Territory(PointColor color, IEnumerable<GridPoint> boundary)
        {
            if (color == PointColor.None) throw new ArgumentException("Territory must have an owner.");
            if (boundary == null) throw new ArgumentNullException(nameof(boundary));
            var points = new List<GridPoint>(boundary);
            if (points.Count < 3) throw new ArgumentException("A boundary needs at least three points.");
            Color = color;
            Boundary = new ReadOnlyCollection<GridPoint>(points);
        }
    }

    // Coordinates match the contest: origin at top left, x right, y down.
    // N cells have N+1 intersections along each axis.
    public sealed class BoardState
    {
        private readonly PointColor[,] points;
        private readonly List<Territory> territories = new List<Territory>();
        public int Size { get; }
        public IReadOnlyList<Territory> Territories { get; }
        public readonly HashSet<GridPoint> Treasures = new HashSet<GridPoint>();

        public BoardState(int size)
        {
            if (size < 1 || size > 20) throw new ArgumentOutOfRangeException(nameof(size));
            Size = size;
            points = new PointColor[size + 1, size + 1];
            Territories = territories.AsReadOnly();
        }

        public bool Contains(GridPoint point)
        {
            return point.X >= 0 && point.Y >= 0 && point.X <= Size && point.Y <= Size;
        }

        public PointColor GetPoint(GridPoint point)
        {
            if (!Contains(point)) throw new ArgumentOutOfRangeException(nameof(point));
            return points[point.X, point.Y];
        }

        public void SetPoint(GridPoint point, PointColor color)
        {
            if (!Contains(point)) throw new ArgumentOutOfRangeException(nameof(point));
            if (color < PointColor.None || color > PointColor.Red) throw new ArgumentOutOfRangeException(nameof(color));
            points[point.X, point.Y] = color;
        }

        public void AddTerritory(Territory territory)
        {
            if (territory == null) throw new ArgumentNullException(nameof(territory));
            territories.Add(territory);
        }

        public void RemoveTerritoryAt(int index) { territories.RemoveAt(index); }

        public BoardState Clone()
        {
            var copy = new BoardState(Size);
            Array.Copy(points, copy.points, points.Length);
            copy.territories.AddRange(territories); // Territories are immutable.
            copy.Treasures.UnionWith(Treasures);
            return copy;
        }
    }
}

namespace Hacaton.Core
{
    public enum BoundaryError { None, NotNeighbors, NoPoint, DifferentColors, SelfIntersection, Duplicate, Inside }

    public sealed class BoundaryResult
    {
        public BoundaryError Error { get; }
        public bool IsValid { get { return Error == BoundaryError.None; } }
        public IReadOnlyList<int> CapturedTerritoryNumbers { get; }
        public string Message
        {
            get
            {
                switch (Error)
                {
                    case BoundaryError.NotNeighbors: return "Not neighbors";
                    case BoundaryError.NoPoint: return "No point";
                    case BoundaryError.DifferentColors: return "Different colors";
                    case BoundaryError.SelfIntersection: return "Self-intersection";
                    case BoundaryError.Duplicate: return "Duplicate";
                    case BoundaryError.Inside: return "Inside";
                    default: return "OK";
                }
            }
        }

        internal BoundaryResult(BoundaryError error, List<int> captured = null)
        {
            Error = error;
            CapturedTerritoryNumbers = (captured ?? new List<int>()).AsReadOnly();
        }
    }

    public static class BoundaryValidator
    {
        public static BoundaryResult Validate(BoardState board, IReadOnlyList<GridPoint> boundary)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (boundary == null) throw new ArgumentNullException(nameof(boundary));
            if (boundary.Count < 3) throw new ArgumentException("A boundary needs at least three points.");
            for (int i = 0; i < boundary.Count; i++)
                if (!board.Contains(boundary[i])) throw new ArgumentOutOfRangeException(nameof(boundary));

            // Separate passes preserve the contest's REQUIRED priority of errors.
            for (int i = 0; i < boundary.Count; i++)
                if (!Geometry.AreNeighbors(boundary[i], boundary[(i + 1) % boundary.Count]))
                    return new BoundaryResult(BoundaryError.NotNeighbors);
            for (int i = 0; i < boundary.Count; i++)
                if (board.GetPoint(boundary[i]) == PointColor.None)
                    return new BoundaryResult(BoundaryError.NoPoint);
            PointColor color = board.GetPoint(boundary[0]);
            for (int i = 1; i < boundary.Count; i++)
                if (board.GetPoint(boundary[i]) != color)
                    return new BoundaryResult(BoundaryError.DifferentColors);
            if (Geometry.HasSelfIntersection(boundary)) return new BoundaryResult(BoundaryError.SelfIntersection);
            foreach (Territory territory in board.Territories)
                if (Geometry.SameBoundary(boundary, territory.Boundary)) return new BoundaryResult(BoundaryError.Duplicate);
            foreach (Territory territory in board.Territories)
                if (Geometry.HasBoundaryPartInside(boundary, territory.Boundary))
                    return new BoundaryResult(BoundaryError.Inside);

            var captured = new List<int>();
            for (int i = 0; i < board.Territories.Count; i++)
                if (Geometry.HasBoundaryPartInside(board.Territories[i].Boundary, boundary)) captured.Add(i + 1);
            return new BoundaryResult(BoundaryError.None, captured);
        }
    }
}

namespace Hacaton.Core
{
    public enum ComputerLevel { Easy, Medium, Strong }
    public sealed class ComputerMove
    {
        public readonly List<GridPoint> Points = new List<GridPoint>();
        public bool EndsTurn;
        public double Value;
    }
    public static class ComputerStrategy
    {
        // Bounded enumeration: no search is allowed to monopolize the game loop.
        public static ComputerMove Choose(GameSession game, ComputerLevel level, Random random)
        {
            var board=game.Board; var actor=game.CurrentPlayer;
            var candidates=new List<ComputerMove>(); int budget=level==ComputerLevel.Strong?24000:4000;
            for(int y=0;y<=board.Size;y++)for(int x=0;x<=board.Size;x++)
            {
                var p=new GridPoint(x,y);
                if(board.GetPoint(p)!=PointColor.None)continue;
                var trial=Clone(game);if(!trial.Click(p))continue;
                var move=new ComputerMove{EndsTurn=true};move.Points.Add(p);
                double own=0,enemy=0;
                for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                {
                    var q=new GridPoint(x+dx,y+dy);if(!board.Contains(q))continue;
                    if(board.GetPoint(q)==actor)own++;else if(board.GetPoint(q)!=PointColor.None)enemy++;
                }
                move.Value=own*2+enemy*1.3+random.NextDouble();candidates.Add(move);
            }
            if(level!=ComputerLevel.Easy)
            {
                for(int y=0;y<=board.Size&&budget>0;y++)for(int x=0;x<=board.Size&&budget>0;x++)
                {
                    var p=new GridPoint(x,y);if(board.GetPoint(p)!=actor&&board.GetPoint(p)!=PointColor.None)continue;
                    var trial=Clone(game);if(!trial.Click(p))continue;
                    var path=new List<GridPoint>{p};Search(trial,path,candidates,ref budget,level==ComputerLevel.Strong?12:7);
                }
            }
            if(candidates.Count==0)return null;
            if(level==ComputerLevel.Easy)return candidates[random.Next(candidates.Count)];
            ComputerMove best=null;
            foreach(var move in candidates)
            {
                if(level==ComputerLevel.Strong&&move.EndsTurn)
                {
                    // Penalize a placement beside an opponent's almost completed small enclosure.
                    var p=move.Points[0];int threats=0;
                    for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                    {var q=new GridPoint(p.X+dx,p.Y+dy);if(board.Contains(q)&&board.GetPoint(q)==GameSession.Opponent(actor))threats++;}
                    move.Value+=threats>=3?8:0;
                }
                if(best==null||move.Value>best.Value)best=move;
            }
            return best;
        }
        private static void Search(GameSession state,List<GridPoint> path,List<ComputerMove> output,ref int budget,int maxDepth)
        {
            if(--budget<0)return;
            if(path.Count>=3&&Geometry.AreNeighbors(path[path.Count-1],path[0]))
            {
                var closed=Clone(state);double before=state.CurrentPlayer==PointColor.Black?state.BlackArea:state.RedArea;
                if(closed.Click(path[0]))
                {
                    double after=state.CurrentPlayer==PointColor.Black?closed.BlackArea:closed.RedArea;
                    var move=new ComputerMove{Value=100+(after-before)*20};move.Points.AddRange(path);move.Points.Add(path[0]);output.Add(move);
                }
            }
            if(path.Count>=maxDepth)return;
            var last=path[path.Count-1];
            for(int dy=-1;dy<=1&&budget>0;dy++)for(int dx=-1;dx<=1&&budget>0;dx++)
            {
                var next=new GridPoint(last.X+dx,last.Y+dy);
                if(!state.Board.Contains(next)||path.Contains(next)||state.Board.GetPoint(next)!=state.CurrentPlayer)continue;
                var trial=Clone(state);if(!trial.Click(next))continue;
                path.Add(next);Search(trial,path,output,ref budget,maxDepth);path.RemoveAt(path.Count-1);
            }
        }
        private static GameSession Clone(GameSession source)
        {var copy=new GameSession(source.Board.Size);copy.ApplySnapshot(source.ExportSnapshot());return copy;}
    }
}

namespace Hacaton.Core
{
    public static class ContestSolver
    {
        // Shared entry point for the console submission and automated tests.
        public static void Solve(TextReader input, TextWriter output)
        {
            if (input == null || output == null) throw new ArgumentNullException();
            var tokens = new TokenReader(input);
            int size = tokens.ReadInt();
            var board = new BoardState(size);
            for (int y = 0; y <= size; y++)
            {
                string row = tokens.Read();
                if (row.Length != size + 1) throw new FormatException("Incorrect board row width.");
                for (int x = 0; x <= size; x++)
                {
                    PointColor color;
                    switch (row[x])
                    {
                        case '.': color = PointColor.None; break;
                        case 'B': color = PointColor.Black; break;
                        case 'R': color = PointColor.Red; break;
                        default: throw new FormatException("Unknown point color.");
                    }
                    board.SetPoint(new GridPoint(x, y), color);
                }
            }
            int count = tokens.ReadInt();
            for (int i = 0; i < count; i++)
            {
                GridPoint[] boundary = ReadBoundary(tokens);
                board.AddTerritory(new Territory(board.GetPoint(boundary[0]), boundary));
            }
            BoundaryResult result = BoundaryValidator.Validate(board, ReadBoundary(tokens));
            output.WriteLine(result.Message);
            if (!result.IsValid) return;
            for (int i = 0; i < result.CapturedTerritoryNumbers.Count; i++)
            {
                if (i > 0) output.Write(' ');
                output.Write(result.CapturedTerritoryNumbers[i].ToString(CultureInfo.InvariantCulture));
            }
            output.WriteLine();
        }

        private static GridPoint[] ReadBoundary(TokenReader tokens)
        {
            int count = tokens.ReadInt();
            if (count < 3) throw new FormatException("Invalid boundary length.");
            var boundary = new GridPoint[count];
            for (int i = 0; i < count; i++) boundary[i] = new GridPoint(tokens.ReadInt(), tokens.ReadInt());
            return boundary;
        }

        private sealed class TokenReader
        {
            private readonly TextReader input;
            public TokenReader(TextReader input) { this.input = input; }
            public string Read()
            {
                int ch;
                do { ch = input.Read(); } while (ch >= 0 && char.IsWhiteSpace((char)ch));
                if (ch < 0) throw new EndOfStreamException("Unexpected end of contest input.");
                var token = new StringBuilder();
                do
                {
                    token.Append((char)ch);
                    ch = input.Read();
                } while (ch >= 0 && !char.IsWhiteSpace((char)ch));
                return token.ToString();
            }
            public int ReadInt() { return int.Parse(Read(), CultureInfo.InvariantCulture); }
        }
    }
}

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
            // A full set of intersections does not necessarily end the game:
            // a player may still close a wall through previously placed points.
            IsFinished = !HasAnyLegalMove();
            Message = IsFinished ? "Доступных ходов больше нет." : grantBonus
                ? "Территория захвачена! У вас дополнительный ход."
                : captured ? "Территория захвачена. Дополнительный ход использован — ход соперника." : "Ход передан сопернику.";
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

namespace Hacaton.Core
{
    public enum PointLocation { Outside, Boundary, Inside }

    public static class Geometry
    {
        public static bool AreNeighbors(GridPoint a, GridPoint b)
        {
            return Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y)) == 1;
        }

        private static long Cross(long ax, long ay, long bx, long by, long px, long py)
        {
            return (bx - ax) * (py - ay) - (by - ay) * (px - ax);
        }

        private static bool OnSegment(long ax, long ay, long bx, long by, long px, long py)
        {
            return Cross(ax, ay, bx, by, px, py) == 0 &&
                px >= Math.Min(ax, bx) && px <= Math.Max(ax, bx) &&
                py >= Math.Min(ay, by) && py <= Math.Max(ay, by);
        }

        public static bool SegmentsIntersect(GridPoint a, GridPoint b, GridPoint c, GridPoint d)
        {
            long abC = Cross(a.X, a.Y, b.X, b.Y, c.X, c.Y);
            long abD = Cross(a.X, a.Y, b.X, b.Y, d.X, d.Y);
            long cdA = Cross(c.X, c.Y, d.X, d.Y, a.X, a.Y);
            long cdB = Cross(c.X, c.Y, d.X, d.Y, b.X, b.Y);
            if (abC == 0 && OnSegment(a.X, a.Y, b.X, b.Y, c.X, c.Y)) return true;
            if (abD == 0 && OnSegment(a.X, a.Y, b.X, b.Y, d.X, d.Y)) return true;
            if (cdA == 0 && OnSegment(c.X, c.Y, d.X, d.Y, a.X, a.Y)) return true;
            if (cdB == 0 && OnSegment(c.X, c.Y, d.X, d.Y, b.X, b.Y)) return true;
            return Math.Sign(abC) != Math.Sign(abD) && Math.Sign(cdA) != Math.Sign(cdB);
        }

        public static bool HasSelfIntersection(IReadOnlyList<GridPoint> polygon)
        {
            var visited = new HashSet<GridPoint>();
            for (int i = 0; i < polygon.Count; i++)
                if (!visited.Add(polygon[i])) return true;

            for (int i = 0; i < polygon.Count; i++)
            {
                int nextI = (i + 1) % polygon.Count;
                for (int j = i + 1; j < polygon.Count; j++)
                {
                    int nextJ = (j + 1) % polygon.Count;
                    if (nextI == j || nextJ == i) continue;
                    if (SegmentsIntersect(polygon[i], polygon[nextI], polygon[j], polygon[nextJ])) return true;
                }
            }
            return TwiceArea(polygon) == 0;
        }

        public static long TwiceArea(IReadOnlyList<GridPoint> polygon)
        {
            long area = 0;
            for (int i = 0; i < polygon.Count; i++)
            {
                GridPoint a = polygon[i], b = polygon[(i + 1) % polygon.Count];
                area += (long)a.X * b.Y - (long)b.X * a.Y;
            }
            return Math.Abs(area);
        }

        public static PointLocation Locate(GridPoint point, IReadOnlyList<GridPoint> polygon)
        {
            return LocateQuarter(point.X * 4, point.Y * 4, polygon);
        }

        // Exact winding number. Coordinates are multiplied by four, avoiding
        // floating-point tolerances even where two diagonals cross at half a cell.
        public static PointLocation LocateQuarter(int x4, int y4, IReadOnlyList<GridPoint> polygon)
        {
            int winding = 0;
            for (int i = 0; i < polygon.Count; i++)
            {
                GridPoint a = polygon[i], b = polygon[(i + 1) % polygon.Count];
                long ax = a.X * 4, ay = a.Y * 4, bx = b.X * 4, by = b.Y * 4;
                if (OnSegment(ax, ay, bx, by, x4, y4)) return PointLocation.Boundary;
                long cross = Cross(ax, ay, bx, by, x4, y4);
                if (ay <= y4 && by > y4 && cross > 0) winding++;
                else if (ay > y4 && by <= y4 && cross < 0) winding--;
            }
            return winding == 0 ? PointLocation.Outside : PointLocation.Inside;
        }

        public static bool SameBoundary(IReadOnlyList<GridPoint> a, IReadOnlyList<GridPoint> b)
        {
            if (a.Count != b.Count) return false;
            for (int start = 0; start < b.Count; start++)
            {
                if (a[0] != b[start]) continue;
                bool forward = true, backward = true;
                for (int i = 0; i < a.Count; i++)
                {
                    forward &= a[i] == b[(start + i) % b.Count];
                    backward &= a[i] == b[(start - i + b.Count) % b.Count];
                }
                if (forward || backward) return true;
            }
            return false;
        }

        // Requires unit horizontal/vertical/diagonal edges. Such edges can intersect
        // only at their endpoints or halfway along them. Quarter samples therefore
        // visit every open piece of an edge, including a diagonal with both endpoints
        // on another polygon's boundary but its middle strictly inside.
        public static bool HasBoundaryPartInside(IReadOnlyList<GridPoint> boundary, IReadOnlyList<GridPoint> polygon)
        {
            for (int i = 0; i < boundary.Count; i++)
            {
                GridPoint a = boundary[i], b = boundary[(i + 1) % boundary.Count];
                for (int t = 0; t < 4; t++)
                    if (LocateQuarter(a.X * 4 + (b.X - a.X) * t,
                        a.Y * 4 + (b.Y - a.Y) * t, polygon) == PointLocation.Inside) return true;
            }
            return false;
        }
    }
}

internal static class Program
{
    private static void Main() { ContestSolver.Solve(Console.In, Console.Out); }
}
