using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>音量等连续调节操作只在松手时反馈一次，按键调节逐步反馈。</summary>
[AddComponentMenu("UI/Feedback/Feedback Slider")]
public sealed class UIFeedbackSlider : Slider
{
    [Header("音效")]
    [SerializeField, Tooltip("用户调节数值后播放，留空静音")]
    private AudioClip changeClip = null;

    private float? valueOnPress;

    public override void OnPointerDown(PointerEventData eventData)
    {
        // 点击轨道会在基类按下事件里立即改值。
        if (eventData.button == PointerEventData.InputButton.Left && IsActive() && IsInteractable())
            valueOnPress = value;
        base.OnPointerDown(eventData);
    }

    public override void OnPointerUp(PointerEventData eventData)
    {
        base.OnPointerUp(eventData);
        if (eventData.button != PointerEventData.InputButton.Left) return;

        if (valueOnPress.HasValue && valueOnPress.Value != value && IsActive() && IsInteractable())
            UISoundEffect.PlaySound(changeClip);
        valueOnPress = null;
    }

    public override void OnMove(AxisEventData eventData)
    {
        float previous = value;
        base.OnMove(eventData);
        if (!valueOnPress.HasValue && previous != value)
            UISoundEffect.PlaySound(changeClip);
    }

    protected override void OnDisable()
    {
        valueOnPress = null;
        base.OnDisable();
    }
}
