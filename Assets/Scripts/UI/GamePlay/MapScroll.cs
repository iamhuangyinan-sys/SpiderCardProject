using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>纸面保持原有比例。卷筒的内沿和印刷内容的裁切边界使用同一个坐标。</summary>
[RequireComponent(typeof(Image)), DisallowMultipleComponent]
public sealed class MapScroll : MonoBehaviour
{
    [SerializeField] private RectTransform inkWindow;
    [SerializeField] private CanvasGroup inkInput;
    [SerializeField] private Image shade;
    [SerializeField] private CanvasGroup sheet;
    [SerializeField] private float openDuration = .68f;
    [SerializeField] private float closeDuration = .50f;
    [SerializeField] private AudioSource unrollSource;
    [SerializeField] private AudioSource rollUpSource;

    private static readonly int Roll = Shader.PropertyToID("_Roll");
    private Material _paper;
    private RectTransform _rect;
    private RectTransform _canvas;
    private Tween _motion;
    private Tween _crossfade;
    private float _time;

    private void Awake()
    {
        var image = GetComponent<Image>();
        _rect = image.rectTransform;
        _canvas = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        _paper = new Material(image.material) { hideFlags = HideFlags.DontSave };
        image.material = _paper;
        Apply(0);
    }

    internal void Play(bool open, AudioClip clip, TweenCallback complete)
    {
        _motion?.Kill();
        inkInput.blocksRaycasts = false;
        inkInput.interactable = false;

        float end = open ? 1f : 0f;
        float fullDuration = open ? openDuration : closeDuration;
        float duration = Mathf.Max(.06f, Mathf.Abs(end - _time) * fullDuration);
        PlayPaper(open, clip, fullDuration);
        _motion = DOTween.To(() => _time, Apply, end, duration).SetEase(Ease.Linear).SetUpdate(true)
            .OnComplete(() =>
            {
                _motion = null;
                inkInput.blocksRaycasts = open;
                inkInput.interactable = open;
                complete();
            });
    }

    private void PlayPaper(bool open, AudioClip clip, float fullDuration)
    {
        // 快速反向时按卷轴位置接上另一段录音，避免重复播放起手声。
        _crossfade?.Kill();
        var next = open ? unrollSource : rollUpSource;
        var previous = open ? rollUpSource : unrollSource;
        float offset = (open ? _time : 1f - _time) * fullDuration;
        next.Stop();
        UISoundEffect.PlaySound(clip, next, offset);
        if (offset <= 0 && !previous.isPlaying) return;

        float start = previous.volume;
        float target = next.volume;
        next.volume = 0;
        _crossfade = DOVirtual.Float(0, 1, .025f, blend =>
        {
            previous.volume = start * (1 - blend);
            next.volume = target * blend;
        }).SetEase(Ease.Linear).SetUpdate(true).OnComplete(previous.Stop);
    }

    private void Apply(float value)
    {
        _time = value;
        // 先把两卷纸落在桌上，再左右铺开。收卷时逆向走同一条轨迹。
        float seat = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0f, .21f, value));
        float t = Mathf.InverseLerp(.115f, 1f, value);
        float amount = Mathf.SmoothStep(0, 1, t + .28f * t * (1 - t));
        float radius = Mathf.Sqrt(Mathf.Lerp(58f * 58f, 39f * 39f, amount));
        float halfWidth = 823f * amount;
        _paper.SetVector(Roll, new Vector4(halfWidth, radius, seat, amount));
        inkWindow.sizeDelta = new Vector2(halfWidth * 2, inkWindow.sizeDelta.y);
        sheet.alpha = Mathf.Clamp01(value * 9f);
        shade.color = new Color(.037f, .017f, .009f, .47f * Mathf.SmoothStep(0, 1, value));
        FitToCanvas(seat);
        _rect.localRotation = Quaternion.Euler(0, 0, -2.3f * (1 - seat));
    }

    private void FitToCanvas(float seat)
    {
        var size = _canvas.rect.size;
        float fit = Mathf.Min(1f, Mathf.Min(size.x / 1872f, size.y / 1060f));
        _rect.anchoredPosition = new Vector2(0, (-71f + 34f * (1 - seat)) * fit);
        _rect.localScale = Vector3.one * (fit * (1 + .044f * (1 - seat)));
    }

    private void OnRectTransformDimensionsChange()
    {
        if (_canvas != null && _time >= 1f) FitToCanvas(1);
    }

    private void OnDisable()
    {
        _motion?.Kill();
        _motion = null;
        _crossfade?.Kill();
        _crossfade = null;
        unrollSource.Stop();
        rollUpSource.Stop();
        if (_paper != null && _canvas != null) Apply(0);
    }

    private void OnDestroy()
    {
        if (_paper != null) Destroy(_paper);
    }
}
