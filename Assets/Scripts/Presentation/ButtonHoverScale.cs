using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hacaton.Presentation
{
    [RequireComponent(typeof(Button))]
    public sealed class ButtonHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField, Range(1f, 1.2f)] private float hoverScale = 1.045f;
        [SerializeField, Min(0.01f)] private float transitionSeconds = 0.12f;

        private Vector3 baseScale;
        private Button button;
        private bool highlighted;
        private PaperFeedback feedback;

        private void Awake()
        {
            var rect = transform as RectTransform;
            if (rect)
            {
                Vector3 oldPosition = rect.position;
                Vector2 oldPivot = rect.pivot;
                Vector2 delta = (new Vector2(.5f, .5f) - oldPivot) * rect.rect.size;
                rect.pivot = new Vector2(.5f, .5f);
                rect.position = oldPosition + rect.TransformVector(delta);
            }
            baseScale = transform.localScale;
            button = GetComponent<Button>();
            feedback = FindAnyObjectByType<PaperFeedback>();
        }

        private void OnEnable()
        {
            baseScale = transform.localScale;
            highlighted = false;
        }

        private void OnDisable()
        {
            transform.localScale = baseScale;
            highlighted = false;
        }

        private void Update()
        {
            float factor = highlighted && button && button.IsActive() && button.IsInteractable() ? hoverScale : 1f;
            Vector3 target = baseScale * factor;
            float step = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 4.6f / transitionSeconds);
            transform.localScale = Vector3.Lerp(transform.localScale, target, step);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            highlighted = true;
            if (button && button.IsInteractable() && feedback) feedback.ButtonHover();
        }
        public void OnPointerExit(PointerEventData eventData) => highlighted = false;
        public void OnSelect(BaseEventData eventData) => highlighted = true;
        public void OnDeselect(BaseEventData eventData) => highlighted = false;
    }
}
