using System.Collections.Generic;
using SpiderCard.Table;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 卡牌控制层 —— 处理卡牌的拖拽交互（挂在卡牌预制体上，与 CardView 同物体）
/// 拖起时由 CardRuleManager 判定合法牌串，松开时判定落点并移动或回弹
/// </summary>
public class CardController : MonoBehaviour
{
    /// <summary>当前正在拖拽的 Controller（全局互斥，同一时刻只拖一串）</summary>
    private static CardController _activeDrag;
    internal static bool Dragging => _activeDrag && _activeDrag._dragging;
    internal static Transform Target { get; private set; }
    internal static bool Accepts { get; private set; }
    private static readonly RaycastHit[] Hits = new RaycastHit[128];
    private static int _hitFrame = -1;
    private static CardView _top;
    private Vector3 _previousMouse;
    private float _tilt;
    private Vector3[] _releasePositions;

    private void OnApplicationFocus(bool focus)
    {
        if (!focus && _activeDrag == this) CancelDrag();
    }

    /// <summary>新抓的牌始终在上一串落牌或回弹的牌之上。</summary>
    private const int DragSortingOffset = 2 * CardAnimationHelper.FlySortingOffset;

    private CardView _view;
    private Camera _camera;

    private bool _dragging;
    private bool _usedFreeDrag;

    /// <summary>被拖的牌（锚点牌及其同列下方所有牌）</summary>
    private List<CardData> _draggedCards;

    /// <summary>拖拽开始时各牌的世界坐标</summary>
    private Vector3[] _dragStartPositions;

    /// <summary>拖拽开始时各牌的渲染排序</summary>
    private int[] _dragStartSortingOrders;

    /// <summary>按下点与锚点牌中心的偏移</summary>
    private Vector3 _dragOffset;

    /// <summary>是否从牌包拖出</summary>
    private bool _dragFromPocket;

    /// <summary>拖拽的牌所在牌包索引（从牌包拖出时有效）</summary>
    private int _dragPocketIndex;

    private void Awake()
    {
        _view = GetComponent<CardView>();
        _camera = Camera.main;
    }

    private void Update()
    {
        if (Mouse.current == null || _view == null || _camera == null)
        {
            if (_activeDrag == this) CancelDrag();
            return;
        }

        // 输入被锁（全屏面板遮挡 / 结算中 / 动画中）：正在拖的牌立即回弹，避免卡在半空
        if (!CardGameModule.Instance.CanCardInput)
        {
            if (_activeDrag == this) CancelDrag();
            return;
        }

        bool pressed = Mouse.current.leftButton.wasPressedThisFrame;
        bool released = Mouse.current.leftButton.wasReleasedThisFrame;

        // 右键：单牌详情（只看正面朝上的牌；拖拽中不响应）
        if (Mouse.current.rightButton.wasPressedThisFrame && _activeDrag == null && !_dragging
            && _view.data != null && _view.data.isFaceUp && IsTopmostHit())
        {
            ShowOneCardPanel.ShowOne(_view.data);
            return;
        }

        // 按下：无人拖拽，且本牌是鼠标命中的最上面的牌 → 开始拖拽
        if (pressed && _activeDrag == null && IsTopmostHit())
        {
            _activeDrag = this;
            StartDrag();
        }

        // 只有拖拽者自己处理拖拽与释放
        if (_activeDrag != this) return;

        if (released)
        {
            EndDrag();
            _activeDrag = null;
        }
        else if (_dragging)
        {
            UpdateDrag();
        }
    }

    /// <summary>鼠标是否点中本牌，且本牌是所有命中牌里渲染最靠前的</summary>
    private bool IsTopmostHit() => Topmost(_camera) == _view;

    internal static CardView Topmost(Camera camera)
    {
        if (!camera || Mouse.current == null) return null;
        if (_hitFrame == Time.frameCount) return _top;
        _hitFrame = Time.frameCount;
        _top = null;
        int order = int.MinValue;
        float hitY = 0;
        var ray = camera.ScreenPointToRay(Mouse.current.position.ReadValue());
        int count = Physics.RaycastNonAlloc(ray, Hits);
        for (int i = 0; i < count; i++)
        {
            var view = Hits[i].collider.GetComponentInParent<CardView>();
            if (!view || view.PeekPose.HasValue || view.CurrentSortingOrder <= order) continue;
            order = view.CurrentSortingOrder;
            _top = view;
            hitY = Hits[i].point.y;
        }
        if (_top && _top.columnIndex >= 0)
            _top = CardViewManager.Instance.ResolveStackHit(_top,hitY);
        return _top;
    }

