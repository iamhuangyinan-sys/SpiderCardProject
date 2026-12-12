using System.Collections.Generic;
using DG.Tweening;
using Framework.Event;
using Framework.Mgr;
using TMPro;
using UnityEngine;

/// <summary>
/// 卡牌表现层管理器 —— 订阅事件，创建/摆放/回收所有 CardView
/// 数据层变化 → 派发事件 → 这里读数据并驱动表现（拉取式刷新）
/// </summary>
public class CardViewManager : ManagerBase<CardViewManager>
{
    // ============ 布局参数 ============

    /// <summary>初始生成点</summary>
    private readonly Vector3 _startPos = new Vector3(0f, 0f, 0f);

    /// <summary>列间隔（向右 +X）</summary>
    private const float ColumnSpacing = 1.6f;

    /// <summary>
    /// 正面牌（翻开）的「自然」向下间隔 —— 未被压缩时用这个值
    /// 列太长会按列压缩（下限 = FaceDownSpacing），实际值看 _columnFaceUpSpacing
    /// </summary>
    public const float FaceUpSpacing = 0.65f;

    /// <summary>
    /// 带属性的正面牌额外多让出的间隔（0.25 → 自然值 0.9）。
    /// 属性图标行在牌面下半部，不多让一点会被下面那张牌盖住
    /// </summary>
    public const float FaceUpAttributeExtraSpacing = 0.25f;

    /// <summary>反面牌（牌背）的向下间隔（不参与压缩）</summary>
    private const float FaceDownSpacing = 0.3f;

    /// <summary>牌的世界高度（与美术的牌尺寸一致：1.4 × 1.9）—— 算列尾是否出屏用</summary>
    private const float CardHeight = 1.9f;

    /// <summary>列底离屏幕底边的留白（世界单位）</summary>
    private const float BottomMargin = 0.5f;

    // ============ 列内自适应间距 ============

    /// <summary>
    /// 每列当前实际用的「正面牌间距」（下标 = 列索引）—— 这是普通正面牌的基准值，
    /// 带属性的牌在此基础上再加 FaceUpAttributeExtraSpacing。
    /// 列的自然高度超出可用高度时只压它（反面间距不动），压到 FaceDownSpacing 为止；
    /// 还放不下就让它超出屏幕。
    /// </summary>
    private float[] _columnFaceUpSpacing = new float[0];

    // ============ View 管理 ============

    /// <summary>CardData → CardView 反向索引</summary>
    private readonly Dictionary<CardData, CardView> _viewDict = new();

    /// <summary>空列垫底图（CardEmpty 的子物体，按列顺序）</summary>
    private readonly List<GameObject> _emptySlots = new();

    /// <summary>发牌堆剩余数量文本</summary>
    private TMP_Text _drawPileCountText;

    /// <summary>弃牌堆数量文本</summary>
    private TMP_Text _discardPileCountText;

    /// <summary>牌包命中半径</summary>
    private const float PocketHitRadius = 1f;

    /// <summary>牌包牌的渲染排序</summary>
    private const int PocketSortingOrder = 500;

    /// <summary>牌包空槽物体（PocketEmpty 的子物体）</summary>
    private readonly List<GameObject> _pocketSlots = new();

    /// <summary>牌包空槽世界坐标</summary>
    private readonly List<Vector3> _pocketPositions = new();

    /// <summary>每个牌包的牌 View（null = 空）</summary>
    private readonly List<CardView> _pocketViews = new();

    /// <summary>牌桌场景物件（发牌堆 / 弃牌堆 / 空列垫底 / 空牌包槽 / 两个数量文本）：不玩牌时整体隐藏</summary>
    private readonly List<GameObject> _tableObjects = new();

    /// <summary>是否正在播放动画（动画期间锁定输入）</summary>
    public bool IsAnimating { get; private set; }

    /// <summary>发牌堆 Transform（发牌动画起点）</summary>
    private Transform _drawPileTrans;

    /// <summary>洗入动画的生成点（场景物体 CardSpawnPos，一般在屏幕中央）</summary>
    private Transform _cardSpawnTrans;

    /// <summary>弃牌堆 Transform（回收动画终点）</summary>
    private Transform _discardPileTrans;

    /// <summary>进行中的飞行动画数量（发牌/回收，减到 0 解锁输入）</summary>
    private int _animatingCount;

    protected override void OnInit()
    {
        EventManager.Instance.AddListener(E_EventEnum.OnTableChanged, OnTableChanged);
        EventManager.Instance.AddListener<int>(E_EventEnum.OnColumnChanged, OnColumnChanged);
        EventManager.Instance.AddListener<int>(E_EventEnum.OnColumnAppend, OnColumnAppend);
        EventManager.Instance.AddListener<int>(E_EventEnum.OnColumnPrepend, OnColumnPrepend);
        EventManager.Instance.AddListener<CardData>(E_EventEnum.OnCardChanged, OnCardChanged);
        EventManager.Instance.AddListener<CardData>(E_EventEnum.OnCardFaceChanged, OnCardFaceChanged);
        EventManager.Instance.AddListener<CardData>(E_EventEnum.OnCardToDiscard, OnCardToDiscard);
        EventManager.Instance.AddListener(E_EventEnum.OnShuffleBack, OnShuffleBack);
        EventManager.Instance.AddListener<CardData>(E_EventEnum.OnCardWashIn, OnCardWashIn);
        EventManager.Instance.AddListener<CardData>(E_EventEnum.OnCardShowAndAddToDiscard, OnCardShowAndAddToDiscard);
        EventManager.Instance.AddListener(E_EventEnum.OnDiscardToDrawPile, OnDiscardToDrawPile);
        EventManager.Instance.AddListener<CardData>(E_EventEnum.OnCardToDrawPile, OnCardToDrawPile);
        EventManager.Instance.AddListener<int>(E_EventEnum.OnDrawPileChanged, OnDrawPileChanged);
        EventManager.Instance.AddListener<int>(E_EventEnum.OnDiscardPileChanged, OnDiscardPileChanged);
        EventManager.Instance.AddListener<int>(E_EventEnum.OnPocketChanged, OnPocketChanged);

        FindEmptySlots();
        FindDrawPileCountText();
        FindDiscardPileCountText();
        FindPocketSlots();
        FindDrawPile();
        FindDiscardPile();
        FindCardSpawnPos();
    }

