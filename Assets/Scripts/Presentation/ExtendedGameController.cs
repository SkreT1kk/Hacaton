using System;
using System.Collections.Generic;
using Hacaton.Core;
using UnityEngine;

namespace Hacaton.Presentation
{
    // Optional match modes share the same rules and presentation as a human match.
    public sealed class ExtendedGameController : MonoBehaviour
    {
        public LocalGameController Game;
        public bool ComputerRed, ComputerBlack;
        public ComputerLevel RedLevel=ComputerLevel.Medium, BlackLevel=ComputerLevel.Strong;
        public int SecondsPerTurn;
        public bool Paused;
        public bool WithTreasures;
        public float DemonstrationDelay=0.5f;
        private GameSession observed;
        private int turn=-1;
        private float deadline,nextAction;
        private ComputerMove planned;
        private System.Threading.Tasks.Task<ComputerMove> thinking;
        private int thinkingTurn;
        private int pointIndex;
        private readonly System.Random random=new System.Random();
        public float Remaining => SecondsPerTurn==0?0:Mathf.Max(0,deadline-Time.unscaledTime);
        public bool IsComputerTurn => Game.Session!=null&&(Game.Session.CurrentPlayer==PointColor.Red?ComputerRed:ComputerBlack);
        private void Update()
        {
            if(!Game||!Game.IsPlaying||Game.IsOnline||Game.Session==null||Paused)return;
            var archive=GetComponent<MatchArchive>();if(archive&&archive.Replaying)return;
            var session=Game.Session;
            if(observed!=session){observed=session;turn=-1;planned=null;thinking=null;if(WithTreasures){int count=Math.Max(1,session.Board.Size*session.Board.Size/12);while(session.Board.Treasures.Count<count)session.Board.Treasures.Add(new GridPoint(random.Next(session.Board.Size),random.Next(session.Board.Size)));Game.RefreshExtended();}}
            if(session.IsFinished)return;
            if(turn!=session.CompletedTurns)
            {turn=session.CompletedTurns;deadline=Time.unscaledTime+SecondsPerTurn;planned=null;nextAction=Time.unscaledTime+DemonstrationDelay;}
            if(Game.IsModalOpen)return;
            if(SecondsPerTurn>0&&Time.unscaledTime>=deadline)
            {session.ExpireTurn();Game.RefreshExtended();return;}
            if(!IsComputerTurn||Time.unscaledTime<nextAction)return;
            nextAction=Time.unscaledTime+Mathf.Max(0.05f,DemonstrationDelay);
            if(planned==null)
            {
                if(thinking==null)
                {
                    var copy=new GameSession(session.Board.Size);copy.ApplySnapshot(session.ExportSnapshot());
                    var level=session.CurrentPlayer==PointColor.Red?RedLevel:BlackLevel;int seed=random.Next();thinkingTurn=session.CompletedTurns;
                    thinking=System.Threading.Tasks.Task.Run(()=>ComputerStrategy.Choose(copy,level,new System.Random(seed)));return;
                }
                if(!thinking.IsCompleted)return;
                if(thinkingTurn!=session.CompletedTurns){thinking=null;return;}
                planned=thinking.IsFaulted?null:thinking.Result;thinking=null;pointIndex=0;
                if(planned==null){session.ExpireTurn();Game.RefreshExtended();return;}
            }
            if(pointIndex<planned.Points.Count)Game.ClickPoint(planned.Points[pointIndex++]);
            else {if(planned.EndsTurn)Game.EndTurn();planned=null;}
        }
    }
}
