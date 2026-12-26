using Framework;
using Framework.UI;

/// <summary>
/// 游戏菜单面板 —— 保存并回主菜单 / 放弃本局 / 保存并退出
/// 遮挡场景输入（实现 ISceneInputBlockPanel）
/// </summary>
public partial class MenuPanel : TableOverlayPanel
{
    private bool CanLeave => IsOpen && !IsTransitioning && !SceneController.Instance.IsLoading;
    private bool HasUnfinishedCardLevel => CardsManager.Instance.IsPlaying && !CardsManager.Instance.IsSettling;

    protected override void OnOpen()
    {
        comps.btnClose.onClick.AddListener(CloseSelf);
        comps.btnSettings.onClick.AddListener(OnClickSettings);
        comps.btnSaveReturn.onClick.AddListener(OnClickSaveReturn);
        comps.btnGiveUpReturn.onClick.AddListener(OnClickGiveUpReturn);
        comps.btnSaveQuit.onClick.AddListener(OnClickSaveQuit);
    }

    protected override void OnShow() { }

    protected override void OnHide() { }

    protected override void OnClose()
    {
        base.OnClose();
        comps.btnClose.onClick.RemoveListener(CloseSelf);
        comps.btnSettings.onClick.RemoveListener(OnClickSettings);
        comps.btnSaveReturn.onClick.RemoveListener(OnClickSaveReturn);
        comps.btnGiveUpReturn.onClick.RemoveListener(OnClickGiveUpReturn);
        comps.btnSaveQuit.onClick.RemoveListener(OnClickSaveQuit);
    }

    private void OnClickSettings()
    {
        if (!IsOpen || IsTransitioning || SceneController.Instance.IsLoading
            || UIManager.Instance.IsOpen<SettingsPanel>()) return;
        KeepBackground();
        SettingsPanel.OpenFrom(this);
    }

    /// <summary>保存并回到主菜单</summary>
    private void OnClickSaveReturn()
    {
        if (!CanLeave) return;
        if (HasUnfinishedCardLevel)
            SecondConfirmHelper.OpenFrom(this, "ui_confirm_return_tip", SaveAndReturn);
        else SaveAndReturn();
    }

    private bool SaveAndReturn()
    {
        CardGameModule.Instance.SaveRun();
        SceneController.Instance.LoadScene("BeginPanelScene", CloseSelf);
        return true;
    }

    private void OnClickGiveUpReturn()
    {
        SecondConfirmHelper.OpenFrom(this, "ui_confirm_give_up_tip", GiveUpRun);
    }

    private bool GiveUpRun()
    {
        var scene = SceneController.Instance;
        if (scene.IsLoading || !CardGameModule.Instance.TryDiscardRun()) return false;

        scene.LoadScene("BeginPanelScene", CloseSelf);
        return true;
    }

    private void OnClickSaveQuit()
    {
        if (!CanLeave) return;
        if (HasUnfinishedCardLevel)
            SecondConfirmHelper.OpenFrom(this, "ui_confirm_quit_tip", SaveAndQuit, closeBeforeConfirm: false);
        else SaveAndQuit();
    }

    private bool SaveAndQuit()
    {
        CardGameModule.Instance.SaveRun();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        UnityEngine.Application.Quit();
#endif
        return true;
    }
}
