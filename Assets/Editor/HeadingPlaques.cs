using Hacaton.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Hacaton.Editor
{
    public static class HeadingPlaques
    {
        [MenuItem("Tools/Hacaton/Add heading plaques")]
        public static string Apply()
        {
            if(EditorApplication.isPlaying)return "Stop Play Mode first.";
            var game=Object.FindAnyObjectByType<LocalGameController>();if(!game)return "Open the game scene first.";
            var canvas=game.TitlePanel.GetComponentInParent<Canvas>().transform;
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/MapParchmentButton.asset");if(!sprite)return "Parchment sprite missing.";
            Add(game.TitlePanel.transform.Find("Title"),sprite);
            Add(game.GamePanel.transform.Find("Sidebar/Brand"),sprite);
            Add(game.ModalPanel.transform.Find("Dialog/Title"),sprite);
            Add(game.Online.Panel.transform.Find("ConnectionSheet/Title"),sprite);
            Add(canvas.Find("ComputerSettings/SettingsTitle"),sprite);
            Add(canvas.Find("History/Zagalovok"),sprite);
            Add(canvas.Find("LocalSettings/Heading"),sprite);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            return "Heading plaques added to the game's screens.";
        }
        private static void Add(Transform heading,Sprite sprite)
        {
            if(!heading || !heading.GetComponent<TMP_Text>())return;
            var parent=heading.parent;string name=heading.name+" Plaque";
            var existing=parent.Find(name);RectTransform r;
            if(existing)r=(RectTransform)existing;
            else {var obj=new GameObject(name,typeof(RectTransform),typeof(Image));obj.transform.SetParent(parent,false);r=(RectTransform)obj.transform;}
            var source=(RectTransform)heading;
            r.anchorMin=source.anchorMin;r.anchorMax=source.anchorMax;r.pivot=source.pivot;
            r.anchoredPosition=source.anchoredPosition;r.sizeDelta=source.sizeDelta;
            var image=r.GetComponent<Image>();image.sprite=sprite;image.type=Image.Type.Sliced;image.color=new Color(1,1,1,.94f);image.raycastTarget=false;
            r.SetSiblingIndex(heading.GetSiblingIndex());
            var text=heading.GetComponent<TMP_Text>();text.alignment=TextAlignmentOptions.Center;text.margin=new Vector4(16,4,16,4);
        }
    }
}
