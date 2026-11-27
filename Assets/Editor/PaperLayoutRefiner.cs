using Hacaton.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hacaton.Editor
{
    public static class PaperLayoutRefiner
    {
        [MenuItem("Tools/Hacaton/Refine paper layout")]
        public static void ApplyMenu() { Apply(); }

        public static string Apply()
        {
            if(EditorApplication.isPlaying) return "Stop Play Mode first.";
            var game=Object.FindAnyObjectByType<LocalGameController>();
            if(!game) return "Open TerritoryGame first.";
            AssetDatabase.Refresh();
            var regular=FontAsset("PTSerif-Regular","PaperText");
            var bold=FontAsset("PTSerif-Bold","PaperHeadings");
            var canvas=game.TitlePanel.GetComponentInParent<Canvas>().transform;
            foreach(var text in canvas.GetComponentsInChildren<TMP_Text>(true))
            {
                bool heading=text.fontSize>=30;
                bool button=text.GetComponentInParent<UnityEngine.UI.Button>();
                text.font=heading||button?bold:regular;
                text.fontStyle=FontStyles.Normal;
                text.characterSpacing=0;text.wordSpacing=0;text.lineSpacing=0;
                text.margin=Vector4.zero;
                if(button){text.fontSize=20;text.alignment=TextAlignmentOptions.Center;text.textWrappingMode=TextWrappingModes.NoWrap;text.overflowMode=TextOverflowModes.Ellipsis;}
                EditorUtility.SetDirty(text);
            }
            var title=game.TitlePanel.transform;
            Hide(title,"Edition");Hide(title,"Description");Hide(title,"LocalCaption");
            Place(title.Find("Title"),80,168,530,128);Text(title,"Title").fontSize=84;
            Place(title.Find("TitleBrush"),80,302,390,7);
            Place(title.Find("Pitch"),80,346,530,94);Text(title,"Pitch").fontSize=29;
            Place(title.Find("SizeCaption"),80,500,240,28);Text(title,"SizeCaption").fontSize=15;
            Place(game.SizeLabel.transform,364,486,170,48);game.SizeLabel.font=bold;game.SizeLabel.fontSize=30;game.SizeLabel.alignment=TextAlignmentOptions.Right;
            Place(game.SizeSlider.transform,80,550,450,26);
            game.SizeSlider.handleRect.sizeDelta=new Vector2(18,0);
            Place(title.Find("MinSize"),80,582,60,24);Place(title.Find("MaxSize"),510,582,60,24);
            Place(game.StartButton.transform,80,646,450,60);Place(game.QuitButton.transform,80,728,120,40);
            game.StartButton.GetComponentInChildren<TMP_Text>().text="Играть вдвоём";
            if(game.Online&&game.Online.OpenButton)
            {
                Place(game.Online.OpenButton.transform,80,716,450,54);Place(game.QuitButton.transform,80,802,120,40);
                game.StartButton.GetComponentInChildren<TMP_Text>().text="За одним компьютером";
            }

            var panel=game.GamePanel.transform;
            var side=(RectTransform)panel.Find("Sidebar");side.offsetMin=new Vector2(-388,70);side.offsetMax=new Vector2(-48,-70);
            var field=(RectTransform)panel.Find("FieldArea");field.offsetMin=new Vector2(48,70);field.offsetMax=new Vector2(-430,-70);
            Hide(panel,"Subtitle");Hide(panel,"HeaderRule");Hide(side,"TurnCaption");
            var brand=panel.Find("Brand");if(!brand)brand=side.Find("Brand");brand.SetParent(side,false);Place(brand,0,0,340,76);
            var brandText=brand.GetComponent<TMP_Text>();brandText.text="ТОЧКИ";brandText.font=bold;brandText.fontSize=44;brandText.alignment=TextAlignmentOptions.Center;
            var brush=panel.Find("BrandBrush");if(!brush)brush=side.Find("BrandBrush");brush.SetParent(side,false);Place(brush,48,78,244,5);
            var scores=side.Find("Scores");Place(scores,0,110,340,140);
            var scoresImage=scores.GetComponent<UnityEngine.UI.Image>();scoresImage.color=Palette.Alpha(Palette.Card,0);
            var corner=RoundedSprite();
            Card(scores,"BlackCard",0,163,Palette.Card,corner);Card(scores,"RedCard",177,163,Color.Lerp(Palette.Card,Palette.Red,0.10f),corner);
            for(int i=0;i<2;i++)
            {
                float x=i==0?14:191;
                string prefix=i==0?"Black":"Red";
                Place(scores.Find(prefix+"Name"),x,13,135,25);
                var name=Text(scores,prefix+"Name");name.text=i==0?"Чёрные":"Красные";name.fontSize=17;name.alignment=TextAlignmentOptions.Center;
                Place(scores.Find(prefix+"Score"),x,40,135,66);
                var number=Text(scores,prefix+"Score");number.font=bold;number.fontSize=44;number.alignment=TextAlignmentOptions.Center;number.overflowMode=TextOverflowModes.Ellipsis;
                Place(scores.Find(prefix+"Units"),x,110,135,22);
                var units=Text(scores,prefix+"Units");units.text="площадь, кл.²";units.fontSize=12;units.alignment=TextAlignmentOptions.Center;
                Place(scores.Find(prefix+"Marker"),i==0?8:185,0,147,3);
            }
            Hide(scores,"Separator");
            Place(game.TurnDot.transform,16,287,9,9);Place(game.TurnLabel.transform,36,268,288,46);
            game.TurnLabel.font=bold;game.TurnLabel.fontSize=25;game.TurnLabel.alignment=TextAlignmentOptions.Center;
            Place(game.StatusLabel.transform,10,326,320,72);game.StatusLabel.fontSize=17;game.StatusLabel.alignment=TextAlignmentOptions.Top;
            Place(game.EndTurnButton.transform,0,420,340,52);Place(game.CancelButton.transform,0,486,340,48);Place(game.FinishButton.transform,0,548,340,48);
            Place(side.Find("Keyboard"),8,616,324,42);Text(side,"Keyboard").fontSize=11;Text(side,"Keyboard").alignment=TextAlignmentOptions.Center;
            game.MenuButton.transform.SetParent(side,false);Place(game.MenuButton.transform,0,674,340,38);
            foreach(var button in canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                var image=button.GetComponent<UnityEngine.UI.Image>();image.sprite=corner;image.type=UnityEngine.UI.Image.Type.Sliced;
                var label=button.GetComponentInChildren<TMP_Text>();label.rectTransform.offsetMin=new Vector2(12,2);label.rectTransform.offsetMax=new Vector2(-12,-2);
                var outline=image.GetComponent<UnityEngine.UI.Outline>();if(!outline)outline=image.gameObject.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor=Palette.Alpha(Palette.Ink,0.15f);outline.effectDistance=new Vector2(1,-1);
            }
            game.EndTurnButton.GetComponent<UnityEngine.UI.Image>().color=Palette.Red;
            foreach(var redButton in new[]{game.StartButton,game.EndTurnButton,game.ModalAcceptButton})
                redButton.GetComponentInChildren<TMP_Text>(true).color=Color.white;
            Footer(game.RulesButton.transform,-214,158);Footer(game.SoundButton.transform,-48,145);
            game.RulesButton.GetComponentInChildren<TMP_Text>().text="Правила";
            game.ModalTitle.font=bold;game.ModalTitle.fontSize=29;game.ModalBody.font=regular;game.ModalBody.fontSize=18;
            if(game.Feedback&&game.Feedback.Caption){game.Feedback.Caption.rectTransform.anchoredPosition=new Vector2(0,-25);game.Feedback.Caption.font=bold;game.Feedback.Caption.fontSize=19;}
            var boardInfo=game.BoardLabel.rectTransform;boardInfo.anchoredPosition=new Vector2(50,24);
            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            return "Aligned paper UI; static PT Serif, matching score cards, compact sidebar and clean menu.";
        }
        private static TMP_FontAsset FontAsset(string file,string name)
        {
            string path="Assets/UI/"+name+".asset";
            var asset=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);if(asset)return asset;
            var font=AssetDatabase.LoadAssetAtPath<Font>("Assets/UI/Fonts/PTSerif/"+file+".ttf");
            asset=TMP_FontAsset.CreateFontAsset(font,90,9,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,true);
            string missing;asset.TryAddCharacters("АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя0123456789×²—·",out missing);
            if(!string.IsNullOrEmpty(missing))throw new System.Exception("Missing glyphs: "+missing);
            asset.name=name;AssetDatabase.CreateAsset(asset,path);
            foreach(var texture in asset.atlasTextures)AssetDatabase.AddObjectToAsset(texture,asset);AssetDatabase.AddObjectToAsset(asset.material,asset);return asset;
        }
        private static Sprite RoundedSprite()
        {
            const string path="Assets/UI/RoundedPaper.asset";
            var saved=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(saved)return saved;
            const int size=64;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);texture.name="RoundedPaperPixels";
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                var q=new Vector2(Mathf.Abs(x-31.5f)-21.5f,Mathf.Abs(y-31.5f)-21.5f);
                float distance=new Vector2(Mathf.Max(q.x,0),Mathf.Max(q.y,0)).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-9;
                texture.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(0.5f-distance)));
            }
            texture.Apply();texture.wrapMode=TextureWrapMode.Clamp;
            var sprite=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(0.5f,0.5f),100,0,SpriteMeshType.FullRect,new Vector4(12,12,12,12));
            sprite.name="RoundedPaper";AssetDatabase.CreateAsset(sprite,path);AssetDatabase.AddObjectToAsset(texture,sprite);return sprite;
        }
        private static void Card(Transform parent,string name,float x,float width,Color tint,Sprite sprite)
        {
            var child=parent.Find(name);if(!child){var obj=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image));obj.transform.SetParent(parent,false);child=obj.transform;}
            child.SetAsFirstSibling();Place(child,x,0,width,140);var image=child.GetComponent<UnityEngine.UI.Image>();image.sprite=sprite;image.type=UnityEngine.UI.Image.Type.Sliced;image.color=tint;image.raycastTarget=false;
        }
        private static TMP_Text Text(Transform parent,string name){return parent.Find(name).GetComponent<TMP_Text>();}
        private static void Hide(Transform parent,string name){var child=parent.Find(name);if(child)child.gameObject.SetActive(false);}
        private static void Place(Transform target,float x,float y,float width,float height)
        {
            var rect=(RectTransform)target;rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(width,height);
        }
        private static void Footer(Transform target,float x,float width)
        {
            var rect=(RectTransform)target;rect.anchorMin=rect.anchorMax=new Vector2(1,0);rect.pivot=new Vector2(1,0);rect.anchoredPosition=new Vector2(x,22);rect.sizeDelta=new Vector2(width,38);
        }
    }
}
