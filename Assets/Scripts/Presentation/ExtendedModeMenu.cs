using Hacaton.Core;
using TMPro;
using UnityEngine;

namespace Hacaton.Presentation
{
    public sealed class ExtendedModeMenu : MonoBehaviour
    {
        public ExtendedGameController Modes;
        private GameObject panel;
        private TMP_Text timerLabel, blackLabel, redLabel, speedLabel;
        private GameObject historyPanel;
        private TMP_Text historyText;
        private System.Collections.Generic.List<ArchivedMatch> history;
        private int historyIndex;
        private UnityEngine.UI.Button strategyButton, stepButton, autoButton;
        private TMP_Text localTimerLabel, networkTimerLabel;
        private GameObject localPanel;
        private void Start()
        {
            var game=Modes.Game;
            localPanel=game.TitlePanel.GetComponentInParent<Canvas>().transform.Find("LocalSettings").gameObject;
            game.StartButton.onClick.AddListener(()=>{localPanel.SetActive(true);Refresh();});
            localTimerLabel=Button(localPanel.transform,"LocalTimer",CycleTimer).GetComponentInChildren<TMP_Text>();
            networkTimerLabel=Button(game.Online.Panel.transform.Find("ConnectionSheet"),"NetworkTimer",CycleTimer).GetComponentInChildren<TMP_Text>();
            Button(localPanel.transform,"LocalStart",()=>{Modes.ComputerBlack=Modes.ComputerRed=false;localPanel.SetActive(false);game.StartLocalGame(Mathf.RoundToInt(game.SizeSlider.value));});
            Button(localPanel.transform,"LocalBack",()=>localPanel.SetActive(false));
            var localSlider=localPanel.transform.Find("LocalSizeSlider").GetComponent<UnityEngine.UI.Slider>();
            var localSize=localPanel.transform.Find("LocalSizeValue").GetComponent<TMP_Text>();
            void LocalSize(float value){int n=Mathf.RoundToInt(value);localSize.text="Размер поля: "+n+" × "+n;game.SizeSlider.value=n;}
            localSlider.value=game.SizeSlider.value;localSlider.onValueChanged.AddListener(LocalSize);game.SizeSlider.onValueChanged.AddListener(value=>localSlider.value=value);LocalSize(localSlider.value);
            Button(game.TitlePanel.transform,"ComputerMode",()=>panel.SetActive(true));
            Button(game.TitlePanel.transform,"HistoryMode",OpenHistory);
            var p=game.TitlePanel.GetComponentInParent<Canvas>().transform.Find("ComputerSettings").gameObject;panel=p;
            blackLabel=p.transform.Find("BlackLevel").GetComponent<TMP_Text>();
            Button(p.transform,"BlackLevelButton",()=>{Modes.BlackLevel=(ComputerLevel)(((int)Modes.BlackLevel+1)%3);Refresh();});
            redLabel=p.transform.Find("RedLevel").GetComponent<TMP_Text>();
            Button(p.transform,"RedLevelButton",()=>{Modes.RedLevel=(ComputerLevel)(((int)Modes.RedLevel+1)%3);Refresh();});
            timerLabel=p.transform.Find("TimerValue").GetComponent<TMP_Text>();
            Button(p.transform,"TimerButton",CycleTimer);
            var sizeSlider=p.transform.Find("BoardSizeSlider").GetComponent<UnityEngine.UI.Slider>();
            var sizeLabel=p.transform.Find("BoardSizeValue").GetComponent<TMP_Text>();
            sizeSlider.value=game.SizeSlider.value;
            void UpdateSize(float value){int n=Mathf.RoundToInt(value);sizeLabel.text="Размер поля: "+n+" × "+n;game.SizeSlider.value=n;}
            sizeSlider.onValueChanged.AddListener(UpdateSize);game.SizeSlider.onValueChanged.AddListener(value=>sizeSlider.value=value);UpdateSize(sizeSlider.value);
            speedLabel=p.transform.Find("SpeedValue").GetComponent<TMP_Text>();
            Button(p.transform,"TreasuresButton",()=>{Modes.WithTreasures=!Modes.WithTreasures;Refresh();});
            Button(p.transform,"SpeedButton",()=>{Modes.DemonstrationDelay=Modes.DemonstrationDelay>=2?0.15f:Modes.DemonstrationDelay*2;Refresh();});
            Button(p.transform,"PlayComputer",()=>Launch(false));
            Button(p.transform,"PlayDemo",()=>Launch(true));
            Button(p.transform,"SettingsBack",()=>{panel.SetActive(false);Modes.Paused=false;Modes.Game.RefreshExtended();});
            var input=p.transform.Find("PlayerName").GetComponent<TMP_InputField>();
            input.text=PlayerPrefs.GetString("PlayerName",System.Environment.MachineName);
            if(input.placeholder is TMP_Text hint)hint.text="Ваше имя в сетевой игре";
            input.onEndEdit.AddListener(value=>{if(!string.IsNullOrWhiteSpace(value)){PlayerPrefs.SetString("PlayerName",value.Trim().Substring(0,System.Math.Min(32,value.Trim().Length)));PlayerPrefs.Save();}});
            strategyButton=Button(game.GamePanel.transform,"StrategyButton",()=>panel.SetActive(true));
            stepButton=Button(game.GamePanel.transform,"ReplayStep",()=>GetComponent<MatchArchive>().NextFrame());
            autoButton=Button(game.GamePanel.transform,"ReplayAuto",()=>{var a=GetComponent<MatchArchive>();a.AutoReplay=!a.AutoReplay;a.ReplayDelay=Modes.DemonstrationDelay;});
            panel.SetActive(false);Refresh();
        }
        private void Launch(bool demo)
        {Modes.ComputerBlack=demo;Modes.ComputerRed=true;panel.SetActive(false);Modes.Game.StartLocalGame(Mathf.RoundToInt(Modes.Game.SizeSlider.value));}
        private string Name(ComputerLevel level)=>level==ComputerLevel.Easy?"Простая":level==ComputerLevel.Medium?"Средняя":"Максимальная";
        private void CycleTimer(){int[] values={0,10,20,30,60,120};int i=System.Array.IndexOf(values,Modes.SecondsPerTurn);Modes.SecondsPerTurn=values[(i+1)%values.Length];Refresh();}
        private void Refresh()
        {blackLabel.text="Сложность чёрных: "+Name(Modes.BlackLevel);redLabel.text="Сложность красных: "+Name(Modes.RedLevel);string time=Modes.SecondsPerTurn==0?"без ограничения":Modes.SecondsPerTurn+" с";timerLabel.text="Время на ход: "+time+" · Клады: "+(Modes.WithTreasures?"да":"нет");if(localTimerLabel)localTimerLabel.text="Время на ход: "+time;if(networkTimerLabel)networkTimerLabel.text="Время на ход: "+time;speedLabel.text="Задержка демонстрации: "+Modes.DemonstrationDelay.ToString("0.##")+" с";}
        private void Update()
        {
            if (strategyButton)
            {
                bool replay = GetComponent<MatchArchive>().Replaying;
                strategyButton.gameObject.SetActive(!replay && (Modes.ComputerBlack || Modes.ComputerRed) && !Modes.Game.IsOnline);
                stepButton.gameObject.SetActive(replay);
                autoButton.gameObject.SetActive(replay);
            }
            Modes.Paused=panel&&panel.activeSelf;
            if(!Modes.Game.IsPlaying){if(Modes.Game.Feedback)Modes.Game.Feedback.TimerTicking(false);return;}
            if(panel&&panel.activeSelf){Modes.Game.BoardView.InputEnabled=false;if(Modes.Game.Feedback)Modes.Game.Feedback.TimerTicking(false);return;}
            int limit=Modes.Game.IsOnline?Modes.Game.Online.Match.TurnSeconds:Modes.SecondsPerTurn;
            double timerRemaining=limit>0?(Modes.Game.IsOnline?Modes.Game.Online.Match.Remaining:Modes.Remaining):0;
            if(Modes.Game.Feedback)Modes.Game.Feedback.TimerTicking(limit>0 && timerRemaining>0 && timerRemaining<=10 && !Modes.Game.IsModalOpen && !Modes.Game.Session.IsFinished);
            if(limit>0){double remaining=Modes.Game.IsOnline?Modes.Game.Online.Match.Remaining:Modes.Remaining;Modes.Game.TurnLabel.text=(Modes.Game.Session.CurrentPlayer==PointColor.Black?"Ход чёрных":"Ход красных")+" · "+System.Math.Ceiling(remaining)+" с";}
            if(Modes.IsComputerTurn&&!Modes.Game.IsOnline)Modes.Game.BoardView.InputEnabled=false;
        }
        private void OpenHistory()
        {
            history=MatchArchive.ReadAll();historyIndex=0;
            if(!historyPanel)
            {
                historyPanel=panel.transform.parent.Find("History").gameObject;
                historyText=historyPanel.transform.Find("HistoryText").GetComponent<TMP_Text>();
                Button(historyPanel.transform,"HistoryPrevious",()=>{historyIndex=System.Math.Max(0,historyIndex-1);HistoryText();});
                Button(historyPanel.transform,"HistoryNext",()=>{historyIndex=System.Math.Min(history.Count-1,historyIndex+1);HistoryText();});
                Button(historyPanel.transform,"HistoryReplay",()=>{if(history.Count==0)return;historyPanel.SetActive(false);GetComponent<MatchArchive>().Replay(history[historyIndex]);});
                Button(historyPanel.transform,"HistoryBack",()=>historyPanel.SetActive(false));
            }
            historyPanel.SetActive(true);HistoryText();
        }
        private void HistoryText()
        {
            var text=new System.Text.StringBuilder("История партий\n\n");
            if(history.Count==0)text.Append("Пока нет сохранённых партий.\n");
            else
            {
                historyIndex=Mathf.Clamp(historyIndex,0,history.Count-1);var item=history[historyIndex];
                text.Append((historyIndex+1)+" / "+history.Count+"   "+item.utc+"\n"+item.black+" — "+item.red+"\n"+item.result+"   "+item.blackScore+" : "+item.redScore+"\n");
            }
            text.Append("\nРейтинг по завершённым сетевым играм на этом компьютере\n");
            var points=new System.Collections.Generic.Dictionary<string,int>();
            foreach(var item in history)
            {
                if(!item.network||!item.finished)continue;
                if(!points.ContainsKey(item.black))points[item.black]=0;if(!points.ContainsKey(item.red))points[item.red]=0;
                points[item.black]+=item.blackScore>item.redScore?3:item.blackScore==item.redScore?1:0;
                points[item.red]+=item.redScore>item.blackScore?3:item.blackScore==item.redScore?1:0;
            }
            var rows=new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string,int>>(points);rows.Sort((a,b)=>b.Value.CompareTo(a.Value));
            for(int i=0;i<System.Math.Min(10,rows.Count);i++)text.Append("\n"+(i+1)+". "+rows[i].Key+" — "+rows[i].Value);
            historyText.text=text.ToString();
        }
        private static UnityEngine.UI.Button Button(Transform root,string name,UnityEngine.Events.UnityAction action)
        {var button=root.Find(name).GetComponent<UnityEngine.UI.Button>();button.onClick.AddListener(action);return button;}
    }
}


