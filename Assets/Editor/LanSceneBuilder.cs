using Hacaton.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hacaton.Editor
{
    public static class LanSceneBuilder
    {
        [MenuItem("Tools/Hacaton/Add LAN screen")]
        public static void ApplyMenu(){Apply();}
        public static string Apply()
        {
            if(EditorApplication.isPlaying)return "Stop Play Mode first.";
            var game=Object.FindAnyObjectByType<LocalGameController>();
            if(!game)return "Open TerritoryGame first.";
            if(game.Online&&game.Online.Panel)return "LAN screen already exists.";
            var online=game.GetComponent<LanMenuController>();if(!online)online=Undo.AddComponent<LanMenuController>(game.gameObject);
            online.Game=game;game.Online=online;
            var canvas=game.TitlePanel.GetComponentInParent<Canvas>().transform;
            var panel=new GameObject("NetworkPanel",typeof(RectTransform),typeof(UnityEngine.UI.Image));panel.transform.SetParent(canvas,false);
            var rect=(RectTransform)panel.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var background=panel.GetComponent<UnityEngine.UI.Image>();background.sprite=game.TitlePanel.GetComponent<UnityEngine.UI.Image>().sprite;background.color=new Color(0.96f,0.94f,0.9f);background.raycastTarget=true;
            online.Panel=panel;
            var sheet=new GameObject("ConnectionSheet",typeof(RectTransform),typeof(UnityEngine.UI.Image));sheet.transform.SetParent(panel.transform,false);
            var sr=(RectTransform)sheet.transform;sr.anchorMin=sr.anchorMax=new Vector2(0.5f,0.5f);sr.pivot=new Vector2(0.5f,0.5f);sr.sizeDelta=new Vector2(950,760);sr.anchoredPosition=Vector2.zero;
            sheet.GetComponent<UnityEngine.UI.Image>().sprite=background.sprite;sheet.GetComponent<UnityEngine.UI.Image>().color=Color.white;sheet.GetComponent<UnityEngine.UI.Image>().raycastTarget=false;
            var root=sheet.transform;
            Label(root,"Title","Игра по сети",34,36,24,880,52,true);
            Label(root,"Hint","Два компьютера в одной локальной сети",17,36,80,880,28);
            Label(root,"CreateCaption","Создать игру",24,36,130,300,38,true);
            Label(root,"SizeCaption","Размер поля",17,36,180,160,28);
            online.SizeLabel=Label(root,"SizeValue","10 × 10",20,200,178,136,32,true);
            var sliderObject=Object.Instantiate(game.SizeSlider.gameObject,root);sliderObject.name="NetworkSize";Place(sliderObject.transform,36,220,300,26);
            online.SizeSlider=sliderObject.GetComponent<UnityEngine.UI.Slider>();
            online.HostButton=Button(root,game.StartButton,"HostGame","Создать игру",36,274,300,50,true);
            online.AddressLabel=Label(root,"HostAddress","",17,36,344,300,132);
            online.Status=Label(root,"NetworkStatus","",18,36,488,300,134);
            online.BackButton=Button(root,game.CancelButton,"Back","В меню",36,690,300,44,false);

            Label(root,"JoinCaption","Найти игру",24,378,130,350,38,true);
            online.RefreshButton=Button(root,game.CancelButton,"RefreshGames","Обновить",780,128,130,40,false);
            online.ListLabel=Label(root,"GameCount","Поиск игр…",15,378,180,532,26);
            online.GameButtons=new UnityEngine.UI.Button[5];
            for(int i=0;i<online.GameButtons.Length;i++)
            {
                var button=Button(root,game.CancelButton,"GameRow"+i,"",378,216+i*72,532,62,false);
                var text=button.GetComponentInChildren<TMP_Text>();text.fontSize=17;text.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/PaperText.asset");text.alignment=TextAlignmentOptions.MidlineLeft;
                button.gameObject.SetActive(false);online.GameButtons[i]=button;
            }
            Label(root,"IpCaption","Или подключитесь по IP создателя",16,378,602,532,28);
            online.AddressInput=Input(root,"DirectAddress",378,638,360,44);
            online.JoinButton=Button(root,game.StartButton,"JoinAddress","Подключиться",750,638,160,44,true);
            online.JoinButton.GetComponentInChildren<TMP_Text>().fontSize=17;
            online.PreviousButton=Button(root,game.CancelButton,"PreviousGames","Назад",378,700,120,34,false);
            online.NextButton=Button(root,game.CancelButton,"NextGames","Дальше",790,700,120,34,false);

            online.OpenButton=Button(game.TitlePanel.transform,game.StartButton,"NetworkStart","Играть по сети",80,716,450,54,true);
            online.OpenButton.GetComponent<UnityEngine.UI.Image>().color=Palette.Ink;
            game.StartButton.GetComponentInChildren<TMP_Text>().text="За одним компьютером";
            Place(game.QuitButton.transform,80,802,120,40);
            panel.SetActive(false);
            EditorUtility.SetDirty(online);EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            return "LAN menu added: host, discovery list, direct IP, paging and cancellation.";
        }
        private static TMP_Text Label(Transform parent,string name,string value,float size,float x,float y,float width,float height,bool bold=false)
        {
            var obj=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));obj.transform.SetParent(parent,false);Place(obj.transform,x,y,width,height);
            var text=obj.GetComponent<TMP_Text>();text.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(bold?"Assets/UI/PaperHeadings.asset":"Assets/UI/PaperText.asset");
            text.fontSize=size;text.text=value;text.color=Palette.Ink;text.raycastTarget=false;text.richText=false;
            text.alignment=TextAlignmentOptions.TopLeft;text.textWrappingMode=TextWrappingModes.Normal;text.overflowMode=TextOverflowModes.Ellipsis;return text;
        }
        private static UnityEngine.UI.Button Button(Transform parent,UnityEngine.UI.Button template,string name,string value,float x,float y,float width,float height,bool primary)
        {
            var obj=Object.Instantiate(template.gameObject,parent);obj.name=name;Place(obj.transform,x,y,width,height);obj.SetActive(true);
            var button=obj.GetComponent<UnityEngine.UI.Button>();button.interactable=true;button.GetComponent<UnityEngine.UI.Image>().color=primary?Palette.Red:Palette.Soft;
            var text=button.GetComponentInChildren<TMP_Text>();text.text=value;text.color=primary?Color.white:Palette.Ink;text.fontSize=19;text.richText=false;return button;
        }
        private static TMP_InputField Input(Transform parent,string name,float x,float y,float width,float height)
        {
            var obj=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image),typeof(TMP_InputField));obj.transform.SetParent(parent,false);Place(obj.transform,x,y,width,height);
            var image=obj.GetComponent<UnityEngine.UI.Image>();image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/RoundedPaper.asset");image.type=UnityEngine.UI.Image.Type.Sliced;image.color=Palette.Card;
            var viewport=new GameObject("TextArea",typeof(RectTransform),typeof(UnityEngine.UI.RectMask2D));viewport.transform.SetParent(obj.transform,false);
            var vr=(RectTransform)viewport.transform;vr.anchorMin=Vector2.zero;vr.anchorMax=Vector2.one;vr.offsetMin=new Vector2(12,4);vr.offsetMax=new Vector2(-12,-4);
            var text=Label(viewport.transform,"Text","",18,0,0,width-24,height-8);text.alignment=TextAlignmentOptions.MidlineLeft;text.textWrappingMode=TextWrappingModes.NoWrap;
            var placeholder=Label(viewport.transform,"Placeholder","192.168.1.10:47771",18,0,0,width-24,height-8);placeholder.alignment=TextAlignmentOptions.MidlineLeft;placeholder.color=Palette.Muted;
            var input=obj.GetComponent<TMP_InputField>();input.textViewport=vr;input.textComponent=(TextMeshProUGUI)text;input.placeholder=placeholder;input.targetGraphic=image;input.characterLimit=100;input.lineType=TMP_InputField.LineType.SingleLine;return input;
        }
        private static void Place(Transform transform,float x,float y,float width,float height)
        {
            var rect=(RectTransform)transform;rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(width,height);
        }
    }
}
