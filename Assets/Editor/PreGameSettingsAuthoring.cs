using Hacaton.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Hacaton.Editor
{
    public static class PreGameSettingsAuthoring
    {
        [MenuItem("Tools/Hacaton/Add pre-game settings")]
        public static string Apply()
        {
            if(EditorApplication.isPlaying)return "Stop Play Mode first.";
            var game=Object.FindAnyObjectByType<LocalGameController>();
            if(!game || !game.Online)return "Open game scene first.";
            var canvas=game.TitlePanel.GetComponentInParent<Canvas>().transform;
            var old=game.TitlePanel.transform.Find("MainTimer");if(old)old.gameObject.SetActive(false);
            var panel=canvas.Find("LocalSettings");
            if(!panel)
            {
                var obj=new GameObject("LocalSettings",typeof(RectTransform),typeof(Image));obj.transform.SetParent(canvas,false);panel=obj.transform;
                var r=(RectTransform)panel;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
                obj.GetComponent<Image>().sprite=game.TitlePanel.GetComponent<Image>().sprite;obj.GetComponent<Image>().color=Color.white;
                var heading=Object.Instantiate(game.TitlePanel.transform.Find("Title").gameObject,panel);heading.name="Heading";Place((RectTransform)heading.transform,100,80,900,90);var headingText=heading.GetComponent<TMP_Text>();headingText.text="Игра вдвоём";headingText.fontSize=48;
                var size=Object.Instantiate(canvas.Find("ComputerSettings/BoardSizeValue").gameObject,panel);size.name="LocalSizeValue";Place((RectTransform)size.transform,100,220,550,42);
                var slider=Object.Instantiate(game.SizeSlider.gameObject,panel);slider.name="LocalSizeSlider";Place((RectTransform)slider.transform,100,275,450,26);
                AddButton(panel,game.CancelButton,"LocalTimer","Время на ход: без ограничения",100,350,450,52);
                AddButton(panel,game.StartButton,"LocalStart","Начать игру",100,440,450,60);
                AddButton(panel,game.CancelButton,"LocalBack","Назад",100,520,220,48);
                panel.gameObject.SetActive(false);
            }
            var sheet=game.Online.Panel.transform.Find("ConnectionSheet");
            if(!sheet.Find("NetworkTimer"))AddButton(sheet,game.CancelButton,"NetworkTimer","Время на ход: без ограничения",36,638,300,44);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            return "Pre-game settings added to local and network modes.";
        }
        private static void AddButton(Transform parent,Button template,string name,string caption,float x,float y,float w,float h)
        {
            var obj=Object.Instantiate(template.gameObject,parent);obj.name=name;Place((RectTransform)obj.transform,x,y,w,h);
            obj.GetComponent<Button>().onClick=new Button.ButtonClickedEvent();var label=obj.GetComponentInChildren<TMP_Text>();label.text=caption;label.fontSize=20;obj.SetActive(true);
        }
        private static void Place(RectTransform r,float x,float y,float w,float h)
        {r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
    }
}
