using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hacaton.Editor
{
    public static class ApplyTagesschrift
    {
        [MenuItem("Tools/Hacaton/Apply Tagesschrift font")]
        public static string Apply()
        {
            if(EditorApplication.isPlaying)return "Stop Play Mode first.";
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Fonts/TagesschriftCyrillic-Regular SDF.asset");
            if(!font)return "Font asset not found.";
            font.isMultiAtlasTexturesEnabled=true;
            var fallback=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if(fallback && !font.fallbackFontAssetTable.Contains(fallback))font.fallbackFontAssetTable.Add(fallback);
            int count=0;
            foreach(var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                foreach(var label in root.GetComponentsInChildren<TMP_Text>(true))
                {label.font=font;EditorUtility.SetDirty(label);count++;}
            var settings=AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
            if(settings)
            {
                var serialized=new SerializedObject(settings);var property=serialized.FindProperty("m_defaultFontAsset");
                if(property!=null){property.objectReferenceValue=font;serialized.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(settings);}
            }
            EditorUtility.SetDirty(font);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            return "Updated "+count+" labels and TMP default font.";
        }
    }
}
