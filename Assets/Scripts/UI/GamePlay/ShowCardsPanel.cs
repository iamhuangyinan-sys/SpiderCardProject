using System;
using System.Collections.Generic;
using System.Linq;
using Framework.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 展示牌面板 —— 将连续同款牌叠放，连续滚动展示
/// 牌组查看、奖励预览等需要展示若干张牌的地方都用它
/// 也可进「选牌模式」：回调成功后关闭面板（商店删牌等）
/// 遮罩由 PanelBackdrop 独立保存，打开单牌详情时留给详情面板复用
/// 遮挡场景输入（实现 ISceneInputBlockPanel）
/// </summary>
public partial class ShowCardsPanel : TableOverlayPanel, IScrollHandler
{
    [SerializeField, Tooltip("打开牌列表时播放，留空静音")]
    private AudioClip openClip = null;

    // 只合并连续的同款牌。每叠记录首张的列表下标，供列表展示和详情翻页共用。
    private readonly List<int> _stackStarts = new();
    private ScrollRect _scroll;
    private int _detailStack = -1;
    private Button[] _sortButtons;

    private enum SortMethod { Acquisition, Suit, Rank, Special }

    /// <summary>列表里一格的内容（牌定义 + 要显示的属性）</summary>
    private struct CardShow
    {
        public CardDef def;
        public IReadOnlyList<E_CardAttributeEnum> attributes;
        public int originalIndex;
    }

    private readonly List<CardShow> _cards = new();
    private bool _useInGameAttributes;

    /// <summary>选牌模式下的回调（null = 纯展示）</summary>
    private Func<CardDef, bool> _onPick;

    /// <summary>展示本局牌组并启用排序</summary>
    public static void ShowDeck(IReadOnlyList<CardDef> defs, string info)
    {
        var panel = UIManager.Instance.Show<ShowCardsPanel>();
        if (panel == null) return;
        panel._onPick = null;
        panel.SetInfo(info);
        panel.SetDefs(defs, showSort: true);
    }

    /// <summary>打开面板并展示指定牌定义及其属性</summary>
    public static void ShowCards(IReadOnlyList<CardDef> defs, string info)
    {
        var panel = UIManager.Instance.Show<ShowCardsPanel>();
        if (panel == null) return;
        panel._onPick = null;
        panel.SetInfo(info);
        panel.SetDefs(defs);
    }

    /// <summary>打开面板并展示指定牌（发牌堆 / 弃牌堆等带属性的场合）</summary>
    public static void ShowCards(IReadOnlyList<CardData> cards, string info, int orderedPrefix = 0)
    {
        var panel = UIManager.Instance.Show<ShowCardsPanel>();
        if (panel == null) return;
        panel._onPick = null;
        panel.SetInfo(info);
        panel.SetCards(cards, orderedPrefix);
    }

    /// <summary>
    /// 选牌模式：回调返回 true 时关闭面板
    /// </summary>
    public static void PickCard(IReadOnlyList<CardDef> defs, string info, Func<CardDef, bool> onPick)
    {
        if (onPick == null) return;

        var panel = UIManager.Instance.Show<ShowCardsPanel>();
        if (panel == null) return;

        panel._onPick = onPick;      // 先设回调，SetDefs 里的刷新才会挂上点击
        panel.SetInfo(info);
        panel.SetDefs(defs);
    }

    private void SetInfo(string info) => comps.txtHint.text = info;

    protected override void OnOpen()
    {
        comps.btnClose.onClick.AddListener(OnClickClose);
        _scroll = comps.listCard.GetComponent<ScrollRect>();
        _sortButtons = new[] { comps.btnAcquisition, comps.btnSuit, comps.btnRank, comps.btnSpecial };
        comps.btnAcquisition.onClick.AddListener(SortByAcquisition);
        comps.btnSuit.onClick.AddListener(SortBySuit);
        comps.btnRank.onClick.AddListener(SortByRank);
        comps.btnSpecial.onClick.AddListener(SortBySpecial);
        comps.listCard.OnItemRender = RenderStack;
        UISoundEffect.PlaySound(openClip);
    }

    protected override void OnShow()
    {
        if (_detailStack >= 0)
        {
            int row = _detailStack / comps.listCard.Columns;
            float step = comps.listCard.CellStep.y;
            float top = _scroll.content.anchoredPosition.y;
            if (row * step < top || (row + 1) * step > top + _scroll.viewport.rect.height)
                comps.listCard.ScrollTo(_detailStack);
            _detailStack = -1;
        }
    }

    protected override void OnHide() => _scroll.StopMovement();

