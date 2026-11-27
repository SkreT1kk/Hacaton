using System.IO;
using Hacaton.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Hacaton.Editor
{
    // Scene authoring lives in the Editor. The player uses the saved hierarchy.
    public static class LocalGameSceneBuilder
    {
        private static TMP_FontAsset font;
        private const string ScenePath = "Assets/Scenes/TerritoryGame.unity";

        [MenuItem("Tools/Hacaton/Open local game")]
        public static void OpenOrCreate()
        {
            if (File.Exists(ScenePath)) { EditorSceneManager.OpenScene(ScenePath); return; }
            Create();
        }

        public static string Create()
        {
            if (File.Exists(ScenePath)) return "Scene already exists. Open it instead of replacing it.";
            if (EditorSceneManager.GetActiveScene().isDirty) return "Save the current scene before creating the game scene.";
            Directory.CreateDirectory("Assets/UI");
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/TerritoryFont.asset");
            if (!font)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
                if (!source) return "Import TMP Essentials before creating the scene.";
                font = TMP_FontAsset.CreateFontAsset(source, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                font.name = "TerritoryFont";
                string missing;
                font.TryAddCharacters("АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя0123456789×²—·→", out missing);
                if (!string.IsNullOrEmpty(missing)) return "Font is missing required glyphs: " + missing;
                AssetDatabase.CreateAsset(font, "Assets/UI/TerritoryFont.asset");
                foreach (var texture in font.atlasTextures) AssetDatabase.AddObjectToAsset(texture, font);
                AssetDatabase.AddObjectToAsset(font.material, font);
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0, 0, -10);
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Palette.Paper; camera.orthographic = true;

            var canvasObject = new GameObject("GameCanvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 900);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var controller = new GameObject("LocalGame").AddComponent<LocalGameController>();
            Transform root = canvasObject.transform;
            var backdrop = Panel(root, "Paper", Palette.Paper); Stretch(backdrop);

            var game = Rect(root, "Game"); Stretch(game); controller.GamePanel = game.gameObject;
            Text(game, "Brand", "ТОЧКИ.", 42, Palette.Ink, 48, 32, 300, 58, true);
            Text(game, "Subtitle", "ЗАХВАТ ТЕРРИТОРИЙ", 13, Palette.Muted, 50, 94, 310, 22);
            controller.MenuButton = Button(game, "MenuButton", "В меню", 130, 42, Palette.Soft, Palette.Ink);
            RightTop(controller.MenuButton.GetComponent<RectTransform>(), -48, 45, 130, 42);
            var rule = Panel(game, "HeaderRule", Palette.Grid); StretchHorizontal(rule, 48, 48, 128, 1);

            var field = Rect(game, "FieldArea");
            field.anchorMin = Vector2.zero; field.anchorMax = Vector2.one;
            field.offsetMin = new Vector2(48, 96); field.offsetMax = new Vector2(-430, -150);
            var frame = Panel(field, "BoardFrame", Palette.Card);
            var fitter = frame.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            fitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent; fitter.aspectRatio = 1;
            var boardRect = Rect(frame, "Board"); Stretch(boardRect);
            controller.BoardView = boardRect.gameObject.AddComponent<BoardGraphic>();
            controller.BoardView.raycastTarget = true;
            controller.BoardLabel = Text(game, "BoardInfo", "", 13, Palette.Muted, 48, 0, 700, 26);
            BottomLeft(controller.BoardLabel.rectTransform, 50, 50, 700, 26);

            var side = Rect(game, "Sidebar");
            side.anchorMin = new Vector2(1, 0); side.anchorMax = Vector2.one;
            side.offsetMin = new Vector2(-388, 96); side.offsetMax = new Vector2(-48, -150);
            Text(side, "TurnCaption", "СЕЙЧАС ИГРАЕТ", 12, Palette.Muted, 0, 0, 340, 24);
            controller.TurnDot = Panel(side, "TurnDot", Palette.Ink).GetComponent<UnityEngine.UI.Image>();
            Fixed(controller.TurnDot.rectTransform, 0, 45, 12, 12);
            controller.TurnLabel = Text(side, "CurrentPlayer", "Ход чёрных", 30, Palette.Ink, 26, 30, 310, 44, true);
            var scores = Panel(side, "Scores", Palette.Card); Fixed(scores, 0, 100, 340, 140);
            controller.BlackMarker = Panel(scores, "BlackMarker", Palette.Ink).GetComponent<UnityEngine.UI.Image>(); Fixed(controller.BlackMarker.rectTransform, 0, 0, 170, 4);
            controller.RedMarker = Panel(scores, "RedMarker", Palette.Red).GetComponent<UnityEngine.UI.Image>(); Fixed(controller.RedMarker.rectTransform, 170, 0, 170, 4);
            Text(scores, "BlackName", "ЧЁРНЫЕ", 12, Palette.Ink, 20, 20, 135, 22);
            Text(scores, "RedName", "КРАСНЫЕ", 12, Palette.Red, 190, 20, 135, 22);
            controller.BlackScore = Text(scores, "BlackScore", "0", 48, Palette.Ink, 18, 48, 140, 64, true);
            controller.RedScore = Text(scores, "RedScore", "0", 48, Palette.Red, 188, 48, 140, 64, true);
            Text(scores, "BlackUnits", "клеток²", 13, Palette.Muted, 20, 112, 130, 20);
            Text(scores, "RedUnits", "клеток²", 13, Palette.Muted, 190, 112, 130, 20);
            var separator = Panel(scores, "Separator", Palette.Grid); Fixed(separator, 169, 22, 1, 98);
            controller.StatusLabel = Text(side, "Status", "", 18, Palette.Muted, 0, 268, 340, 94);
            controller.EndTurnButton = Button(side, "EndTurn", "Передать ход", 340, 56, Palette.Ink, Palette.Card); Fixed(controller.EndTurnButton.GetComponent<RectTransform>(), 0, 380, 340, 56);
            controller.CancelButton = Button(side, "CancelTurn", "Отменить действия", 340, 50, Palette.Soft, Palette.Ink); Fixed(controller.CancelButton.GetComponent<RectTransform>(), 0, 448, 340, 50);
            controller.FinishButton = Button(side, "Finish", "Предложить завершение", 340, 48, Palette.Paper, Palette.Muted); Fixed(controller.FinishButton.GetComponent<RectTransform>(), 0, 510, 340, 48);
            Text(side, "Keyboard", "ПРОБЕЛ — ПЕРЕДАТЬ ХОД\nESC — ОТМЕНИТЬ ДЕЙСТВИЯ", 13, Palette.Muted, 0, 586, 340, 48);

            var title = Panel(root, "Title", Palette.Paper); Stretch(title); controller.TitlePanel = title.gameObject;
            Text(title, "Edition", "ИГРА НА БУМАГЕ  /  ДЛЯ ДВОИХ", 14, Palette.Muted, 64, 52, 600, 25);
            Text(title, "Title", "ТОЧКИ.", 108, Palette.Ink, 58, 134, 660, 145, true);
            Text(title, "Pitch", "Замкните линию.\nЗахватите больше.", 38, Palette.Ink, 64, 300, 610, 110);
            Text(title, "Description", "Два цвета. Одно поле.\nСоединяйте точки, окружайте соперника\nи превращайте линии в свою территорию.", 21, Palette.Muted, 66, 440, 610, 112);
            Text(title, "SizeCaption", "РАЗМЕР ПОЛЯ", 12, Palette.Muted, 66, 585, 240, 24);
            controller.SizeLabel = Text(title, "SizeValue", "10 × 10", 23, Palette.Ink, 370, 577, 200, 38, true);
            controller.SizeSlider = Slider(title, 66, 630, 450);
            Text(title, "MinSize", "4", 12, Palette.Muted, 66, 662, 60, 22);
            Text(title, "MaxSize", "20", 12, Palette.Muted, 495, 662, 60, 22);
            controller.StartButton = Button(title, "StartLocal", "Играть вдвоём   →", 450, 62, Palette.Red, Palette.Card); Fixed(controller.StartButton.GetComponent<RectTransform>(), 66, 726, 450, 62);
            controller.QuitButton = Button(title, "Quit", "Выход", 120, 40, Palette.Paper, Palette.Muted); Fixed(controller.QuitButton.GetComponent<RectTransform>(), 66, 811, 120, 40);
            var artworkArea = Rect(title, "ArtworkArea"); artworkArea.anchorMin = new Vector2(0.5f, 0); artworkArea.anchorMax = Vector2.one; artworkArea.offsetMin = new Vector2(32, 130); artworkArea.offsetMax = new Vector2(-64, -130);
            var artwork = Panel(artworkArea, "PaperBoard", Palette.Card);
            var artFitter = artwork.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>(); artFitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent; artFitter.aspectRatio = 1;
            var illustration = Rect(artwork, "Illustration"); Stretch(illustration);
            var preview = illustration.gameObject.AddComponent<BoardGraphic>(); preview.PreviewSize = 8; preview.InputEnabled = false; preview.raycastTarget = false;
            Text(title, "LocalCaption", "ЗА ОДНИМ КОМПЬЮТЕРОМ", 12, Palette.Muted, 0, 0, 500, 24);
            var localCaption = title.Find("LocalCaption").GetComponent<RectTransform>();
            localCaption.anchorMin = localCaption.anchorMax = new Vector2(0.75f, 0); localCaption.pivot = new Vector2(0.5f, 0); localCaption.anchoredPosition = new Vector2(0, 88); localCaption.sizeDelta = new Vector2(500, 24);
            title.Find("LocalCaption").GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;

            controller.RulesButton = Button(root, "RulesButton", "Правила игры", 158, 38, Palette.Paper, Palette.Muted);
            BottomRight(controller.RulesButton.GetComponent<RectTransform>(), -48, 36, 158, 38);

            var modal = Panel(root, "Modal", Palette.Alpha(Palette.Ink, 0.55f)); Stretch(modal); modal.GetComponent<UnityEngine.UI.Image>().raycastTarget = true; controller.ModalPanel = modal.gameObject;
            var dialog = Panel(modal, "Dialog", Palette.Card); dialog.anchorMin = dialog.anchorMax = new Vector2(0.5f, 0.5f); dialog.pivot = new Vector2(0.5f, 0.5f); dialog.anchoredPosition = Vector2.zero; dialog.sizeDelta = new Vector2(680, 630);
            var accent = Panel(dialog, "Accent", Palette.Red); Fixed(accent, 40, 38, 50, 4);
            controller.ModalTitle = Text(dialog, "Title", "", 32, Palette.Ink, 40, 68, 600, 86, true);
            controller.ModalBody = Text(dialog, "Body", "", 20, Palette.Muted, 40, 167, 600, 304);
            controller.ModalAcceptButton = Button(dialog, "Accept", "", 600, 54, Palette.Red, Palette.Card); Fixed(controller.ModalAcceptButton.GetComponent<RectTransform>(), 40, 490, 600, 54);
            controller.ModalRejectButton = Button(dialog, "Reject", "", 600, 42, Palette.Card, Palette.Muted); Fixed(controller.ModalRejectButton.GetComponent<RectTransform>(), 40, 554, 600, 42);
            controller.ModalAcceptLabel = controller.ModalAcceptButton.GetComponentInChildren<TMP_Text>();
            controller.ModalRejectLabel = controller.ModalRejectButton.GetComponentInChildren<TMP_Text>();
            modal.gameObject.SetActive(false);
            game.gameObject.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            var builds = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!builds.Exists(item => item.path == ScenePath)) builds.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = builds.ToArray();
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = controller.gameObject;
            return "Created " + ScenePath;
        }

        private static RectTransform Rect(Transform parent, string name)
        {
            var obj = new GameObject(name, typeof(RectTransform)); obj.transform.SetParent(parent, false);
            return obj.GetComponent<RectTransform>();
        }
        private static RectTransform Panel(Transform parent, string name, Color color)
        {
            var rect = Rect(parent, name); var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = color; image.raycastTarget = false; return rect;
        }
        private static TMP_Text Text(Transform parent, string name, string value, float size, Color color, float x, float y, float width, float height, bool bold = false)
        {
            var rect = Rect(parent, name); Fixed(rect, x, y, width, height);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>(); text.font = font; text.text = value; text.fontSize = size; text.color = color;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal; text.alignment = TextAlignmentOptions.TopLeft;
            text.textWrappingMode = TextWrappingModes.Normal; text.overflowMode = TextOverflowModes.Overflow; text.raycastTarget = false;
            return text;
        }
        private static UnityEngine.UI.Button Button(Transform parent, string name, string value, float width, float height, Color background, Color foreground)
        {
            var rect = Panel(parent, name, background); Fixed(rect, 0, 0, width, height);
            var image = rect.GetComponent<UnityEngine.UI.Image>(); image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.normalColor = Color.white; colors.highlightedColor = new Color(0.89f, 0.89f, 0.89f); colors.pressedColor = new Color(0.76f, 0.76f, 0.76f); colors.disabledColor = new Color(1, 1, 1, 0.35f); colors.fadeDuration = 0.12f; button.colors = colors;
            var label = Text(rect, "Label", value, 19, foreground, 0, 0, width, height, true); Stretch(label.rectTransform); label.alignment = TextAlignmentOptions.Center;
            return button;
        }
        private static UnityEngine.UI.Slider Slider(Transform parent, float x, float y, float width)
        {
            var root = Rect(parent, "SizeSlider"); Fixed(root, x, y, width, 26);
            var background = Panel(root, "Track", Palette.Grid); background.anchorMin = new Vector2(0, 0.4f); background.anchorMax = new Vector2(1, 0.6f); background.offsetMin = background.offsetMax = Vector2.zero;
            var fillArea = Rect(root, "FillArea"); fillArea.anchorMin = new Vector2(0, 0.4f); fillArea.anchorMax = new Vector2(1, 0.6f); fillArea.offsetMin = fillArea.offsetMax = Vector2.zero;
            var fill = Panel(fillArea, "Fill", Palette.Red); Stretch(fill);
            var handleArea = Rect(root, "HandleArea"); Stretch(handleArea);
            var handle = Panel(handleArea, "Handle", Palette.Red); handle.sizeDelta = new Vector2(18, 26); handle.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var slider = root.gameObject.AddComponent<UnityEngine.UI.Slider>(); slider.minValue = 4; slider.maxValue = 20; slider.wholeNumbers = true; slider.value = 10;
            slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = handle.GetComponent<UnityEngine.UI.Image>();
            var hit = root.gameObject.AddComponent<UnityEngine.UI.Image>(); hit.color = Palette.Alpha(Palette.Card, 0); hit.raycastTarget = true;
            return slider;
        }
        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static void Fixed(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
        }
        private static void RightTop(RectTransform rect, float x, float y, float width, float height) { Fixed(rect, x, y, width, height); rect.anchorMin = rect.anchorMax = Vector2.one; rect.pivot = Vector2.one; }
        private static void BottomLeft(RectTransform rect, float x, float y, float width, float height) { Fixed(rect, x, 0, width, height); rect.anchorMin = rect.anchorMax = Vector2.zero; rect.pivot = Vector2.zero; rect.anchoredPosition = new Vector2(x, y); }
        private static void BottomRight(RectTransform rect, float x, float y, float width, float height) { BottomLeft(rect, x, y, width, height); rect.anchorMin = rect.anchorMax = new Vector2(1, 0); rect.pivot = new Vector2(1, 0); }
        private static void StretchHorizontal(RectTransform rect, float left, float right, float top, float height) { rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one; rect.pivot = new Vector2(0.5f, 1); rect.offsetMin = new Vector2(left, -top - height); rect.offsetMax = new Vector2(-right, -top); }
    }
}