    protected override void OnDispose()
    {
        EventManager.Instance.RemoveListener(E_EventEnum.OnTableChanged, OnTableChanged);
        EventManager.Instance.RemoveListener<int>(E_EventEnum.OnColumnChanged, OnColumnChanged);
        EventManager.Instance.RemoveListener<int>(E_EventEnum.OnColumnAppend, OnColumnAppend);
        EventManager.Instance.RemoveListener<int>(E_EventEnum.OnColumnPrepend, OnColumnPrepend);
        EventManager.Instance.RemoveListener<CardData>(E_EventEnum.OnCardChanged, OnCardChanged);
        EventManager.Instance.RemoveListener<CardData>(E_EventEnum.OnCardFaceChanged, OnCardFaceChanged);
        EventManager.Instance.RemoveListener<CardData>(E_EventEnum.OnCardToDiscard, OnCardToDiscard);
        EventManager.Instance.RemoveListener(E_EventEnum.OnShuffleBack, OnShuffleBack);
        EventManager.Instance.RemoveListener<CardData>(E_EventEnum.OnCardWashIn, OnCardWashIn);
        EventManager.Instance.RemoveListener<CardData>(E_EventEnum.OnCardShowAndAddToDiscard, OnCardShowAndAddToDiscard);
        EventManager.Instance.RemoveListener(E_EventEnum.OnDiscardToDrawPile, OnDiscardToDrawPile);
        EventManager.Instance.RemoveListener<CardData>(E_EventEnum.OnCardToDrawPile, OnCardToDrawPile);
        EventManager.Instance.RemoveListener<int>(E_EventEnum.OnDrawPileChanged, OnDrawPileChanged);
        EventManager.Instance.RemoveListener<int>(E_EventEnum.OnDiscardPileChanged, OnDiscardPileChanged);
        EventManager.Instance.RemoveListener<int>(E_EventEnum.OnPocketChanged, OnPocketChanged);

        ClearAllViews();
        _emptySlots.Clear();

        _animatingCount = 0;
        IsAnimating = false;
    }

    // ============ 牌桌场景物件显隐 ============

    /// <summary>
    /// 牌桌场景物件显隐：打牌关开始时显示，结算收牌、选关界面挡上来后再隐藏
    /// （只控制牌桌装饰物，牌本身由对象池创建，不在这里管）
    /// </summary>
    public void SetTableVisible(bool visible)
    {
        foreach (var go in _tableObjects)
        {
            if (go != null) go.SetActive(visible);
        }
    }

    // ============ 事件回调 ============

    /// <summary>整桌刷新：回收旧 View，按当前数据重建</summary>
    private void OnTableChanged()
    {
        ClearAllViews();
        RebuildAll();
    }

    /// <summary>局部刷新某列</summary>
    private void OnColumnChanged(int columnIndex)
    {
        RebuildColumn(columnIndex);
    }

    /// <summary>某列末尾增量追加一张（发牌用，不重建整列）</summary>
    private void OnColumnAppend(int columnIndex)
    {
        AppendCardToColumn(columnIndex);
    }

    /// <summary>某列堆底增量插入一张（沉底发牌用）</summary>
    private void OnColumnPrepend(int columnIndex)
    {
        PrependCardToColumn(columnIndex);
    }

    /// <summary>单张牌变化（牌背 → 正面）：播放翻牌动画</summary>
    private void OnCardChanged(CardData cardData)
    {
        if (!_viewDict.TryGetValue(cardData, out var view)) return;

        // 计算该牌的正常排序（翻牌结束后应恢复的层级，避免读到飞行中的临时抬升值）
        int finalOrder = GetNormalSortingOrder(cardData, view);
        CardAnimationHelper.FlipUp(view, finalOrder);

        RefreshColumnAfterCardChanged(view, cardData);
    }

    /// <summary>
    /// 单张牌换面（复制技能）：牌本来就是正面，直接换成新牌面，不播翻牌动画
    /// </summary>
    private void OnCardFaceChanged(CardData cardData)
    {
        if (!_viewDict.TryGetValue(cardData, out var view)) return;

        view.Refresh();   // 先按新牌定义立刻重画（不等整列重解析那一帧）

        RefreshColumnAfterCardChanged(view, cardData);
    }

