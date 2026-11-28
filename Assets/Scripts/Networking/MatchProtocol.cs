using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Hacaton.Core;

namespace Hacaton.Networking
{
    public enum MatchActionKind : byte { Click, EndTurn, CancelTurn, OfferFinish, RespondFinish }
    public struct MatchAction
    {
        public MatchActionKind Kind;
        public int X, Y;
        public bool Accept;
        public MatchAction(MatchActionKind kind, int x = 0, int y = 0, bool accept = false)
        { Kind = kind; X = x; Y = y; Accept = accept; }
    }

    public enum PacketKind : byte { Hello = 1, State, Action, Ping, Pong }
    public sealed class MatchPacket
    {
        public PacketKind Kind;
        public long Revision, RequestId;
        public PointColor Color, LastActor;
        public bool Accepted;
        public string Notice = "";
        public MatchAction Action;
        public GameSnapshot Snapshot;
        public int TurnSeconds;
        public double Remaining;
        public string PlayerName="",BlackName="",RedName="";
    }

    public static class MatchProtocol
    {
        public const int MaxPacketBytes = 1024 * 1024;
        private const int Magic = 0x33445448; // HTD1, little endian
        public static byte[] Encode(MatchPacket packet)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                writer.Write(Magic); writer.Write((byte)packet.Kind);
                writer.Write(packet.PlayerName??"");writer.Write(packet.BlackName??"");writer.Write(packet.RedName??"");
                if (packet.Kind == PacketKind.Action)
                {
                    writer.Write(packet.Revision); writer.Write(packet.RequestId); WriteAction(writer, packet.Action);
                }
                if (packet.Kind == PacketKind.State)
                {
                    writer.Write(packet.TurnSeconds);writer.Write(packet.Remaining);
                    writer.Write(packet.Revision); writer.Write(packet.RequestId); writer.Write((byte)packet.Color);
                    writer.Write(packet.Accepted); writer.Write(packet.Notice ?? "");
                    writer.Write((byte)packet.LastActor); WriteAction(writer, packet.Action); WriteSnapshot(writer, packet.Snapshot);
                }
                if (stream.Length > MaxPacketBytes) throw new InvalidDataException("Packet too large.");
                return stream.ToArray();
            }
        }
        public static MatchPacket Decode(byte[] bytes)
        {
            if (bytes == null || bytes.Length > MaxPacketBytes) throw new InvalidDataException("Invalid packet length.");
            using (var stream = new MemoryStream(bytes, false))
            using (var reader = new BinaryReader(stream, Encoding.UTF8))
            {
                if (reader.ReadInt32() != Magic) throw new InvalidDataException("Incompatible game protocol.");
                var packet = new MatchPacket { Kind = (PacketKind)reader.ReadByte() };
                packet.PlayerName=ReadText(reader);packet.BlackName=ReadText(reader);packet.RedName=ReadText(reader);
                if (packet.Kind < PacketKind.Hello || packet.Kind > PacketKind.Pong) throw new InvalidDataException("Unknown packet.");
                if (packet.Kind == PacketKind.Action)
                { packet.Revision = reader.ReadInt64(); packet.RequestId = reader.ReadInt64(); packet.Action = ReadAction(reader); }
                if (packet.Kind == PacketKind.State)
                {
                    packet.TurnSeconds=Count(reader,0,3600);packet.Remaining=reader.ReadDouble();if(double.IsNaN(packet.Remaining)||double.IsInfinity(packet.Remaining)||packet.Remaining<0||packet.Remaining>3600)throw new InvalidDataException("Invalid timer.");
                    packet.Revision = reader.ReadInt64(); packet.RequestId = reader.ReadInt64(); packet.Color = ReadColor(reader, false);
                    packet.Accepted = reader.ReadBoolean(); packet.Notice = ReadText(reader);
                    packet.LastActor = ReadColor(reader, true); packet.Action = ReadAction(reader); packet.Snapshot = ReadSnapshot(reader);
                }
                if (stream.Position != stream.Length) throw new InvalidDataException("Unexpected trailing packet data.");
                return packet;
            }
        }
        private static void WriteAction(BinaryWriter w, MatchAction action)
        { w.Write((byte)action.Kind); w.Write(action.X); w.Write(action.Y); w.Write(action.Accept); }
        private static MatchAction ReadAction(BinaryReader r)
        {
            var kind = (MatchActionKind)r.ReadByte();
            if (kind > MatchActionKind.RespondFinish) throw new InvalidDataException("Unknown action.");
            return new MatchAction(kind, r.ReadInt32(), r.ReadInt32(), r.ReadBoolean());
        }
        private static void WriteSnapshot(BinaryWriter w, GameSnapshot s)
        {
            WriteBoard(w, s.Board); w.Write(s.TurnStart != null); if (s.TurnStart != null) WriteBoard(w, s.TurnStart);
            w.Write(s.PlacedPoint); w.Write(s.Path.Count); foreach (var p in s.Path) { w.Write(p.X); w.Write(p.Y); }
            w.Write((byte)s.CurrentPlayer); w.Write((byte)s.FinishOfferedBy); w.Write(s.IsFinished);
            w.Write(s.CompletedTurns); w.Write(s.Message ?? ""); w.Write(s.IsBonusTurn);
        }
        private static GameSnapshot ReadSnapshot(BinaryReader r)
        {
            var board = ReadBoard(r); var start = r.ReadBoolean() ? ReadBoard(r) : null;
            if (start != null && start.Size != board.Size) throw new InvalidDataException("Mismatched board sizes.");
            bool placed = r.ReadBoolean(); int count = Count(r, 0, (board.Size + 1) * (board.Size + 1));
            var path = new GridPoint[count]; var seen = new HashSet<GridPoint>();
            for (int i = 0; i < count; i++)
            {
                path[i] = ReadPoint(r, board.Size);
                if (!seen.Add(path[i])) throw new InvalidDataException("Repeated path point.");
            }
            var player = ReadColor(r, false); var offer = ReadColor(r, true); bool finished = r.ReadBoolean();
            int turns = Count(r, 0, int.MaxValue); string message = ReadText(r);
            bool bonus=r.ReadBoolean();
            return new GameSnapshot(board, start, placed, path, player, offer, finished, turns, message, bonus);
        }
        private static void WriteBoard(BinaryWriter w, BoardState board)
        {
            w.Write(board.Size);
            w.Write(board.Treasures.Count);foreach(var cell in board.Treasures){w.Write(cell.X);w.Write(cell.Y);}
            for (int y = 0; y <= board.Size; y++) for (int x = 0; x <= board.Size; x++) w.Write((byte)board.GetPoint(new GridPoint(x, y)));
            w.Write(board.Territories.Count);
            foreach (var territory in board.Territories)
            {
                w.Write((byte)territory.Color); w.Write(territory.Boundary.Count);
                foreach (var p in territory.Boundary) { w.Write(p.X); w.Write(p.Y); }
            }
        }
        private static BoardState ReadBoard(BinaryReader r)
        {
            int size = Count(r, 4, 20); var board = new BoardState(size);
            int treasureCount=Count(r,0,size*size);for(int i=0;i<treasureCount;i++)board.Treasures.Add(new GridPoint(Count(r,0,size-1),Count(r,0,size-1)));
            for (int y = 0; y <= size; y++) for (int x = 0; x <= size; x++) board.SetPoint(new GridPoint(x, y), ReadColor(r, true));
            int territories = Count(r, 0, 1600), total = 0;
            for (int i = 0; i < territories; i++)
            {
                var owner = ReadColor(r, false); int count = Count(r, 3, (size + 1) * (size + 1));
                total += count; if (total > 10000) throw new InvalidDataException("Too many boundary points.");
                var boundary = new GridPoint[count];
                for (int j = 0; j < count; j++) boundary[j] = ReadPoint(r, size);
                board.AddTerritory(new Territory(owner, boundary));
            }
            return board;
        }
        private static PointColor ReadColor(BinaryReader r, bool allowNone)
        {
            int color = r.ReadByte();
            if (color > 2 || (!allowNone && color == 0)) throw new InvalidDataException("Unknown color.");
            return (PointColor)color;
        }
        private static GridPoint ReadPoint(BinaryReader r, int size)
        { return new GridPoint(Count(r, 0, size), Count(r, 0, size)); }
        private static int Count(BinaryReader r, int min, int max)
        { int value = r.ReadInt32(); if (value < min || value > max) throw new InvalidDataException("Value outside game limits."); return value; }
        private static string ReadText(BinaryReader r)
        { var text = r.ReadString(); if (text.Length > 2048) throw new InvalidDataException("Text too long."); return text; }
    }
}


