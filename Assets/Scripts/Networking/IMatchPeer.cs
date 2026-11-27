using System;

namespace Hacaton.Networking
{
    // The match owns validation and replication; transports only move complete packets.
    public interface IMatchPeer : IDisposable
    {
        bool IsOpen { get; }
        string CloseReason { get; }
        DateTime LastReceivedUtc { get; }
        void Pump();
        bool TryReceive(out byte[] packet);
        void Send(MatchPacket packet);
        void Close(string reason);
    }
}
