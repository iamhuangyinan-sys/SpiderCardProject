using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>桌面火焰和字标宝石各有独立的切面高光。镶座始终固定。</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class MenuRubyEffect : UIFeedbackEffect, ICanvasRaycastFilter
{
    [SerializeField, Tooltip("图标按钮沿用完整的命中区，悬停不点亮，按下和点击时反馈")]
    private bool iconButton;
    [SerializeField] private Image stone;
    [SerializeField] private bool flame;
    private static readonly int LightId = Shader.PropertyToID("_RubyLight");
    private Material source, lit;
    private float hover, progress;
    private Tween reflection;

    public bool IsRaycastLocationValid(Vector2 screen, Camera camera)
    {
        if (iconButton) return true;
        var area = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, camera, out var p))
            return false;
        p /= area.rect.size;
        if (!flame) return Mathf.Abs(p.x) + Mathf.Abs(p.y) <= .43f;
        // The sloping tip and the round base of the flame share one target.
        var basePoint = (p + new Vector2(.04f, .16f)) * new Vector2(2.1f, 2.85f);
        return basePoint.sqrMagnitude <= 1f ||
               (p.y > -.08f && Mathf.Abs(p.x - .56f * p.y - .04f) < .293f - .29f * p.y);
    }

    protected override bool Capture()
    {
        if (!stone || !stone.material.HasProperty(LightId)) return false;
        source = stone.material;
        lit = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
        stone.material = lit;
        return true;
    }

    protected override void ApplyState(UIFeedbackContext context, bool immediate)
    {
        float target = context.State switch
        {
            E_UIFeedbackState.Hovered when !iconButton => 1f,
            E_UIFeedbackState.Pressed => -.7f,
            _ => 0f
        };
        if (immediate) SetHover(target);
        else Play(DOVirtual.Float(hover, target, Duration, SetHover).SetEase(TransitionEase), context);
    }

    private void SetHover(float value)
    {
        hover = value;
        SetReflection(progress);
    }

    private void SetReflection(float value)
    {
        progress = value;
        if (lit) lit.SetVector(LightId, new Vector4(hover, value, 0, 0));
    }

    public override void PlayClick(UIFeedbackContext context)
    {
        if (!lit || reflection != null) return;
        reflection = DOVirtual.Float(0f, 1f, .71f, SetReflection).SetEase(Ease.Linear)
            .SetUpdate(context.UseUnscaledTime).SetRecyclable(false)
            .OnComplete(() => { reflection = null; SetReflection(0f); });
    }

    protected override void RestoreValues()
    {
        reflection?.Kill();
        reflection = null;
        hover = progress = 0f;
        if (stone) stone.material = source;
        if (lit)
        {
            if (Application.isPlaying) Destroy(lit);
            else DestroyImmediate(lit);
        }
        lit = null;
    }

    public override void CollectBindings(List<UIFeedbackBinding> bindings)
    {
        if (stone) bindings.Add(new UIFeedbackBinding(stone, "m_Material"));
    }
}