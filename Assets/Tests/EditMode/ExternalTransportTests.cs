using System;
using System.Collections.Generic;
using Hacaton.Core;
using Hacaton.Networking;
using NUnit.Framework;

namespace Hacaton.Tests
{
    public class ExternalTransportTests
    {
        private sealed class Peer : IMatchPeer
        {
            public Peer Other;
            private readonly Queue<byte[]> received = new Queue<byte[]>();
            public bool IsOpen { get; private set; } = true;
            public string CloseReason => "Disconnected";
            public DateTime LastReceivedUtc => DateTime.UtcNow;
            public void Pump() { }
            public bool TryReceive(out byte[] packet)
            { if(received.Count>0){packet=received.Dequeue();return true;}packet=null;return false; }
            public void Send(MatchPacket packet) { Other.received.Enqueue(MatchProtocol.Encode(packet)); }
            public void Close(string reason) { IsOpen=false; }
            public void Dispose() { Close(""); }
        }
        [Test]
        public void ExternalTransportPreservesAuthorityCancellationAndFinishConsent()
        {
            using(var host=new LanMatch())using(var guest=new LanMatch())
            {
                var a=new Peer();var b=new Peer();a.Other=b;b.Other=a;
                host.Attach(a,true,4);guest.Attach(b,false);host.Pump();guest.Pump();
                Assert.IsTrue(host.IsReady&&guest.IsReady);
                Assert.AreNotEqual(host.LocalColor,guest.LocalColor);
                var black=host.LocalColor==PointColor.Black?host:guest;
                black.Submit(new MatchAction(MatchActionKind.Click,0,0));host.Pump();guest.Pump();
                Assert.AreEqual(PointColor.Black,host.Game.Board.GetPoint(new GridPoint(0,0)));
                Assert.AreEqual(PointColor.Black,guest.Game.Board.GetPoint(new GridPoint(0,0)));
                black.Submit(new MatchAction(MatchActionKind.CancelTurn));host.Pump();guest.Pump();
                Assert.AreEqual(PointColor.None,host.Game.Board.GetPoint(new GridPoint(0,0)));
                host.Submit(new MatchAction(MatchActionKind.OfferFinish));guest.Pump();
                Assert.IsFalse(host.Submit(new MatchAction(MatchActionKind.RespondFinish,accept:true)));
                guest.Submit(new MatchAction(MatchActionKind.RespondFinish,accept:true));host.Pump();guest.Pump();
                Assert.IsTrue(host.Game.IsFinished&&guest.Game.IsFinished);
            }
        }
        [Test]
        public void ExternalTransportCannotAttachTwiceOrToDisposedMatch()
        {
            var match=new LanMatch();match.Dispose();
            Assert.Throws<InvalidOperationException>(()=>match.Attach(new Peer(),true,4));
            using(var active=new LanMatch())
            {
                active.Attach(new Peer(),true,4);
                Assert.Throws<InvalidOperationException>(()=>active.Attach(new Peer(),true,4));
            }
        }
    }
}
