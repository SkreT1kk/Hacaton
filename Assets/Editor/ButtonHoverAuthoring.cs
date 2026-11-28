using Hacaton.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hacaton.Editor
{
    public static class ButtonHoverAuthoring
    {
        [MenuItem("Tools/Hacaton/Add button hover animation")]
        public static string Apply()
        {
            if (EditorApplication.isPlaying) return "Stop Play Mode first.";
            var canvas=Object.FindAnyObjectByType<LocalGameController>()?.TitlePanel.GetComponentInParent<Canvas>();
            if (!canvas) return "Open the game scene first.";
            int added=0;
            foreach (var button in canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                if (button.GetComponent<ButtonHoverScale>()) continue;
                button.gameObject.AddComponent<ButtonHoverScale>();
                added++;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            return "Added hover animation to " + added + " buttons.";
        }
    }
}
