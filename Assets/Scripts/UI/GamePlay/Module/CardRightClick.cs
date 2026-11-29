using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>在牌面按钮所在节点接收右键点击。</summary>
[DisallowMultipleComponent]
public sealed class CardRightClick : MonoBehaviour, IPointerClickHandler
{
    public Action Callback { private get; set; }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
            Callback?.Invoke();
    }
}
