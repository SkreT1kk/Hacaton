using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Hacaton.Core;
using Hacaton.Networking;
using NUnit.Framework;

namespace Hacaton.Tests
{
    public class LanMatchTests
    {
        private sealed class Pair : IDisposable
        {
            public readonly LanMatch Host = new LanMatch(), Client = new LanMatch();
            public Pair()
            {
                Host.Host(4, 0);
                var connect = Task.Run(() => Client.JoinAsync("127.0.0.1", Host.Port));
                Until(() => connect.IsCompleted && Host.IsReady && Client.IsReady);
                connect.GetAwaiter().GetResult();
            }
            public void Until(Func<bool> condition)
            {
                var watch = Stopwatch.StartNew();
                while (!condition() && watch.ElapsedMilliseconds < 6000)
                { Host.Pump(); Client.Pump(); Thread.Sleep(4); }
                Assert.IsTrue(condition(), "Timed out waiting for real TCP peers.");
            }
            public LanMatch For(PointColor color) { return Host.LocalColor == color ? Host : Client; }
            public void Act(PointColor color, MatchActionKind kind, int x = 0, int y = 0, bool accept = false)
            {
                long target = Host.Revision + 1;
                Assert.IsTrue(For(color).Submit(new MatchAction(kind, x, y, accept)));
                Until(() => Host.Revision == target && Client.Revision == target && !Client.IsWaitingReply);
                AssertStateEqual();
            }
            public void AssertStateEqual()
            {
                CollectionAssert.AreEqual(StateBytes(Host.Game), StateBytes(Client.Game));
            }
            public void Dispose() { Client.Dispose(); Host.Dispose(); }
        }
        private static byte[] StateBytes(GameSession game)
        {
            return MatchProtocol.Encode(new MatchPacket { Kind = PacketKind.State, Color = PointColor.Black, Snapshot = game.ExportSnapshot() });
        }

        [Test] public void TcpHandshakeAssignsOppositeColorsAndSameBoard()
        {
            using (var pair = new Pair())
            {
                Assert.AreEqual(GameSession.Opponent(pair.Host.LocalColor), pair.Client.LocalColor);
                Assert.AreEqual(PointColor.Black, pair.Host.Game.CurrentPlayer);
                Assert.AreEqual(4, pair.Client.Game.Board.Size);
                pair.AssertStateEqual();
            }
        }

        [Test] public void TcpPeersCaptureTerritoryAndRetainExtraTurn()
        {
            using (var p = new Pair())
            {
                p.Act(PointColor.Black, MatchActionKind.Click, 0, 0); p.Act(PointColor.Black, MatchActionKind.EndTurn);
                p.Act(PointColor.Red, MatchActionKind.Click, 4, 4); p.Act(PointColor.Red, MatchActionKind.EndTurn);
                p.Act(PointColor.Black, MatchActionKind.Click, 1, 0); p.Act(PointColor.Black, MatchActionKind.EndTurn);
                p.Act(PointColor.Red, MatchActionKind.Click, 4, 3); p.Act(PointColor.Red, MatchActionKind.EndTurn);
                p.Act(PointColor.Black, MatchActionKind.Click, 1, 1); p.Act(PointColor.Black, MatchActionKind.Click, 1, 0);
                p.Act(PointColor.Black, MatchActionKind.Click, 0, 0); p.Act(PointColor.Black, MatchActionKind.Click, 1, 1);
                Assert.AreEqual(0.5, p.Client.Game.BlackArea);
                Assert.AreEqual(PointColor.Black, p.Client.Game.CurrentPlayer);
                Assert.IsEmpty(p.Client.Game.Path);
            }
        }

        [Test] public void TcpCancelRollsBackUncommittedPointOnBothPeers()
        {
            using (var p = new Pair())
            {
                p.Act(PointColor.Black, MatchActionKind.Click, 2, 2);
                p.Act(PointColor.Black, MatchActionKind.CancelTurn);
                Assert.AreEqual(PointColor.None, p.Client.Game.Board.GetPoint(new GridPoint(2, 2)));
                Assert.AreEqual(0, p.Client.Game.CompletedTurns);
            }
        }

