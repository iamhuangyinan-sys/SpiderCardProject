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

    /// <summary>需要中途反向的动作由宿主持有播放器，音量仍走全局音效设置。</summary>
    internal static void PlaySound(AudioClip clip, AudioSource source, float offsetSeconds)
    {
        if (!Application.isPlaying || clip == null || offsetSeconds >= clip.length) return;
        source.clip = clip;
        source.volume = SoundManager.Instance.GetVolume();
        source.timeSamples = Mathf.Clamp(Mathf.RoundToInt(offsetSeconds * clip.frequency), 0, clip.samples - 1);
        source.Play();
    }

    public override void CollectBindings(List<UIFeedbackBinding> bindings) { }
    protected override bool Capture() => true;
    protected override void ApplyState(UIFeedbackContext context, bool immediate) { }
    protected override void RestoreValues() { }
}
