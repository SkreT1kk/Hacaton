using System;
using System.Collections.Generic;
using Hacaton.Core;
using Hacaton.Networking;
using Hacaton.Internet;
using Unity.Services.Multiplayer;
using TMPro;
using UnityEngine;

namespace Hacaton.Presentation
{
    public sealed class LanMenuController : MonoBehaviour
    {
        public LocalGameController Game;
        public GameObject Panel;
        public UnityEngine.UI.Button OpenButton, HostButton, JoinButton, RefreshButton, BackButton, PreviousButton, NextButton;
        public UnityEngine.UI.Button[] GameButtons;
        public TMP_Text Status, SizeLabel, ListLabel, AddressLabel;
        public TMP_InputField AddressInput;
        public UnityEngine.UI.Slider SizeSlider;
        public UnityEngine.UI.Button InternetButton, ModeButton;
        public TMP_Text Hint, JoinCaption;
        public bool InternetMode { get; private set; }
        public LanMatch Match { get; private set; }
        private InternetRoom room;
        private IReadOnlyList<ISessionInfo> internetGames = new ISessionInfo[0];
        private bool querying, busy;
        private int generation;
        private LanDiscovery browser;
        private IReadOnlyList<DiscoveredGame> visibleGames = new DiscoveredGame[0];
        private int page;
        private float nextRows;
        private long shownRevision = -1;
        private double blackArea, redArea;
        private int turns;
        private bool? previousBackground;

