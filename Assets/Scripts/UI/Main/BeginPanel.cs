using System.IO;
using Framework;
using Framework.Save;
using Framework.UI;
using UnityEngine;

public partial class BeginPanel : NormalPanel
{
    protected override bool FadeInOnOpen => true;
    protected override bool FadeOutOnClose => true;

    private const string GameSceneName = "CardGameScene";
    private const string HangingCardPresetId = "100005";
    private readonly System.Random hangingCardRandom = new();

    [SerializeField] private SceneCurtain sceneCurtain;
    [SerializeField, Tooltip("确认开始新游戏时随合幕播放，继续游戏不触发")]
    private AudioClip newGameClip = null;

    private PanelBackdrop Backdrop => GetComponent<PanelBackdrop>();

    protected override void OnOpen()
    {
        Backdrop.Show(false);
        comps.btnStart.onClick.AddListener(OnClickStart);
        comps.btnContinue.onClick.AddListener(OnClickContinue);
        comps.btnQuit.onClick.AddListener(OnClickQuit);
        comps.btnSetting.onClick.AddListener(OnClickSettings);

        RefreshHangingCard();
        RefreshContinueButton();
        RefreshVersion();
    }

    protected override void OnShow()
    {
        Backdrop.Show(false);
        RefreshHangingCard();
        RefreshContinueButton();
        RefreshVersion();
    }

    protected override void OnHide()
    {

    }

    protected override void OnClose()
    {
        Backdrop.Hide(false);
        comps.btnStart.onClick.RemoveListener(OnClickStart);
        comps.btnContinue.onClick.RemoveListener(OnClickContinue);
        comps.btnQuit.onClick.RemoveListener(OnClickQuit);
        comps.btnSetting.onClick.RemoveListener(OnClickSettings);
    }

    private void RefreshHangingCard()
    {
        var card = comps.modHangingCard;
        if (card == null) return;

        if (CardHelper.TryGetDef(HangingCardPresetId, hangingCardRandom, out var def, out _))
            card.Bind(def);
        else
            card.Clear();
    }

    private void RefreshVersion()
    {
        comps.txtVersion.text = $"v {BuildInfoHelper.GetVersion()}";
    }

    /// <summary>有存档才显示「继续游戏」</summary>
    private void RefreshContinueButton()
    {
        bool hasSave = SaveManager.Instance.HasKey(E_SaveCustomEnum.RunData);
        comps.btnContinue.gameObject.SetActive(hasSave);
    }

    private void OnClickStart()
    {
        if (!IsOpen || IsTransitioning || SceneController.Instance.IsLoading) return;
        if (SaveManager.Instance.HasKey(E_SaveCustomEnum.RunData))
            SecondConfirmHelper.OpenFrom(this, "ui_confirm_new_game_tip", StartNewGame);
        else StartNewGame();
    }

    private bool StartNewGame()
    {
        var scene = SceneController.Instance;
        if (scene.IsLoading) return false;

        try
        {
            SaveManager.Instance.DeleteKey(E_SaveCustomEnum.RunData);
        }
        catch (System.Exception exception) when (exception is IOException or System.UnauthorizedAccessException)
        {
            Debug.LogError($"[Run] 无法删除本局存档：{exception.Message}");
            return false;
        }

        CardGameEntry.RequestNewRun = true;
        UISoundEffect.PlaySound(newGameClip);
        scene.LoadScene(GameSceneName, CloseSelf, curtain: sceneCurtain);
        return true;
    }

    /// <summary>继续游戏：读档接着玩</summary>
    private void OnClickContinue()
    {
        if (SceneController.Instance.IsLoading) return;
        CardGameEntry.RequestNewRun = false;
        SceneController.Instance.LoadScene(GameSceneName, CloseSelf, curtain: sceneCurtain);
    }

    private void OnClickSettings() => SettingsPanel.OpenFrom(this);

    private void OnClickQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