    protected override void OnClose()
    {
        base.OnClose();
        comps.btnClose.onClick.RemoveListener(OnClickClose);
        comps.btnAcquisition.onClick.RemoveListener(SortByAcquisition);
        comps.btnSuit.onClick.RemoveListener(SortBySuit);
        comps.btnRank.onClick.RemoveListener(SortByRank);
        comps.btnSpecial.onClick.RemoveListener(SortBySpecial);
        comps.listCard.OnItemRender = null;
        _stackStarts.Clear();
        _cards.Clear();
        _onPick = null;
    }

    /// <summary>设置要展示的场上牌（带属性）</summary>
    public void SetCards(IReadOnlyList<CardData> cards, int orderedPrefix = 0)
    {
        _useInGameAttributes = true;
        _cards.Clear();

        if (cards != null)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                _cards.Add(new CardShow { def = cards[i].PreviewDef, attributes = cards[i].attributes });
            }
        }

        SetLayout(false, orderedPrefix);
    }

    /// <summary>设置要展示的牌定义及其属性</summary>
    public void SetDefs(IReadOnlyList<CardDef> defs) => SetDefs(defs, showSort: false);

    private void SetDefs(IReadOnlyList<CardDef> defs, bool showSort)
    {
        _useInGameAttributes = false;
        _cards.Clear();

        if (defs != null)
        {
            for (int i = 0; i < defs.Count; i++)
            {
                _cards.Add(new CardShow { def = defs[i], attributes = defs[i].attributes, originalIndex = i });
            }
        }

        SetLayout(showSort);
    }

    private void SetLayout(bool showSort, int orderedPrefix = 0)
    {
        comps.imgSort.gameObject.SetActive(showSort);
        if (showSort) SelectSort(SortMethod.Acquisition);
        RebuildStacks(orderedPrefix);
    }

    private void SortByAcquisition() => SortBy(SortMethod.Acquisition);
    private void SortBySuit() => SortBy(SortMethod.Suit);
    private void SortByRank() => SortBy(SortMethod.Rank);
    private void SortBySpecial() => SortBy(SortMethod.Special);

    private void SelectSort(SortMethod method)
    {
        for (int i = 0; i < _sortButtons.Length; i++)
            _sortButtons[i].interactable = i != (int)method;

        var selected = (RectTransform)_sortButtons[(int)method].transform;
        comps.imgMark.rectTransform.anchoredPosition = new Vector2(selected.anchoredPosition.x, -28);
    }

    private void SortBy(SortMethod method)
    {
        if (!IsOpen || IsTransitioning || !comps.imgSort.gameObject.activeSelf) return;
        SelectSort(method);
        _cards.Sort((a, b) => CompareCards(a, b, method));
        RebuildStacks();
    }

    private static int CompareCards(CardShow a, CardShow b, SortMethod method)
    {
        int order = 0;
        switch (method)
        {
            case SortMethod.Suit:
                order = GetSortSuit(a.def).CompareTo(GetSortSuit(b.def));
                if (order == 0) order = GetSortRank(a.def).CompareTo(GetSortRank(b.def));
                break;
            case SortMethod.Rank:
                order = GetSortRank(a.def).CompareTo(GetSortRank(b.def));
                if (order == 0) order = GetSortSuit(a.def).CompareTo(GetSortSuit(b.def));
                break;
            case SortMethod.Special:
                order = IsSpecial(b.def).CompareTo(IsSpecial(a.def));
                break;
        }

        return order != 0 ? order : a.originalIndex.CompareTo(b.originalIndex);
    }

    private static int GetSortSuit(CardDef def) => CardSuitConst.SortKey(def.suits);

    private static int GetSortRank(CardDef def)
    {
        int? rank = CardResManager.GetMainRank(def.ranks);
        // 普通点数 1–13，其后依次是蜘蛛、变换、仅万能、无点数。
        if (rank == CardRankConst.Ignore) return 14;
        if (rank == CardRankConst.Transform) return 15;
        if (rank.HasValue) return rank.Value;
        return def.ranks?.Contains(CardRankConst.Wild) == true ? 16 : 17;
    }

    private static bool IsSpecial(CardDef def) =>
        def.attributes?.Count > 0 || def.HasSkill || def.flipSkill != E_FlipSkillEnum.None
        || def.ranks?.Contains(CardRankConst.Ignore) == true || def.ranks?.Contains(CardRankConst.Wild) == true
        || def.ranks?.Contains(CardRankConst.Transform) == true || def.suits?.Contains(CardSuitConst.Transform) == true;

    /// <summary>详情面板翻页用：当前可展示的牌数量</summary>
    public int CardCount => _cards.Count;

    /// <summary>详情面板翻页用：列表是否按「局内属性」口径展示</summary>
    public bool UseInGameAttributes => _useInGameAttributes;

    /// <summary>详情面板翻页用：取第 index 张牌的定义与属性</summary>
    public bool TryGetCard(int index, out CardDef def, out IReadOnlyList<E_CardAttributeEnum> attributes)
    {
        def = default;
        attributes = null;

        if (index < 0 || index >= _cards.Count) return false;

        def = _cards[index].def;
        attributes = _cards[index].attributes;
        return true;
    }

    // 仅叠放连续且完全相同的牌，不跨过其它牌，也不吞掉局内附加的属性及其顺序。
    private void RebuildStacks(int orderedPrefix = 0)
    {
        _stackStarts.Clear();
        for (int i = 0; i < _cards.Count; i++)
        {
            // 预知区逐张保留，紧接其后的第一张也不能叠入预知区。
            if (i == 0 || i <= orderedPrefix || !_cards[i].def.Equals(_cards[i - 1].def)
                || !SameAttributes(_cards[i].attributes, _cards[i - 1].attributes))
                _stackStarts.Add(i);
        }
        var list = comps.listCard;
        int rows = Mathf.Clamp(Mathf.CeilToInt((float)_stackStarts.Count / list.Columns), 1, 3);
        float height = rows * list.CellStep.y + 12f;
        ((RectTransform)_scroll.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        comps.imgSort.rectTransform.anchoredPosition = new Vector2(0, height * .5f + 61);
        comps.txtHint.rectTransform.anchoredPosition = new Vector2(0, -height * .5f - 55);
        _scroll.StopMovement();
        _scroll.content.anchoredPosition = Vector2.zero;
        list.ItemCount = _stackStarts.Count;
    }

    private static bool SameAttributes(IReadOnlyList<E_CardAttributeEnum> a, IReadOnlyList<E_CardAttributeEnum> b)
        => a == b || (a != null && b != null && a.SequenceEqual(b));

    // 列表内的滚动由 ScrollRect 自己处理，在外侧留白滚动也能浏览。
    public void OnScroll(PointerEventData eventData)
    {
        if (!IsOpen || IsTransitioning || eventData.pointerPress || eventData.dragging) return;
        _scroll.OnScroll(eventData);
    }

    private int StackOfCard(int index)
    {
        int match = _stackStarts.BinarySearch(index);
        return match >= 0 ? match : ~match - 1;
    }

    // 详情和列表共用分叠结果，翻页时只访问相邻叠的首张。
    internal int AdjacentStackStart(int index, int direction)
    {
        if (index < 0 || index >= _cards.Count) return -1;
        int stack = StackOfCard(index) + direction;
        return stack >= 0 && stack < _stackStarts.Count ? _stackStarts[stack] : -1;
    }

    internal void FollowCard(int index) => _detailStack = StackOfCard(index);

    private void RenderStack(int stack, BaseListItem item)
    {
        if (item is not ShowCardItem cell) return;
        var list = comps.listCard;
        int rowCount = Mathf.Min(list.Columns, list.ItemCount - stack / list.Columns * list.Columns);
        var rect = cell.RectTransform;
        float x = (_scroll.content.rect.width - rowCount * list.CellStep.x) * .5f
            + (list.CellStep.x - rect.rect.width) * .5f + stack % list.Columns * list.CellStep.x;
        rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);

        // ScrollList 在每一帧滚动时都更新位置，只在第一次取出或回收后印刷牌面。
        if (cell.comps.modCard.Def.IsValid) return;
        int index = _stackStarts[stack];
        int end = stack + 1 < _stackStarts.Count ? _stackStarts[stack + 1] : _cards.Count;
        var card = _cards[index];
        Action preview = () => ShowOneCardPanel.OpenFrom(this, index);
        Action click = _onPick == null ? preview : () => OnPickCard(index);
        cell.Bind(card.def, card.attributes, _useInGameAttributes, click, preview);
        cell.SetCopies(end - index);
    }

    /// <summary>选中一张牌，操作成功后关闭面板</summary>
    private void OnPickCard(int index)
    {
        if (_onPick == null) return;
        if (index < 0 || index >= _cards.Count) return;

        var callback = _onPick;
        var def = _cards[index].def;

        _onPick = null;   // 防止回调执行期间重复触发
        if (callback(def)) CloseSelf();
        else _onPick = callback;
    }

    private void OnClickClose()
    {
        if (!IsOpen || IsTransitioning) return;
        CloseSelf();
    }
}
