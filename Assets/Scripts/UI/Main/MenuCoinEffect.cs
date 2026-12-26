using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>点击区留在菜单上。币面和投影随桌布保留，离开菜单时恢复原状。</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class MenuCoinEffect : UIFeedbackEffect, ICanvasRaycastFilter
{
    [SerializeField, Tooltip("图标按钮沿用完整的命中区，悬停时币面浮起，不额外点亮")]
    private bool iconButton;
    [SerializeField] private Image coin;
    [SerializeField] private Image contact;
    [SerializeField] private Vector2 lowerCoinOffset;
    [SerializeField] private float lift = 44f;
    [SerializeField] private float twist = 18f;

    [SerializeField] private AudioClip flickClip;
    [SerializeField] private AudioClip feltClip;

    private static readonly int LightId = Shader.PropertyToID("_CoinLight");
    private const float FlightTime = .36f;
    private const float SettleTime = .105f;
    private Material source, lit;
    private Vector2 position, contactPosition;
    private Quaternion rotation;
    private Vector3 scale, contactScale;
    private Color ink;
    private float hover;
    private Tween flight;

    public bool IsRaycastLocationValid(Vector2 screen, Camera camera)
    {
        if (iconButton) return true;
        var area = (RectTransform)transform;
        if (!coin || !RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, camera, out var point))
            return false;
        // The upper coin and the exposed crescent underneath share one hit area.
        float radius = coin.rectTransform.rect.width * .414f;
        return Mathf.Min(point.sqrMagnitude, (point - lowerCoinOffset).sqrMagnitude) <= radius * radius;
    }

    protected override bool Capture()
    {
        if (!coin || !contact || !coin.material.HasProperty(LightId)) return false;
        position = coin.rectTransform.anchoredPosition;
        rotation = coin.rectTransform.localRotation;
        scale = coin.rectTransform.localScale;
        contactPosition = contact.rectTransform.anchoredPosition;
        contactScale = contact.rectTransform.localScale;
        ink = contact.color;
        source = coin.material;
        lit = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
        coin.material = lit;
        hover = 0;
        return true;
    }

    protected override void ApplyState(UIFeedbackContext context, bool immediate)
    {
        float target = context.State switch
        {
            E_UIFeedbackState.Hovered => 1f,
            E_UIFeedbackState.Pressed => -.5f,
            _ => 0f
        };
        if (immediate) SetHover(target);
        else Play(DOVirtual.Float(hover, target, Duration, SetHover).SetEase(TransitionEase), context);
    }

    private void SetHover(float value)
    {
        hover = value;
        if (flight == null) Pose(0f);
    }

    public override void PlayClick(UIFeedbackContext context)
    {
        if (!lit || flight != null) return;
        // Pointer exit only changes the rim light. It must never stop a coin in mid-air.
        UISoundEffect.PlaySound(flickClip);
        flight = DOTween.Sequence()
            .Append(DOVirtual.Float(0f, FlightTime, FlightTime, Pose).SetEase(Ease.Linear))
            .AppendCallback(() => UISoundEffect.PlaySound(feltClip))
            .Append(DOVirtual.Float(FlightTime, FlightTime + SettleTime, SettleTime, Pose).SetEase(Ease.Linear))
            .SetUpdate(context.UseUnscaledTime).SetRecyclable(false)
            .OnComplete(() => { flight = null; Pose(0f); });
    }

    private void Pose(float time)
    {
        if (!coin || !contact || !lit) return;
        bool settling = time > FlightTime;
        float t = settling ? (time - FlightTime) / SettleTime : time / FlightTime;
        float arc = 4f * t * (1f - t);
        float height = arc * (settling ? .067f : 1f);
        float tilt = arc * (settling ? -.14f : 1f);
        float press = Mathf.Max(-hover, 0f) * (1f - height);
        // 顶栏只抬起币面，起跳和回落与悬停共用一套位姿，数字和命中区不动。
        float raised = iconButton ? Mathf.Max(0f, hover) * (1f - height) : 0f;
        float distance = lift * height + 4f * raised;
        var face = coin.rectTransform;
        face.anchoredPosition = position + new Vector2(-.1f, 1f) * distance;
        face.localRotation = Quaternion.Euler(30f * tilt, -12f * tilt, twist * tilt) * rotation;
        face.localScale = scale * (1f + .095f * height + .08f * raised - .042f * press);
        contact.rectTransform.anchoredPosition = contactPosition + new Vector2(.32f, -.27f) * distance;
        contact.rectTransform.localScale = contactScale * (1f + .17f * height);
        contact.color = new Color(ink.r, ink.g, ink.b, ink.a * (1f - .67f * height - .15f * raised));
        lit.SetVector(LightId, new Vector4(iconButton ? Mathf.Min(hover, 0f) : hover, height, Mathf.Clamp01(time / FlightTime), 0f));
    }

    protected override void RestoreValues()
    {
        flight?.Kill();
        flight = null;
        if (coin)
        {
            coin.rectTransform.anchoredPosition = position;
            coin.rectTransform.localRotation = rotation;
            coin.rectTransform.localScale = scale;
            coin.material = source;
        }
        if (contact)
        {
            contact.rectTransform.anchoredPosition = contactPosition;
            contact.rectTransform.localScale = contactScale;
            contact.color = ink;
        }
        if (lit)
        {
            if (Application.isPlaying) Destroy(lit);
            else DestroyImmediate(lit);
        }
        lit = null;
    }

    public override void CollectBindings(List<UIFeedbackBinding> bindings)
    {
        foreach (var image in new[] { coin, contact })
        {
            if (!image) continue;
            bindings.Add(new UIFeedbackBinding(image.rectTransform, "m_AnchoredPosition"));
            bindings.Add(new UIFeedbackBinding(image.rectTransform, "m_LocalScale"));
        }
        if (coin)
        {
            bindings.Add(new UIFeedbackBinding(coin.rectTransform, "m_LocalRotation"));
            bindings.Add(new UIFeedbackBinding(coin, "m_Material"));
        }
        if (contact) bindings.Add(new UIFeedbackBinding(contact, "m_Color"));
    }
}