    /// <summary>
    /// 单张牌的内容 / 朝向变了之后：重算本列间距 → 受影响的牌归位 → 整列重解析显示值。
    /// 牌背 → 正面会改变间距构成（列会变高），所以间距要重算；
    /// 只有它下面的牌会移位（它自己的位置只取决于上面的间隔）
    /// </summary>
    private void RefreshColumnAfterCardChanged(CardView view, CardData cardData)
    {
        if (view.columnIndex < 0) return;

        var store = CardsStore.Instance;
        if (view.columnIndex >= store.columns.Count) return;

        var column = store.columns[view.columnIndex];
        int row = column.IndexOf(cardData);
        if (row < 0) return;

        if (RefreshColumnSpacing(view.columnIndex, column))
        {
            MoveColumnCards(view.columnIndex, column, row + 1);
        }

        // 这张牌翻开了 / 换牌了 → 它自己以及它下面所有牌的实际值都可能变，整列重解析一遍
        RefreshDisplay(view.columnIndex);
    }

    /// <summary>计算一张牌在列中的正常渲染排序（不在列则保持当前）</summary>
    private int GetNormalSortingOrder(CardData cardData, CardView view)
    {
        if (view.columnIndex < 0) return view.CurrentSortingOrder;

        var column = CardsStore.Instance.columns[view.columnIndex];
        int row = column.IndexOf(cardData);
        return row >= 0 ? GetSortingOrder(view.columnIndex, row) : view.CurrentSortingOrder;
    }

    /// <summary>单张牌回收：从当前位置飞到弃牌堆，落地后回收 View</summary>
    private void OnCardToDiscard(CardData cardData)
    {
        if (_viewDict.TryGetValue(cardData, out var view))
        {
            _viewDict.Remove(cardData);
        }
        else
        {
            // 新生成的牌没有场上 View，从生成点直接飞入弃牌堆。
            view = CardPoolManager.Instance.GetCard();
            if (view == null) return;
            view.ShowFace(cardData);
            view.transform.position = GetCardSpawnPosition();
        }

        // 销毁牌共用飞行动画，但不会进入弃牌堆。
        if (!cardData.HasAttribute(E_CardAttributeEnum.Destroy))
            CardSoundHelper.PlayFly();

        FlyViewAndRecycle(view, view.transform.position, GetDiscardPilePosition());
    }

    /// <summary>洗入发牌堆：在 CardSpawnPos 生成一张正面牌，停留展示一下再飞到发牌堆，落地回收</summary>
    private void OnCardWashIn(CardData cardData)
    {
        ShowCardAndFlyToPile(cardData, GetDrawPilePosition());
    }

    /// <summary>中央展示新牌，再飞入弃牌堆，复用洗入发牌堆的展示节奏。</summary>
    private void OnCardShowAndAddToDiscard(CardData cardData)
    {
        ShowCardAndFlyToPile(cardData, GetDiscardPilePosition());
    }

    private void ShowCardAndFlyToPile(CardData cardData, Vector3 target)
    {
        var view = CardPoolManager.Instance.GetCard();
        if (view == null)
        {
            Debug.LogWarning("[洗入] 取牌失败：对象池返回 null");
            return;
        }

        // 用 CardData 而不是裸 id：临时牌也要把属性（毒 / 沉底）画出来
        view.ShowFace(cardData);

        var tween = CardAnimationHelper.WashInTo(view, GetCardSpawnPosition(), target);
        PlayAndRecycle(tween, view);
    }

    /// <summary>弃牌堆洗回：临时一张牌背从弃牌堆飞到发牌堆，落地回收</summary>
    private void OnShuffleBack()
    {
        PlayCardBackToDrawPile(CardSoundHelper.PlayShuffle);
    }

    /// <summary>结算收牌：弃牌堆整堆收回发牌堆（用一张牌背代表，与洗回动画一致）</summary>
    private void OnDiscardToDrawPile()
    {
        PlayCardBackToDrawPile(CardSoundHelper.PlayFly);
    }

    /// <summary>结算收牌：单张牌本体收回发牌堆（场上列 / 牌包的牌）</summary>
    private void OnCardToDrawPile(CardData cardData)
    {
        var view = TakeViewOf(cardData);
        if (view == null) return;

        CardSoundHelper.PlayFly();
        FlyViewAndRecycle(view, view.transform.position, GetDrawPilePosition());
    }

    /// <summary>取出某张牌的 View 并解除持有（场上列优先，其次牌包），不存在返回 null</summary>
    private CardView TakeViewOf(CardData cardData)
    {
        if (_viewDict.TryGetValue(cardData, out var view))
        {
            _viewDict.Remove(cardData);
            return view;
        }

        for (int i = 0; i < _pocketViews.Count; i++)
        {
            var pocketView = _pocketViews[i];
            if (pocketView == null || pocketView.data != cardData) continue;

            _pocketViews[i] = null;
            return pocketView;
        }

        return null;
    }

    /// <summary>一张牌从 from 飞到 to，落地后回收 View（弃牌堆 / 发牌堆共用），飞行期间锁输入</summary>
    private void FlyViewAndRecycle(CardView view, Vector3 from, Vector3 to)
    {
        PlayAndRecycle(CardAnimationHelper.FlyTo(view, from, to), view);
    }

    /// <summary>播完整段动画并收回 View：动画（含停留段）期间锁输入，播完还给对象池</summary>
    private void PlayAndRecycle(Tween tween, CardView view)
    {
        _animatingCount++;
        IsAnimating = true;

        tween.OnComplete(() =>
        {
            _animatingCount--;
            if (_animatingCount <= 0)
            {
                _animatingCount = 0;
                IsAnimating = false;
            }

            CardPoolManager.Instance.Recycle(view);
        });
    }

