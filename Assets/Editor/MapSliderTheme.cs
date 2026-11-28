using Hacaton.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hacaton.Editor
{
    public static class MapSliderTheme
    {
        [MenuItem("Tools/Hacaton/Style size sliders")]
        public static string Apply()
        {
            if (EditorApplication.isPlaying) return "Stop Play Mode first.";
            var game=Object.FindAnyObjectByType<LocalGameController>();
            if (!game || !game.SizeSlider || !game.Online || !game.Online.SizeSlider) return "Open the completed game scene first.";
            var track=Sprite("Assets/UI/MapSliderTrack.asset",false,false);
            var fill=Sprite("Assets/UI/MapSliderFill.asset",true,false);
            var knob=Sprite("Assets/UI/MapSliderKnob.asset",true,true);
            Style(game.SizeSlider,track,fill,knob);
            Style(game.Online.SizeSlider,track,fill,knob);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            return "Both size sliders now use a map-style track and wax seal handle.";
        }

        private static void Style(UnityEngine.UI.Slider slider,Sprite track,Sprite fill,Sprite knob)
        {
            var root=slider.transform;
            var trackRect=(RectTransform)root.Find("Track");
            var fillArea=(RectTransform)root.Find("FillArea");
            trackRect.anchorMin=new Vector2(0,.33f);trackRect.anchorMax=new Vector2(1,.67f);
            trackRect.offsetMin=trackRect.offsetMax=Vector2.zero;
            fillArea.anchorMin=trackRect.anchorMin;fillArea.anchorMax=trackRect.anchorMax;
            fillArea.offsetMin=fillArea.offsetMax=Vector2.zero;
            var trackImage=trackRect.GetComponent<UnityEngine.UI.Image>();
            trackImage.sprite=track;trackImage.type=UnityEngine.UI.Image.Type.Sliced;trackImage.color=Color.white;
            var fillImage=root.Find("FillArea/Fill").GetComponent<UnityEngine.UI.Image>();
            fillImage.sprite=fill;fillImage.type=UnityEngine.UI.Image.Type.Sliced;fillImage.color=Color.white;
            var handle=(RectTransform)root.Find("HandleArea/Handle");
            handle.anchorMin=new Vector2(handle.anchorMin.x,.5f);
            handle.anchorMax=new Vector2(handle.anchorMax.x,.5f);
            // Slider drives the handle's vertical anchors to 0..1, so height is root height + sizeDelta.y.
            handle.pivot=new Vector2(.5f,.5f);handle.sizeDelta=new Vector2(28,2);
            var handleImage=handle.GetComponent<UnityEngine.UI.Image>();
            handleImage.sprite=knob;handleImage.type=UnityEngine.UI.Image.Type.Simple;handleImage.color=Color.white;
            slider.targetGraphic=handleImage;
        }

        private static Sprite Sprite(string path,bool red,bool circle)
        {
            var existing=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(existing)return existing;
            const int w=64;
            int h=circle?64:16;
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                Color color;
                if(circle)
                {
                    float radius=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(32,32));
                    color=radius>30?Color.clear:radius>27?new Color(.28f,.16f,.07f):
                        radius>24?new Color(.91f,.72f,.36f):radius>21?new Color(.45f,.20f,.09f):
                        Color.Lerp(new Color(.58f,.13f,.08f),new Color(.78f,.30f,.17f),y/63f);
                }
                else
                {
                    float nearestX=Mathf.Clamp(x+.5f,8,56);
                    float radius=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(nearestX,8));
                    color=radius>8?Color.clear:red?
                        (radius>6.5f?new Color(.54f,.22f,.10f):new Color(.68f,.22f,.13f)):
                        (radius>6.5f?new Color(.48f,.35f,.22f):new Color(.72f,.58f,.39f));
                }
                texture.SetPixel(x,y,color);
            }
            texture.Apply();
            var border=circle?Vector4.zero:new Vector4(8,8,8,8);
            var sprite=UnityEngine.Sprite.Create(texture,new Rect(0,0,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,border);
            AssetDatabase.CreateAsset(sprite,path);AssetDatabase.AddObjectToAsset(texture,sprite);
            return sprite;
        }
    }
}
