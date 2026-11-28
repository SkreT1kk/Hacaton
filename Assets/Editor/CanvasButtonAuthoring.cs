using Hacaton.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hacaton.Editor
{
    public static class CanvasButtonAuthoring
    {
        [MenuItem("Tools/Hacaton/Move all buttons into Canvas")]
        public static string Apply()
        {
            if (EditorApplication.isPlaying) return "Stop Play Mode first.";
            var game=Object.FindAnyObjectByType<LocalGameController>();
            if (!game || !game.Online || !game.Online.AddressInput) return "Open the completed game scene first.";
            var canvas=game.TitlePanel.GetComponentInParent<Canvas>().transform;
            var title=game.TitlePanel.transform;
            AddButton(title,game.StartButton,"ComputerMode","Компьютер / деморежим",80,730,450,44);
            AddButton(title,game.StartButton,"HistoryMode","История и рейтинг",80,784,450,44);
            var settings=Panel(canvas,title,"ComputerSettings");
            AddText(settings,game,"SettingsTitle","Компьютер и демонстрация",100,100,800,64,38);
            AddText(settings,game,"BlackLevel","",100,200,650,48,25);
            AddText(settings,game,"RedLevel","",100,275,650,48,25);
            AddText(settings,game,"TimerValue","",100,350,650,48,25);
            AddText(settings,game,"SpeedValue","",100,425,650,48,25);
            AddText(settings,game,"PlayerNameTitle","Имя для сетевых партий",1040,145,370,40,23);
            AddButton(settings,game.StartButton,"BlackLevelButton","Изменить",760,200,200,44);
            AddButton(settings,game.StartButton,"RedLevelButton","Изменить",760,275,200,44);
            AddButton(settings,game.StartButton,"TimerButton","Изменить",760,350,200,44);
            AddButton(settings,game.StartButton,"SpeedButton","Изменить",760,425,200,44);
            AddButton(settings,game.StartButton,"TreasuresButton","Клады: вкл / выкл",1040,350,320,48);
            AddButton(settings,game.StartButton,"PlayComputer","Играть против компьютера",100,540,500,60);
            AddButton(settings,game.StartButton,"PlayDemo","Демонстрация: компьютер против компьютера",100,620,850,60);
            AddButton(settings,game.StartButton,"SettingsBack","Назад",100,730,220,48);
            if (!settings.Find("PlayerName"))
            {
                var input=Object.Instantiate(game.Online.AddressInput,settings);
                input.name="PlayerName";Place((RectTransform)input.transform,1040,200,320,48);
            }
            var history=Panel(canvas,title,"History");
            AddText(history,game,"HistoryText","История партий",100,90,1200,650,25);
            AddButton(history,game.StartButton,"HistoryPrevious","Предыдущая",100,800,260,50);
            AddButton(history,game.StartButton,"HistoryNext","Следующая",380,800,260,50);
            AddButton(history,game.StartButton,"HistoryReplay","Посмотреть партию",680,800,360,50);
            AddButton(history,game.StartButton,"HistoryBack","В меню",1100,800,240,50);
            AddButton(game.GamePanel.transform,game.StartButton,"StrategyButton","Стратегии",810,8,180,40);
            AddButton(game.GamePanel.transform,game.StartButton,"ReplayStep","Шаг повтора",1010,8,180,40);
            AddButton(game.GamePanel.transform,game.StartButton,"ReplayAuto","Автоповтор",1210,8,180,40);
            settings.gameObject.SetActive(false);history.gameObject.SetActive(false);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            return "All mode, settings, replay and history buttons are editable in Canvas.";
        }
        private static Transform Panel(Transform canvas,Transform title,string name)
        {
            var found=canvas.Find(name);if (found)return found;
            var obj=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image));obj.transform.SetParent(canvas,false);
            var rect=(RectTransform)obj.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=obj.GetComponent<UnityEngine.UI.Image>();image.sprite=title.GetComponent<UnityEngine.UI.Image>().sprite;image.color=Color.white;
            return obj.transform;
        }
        private static void AddButton(Transform parent,UnityEngine.UI.Button template,string name,string label,float x,float y,float w,float h)
        {
            if (parent.Find(name))return;
            var obj=Object.Instantiate(template.gameObject,parent);obj.name=name;Place((RectTransform)obj.transform,x,y,w,h);
            var button=obj.GetComponent<UnityEngine.UI.Button>();button.onClick=new UnityEngine.UI.Button.ButtonClickedEvent();
            var text=obj.GetComponentInChildren<TMP_Text>();text.text=label;text.fontSize=21;obj.SetActive(true);
        }
        private static void AddText(Transform parent,LocalGameController game,string name,string value,float x,float y,float w,float h,int size)
        {
            if (parent.Find(name))return;
            var obj=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));obj.transform.SetParent(parent,false);
            Place((RectTransform)obj.transform,x,y,w,h);var text=obj.GetComponent<TMP_Text>();
            text.font=game.SizeLabel.font;text.fontSize=size;text.text=value;text.color=Palette.Ink;text.raycastTarget=false;
        }
        private static void Place(RectTransform rect,float x,float y,float w,float h)
        {rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);}
    }
}
