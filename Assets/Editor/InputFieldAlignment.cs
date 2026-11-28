using Hacaton.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hacaton.Editor
{
    public static class InputFieldAlignment
    {
        [MenuItem("Tools/Hacaton/Align room code input")]
        public static string Apply()
        {
            if (EditorApplication.isPlaying) return "Stop Play Mode first.";
            var game=Object.FindAnyObjectByType<LocalGameController>();
            if (!game || !game.Online || !game.Online.AddressInput) return "Open the game scene first.";
            Align(game.Online.AddressInput);
            var settings=game.TitlePanel.GetComponentInParent<Canvas>().transform.Find("ComputerSettings");
            if (settings && settings.Find("PlayerName")) Align(settings.Find("PlayerName").GetComponent<TMP_InputField>());
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            return "Input text and placeholder aligned inside their fields.";
        }
        private static void Align(TMP_InputField input)
        {
            var viewport=input.textViewport;
            viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;
            viewport.offsetMin=new Vector2(12,8);viewport.offsetMax=new Vector2(-12,-4);
            AlignText(input.textComponent);
            if (input.placeholder is TMP_Text placeholder) AlignText(placeholder);
        }
        private static void AlignText(TMP_Text label)
        {
            var rect=label.rectTransform;
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
            rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
            label.alignment=TextAlignmentOptions.MidlineLeft;
            label.margin=Vector4.zero;
            label.enableAutoSizing=false;
        }
    }
}