    /// <summary>开始拖拽：牌包牌拖单张，列牌由 CardRuleManager 判定合法牌串</summary>
    private void StartDrag()
    {
        _dragFromPocket = false;
        _dragPocketIndex = -1;
        _usedFreeDrag = false;

        CardData blockedCard = null;

        int pocketIndex = CardRuleManager.Instance.FindPocketIndex(_view.data);
        if (pocketIndex >= 0)
        {
            _draggedCards = new List<CardData> { _view.data };
            _dragFromPocket = true;
            _dragPocketIndex = pocketIndex;
        }
        else
        {
            _draggedCards = CardRuleManager.Instance.GetDraggableCards(_view.data, out blockedCard, out _usedFreeDrag);
        }

        if (_draggedCards == null || _draggedCards.Count == 0)
        {
            CardSoundHelper.PlayCantMove();
            // 拖不起来：阻塞点牌短暂变灰提示
            if (blockedCard != null)
            {
                var blockedView = CardViewManager.Instance.GetView(blockedCard);
                if (blockedView != null) CardAnimationHelper.FlashBlocked(blockedView);
            }
            _dragging = false;
            return;
        }

        _releasePositions = new Vector3[_draggedCards.Count];
        _dragStartPositions = new Vector3[_draggedCards.Count];
        _dragStartSortingOrders = new int[_draggedCards.Count];
        for (int i = 0; i < _draggedCards.Count; i++)
        {
            var view = GetDragView(i);
            if (view == null) continue;

            view.IsHeld = true;
            view.ClearLanding();
            _dragStartPositions[i] = view.transform.position;

            // 记录原始排序，并临时抬到高层（避免拖拽时被其他牌遮挡）
            int order = view.CurrentSortingOrder;
            _dragStartSortingOrders[i] = order;
            view.SetSortingOrder(order + DragSortingOffset);
        }

        Vector3 mouseWorld = ScreenToWorldPlane(Mouse.current.position.ReadValue());
        _previousMouse = mouseWorld;
        _tilt = 0;
        _dragOffset = transform.position - mouseWorld;

        // 拖起编排：锚点牌发光+投影+影子偏移，其余牌只发光
        for (int i = 0; i < _draggedCards.Count; i++)
        {
            var view = GetDragView(i);
            if (view == null) continue;
            if (i == 0) CardAnimationHelper.LiftAnchor(view, _draggedCards.Count);
            else CardAnimationHelper.LiftCard(view);
        }

        // 拿起牌音效
        CardSoundHelper.PlayPick();

        _dragging = true;
    }

    /// <summary>拖拽中：按偏移更新所有被拖牌位置（保持彼此相对关系）</summary>
    private void UpdateDrag()
    {
        Vector3 mouseWorld = ScreenToWorldPlane(Mouse.current.position.ReadValue());
        float dt = Mathf.Max(.001f,Time.unscaledDeltaTime);
        float speed = (mouseWorld.x-_previousMouse.x)/dt;
        _previousMouse = mouseWorld;
        _tilt = CardSurfaceMotion.Tilt(_tilt,speed,dt);
        // 绕实际按下点转动整串，长串限制摆幅。
        float roll = _tilt / (1 + .08f*(_draggedCards.Count-1));
        var turn = Quaternion.AngleAxis(roll*Mathf.Rad2Deg,Vector3.forward);
        for (int i = 0; i < _draggedCards.Count; i++)
        {
            var view = GetDragView(i);
            if (!view) continue;
            view.Tilt = roll;
            var rel = _dragStartPositions[i] - _dragStartPositions[0];
            view.SetPosition(mouseWorld + turn*(_dragOffset+rel));
        }

        var table = CardViewManager.Instance;
        int pocket = table.GetPocketIndexAt(mouseWorld);
        int column = table.GetColumnIndexAt(mouseWorld);
        var rules = CardRuleManager.Instance;
        Target = null;
        Accepts = false;
        if (pocket >= 0)
        {
            if (_dragFromPocket && pocket == _dragPocketIndex) return;
            Accepts = _dragFromPocket ? rules.CanMoveBetweenPockets(_dragPocketIndex,pocket)
                : _draggedCards.Count == 1 && rules.CanMoveToPocket(_draggedCards[0],pocket);
            Target = table.DropTarget(pocket,-1);
        }
        else if (column >= 0 && (_dragFromPocket || column != _view.columnIndex))
        {
            // 包中手牌也是同一组单张数据，直接复用，避免悬停每帧创建 List。
            Accepts = rules.CanMove(_draggedCards,column,out _);
            if (Accepts) Target = table.DropTarget(-1,column);
        }
    }

