using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Hacaton.Networking
{
    // Worker tasks only move bounded byte arrays. They never touch Unity or game state.
    public sealed class TcpPeer : IMatchPeer
    {
        private readonly TcpClient client;
        private readonly BlockingCollection<byte[]> outgoing = new BlockingCollection<byte[]>(64);
        private readonly ConcurrentQueue<byte[]> incoming = new ConcurrentQueue<byte[]>();
        private int closed;
        private long receivedTicks = DateTime.UtcNow.Ticks;
        public bool IsOpen { get { return Volatile.Read(ref closed) == 0; } }
        public string CloseReason { get; private set; } = "Соединение закрыто.";
        public DateTime LastReceivedUtc { get { return new DateTime(Interlocked.Read(ref receivedTicks), DateTimeKind.Utc); } }

        public TcpPeer(TcpClient client)
        {
            this.client = client; client.NoDelay = true; client.SendTimeout = 3000;
            Task.Run(ReadLoop); Task.Run(WriteLoop);
        }
        public void Pump() { }
        public bool TryReceive(out byte[] packet) { return incoming.TryDequeue(out packet); }
        public void Send(MatchPacket packet)
        {
            if (!IsOpen) return;
            try { if (!outgoing.TryAdd(MatchProtocol.Encode(packet))) Close("Слишком много ожидающих сообщений."); }
            catch (InvalidOperationException) { }
        }
        private async Task ReadLoop()
        {
            try
            {
                var stream = client.GetStream(); var header = new byte[4];
                while (IsOpen)
                {
                    await ReadExact(stream, header);
                    int length = header[0] | header[1] << 8 | header[2] << 16 | header[3] << 24;
                    if (length < 5 || length > MatchProtocol.MaxPacketBytes) throw new InvalidDataException("Некорректное сетевое сообщение.");
                    var bytes = new byte[length]; await ReadExact(stream, bytes);
                    Interlocked.Exchange(ref receivedTicks, DateTime.UtcNow.Ticks);
                    if (incoming.Count >= 128) throw new InvalidDataException("Слишком много сетевых сообщений.");
                    incoming.Enqueue(bytes);
                }
            }
            catch (Exception e) { if (IsOpen) Close(e is EndOfStreamException ? "Соперник отключился." : "Соединение с соперником потеряно."); }
        }
        private void WriteLoop()
        {
            try
            {
                var stream = client.GetStream();
                foreach (var bytes in outgoing.GetConsumingEnumerable())
                {
                    int n = bytes.Length;
                    var header = new[] { (byte)n, (byte)(n >> 8), (byte)(n >> 16), (byte)(n >> 24) };
                    stream.Write(header, 0, 4); stream.Write(bytes, 0, bytes.Length);
                }
            }
            catch (Exception) { if (IsOpen) Close("Не удалось отправить данные сопернику."); }
        }
        private static async Task ReadExact(NetworkStream stream, byte[] buffer)
        {
            int offset = 0;
            while (offset < buffer.Length)
            {
                int read = await stream.ReadAsync(buffer, offset, buffer.Length - offset);
                if (read == 0) throw new EndOfStreamException(); offset += read;
            }
        }
        public void Close(string reason)
        {
            if (Interlocked.Exchange(ref closed, 1) != 0) return;
            CloseReason = reason; outgoing.CompleteAdding(); client.Close();
        }
        public void Dispose() { Close("Соединение закрыто."); }
    }
}
