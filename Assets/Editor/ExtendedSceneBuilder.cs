using Hacaton.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Hacaton.Editor
{
    public static class ExtendedSceneBuilder
    {
        [MenuItem("Tools/Hacaton/Add extended modes")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)return;
            var game=Object.FindAnyObjectByType<LocalGameController>();
            var modes=game.GetComponent<ExtendedGameController>();if(!modes)modes=game.gameObject.AddComponent<ExtendedGameController>();modes.Game=game;
            var archive=game.GetComponent<MatchArchive>();if(!archive)archive=game.gameObject.AddComponent<MatchArchive>();archive.Game=game;
            var menu=game.GetComponent<ExtendedModeMenu>();if(!menu)menu=game.gameObject.AddComponent<ExtendedModeMenu>();menu.Modes=modes;
            EditorUtility.SetDirty(game);EditorUtility.SetDirty(modes);EditorUtility.SetDirty(archive);EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }
    }
}