    /// <summary>播放弃牌堆飞回发牌堆的动画和起飞音效</summary>
    private void PlayCardBackToDrawPile(System.Action playSound)
    {
        var view = CardPoolManager.Instance.GetCard();
        if (view == null) return;

        view.ShowBack();
        playSound();
        FlyViewAndRecycle(view, GetDiscardPilePosition(), GetDrawPilePosition());
    }

    /// <summary>发牌堆数量变化：更新剩余数量文本</summary>
    private void OnDrawPileChanged(int count)
    {
        if (_drawPileCountText != null)
        {
            _drawPileCountText.text = count.ToString();
        }
    }

    /// <summary>弃牌堆数量变化：更新数量文本</summary>
    private void OnDiscardPileChanged(int count)
    {
        if (_discardPileCountText != null)
        {
            _discardPileCountText.text = count.ToString();
        }
    }

    /// <summary>牌包变化：刷新该牌包的牌显示</summary>
    private void OnPocketChanged(int pocketIndex)
    {
        RefreshPocket(pocketIndex);
    }

    // ============ 内部 ============

    /// <summary>根据当前数据全量创建 View（直接摆位，不做动画）</summary>
    private void RebuildAll()
    {
        var store = CardsStore.Instance;

        for (int col = 0; col < store.columns.Count; col++)
        {
            var column = store.columns[col];

            RefreshColumnSpacing(col, column);   // 先定下本列间距，再算每张牌的位置

            for (int row = 0; row < column.Count; row++)
            {
                var cardData = column[row];
                var view = CardPoolManager.Instance.GetCard();
                if (view == null) continue;

                view.Bind(cardData);
                view.columnIndex = col;
                view.SetPosition(GetCardPosition(col, column, row));
                view.SetSortingOrder(GetSortingOrder(col, row));
                _viewDict[cardData] = view;
            }

            RefreshDisplay(col);   // 全量重建也要过一遍解析（多重花色 / 多重点数的对齐）
        }

        RefreshEmptySlots();
        RefreshPocketSlots();

        // 全量重建（开局 / 读档）后牌包里的牌也要摆上 View，否则牌包看着是空的
        for (int i = 0; i < CardsStore.Instance.pockets.Count; i++)
        {
            RefreshPocket(i);
        }
    }

    /// <summary>在场景中查找发牌堆（挂 DrawPileController 的物体）</summary>
    private void FindDrawPile()
    {
        var controller = Object.FindAnyObjectByType<DrawPileController>();
        if (controller != null)
        {
            _drawPileTrans = controller.transform;
            _tableObjects.Add(controller.gameObject);
        }
        else
        {
            Debug.LogWarning("[CardViewManager] 场景中未找到 DrawPileController，发牌动画将使用默认起点");
        }
    }

    /// <summary>发牌堆世界坐标（未找到则用初始生成点）</summary>
    private Vector3 GetDrawPilePosition()
    {
        return _drawPileTrans != null ? _drawPileTrans.position : _startPos;
    }

    /// <summary>在场景中查找弃牌堆（回收动画终点）</summary>
    private void FindDiscardPile()
    {
        var go = GameObject.Find("DiscardPile");
        if (go != null)
        {
            _discardPileTrans = go.transform;
            _tableObjects.Add(go);
        }
        else
        {
            Debug.LogWarning("[CardViewManager] 场景中未找到 DiscardPile，回收动画将使用默认位置");
        }
    }

    /// <summary>弃牌堆世界坐标（未找到则用初始生成点）</summary>
    private Vector3 GetDiscardPilePosition()
    {
        return _discardPileTrans != null ? _discardPileTrans.position : _startPos;
    }

    /// <summary>在场景中查找洗入动画的生成点（空物体 CardSpawnPos）</summary>
    private void FindCardSpawnPos()
    {
        var go = GameObject.Find("CardSpawnPos");
        if (go != null)
        {
            _cardSpawnTrans = go.transform;
        }
        else
        {
            Debug.LogWarning("[CardViewManager] 场景中未找到 CardSpawnPos，洗入动画将使用默认生成点");
        }
    }

    /// <summary>洗入动画生成点世界坐标（未找到则用初始生成点）</summary>
    private Vector3 GetCardSpawnPosition()
    {
        return _cardSpawnTrans != null ? _cardSpawnTrans.position : _startPos;
    }

