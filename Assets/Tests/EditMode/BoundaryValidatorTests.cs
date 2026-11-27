using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hacaton.Core;
using NUnit.Framework;

namespace Hacaton.Tests
{
    public class BoundaryValidatorTests
    {
        private static GridPoint P(int x, int y) { return new GridPoint(x, y); }
        private static GridPoint[] Square(int x, int y)
        {
            return new[] { P(x, y), P(x + 1, y), P(x + 1, y + 1), P(x, y + 1) };
        }

        private static GridPoint[] Rectangle(int x0, int y0, int x1, int y1)
        {
            var points = new List<GridPoint>();
            for (int x = x0; x < x1; x++) points.Add(P(x, y0));
            for (int y = y0; y < y1; y++) points.Add(P(x1, y));
            for (int x = x1; x > x0; x--) points.Add(P(x, y1));
            for (int y = y1; y > y0; y--) points.Add(P(x0, y));
            return points.ToArray();
        }

        private static BoardState FilledBoard(int size = 6)
        {
            var board = new BoardState(size);
            for (int y = 0; y <= size; y++)
                for (int x = 0; x <= size; x++) board.SetPoint(P(x, y), PointColor.Red);
            return board;
        }

        [Test] public void ValidTriangleIncludesClosingDiagonal()
        {
            Assert.AreEqual("OK", BoundaryValidator.Validate(FilledBoard(), new[] { P(0, 0), P(1, 0), P(1, 1) }).Message);
        }

        [Test] public void ClosingEdgeMustAlsoBeAdjacent()
        {
            Assert.AreEqual("Not neighbors", BoundaryValidator.Validate(FilledBoard(), new[] { P(0, 0), P(1, 0), P(2, 0) }).Message);
        }

        [Test] public void NeighborErrorTakesPriorityOverMissingPoint()
        {
            Assert.AreEqual("Not neighbors", BoundaryValidator.Validate(new BoardState(4), new[] { P(0, 0), P(2, 0), P(1, 1) }).Message);
        }

        [Test] public void MissingPointTakesPriorityOverMixedColors()
        {
            var board = FilledBoard();
            board.SetPoint(P(0, 0), PointColor.Black);
            board.SetPoint(P(1, 1), PointColor.None);
            Assert.AreEqual("No point", BoundaryValidator.Validate(board, Square(0, 0)).Message);
        }

        [Test] public void MixedColorsTakePriorityOverCrossing()
        {
            var board = FilledBoard();
            board.SetPoint(P(0, 0), PointColor.Black);
            Assert.AreEqual("Different colors", BoundaryValidator.Validate(board, new[] { P(0, 0), P(1, 1), P(0, 1), P(1, 0) }).Message);
        }

        [Test] public void DiagonalCrossingAtHalfCellIsRejected()
        {
            Assert.AreEqual("Self-intersection", BoundaryValidator.Validate(FilledBoard(), new[] { P(0, 0), P(1, 1), P(0, 1), P(1, 0) }).Message);
        }

        [Test] public void RepeatedVertexIsRejected()
        {
            Assert.AreEqual("Self-intersection", BoundaryValidator.Validate(FilledBoard(), new[] { P(1, 1), P(2, 1), P(2, 2), P(1, 1), P(0, 1), P(0, 2) }).Message);
        }

        [Test] public void RepeatedFirstVertexHasNeighborErrorPriority()
        {
            Assert.AreEqual("Not neighbors", BoundaryValidator.Validate(FilledBoard(), new[] { P(0, 0), P(1, 0), P(1, 1), P(0, 0) }).Message);
        }

        [TestCase(0, false)] [TestCase(1, false)] [TestCase(2, false)] [TestCase(3, false)]
        [TestCase(0, true)] [TestCase(1, true)] [TestCase(2, true)] [TestCase(3, true)]
        public void DuplicateIgnoresStartingVertexAndDirection(int start, bool reverse)
        {
            var board = FilledBoard();
            GridPoint[] square = Square(1, 1);
            board.AddTerritory(new Territory(PointColor.Red, square));
            var candidate = new GridPoint[4];
            for (int i = 0; i < 4; i++) candidate[i] = square[(start + (reverse ? -i : i) + 4) % 4];
            Assert.AreEqual("Duplicate", BoundaryValidator.Validate(board, candidate).Message);
        }

        [Test] public void FullyInsideSameColorIsRejected()
        {
            var board = FilledBoard();
            board.AddTerritory(new Territory(PointColor.Red, Rectangle(0, 0, 4, 4)));
            Assert.AreEqual("Inside", BoundaryValidator.Validate(board, Square(1, 1)).Message);
        }

        [Test] public void ChordWithAllVerticesOnOldBoundaryIsStillInside()
        {
            var board = FilledBoard();
            board.AddTerritory(new Territory(PointColor.Red, Square(0, 0)));
            Assert.AreEqual("Inside", BoundaryValidator.Validate(board, new[] { P(0, 0), P(1, 0), P(1, 1) }).Message);
        }

        [Test] public void NeighboringTerritoriesCanShareOneEdge()
        {
            var board = FilledBoard();
            board.AddTerritory(new Territory(PointColor.Red, Square(0, 0)));
            var result = BoundaryValidator.Validate(board, Square(1, 0));
            Assert.AreEqual("OK", result.Message);
            Assert.IsEmpty(result.CapturedTerritoryNumbers);
        }

