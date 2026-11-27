using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Hacaton.Networking
{
    public sealed class DiscoveredGame
    {
        public string Id, Name, Address;
        public int Port, Size;
        public DateTime SeenUtc;
        public string Endpoint { get { return Address + ":" + Port; } }
    }

    public sealed class LanDiscovery : IDisposable
    {
        public const int DefaultPort = 47772;
        private const string Magic = "HACATON-DOTS-LAN-1";
        private readonly UdpClient socket;
        private readonly bool responder;
        private readonly int searchPort, gamePort, size;
        private readonly string id, name;
        private readonly ConcurrentQueue<DiscoveredGame> received = new ConcurrentQueue<DiscoveredGame>();
        private readonly Dictionary<string, DiscoveredGame> games = new Dictionary<string, DiscoveredGame>();
        private volatile bool disposed;
        private DateTime nextSearch;
        public volatile bool Advertising = true;
        public int BoundPort { get { return ((IPEndPoint)socket.Client.LocalEndPoint).Port; } }
        public IReadOnlyList<DiscoveredGame> Games { get { return games.Values.OrderBy(g => g.Name).ThenBy(g => g.Endpoint).ToArray(); } }

        public LanDiscovery(int gamePort, int size, string id, string name, int discoveryPort = DefaultPort)
        {
            responder = true; this.gamePort = gamePort; this.size = size; this.id = id; this.name = name;
            socket = new UdpClient(AddressFamily.InterNetwork);
            socket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            socket.Client.Bind(new IPEndPoint(IPAddress.Any, discoveryPort));
            Task.Run(ReceiveLoop);
        }
        public LanDiscovery(int searchPort = DefaultPort)
        {
            this.searchPort = searchPort; socket = new UdpClient(0); socket.EnableBroadcast = true;
            Task.Run(ReceiveLoop);
        }
        public void SearchNow()
        {
            if (disposed || responder) return;
            byte[] query;
            using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream, Encoding.UTF8))
            { writer.Write(Magic); writer.Write(false); query = stream.ToArray(); }
            // Loopback covers two instances on one computer; broadcast covers LAN.
            foreach (var address in new[] { IPAddress.Loopback, IPAddress.Broadcast })
                try { socket.Send(query, query.Length, new IPEndPoint(address, searchPort)); }
                catch (SocketException) { }
                catch (ObjectDisposedException) { }
            nextSearch = DateTime.UtcNow.AddSeconds(1);
        }
        public void Pump()
        {
            if (disposed || responder) return;
            DiscoveredGame game;
            while (received.TryDequeue(out game))
            {
                DiscoveredGame existing;
                if(games.TryGetValue(game.Id,out existing)&&IPAddress.IsLoopback(IPAddress.Parse(existing.Address))&&!IPAddress.IsLoopback(IPAddress.Parse(game.Address)))
                    existing.SeenUtc=game.SeenUtc;
                else games[game.Id]=game;
            }
            foreach (var key in games.Where(p => (DateTime.UtcNow - p.Value.SeenUtc).TotalSeconds > 4).Select(p => p.Key).ToArray()) games.Remove(key);
            if (DateTime.UtcNow >= nextSearch) SearchNow();
        }
        private async Task ReceiveLoop()
        {
            while (!disposed)
            {
                UdpReceiveResult result;
                try { result = await socket.ReceiveAsync(); }
                catch (Exception) { break; }
                if (result.Buffer.Length > 2048) continue;
                try
                {
                    using (var stream = new MemoryStream(result.Buffer)) using (var reader = new BinaryReader(stream, Encoding.UTF8))
                    {
                        if (reader.ReadString() != Magic) continue;
                        bool advertisement = reader.ReadBoolean();
                        if (responder && !advertisement && Advertising)
                        {
                            byte[] bytes;
                            using (var reply = new MemoryStream()) using (var writer = new BinaryWriter(reply, Encoding.UTF8))
                            { writer.Write(Magic); writer.Write(true); writer.Write(id); writer.Write(name); writer.Write(gamePort); writer.Write(size); bytes = reply.ToArray(); }
                            await socket.SendAsync(bytes, bytes.Length, result.RemoteEndPoint);
                        }
                        else if (!responder && advertisement)
                        {
                            var game = new DiscoveredGame { Id = reader.ReadString(), Name = reader.ReadString(), Port = reader.ReadInt32(), Size = reader.ReadInt32(), Address = result.RemoteEndPoint.Address.ToString(), SeenUtc = DateTime.UtcNow };
                            if (game.Id.Length > 80 || game.Name.Length > 100 || game.Port < 1 || game.Port > 65535 || game.Size < 4 || game.Size > 20) continue;
                            if (received.Count < 128) received.Enqueue(game);
                        }
                    }
                }
                catch (Exception) { /* Ignore unrelated or malformed LAN datagrams. */ }
            }
        }
        public void Dispose() { disposed = true; socket.Close(); }
    }
}
