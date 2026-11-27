using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Hacaton.Core
{
    public static class ContestSolver
    {
        // Shared entry point for the console submission and automated tests.
        public static void Solve(TextReader input, TextWriter output)
        {
            if (input == null || output == null) throw new ArgumentNullException();
            var tokens = new TokenReader(input);
            int size = tokens.ReadInt();
            var board = new BoardState(size);
            for (int y = 0; y <= size; y++)
            {
                string row = tokens.Read();
                if (row.Length != size + 1) throw new FormatException("Incorrect board row width.");
                for (int x = 0; x <= size; x++)
                {
                    PointColor color;
                    switch (row[x])
                    {
                        case '.': color = PointColor.None; break;
                        case 'B': color = PointColor.Black; break;
                        case 'R': color = PointColor.Red; break;
                        default: throw new FormatException("Unknown point color.");
                    }
                    board.SetPoint(new GridPoint(x, y), color);
                }
            }
            int count = tokens.ReadInt();
            for (int i = 0; i < count; i++)
            {
                GridPoint[] boundary = ReadBoundary(tokens);
                board.AddTerritory(new Territory(board.GetPoint(boundary[0]), boundary));
            }
            BoundaryResult result = BoundaryValidator.Validate(board, ReadBoundary(tokens));
            output.WriteLine(result.Message);
            if (!result.IsValid) return;
            for (int i = 0; i < result.CapturedTerritoryNumbers.Count; i++)
            {
                if (i > 0) output.Write(' ');
                output.Write(result.CapturedTerritoryNumbers[i].ToString(CultureInfo.InvariantCulture));
            }
            output.WriteLine();
        }

        private static GridPoint[] ReadBoundary(TokenReader tokens)
        {
            int count = tokens.ReadInt();
            if (count < 3) throw new FormatException("Invalid boundary length.");
            var boundary = new GridPoint[count];
            for (int i = 0; i < count; i++) boundary[i] = new GridPoint(tokens.ReadInt(), tokens.ReadInt());
            return boundary;
        }

        private sealed class TokenReader
        {
            private readonly TextReader input;
            public TokenReader(TextReader input) { this.input = input; }
            public string Read()
            {
                int ch;
                do { ch = input.Read(); } while (ch >= 0 && char.IsWhiteSpace((char)ch));
                if (ch < 0) throw new EndOfStreamException("Unexpected end of contest input.");
                var token = new StringBuilder();
                do
                {
                    token.Append((char)ch);
                    ch = input.Read();
                } while (ch >= 0 && !char.IsWhiteSpace((char)ch));
                return token.ToString();
            }
            public int ReadInt() { return int.Parse(Read(), CultureInfo.InvariantCulture); }
        }
    }
}