    /// <summary>
    /// 刷新某列的显示：从列顶往下走一遍，每张多重花色 / 多重点数的牌跟**上面那张牌的实际值**
    /// 对齐（花色同花、点数正好小 1），更新 CardData 并刷新牌面。
    /// 任何列结构变化后都调一次：重建列 / 增量追加 / 沉底插入 / 翻牌
    ///
    /// 列首、紧接在牌背或容器后面的明牌沿用上一次的显示值。
    /// 没显示过的牌才使用原始列表。
    /// </summary>
    private void RefreshDisplay(int columnIndex)
    {
        var store = CardsStore.Instance;
        if (columnIndex < 0 || columnIndex >= store.columns.Count) return;

        var column = store.columns[columnIndex];

        // 上一张牌的「实际值」（列顶没有上面 → null）
        IReadOnlyList<int> aboveSuits = null;
        int? aboveRank = null;

        for (int row = 0; row < column.Count; row++)
        {
            var card = column[row];

            // 牌背：看不到，也不参与对齐（它下面的牌不受它约束）
            if (!card.isFaceUp)
            {
                card.displaySuits = null;
                card.displayRanks = null;

                aboveSuits = null;
                aboveRank = null;
                continue;
            }

            IReadOnlyList<int> suits;
            IReadOnlyList<int> ranks;

            if (aboveSuits == null && aboveRank == null)
            {
                suits = card.displaySuits ?? card.suits;
                ranks = card.displayRanks ?? card.ranks;
            }
            else
            {
                suits = CardDisplayHelper.PromoteSuit(card.suits, aboveSuits);
                ranks = CardDisplayHelper.PromoteRank(card.ranks, aboveRank);
            }

            if (card.displaySuits != suits || card.displayRanks != ranks)
            {
                card.displaySuits = suits;
                card.displayRanks = ranks;
                GetView(card)?.Refresh();
            }

            // 容器承接的第一张牌沿用当前牌面，后面的牌继续按各自相邻牌对齐。
            if (card.HasAttribute(E_CardAttributeEnum.Container))
            {
                aboveSuits = null;
                aboveRank = null;
            }
            else
            {
                aboveSuits = suits;
                aboveRank = CardDisplayHelper.EffectiveRank(ranks);
            }
        }
    }

    private void RebuildColumn(int columnIndex)
    {
        var store = CardsStore.Instance;
        if (columnIndex < 0 || columnIndex >= store.columns.Count) return;

        var column = store.columns[columnIndex];

        RefreshColumnSpacing(columnIndex, column);   // 先定下本列间距，再算每张牌的位置

        // 回收该列所有 View（按列归属找，包括已从数据移除的牌）
        var toRemove = new List<CardData>();
        foreach (var kv in _viewDict)
        {
            if (kv.Value == null || kv.Value.columnIndex != columnIndex) continue;

            // 刚被拖进牌包的牌：View 留着别回收 —— 牌包只是换个位置摆，
            // 牌面（主花色 / 主点数）要保持原样，由 RefreshPocket 接手
            if (IsInPocket(kv.Key)) continue;

            CardPoolManager.Instance.Recycle(kv.Value);
            toRemove.Add(kv.Key);
        }
        foreach (var key in toRemove)
        {
            _viewDict.Remove(key);
        }

        // 重建该列
        for (int row = 0; row < column.Count; row++)
        {
            var cardData = column[row];
            var view = CardPoolManager.Instance.GetCard();
            if (view == null) continue;

            view.Bind(cardData);
            view.columnIndex = columnIndex;
            view.SetPosition(GetCardPosition(columnIndex, column, row));
            view.SetSortingOrder(GetSortingOrder(columnIndex, row));
            _viewDict[cardData] = view;
        }

        RefreshDisplay(columnIndex);
        RefreshEmptySlots();
    }

    /// <summary>在指定列末尾增量添加一张牌的 View（发牌用，不回收整列）</summary>
    private void AppendCardToColumn(int columnIndex)
    {
        var store = CardsStore.Instance;
        if (columnIndex < 0 || columnIndex >= store.columns.Count) return;

        var column = store.columns[columnIndex];
        if (column.Count == 0) return;

        int row = column.Count - 1;
        var cardData = column[row];
        if (_viewDict.ContainsKey(cardData)) return;

        // 新牌到位前先定下本列间距：变长了可能要压缩，压缩了已有的牌要一起让位
        if (RefreshColumnSpacing(columnIndex, column))
        {
            MoveColumnCards(columnIndex, column, 0);
        }

        var view = CardPoolManager.Instance.GetCard();
        if (view == null) return;

        view.Bind(cardData);
        view.columnIndex = columnIndex;

        // 发牌动画：从发牌堆飞到该列顶部，飞行期间锁定输入，落地恢复层级并解锁
        int finalOrder = GetSortingOrder(columnIndex, row);
        Vector3 target = GetCardPosition(columnIndex, column, row);
        view.SetSortingOrder(finalOrder);
        CardSoundHelper.PlayFly();
        var tween = CardAnimationHelper.FlyTo(view, GetDrawPilePosition(), target);

        _animatingCount++;
        IsAnimating = true;
        tween.OnComplete(() =>
        {
            view.SetSortingOrder(finalOrder);
            _animatingCount--;
            if (_animatingCount <= 0)
            {
                _animatingCount = 0;
                IsAnimating = false;
            }
        });

        _viewDict[cardData] = view;
        RefreshDisplay(columnIndex);
    }

    /// <summary>
    /// 在指定列堆底（第 0 位）增量插入一张牌的 View（沉底发牌用，不回收整列）：
    /// 沉底牌的牌背从发牌堆飞到堆底位置，同列其余牌整体下移一格（同步过渡），期间锁定输入
    /// </summary>
    private void PrependCardToColumn(int columnIndex)
    {
        var store = CardsStore.Instance;
        if (columnIndex < 0 || columnIndex >= store.columns.Count) return;

        var column = store.columns[columnIndex];
        if (column.Count == 0) return;

        // 堆底牌就是刚插入的那张（数据层 Insert(0) 后派发事件）
        var cardData = column[0];
        if (_viewDict.ContainsKey(cardData)) return;

        // 插入后列变长了：先重算间距（可能触发压缩），其余牌整体推新位置（行号 +1）
        RefreshColumnSpacing(columnIndex, column);
        MoveColumnCards(columnIndex, column, 1);

        var view = CardPoolManager.Instance.GetCard();
        if (view == null) return;

        view.Bind(cardData);
        view.columnIndex = columnIndex;

        // 沉底牌飞入堆底（数据为背面朝上，View 会自动刷成牌背）
        int finalOrder = GetSortingOrder(columnIndex, 0);
        Vector3 target = GetCardPosition(columnIndex, column, 0);
        view.SetSortingOrder(finalOrder);
        CardSoundHelper.PlayFly();
        var tween = CardAnimationHelper.FlyTo(view, GetDrawPilePosition(), target);

        _animatingCount++;
        IsAnimating = true;
        tween.OnComplete(() =>
        {
            view.SetSortingOrder(finalOrder);
            _animatingCount--;
            if (_animatingCount <= 0)
            {
                _animatingCount = 0;
                IsAnimating = false;
            }
        });

        _viewDict[cardData] = view;
        RefreshDisplay(columnIndex);
    }

