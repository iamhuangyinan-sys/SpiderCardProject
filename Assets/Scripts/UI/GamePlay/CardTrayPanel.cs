using DG.Tweening;
using Framework.UI;
using UnityEngine;

/// <summary>只移动托盘、牌和随盘的控件。场景中的桌布和顶栏始终留在原位。</summary>
public abstract class CardTrayPanel : NormalPanel, ISceneInputBlockPanel
{
    [SerializeField] private RectTransform tray;
    [SerializeField, Tooltip("托盘开始滑入时播放，留空静音")]
    private AudioClip trayEnterClip = null;
    [SerializeField, Tooltip("托盘开始滑出时播放，留空静音")]
    private AudioClip trayExitClip = null;

    private RectTransform _canvas;
    private Vector2 _rest;
    private Tween _slide;
    private bool _trayOnTable;

    protected float TrayWidth
    {
        get => tray.rect.width;
        set
        {
            tray.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, value);
            FitToTable();
        }
    }

    protected override void Awake()
    {
        base.Awake();
        _rest = RectTransform.anchoredPosition;
        _canvas = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        FitToTable();
    }

    private void OnRectTransformDimensionsChange() => FitToTable();

    private void FitToTable()
    {
        if (!_canvas || !tray) return;
        // 商店托盘偏左，右侧是等高的操作区。按距中心较远的一边保留两侧空隙。
        var size = _canvas.rect.size;
        if (size.x <= 0 || size.y <= 0) return;
        float width = tray.rect.width + 2f * Mathf.Abs(tray.anchoredPosition.x) + 128f;
        float scale = Mathf.Min(1f, Mathf.Min(size.x / width, size.y / 1080f));
        RectTransform.localScale = Vector3.one * scale;
    }

    // 覆盖上边缘的徽章和阴影也须完全退出画面。
    private float BelowTable => -_canvas.rect.height * .5f -
        (tray.anchoredPosition.y + tray.rect.height * .5f + 64f) * RectTransform.localScale.y;

    protected override void OnPanelOpened()
    {
        bool reversing = _slide != null && _slide.IsActive();
        _slide?.Kill();
        IsTransitioning = true;
        SetInteractable(false);
        if (!reversing) RectTransform.anchoredPosition = new Vector2(_rest.x, BelowTable);

        var sequence = DOTween.Sequence().SetUpdate(true);
        var map = UIManager.Instance.GetPanel<LevelPanel>();
        if (!reversing && map && !map.IsOpen && map.IsTransitioning)
            sequence.AppendInterval(.23f);
        // 沿桌面减速滑行，最后只回落几像素，不改变纸牌大小和透明度。
        _slide = sequence
            .AppendCallback(() => PlayTraySound(true))
            .Append(RectTransform.DOAnchorPosY(_rest.y + 4f, .39f).SetEase(Ease.OutQuad))
            .Append(RectTransform.DOAnchorPosY(_rest.y, .11f).SetEase(Ease.InOutSine))
            .OnComplete(() =>
            {
                _slide = null;
                IsTransitioning = false;
                SetInteractable(true);
            });
    }

    protected override bool OnPanelClosing()
    {
        _slide?.Kill();
        SetInteractable(false);
        IsTransitioning = true;
        _slide = RectTransform.DOAnchorPosY(BelowTable, .32f).SetEase(Ease.InQuad)
            .SetUpdate(true).OnStart(() => PlayTraySound(false)).OnComplete(CompleteHide);
        return true;
    }

    // 以实际起滑为准。等地图收卷时取消入场，或者退场中再次关闭，都不补播声音。
    private void PlayTraySound(bool entering)
    {
        if (_trayOnTable == entering) return;
        _trayOnTable = entering;
        UISoundEffect.PlaySound(entering ? trayEnterClip : trayExitClip);
    }

    protected override void OnDisable()
    {
        _slide?.Kill();
        _slide = null;
        _trayOnTable = false;
        RectTransform.anchoredPosition = _rest;
        base.OnDisable();
    }
}
