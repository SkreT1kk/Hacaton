using Hacaton.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Hacaton.Editor
{
    public static class ResultScreenAuthoring
    {
        [MenuItem("Tools/Hacaton/Create result screen")]
        public static string Apply()
        {
            if(EditorApplication.isPlaying)return "Stop Play Mode first.";
            var game=Object.FindAnyObjectByType<LocalGameController>();if(!game)return "Open game scene first.";
            var dialog=game.ModalTitle.transform.parent;if(dialog.Find("ResultArtwork"))return "Already exists.";
            var root=new GameObject("ResultArtwork",typeof(RectTransform));root.transform.SetParent(dialog,false);
            var r=(RectTransform)root.transform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
            Text(root.transform,"ResultTitle","Победа!",40,28,600,64,game,38,new Color(.30f,.17f,.08f));
            Text(root.transform,"ResultSubtitle","ЗАХВАЧЕННАЯ ПЛОЩАДЬ",40,100,600,38,game,19,new Color(.44f,.30f,.17f));
            var shield=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/MapShield.asset");
            var crown=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/LeaderCrown.asset");
            Picture(root.transform,"BlackShield",shield,145,150,170,205,new Color(.37f,.33f,.23f));
            Picture(root.transform,"RedShield",shield,365,150,170,205,new Color(.68f,.24f,.15f));
            Text(root.transform,"BlackName","ЧЁРНЫЕ",155,175,150,30,game,19,Color.white);
            Text(root.transform,"RedName","КРАСНЫЕ",375,175,150,30,game,19,Color.white);
            Text(root.transform,"BlackValue","0",155,210,150,78,game,52,Color.white);
            Text(root.transform,"RedValue","0",375,210,150,78,game,52,Color.white);
            Text(root.transform,"BlackUnits","кл.²",155,290,150,30,game,18,Color.white);
            Text(root.transform,"RedUnits","кл.²",375,290,150,30,game,18,Color.white);
            Picture(root.transform,"BlackCrown",crown,195,125,70,50,Color.white);
            Picture(root.transform,"RedCrown",crown,415,125,70,50,Color.white);
            Text(root.transform,"ResultNote","Игра завершена",60,380,560,65,game,19,new Color(.32f,.23f,.14f));
            root.SetActive(false);EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());return "Result artwork created.";
        }
        private static void Place(RectTransform r,float x,float y,float w,float h)
        {r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        private static void Text(Transform parent,string name,string value,float x,float y,float w,float h,LocalGameController game,float size,Color color)
        {
            var obj=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));obj.transform.SetParent(parent,false);Place((RectTransform)obj.transform,x,y,w,h);
            var t=obj.GetComponent<TMP_Text>();t.font=game.ModalTitle.font;t.text=value;t.fontSize=size;t.color=color;t.alignment=TextAlignmentOptions.Center;t.enableAutoSizing=true;t.fontSizeMin=14;t.fontSizeMax=size;t.raycastTarget=false;
        }
        private static void Picture(Transform parent,string name,Sprite sprite,float x,float y,float w,float h,Color color)
        {
            var obj=new GameObject(name,typeof(RectTransform),typeof(Image));obj.transform.SetParent(parent,false);Place((RectTransform)obj.transform,x,y,w,h);
            var image=obj.GetComponent<Image>();image.sprite=sprite;image.color=color;image.raycastTarget=false;
        }
    }
}
