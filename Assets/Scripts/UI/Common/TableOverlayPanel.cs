using System.Collections;
using Framework.UI;
using UnityEngine;
using UnityEngine.UI;

/// <summary>菜单与牌组查看在原桌面上方淡入。打开子面板时沿用同一张虚化底图。</summary>
[RequireComponent(typeof(PanelBackdrop))]
public abstract class TableOverlayPanel : NormalPanel, ISceneInputBlockPanel
{
    [SerializeField] private RawImage tableFocus;
    private RenderTexture _tableFrame;
    private bool _keepBackground;
    private PanelBackdrop Backdrop => GetComponent<PanelBackdrop>();

    protected override bool FadeInOnOpen => true;
    protected override bool FadeOutOnClose => true;

    /// <summary>在 HideSelf 前调用，子面板接管交互，底图继续显示。</summary>
    public void KeepBackground() => _keepBackground = true;

    protected override void OnPanelOpened()
    {
        _keepBackground = false;
        // 从子面板返回时直接复用底图，避免把面板自身拍进去。
        if (_tableFrame != null || !tableFocus || Application.isBatchMode)
        {
            ShowContent();
            return;
        }

        FadeTarget.alpha = 0;
        FadeTarget.interactable = false;
        IsTransitioning = true;
        StartCoroutine(FocusTable());
    }

    private IEnumerator FocusTable()
    {
        yield return new WaitForEndOfFrame();
        if (!IsOpen) yield break;

        // 在 GPU 上逐级缩小当前游戏画面，只保留低分辨率底图，背景淡出后释放。
        var previous = RenderTexture.active;
        RenderTexture frame = null;
        try
        {
            frame = RenderTexture.GetTemporary(Screen.width, Screen.height, 0);
            ScreenCapture.CaptureScreenshotIntoRenderTexture(frame);
            for (int i = 0; i < 4; i++)
            {
                frame.filterMode = FilterMode.Bilinear;
                var next = RenderTexture.GetTemporary(Mathf.Max(1, frame.width / 2), Mathf.Max(1, frame.height / 2), 0);
                Graphics.Blit(frame, next);
                RenderTexture.ReleaseTemporary(frame);
                frame = next;
            }

            frame.filterMode = FilterMode.Bilinear;
            frame.wrapMode = TextureWrapMode.Clamp;
            // 屏幕拷贝保留图形后端的原点，RawImage 的 UV 则从左下角开始。
            tableFocus.uvRect = SystemInfo.graphicsUVStartsAtTop
                ? new Rect(0, 1, 1, -1)
                : new Rect(0, 0, 1, 1);
            tableFocus.texture = _tableFrame = frame;
            tableFocus.enabled = true;
        }
        finally
        {
            RenderTexture.active = previous;
            if (frame != null && frame != _tableFrame) RenderTexture.ReleaseTemporary(frame);
            ShowContent();
        }
    }

    private void ShowContent()
    {
        Backdrop.Show(true);
        base.OnPanelOpened();
    }

    protected override bool OnPanelClosing()
    {
        // 交给子面板复用时保留遮罩，否则和内容一起淡出
        if (!_keepBackground) Backdrop.Hide(true);
        bool fading = base.OnPanelClosing();
        // 内容和底图同步淡出，保留空白层的拦截，避免连点落到下层按钮。
        if (fading) CanvasGroup.blocksRaycasts = true;
        return fading;
    }

    protected override void OnClose() => ReleaseFrame();

    private void OnDestroy() => ReleaseFrame();

    private void ReleaseFrame()
    {
        if (tableFocus)
        {
            tableFocus.enabled = false;
            tableFocus.texture = null;
        }
        if (_tableFrame != null) RenderTexture.ReleaseTemporary(_tableFrame);
        _tableFrame = null;
    }
}
