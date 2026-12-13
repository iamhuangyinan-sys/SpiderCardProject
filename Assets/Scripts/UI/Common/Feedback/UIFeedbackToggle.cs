using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>按用户操作后的实际勾选状态播放反馈，沿用 Toggle 的状态和分组规则。</summary>
[AddComponentMenu("UI/Feedback/Feedback Toggle")]
public sealed class UIFeedbackToggle : Toggle
{
    [Header("音效")]
    [SerializeField, Tooltip("勾选时播放，留空静音")]
    private AudioClip pressClip = null;
    [SerializeField, Tooltip("取消勾选时播放，留空静音")]
    private AudioClip softPressClip = null;

    public override void OnPointerClick(PointerEventData eventData)
    {
        bool wasOn = isOn;
        base.OnPointerClick(eventData);
        PlayChangeSound(wasOn);
    }

    public override void OnSubmit(BaseEventData eventData)
    {
        bool wasOn = isOn;
        base.OnSubmit(eventData);
        PlayChangeSound(wasOn);
    }

    private void PlayChangeSound(bool wasOn)
    {
        if (wasOn == isOn) return;

        UISoundEffect.PlaySound(isOn ? pressClip : softPressClip);
    }
}
