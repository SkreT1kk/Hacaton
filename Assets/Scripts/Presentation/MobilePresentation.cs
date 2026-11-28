using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hacaton.Presentation
{
    public sealed class MobilePresentation : MonoBehaviour
    {
        private RectTransform safe, frame;
        private Rect lastSafe;
        private int lastWidth, lastHeight;

        private IEnumerator Start()
        {
            if (!Application.isMobilePlatform) yield break;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            // Menu controllers bind their scene references before the visual frame is added.
            yield return null;
            var canvas = GetComponent<Canvas>();
            var children = new Transform[transform.childCount];
            for (int i=0;i<children.Length;i++) children[i]=transform.GetChild(i);
            safe = MakeRect("MobileSafeArea", transform);
            frame = MakeRect("MobileContent", safe);
            frame.anchorMin=frame.anchorMax=new Vector2(.5f,.5f);
            frame.pivot=new Vector2(.5f,.5f);
            foreach(var child in children) child.SetParent(frame,false);
            foreach(var button in frame.GetComponentsInChildren<Button>(true))
            {
                var label=button.GetComponentInChildren<TMP_Text>(true);
                if(!label)continue;
                label.enableAutoSizing=true;label.fontSizeMin=16;label.fontSizeMax=Mathf.Max(22,label.fontSize);
                label.alignment=TextAlignmentOptions.Center;
                label.margin=new Vector4(8,1,8,1);
            }
            UpdateFrame();
        }

        private static RectTransform MakeRect(string name,Transform parent)
        {
            var obj=new GameObject(name,typeof(RectTransform));obj.transform.SetParent(parent,false);
            return (RectTransform)obj.transform;
        }
        private void LateUpdate()
        {
            if(safe && (Screen.width!=lastWidth || Screen.height!=lastHeight || Screen.safeArea!=lastSafe))UpdateFrame();
        }
        private void UpdateFrame()
        {
            lastWidth=Screen.width;lastHeight=Screen.height;lastSafe=Screen.safeArea;
            safe.anchorMin=new Vector2(lastSafe.xMin/lastWidth,lastSafe.yMin/lastHeight);
            safe.anchorMax=new Vector2(lastSafe.xMax/lastWidth,lastSafe.yMax/lastHeight);
            safe.offsetMin=safe.offsetMax=Vector2.zero;
            Canvas.ForceUpdateCanvases();
            // Keep the authored 1440 x 900 composition together on wide phones.
            float scale=Mathf.Min(safe.rect.width/1440f,safe.rect.height/900f);
            frame.sizeDelta=new Vector2(1440,900);
            frame.localScale=Vector3.one*scale;
            frame.anchoredPosition=Vector2.zero;
        }
    }
}
