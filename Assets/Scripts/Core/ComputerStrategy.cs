using System;
using System.Collections.Generic;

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
            if(true)
            {
                for(int y=0;y<=board.Size&&budget>0;y++)for(int x=0;x<=board.Size&&budget>0;x++)
                {
                    var p=new GridPoint(x,y);if(board.GetPoint(p)!=actor&&board.GetPoint(p)!=PointColor.None)continue;
                    var trial=Clone(game);if(!trial.Click(p))continue;
                    var path=new List<GridPoint>{p};Search(trial,path,candidates,ref budget,level==ComputerLevel.Strong?12:7);
                }
            }
            if(candidates.Count==0)return null;
            if(level==ComputerLevel.Easy)
            {
                var captures=candidates.FindAll(candidate=>!candidate.EndsTurn);
                if(captures.Count>0 && random.NextDouble()<.65)return captures[random.Next(captures.Count)];
                return candidates[random.Next(candidates.Count)];
            }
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
