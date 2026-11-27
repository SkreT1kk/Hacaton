using Hacaton.Core;
using NUnit.Framework;

namespace Hacaton.Tests
{
    public class GameSessionTests
    {
        private static GridPoint P(int x, int y) { return new GridPoint(x, y); }

        [Test] public void NewPointAndSecondClickPassTurn()
        {
            var game = new GameSession(4);
            Assert.IsTrue(game.Click(P(1, 1)));
            Assert.AreEqual(PointColor.Black, game.Board.GetPoint(P(1, 1)));
            Assert.AreEqual(PointColor.Black, game.CurrentPlayer);
            Assert.IsTrue(game.Click(P(1, 1)));
            Assert.AreEqual(PointColor.Red, game.CurrentPlayer);
            Assert.AreEqual(1, game.CompletedTurns);
        }

        [Test] public void CancelRemovesOnlyUncommittedPoint()
        {
            var game = new GameSession(4);
            game.Click(P(1, 1)); game.EndTurn();
            game.Click(P(2, 2)); game.CancelTurn();
            Assert.AreEqual(PointColor.Black, game.Board.GetPoint(P(1, 1)));
            Assert.AreEqual(PointColor.None, game.Board.GetPoint(P(2, 2)));
            Assert.AreEqual(PointColor.Red, game.CurrentPlayer);
            Assert.IsEmpty(game.Path);
        }

        [Test] public void CannotPlaceTwoPointsInOneTurn()
        {
            var game = new GameSession(4);
            game.Click(P(1, 1));
            Assert.IsFalse(game.Click(P(2, 2)));
            Assert.AreEqual(PointColor.None, game.Board.GetPoint(P(2, 2)));
        }

        [Test] public void CaptureFromExistingPointsGrantsExtraTurn()
        {
            var board = new BoardState(4);
            board.SetPoint(P(0, 0), PointColor.Black);
            board.SetPoint(P(1, 0), PointColor.Black);
            board.SetPoint(P(1, 1), PointColor.Black);
            var game = new GameSession(board);
            game.Click(P(0, 0)); game.Click(P(1, 0)); game.Click(P(1, 1));
            Assert.IsTrue(game.Click(P(0, 0)));
            Assert.AreEqual(0.5, game.BlackArea);
            Assert.AreEqual(PointColor.Black, game.CurrentPlayer);
            Assert.AreEqual(1, game.Board.Territories.Count);
        }

        [Test] public void OldPointAloneCannotBeUsedToPass()
        {
            var board = new BoardState(4);
            board.SetPoint(P(0, 0), PointColor.Black);
            var game = new GameSession(board);
            game.Click(P(0, 0));
            Assert.IsFalse(game.EndTurn());
            Assert.IsFalse(game.Click(P(0, 0)));
            Assert.AreEqual(0, game.CompletedTurns);
        }

        [Test] public void FinishRequiresOpponentsConsentAndRollsBackPendingTurn()
        {
            var game = new GameSession(4);
            game.Click(P(1, 1));
            Assert.IsTrue(game.OfferFinish(PointColor.Black));
            Assert.IsFalse(game.RespondToFinish(PointColor.Black, true));
            Assert.IsFalse(game.Click(P(1, 1)));
            Assert.IsTrue(game.RespondToFinish(PointColor.Red, true));
            Assert.IsTrue(game.IsFinished);
            Assert.AreEqual(PointColor.None, game.Board.GetPoint(P(1, 1)));
            Assert.AreEqual(PointColor.None, game.Winner);
        }

        [Test] public void RefusingFinishPreservesPendingTurn()
        {
            var game = new GameSession(4);
            game.Click(P(1, 1)); game.OfferFinish(PointColor.Black);
            Assert.IsTrue(game.RespondToFinish(PointColor.Red, false));
            Assert.IsFalse(game.IsFinished);
            Assert.IsTrue(game.EndTurn());
        }

        [Test] public void FullBoardCanStillHaveLegalWall()
        {
            var board = new BoardState(1);
            for (int y = 0; y <= 1; y++) for (int x = 0; x <= 1; x++) board.SetPoint(P(x, y), PointColor.Black);
            Assert.IsTrue(new GameSession(board).HasAnyLegalMove());
        }

        [Test] public void FullyClaimedBoardHasNoLegalMove()
        {
            var board = new BoardState(1);
            for (int y = 0; y <= 1; y++) for (int x = 0; x <= 1; x++) board.SetPoint(P(x, y), PointColor.Black);
            board.AddTerritory(new Territory(PointColor.Black, new[] { P(0, 0), P(1, 0), P(1, 1), P(0, 1) }));
            Assert.IsFalse(new GameSession(board).HasAnyLegalMove());
        }

        [Test] public void ActivePlayerWithoutAnyMoveCannotUseOpponentsWall()
        {
            var board = new BoardState(1);
            for (int y = 0; y <= 1; y++) for (int x = 0; x <= 1; x++) board.SetPoint(P(x, y), PointColor.Black);
            Assert.IsFalse(new GameSession(board, PointColor.Red).HasAnyLegalMove());
        }

        [Test] public void CaptureRecolorsEnemyPointsAndRemovesInnerWalls()
        {
            var board = new BoardState(4);
            var outer = new[] { P(0, 0), P(1, 0), P(2, 0), P(3, 0), P(3, 1), P(3, 2), P(3, 3), P(2, 3), P(1, 3), P(0, 3), P(0, 2), P(0, 1) };
            foreach (var p in outer) board.SetPoint(p, PointColor.Black);
            var inner = new[] { P(1, 1), P(2, 1), P(2, 2), P(1, 2) };
            foreach (var p in inner) board.SetPoint(p, PointColor.Red);
            board.AddTerritory(new Territory(PointColor.Red, inner));
            var game = new GameSession(board);
            foreach (var p in outer) Assert.IsTrue(game.Click(p));
            Assert.IsTrue(game.Click(outer[0]));
            Assert.AreEqual(1, game.Board.Territories.Count);
            Assert.AreEqual(9, game.BlackArea);
            Assert.AreEqual(0, game.RedArea);
            Assert.AreEqual(PointColor.Black, game.Board.GetPoint(P(1, 1)));
            Assert.IsFalse(game.Click(P(1, 1)));
            Assert.IsFalse(game.Click(P(2, 2)));
        }
    }
}
