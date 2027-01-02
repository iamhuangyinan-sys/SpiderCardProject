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

    private CardTableLayout _layout;
    private Vector3 _startPos => _layout.First;
    private Camera _camera;
    private SpiderCard.Table.TablePresentation _presentation;
    private bool _tableVisible;
    private PeekController _peek;
    internal bool PeekOwnsPointer => _peek != null && _peek.OwnsPointer;
    private readonly List<CardColumnLayout> _columns = new();
    private bool _printed;

    private float CardHeight => CardTableLayout.Height * _layout.Scale;
    internal CardTableLayout Layout => _layout;
    private const float BottomMargin = 0.5f;

    // ============ View 管理 ============

    /// <summary>CardData → CardView 反向索引</summary>
    private readonly Dictionary<CardData, CardView> _viewDict = new();

    /// <summary>空列垫底图（CardEmpty 的子物体，按列顺序）</summary>
    private readonly List<GameObject> _emptySlots = new();

    /// <summary>发牌堆剩余数量文本</summary>
    private TMP_Text _drawPileCountText;

    /// <summary>弃牌堆数量文本</summary>
    private TMP_Text _discardPileCountText;

    private DrawPileInfoController _drawPileInfo;
    private DiscardPileInfoController _discardPileInfo;

    /// <summary>牌包牌的渲染排序</summary>
    private const int PocketSortingOrder = 500;

    private GameObject _pocketSlot;
    private TMP_Text _pocketCountText;
    private readonly CardColumnLayout _pocketLayout = new();
    private readonly List<CardData> _pocketCards = new();
    internal int VisiblePocketCount { get; private set; }
    private float _pocketCountDue;
    internal float ColumnScale => _layout.Scale;

    /// <summary>牌桌场景物件（发牌堆 / 弃牌堆 / 空列垫底 / 空牌包槽 / 两个数量文本）：不玩牌时整体隐藏</summary>
    private readonly List<GameObject> _tableObjects = new();

    /// <summary>是否正在播放动画（动画期间锁定输入）</summary>
    public bool IsAnimating => _flights.Count > 0;

    /// <summary>发牌堆 Transform（发牌动画起点）</summary>
    private Transform _drawPileTrans;
    private BoxCollider _drawPileCollider;

    /// <summary>洗入动画的生成点（场景物体 CardSpawnPos，一般在屏幕中央）</summary>
    private Transform _cardSpawnTrans;

    /// <summary>弃牌堆 Transform（回收动画终点）</summary>
    private Transform _discardPileTrans;
    private HoverColliderBehaviour _discardPileHover;

    // 入堆数据在起飞前已经写入。牌背、角标和眼睛只显示已落地的部分。
    internal int VisibleDrawCount { get; private set; }
    internal int VisibleDiscardCount { get; private set; }
    private int _incomingDraw, _incomingDiscard;
    private enum Destination { Draw, Discard, Destroy }
    private readonly List<Tween> _flights = new();

    private const float CompletionSoundGap = .65f;
    private float _nextCompletionSoundTime;

    protected override void OnInit()
    {
        EventManager.Instance.AddListener(E_EventEnum.OnTableChanged, OnTableChanged);
        EventManager.Instance.AddListener<int>(E_EventEnum.OnColumnChanged, OnColumnChanged);
        EventManager.Instance.AddListener<int>(E_EventEnum.OnColumnAppend, OnColumnAppend);
        EventManager.Instance.AddListener<int>(E_EventEnum.OnColumnPrepend, OnColumnPrepend);
        EventManager.Instance.AddListener<CardData>(E_EventEnum.OnCardChanged, OnCardChanged);
        EventManager.Instance.AddListener<CardData>(E_EventEnum.OnCardFaceChanged, OnCardFaceChanged);
        EventManager.Instance.AddListener<CardData>(E_EventEnum.OnCardToDiscard, OnCardToDiscard);
        EventManager.Instance.AddListener(E_EventEnum.OnStraightRecycleStarted, OnStraightRecycleStarted);
        EventManager.Instance.AddListener(E_EventEnum.OnCardsCollected, CardSoundHelper.PlayLevelClear);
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
        FindPocket();
        FindDrawPile();
        FindDiscardPile();
        FindCardSpawnPos();
        _camera = Camera.main;
        _presentation = new SpiderCard.Table.TablePresentation(_camera, _drawPileTrans, _discardPileTrans, _emptySlots, _pocketSlot);
        _peek = new PeekController(_camera);
        Framework.MonoManager.Instance.OnLateUpdate += CheckLayout;
        Framework.MonoManager.Instance.OnLateUpdate += _peek.Tick;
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
        EventManager.Instance.RemoveListener(E_EventEnum.OnStraightRecycleStarted, OnStraightRecycleStarted);
        EventManager.Instance.RemoveListener(E_EventEnum.OnCardsCollected, CardSoundHelper.PlayLevelClear);
        EventManager.Instance.RemoveListener(E_EventEnum.OnShuffleBack, OnShuffleBack);
        EventManager.Instance.RemoveListener<CardData>(E_EventEnum.OnCardWashIn, OnCardWashIn);
        EventManager.Instance.RemoveListener<CardData>(E_EventEnum.OnCardShowAndAddToDiscard, OnCardShowAndAddToDiscard);
        EventManager.Instance.RemoveListener(E_EventEnum.OnDiscardToDrawPile, OnDiscardToDrawPile);
        EventManager.Instance.RemoveListener<CardData>(E_EventEnum.OnCardToDrawPile, OnCardToDrawPile);
        EventManager.Instance.RemoveListener<int>(E_EventEnum.OnDrawPileChanged, OnDrawPileChanged);
        EventManager.Instance.RemoveListener<int>(E_EventEnum.OnDiscardPileChanged, OnDiscardPileChanged);
        EventManager.Instance.RemoveListener<int>(E_EventEnum.OnPocketChanged, OnPocketChanged);

        var mono = Framework.MonoManager.InstanceOrNull;
        if (mono != null)
        {
            mono.OnLateUpdate -= CheckLayout;
            if (_peek != null) mono.OnLateUpdate -= _peek.Tick;
        }
        _peek?.Clear();
        _peek = null;
        _presentation?.Dispose();
        _presentation = null;
        if (_pocketCountText) Object.Destroy(_pocketCountText.gameObject);
        ClearAllViews();
        _emptySlots.Clear();
        _tableObjects.Clear();
    }

    // ============ 牌桌场景物件显隐 ============

    /// <summary>
    /// 牌桌场景物件显隐：打牌关开始时显示，结算收牌、选关界面挡上来后再隐藏
    /// （只控制牌桌装饰物，牌本身由对象池创建，不在这里管）
    /// </summary>
    public void SetTableVisible(bool visible)
    {
        _tableVisible = visible;
        if (!visible) _peek?.Clear();
        foreach (var go in _tableObjects)
        {
            if (go != null) go.SetActive(visible);
        }
    }

    // ============ 事件回调 ============

    private CardView RentCard()
    {
        var view = CardPoolManager.Instance.GetCard();
        if (view != null)
        {
            view.transform.localRotation = Quaternion.identity;
            view.transform.localScale = Vector3.one * _layout.Scale;
        }
        return view;
    }

    private void ApplyLayout()
    {
        var store = CardsStore.Instance;
        _printed = _presentation.UsesPrintedCards;
        _layout = new CardTableLayout(_camera,store.columns.Count,store.pockets.Count);
        PositionPile(Destination.Draw, VisibleDrawCount);
        PositionPile(Destination.Discard, VisibleDiscardCount);
        for (int i=0; i<_emptySlots.Count; i++)
            Place(_emptySlots[i].transform,_layout.First+Vector3.right*(_layout.Pitch*i),_layout.Scale);
        if (_pocketSlot)
        {
            _pocketSlot.SetActive(_layout.Pockets > 0);
            _pocketSlot.transform.position = _layout.PocketCenter;
            _pocketSlot.transform.localScale = new Vector3(_layout.SideScale,_layout.PocketHeight/CardTableLayout.Height,1);
        }
        if (_pocketCountText)
        {
            _pocketCountText.gameObject.SetActive(_layout.Pockets > 0);
            Place(_pocketCountText.transform,_layout.PocketCounter,_layout.SideScale);
        }
        static void Place(Transform node, Vector3 position, float scale)
        {
            if (!node) return;
            node.position = position;
            node.localScale = Vector3.one*scale;
        }
    }

    private void CheckLayout()
    {
        if (_pocketCountDue > 0 && Time.unscaledTime >= _pocketCountDue) DisplayPocketCount();
        if (!_camera || !_tableVisible || IsAnimating || CardController.Dragging ||
            (_printed == _presentation.UsesPrintedCards && _camera.pixelWidth == _layout.Viewport.x && _camera.pixelHeight == _layout.Viewport.y)) return;
        ApplyLayout();
        var columns = CardsStore.Instance.columns;
        for (int i=0; i<columns.Count; i++)
        {
            RefreshColumnSpacing(i,columns[i]);
            for (int j=0; j<columns[i].Count; j++)
            {
                var view = GetView(columns[i][j]);
                if (view)
                {
                    view.transform.localScale = Vector3.one*_layout.Scale;
                    view.SetStack(_columns[i],j);
                    view.SetPosition(GetCardPosition(i,j));
                }
            }
        }
        RefreshPocket(false);
    }

    /// <summary>整桌刷新，按相机和实际列数重建。</summary>
    private void OnTableChanged()
    {
        _nextCompletionSoundTime = 0;
        ClearAllViews();
        OnDrawPileChanged(CardsStore.Instance.drawPile.Count);
        OnDiscardPileChanged(CardsStore.Instance.discardPile.Count);
        ApplyLayout();
        RebuildAll();
    }

    /// <summary>局部刷新某列</summary>
    private void OnColumnChanged(int columnIndex)
    {
        RebuildColumn(columnIndex);
    }

    private void OnStraightRecycleStarted()
    {
        // 一次发牌可以同时完成多列。合并密集提示，最后一组也立即响。
        if (Time.unscaledTime < _nextCompletionSoundTime) return;
        _nextCompletionSoundTime = Time.unscaledTime + CompletionSoundGap;
        CardSoundHelper.PlayStraightComplete();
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
    /// 长列重新分配空间时，变化牌上方的间隔也可能改变。
    /// </summary>
    private void RefreshColumnAfterCardChanged(CardView view, CardData cardData)
    {
        if (view.columnIndex < 0) return;

        var store = CardsStore.Instance;
        if (view.columnIndex >= store.columns.Count) return;

        var column = store.columns[view.columnIndex];
        if (!column.Contains(cardData)) return;
        int firstMoved = RefreshColumnSpacing(view.columnIndex, column);
        MoveColumnCards(view.columnIndex, column, firstMoved);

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
            view = RentCard();
            if (view == null) return;
            view.ShowFace(cardData);
            view.transform.position = GetCardSpawnPosition();
        }

        // 让最先飞出的几张牌给接龙提示音留出空间。销毁牌不进入弃牌堆。
        var destination = DiscardDestination(cardData);
        if (destination == Destination.Discard)
            CardSoundHelper.PlayFly(Time.unscaledTime < _nextCompletionSoundTime ? .5f : 1f);

        FlyToPile(view, destination);
    }

    private static Destination DiscardDestination(CardData card) =>
        card.HasAttribute(E_CardAttributeEnum.Destroy) ? Destination.Destroy : Destination.Discard;

    /// <summary>洗入发牌堆：在 CardSpawnPos 生成一张正面牌，停留展示一下再飞到发牌堆，落地回收</summary>
    private void OnCardWashIn(CardData cardData)
    {
        ShowCardAndFlyToPile(cardData, Destination.Draw);
    }

    /// <summary>中央展示新牌，再飞入弃牌堆，复用洗入发牌堆的展示节奏。</summary>
    private void OnCardShowAndAddToDiscard(CardData cardData)
    {
        ShowCardAndFlyToPile(cardData, DiscardDestination(cardData));
    }

    private void ShowCardAndFlyToPile(CardData cardData, Destination destination)
    {
        var view = RentCard();
        if (view == null)
        {
            Debug.LogWarning("[洗入] 取牌失败：对象池返回 null");
            return;
        }

        // 用 CardData 而不是裸 id：临时牌也要把属性（毒 / 沉底）画出来
        view.ShowFace(cardData);

        FlyToPile(view, destination, showFirst: true);
    }

    /// <summary>发牌堆耗尽，弃牌分批洗回。</summary>
    private void OnShuffleBack()
    {
        PlayCardBackToDrawPile(shuffle: true);
    }

    /// <summary>结算时用一张牌背代表整堆，直接飞回发牌堆。</summary>
    private void OnDiscardToDrawPile()
    {
        PlayCardBackToDrawPile(shuffle: false);
    }

    /// <summary>结算收牌：单张牌本体收回发牌堆（场上列 / 牌包的牌）</summary>
    private void OnCardToDrawPile(CardData cardData)
    {
        if (!_viewDict.Remove(cardData, out var view) || !view) return;
        if (_pocketCards.Remove(cardData)) DisplayPocketCount();
        CardSoundHelper.PlayFly();
        FlyToPile(view, Destination.Draw);
    }

    // 正常落地自动 Kill，重建牌桌时也从这里统一解锁、归还临时牌。
    private void TrackFlight(Tween tween, System.Action finish)
    {
        _flights.Add(tween);
        tween.SetAutoKill(true).OnKill(() =>
        {
            if (!_flights.Remove(tween)) return;
            // 回池会按 Transform 再执行 DOKill，先解除当前动画的目标，防止重复移除。
            tween.target = null;
            finish();
        });
    }

    private void FlyToPile(CardView view, Destination destination, bool showFirst = false)
    {
        var target = destination switch
        {
            Destination.Draw => PilePosition(Destination.Draw, CardsStore.Instance.drawPile.Count),
            Destination.Discard => PilePosition(Destination.Discard, CardsStore.Instance.discardPile.Count),
            _ => PilePosition(Destination.Discard, VisibleDiscardCount)
        };
        var from = view.StackedPosition;
        view.SetStack();
        view.ClearLanding();
        var tween = showFirst
            ? CardAnimationHelper.WashInTo(view, GetCardSpawnPosition(), target, _layout.SideScale)
            : CardAnimationHelper.FlyTo(view, from, target, _layout.SideScale);

        if (destination == Destination.Draw) _incomingDraw++;
        if (destination == Destination.Discard) _incomingDiscard++;
        TrackFlight(tween, () =>
        {
            if (destination == Destination.Draw)
            {
                _incomingDraw--;
                OnDrawPileChanged(CardsStore.Instance.drawPile.Count);
            }
            if (destination == Destination.Discard)
            {
                _incomingDiscard--;
                OnDiscardPileChanged(CardsStore.Instance.discardPile.Count);
            }
            CardPoolManager.Instance.Recycle(view);
        });
    }

    /// <summary>牌背代表一批真实牌。起飞扣弃牌数，落地才加发牌数，整段只播一次声音。</summary>
    private void PlayCardBackToDrawPile(bool shuffle)
    {
        int total = CardsStore.Instance.discardPile.Count;
        if (total == 0) return;
        int count = shuffle ? CardAnimationHelper.ShuffleCardCount(total) : 1;
        var backs = new CardView[count];
        for (int i = 0; i < count; i++)
        {
            var view = RentCard();
            if (!view)
            {
                foreach (var back in backs) CardPoolManager.Instance.Recycle(back);
                return;
            }
            backs[i] = view;
            view.transform.localScale = Vector3.one * _layout.SideScale;
            view.SetSortingOrder(CardAnimationHelper.FlySortingOffset + i * 10);
            view.ShowBack();
            view.gameObject.SetActive(false);
        }

        int initial = VisibleDrawCount;
        var sequence = DOTween.Sequence();
        for (int i = 0; i < count; i++)
        {
            var view = backs[i];
            int moved = (i + 1) * total / count;
            // 每批从起飞前的堆顶出发，对齐本批落地后的堆顶。
            var from = PilePosition(Destination.Discard, total - i * total / count);
            var to = PilePosition(Destination.Draw, initial + moved);
            var flight = CardAnimationHelper.ShuffleTo(view, from, to, i, count);
            flight.OnStart(() =>
            {
                DisplayDiscard(total - moved);
                view.gameObject.SetActive(true);
            }).OnComplete(() =>
            {
                view.gameObject.SetActive(false);
                DisplayDraw(initial + moved);
            });
            sequence.Insert(i * CardAnimationHelper.ShuffleInterval, flight);
        }
        TrackFlight(sequence, () =>
        {
            foreach (var back in backs) CardPoolManager.Instance.Recycle(back);
        });
        if (shuffle) CardSoundHelper.PlayShuffle();
        else CardSoundHelper.PlayFly();
    }

    private void OnDrawPileChanged(int count) => DisplayDraw(Mathf.Max(0, count - _incomingDraw));

    private void OnDiscardPileChanged(int count) => DisplayDiscard(Mathf.Max(0, count - _incomingDiscard));

    private void DisplayDraw(int count)
    {
        VisibleDrawCount = count;
        PositionPile(Destination.Draw, count);
        RefreshPile(_drawPileCountText, _drawPileInfo, count);
    }

    private void DisplayDiscard(int count)
    {
        VisibleDiscardCount = count;
        PositionPile(Destination.Discard, count);
        RefreshPile(_discardPileCountText, _discardPileInfo, count);
    }

    // 查看节点包含原生眼睛、碰撞体和悬停逻辑。空堆保留底槽和数字。
    private static void RefreshPile(TMP_Text label, Component info, int count)
    {
        if (label) label.text = count.ToString();
        bool showEye = count > 0;
        if (info && info.gameObject.activeSelf != showEye)
            info.gameObject.SetActive(showEye);
    }

    private void OnPocketChanged(int _) => RefreshPocket(true);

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
                var view = RentCard();
                if (view == null) continue;

                view.Bind(cardData);
                view.columnIndex = col;
                view.SetPosition(GetCardPosition(col, row));
                view.SetSortingOrder(GetSortingOrder(col, row));
                _viewDict[cardData] = view;
            }

            RefreshDisplay(col);   // 全量重建也要过一遍解析（多重花色 / 多重点数的对齐）
        }

        RefreshEmptySlots();
        RefreshPocket(false);
    }

    /// <summary>在场景中查找发牌堆（挂 DrawPileController 的物体）</summary>
    private void FindDrawPile()
    {
        var controller = Object.FindAnyObjectByType<DrawPileController>();
        if (controller != null)
        {
            _drawPileTrans = controller.transform;
            _drawPileCollider = controller.GetComponent<BoxCollider>();
            _drawPileInfo = controller.GetComponentInChildren<DrawPileInfoController>(true);
            _tableObjects.Add(controller.gameObject);
        }
        else
        {
            Debug.LogWarning("[CardViewManager] 场景中未找到 DrawPileController，发牌动画将使用默认起点");
        }
    }

    private float PileRise(int count) => _printed ? CardTableLayout.PileRise(count) : 0;

    private Vector3 PilePosition(Destination pile, int count)
    {
        if (!(pile == Destination.Draw ? _drawPileTrans : _discardPileTrans)) return _startPos;
        var slot = pile == Destination.Draw ? _layout.Stock : _layout.Waste;
        return slot + Vector3.up * (PileRise(count) * _layout.SideScale);
    }

    private void PositionPile(Destination pile, int count)
    {
        var node = pile == Destination.Draw ? _drawPileTrans : _discardPileTrans;
        if (!node || _layout.SideScale <= 0) return;
        node.localScale = Vector3.one * _layout.SideScale;
        node.position = PilePosition(pile, count);
        // 眼睛和计数随顶牌移动，两种点击方式都要覆盖下方露出的纸边。
        float rise = PileRise(count);
        if (pile == Destination.Draw && _drawPileCollider)
        {
            _drawPileCollider.center = Vector3.down * (rise * .5f);
            _drawPileCollider.size = new Vector3(CardTableLayout.Width,CardTableLayout.Height+rise,_drawPileCollider.size.z);
        }
        if (pile == Destination.Discard && _discardPileHover)
            _discardPileHover.ExtraAreaBelow = rise * _layout.SideScale;
    }

    /// <summary>在场景中查找弃牌堆（回收动画终点）</summary>
    private void FindDiscardPile()
    {
        var go = GameObject.Find("DiscardPile");
        if (go != null)
        {
            _discardPileTrans = go.transform;
            _discardPileInfo = go.GetComponentInChildren<DiscardPileInfoController>(true);
            if (_discardPileInfo) _discardPileHover = _discardPileInfo.GetComponent<HoverColliderBehaviour>();
            _tableObjects.Add(go);
        }
        else
        {
            Debug.LogWarning("[CardViewManager] 场景中未找到 DiscardPile，回收动画将使用默认位置");
        }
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
    /// 列首、牌背下方及与容器无法连接的明牌沿用上一次的显示值。
    /// </summary>
    private void RefreshDisplay(int columnIndex)
    {
        var store = CardsStore.Instance;
        if (columnIndex < 0 || columnIndex >= store.columns.Count) return;

        var column = store.columns[columnIndex];

        for (int row = 0; row < column.Count; row++)
        {
            var card = column[row];

            var view = GetView(card);
            if (view) view.SetStack(_columns[columnIndex],row);

            // 牌背：看不到，也不参与对齐（它下面的牌不受它约束）
            if (!card.isFaceUp)
            {
                card.displaySuits = null;
                card.displayRanks = null;
                continue;
            }

            var above = row > 0 ? column[row - 1] : null;
            var (suits, ranks) = CardDisplayHelper.ResolveFaceUp(card, above);
            if (card.displaySuits != suits || card.displayRanks != ranks)
            {
                card.displaySuits = suits;
                card.displayRanks = ranks;
                view?.Refresh();
            }
        }
    }

    private void RebuildColumn(int columnIndex)
    {
        var store = CardsStore.Instance;
        if (columnIndex < 0 || columnIndex >= store.columns.Count) return;

        var column = store.columns[columnIndex];

        int firstMoved = RefreshColumnSpacing(columnIndex, column);

        // 只回收移出本列的牌。留下的牌要保留当前间距、悬停和未结束的落牌动画。
        var toRemove = new List<CardData>();
        foreach (var kv in _viewDict)
        {
            if (kv.Value == null || kv.Value.columnIndex != columnIndex) continue;

            // 入包保留同一张牌的视图和主花色，位置由牌包统一刷新。
            if (store.pockets.Contains(kv.Key) || column.Contains(kv.Key)) continue;

            CardPoolManager.Instance.Recycle(kv.Value);
            toRemove.Add(kv.Key);
        }
        foreach (var key in toRemove)
        {
            _viewDict.Remove(key);
        }

        // 先移动留在本列的牌。新移入的牌由松手时记录的抓取位置接入落牌动画。
        MoveColumnCards(columnIndex, column, firstMoved);
        for (int row = 0; row < column.Count; row++)
        {
            var cardData = column[row];
            // 包中拿出的牌沿用原视图，直接接上落列动画。
            var view = GetView(cardData);
            if (view && view.columnIndex >= 0) continue;
            if (!view)
            {
                view = RentCard();
                if (!view) continue;
                view.Bind(cardData);
                _viewDict[cardData] = view;
            }
            else
            {
                view.transform.localScale = Vector3.one*_layout.Scale;
                view.SetStack(_columns[columnIndex],row);
                view.Refresh();
            }
            view.columnIndex = columnIndex;
            view.SetPosition(GetCardPosition(columnIndex, row));
            view.SetSortingOrder(GetSortingOrder(columnIndex, row));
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
        int firstMoved = RefreshColumnSpacing(columnIndex, column);
        MoveColumnCards(columnIndex, column, firstMoved);

        var view = RentCard();
        if (view == null) return;

        view.Bind(cardData);
        view.columnIndex = columnIndex;

        // 发牌动画：从发牌堆飞到该列顶部，飞行期间锁定输入，落地恢复层级并解锁
        FlyFromDrawPile(view, columnIndex, row);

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

        var view = RentCard();
        if (view == null) return;

        view.Bind(cardData);
        view.columnIndex = columnIndex;

        // 沉底牌飞入堆底（数据为背面朝上，View 会自动刷成牌背）
        FlyFromDrawPile(view, columnIndex, 0);

        _viewDict[cardData] = view;
        RefreshDisplay(columnIndex);
    }

    private void FlyFromDrawPile(CardView view, int column, int row)
    {
        int order = GetSortingOrder(column, row);
        view.SetSortingOrder(order);
        view.transform.localScale = Vector3.one * _layout.SideScale;
        CardSoundHelper.PlayFly();
        var tween = CardAnimationHelper.FlyTo(view, PilePosition(Destination.Draw, VisibleDrawCount), GetCardPosition(column, row), _layout.Scale);
        TrackFlight(tween, () => view.SetSortingOrder(order));
    }

    /// <summary>回收所有 View 并清空索引</summary>
    private void ClearAllViews()
    {
        _peek?.Clear();
        for (int i = _flights.Count - 1; i >= 0; i--)
            _flights[i].Kill();
        foreach (var view in _viewDict.Values)
        {
            CardPoolManager.Instance.Recycle(view);
        }
        _viewDict.Clear();

        _pocketCards.Clear();
        _pocketCountDue = 0;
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

    private void FindPocket()
    {
        var root = GameObject.Find("PocketEmpty");
        if (!root || root.transform.childCount == 0)
        {
            Debug.LogWarning("[CardViewManager] 场景中未找到牌包底槽");
            return;
        }
        _tableObjects.Add(root);
        _pocketSlot = root.transform.GetChild(0).gameObject;
        for (int i=1; i<root.transform.childCount; i++)
            root.transform.GetChild(i).gameObject.SetActive(false);

        // 与上下牌堆复用同一字体和材质。文字不跟随底槽纵向拉伸。
        if (!_drawPileCountText) return;
        _pocketCountText = Object.Instantiate(_drawPileCountText,root.transform,false);
        _pocketCountText.name = "PocketCountText";
        _pocketCountText.fontSize = 3.5f;
        _pocketCountText.alignment = TextAlignmentOptions.Center;
        _pocketCountText.raycastTarget = false;
    }

    private void DisplayPocketCount()
    {
        _pocketCountDue = 0;
        VisiblePocketCount = _pocketCards.Count;
        if (!_pocketCountText) return;
        _pocketCountText.SetText("{0}/{1}",VisiblePocketCount,_layout.Pockets);
        _pocketCountText.color = _printed && VisiblePocketCount == _layout.Pockets
            ? new Color(.19f,.12f,.06f) : new Color(1,.9f,.69f);
    }

    private Vector3 PocketPosition(int row) =>
        _layout.PocketFirst + Vector3.down * (_pocketLayout.Offset(row)*.01f*_layout.PocketScale);

    // 整包共享一份可读高度、悬停让位和命中布局。只给新入包的牌重设位置。
    private void RefreshPocket(bool animate)
    {
        int oldCount = _pocketCards.Count;
        _pocketCards.Clear();
        foreach (var card in CardsStore.Instance.pockets)
            if (card != null) _pocketCards.Add(card);
        float available = _layout.PocketSpace / Mathf.Max(.00001f,.01f*_layout.PocketScale);
        _pocketLayout.Arrange(_pocketCards,available,_printed,pocket:true);
        for (int i=0; i<_pocketCards.Count; i++)
        {
            var card = _pocketCards[i];
            var view = GetView(card);
            bool retained = view && view.columnIndex < 0 && !CardController.IsDragAnchor(view);
            if (!view)
            {
                view = RentCard();
                if (!view) continue;
                view.Bind(card);
                _viewDict[card] = view;
            }
            else if (view.columnIndex >= 0 && card.HasPendingDye) view.Refresh();
            view.columnIndex = -1;
            view.transform.localScale = Vector3.one*_layout.PocketScale;
            view.SetSortingOrder(PocketSortingOrder + 100*i);
            view.SetStack(_pocketLayout,i);
            if (animate && retained && _printed) view.ReflowTo(PocketPosition(i));
            else
            {
                view.ResetStackShift();
                view.SetPosition(PocketPosition(i));
            }
        }
        int added = _pocketCards.Count - oldCount;
        if (animate && _printed && CardController.Dragging && added > 0)
            _pocketCountDue = Time.unscaledTime + CardView.PocketFlight + (added-1)*CardView.PocketStagger;
        else DisplayPocketCount();
    }

    internal bool InPocket(Vector3 point) => _layout.InPocket(point);
    internal Transform PocketTarget => _pocketSlot ? _pocketSlot.transform : null;

    internal CardView PocketHit(Vector3 point)
    {
        if (Mathf.Abs(point.x-_layout.PocketCenter.x) > CardTableLayout.Width*_layout.PocketScale*.5f) return null;
        int row = PocketCardAt(point.y);
        return row < 0 ? null : GetView(_pocketCards[row]);
    }

    // 拖出后原位仍保留，其他牌只用实际露出的部分接收换位。
    internal int PocketCardAt(float y)
    {
        float half = CardTableLayout.Height*_layout.PocketScale*.5f;
        for (int i=_pocketCards.Count-1; i>=0; i--)
        {
            var view = GetView(_pocketCards[i]);
            if (!view) continue;
            float center = PocketPosition(i).y - view.StackShift*_layout.PocketScale;
            if (Mathf.Abs(y-center) <= half) return i;
        }
        return -1;
    }

    internal Transform DropTarget(int pocket, int column)
    {
        if (pocket >= 0) return GetView(_pocketCards[pocket])?.transform;
        if (column < 0 || column >= _emptySlots.Count) return null;
        var cards = CardsStore.Instance.columns[column];
        var view = cards.Count == 0 ? null : GetView(cards[^1]);
        return view ? view.transform : _emptySlots[column].transform;
    }

    /// <summary>根据世界坐标判定落点列索引（越界返回 -1）</summary>
    public int GetColumnIndexAt(Vector3 worldPos)
    {
        // 牌列上缘以上是顶栏，拖到遗物或 Buff 上松手时回弹，不能误扣次数。
        if (worldPos.y > _startPos.y + CardHeight * .5f) return -1;
        int col = Mathf.RoundToInt((worldPos.x - _startPos.x) / _layout.Pitch);
        if (col < 0 || col >= CardsStore.Instance.columnCount) return -1;
        return col;
    }

    private float PaperUnit => _layout.Scale * .01f;

    // 碰撞体确定列，按上一帧的可见牌边判断。重排中的列尾下方可能还是空桌。
    internal CardView ResolveStackHit(CardView hit, float y)
    {
        var column = CardsStore.Instance.columns[hit.columnIndex];
        for (int i = column.Count-1; i >= 0; i--)
        {
            var view = GetView(column[i]);
            if (!view) continue;
            if (view.StackShift == 0)
            {
                if (view.CurrentSortingOrder <= hit.CurrentSortingOrder) return view;
                continue;
            }
            float center = view.StackedPosition.y;
            if (i == column.Count-1 && y < center - CardHeight*.5f) return null;
            if (y <= center + CardHeight*.5f) return view;
        }
        return hit;
    }

    private Vector3 GetCardPosition(int columnIndex, int rowIndex) =>
        _startPos + new Vector3(columnIndex * _layout.Pitch, -_columns[columnIndex].Offset(rowIndex)*PaperUnit, 0);

    /// <summary>返回第一个需要移动的旧行。末张露出整面，不参与分配。</summary>
    private int RefreshColumnSpacing(int columnIndex, List<CardData> column)
    {
        while (_columns.Count <= columnIndex) _columns.Add(new CardColumnLayout());
        float available = GetAvailableColumnHeight() / Mathf.Max(.00001f,PaperUnit);
        return _columns[columnIndex].Arrange(column,available,_printed);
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
            if (!_viewDict.TryGetValue(column[row], out var view) || !view || view.columnIndex != columnIndex) continue;

            view.SetSortingOrder(GetSortingOrder(columnIndex, row));
            var target = GetCardPosition(columnIndex, row);
            if (_printed) view.ReflowTo(target);
            else AnimationHelper.MoveTo(view.transform, target, CardAnimationHelper.FlyDuration);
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

        int endRow = Mathf.Min(startRow + cardCount - 1, column.Count - 1);
        var plan = _columns[anchorView.columnIndex];
        return (plan.Offset(endRow) - plan.Offset(startRow)) * PaperUnit;
    }

    /// <summary>计算渲染排序：同列内越靠上的牌排序值越大，渲染越靠前</summary>
    private static int GetSortingOrder(int columnIndex, int rowIndex)
    {
        return rowIndex * 100 + columnIndex;
    }
}
