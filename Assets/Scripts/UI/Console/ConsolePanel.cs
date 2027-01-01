using System.Collections.Generic;
using Framework.Event;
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
    private readonly List<E_RelicEnum> _relicOptions = new();

    protected override void OnOpen()
    {
        comps.btnOk.onClick.AddListener(OnClickOk);
        comps.btnSkip.onClick.AddListener(OnClickSkip);
        comps.btnAddCoin.onClick.AddListener(OnClickAddCoin);
        comps.btnAddRelic.onClick.AddListener(OnClickAddRelic);
        comps.drpRelic.onValueChanged.AddListener(OnRelicSelected);
        EventManager.Instance.AddListener(E_EventEnum.OnLanguageChanged, RefreshRelicOptions);
        EventManager.Instance.AddListener(E_EventEnum.OnRelicChanged, RefreshRelicButton);
        RefreshRelicOptions();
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
        RefreshRelicButton();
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
        comps.btnAddRelic.onClick.RemoveListener(OnClickAddRelic);
        comps.drpRelic.onValueChanged.RemoveListener(OnRelicSelected);
        EventManager.Instance.RemoveListener(E_EventEnum.OnLanguageChanged, RefreshRelicOptions);
        EventManager.Instance.RemoveListener(E_EventEnum.OnRelicChanged, RefreshRelicButton);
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

    private void RefreshRelicOptions()
    {
        var dropdown = comps.drpRelic;
        int selected = _relicOptions.Count == 0 ? -1 : dropdown.value;
        _relicOptions.Clear();
        var names = new List<string>();
        foreach (E_RelicEnum id in System.Enum.GetValues(typeof(E_RelicEnum)))
        {
            var cfg = RelicHelper.GetConfig(id);
            if (cfg == null) continue;
            _relicOptions.Add(id);
            names.Add($"{cfg.Id}  {LanguageHelper.Get(cfg.Name)}");
        }

        dropdown.ClearOptions();
        dropdown.AddOptions(names);
        if (selected < 0 && CardGameEntry.IsInCardScene && RunManager.Instance.HasStarted)
            selected = _relicOptions.FindIndex(id => !RelicManager.Instance.Has(id));
        dropdown.SetValueWithoutNotify(Mathf.Max(0, selected));
        dropdown.RefreshShownValue();
        dropdown.interactable = names.Count > 0;
        RefreshRelicButton();
    }

    private void OnRelicSelected(int _) => RefreshRelicButton();

    private void RefreshRelicButton()
    {
        int index = comps.drpRelic.value;
        comps.btnAddRelic.interactable = CardGameEntry.IsInCardScene && RunManager.Instance.HasStarted
            && index >= 0 && index < _relicOptions.Count && !RelicManager.Instance.Has(_relicOptions[index]);
    }

    private void OnClickAddRelic()
    {
        int index = comps.drpRelic.value;
        if (index >= 0 && index < _relicOptions.Count)
            ExecuteCommand($"add relic {(int)_relicOptions[index]}");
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
