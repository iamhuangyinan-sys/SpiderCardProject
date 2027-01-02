using System.Linq;
using Framework.Event;
using Framework.UI;
using UnityEngine;
using UnityEngine.UI;

public partial class MainTopPanel : NormalPanel
{
    /// <summary>地图当前是否开着（mod_Map 用它做开 / 关切换）</summary>
    private bool _mapOpened;
    private HorizontalLayoutGroup _infoRow;
    private float _infoSpacing;

    /// <summary>顶栏牌组按钮（买牌飞行的落点）</summary>
    public RectTransform CardBuildAnchor => (RectTransform)comps.modCardBuild.transform;

    protected override void OnOpen()
    {
        _infoRow = comps.modCoinInfo.GetComponentInParent<HorizontalLayoutGroup>();
        _infoSpacing = _infoRow.spacing;

        EventManager.Instance.AddListener(E_EventEnum.OnLanguageChanged, RefreshDifficultyInfo);
        EventManager.Instance.AddListener(E_EventEnum.OnStraightCountChanged, RefreshProgress);
        EventManager.Instance.AddListener(E_EventEnum.OnLevelStart, OnLevelStart);
        EventManager.Instance.AddListener(E_EventEnum.OnCardsCollected, OnLevelEnd);
        EventManager.Instance.AddListener(E_EventEnum.OnShopClosed, RefreshLevelInfo);
        EventManager.Instance.AddListener(E_EventEnum.OnCoinChanged, RefreshCoinInfo);
        EventManager.Instance.AddListener(E_EventEnum.OnRunStarted, RefreshRunInfo);
        EventManager.Instance.AddListener(E_EventEnum.OnMainSuitsChanged, RefreshRunInfo);
        EventManager.Instance.AddListener(E_EventEnum.OnMapOpen, OnMapOpened);
        EventManager.Instance.AddListener(E_EventEnum.OnMapClose, OnMapClosed);

        comps.modCardBuild.OnClick += OnClickCardBuild;
        comps.modMenu.OnClick += OnClickMenu;
        comps.modMap.OnClick += OnClickMap;

        RefreshRunInfo();
        RefreshCoinInfo();
        SetProgressVisible(false);   // 选关状态不显示进度
        SetMapButtonVisible(false);  // 选关界面本身就是地图，默认藏起来
    }

    protected override void OnShow()
    {
        RefreshRunInfo();
        RefreshProgress();
        RefreshCoinInfo();
    }

    protected override void OnHide()
    {
        
    }

    protected override void OnClose()
    {
        EventManager.Instance.RemoveListener(E_EventEnum.OnLanguageChanged, RefreshDifficultyInfo);
        EventManager.Instance.RemoveListener(E_EventEnum.OnStraightCountChanged, RefreshProgress);
        EventManager.Instance.RemoveListener(E_EventEnum.OnLevelStart, OnLevelStart);
        EventManager.Instance.RemoveListener(E_EventEnum.OnCardsCollected, OnLevelEnd);
        EventManager.Instance.RemoveListener(E_EventEnum.OnShopClosed, RefreshLevelInfo);
        EventManager.Instance.RemoveListener(E_EventEnum.OnCoinChanged, RefreshCoinInfo);
        EventManager.Instance.RemoveListener(E_EventEnum.OnRunStarted, RefreshRunInfo);
        EventManager.Instance.RemoveListener(E_EventEnum.OnMainSuitsChanged, RefreshRunInfo);
        EventManager.Instance.RemoveListener(E_EventEnum.OnMapOpen, OnMapOpened);
        EventManager.Instance.RemoveListener(E_EventEnum.OnMapClose, OnMapClosed);

        comps.modCardBuild.OnClick -= OnClickCardBuild;
        comps.modMenu.OnClick -= OnClickMenu;
        comps.modMap.OnClick -= OnClickMap;
    }

    /// <summary>查看当前牌组</summary>
    private void OnClickCardBuild()
    {
        ShowCardsPanel.ShowDeck(RunManager.Instance.Deck, LanguageHelper.Get("title_deck_list"));
    }

    /// <summary>打开菜单（保存 / 回主菜单 / 退出）</summary>
    private void OnClickMenu()
    {
        // 只挡收牌结算期间：此时关卡已完成但奖励还没发，存档会留下坏档
        // （选关界面 / 商店 / 打牌中随时可开，牌局本身不入档）
        if (CardsManager.Instance.IsSettling) return;

        UIManager.Instance.Show<MenuPanel>();
    }

