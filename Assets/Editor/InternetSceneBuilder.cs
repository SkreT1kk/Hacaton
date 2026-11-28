using Hacaton.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hacaton.Editor
{
    public static class InternetSceneBuilder
    {
        [MenuItem("Tools/Hacaton/Add Internet rooms")]
        public static void ApplyMenu() { Apply(); }
        public static string Apply()
        {
            if(EditorApplication.isPlaying)return "Stop Play Mode first.";
            var game=Object.FindAnyObjectByType<LocalGameController>();
            if(!game||!game.Online)return "Open TerritoryGame with its network screen first.";
            var net=game.Online;var sheet=net.Panel.transform.Find("ConnectionSheet");
            net.Hint=sheet.Find("Hint").GetComponent<TMP_Text>();
            net.Hint.rectTransform.sizeDelta=new Vector2(880,42);
            net.JoinCaption=sheet.Find("IpCaption").GetComponent<TMP_Text>();
            if(!net.InternetButton)
            {
                net.InternetButton=Object.Instantiate(net.OpenButton,game.TitlePanel.transform);
                net.InternetButton.name="InternetStart";
            }
            Place(net.InternetButton.transform,80,716,280,54);
            net.InternetButton.GetComponentInChildren<TMP_Text>().text="Через интернет";
            net.InternetButton.GetComponent<UnityEngine.UI.Image>().color=Palette.Red;
            Place(net.OpenButton.transform,372,716,158,54);
            net.OpenButton.GetComponentInChildren<TMP_Text>().text="По LAN";
            if(!net.ModeButton)
            {
                net.ModeButton=Object.Instantiate(net.RefreshButton,sheet);
                net.ModeButton.name="ConnectionMode";
            }
            Place(net.ModeButton.transform,704,32,206,44);
            net.ModeButton.GetComponentInChildren<TMP_Text>().text="Текущий режим: LAN";
            EditorUtility.SetDirty(net);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            return "Internet and LAN entry points added, with room codes and mode switch.";
        }
        private static void Place(Transform target,float x,float y,float width,float height)
        {
            var rect=(RectTransform)target;rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(width,height);
        }
    }
}