        private void Awake()
        {
            OpenButton.onClick.AddListener(Open);
            if(InternetButton)InternetButton.onClick.AddListener(OpenInternet);
            if(ModeButton)ModeButton.onClick.AddListener(() => { if(!busy && Match==null) { if(InternetMode)Open();else OpenInternet(); } });
            HostButton.onClick.AddListener(CreateGame);
            JoinButton.onClick.AddListener(() => JoinAddress(AddressInput.text));
            RefreshButton.onClick.AddListener(() => { if(InternetMode)RefreshInternet();else {browser?.SearchNow(); UpdateRows();} });
            BackButton.onClick.AddListener(() => { Disconnect(); Panel.SetActive(false); });
            if(PreviousButton)PreviousButton.onClick.AddListener(() => { page=Mathf.Max(0,page-1);UpdateRows(); });
            if(NextButton)NextButton.onClick.AddListener(() => { page++;UpdateRows(); });
            SizeSlider.onValueChanged.AddListener(value => SizeLabel.text=Mathf.RoundToInt(value)+" × "+Mathf.RoundToInt(value));
            for(int i=0;i<GameButtons.Length;i++)
            {
                int index=i;
                GameButtons[i].onClick.AddListener(() =>
                {
                    int item=page*GameButtons.Length+index;
                    if(InternetMode){if(item<internetGames.Count)JoinInternet(internetGames[item].Id,true);}
                    else if(item<visibleGames.Count)JoinAddress(visibleGames[item].Endpoint);
                });
            }
            Panel.SetActive(false);
        }
        private void Update()
        {
            room?.Pump();
            Match?.Pump();
            if(room!=null && room.Code.Length>0 && Match.Game==null && !string.IsNullOrEmpty(room.ConnectionFailure))
                ShowConnectionError(room.ConnectionFailure);
            if(Panel.activeSelf)
            {
                browser?.Pump();
                if(Time.unscaledTime>=nextRows){nextRows=Time.unscaledTime+0.4f;UpdateRows();}
            }
        }
        public void Open()
        { OpenMode(false); }
        public void OpenInternet()
        { OpenMode(true); }
        private void OpenMode(bool internet)
        {
            Disconnect(); InternetMode=internet;
            EnableBackground();
            Panel.SetActive(true); page=0;
            SizeSlider.value=Game.SizeSlider.value;
            SizeLabel.text=Mathf.RoundToInt(SizeSlider.value)+" × "+Mathf.RoundToInt(SizeSlider.value);
            Status.text="Создайте игру или выберите соперника из списка.";AddressLabel.text="";
            if(Hint)Hint.text=internet?"Играйте из разных сетей — создайте комнату и отправьте код другу":"Два компьютера в одной локальной сети";
            if(JoinCaption)JoinCaption.text=internet?"Или введите код комнаты":"Или подключитесь по IP создателя";
            if(ModeButton)
            {
                var label=ModeButton.GetComponentInChildren<TMP_Text>();
                label.text=internet?"Интернет":"LAN";
                label.enableAutoSizing=true;label.fontSizeMin=12;label.fontSizeMax=19;
            }
            if(AddressInput.placeholder is TMP_Text placeholder)placeholder.text=internet?"Код комнаты":"192.168.1.10:47771";
            AddressInput.text="";
            SetBusy(false);
            if(internet)RefreshInternet();else StartBrowser();UpdateRows();
        }
        private void StartBrowser()
        {
            if(browser!=null)return;
            try{browser=new LanDiscovery();browser.SearchNow();}
            catch(Exception){Status.text="Автопоиск недоступен. Можно подключиться по IP.";}
        }
        private void SetMatch(LanMatch match)
        {
            bool panelWasOpen=Panel.activeSelf;Disconnect();EnableBackground();Panel.SetActive(panelWasOpen);Match=match;shownRevision=-1;blackArea=redArea=0;turns=0;
            match.Changed+=OnMatchChanged;
            match.LocalName=UnityEngine.PlayerPrefs.GetString("PlayerName",System.Environment.MachineName);
            var modes=Game.GetComponent<ExtendedGameController>();if(modes){match.TurnSeconds=modes.SecondsPerTurn;match.WithTreasures=modes.WithTreasures;}
        }
        public void CreateGame()
        {
            if(InternetMode){CreateInternet();return;}
            if(Match!=null)return;
            try
            {
                var match=new LanMatch();SetMatch(match);match.Host(Mathf.RoundToInt(SizeSlider.value));
                AddressLabel.text="Ваш адрес для подключения:\n"+string.Join("\n",LanMatch.LocalAddresses(match.Port));
                Status.text="Игра создана. Ожидаем второго игрока…";SetBusy(true);
            }
            catch(Exception){ShowConnectionError("Не удалось создать игру. Попробуйте ещё раз.");}
        }
        public async void JoinAddress(string endpoint)
        {
            if(InternetMode){JoinInternet(endpoint,false);return;}
            if(Match!=null)return;
            string host=endpoint.Trim();int port=LanMatch.DefaultPort;
            int colon=host.LastIndexOf(':');
            if(colon>=0)
            {
                if(!int.TryParse(host.Substring(colon+1),out port)||port<1||port>65535){Status.text="Укажите корректный порт после двоеточия.";return;}
                host=host.Substring(0,colon);
            }
            if(string.IsNullOrWhiteSpace(host)){Status.text="Введите IP создателя игры.";return;}
            var connecting=new LanMatch();SetMatch(connecting);Status.text="Подключаемся…";SetBusy(true);
            try
            {
                await connecting.JoinAsync(host,port);
                if(!this||Match!=connecting){connecting.Dispose();return;}
            }
            catch(Exception)
            {
                if(!this||Match!=connecting)return;
                ShowConnectionError("Не удалось подключиться. Проверьте IP, порт и общую сеть.");
            }
        }
        public void Send(MatchAction action){Match?.Submit(action);}
        private void OnMatchChanged()
        {
            if(Match==null)return;
            Status.text=Match.Notice;
            if(Match.Game==null)
            {
                if(Match.IsLost)ShowConnectionError(Match.Notice);
                return;
            }
            if(shownRevision<0 && Game.Feedback)Game.Feedback.Connected();
            Panel.SetActive(false);browser?.Dispose();browser=null;
            Game.PresentNetwork(Match);
            if(Match.Revision>shownRevision&&shownRevision>=0&&Game.Feedback)
            {
                double before=Match.LastActor==PointColor.Red?redArea:blackArea;
                double after=Match.LastActor==PointColor.Red?Match.Game.RedArea:Match.Game.BlackArea;
                bool captured=Match.Game.CompletedTurns>turns&&Match.LastAction.Kind==MatchActionKind.Click&&(after>before || Match.Game.IsBonusTurn);
                if(captured)Game.Feedback.Capture(after-before,Match.LastActor,Match.LastActor==PointColor.Red?Game.RedScore:Game.BlackScore,Match.Game.IsBonusTurn);
                else if(Match.LastAction.Kind==MatchActionKind.Click)
                {Game.BoardView.Pulse(new GridPoint(Match.LastAction.X,Match.LastAction.Y));Game.Feedback.Touch(Match.Game.Path.Count>1);}
            }
            shownRevision=Match.Revision;blackArea=Match.Game.BlackArea;redArea=Match.Game.RedArea;turns=Match.Game.CompletedTurns;
        }
        private void SetBusy(bool busy)
        {
            this.busy=busy;
            HostButton.interactable=JoinButton.interactable=SizeSlider.interactable=AddressInput.interactable=!busy;
            foreach(var button in GameButtons)button.interactable=!busy;
            if(ModeButton)ModeButton.interactable=!busy;
        }
        private void ShowConnectionError(string message)
        {
            if(Game && Game.Feedback)Game.Feedback.Reject();
            Disconnect();EnableBackground();Panel.SetActive(true);if(!InternetMode)StartBrowser();SetBusy(false);Status.text=message;
        }
        private void UpdateRows()
        {
            if(InternetMode){UpdateInternetRows();return;}
            visibleGames=browser==null?new DiscoveredGame[0]:browser.Games;
            int pages=Mathf.Max(1,Mathf.CeilToInt(visibleGames.Count/(float)GameButtons.Length));page=Mathf.Clamp(page,0,pages-1);
            ListLabel.text=visibleGames.Count==0?"Пока нет игр. Нажмите «Обновить».":"Доступные игры: "+visibleGames.Count+"   ·   "+(page+1)+"/"+pages;
            for(int i=0;i<GameButtons.Length;i++)
            {
                int index=page*GameButtons.Length+i;bool exists=index<visibleGames.Count;
                GameButtons[i].gameObject.SetActive(exists);GameButtons[i].interactable=Match==null;
                if(exists){var entry=visibleGames[index];GameButtons[i].GetComponentInChildren<TMP_Text>().text=entry.Name+"   ·   "+entry.Size+"×"+entry.Size+"\n"+entry.Endpoint;}
            }
            if(PreviousButton)PreviousButton.interactable=page>0;if(NextButton)NextButton.interactable=page+1<pages;
        }
        public void Disconnect()
        {
            generation++;busy=false;
            room?.Dispose();room=null;
            if(Match!=null){Match.Changed-=OnMatchChanged;Match.Dispose();Match=null;}
            if(browser!=null){browser.Dispose();browser=null;}
            if(Panel)Panel.SetActive(false);
            if(previousBackground.HasValue){Application.runInBackground=previousBackground.Value;previousBackground=null;}
        }
        private void EnableBackground()
        {
            if(!previousBackground.HasValue)previousBackground=Application.runInBackground;
            Application.runInBackground=true;
        }
        private void OnDestroy(){Disconnect();}
        private void OnApplicationQuit(){Disconnect();}

