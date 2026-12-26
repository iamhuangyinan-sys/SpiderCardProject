using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Framework.UI
{
    /// <summary>挂在面板内容下方的透明命中层。只转发空白处的单击，复用本面板关闭按钮的行为。</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class CloseOnBlankClick : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, IDragHandler
    {
        [SerializeField] private Button closeButton;
        private BasePanel panel;

        private void Awake() => panel = GetComponentInParent<BasePanel>();

        private bool CanClose => panel && panel.IsOpen && !panel.IsTransitioning
            && !SceneController.Instance.IsLoading && closeButton && closeButton.isActiveAndEnabled
            && closeButton.IsInteractable();

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!CanClose || eventData.button != PointerEventData.InputButton.Left)
                eventData.eligibleForClick = false;
        }

        // 即使拖动后又回到按下的位置，也不把它当成单击。
        public void OnDrag(PointerEventData eventData) => eventData.eligibleForClick = false;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!CanClose || eventData.button != PointerEventData.InputButton.Left
                || eventData.dragging || !eventData.eligibleForClick
                || eventData.pointerPressRaycast.gameObject != gameObject
                || eventData.pointerCurrentRaycast.gameObject != gameObject) return;
            if (Vector2.Distance(eventData.pressPosition, eventData.position) > EventSystem.current.pixelDragThreshold) return;

            closeButton.onClick.Invoke();
        }
    }
}
