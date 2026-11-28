using System;
using Hacaton.Core;
using NUnit.Framework;
namespace Hacaton.Tests
{
    public class ExtendedRulesTests
    {
        [Test]public void SecondConsecutiveCapturePassesTurnAndSnapshotPreservesBonus()
        {
            var board=new BoardState(4);
            foreach(var p in new[]{new GridPoint(0,0),new GridPoint(1,0),new GridPoint(1,1),new GridPoint(3,3),new GridPoint(4,3),new GridPoint(4,4)})board.SetPoint(p,PointColor.Black);
            var g=new GameSession(board);
            foreach(var p in new[]{new GridPoint(0,0),new GridPoint(1,0),new GridPoint(1,1),new GridPoint(0,0)})Assert.IsTrue(g.Click(p));
            Assert.IsTrue(g.IsBonusTurn);Assert.AreEqual(PointColor.Black,g.CurrentPlayer);
            var bytes=Hacaton.Networking.MatchProtocol.Encode(new Hacaton.Networking.MatchPacket{Kind=Hacaton.Networking.PacketKind.State,Color=PointColor.Black,Snapshot=g.ExportSnapshot()});
            var copy=new GameSession(4);copy.ApplySnapshot(Hacaton.Networking.MatchProtocol.Decode(bytes).Snapshot);
            Assert.IsTrue(copy.IsBonusTurn);
            foreach(var p in new[]{new GridPoint(3,3),new GridPoint(4,3),new GridPoint(4,4),new GridPoint(3,3)})Assert.IsTrue(copy.Click(p));
            Assert.AreEqual(1,copy.BlackArea);Assert.AreEqual(PointColor.Red,copy.CurrentPlayer);Assert.IsFalse(copy.IsBonusTurn);
        }
        [Test]public void TimeoutRollsBackPendingPointAndPassesTurn()
        {var g=new GameSession(4);g.Click(new GridPoint(0,0));Assert.IsTrue(g.ExpireTurn());Assert.AreEqual(PointColor.None,g.Board.GetPoint(new GridPoint(0,0)));Assert.AreEqual(PointColor.Red,g.CurrentPlayer);Assert.AreEqual(1,g.CompletedTurns);}
        [TestCase(ComputerLevel.Easy)][TestCase(ComputerLevel.Medium)][TestCase(ComputerLevel.Strong)]
        public void EveryStrategyProducesLegalOpening(ComputerLevel level)
        {var g=new GameSession(4);var move=ComputerStrategy.Choose(g,level,new Random(7));Assert.NotNull(move);foreach(var p in move.Points)Assert.IsTrue(g.Click(p));if(move.EndsTurn)Assert.IsTrue(g.EndTurn());Assert.AreEqual(1,g.CompletedTurns);}
        [Test]public void TreasureFullAndHalfHaveSpecifiedValues()
        {
            var b=new BoardState(4);b.Treasures.Add(new GridPoint(0,0));b.AddTerritory(new Territory(PointColor.Black,new[]{new GridPoint(0,0),new GridPoint(1,0),new GridPoint(1,1),new GridPoint(0,1)}));Assert.AreEqual(5,new GameSession(b).BlackArea);
            var half=new BoardState(4);half.Treasures.Add(new GridPoint(0,0));half.AddTerritory(new Territory(PointColor.Black,new[]{new GridPoint(0,0),new GridPoint(1,0),new GridPoint(1,1)}));Assert.AreEqual(2,new GameSession(half).BlackArea);
        }
    }
}
