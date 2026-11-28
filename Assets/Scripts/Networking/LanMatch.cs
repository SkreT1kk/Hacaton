using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Hacaton.Core;

namespace Hacaton.Networking
{
    // One authority per match. Call Pump from the application's main loop.
    // TCP readers only enqueue packets; all game mutations happen in Pump/Submit.
    public sealed class LanMatch : IDisposable
    {
        public const int DefaultPort = 47771;
        private TcpListener listener;
        private IMatchPeer peer;
        private LanDiscovery advertisement;
        private readonly ConcurrentQueue<TcpClient> accepted = new ConcurrentQueue<TcpClient>();
        private volatile bool disposed;
        private bool reportedDisconnect;
        private int size;
        private long nextRequest, awaitingRequest, lastGuestRequest;
        private DateTime nextPing, connectionStarted;
        public bool IsHost { get; private set; }
        public bool IsReady { get; private set; }
        public bool IsLost { get; private set; }
        public bool IsWaitingReply { get { return awaitingRequest != 0; } }
        public int Port { get; private set; }
        public PointColor LocalColor { get; private set; }
        public GameSession Game { get; private set; }
        public long Revision { get; private set; }
        public string Notice { get; private set; } = "";
        public string Id { get; private set; }
        public MatchAction LastAction { get; private set; }
        public PointColor LastActor { get; private set; }
        public event Action Changed;
        public int TurnSeconds { get; set; }
        public bool WithTreasures { get; set; }
        public string LocalName="Игрок",RemoteName="Соперник";
        public string BlackName=>LocalColor==PointColor.Black?LocalName:RemoteName;
        public string RedName=>LocalColor==PointColor.Red?LocalName:RemoteName;
        private DateTime turnDeadline;
        private double remoteRemaining;
        private DateTime clockReceived;
        public double Remaining => TurnSeconds==0?0:IsHost?Math.Max(0,(turnDeadline-DateTime.UtcNow).TotalSeconds):Math.Max(0,remoteRemaining-(DateTime.UtcNow-clockReceived).TotalSeconds);

