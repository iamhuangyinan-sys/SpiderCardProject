using Framework.UI;
using UnityEngine;

/// <summary>
/// 控制台面板 —— 输入命令行，点确定（或回车）执行
/// 关闭时重新显示 ConsoleEntryPanel
/// 遮挡场景输入（实现 ISceneInputBlockPanel）：控制台开着时牌桌不能拖
/// </summary>
public partial class ConsolePanel : NormalPanel, ISceneInputBlockPanel
{
#if UNITY_EDITOR || SPIDERCARD_TEST_BUILD
    protected override void OnOpen()
    {
        comps.btnOk.onClick.AddListener(OnClickOk);
        comps.btnSkip.onClick.AddListener(OnClickSkip);
        comps.btnAddCoin.onClick.AddListener(OnClickAddCoin);
        comps.btnClose.onClick.AddListener(OnClickClose);
        comps.iptConsole.onSubmit.AddListener(OnSubmit);
        comps.togTest.SetIsOnWithoutNotify(CardsManager.Instance.isTestMode);
        comps.togTest.onValueChanged.AddListener(OnToggleTestMode);
#if UNITY_EDITOR
        comps.btnGoto.onClick.AddListener(OnClickGoto);
#else
        comps.btnGoto.transform.parent.gameObject.SetActive(false);
#endif
    }

    protected override void OnShow()
    {
        comps.togTest.SetIsOnWithoutNotify(CardsManager.Instance.isTestMode);
        comps.iptConsole.text = string.Empty;
        comps.iptConsole.ActivateInputField();
    }

    protected override void OnHide() { }

    protected override void OnClose()
    {
        comps.btnOk.onClick.RemoveListener(OnClickOk);
        comps.btnSkip.onClick.RemoveListener(OnClickSkip);
        comps.btnAddCoin.onClick.RemoveListener(OnClickAddCoin);
        comps.btnClose.onClick.RemoveListener(OnClickClose);
        comps.iptConsole.onSubmit.RemoveListener(OnSubmit);
        comps.togTest.onValueChanged.RemoveListener(OnToggleTestMode);
#if UNITY_EDITOR
        comps.btnGoto.onClick.RemoveListener(OnClickGoto);
#endif
    }

    private static void OnToggleTestMode(bool isOn)
    {
        CardsManager.Instance.isTestMode = isOn;
    }

    /// <summary>提交输入框（回车）</summary>
    private void OnSubmit(string text)
    {
        ExecuteCurrentInput();
    }

    /// <summary>点击确定</summary>
    private void OnClickOk()
    {
        ExecuteCurrentInput();
    }

    private void OnClickSkip()
    {
        ExecuteCommand("skip");
    }

    private void OnClickAddCoin()
    {
        string amount = comps.iptAddCoin.text.Trim();
        if (amount.Length == 0)
        {
            Debug.LogWarning("[Console] 请输入金币数量");
            return;
        }

        ExecuteCommand($"coin {amount}");
    }

#if UNITY_EDITOR
    private void OnClickGoto()
    {
        string chapter = comps.iptGotoX.text.Trim();
        string layer = comps.iptGotoY.text.Trim();
        ExecuteCommand($"goto {chapter}-{layer}");
    }
#endif

    /// <summary>执行输入框中的命令，并清空输入框保持焦点</summary>
    private void ExecuteCurrentInput()
    {
        string input = comps.iptConsole.text;
        if (string.IsNullOrWhiteSpace(input)) return;

        comps.iptConsole.text = string.Empty;
        comps.iptConsole.ActivateInputField();

        ExecuteCommand(input);
    }

    internal static void ExecuteCommand(string input)
    {
        if (ConsoleCommandManager.Instance.Execute(input, out string output))
        {
            Debug.Log($"[Console] > {input}\n{output}");
        }
        else
        {
            Debug.LogWarning($"[Console] 未知命令: {input}");
        }
    }

    /// <summary>关闭控制台：隐藏自身，重新显示入口</summary>
    private void OnClickClose()
    {
        UIManager.Instance.Hide(this);
        UIManager.Instance.Show<ConsoleEntryPanel>();
    }
#else
    protected override void OnOpen() { }
    protected override void OnShow() { }
    protected override void OnHide() { }
    protected override void OnClose() { }
#endif
}
