using System.Globalization;
using Hacaton.Core;
using Hacaton.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hacaton.Presentation
{
    public sealed class LocalGameController : MonoBehaviour
    {
        public BoardGraphic BoardView;
        public GameObject TitlePanel, GamePanel, ModalPanel;
        public TMP_Text BlackScore, RedScore, TurnLabel, StatusLabel, BoardLabel, SizeLabel, ModalTitle, ModalBody, ModalAcceptLabel, ModalRejectLabel;
        public UnityEngine.UI.Image TurnDot, BlackMarker, RedMarker;
        public UnityEngine.UI.Slider SizeSlider;
        public UnityEngine.UI.Button StartButton, EndTurnButton, CancelButton, FinishButton, MenuButton, RulesButton, QuitButton, ModalAcceptButton, ModalRejectButton;
        public GameSession Session { get; private set; }
        public PaperFeedback Feedback;
        public UnityEngine.UI.Button SoundButton;
        public LanMenuController Online;
        public bool IsOnline { get { return Online && Online.Match != null; } }
        public bool IsPlaying { get; private set; }
        public bool IsModalOpen { get { return ModalPanel.activeSelf; } }
        private enum ModalKind { None, Finish, Menu, Rules, Result, NetworkWait, NetworkLost }
        private ModalKind modal;
        private int selectedSize = 10;

        private void Awake()
        {
            EndTurnButton.onClick.AddListener(EndTurn);
            CancelButton.onClick.AddListener(CancelTurn);
            FinishButton.onClick.AddListener(OfferFinish);
            MenuButton.onClick.AddListener(RequestMenu);
            RulesButton.onClick.AddListener(ShowRules);
            QuitButton.onClick.AddListener(Quit);
            ModalAcceptButton.onClick.AddListener(AcceptModal);
            ModalRejectButton.onClick.AddListener(RejectModal);
            SizeSlider.onValueChanged.AddListener(value => SetSize(Mathf.RoundToInt(value)));
            BoardView.PointClicked += ClickPoint;
            if (SoundButton) SoundButton.onClick.AddListener(() =>
            {
                if (!Feedback) return;
                Feedback.Muted = !Feedback.Muted;
                SoundButton.GetComponentInChildren<TMP_Text>().text = Feedback.Muted ? "Звук: выкл" : "Звук: вкл";
            });
            ShowTitle();
        }
        private void OnDestroy() { if (BoardView) BoardView.PointClicked -= ClickPoint; }
        private void Update()
        {
            if (Keyboard.current == null) return;
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (IsModalOpen && modal != ModalKind.Result) RejectModal();
                else if (IsPlaying && Session.HasPendingAction) CancelTurn();
                else if (IsPlaying) RequestMenu();
            }
            if (IsPlaying && !IsModalOpen && Keyboard.current.spaceKey.wasPressedThisFrame) EndTurn();
        }

        public void SetSize(int size)
        {
            selectedSize = Mathf.Clamp(size, 4, 20);
            SizeLabel.text = selectedSize + " × " + selectedSize;
        }
        public void StartLocalGame(int size)
        {
            if (IsOnline) Online.Disconnect();
            if (Feedback) Feedback.ResetFeedback();
            selectedSize = Mathf.Clamp(size, 4, 20);
            Session = new GameSession(selectedSize);
            IsPlaying = true;
            TitlePanel.SetActive(false); GamePanel.SetActive(true); CloseModal();
            BoardView.Bind(Session);
            Refresh();
        }
        public void ShowTitle()
        {
            if (IsOnline) Online.Disconnect();
            if (Feedback) Feedback.ResetFeedback();
            IsPlaying = false; Session = null;
            TitlePanel.SetActive(true); GamePanel.SetActive(false); CloseModal();
            SizeSlider.SetValueWithoutNotify(selectedSize); SetSize(selectedSize);
            BoardView.Bind(null); BoardView.InputEnabled = false;
        }
        public void ClickPoint(GridPoint point)
        {
            var archive=GetComponent<MatchArchive>();if(archive&&archive.Replaying)return;
            if (!IsPlaying || IsModalOpen || Session.IsFinished) return;
            if (IsOnline) { Online.Send(new MatchAction(MatchActionKind.Click,point.X,point.Y)); return; }
            PointColor actor = Session.CurrentPlayer;
            double before = actor == PointColor.Red ? Session.RedArea : Session.BlackArea;
            int oldPath = Session.Path.Count;
            bool placedTower = Session.Board.GetPoint(point) == PointColor.None;
            bool accepted = Session.Click(point);
            if (accepted)
            {
                BoardView.Pulse(point);
                double after = actor == PointColor.Red ? Session.RedArea : Session.BlackArea;
                if (Feedback)
                {
                    if (oldPath >= 3 && Session.Path.Count == 0)
                        Feedback.Capture(after - before, actor, actor == PointColor.Red ? RedScore : BlackScore, Session.IsBonusTurn);
                    else Feedback.Touch(!placedTower);
                }
            }
            else if (Feedback) Feedback.Reject();
            Refresh(!accepted);
        }
        public void EndTurn()
        {
            var archive=GetComponent<MatchArchive>();if(archive&&archive.Replaying)return;
            if (!IsPlaying || IsModalOpen) return;
            if (IsOnline) { Online.Send(new MatchAction(MatchActionKind.EndTurn)); return; }
            Refresh(!Session.EndTurn());
        }
        public void CancelTurn()
        {
            var archive=GetComponent<MatchArchive>();if(archive&&archive.Replaying)return;
            if (!IsPlaying || IsModalOpen) return;
            if (IsOnline) { Online.Send(new MatchAction(MatchActionKind.CancelTurn)); return; }
            Session.CancelTurn(); Refresh();
        }
        public void OfferFinish()
        {
            var archive=GetComponent<MatchArchive>();if(archive&&archive.Replaying)return;
            if (IsOnline) { if(IsPlaying&&!IsModalOpen) Online.Send(new MatchAction(MatchActionKind.OfferFinish)); return; }
            if (!IsPlaying || IsModalOpen || !Session.OfferFinish(Session.CurrentPlayer)) return;
            string other = Session.CurrentPlayer == PointColor.Black ? "Красный игрок" : "Чёрный игрок";
            OpenModal(ModalKind.Finish, other + ", завершить игру?", "Соперник предлагает подвести итог. Победитель определяется по площади захваченных территорий.", "Да, завершить", "Продолжить игру");
            Refresh();
        }
        public void RequestMenu()
        {
            if (!IsPlaying || IsModalOpen) return;
            OpenModal(ModalKind.Menu, "Вернуться в меню?", IsOnline ? "Вы отключитесь от сетевой партии. Соперник получит сообщение об отключении." : "Текущая партия будет завершена без сохранения.", "В меню", "Продолжить");
        }
        public void ShowRules()
        {
            if (IsModalOpen) return;
            OpenModal(ModalKind.Rules, "Как играть", "1. Поставьте точку на свободном пересечении.\n2. Нажмите её ещё раз или «Передать ход».\n3. Чтобы захватить территорию, соедините соседние свои точки и вернитесь в начало. Диагонали разрешены.\n4. За захват полагается один дополнительный ход. Повторный захват на нём передаёт очередь сопернику.\n5. Можно начать стену со старой своей точки.\n6. Побеждает большая площадь, а не число точек.\n\nEsc — отмена хода · Пробел — передать ход", "Понятно", "");
        }
        public void AcceptModal()
        {
            switch (modal)
            {
                case ModalKind.Finish:
                    if(IsOnline){CloseModal();Online.Send(new MatchAction(MatchActionKind.RespondFinish,accept:true));break;}
                    Session.RespondToFinish(GameSession.Opponent(Session.FinishOfferedBy), true); CloseModal(); Refresh(); break;
                case ModalKind.Menu: ShowTitle(); break;
                case ModalKind.Result: if(IsOnline)ShowTitle();else StartLocalGame(selectedSize); break;
                case ModalKind.NetworkLost: ShowTitle(); break;
                default: CloseModal(); break;
            }
        }
        public void RejectModal()
        {
            if(modal==ModalKind.NetworkWait||modal==ModalKind.NetworkLost)return;
            if(modal==ModalKind.Finish&&IsOnline){CloseModal();Online.Send(new MatchAction(MatchActionKind.RespondFinish,accept:false));return;}
            if (modal == ModalKind.Finish) Session.RespondToFinish(GameSession.Opponent(Session.FinishOfferedBy), false);
            if (modal == ModalKind.Result) { ShowTitle(); return; }
            CloseModal(); if (IsPlaying) Refresh();
        }

        private void Refresh(bool error = false)
        {
            if (Session == null) return;
            var archive=GetComponent<MatchArchive>();if(archive)archive.Record();
            BlackScore.text = FormatArea(Session.BlackArea);
            RedScore.text = FormatArea(Session.RedArea);
            var scores=BlackScore.transform.parent;
            var blackCrown=scores.Find("BlackCrown");var redCrown=scores.Find("RedCrown");
            if(blackCrown)blackCrown.gameObject.SetActive(Session.BlackArea>Session.RedArea);
            if(redCrown)redCrown.gameObject.SetActive(Session.RedArea>Session.BlackArea);
            TurnLabel.text = Session.CurrentPlayer == PointColor.Black ? "Ход чёрных" : "Ход красных";
            TurnDot.color = BoardGraphic.PlayerColor(Session.CurrentPlayer);
            BlackMarker.color = Session.CurrentPlayer == PointColor.Black ? Palette.Ink : Palette.Grid;
            RedMarker.color = Session.CurrentPlayer == PointColor.Red ? Palette.Red : Palette.Grid;
            StatusLabel.text = IsOnline ? Online.Match.IsWaitingReply ? "Подтверждаем действие…" : Session.CurrentPlayer!=Online.Match.LocalColor&&Session.FinishOfferedBy==PointColor.None ? "Дождитесь хода соперника." : Online.Match.Notice : Session.Message;
            StatusLabel.color = error ? Palette.Red : Palette.Muted;
            if(Session.IsBonusTurn && !error)
            {
                StatusLabel.text="★ ДОПОЛНИТЕЛЬНЫЙ ХОД! ★\n"+StatusLabel.text;
                StatusLabel.color=Palette.Red;
                StatusLabel.fontStyle=FontStyles.Bold;
            }
            else StatusLabel.fontStyle=FontStyles.Normal;
            BoardLabel.text = selectedSize + " × " + selectedSize + " КЛЕТОК   /   ХОД " + (Session.CompletedTurns + 1);
            if(IsOnline) BoardLabel.text += Online.Match.LocalColor==PointColor.Black ? "   /   ВЫ — ЧЁРНЫЕ" : "   /   ВЫ — КРАСНЫЕ";
            EndTurnButton.interactable = CanControlTurn() && Session.CanEndTurn;
            CancelButton.interactable = CanControlTurn() && Session.HasPendingAction && !Session.IsFinished;
            FinishButton.interactable = !Session.IsFinished && (!IsOnline || Online.Match.IsReady&&!Online.Match.IsWaitingReply&&Session.FinishOfferedBy==PointColor.None);
            BoardView.InputEnabled = IsPlaying && !IsModalOpen && !Session.IsFinished && CanControlTurn();
            BoardView.Refresh();
            if (Session.IsFinished && modal != ModalKind.Result)
            {
                string winner = Session.Winner == PointColor.None ? "Ничья" : Session.Winner == PointColor.Black ? "Чёрные победили" : "Красные победили";
                bool localLoss=IsOnline && Session.Winner!=PointColor.None && Session.Winner!=Online.Match.LocalColor;
                var modes=GetComponent<ExtendedGameController>();
                if(!IsOnline && modes && modes.ComputerRed && !modes.ComputerBlack && Session.Winner==PointColor.Red)localLoss=true;
                if(localLoss)winner="Поражение";
                else if(Session.Winner!=PointColor.None && (IsOnline || (modes && modes.ComputerRed && !modes.ComputerBlack)))winner="Победа!";
                if(Feedback && Session.Winner!=PointColor.None && !localLoss)Feedback.Victory();
                OpenModal(ModalKind.Result, winner, "Захваченная площадь\n\nЧёрные — " + FormatArea(Session.BlackArea) + " кл.²\nКрасные — " + FormatArea(Session.RedArea) + " кл.²\n\n" + Session.Message, IsOnline ? "В меню" : "Играть ещё", IsOnline ? "" : "В меню");
            }
        }
        public void RefreshExtended() { Refresh(); }
        private bool CanControlTurn()
        {
            return !IsOnline || Online.Match.IsReady&&!Online.Match.IsLost&&!Online.Match.IsWaitingReply&&Online.Match.LocalColor==Session.CurrentPlayer&&Session.FinishOfferedBy==PointColor.None;
        }
        public void PresentNetwork(LanMatch match)
        {
            if(match.Game==null)return;
            bool first=Session!=match.Game;
            Session=match.Game;selectedSize=Session.Board.Size;IsPlaying=true;
            TitlePanel.SetActive(false);GamePanel.SetActive(true);
            if(first){if(Feedback)Feedback.ResetFeedback();CloseModal();BoardView.Bind(Session);}
            if(Session.FinishOfferedBy==PointColor.None&&(modal==ModalKind.Finish||modal==ModalKind.NetworkWait))CloseModal();
            Refresh();
            if(match.IsLost)
            {
                EndTurnButton.interactable=CancelButton.interactable=FinishButton.interactable=false;BoardView.InputEnabled=false;
                if(!Session.IsFinished)OpenModal(ModalKind.NetworkLost,"Связь потеряна",match.Notice,"В меню","");
            }
            else if(Session.FinishOfferedBy!=PointColor.None&&!Session.IsFinished)
            {
                bool own=Session.FinishOfferedBy==match.LocalColor;
                if(own)OpenModal(ModalKind.NetworkWait,"Предложение отправлено","Ожидаем, согласится ли соперник завершить игру.","","");
                else OpenModal(ModalKind.Finish,"Завершить игру?","Соперник предлагает подвести итог по площади захваченных территорий.","Да, завершить","Продолжить игру");
            }
        }
        private void OpenModal(ModalKind kind, string title, string body, string accept, string reject)
        {
            modal = kind; ModalTitle.text = title; ModalBody.text = body;
            var dialog=ModalTitle.transform.parent;
            var result=dialog.Find("ResultArtwork");
            if(result)
            {
                bool isResult=kind==ModalKind.Result;result.gameObject.SetActive(isResult);
                ModalTitle.gameObject.SetActive(!isResult);ModalBody.gameObject.SetActive(!isResult);
                var plaque=dialog.Find("Title Plaque");if(plaque)plaque.gameObject.SetActive(!isResult);
                if(isResult)
                {
                    result.Find("ResultTitle").GetComponent<TMP_Text>().text=title;
                    result.Find("BlackValue").GetComponent<TMP_Text>().text=FormatArea(Session.BlackArea);
                    result.Find("RedValue").GetComponent<TMP_Text>().text=FormatArea(Session.RedArea);
                    result.Find("ResultNote").GetComponent<TMP_Text>().text=Session.Message;
                    result.Find("BlackCrown").gameObject.SetActive(Session.Winner==PointColor.Black);
                    result.Find("RedCrown").gameObject.SetActive(Session.Winner==PointColor.Red);
                }
            }
            ModalAcceptLabel.text = accept; ModalRejectLabel.text = reject;
            ModalAcceptButton.gameObject.SetActive(accept.Length>0);
            ModalRejectButton.gameObject.SetActive(reject.Length > 0);
            ModalPanel.SetActive(true); BoardView.InputEnabled = false;
        }
        private void CloseModal()
        {
            modal = ModalKind.None; ModalPanel.SetActive(false);
            BoardView.InputEnabled = IsPlaying && Session != null && !Session.IsFinished && CanControlTurn();
        }
        private static string FormatArea(double area) { return area.ToString("0.#", CultureInfo.GetCultureInfo("ru-RU")); }
        private void Quit()
        {
            if(IsOnline)Online.Disconnect();
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}

