using Hacaton.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Hacaton.Editor
{
    public static class LivingMapTheme
    {
        [MenuItem("Tools/Hacaton/Apply living map")]
        public static string Apply()
        {
            if(EditorApplication.isPlaying)return "Stop Play Mode first.";
            var game=Object.FindAnyObjectByType<LocalGameController>();
            const string path="Assets/UI/Art/LivingMap.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.maxTextureSize=2048;importer.mipmapEnabled=false;importer.SaveAndReimport();
            var map=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            const string atlasPath="Assets/UI/Art/LivingMapAtlas.png";
            var atlasImporter=(TextureImporter)AssetImporter.GetAtPath(atlasPath); atlasImporter.textureType=TextureImporterType.Sprite;atlasImporter.spriteImportMode=SpriteImportMode.Single;atlasImporter.mipmapEnabled=false;atlasImporter.SaveAndReimport();
            var atlas=AssetDatabase.LoadAssetAtPath<Sprite>(atlasPath);
            var canvas=game.TitlePanel.GetComponentInParent<Canvas>();
            var parchmentButton=Plaque(false);var waxButton=Plaque(true);
            foreach(var image in canvas.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                if(image.gameObject==game.TitlePanel||image.gameObject==game.Online.Panel||image.name=="Paper")
                {image.sprite=image.name=="Paper"?atlas:map;image.type=UnityEngine.UI.Image.Type.Simple;image.color=Color.white;}
                else if(image.name=="PaperBoard"||image.name=="BoardFrame"||image.name=="ConnectionSheet")
                {image.sprite=null;image.color=new Color(1,.96f,.84f,.48f);}
                if(image.GetComponent<UnityEngine.UI.Button>())
                {
                    bool primary=image.sprite==waxButton || image.color.r>image.color.g*1.45f;
                    image.sprite=primary?waxButton:parchmentButton;image.type=UnityEngine.UI.Image.Type.Sliced;image.color=Color.white;
                    var outline=image.GetComponent<UnityEngine.UI.Outline>();if(!outline)outline=image.gameObject.AddComponent<UnityEngine.UI.Outline>();
                    outline.effectColor=new Color(.28f,.16f,.06f,.34f);outline.effectDistance=new Vector2(1,-1);
                }
                EditorUtility.SetDirty(image);
            }
            foreach(var trim in canvas.GetComponentsInChildren<PaperTrim>(true))if(trim.name=="PaperBinding")trim.gameObject.SetActive(false);
            foreach(var label in canvas.GetComponentsInChildren<TMP_Text>(true))
            {
                if(label.name=="Pitch")label.text="Возведите башни.\nОбведите свои владения.";
                EditorUtility.SetDirty(label);
            }
            game.RulesButton.GetComponentInChildren<TMP_Text>().text="Правила";
            var sidebar=game.GamePanel.transform.Find("Sidebar");
            var legend=sidebar.Find("MapLegend");if(legend)legend.gameObject.SetActive(false);
            var side=(RectTransform)sidebar;
            side.anchorMin=new Vector2(.715f,.09f);side.anchorMax=new Vector2(.715f,.89f);
            side.offsetMin=Vector2.zero;side.offsetMax=new Vector2(340,0);
            var field=(RectTransform)game.GamePanel.transform.Find("FieldArea");
            field.anchorMin=new Vector2(.035f,.075f);field.anchorMax=new Vector2(.635f,.855f);field.offsetMin=field.offsetMax=Vector2.zero;
            foreach(var image in field.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                if(image.name=="BoardFrame"||image.name=="PaperBoard")image.color=Color.clear;
            var brand=sidebar.Find("Brand").GetComponent<TMP_Text>();brand.fontSize=44;brand.alignment=TextAlignmentOptions.Center;brand.rectTransform.sizeDelta=new Vector2(340,76);
            var scores=sidebar.Find("Scores");
            foreach(var prefix in new[]{"Black","Red"})
            {
                var card=scores.Find(prefix+"Card").GetComponent<UnityEngine.UI.Image>();
                card.sprite=Shield();card.type=UnityEngine.UI.Image.Type.Simple;
                card.color=prefix=="Black"?new Color(.37f,.33f,.23f):new Color(.68f,.24f,.15f);
                card.GetComponent<RectTransform>().sizeDelta=new Vector2(163,140);
                scores.Find(prefix+"Score").GetComponent<TMP_Text>().color=Palette.Card;
                var caption=scores.Find(prefix+"Name").GetComponent<TMP_Text>();caption.text="Площадь";caption.color=Palette.Card;
                scores.Find(prefix+"Units").gameObject.SetActive(false);
                scores.Find(prefix+"Marker").gameObject.SetActive(false);
            }
            var banner=game.GamePanel.transform.Find("MapBanner");
            if(!banner){banner=new GameObject("MapBanner",typeof(RectTransform),typeof(TextMeshProUGUI)).transform;banner.SetParent(game.GamePanel.transform,false);}
            var heading=banner.GetComponent<TMP_Text>();heading.font=brand.font;heading.text="ЖИВАЯ КАРТА";heading.fontSize=45;heading.color=Palette.Ink;heading.alignment=TextAlignmentOptions.Center;heading.raycastTarget=false;
            heading.rectTransform.anchorMin=new Vector2(.03f,.885f);heading.rectTransform.anchorMax=new Vector2(.55f,.987f);heading.rectTransform.offsetMin=heading.rectTransform.offsetMax=Vector2.zero;
            var turnPlate=sidebar.Find("TurnPlate");
            if(!turnPlate)
            {
                turnPlate=new GameObject("TurnPlate",typeof(RectTransform),typeof(UnityEngine.UI.Image)).transform;
                turnPlate.SetParent(sidebar,false);
            }
            turnPlate.SetAsFirstSibling();
            var badge=(RectTransform)turnPlate;
            badge.anchorMin=badge.anchorMax=new Vector2(0,1);badge.pivot=new Vector2(0,1);
            badge.anchoredPosition=new Vector2(0,-266);badge.sizeDelta=new Vector2(340,49);
            var plate=turnPlate.GetComponent<UnityEngine.UI.Image>();
            plate.sprite=parchmentButton;plate.type=UnityEngine.UI.Image.Type.Sliced;plate.raycastTarget=false;
            game.TurnDot.gameObject.SetActive(false);
            game.TurnLabel.rectTransform.anchoredPosition=new Vector2(0,-268);
            game.TurnLabel.rectTransform.sizeDelta=new Vector2(340,46);
            sidebar.Find("Keyboard").gameObject.SetActive(false);
            game.EndTurnButton.GetComponentInChildren<TMP_Text>().text="Ход";
            game.CancelButton.GetComponentInChildren<TMP_Text>().text="Отмена";
            game.FinishButton.GetComponentInChildren<TMP_Text>().text="Завершить";
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            return "Living map background, parchment panels and castle tower markers applied.";
        }
        private static Sprite Plaque(bool red)
        {
            string path=red?"Assets/UI/MapWaxButton.asset":"Assets/UI/MapParchmentButton.asset";
            var existing=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(existing)return existing;
            const int size=64;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            PaintPlaque(texture,red);
            var sprite=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(13,13,13,13));
            AssetDatabase.CreateAsset(sprite,path);AssetDatabase.AddObjectToAsset(texture,sprite);return sprite;
        }
        [MenuItem("Tools/Hacaton/Thin button borders")]
        public static string ThinButtonBorders()
        {
            foreach(bool red in new[]{false,true})
            {
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(red?"Assets/UI/MapWaxButton.asset":"Assets/UI/MapParchmentButton.asset");
                if(!sprite)continue;
                PaintPlaque(sprite.texture,red);
                EditorUtility.SetDirty(sprite.texture);
            }
            AssetDatabase.SaveAssets();
            return "Button borders made thinner; Canvas positions unchanged.";
        }
        private static void PaintPlaque(Texture2D texture,bool red)
        {
            const int size=64;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                int a=Mathf.Min(x,size-1-x), b=Mathf.Min(y,size-1-y);
                float edge=Mathf.Min(Mathf.Min(a,b),(a+b-9)*.707f);
                float grain=.035f*Mathf.Sin(x*2.31f+y*.73f)*Mathf.Sin(y*1.9f);
                var face=Color.Lerp(red?new Color(.48f,.12f,.065f):new Color(.83f,.66f,.43f),
                    red?new Color(.70f,.23f,.13f):new Color(1,.89f,.68f),y/(float)(size-1)+grain);
                Color color=edge<0?Color.clear:edge<1?new Color(.32f,.20f,.10f):
                    edge<2?new Color(.89f,.69f,.38f):edge<3.5f?new Color(.51f,.34f,.16f):
                    edge<4.5f?new Color(.97f,.81f,.52f):face;
                texture.SetPixel(x,y,color);
            }
            texture.Apply();
        }
        private static Sprite Shield()
        {
            const string path="Assets/UI/MapShield.asset";
            var existing=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(existing)return existing;
            var texture=new Texture2D(128,128,TextureFormat.RGBA32,false);
            for(int y=0;y<128;y++)for(int x=0;x<128;x++)
            {
                float edge=Mathf.Min(60-Mathf.Abs(x-63.5f),125-y);
                edge=Mathf.Min(edge,y-3-Mathf.Abs(x-63.5f)*.48f);
                texture.SetPixel(x,y,edge<0?Color.clear:edge<2?new Color(.28f,.20f,.10f):edge<5?new Color(.95f,.78f,.48f):Color.Lerp(new Color(.66f,.59f,.47f),Color.white,y/127f));
            }
            texture.Apply();var sprite=Sprite.Create(texture,new Rect(0,0,128,128),new Vector2(.5f,.5f));
            AssetDatabase.CreateAsset(sprite,path);AssetDatabase.AddObjectToAsset(texture,sprite);return sprite;
        }
    }
}



