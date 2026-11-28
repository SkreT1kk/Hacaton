using Hacaton.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Hacaton.Editor
{
    public static class MapDialogRefinement
    {
        [MenuItem("Tools/Hacaton/Refine map dialogs")]
        public static string Apply()
        {
            if(EditorApplication.isPlaying)return "Stop Play Mode first.";
            var game=Object.FindAnyObjectByType<LocalGameController>();if(!game || !game.Online)return "Open game scene.";
            var parchment=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/MapParchmentButton.asset");
            var wax=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/MapWaxButton.asset");
            var sheet=game.Online.Panel.transform.Find("ConnectionSheet");
            var mode=game.Online.ModeButton;
            mode.GetComponentInChildren<TMP_Text>().text="LAN";
            if(!sheet.Find("ModeCaption"))
            {
                var obj=Object.Instantiate(sheet.Find("IpCaption").gameObject,sheet);obj.name="ModeCaption";
                var r=(RectTransform)obj.transform;r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(510,-32);r.sizeDelta=new Vector2(186,44);
                var label=obj.GetComponent<TMP_Text>();label.text="Текущий режим:";label.alignment=TextAlignmentOptions.MidlineRight;label.fontSize=18;label.raycastTarget=false;
            }
            var canvas=game.TitlePanel.GetComponentInParent<Canvas>().transform;
            foreach(var path in new[]{"LocalSettings/LocalTimer","NetworkPanel/ConnectionSheet/NetworkTimer"})
            {
                var button=canvas.Find(path);if(!button)continue;
                var label=button.GetComponentInChildren<TMP_Text>();label.enableAutoSizing=true;label.fontSizeMin=12;label.fontSizeMax=19;label.textWrappingMode=TextWrappingModes.NoWrap;label.alignment=TextAlignmentOptions.Center;
            }
            var scores=game.BlackScore.transform.parent;
            foreach(var name in new[]{"BlackCrown","RedCrown"})
            {
                var crown=scores.Find(name);if(!crown)continue;var r=(RectTransform)crown;
                float center=name=="BlackCrown"?81.5f:258.5f;
                r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(center,0);r.sizeDelta=new Vector2(64,48);
                r.SetAsLastSibling();
            }
            var dialog=game.ModalPanel.transform.Find("Dialog");
            var panel=dialog.GetComponent<Image>();panel.sprite=parchment;panel.type=Image.Type.Sliced;panel.color=Color.white;
            game.ModalPanel.GetComponent<Image>().color=new Color(.10f,.07f,.04f,.70f);
            var accent=dialog.Find("Accent");if(accent)accent.gameObject.SetActive(false);
            game.ModalTitle.alignment=TextAlignmentOptions.Center;
            game.ModalTitle.enableAutoSizing=true;game.ModalTitle.fontSizeMin=20;game.ModalTitle.fontSizeMax=29;
            game.ModalBody.alignment=TextAlignmentOptions.Center;game.ModalBody.color=new Color(.22f,.14f,.08f);
            foreach(var button in new[]{game.ModalAcceptButton,game.ModalRejectButton})
            {
                var image=button.GetComponent<Image>();image.sprite=wax;image.type=Image.Type.Sliced;image.color=Color.white;
                var label=button.GetComponentInChildren<TMP_Text>();label.color=Color.white;label.alignment=TextAlignmentOptions.Center;
                label.enableAutoSizing=true;label.fontSizeMin=14;label.fontSizeMax=23;
                var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=Color.white;colors.selectedColor=Color.white;colors.pressedColor=new Color(.9f,.9f,.9f);button.colors=colors;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            return "Network mode, timer labels, crowns and dialogs refined.";
        }
    }
}
