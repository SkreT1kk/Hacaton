using Hacaton.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Hacaton.Editor
{
    public static class RequestedUiUpdates
    {
        [MenuItem("Tools/Hacaton/Apply requested UI updates")]
        public static string Apply()
        {
            if(EditorApplication.isPlaying)return "Stop Play Mode first.";
            var g=Object.FindAnyObjectByType<LocalGameController>();if(!g)return "Game scene not open.";
            var canvas=g.TitlePanel.GetComponentInParent<Canvas>().transform;
            var settings=canvas.Find("ComputerSettings");var history=canvas.Find("History");
            var historyText=history.Find("HistoryText").GetComponent<TMP_Text>();
            var hr=historyText.rectTransform;hr.anchorMin=new Vector2(.5f,1);hr.anchorMax=new Vector2(.5f,1);hr.pivot=new Vector2(.5f,1);hr.anchoredPosition=new Vector2(0,-90);hr.sizeDelta=new Vector2(1200,650);
            historyText.alignment=TextAlignmentOptions.Top;
            var color=g.TurnLabel.color;
            foreach(var b in new[]{g.EndTurnButton,g.CancelButton,g.FinishButton,g.MenuButton,g.RulesButton})
                if(b){var label=b.GetComponentInChildren<TMP_Text>();if(label)label.color=color;}
            var treasure=(RectTransform)settings.Find("TreasuresButton");Place(treasure,620,540,320,60);
            if(!settings.Find("BoardSizeSlider"))
            {
                var slider=Object.Instantiate(g.SizeSlider.gameObject,settings);slider.name="BoardSizeSlider";Place((RectTransform)slider.transform,100,505,450,26);
                var text=Object.Instantiate(settings.Find("SpeedValue").gameObject,settings);text.name="BoardSizeValue";Place((RectTransform)text.transform,100,465,650,32);
            }
            if(!g.TitlePanel.transform.Find("MainTimer"))
            {
                var button=Object.Instantiate(g.CancelButton.gameObject,g.TitlePanel.transform);button.name="MainTimer";
                var start=(RectTransform)g.StartButton.transform;var r=(RectTransform)button.transform;
                r.anchorMin=start.anchorMin;r.anchorMax=start.anchorMax;r.pivot=start.pivot;r.sizeDelta=new Vector2(start.sizeDelta.x,38);
                r.anchoredPosition=start.anchoredPosition+new Vector2(0,52);
                button.GetComponent<Button>().onClick=new Button.ButtonClickedEvent();
                var text=button.GetComponentInChildren<TMP_Text>();text.text="Время на ход: без ограничения";text.fontSize=18;button.SetActive(true);
            }
            var scores=g.BlackScore.transform.parent;
            var sprite=Crown();
            AddCrown(scores,"BlackCrown",sprite,81.5f);AddCrown(scores,"RedCrown",sprite,258.5f);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            return "Updated game, history and mode settings.";
        }
        private static void Place(RectTransform r,float x,float y,float w,float h)
        {r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        private static void AddCrown(Transform parent,string name,Sprite sprite,float x)
        {
            if(parent.Find(name))return;
            var obj=new GameObject(name,typeof(RectTransform),typeof(Image));obj.transform.SetParent(parent,false);
            var r=(RectTransform)obj.transform;Place(r,x-18,-34,36,26);
            var image=obj.GetComponent<Image>();image.sprite=sprite;image.raycastTarget=false;obj.SetActive(false);
        }
        private static Sprite Crown()
        {
            const string path="Assets/UI/LeaderCrown.asset";var existing=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(existing)return existing;
            var tex=new Texture2D(64,48,TextureFormat.RGBA32,false);
            for(int y=0;y<48;y++)for(int x=0;x<64;x++)
            {
                bool baseBand=y>=5&&y<=12&&x>=8&&x<=55;
                float t=x/63f;float top=t<.25f?Mathf.Lerp(36,20,t*4):t<.5f?Mathf.Lerp(20,43,(t-.25f)*4):t<.75f?Mathf.Lerp(43,20,(t-.5f)*4):Mathf.Lerp(20,36,(t-.75f)*4);
                bool body=x>=7&&x<=56&&y>=12&&y<=top;
                var c=baseBand||body?(y<9?new Color(.46f,.28f,.08f):new Color(.92f,.69f,.23f)):Color.clear;
                tex.SetPixel(x,y,c);
            }
            tex.Apply();var sprite=Sprite.Create(tex,new Rect(0,0,64,48),new Vector2(.5f,.5f));AssetDatabase.CreateAsset(sprite,path);AssetDatabase.AddObjectToAsset(tex,sprite);return sprite;
        }
    }
}
