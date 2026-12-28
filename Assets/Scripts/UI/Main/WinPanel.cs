using System;
using Framework.UI;
using UnityEngine;

public partial class WinPanel : NormalPanel, ISceneInputBlockPanel
{
    [SerializeField, Tooltip("最终胜利页揭晓时播放一次")]
    private AudioClip victoryClip = null;

    public Action OnReturn;
    protected override bool FadeInOnOpen => true;
    protected override bool FadeOutOnClose => true;

    protected override void OnOpen()
    {
        comps.btnReturn.onClick.AddListener(OnClickReturn);
        UISoundEffect.PlaySound(victoryClip);
    }
    protected override void OnShow() { }
    protected override void OnHide() { }

    protected override void OnClose()
    {
        comps.btnReturn.onClick.RemoveListener(OnClickReturn);
        OnReturn = null;
    }

    private void OnClickReturn()
    {
        if (IsOpen && !IsTransitioning) OnReturn?.Invoke();
    }
}
