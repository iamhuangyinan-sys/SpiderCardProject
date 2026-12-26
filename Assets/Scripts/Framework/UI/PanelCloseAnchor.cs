using UnityEngine;

namespace Framework.UI
{
    /// <summary>部分面板的根节点只有中心点，关闭键统一按根画布的右上角定位。</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class PanelCloseAnchor : MonoBehaviour
    {
        [SerializeField] private Vector2 inset = new(80, 144);
        private RectTransform canvasRect;
        private Vector2 lastCorner;

        private void OnEnable()
        {
            var canvas = GetComponentInParent<Canvas>();
            canvasRect = canvas ? (RectTransform)canvas.rootCanvas.transform : null;
            if (canvasRect) Align(canvasRect.rect.max);
        }

        // UI 层的普通 Transform 会截断尺寸变化通知，只在右上角发生变化时重定位。
        private void LateUpdate()
        {
            if (!canvasRect) return;
            var corner = canvasRect.rect.max;
            if (corner != lastCorner) Align(corner);
        }

        private void Align(Vector2 corner)
        {
            lastCorner = corner;
            transform.position = canvasRect.TransformPoint(corner - inset);
        }
    }
}
