using Hacaton.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hacaton.Editor
{
    public static class PaperThemeBuilder
    {
        [MenuItem("Tools/Hacaton/Apply living paper theme")]
        public static void ApplyMenu() { Apply(); }
        public static string Apply()
        {
            if (EditorApplication.isPlaying) return "Stop Play Mode before applying the theme.";
            var game = Object.FindAnyObjectByType<LocalGameController>();
            if (!game) return "Open TerritoryGame first.";
            AssetDatabase.Refresh();
            const string texturePath = "Assets/UI/Art/WatercolorPaper.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.maxTextureSize = 2048; importer.mipmapEnabled = false; importer.SaveAndReimport();
            var paper = AssetDatabase.LoadAssetAtPath<Sprite>(texturePath);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/PaperSerif.asset");
            if (!font)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/UI/Fonts/CormorantGaramond.ttf");
                font = TMP_FontAsset.CreateFontAsset(source, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,true);
                string missing;
                font.TryAddCharacters("АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя0123456789×²—·→", out missing);
                if (!string.IsNullOrEmpty(missing)) throw new System.Exception("Serif font missing glyphs: " + missing);
                font.name = "PaperSerif"; AssetDatabase.CreateAsset(font,"Assets/UI/PaperSerif.asset");
                foreach (var texture in font.atlasTextures) AssetDatabase.AddObjectToAsset(texture,font);
                AssetDatabase.AddObjectToAsset(font.material,font);
            }
            var canvas = game.TitlePanel.GetComponentInParent<Canvas>().transform;
            foreach (var image in canvas.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                string name = image.name;
                if (name == "Paper" || name == "Title" || name == "BoardFrame" || name == "PaperBoard" || name == "Scores" || name == "Dialog")
                {
                    image.sprite = paper; image.type = UnityEngine.UI.Image.Type.Simple;
                    // White tint deliberately preserves the generated paper texture's colors.
                    image.color = Color.white;
                    if (name == "Paper" || name == "Title") image.color = new Color(0.96f, 0.94f, 0.90f, 1);
                    if (name == "BoardFrame" || name == "PaperBoard")
                    {
                        var shadow = image.GetComponent<UnityEngine.UI.Shadow>();
                        if (!shadow) shadow = image.gameObject.AddComponent<UnityEngine.UI.Shadow>();
                        shadow.effectColor = Palette.Alpha(Palette.Ink,0.17f); shadow.effectDistance = new Vector2(4,-5);
                        var trimObject = image.transform.Find("PaperBinding");
                        if (!trimObject)
                        {
                            var obj = new GameObject("PaperBinding",typeof(RectTransform),typeof(CanvasRenderer),typeof(PaperTrim)); obj.transform.SetParent(image.transform,false);
                            var r=(RectTransform)obj.transform; r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
                            obj.GetComponent<PaperTrim>().raycastTarget=false;
                        }
                    }
                }
                else if (name == "TurnDot" || name == "BlackMarker") image.color=Palette.Ink;
                else if (name == "RedMarker" || name == "Fill" || name == "Handle" || name == "Accent") image.color=Palette.Red;
                else if (name == "Track" || name == "Separator" || name == "HeaderRule") image.color=Palette.Grid;
                else if (name == "EndTurn") image.color=Palette.Ink;
                else if (name == "StartLocal" || name == "Accept") image.color=Palette.Red;
                else if (image.GetComponent<UnityEngine.UI.Button>()) image.color=Palette.Soft;
                EditorUtility.SetDirty(image);
            }
            foreach (var text in canvas.GetComponentsInChildren<TMP_Text>(true))
            {
                bool large = text.fontSize >= 30;
                bool button = text.GetComponentInParent<UnityEngine.UI.Button>();
                if (large || button) { text.font=font; text.fontStyle=FontStyles.Bold; }
                if (button) text.fontSize=24;
                if (text.name == "BlackScore" || text.name == "RedScore") text.fontSize=54;
                if (text.name == "Pitch") { text.font=font;text.fontSize=44;text.fontStyle=FontStyles.Normal; }
                if (!button && text.name != "RedScore" && text.name != "RedName") text.color=large ? Palette.Ink : Palette.Muted;
                if (text.name == "RedScore" || text.name == "RedName") text.color=Palette.Red;
                EditorUtility.SetDirty(text);
            }
            Underline(canvas.Find("Title"), "TitleBrush", new Vector2(65,-288),new Vector2(440,9));
            var sidebar=game.GamePanel.transform.Find("Sidebar");
            Underline(sidebar.Find("BrandBrush")?sidebar:game.GamePanel.transform,"BrandBrush",new Vector2(48,-91),new Vector2(177,5));
            var brandTransform=game.GamePanel.transform.Find("Brand");if(!brandTransform)brandTransform=sidebar.Find("Brand");
            var brand = brandTransform.GetComponent<TMP_Text>();
            brand.rectTransform.anchoredPosition = new Vector2(48,-48);
            brand.fontSize = 38;
            var feedback=game.GetComponent<PaperFeedback>(); if (!feedback) feedback=Undo.AddComponent<PaperFeedback>(game.gameObject);
            game.Feedback=feedback;
            var captionTransform=canvas.Find("CaptureToast");
            if (!captionTransform)
            {
                var obj=new GameObject("CaptureToast",typeof(RectTransform),typeof(TextMeshProUGUI));obj.transform.SetParent(canvas,false);
                captionTransform=obj.transform;
            }
            var caption=captionTransform.GetComponent<TMP_Text>();caption.font=game.StatusLabel.font;caption.fontSize=22;caption.fontStyle=FontStyles.Bold;caption.alignment=TextAlignmentOptions.Center;caption.raycastTarget=false;
            var rect=(RectTransform)captionTransform;rect.anchorMin=rect.anchorMax=new Vector2(0.5f,1);rect.pivot=new Vector2(0.5f,1);rect.anchoredPosition=new Vector2(0,-100);rect.sizeDelta=new Vector2(700,40);
            feedback.Caption=caption;caption.gameObject.SetActive(false);
            var soundTransform=canvas.Find("SoundButton");
            if (!soundTransform)
            {
                var obj=Object.Instantiate(game.RulesButton.gameObject,canvas);obj.name="SoundButton";soundTransform=obj.transform;
            }
            game.SoundButton=soundTransform.GetComponent<UnityEngine.UI.Button>();
            soundTransform.GetComponentInChildren<TMP_Text>().text="Звук: вкл";
            var soundRect=(RectTransform)soundTransform;soundRect.anchorMin=soundRect.anchorMax=Vector2.one;soundRect.pivot=Vector2.one;soundRect.anchoredPosition=new Vector2(-202,-45);soundRect.sizeDelta=new Vector2(145,42);
            game.ModalPanel.transform.SetAsLastSibling();
            EditorUtility.SetDirty(game);EditorUtility.SetDirty(feedback);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            PaperLayoutRefiner.Apply();
            return "Living paper applied with refined typography and layout.";
        }
        private static void Underline(Transform parent,string name,Vector2 position,Vector2 size)
        {
            var found=parent.Find(name);
            if(!found){var obj=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(PaperTrim));obj.transform.SetParent(parent,false);found=obj.transform;}
            var trim=found.GetComponent<PaperTrim>();trim.Underline=true;trim.raycastTarget=false;
            var rect=(RectTransform)found;rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=position;rect.sizeDelta=size;
        }
    }
}
