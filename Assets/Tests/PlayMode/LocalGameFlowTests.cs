using System.Collections;
using System.Collections.Generic;
using Hacaton.Core;
using Hacaton.Presentation;
using Hacaton.Networking;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Hacaton.Tests
{
    public class LocalGameFlowTests
    {
        private LocalGameController game;

        [UnitySetUp]
        public IEnumerator LoadGame()
        {
            yield return SceneManager.LoadSceneAsync("TerritoryGame");
            yield return null;
            game = Object.FindAnyObjectByType<LocalGameController>();
            Assert.IsNotNull(game);
            Canvas.ForceUpdateCanvases();
        }

        private static void ClickButton(UnityEngine.UI.Button button)
        {
            Assert.IsTrue(button.IsInteractable(), button.name + " must be interactable.");
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current)
                { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
        }

        private void ClickPoint(int x, int y)
        {
            Vector2 position = RectTransformUtility.WorldToScreenPoint(null,
                game.BoardView.transform.TransformPoint(game.BoardView.LocalPosition(new GridPoint(x, y))));
            var data = new PointerEventData(EventSystem.current) { position = position, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Assert.IsNotEmpty(hits, "The board must receive a screen raycast.");
            Assert.AreEqual(game.BoardView.gameObject, hits[0].gameObject, "A decorative image must not intercept a board click.");
            ExecuteEvents.Execute(hits[0].gameObject, data, ExecuteEvents.pointerClickHandler);
        }

        [UnityTest]
        public IEnumerator ScreenClicksCaptureFinishAndRestartCleanly()
        {
            Assert.IsTrue(game.TitlePanel.activeSelf);
            Assert.IsFalse(game.TitlePanel.transform.Find("Edition").gameObject.activeSelf);
            Assert.IsFalse(game.TitlePanel.transform.Find("Description").gameObject.activeSelf);
            foreach(var button in game.TitlePanel.GetComponentInParent<Canvas>().GetComponentsInChildren<UnityEngine.UI.Button>())
                Assert.IsFalse(button.GetComponentInChildren<TMPro.TMP_Text>().isTextOverflowing, button.name+" label must fit.");
            game.SizeSlider.value = 4;
            ClickButton(game.StartButton);
            yield return null;
            Assert.AreEqual(4, game.Session.Board.Size);
            Assert.IsFalse(game.EndTurnButton.interactable);

            ClickPoint(0, 0); ClickButton(game.EndTurnButton);
            ClickPoint(4, 4); ClickButton(game.EndTurnButton);
            ClickPoint(1, 0); ClickButton(game.EndTurnButton);
            ClickPoint(4, 3); ClickButton(game.EndTurnButton);
            Vector3 scoreBaseline = game.BlackScore.transform.localScale;
            ClickPoint(1, 1); ClickPoint(1, 0); ClickPoint(0, 0); ClickPoint(1, 1);
            yield return null;
            Assert.AreEqual(0.5, game.Session.BlackArea);
            Assert.AreEqual("0,5", game.BlackScore.text);
            Assert.AreEqual(PointColor.Black, game.Session.CurrentPlayer);
            Assert.AreEqual(1, game.Session.Board.Territories.Count);
            Assert.IsFalse(game.EndTurnButton.interactable);
            Assert.IsNotNull(game.Feedback);
            Assert.IsTrue(game.Feedback.IsCaptureVisible);
            Assert.IsTrue(game.BoardView.IsAnimating);
            yield return new WaitForSecondsRealtime(0.12f);
            Assert.Greater(game.BlackScore.transform.localScale.x, scoreBaseline.x);
            yield return new WaitForSecondsRealtime(1.9f);
            Assert.IsFalse(game.BoardView.IsAnimating);
            Assert.IsFalse(game.Feedback.IsCaptureVisible);
            Assert.AreEqual(scoreBaseline, game.BlackScore.transform.localScale);

            ClickButton(game.FinishButton);
            Assert.IsTrue(game.IsModalOpen);
            Assert.IsFalse(game.BoardView.InputEnabled);
            ClickButton(game.ModalAcceptButton);
            Assert.IsTrue(game.Session.IsFinished);
            Assert.AreEqual("Чёрные победили", game.ModalTitle.text);
            ClickButton(game.ModalAcceptButton);
            yield return null;
            Assert.IsTrue(game.IsPlaying);
            Assert.IsFalse(game.IsModalOpen);
            Assert.AreEqual(4, game.Session.Board.Size);
            Assert.AreEqual(0, game.Session.CompletedTurns);
            Assert.AreEqual(0, game.Session.BlackArea);
            Assert.AreEqual(PointColor.None, game.Session.Board.GetPoint(new GridPoint(0, 0)));
        }

        [UnityTest]
        public IEnumerator CancelAndRefuseFinishPreserveCommittedBoard()
        {
            ClickButton(game.StartButton);
            yield return null;
            ClickPoint(2, 2);
            Assert.IsTrue(game.CancelButton.interactable);
            ClickButton(game.CancelButton);
            Assert.AreEqual(PointColor.None, game.Session.Board.GetPoint(new GridPoint(2, 2)));
            Assert.IsFalse(game.CancelButton.interactable);
            ClickPoint(3, 3);
            ClickButton(game.FinishButton);
            ClickButton(game.ModalRejectButton);
            Assert.IsFalse(game.IsModalOpen);
            Assert.IsTrue(game.BoardView.InputEnabled);
            Assert.IsTrue(game.EndTurnButton.interactable);
            ClickButton(game.EndTurnButton);
            Assert.AreEqual(PointColor.Red, game.Session.CurrentPlayer);
            Assert.AreEqual(PointColor.Black, game.Session.Board.GetPoint(new GridPoint(3, 3)));
        }

        [UnityTest]
        public IEnumerator RulesAndMenuDoNotSilentlyDiscardTheGame()
        {
            Assert.IsFalse(game.Feedback.Muted);
            ClickButton(game.SoundButton);
            Assert.IsTrue(game.Feedback.Muted);
            ClickButton(game.SoundButton);
            Assert.IsFalse(game.Feedback.Muted);
            ClickButton(game.RulesButton);
            Assert.AreEqual("Как играть", game.ModalTitle.text);
            ClickButton(game.ModalAcceptButton);
            Assert.IsTrue(game.TitlePanel.activeSelf);
            game.SizeSlider.value = 20;
            ClickButton(game.StartButton);
            yield return null;
            ClickPoint(20, 20);
            ClickButton(game.EndTurnButton);
            ClickButton(game.MenuButton);
            ClickButton(game.ModalRejectButton);
            Assert.IsTrue(game.IsPlaying);
            Assert.AreEqual(1, game.Session.CompletedTurns);
            ClickButton(game.MenuButton);
            ClickButton(game.ModalAcceptButton);
            Assert.IsTrue(game.TitlePanel.activeSelf);
            Assert.IsFalse(game.IsPlaying);
        }

        [UnityTest]
        public IEnumerator NetworkHostScreenConnectsLocksTurnAndFinishesWithRemoteConsent()
        {
            bool previousBackground=Application.runInBackground;
            ClickButton(game.Online.OpenButton);
            Assert.IsTrue(Application.runInBackground,"Network peers must keep processing when their window loses focus.");
            Assert.IsTrue(game.Online.Panel.activeSelf);
            game.Online.SizeSlider.value=4;
            ClickButton(game.Online.HostButton);
            Assert.IsTrue(game.Online.Panel.activeSelf,"Waiting host must remain on the connection screen.");
            Assert.IsNotNull(game.Online.Match);
            using(var remote=new LanMatch())
            {
                var connect=System.Threading.Tasks.Task.Run(()=>remote.JoinAsync("127.0.0.1",game.Online.Match.Port));
                float deadline=Time.realtimeSinceStartup+6;
                while((!remote.IsReady||!game.IsPlaying)&&Time.realtimeSinceStartup<deadline){remote.Pump();yield return null;}
                Assert.IsTrue(connect.IsCompletedSuccessfully);
                Assert.IsTrue(game.IsOnline);
                Assert.AreEqual(4,game.Session.Board.Size);
                Assert.IsFalse(game.Online.Panel.activeSelf);
                Assert.AreEqual(game.Online.Match.LocalColor==PointColor.Black,game.BoardView.InputEnabled);
                if(remote.LocalColor==PointColor.Black)
                {
                    remote.Submit(new MatchAction(MatchActionKind.Click,1,1));
                    deadline=Time.realtimeSinceStartup+4;
                    while((remote.IsWaitingReply||game.Session.Path.Count==0)&&Time.realtimeSinceStartup<deadline){remote.Pump();yield return null;}
                    Assert.AreEqual(PointColor.Black,game.Session.Board.GetPoint(new GridPoint(1,1)));
                }
                else
                {
                    ClickPoint(1,1);
                    deadline=Time.realtimeSinceStartup+4;
                    while(remote.Revision<1&&Time.realtimeSinceStartup<deadline){remote.Pump();yield return null;}
                    Assert.AreEqual(PointColor.Black,remote.Game.Board.GetPoint(new GridPoint(1,1)));
                }
                ClickButton(game.FinishButton);
                Assert.IsTrue(game.IsModalOpen);
                Assert.IsFalse(game.ModalAcceptButton.gameObject.activeSelf,"The proposer cannot accept their own offer.");
                deadline=Time.realtimeSinceStartup+4;
                while(remote.Game.FinishOfferedBy==PointColor.None&&Time.realtimeSinceStartup<deadline){remote.Pump();yield return null;}
                Assert.IsTrue(remote.Submit(new MatchAction(MatchActionKind.RespondFinish,accept:true)));
                deadline=Time.realtimeSinceStartup+4;
                while((!game.Session.IsFinished||remote.IsWaitingReply)&&Time.realtimeSinceStartup<deadline){remote.Pump();yield return null;}
                Assert.IsTrue(game.Session.IsFinished);
                Assert.AreEqual("Ничья",game.ModalTitle.text);
                remote.Dispose();yield return new WaitForSecondsRealtime(0.15f);
                Assert.AreEqual("Ничья",game.ModalTitle.text,"Leaving a finished game must preserve its result.");
                ClickButton(game.ModalAcceptButton);
                Assert.IsFalse(game.IsOnline);
                Assert.IsTrue(game.TitlePanel.activeSelf);
                Assert.AreEqual(previousBackground,Application.runInBackground);
            }
        }

        [UnityTest]
        public IEnumerator FailedNetworkJoinStaysOnScreenAndCanReturnToMenu()
        {
            ClickButton(game.Online.OpenButton);
            game.Online.AddressInput.text="127.0.0.1:1";
            ClickButton(game.Online.JoinButton);
            float deadline=Time.realtimeSinceStartup+7;
            while(game.Online.Match!=null&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.IsNull(game.Online.Match);
            Assert.IsTrue(game.Online.Panel.activeSelf);
            StringAssert.Contains("Не удалось подключиться",game.Online.Status.text);
            Assert.IsTrue(game.Online.JoinButton.interactable);
            ClickButton(game.Online.BackButton);
            Assert.IsFalse(game.Online.Panel.activeSelf);
            Assert.IsTrue(game.TitlePanel.activeSelf);
        }
    }
}