        [Test] public void AuthorityRejectsOutOfTurnClientWithoutChangingRevision()
        {
            using (var p = new Pair())
            {
                if (p.Client.LocalColor == PointColor.Black)
                { p.Act(PointColor.Black, MatchActionKind.Click, 0, 0); p.Act(PointColor.Black, MatchActionKind.EndTurn); }
                long revision = p.Host.Revision;
                Assert.IsTrue(p.Client.Submit(new MatchAction(MatchActionKind.Click, 2, 2)));
                p.Until(() => !p.Client.IsWaitingReply);
                Assert.AreEqual(revision, p.Host.Revision);
                Assert.AreEqual(PointColor.None, p.Host.Game.Board.GetPoint(new GridPoint(2, 2)));
                p.AssertStateEqual();
            }
        }

        [Test] public void TcpFinishCanBeRefusedThenAcceptedOnlyByOpponent()
        {
            using (var p = new Pair())
            {
                p.Act(PointColor.Red, MatchActionKind.OfferFinish);
                Assert.AreEqual(PointColor.Red, p.Client.Game.FinishOfferedBy);
                p.Act(PointColor.Black, MatchActionKind.RespondFinish, accept: false);
                Assert.IsFalse(p.Host.Game.IsFinished);
                p.Act(PointColor.Black, MatchActionKind.Click, 1, 1);
                p.Act(PointColor.Black, MatchActionKind.OfferFinish);
                p.Act(PointColor.Red, MatchActionKind.RespondFinish, accept: true);
                Assert.IsTrue(p.Client.Game.IsFinished);
                Assert.AreEqual(PointColor.None, p.Client.Game.Board.GetPoint(new GridPoint(1, 1)));
            }
        }

        [Test] public void DisconnectStopsTheOtherPeer()
        {
            using (var p = new Pair())
            {
                p.Client.Dispose(); p.Until(() => p.Host.IsLost);
                Assert.IsFalse(p.Host.IsReady);
                Assert.IsFalse(p.Host.Submit(new MatchAction(MatchActionKind.Click, 1, 1)));
            }
        }

        [Test] public void ProtocolRoundTripIncludesPendingTurnAndRejectsForeignData()
        {
            var game = new GameSession(4); game.Click(new GridPoint(1, 1));
            var packet = MatchProtocol.Decode(StateBytes(game));
            var replica = new GameSession(4); replica.ApplySnapshot(packet.Snapshot);
            Assert.IsTrue(replica.CancelTurn());
            Assert.AreEqual(PointColor.None, replica.Board.GetPoint(new GridPoint(1, 1)));
            Assert.Throws<InvalidDataException>(() => MatchProtocol.Decode(new byte[8]));
            var trailing = StateBytes(game); Array.Resize(ref trailing, trailing.Length + 1);
            Assert.Throws<InvalidDataException>(() => MatchProtocol.Decode(trailing));
        }

        [Test] public void UdpDiscoversWaitingGameAndExpiresItAfterAdvertisingStops()
        {
            using (var host = new LanDiscovery(47771, 8, "test-match", "Test computer", 0))
            using (var browser = new LanDiscovery(host.BoundPort))
            {
                browser.SearchNow(); var watch = Stopwatch.StartNew();
                while (browser.Games.Count == 0 && watch.ElapsedMilliseconds < 3000) { browser.Pump(); Thread.Sleep(10); }
                Assert.IsNotEmpty(browser.Games);
                Thread.Sleep(120);browser.Pump();
                Assert.AreEqual(1,browser.Games.Count,"Loopback and broadcast must not duplicate the same match.");
                Assert.AreEqual(8, browser.Games[0].Size);
                Assert.AreEqual(47771, browser.Games[0].Port);
                host.Advertising = false;
                Thread.Sleep(4300); browser.Pump();
                Assert.IsEmpty(browser.Games);
            }
        }
    }
}