    /// <summary>回收所有 View 并清空索引</summary>
    private void ClearAllViews()
    {
        foreach (var view in _viewDict.Values)
        {
            CardPoolManager.Instance.Recycle(view);
        }
        _viewDict.Clear();

        // 回收牌包 View
        for (int i = 0; i < _pocketViews.Count; i++)
        {
            if (_pocketViews[i] != null)
            {
                CardPoolManager.Instance.Recycle(_pocketViews[i]);
                _pocketViews[i] = null;
            }
        }
    }

    /// <summary>按数据查找对应的 View（不存在返回 null）</summary>
    public CardView GetView(CardData cardData)
    {
        return _viewDict.TryGetValue(cardData, out var view) ? view : null;
    }

    /// <summary>在场景中查找 CardEmpty 及其垫底子物体</summary>
    private void FindEmptySlots()
    {
        _emptySlots.Clear();

        var cardEmpty = GameObject.Find("CardEmpty");
        if (cardEmpty == null)
        {
            Debug.LogWarning("[CardViewManager] 场景中未找到 CardEmpty");
            return;
        }

        _tableObjects.Add(cardEmpty);

        foreach (Transform child in cardEmpty.transform)
        {
            _emptySlots.Add(child.gameObject);
        }
    }

    /// <summary>按列数显示前 N 个垫底图（垫底图一直显示，非空列的自然被牌盖住）</summary>
    private void RefreshEmptySlots()
    {
        int columnCount = CardsStore.Instance.columns.Count;
        for (int i = 0; i < _emptySlots.Count; i++)
        {
            _emptySlots[i].SetActive(i < columnCount);
        }
    }

    /// <summary>在场景中查找发牌堆数量文本</summary>
    private void FindDrawPileCountText()
    {
        var go = GameObject.Find("DrawPileCountText");
        if (go != null)
        {
            _drawPileCountText = go.GetComponent<TMP_Text>();
            _tableObjects.Add(go);
        }

        if (_drawPileCountText == null)
        {
            Debug.LogWarning("[CardViewManager] 场景中未找到 DrawPileCountText");
        }
    }

    /// <summary>在场景中查找弃牌堆数量文本</summary>
    private void FindDiscardPileCountText()
    {
        var go = GameObject.Find("DiscardPileCountText");
        if (go != null)
        {
            _discardPileCountText = go.GetComponent<TMP_Text>();
            _tableObjects.Add(go);
        }

        if (_discardPileCountText == null)
        {
            Debug.LogWarning("[CardViewManager] 场景中未找到 DiscardPileCountText");
        }
    }

    /// <summary>在场景中查找 PocketEmpty 及其空槽子物体</summary>
    private void FindPocketSlots()
    {
        _pocketSlots.Clear();
        _pocketPositions.Clear();

        var pocketEmpty = GameObject.Find("PocketEmpty");
        if (pocketEmpty == null)
        {
            Debug.LogWarning("[CardViewManager] 场景中未找到 PocketEmpty");
            return;
        }

        _tableObjects.Add(pocketEmpty);

        foreach (Transform child in pocketEmpty.transform)
        {
            _pocketSlots.Add(child.gameObject);
            _pocketPositions.Add(child.position);
        }

        // 初始化牌包 View 引用（数量 = 牌包数）
        _pocketViews.Clear();
        for (int i = 0; i < CardsStore.Instance.pockets.Count; i++)
        {
            _pocketViews.Add(null);
        }
    }

    /// <summary>按牌包数量显示前 N 个空槽，并同步牌包 View 列表数量</summary>
    private void RefreshPocketSlots()
    {
        int count = CardsStore.Instance.pockets.Count;
        for (int i = 0; i < _pocketSlots.Count; i++)
        {
            _pocketSlots[i].SetActive(i < count);
        }

        // 同步牌包 View 列表数量
        while (_pocketViews.Count < count)
        {
            _pocketViews.Add(null);
        }
        while (_pocketViews.Count > count)
        {
            var last = _pocketViews[_pocketViews.Count - 1];
            if (last != null) CardPoolManager.Instance.Recycle(last);
            _pocketViews.RemoveAt(_pocketViews.Count - 1);
        }
    }

    /// <summary>根据世界坐标判定最近的牌包索引（命中半径内），否则 -1</summary>
    public int GetPocketIndexAt(Vector3 worldPos)
    {
        int count = CardsStore.Instance.pockets.Count;
        int nearest = -1;
        float minDist = PocketHitRadius;
        for (int i = 0; i < count && i < _pocketPositions.Count; i++)
        {
            float d = Vector2.Distance(worldPos, _pocketPositions[i]);
            if (d < minDist)
            {
                minDist = d;
                nearest = i;
            }
        }
        return nearest;
    }

