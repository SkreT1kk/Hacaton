using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hacaton.Networking;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Networking.Transport.Utilities;
using Unity.Services.Multiplayer;

namespace Hacaton.Internet
{
    // Existing authoritative match protocol over an ordered reliable Relay connection.
    // Small stream chunks avoid the reliable fragmentation stage's snapshot size limit.
    public sealed class RelayMatchTransport : INetworkHandler, IMatchPeer
    {
        private NetworkDriver driver;
        private NetworkPipeline pipeline;
        private NetworkConnection connection;
        private readonly LanMatch match;
        private readonly int size;
        private readonly Queue<byte[]> outgoing = new Queue<byte[]>();
        private readonly Queue<byte[]> incoming = new Queue<byte[]>();
        private int sent, headerBytes, packetLength, received;
        private byte[] assembling;
        private bool host, connected, closed;
        private TaskCompletionSource<bool> ready;
        public bool IsOpen => !closed;
        public string CloseReason { get; private set; } = "Соединение с соперником закрыто.";
        public DateTime LastReceivedUtc { get; private set; } = DateTime.UtcNow;
        public RelayMatchTransport(LanMatch match, int size) { this.match = match; this.size = size; }
        public Task StartAsync(NetworkConfiguration configuration)
        {
            if (closed) throw new OperationCanceledException();
            if (driver.IsCreated) throw new InvalidOperationException("Повторный запуск сети требует новой комнаты.");
            host = configuration.Role != NetworkRole.Client;
            var data = configuration.RelayServerData;
            var settings = new NetworkSettings();
            try
            {
                settings.WithRelayParameters(ref data);
                settings.WithNetworkConfigParameters(connectTimeoutMS: 1000, maxConnectAttempts: 10, disconnectTimeoutMS: 12000);
                driver = NetworkDriver.Create(settings);
            }
            finally { settings.Dispose(); }
            pipeline = driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
            if (driver.Bind(NetworkEndpoint.AnyIpv4) != 0) throw new InvalidOperationException("Не удалось открыть интернет-соединение.");
            if (host)
            {
                if (driver.Listen() != 0) throw new InvalidOperationException("Не удалось начать ожидание игрока.");
                return Task.CompletedTask;
            }
            ready = new TaskCompletionSource<bool>();
            connection = driver.Connect();
            return ready.Task;
        }
        public Task StopAsync() { Close("Сетевая комната закрыта."); return Task.CompletedTask; }
        void IMatchPeer.Pump() { }
        public void Pump()
        {
            if (closed || !driver.IsCreated) return;
            driver.ScheduleUpdate().Complete();
            if (driver.GetRelayConnectionStatus() == RelayConnectionStatus.AllocationInvalid)
            { Close("Сервер подключения недоступен. Создайте новую комнату."); return; }
            if (host)
            {
                NetworkConnection accepted;
                while ((accepted = driver.Accept()).IsCreated)
                {
                    if (connection.IsCreated) driver.Disconnect(accepted);
                    else { connection = accepted; Connected(); }
                }
            }
            if (!connection.IsCreated) return;
            NetworkEvent.Type type;
            while ((type = driver.PopEventForConnection(connection, out var reader)) != NetworkEvent.Type.Empty)
            {
                if (type == NetworkEvent.Type.Connect) Connected();
                else if (type == NetworkEvent.Type.Disconnect)
                { Close("Соединение с соперником потеряно."); return; }
                else if (type == NetworkEvent.Type.Data)
                {
                    LastReceivedUtc = DateTime.UtcNow;
                    while (reader.GetBytesRead() < reader.Length && !closed) Consume(reader.ReadByte());
                }
            }
            if (!connected) return;
            for (int n = 0; n < 32 && outgoing.Count > 0; n++)
            {
                if (driver.BeginSend(pipeline, connection, out var writer) != 0) break;
                var frame = outgoing.Peek(); int count = Math.Min(1000, frame.Length - sent);
                for (int i = 0; i < count; i++) writer.WriteByte(frame[sent + i]);
                if (driver.EndSend(writer) < 0) break; // Retry the same bytes after acknowledgments arrive.
                sent += count;
                if (sent == frame.Length) { outgoing.Dequeue(); sent = 0; }
            }
        }
        private void Connected()
        {
            if (connected) return;
            connected = true; LastReceivedUtc = DateTime.UtcNow;
            match.Attach(this, host, size); ready?.TrySetResult(true);
        }
        private void Consume(byte value)
        {
            if (headerBytes < 4)
            {
                packetLength |= value << (headerBytes++ * 8);
                if (headerBytes == 4)
                {
                    if (packetLength < 5 || packetLength > MatchProtocol.MaxPacketBytes)
                    { Close("Получены несовместимые данные игры."); return; }
                    assembling = new byte[packetLength]; received = 0;
                }
                return;
            }
            assembling[received++] = value;
            if (received != packetLength) return;
            if (incoming.Count >= 128) { Close("Слишком много сетевых сообщений."); return; }
            incoming.Enqueue(assembling); assembling = null; packetLength = headerBytes = received = 0;
        }
        public bool TryReceive(out byte[] packet)
        { if (incoming.Count > 0) { packet = incoming.Dequeue(); return true; } packet = null; return false; }
        public void Send(MatchPacket packet)
        {
            if (closed) return;
            if (outgoing.Count >= 64) { Close("Слишком много ожидающих сообщений."); return; }
            var payload = MatchProtocol.Encode(packet); var frame = new byte[payload.Length + 4];
            for (int i = 0; i < 4; i++) frame[i] = (byte)(payload.Length >> (i * 8));
            Buffer.BlockCopy(payload, 0, frame, 4, payload.Length); outgoing.Enqueue(frame);
        }
        public void Close(string reason)
        {
            if (closed) return;
            closed = true; CloseReason = reason;
            ready?.TrySetException(new InvalidOperationException(reason));
            if (driver.IsCreated)
            {
                if (connection.IsCreated) { driver.Disconnect(connection); driver.ScheduleUpdate().Complete(); }
                driver.Dispose();
            }
            outgoing.Clear(); incoming.Clear(); assembling = null;
        }
        public void Dispose() { Close("Соперник вышел из игры."); }
    }
}