        [Test] public void SingleVertexContactIsAllowed()
        {
            var board = FilledBoard();
            board.AddTerritory(new Territory(PointColor.Red, Square(0, 0)));
            Assert.AreEqual("OK", BoundaryValidator.Validate(board, Square(1, 1)).Message);
        }

        [Test] public void CapturesAreSortedAndIncludeOwnAndEnemyTerritories()
        {
            var board = FilledBoard();
            board.AddTerritory(new Territory(PointColor.Red, Square(1, 1)));
            board.AddTerritory(new Territory(PointColor.Red, Square(5, 5)));
            var enemy = Square(3, 3);
            foreach (GridPoint p in enemy) board.SetPoint(p, PointColor.Black);
            board.AddTerritory(new Territory(PointColor.Black, enemy));
            CollectionAssert.AreEqual(new[] { 1, 3 }, BoundaryValidator.Validate(board, Rectangle(0, 0, 5, 5)).CapturedTerritoryNumbers);
        }

        [Test] public void CapturedTriangleCanHaveEveryVertexOnNewBoundary()
        {
            var board = FilledBoard();
            board.AddTerritory(new Territory(PointColor.Red, new[] { P(0, 0), P(1, 0), P(1, 1) }));
            CollectionAssert.AreEqual(new[] { 1 }, BoundaryValidator.Validate(board, Square(0, 0)).CapturedTerritoryNumbers);
        }

        [Test] public void PartialOverlapWithEnemyTerritoryIsRejected()
        {
            var board = FilledBoard();
            var diamond = new[] { P(1, 0), P(2, 1), P(1, 2), P(0, 1) };
            foreach (GridPoint p in diamond) board.SetPoint(p, PointColor.Black);
            board.AddTerritory(new Territory(PointColor.Black, diamond));
            Assert.AreEqual("Inside", BoundaryValidator.Validate(board, new[] { P(2, 0), P(3, 1), P(2, 2), P(1, 1) }).Message);
        }

        [Test] public void DuplicatePriorityIsGlobalBeforeInside()
        {
            var board = FilledBoard();
            // Deliberately inconsistent existing data to exercise global validation order.
            board.AddTerritory(new Territory(PointColor.Red, Rectangle(0, 0, 4, 4)));
            board.AddTerritory(new Territory(PointColor.Red, Square(1, 1)));
            Assert.AreEqual("Duplicate", BoundaryValidator.Validate(board, Square(1, 1)).Message);
        }

        [TestCase(1)] [TestCase(20)]
        public void SupportsContestBoardSizeExtremes(int size)
        {
            Assert.AreEqual("OK", BoundaryValidator.Validate(FilledBoard(size), Square(size - 1, size - 1)).Message);
        }

        [Test] public void TriangleAreaKeepsHalfCell()
        {
            Assert.AreEqual(0.5, new Territory(PointColor.Red, new[] { P(0, 0), P(1, 0), P(1, 1) }).Area);
        }

        [TestCase(0, 0, PointLocation.Boundary)]
        [TestCase(4, 4, PointLocation.Inside)]
        [TestCase(9, 4, PointLocation.Outside)]
        [TestCase(8, 4, PointLocation.Boundary)]
        public void PointLocationIsExactAndIndependentOfWinding(int x4, int y4, PointLocation expected)
        {
            var rectangle = Rectangle(0, 0, 2, 2);
            Assert.AreEqual(expected, Geometry.LocateQuarter(x4, y4, rectangle));
            Array.Reverse(rectangle);
            Assert.AreEqual(expected, Geometry.LocateQuarter(x4, y4, rectangle));
        }

        [Test] public void ContestExampleMatchesExactly()
        {
            const string input = "4\n.RRBR\nRBBRR\nRBBR.\nRRRBB\n.BBB.\n3\n4\n1 1\n2 1\n2 2\n1 2\n3\n3 3\n3 4\n4 3\n3\n3 1\n3 2\n4 1\n9\n1 0\n2 0\n3 1\n4 1\n3 2\n2 3\n1 3\n0 2\n0 1\n";
            var output = new StringWriter { NewLine = "\n" };
            ContestSolver.Solve(new StringReader(input), output);
            Assert.AreEqual("OK\n1 3\n", output.ToString());
        }

        [Test] public void ParserAcceptsArbitraryWhitespaceAndPrintsEmptySecondLine()
        {
            var output = new StringWriter { NewLine = "\n" };
            ContestSolver.Solve(new StringReader("1\r\nRR\r\nRR\r\n0\r\n3  0 0\t1 0 1 1"), output);
            Assert.AreEqual("OK\n\n", output.ToString());
        }

        [Test] public void InvalidBoundaryProducesOnlyOneOutputLine()
        {
            var output = new StringWriter { NewLine = "\n" };
            ContestSolver.Solve(new StringReader("1 .. .. 0 3 0 0 1 0 1 1"), output);
            Assert.AreEqual("No point\n", output.ToString());
        }

        [Test] public void CloneDoesNotShareMutablePoints()
        {
            var board = FilledBoard();
            board.AddTerritory(new Territory(PointColor.Red, Square(0, 0)));
            var clone = board.Clone();
            clone.SetPoint(P(0, 0), PointColor.Black);
            clone.RemoveTerritoryAt(0);
            Assert.AreEqual(PointColor.Red, board.GetPoint(P(0, 0)));
            Assert.AreEqual(1, board.Territories.Count);
        }
    }
}