    /// <summary>地图按钮：打开 / 关闭地图（再点一次关闭）</summary>
    private void OnClickMap()
    {
        // 收牌结算期间不开：此时关卡已完成但奖励还没发，容易和进度刷新打架
        if (CardsManager.Instance.IsSettling) return;

        EventManager.Instance.Dispatch(_mapOpened ? E_EventEnum.OnMapClose : E_EventEnum.OnMapOpen);
    }

    private void OnMapOpened() => _mapOpened = true;

    private void OnMapClosed() => _mapOpened = false;

    /// <summary>地图按钮显隐（选关界面不显示 —— 那里本身就是地图）</summary>
    public void SetMapButtonVisible(bool visible)
    {
        if (comps.modMap != null) comps.modMap.gameObject.SetActive(visible);
    }

    private void RefreshRunInfo()
    {
        var run = RunManager.Instance;
        bool started = run.HasStarted;
        var suits = run.MainSuits;

        comps.modCardBuild.gameObject.SetActive(started);
        comps.imgSuit.gameObject.SetActive(started && suits.Count > 0);
        comps.imgHearts.gameObject.SetActive(started && suits.Contains(E_CardSuitEnum.Hearts));
        comps.imgDiamonds.gameObject.SetActive(started && suits.Contains(E_CardSuitEnum.Diamonds));
        comps.imgSpades.gameObject.SetActive(started && suits.Contains(E_CardSuitEnum.Spades));
        comps.imgClubs.gameObject.SetActive(started && suits.Contains(E_CardSuitEnum.Clubs));
        RefreshLevelInfo();
        RefreshDifficultyInfo();
    }

    /// <summary>开始一局：显示接龙进度并刷新</summary>
    private void OnLevelStart()
    {
        SetProgressVisible(true);
        RefreshProgress();
    }

    /// <summary>一局结束（收牌结算完成）：隐藏接龙进度 + 刷新层号</summary>
    private void OnLevelEnd()
    {
        SetProgressVisible(false);
        RefreshLevelInfo();
    }

    /// <summary>接龙进度显示开关</summary>
    private void SetProgressVisible(bool visible)
    {
        if (comps.txtLevelProgress != null)
        {
            comps.txtLevelProgress.gameObject.SetActive(visible);
        }
    }

    /// <summary>刷新接龙进度 "x / y"</summary>
    private void RefreshProgress()
    {
        var store = CardsStore.Instance;
        comps.txtLevelProgress.text = $"{store.straightCount} / {store.needStraightNum}";
    }

    /// <summary>刷新整局累计层号。</summary>
    private void RefreshLevelInfo()
    {
        var store = LevelStore.Instance;
        int layer = RunManager.Instance.HasStarted
            ? (store.currentChapter - 1) * LevelGenerationSettings.LayerCount + store.currentLayer
            : 0;
        comps.modLevelInfo.SetInfo(layer.ToString());
    }

    /// <summary>刷新金币数量（只显示数字）</summary>
    private void RefreshCoinInfo()
    {
        var coin = comps.modCoinInfo;
        coin.SetInfo(RunManager.Instance.Coin.ToString());

        // 布局组只计算图标的点击框。居中时扣掉首图左侧透明区，并计入伸出末框的金币数。
        var label = coin.comps.txtInfo;
        var row = (RectTransform)_infoRow.transform;
        float width = label.preferredWidth;
        float leftInset = RunManager.Instance.HasStarted ? 16f : 11f;
        float overhang = label.rectTransform.offsetMin.x + width - ((RectTransform)coin.transform).rect.width;
        row.anchoredPosition = new Vector2(-(leftInset + overhang) * .5f, row.anchoredPosition.y);

        // 超过默认数字框的部分由两处间距均摊，避免长数字碰到右侧装饰线。
        _infoRow.spacing = _infoSpacing - Mathf.Max(0f, width - label.rectTransform.rect.width) * .5f;
    }

    private void RefreshDifficultyInfo()
    {
        bool visible = RunManager.Instance.HasStarted;
        comps.modDifficultyInfo.gameObject.SetActive(visible);
        if (!visible) return;
        string id = RunManager.Instance.DifficultyId;
        comps.modDifficultyInfo.SetInfo(DifficultyHelper.GetNumber(id));
        var tip = DifficultyHelper.GetTip(id);
        comps.modDifficultyInfo.SetTip(tip.Title, tip.Content);
    }
}
