using System.Collections.Generic;
using Framework.Audio;
using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("UI/Feedback/Effects/Sound")]
public sealed class UISoundEffect : UIFeedbackEffect
{
    [Header("悬停")]
    [SerializeField] private bool playHover = true;
    [SerializeField, Tooltip("指针移入时播放，留空静音")]
    private AudioClip hoverClip = null;

    [Header("按下")]
    [SerializeField] private bool playPress = true;
    [SerializeField, Tooltip("按下时播放，留空静音")]
    private AudioClip pressClip = null;

    public override void PlayHover()
    {
        if (playHover) PlaySound(hoverClip);
    }

    public override void PlayPress()
    {
        if (playPress) PlaySound(pressClip);
    }

    internal static void PlaySound(AudioClip clip)
    {
        if (Application.isPlaying && clip != null) SoundManager.Instance.PlayClip(clip);
    }

    public override void CollectBindings(List<UIFeedbackBinding> bindings) { }
    protected override bool Capture() => true;
    protected override void ApplyState(UIFeedbackContext context, bool immediate) { }
    protected override void RestoreValues() { }
}