    /// <summary>结束拖拽：判定落点（牌包/列），能移动则移动，否则回弹</summary>
    private void EndDrag()
    {
        // 没能拖起来（如点击了被压住的牌）：无需判定落点，也不播音效
        if (!_dragging) return;

        // 松开牌音效
        CardSoundHelper.PlayPlace();

        // 放下编排：隐藏发光投影 + 影子恢复（无论移动成功还是回弹）
        for (int i = 0; i < _draggedCards.Count; i++)
        {
            var view = GetDragView(i);
            if (!view) continue;
            // 抓起时保留露牌间距，换列重建视图后也要从松手时实际看到的位置落下。
            _releasePositions[i] = view.StackedPosition;
            CardAnimationHelper.DropCard(view);
        }

        Vector3 mouseWorld = ScreenToWorldPlane(Mouse.current.position.ReadValue());
        int targetColumn = CardViewManager.Instance.GetColumnIndexAt(mouseWorld);
        int targetPocket = CardViewManager.Instance.GetPocketIndexAt(mouseWorld);

        bool moved = false;

        if (_dragFromPocket)
        {
            // 从牌包拖出：优先落到别的牌包（空位 = 移过去 / 有牌 = 交换），其次落到列
            if (targetPocket == _dragPocketIndex)
            {
                // 拖回原牌包：什么都不做（牌包和列在屏幕上会重叠，落到下面那列会很莫名其妙）
            }
            else if (targetPocket >= 0 &&
                CardRuleManager.Instance.CanMoveBetweenPockets(_dragPocketIndex, targetPocket))
            {
                CardsManager.Instance.SwapPockets(_dragPocketIndex, targetPocket);
                moved = true;
            }
            else if (targetPocket < 0 && targetColumn >= 0)
            {
                moved = CardsManager.Instance.MoveFromPocket(_dragPocketIndex, targetColumn);
            }
        }
        else
        {
            // 从列拖出：优先牌包（仅单张），否则列
            if (targetPocket >= 0 && _draggedCards.Count == 1 &&
                CardRuleManager.Instance.CanMoveToPocket(_draggedCards[0], targetPocket))
            {
                CardsManager.Instance.MoveToPocket(_draggedCards[0], targetPocket);
                moved = true;
            }
            else if (targetPocket < 0 && targetColumn >= 0 &&
                     CardsManager.Instance.MoveCards(_draggedCards, targetColumn, _usedFreeDrag))
            {
                moved = true;
            }
            else if (targetPocket >= 0 && _draggedCards.Count == 1 &&
                     CardRuleManager.Instance.PoisonBlocksPocket(_draggedCards[0]))
            {
                // 落在牌包上但被规则拒了：把原因说出来
                TipHelper.Show(LanguageHelper.Get("tip_card_poison_no_pocket"));
            }
        }

        if (!moved)
        {
            // 立即恢复命中位置与排序，牌面由 TablePresentation 在回弹结束后降回原层。
            for (int i = 0; i < _draggedCards.Count; i++)
            {
                var view = GetDragView(i);
                if (view == null) continue;
                view.SetSortingOrder(_dragStartSortingOrders[i]);
                view.SetPosition(_dragStartPositions[i]);
            }
        }

        // 移牌可能更换视图。整串在拖动层下方按抓取顺序连续排列，直到一起落定。
        for (int i=0; i<_draggedCards.Count; i++)
        {
            var view = CardViewManager.Instance.FindOnTable(_draggedCards[i]);
            if (!view) continue;
            // 回弹也要用松手时间插值归位，只有移牌成功才触发落地特效。
            view.LandingTime = Time.unscaledTime;
            view.LandingOrder = DragSortingOffset - _draggedCards.Count + i;
            view.ShowLandingEffect = moved;
            view.LandingOffset = _releasePositions[i]-view.StackedPosition;
        }
        ResetDragState();
    }

    /// <summary>
    /// 取消拖拽（输入被锁时调用）：把被拖的牌放回原位并恢复层级，不做落点判定
    /// </summary>
    private void CancelDrag()
    {
        if (_activeDrag == this) _activeDrag = null;

        if (_dragging)
        {
            for (int i = 0; i < _draggedCards.Count; i++)
            {
                var view = GetDragView(i);
                if (view == null) continue;

                CardAnimationHelper.DropCard(view);
                view.SetSortingOrder(_dragStartSortingOrders[i]);
                view.SetPosition(_dragStartPositions[i]);
            }
        }

        ResetDragState();
    }

    /// <summary>清空拖拽状态（拖拽结束 / 取消共用）</summary>
    private void ResetDragState()
    {
        _dragging = false;
        _usedFreeDrag = false;
        Target = null;
        Accepts = false;
        _releasePositions = null;
        _draggedCards = null;
        _dragStartPositions = null;
        _dragStartSortingOrders = null;
        _dragFromPocket = false;
        _dragPocketIndex = -1;
    }

    /// <summary>获取被拖第 i 张牌的 View（牌包牌用自身，列牌从管理器查）</summary>
    private CardView GetDragView(int i)
    {
        if (_dragFromPocket && i == 0) return _view;
        return CardViewManager.Instance.GetView(_draggedCards[i]);
    }

    /// <summary>屏幕坐标 → 卡牌所在平面（z=0）的世界坐标</summary>
    private Vector3 ScreenToWorldPlane(Vector2 screenPos)
    {
        var ray = _camera.ScreenPointToRay(screenPos);
        var plane = new Plane(Vector3.forward, Vector3.zero);
        if (plane.Raycast(ray, out float dist))
        {
            return ray.GetPoint(dist);
        }
        return Vector3.zero;
    }
}