        private async void RefreshInternet()
        {
            if(querying||busy)return;
            querying=true;int current=generation;RefreshButton.interactable=false;ListLabel.text="Ищем комнаты в интернете…";
            try
            {
                var found=await InternetRoom.FindAsync();
                if(!this||current!=generation)return;
                internetGames=found;page=0;UpdateRows();
            }
            catch(Exception e){if(this&&current==generation){internetGames=new ISessionInfo[0];UpdateRows();Status.text=InternetRoom.Explain(e);}}
            finally{querying=false;if(this)RefreshButton.interactable=true;}
        }
        private void UpdateInternetRows()
        {
            int pages=Mathf.Max(1,Mathf.CeilToInt(internetGames.Count/(float)GameButtons.Length));page=Mathf.Clamp(page,0,pages-1);
            ListLabel.text=internetGames.Count==0?"Нет открытых комнат. Создайте свою.":"Комнаты: "+internetGames.Count+"   ·   "+(page+1)+"/"+pages;
            for(int i=0;i<GameButtons.Length;i++)
            {
                int index=page*GameButtons.Length+i;bool exists=index<internetGames.Count;
                GameButtons[i].gameObject.SetActive(exists);GameButtons[i].interactable=!busy&&Match==null;
                if(exists)GameButtons[i].GetComponentInChildren<TMP_Text>().text=internetGames[index].Name+"\nОжидает соперника";
            }
            if(PreviousButton)PreviousButton.interactable=page>0;if(NextButton)NextButton.interactable=page+1<pages;
        }
        private async void CreateInternet()
        {
            if(Match!=null||busy)return;
            var pending=new InternetRoom();SetMatch(pending.Match);room=pending;int current=generation;
            Status.text="Создаём комнату в интернете…";SetBusy(true);
            try
            {
                await pending.CreateAsync(Mathf.RoundToInt(SizeSlider.value));
                if(!this||current!=generation){pending.Dispose();return;}
                AddressLabel.text="Код комнаты:\n<size=38>"+pending.Code+"</size>\nОтправьте его другу";
                AddressLabel.richText=true;Status.text="Комната открыта. Ожидаем соперника…";
            }
            catch(Exception e){pending.Dispose();if(this&&current==generation)ShowConnectionError(InternetRoom.Explain(e));}
        }
        private async void JoinInternet(string code,bool byId)
        {
            if(Match!=null||busy)return;
            if(string.IsNullOrWhiteSpace(code)){Status.text="Введите код комнаты.";return;}
            var pending=new InternetRoom();SetMatch(pending.Match);room=pending;int current=generation;
            Status.text="Подключаемся к комнате…";SetBusy(true);
            try
            {
                await pending.JoinAsync(code,byId);
                if(!this||current!=generation){pending.Dispose();return;}
            }
            catch(Exception e){pending.Dispose();if(this&&current==generation)ShowConnectionError(InternetRoom.Explain(e));}
        }
    }
}