        public void Host(int boardSize, int port = DefaultPort)
        {
            if (listener != null || peer != null || disposed) throw new InvalidOperationException("Create a new match instance.");
            if (boardSize < 4 || boardSize > 20) throw new ArgumentOutOfRangeException(nameof(boardSize));
            size = boardSize; IsHost = true; Id = Guid.NewGuid().ToString("N");
            listener = new TcpListener(IPAddress.Any, port);
            try { listener.Start(4); }
            catch (SocketException) when (port == DefaultPort)
            { listener = new TcpListener(IPAddress.Any, 0); listener.Start(4); }
            Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            try { advertisement = new LanDiscovery(Port, size, Id, Environment.MachineName); }
            catch (SocketException) { /* Direct IP connection remains available. */ }
            Notice = "Ожидаем второго игрока…";
            Task.Run(AcceptLoop); Changed?.Invoke();
        }
        private async Task AcceptLoop()
        {
            while (!disposed)
            {
                try
                {
                    var client = await listener.AcceptTcpClientAsync();
                    if (accepted.Count >= 4) client.Close(); else accepted.Enqueue(client);
                }
                catch (Exception) { break; }
            }
        }
        public async Task JoinAsync(string host, int port)
        {
            if (disposed || peer != null || listener != null) throw new InvalidOperationException("Create a new match instance.");
            if (port < 1 || port > 65535) throw new ArgumentOutOfRangeException(nameof(port));
            var client = new TcpClient(AddressFamily.InterNetwork);
            try
            {
                var connect = client.ConnectAsync(host, port);
                if (await Task.WhenAny(connect, Task.Delay(5000)) != connect) throw new TimeoutException("Создатель игры не ответил. Проверьте IP и порт.");
                await connect;
                if (disposed) { client.Close(); return; }
                peer = new TcpPeer(client); connectionStarted = DateTime.UtcNow; Port = port;
                peer.Send(new MatchPacket { Kind = PacketKind.Hello,PlayerName=LocalName });
                Notice = "Подключаемся к игре…"; Changed?.Invoke();
            }
            catch { client.Close(); throw; }
        }
        public void Attach(IMatchPeer transport, bool host, int boardSize = 10)
        {
            if (disposed || peer != null || listener != null) throw new InvalidOperationException("Create a new match instance.");
            if (boardSize < 4 || boardSize > 20) throw new ArgumentOutOfRangeException(nameof(boardSize));
            peer = transport ?? throw new ArgumentNullException(nameof(transport));
            IsHost = host; size = boardSize; Id = Guid.NewGuid().ToString("N");
            connectionStarted = DateTime.UtcNow;
            Notice = host ? "Ожидаем второго игрока…" : "Подключаемся к игре…";
            if (!host) peer.Send(new MatchPacket { Kind = PacketKind.Hello,PlayerName=LocalName });
            Changed?.Invoke();
        }
        public void Pump()
        {
            if (disposed) return;
            if(IsHost&&IsReady&&TurnSeconds>0&&!Game.IsFinished&&Game.FinishOfferedBy==PointColor.None&&DateTime.UtcNow>=turnDeadline)
            {Game.ExpireTurn();Revision++;turnDeadline=DateTime.UtcNow.AddSeconds(TurnSeconds);LastActor=PointColor.None;SendState(0,true,Game.Message);Changed?.Invoke();}
            TcpClient client;
            while (accepted.TryDequeue(out client))
            {
                if (peer != null && (IsReady || peer.IsOpen)) { client.Close(); continue; }
                peer?.Dispose(); peer = new TcpPeer(client); connectionStarted = DateTime.UtcNow;
            }
            if (peer == null) return;
            peer.Pump();
            byte[] bytes;
            while (peer.TryReceive(out bytes))
            {
                try { Receive(MatchProtocol.Decode(bytes)); }
                catch (Exception) { peer.Close("Получены несовместимые данные игры."); break; }
            }
            if (!peer.IsOpen || (DateTime.UtcNow - peer.LastReceivedUtc).TotalSeconds > 12)
            {
                if (IsHost && !IsReady && !IsLost)
                { peer.Dispose(); peer = null; Notice = "Ожидаем второго игрока…"; Changed?.Invoke(); return; }
                Lose(peer.IsOpen ? "Соперник перестал отвечать." : peer.CloseReason); return;
            }
            if (!IsReady && (DateTime.UtcNow - connectionStarted).TotalSeconds > 6)
            { peer.Close("Не удалось согласовать подключение."); return; }
            if (DateTime.UtcNow >= nextPing)
            { nextPing = DateTime.UtcNow.AddSeconds(2); peer.Send(new MatchPacket { Kind = PacketKind.Ping }); }
        }
        private void Receive(MatchPacket packet)
        {
            if (packet.Kind == PacketKind.Ping) { peer.Send(new MatchPacket { Kind = PacketKind.Pong }); return; }
            if (packet.Kind == PacketKind.Pong) return;
            if (IsHost)
            {
                if (packet.Kind == PacketKind.Hello && !IsReady)
                {
                    RemoteName=string.IsNullOrWhiteSpace(packet.PlayerName)?"Соперник":packet.PlayerName.Substring(0,Math.Min(32,packet.PlayerName.Length));
                    var random = new byte[1]; using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(random);
                    LocalColor = (random[0] & 1) == 0 ? PointColor.Black : PointColor.Red;
                    Game = new GameSession(size, PointColor.Black); IsReady = true;
                    if(WithTreasures){var rng=new Random();int count=Math.Max(1,size*size/12);while(Game.Board.Treasures.Count<count)Game.Board.Treasures.Add(new GridPoint(rng.Next(size),rng.Next(size)));}
                    turnDeadline=DateTime.UtcNow.AddSeconds(TurnSeconds);
                    if (advertisement != null) advertisement.Advertising = false;
                    Notice = Game.Message; SendState(0, true, Notice); Changed?.Invoke(); return;
                }
                if (packet.Kind != PacketKind.Action || !IsReady) { peer.Close("Неверная последовательность сообщений."); return; }
                if (packet.RequestId <= lastGuestRequest) { SendState(packet.RequestId, false, "Это действие уже обработано."); return; }
                lastGuestRequest = packet.RequestId;
                bool applied = ApplyAction(GameSession.Opponent(LocalColor), packet.Action, packet.Revision, out string message);
                if (applied) { Notice = Game.Message; Changed?.Invoke(); }
                SendState(packet.RequestId, applied, message);
            }
            else
            {
                if (packet.Kind != PacketKind.State) { peer.Close("Неверная последовательность сообщений."); return; }
                if (packet.Revision < Revision) return;
                bool first = Game == null;
                if (first) Game = new GameSession(packet.Snapshot.Board.Size);
                Game.ApplySnapshot(packet.Snapshot); Revision = packet.Revision; LocalColor = packet.Color;
                RemoteName=LocalColor==PointColor.Black?packet.RedName:packet.BlackName;
                TurnSeconds=packet.TurnSeconds;remoteRemaining=packet.Remaining;clockReceived=DateTime.UtcNow;
                LastAction = packet.Action; LastActor = packet.LastActor;
                IsReady = true; Notice = packet.Notice;
                if (packet.RequestId >= awaitingRequest && packet.RequestId > 0) awaitingRequest = 0;
                Changed?.Invoke();
            }
        }
        public bool Submit(MatchAction action)
        {
            if (!IsReady || IsLost || disposed || peer == null || !peer.IsOpen || IsWaitingReply) return false;
            if (IsHost)
            {
                bool applied = ApplyAction(LocalColor, action, Revision, out string message);
                Notice = message; SendState(0, applied, applied ? Game.Message : "Ход соперника."); Changed?.Invoke(); return applied;
            }
            awaitingRequest = ++nextRequest;
            peer.Send(new MatchPacket { Kind = PacketKind.Action, Revision = Revision, RequestId = awaitingRequest, Action = action });
            Changed?.Invoke(); return true;
        }
        private bool ApplyAction(PointColor actor, MatchAction action, long expectedRevision, out string message)
        {
            message = "";
            if (expectedRevision != Revision) { message = "Поле обновилось. Повторите действие."; return false; }
            if (Game.IsFinished) { message = "Игра уже завершена."; return false; }
            bool turnAction = action.Kind == MatchActionKind.Click || action.Kind == MatchActionKind.EndTurn || action.Kind == MatchActionKind.CancelTurn;
            if (turnAction && (actor != Game.CurrentPlayer || Game.FinishOfferedBy != PointColor.None))
            { message = "Сейчас нельзя выполнить этот ход."; return false; }
            bool success;
            int previousTurn=Game.CompletedTurns;
            switch (action.Kind)
            {
                case MatchActionKind.Click: success = Game.Click(new GridPoint(action.X, action.Y)); break;
                case MatchActionKind.EndTurn: success = Game.EndTurn(); break;
                case MatchActionKind.CancelTurn: success = Game.CancelTurn(); break;
                case MatchActionKind.OfferFinish: success = Game.OfferFinish(actor); break;
                case MatchActionKind.RespondFinish: success = Game.RespondToFinish(actor, action.Accept); break;
                default: success = false; break;
            }
            message = Game.Message;
            if(success&&Game.CompletedTurns!=previousTurn)turnDeadline=DateTime.UtcNow.AddSeconds(TurnSeconds);
            if (success) { Revision++; LastAction = action; LastActor = actor; }
            return success;
        }
        private void SendState(long requestId, bool acceptedAction, string notice)
        {
            peer.Send(new MatchPacket { Kind = PacketKind.State, Revision = Revision, RequestId = requestId,
                TurnSeconds=TurnSeconds,Remaining=Remaining,
                BlackName=BlackName,RedName=RedName,
                Color = GameSession.Opponent(LocalColor), Accepted = acceptedAction, Notice = notice,
                Action = LastAction, LastActor = LastActor, Snapshot = Game.ExportSnapshot() });
        }
        private void Lose(string reason)
        {
            if (reportedDisconnect) return;
            reportedDisconnect = true; IsLost = true; IsReady = false; awaitingRequest = 0;
            Notice = reason + " Дальнейшие ходы остановлены."; peer?.Dispose();
            if (advertisement != null) advertisement.Advertising = false;
            Changed?.Invoke();
        }
        public static string[] LocalAddresses(int port)
        {
            try
            {
                var addresses = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up)
                    .SelectMany(n => n.GetIPProperties().UnicastAddresses).Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address))
                    .Select(a => a.Address + ":" + port).Distinct().Take(4).ToArray();
                return addresses.Length == 0 ? new[] { "127.0.0.1:" + port } : addresses;
            }
            catch { return new[] { "127.0.0.1:" + port }; }
        }
        public void Dispose()
        {
            disposed = true; IsReady = false; peer?.Dispose(); advertisement?.Dispose(); listener?.Stop();
            while (accepted.TryDequeue(out var client)) client.Close();
        }
    }
}