    /// <summary>刷新某个牌包的牌显示（有牌建 View 盖住空槽，无牌清空）</summary>
    private void RefreshPocket(int pocketIndex)
    {
        var store = CardsStore.Instance;
        if (pocketIndex < 0 || pocketIndex >= store.pockets.Count) return;
        if (pocketIndex >= _pocketViews.Count) return;

        // 回收旧 View
        if (_pocketViews[pocketIndex] != null)
        {
            CardPoolManager.Instance.Recycle(_pocketViews[pocketIndex]);
            _pocketViews[pocketIndex] = null;
        }

        // 有牌则摆上 View
        var card = store.pockets[pocketIndex];
        if (card == null) return;

        // 从列里拖进来的牌：接着用原来那个 View —— 牌面（主花色 / 主点数）保持原样，
        // 不重算对齐（牌包里的牌没有列上下文，重算会变回原始值，看着很怪）
        var view = TakeViewOf(card);
        if (view == null)
        {
            view = CardPoolManager.Instance.GetCard();
            if (view == null) return;

            view.Bind(card);
        }

        view.columnIndex = -1;
        view.SetPosition(GetPocketPosition(pocketIndex));
        view.SetSortingOrder(PocketSortingOrder);
        _pocketViews[pocketIndex] = view;
    }

    /// <summary>这张牌现在是不是在某个牌包里（牌包只暂存，不该重刷牌面）</summary>
    private static bool IsInPocket(CardData card)
    {
        return CardsStore.Instance.pockets.Contains(card);
    }

    /// <summary>获取牌包的世界坐标</summary>
    private Vector3 GetPocketPosition(int pocketIndex)
    {
        if (pocketIndex < 0 || pocketIndex >= _pocketPositions.Count) return Vector3.zero;
        return _pocketPositions[pocketIndex];
    }

    /// <summary>根据世界坐标判定落点列索引（越界返回 -1）</summary>
    public int GetColumnIndexAt(Vector3 worldPos)
    {
        int col = Mathf.RoundToInt((worldPos.x - _startPos.x) / ColumnSpacing);
        if (col < 0 || col >= CardsStore.Instance.columnCount) return -1;
        return col;
    }

    /// <summary>计算卡牌世界坐标：向右为列，向下为行；列内间隔取决于上面那张牌（正面用本列压缩后的间距、牌背固定）</summary>
    private Vector3 GetCardPosition(int columnIndex, List<CardData> column, int rowIndex)
    {
        float x = _startPos.x + columnIndex * ColumnSpacing;
        float faceUpSpacing = GetFaceUpSpacing(columnIndex);

        // 从列顶往下累加：间隔取决于上面那张牌是翻开还是牌背
        float y = _startPos.y;
        for (int i = 1; i <= rowIndex; i++)
        {
            y -= GetCardSpacing(column[i - 1], faceUpSpacing);
        }

        return new Vector3(x, y, _startPos.z);
    }

    /// <summary>
    /// 一张牌下面该留多少间距（取决于这张牌自己）：
    ///   牌背 → 固定 FaceDownSpacing；
    ///   普通正面牌 → 本列压缩后的 faceUpSpacing；
    ///   有属性图标行的正面牌 → 再多让 FaceUpAttributeExtraSpacing（把图标行露出来）
    /// </summary>
    private static float GetCardSpacing(CardData card, float faceUpSpacing)
    {
        if (!card.isFaceUp) return FaceDownSpacing;

        return HasAttributeRow(card) ? faceUpSpacing + FaceUpAttributeExtraSpacing : faceUpSpacing;
    }

    /// <summary>有技能图标或可见属性时为图标行预留列间距</summary>
    private static bool HasAttributeRow(CardData card)
    {
        var res = CardResManager.Instance;
        if (card.def.IsValid && (res.GetPlaceSkillIcon(card.placeSkill) != null ||
            res.GetFlipSkillIcon(card.flipSkill) != null)) return true;
        if (card.attributes == null) return false;

        foreach (var attribute in card.attributes)
        {
            if (CardFaceHelper.IsAttributeVisibleInGame(attribute)) return true;
        }

        return false;
    }

    // ============ 列内自适应间距（防出屏） ============

    /// <summary>取某列当前实际用的正面牌间距（越界则返回自然间距）</summary>
    public float GetFaceUpSpacing(int columnIndex)
    {
        return columnIndex >= 0 && columnIndex < _columnFaceUpSpacing.Length
            ? _columnFaceUpSpacing[columnIndex]
            : FaceUpSpacing;
    }

    /// <summary>
    /// 按当前列数据重算该列的正面牌间距，返回是否发生变化。
    ///
    /// 算法（闭式解，不用迭代）：
    ///   列高 H(s) = 正面间隔数 × s + 牌背间隔数 × FaceDownSpacing
    ///   令 H(s) ≤ 可用高度 → s ≤ (可用高度 − 牌背部分) / 正面间隔数
    ///   然后把 s 夹到 [FaceDownSpacing, FaceUpSpacing] 里：
    ///     列短 → 夹回 FaceUpSpacing（不变）
    ///     列长 → 压缩，最多压到和牌背一样紧（再紧就不好认牌了）
    ///     压到底还不够 → 就用下限，让它超出屏幕
    /// </summary>
    private bool RefreshColumnSpacing(int columnIndex, List<CardData> column)
    {
        if (column == null) return false;

        EnsureSpacingArray(columnIndex + 1);

        float target = CalcFaceUpSpacing(column, GetAvailableColumnHeight());
        if (Mathf.Approximately(_columnFaceUpSpacing[columnIndex], target)) return false;

        _columnFaceUpSpacing[columnIndex] = target;
        return true;
    }

