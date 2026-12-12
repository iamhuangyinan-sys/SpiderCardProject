using System.Collections.Generic;
using Framework.Audio;
using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("UI/Feedback/Effects/Sound")]
public sealed class UISoundEffect : UIFeedbackEffect
{
    internal const string DefaultHover = "UI/ButtonHover";
    internal const string DefaultPress = "UI/ButtonPress";
    internal const string DefaultSoftPress = "UI/ButtonPressSoft";

    [Header("悬停")]
    [SerializeField] private bool playHover = true;
    [SerializeField, Tooltip("留空时使用 UI/ButtonHover")]
    private AudioClip hoverClip = null;

    [Header("按下")]
    [SerializeField] private bool playPress = true;
    [SerializeField, Tooltip("留空时使用 UI/ButtonPress")]
    private AudioClip pressClip = null;

#if UNITY_EDITOR
    private void Reset()
    {
        hoverClip = LoadDefaultClip(DefaultHover);
        pressClip = LoadDefaultClip(DefaultPress);
    }

    internal static AudioClip LoadDefaultClip(string path) => Resources.Load<AudioClip>($"Audio/Sound/{path}");
#endif

    public override void PlayHover()
    {
        if (playHover) PlaySound(hoverClip, DefaultHover);
    }

    public override void PlayPress()
    {
        if (playPress) PlaySound(pressClip, DefaultPress);
    }

    internal static void PlaySound(AudioClip clip, string defaultPath)
    {
        if (!Application.isPlaying) return;
        if (clip != null) SoundManager.Instance.PlayClip(clip);
        else SoundManager.Instance.Play(defaultPath);
    }

    public override void CollectBindings(List<UIFeedbackBinding> bindings) { }
    protected override bool Capture() => true;
    protected override void ApplyState(UIFeedbackContext context, bool immediate) { }
    protected override void RestoreValues() { }
}