    /// <summary>
    /// 算出这一列应该用的正面牌间距（下限 = FaceDownSpacing）。
    /// 带属性的正面牌固定多让 FaceUpAttributeExtraSpacing，压缩时这部分高度也要算进去：
    ///   列高 H(s) = 普通正面间隔数 × s + 属性正面间隔数 × (s + extra) + 牌背部分
    /// </summary>
    private static float CalcFaceUpSpacing(List<CardData> column, float available)
    {
        // 最后一张牌下面没有牌，不参与高度累加
        int faceUpGaps = 0;
        int attributeGaps = 0;
        float faceDownHeight = 0f;

        for (int i = 0; i < column.Count - 1; i++)
        {
            var card = column[i];

            if (!card.isFaceUp) faceDownHeight += FaceDownSpacing;
            else if (HasAttributeRow(card)) attributeGaps++;
            else faceUpGaps++;
        }

        int totalFaceUpGaps = faceUpGaps + attributeGaps;
        if (totalFaceUpGaps == 0) return FaceUpSpacing;   // 全是牌背：压不压都一样

        float extraHeight = attributeGaps * FaceUpAttributeExtraSpacing;
        float spacing = (available - faceDownHeight - extraHeight) / totalFaceUpGaps;

        return Mathf.Clamp(spacing, FaceDownSpacing, FaceUpSpacing);
    }

    /// <summary>保证间距数组够长（不够就扩容；列数变少时旧值会在下一次布局被重算）</summary>
    private void EnsureSpacingArray(int count)
    {
        if (_columnFaceUpSpacing.Length >= count) return;

        var old = _columnFaceUpSpacing;
        _columnFaceUpSpacing = new float[count];
        for (int i = 0; i < old.Length; i++) _columnFaceUpSpacing[i] = old[i];
    }

    /// <summary>
    /// 列可用高度（世界单位）：从列顶到「屏底 + 留白」，再扣掉最后一张牌露在列顶下方的部分。
    /// 牌 pivot 在中心，所以最后一张牌的中心贴在它的 y 上时，底边还要再往下半个牌高。
    /// </summary>
    private float GetAvailableColumnHeight()
    {
        float bottomLimit = GetColumnBottomY();
        return Mathf.Max(0f, _startPos.y - bottomLimit - CardHeight * 0.5f);
    }

    /// <summary>屏底（含留白）的世界 Y：正交相机按 orthographicSize，透视相机按牌所在平面的视锥高度</summary>
    private float GetColumnBottomY()
    {
        var cam = Camera.main;
        if (cam == null) return _startPos.y - 8f + BottomMargin;   // 兜底：按正交 size 8 估

        if (cam.orthographic)
        {
            return cam.transform.position.y - cam.orthographicSize + BottomMargin;
        }

        float distance = Mathf.Abs(_startPos.z - cam.transform.position.z);
        float halfHeight = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * distance;
        return cam.transform.position.y - halfHeight + BottomMargin;
    }

    /// <summary>
    /// 把某列里已有的牌整体过渡到最新布局位置（间距变了、或有牌插入时用）。
    /// 牌包 / 未创建的牌会自动跳过。
    /// </summary>
    private void MoveColumnCards(int columnIndex, List<CardData> column, int fromRow)
    {
        for (int row = Mathf.Max(0, fromRow); row < column.Count; row++)
        {
            if (!_viewDict.TryGetValue(column[row], out var view) || view == null) continue;

            view.SetSortingOrder(GetSortingOrder(columnIndex, row));
            AnimationHelper.MoveTo(view.transform, GetCardPosition(columnIndex, column, row),
                CardAnimationHelper.FlyDuration);
        }
    }

    /// <summary>
    /// 取一串牌（同列、从这张开始连续 count 张）从第一张顶边到最下面那张顶边的实际跨度。
    /// 抓牌时的投影拉伸要用这个值 —— 列被压缩后间距不再是常量，用常量算投影会偏。
    /// </summary>
    public float GetStackSpan(CardView anchorView, int cardCount)
    {
        if (anchorView == null || cardCount <= 1) return 0f;
        if (anchorView.columnIndex < 0) return 0f;

        var store = CardsStore.Instance;
        if (anchorView.columnIndex >= store.columns.Count) return 0f;

        var column = store.columns[anchorView.columnIndex];
        int startRow = column.IndexOf(anchorView.data);
        if (startRow < 0) return 0f;

        float faceUpSpacing = GetFaceUpSpacing(anchorView.columnIndex);
        int endRow = Mathf.Min(startRow + cardCount - 1, column.Count - 1);

        float span = 0f;
        for (int i = startRow; i < endRow; i++)
        {
            span += GetCardSpacing(column[i], faceUpSpacing);
        }

        return span;
    }

    /// <summary>计算渲染排序：同列内越靠上的牌排序值越大，渲染越靠前</summary>
    private static int GetSortingOrder(int columnIndex, int rowIndex)
    {
        return rowIndex * 100 + columnIndex;
    }
}
