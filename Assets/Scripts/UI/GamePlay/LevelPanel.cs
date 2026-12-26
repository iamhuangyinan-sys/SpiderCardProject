using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Framework;
using Framework.Event;
using Framework.Pool;
using Framework.UI;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 关卡选择面板 —— 生成关卡按钮网格（x=层，y=层内关），选关进入游戏
///
/// 两种模式（同一个面板实例，因为 UIManager 按预制体路径缓存）：
///   选关模式：可点关，朱圈指向最后通关的关
///   查看模式：关卡中打开地图，只读，朱圈指向当前关卡，多一个关闭按钮
///
/// 连线颜色表示走过的路线：
///   褐墨 = 还没走过，朱墨 = 已走过（由 LevelStore.chosenLevelIds 的相邻两项还原）
/// 选关时若这一步是配表里的连线，会先把那条线高亮、停留一小段再进入关卡。
///
/// 打开期间一律遮挡场景输入（实现 ISceneInputBlockPanel）：
/// 地图模式下牌桌还在显示，而牌桌走的是 Physics.Raycast 场景拾取，uGUI 遮罩挡不住。
/// </summary>
public partial class LevelPanel : NormalPanel, ISceneInputBlockPanel
{
    [SerializeField, Tooltip("显示地图面板时播放，留空静音")]
    private AudioClip openClip = null;
    [SerializeField, Tooltip("两侧纸卷向内收回")]
    private AudioClip closeClip;
    [SerializeField, Tooltip("确认可选关卡后，笔尖在纸面画圈")]
    private AudioClip markClip;

    [SerializeField] private MapScroll scroll;
    internal bool IsUnrolling => IsOpen && IsTransitioning;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    internal double LastMapBuildMs { get; private set; }
#endif

    /// <summary>关卡按钮模组预制体路径</summary>
    private const string ModulePrefabPath = "Prefab/UI/GamePlay/Module/LevelBtnModule";

    // 当前大关最多七列、三行。边缘留给纸卷、罗盘和页脚。
    private const float ColumnSpacing = 228f;
    private const float RowSpacing = 222f;
    private const float RouteInset = 84f;
    private const float RouteHeight = 40f;

    [SerializeField] private Material routeInk;

    /// <summary>未走过的连线颜色（褐墨）</summary>
    [SerializeField] private Color _lineIdleColor = new Color32(68, 40, 22, 211);

    /// <summary>已走过的连线颜色（朱墨）</summary>
    [SerializeField] private Color _lineClearedColor = new Color32(182, 38, 17, 255);

    /// <summary>连线高亮的渐变时长</summary>
    [SerializeField] private float _lineFadeDuration = 0.15f;

    /// <summary>选关后停留多久再进关卡（让玩家看清路线高亮）</summary>
    [SerializeField] private float _enterDelay = 0.27f;

    private readonly List<LevelBtnModule> _modules = new();

    /// <summary>关卡 id → 按钮局部坐标</summary>
    private readonly Dictionary<string, Vector2> _posMap = new();

    /// <summary>连线（按两端关卡 id 的有序对索引，同一对关卡只存一条）</summary>
    private readonly Dictionary<(string, string), Image> _lineImages = new();

    /// <summary>已生成的路径连线（销毁用）</summary>
    private readonly List<GameObject> _lines = new();

    /// <summary>是否正在「高亮 → 延迟进入」流程中（期间屏蔽点击）</summary>
    private bool _entering;

#if UNITY_EDITOR
    public bool IsEnteringLevel => _entering;
#endif

    /// <summary>延迟进入的协程句柄（面板关闭时要停掉）</summary>
    private Coroutine _enterRoutine;

    /// <summary>
    /// 点击后、真正进关前的「朱圈预览位置」：
    /// 停留期间朱圈先挪到目标关（此时存档还没写，数据还是旧值），玩家能看到自己从哪走到哪
    /// </summary>
    private string _previewPlayerId;

    /// <summary>查看模式（关卡中打开地图）：所有关卡按钮不可点，只显示当前位置</summary>
    private bool _viewOnly;
    private RunChapterData _builtChapter;

    /// <summary>当前是否处于查看模式（地图）</summary>
    public bool IsViewOnly => _viewOnly;
    public System.Action OnWinContinue;

    private bool CanContinueToWin => !_viewOnly && !CardsManager.Instance.IsPlaying
        && LevelManager.Instance.HasWonRun;

    protected override void OnOpen()
    {
        LevelStore.Instance.OnDataChanged += RefreshLevels;
        comps.btnCopySeed.onClick.AddListener(OnClickCopySeed);
        comps.btnContinue.onClick.AddListener(OnClickWinContinue);

        if (comps.btnClose != null)
        {
            comps.btnClose.onClick.AddListener(OnClickClose);
            comps.btnClose.gameObject.SetActive(false);   // 只有查看模式才显示
        }

        RefreshLevels();
    }

    /// <summary>重新显示时按最新存档刷新（通关后回选关 → 走过的线自动提亮）</summary>
    protected override void OnShow()
    {
        _previewPlayerId = null;   // 重新打开时以真实存档为准
        RefreshLevels();
    }

    protected override void OnHide() { }

    protected override void OnPanelOpened()
    {
        IsTransitioning = true;
        scroll.Play(true, openClip, () => IsTransitioning = false);
    }

    protected override bool OnPanelClosing()
    {
        foreach (var module in _modules)
        {
            if (module != null) module.HideTip();
        }

        IsTransitioning = true;
        scroll.Play(false, closeClip, CompleteHide);
        return true;
    }

    protected override void OnClose()
    {
        LevelStore.Instance.OnDataChanged -= RefreshLevels;
        comps.btnCopySeed.onClick.RemoveListener(OnClickCopySeed);
        comps.btnContinue.onClick.RemoveListener(OnClickWinContinue);
        OnWinContinue = null;

        if (comps.btnClose != null) comps.btnClose.onClick.RemoveListener(OnClickClose);

        // 延迟进入还没走完就关面板 → 停掉，避免面板已回收还去调 SelectLevel
        if (_enterRoutine != null)
        {
            MonoManager.Instance.StopCoroutine(_enterRoutine);
            _enterRoutine = null;
        }
        _entering = false;
        _previewPlayerId = null;

        ClearGeneratedMap();
    }

    private void OnClickCopySeed()
    {
        if (!IsOpen || IsTransitioning) return;
        int? seed = LevelManager.Instance.GetMapSeed();
        if (!seed.HasValue) return;
        GUIUtility.systemCopyBuffer = seed.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        TipHelper.Show(LanguageHelper.Get("tip_level_seed_copied"));
    }

    private void ClearGeneratedMap()
    {
        _builtChapter = null;
        foreach (var m in _modules)
        {
            if (m == null) continue;

            m.OnClickLevel = null;      // 模组会进对象池复用，回调必须清掉
            m.MapPanel = null;
            PoolManager.Instance.Despawn(m.gameObject);
        }
        _modules.Clear();

        ClearLines();
        _posMap.Clear();
    }

    /// <summary>生成所有关卡按钮</summary>
    private void BuildLevels()
    {
        var parent = comps.imgLevelBtns.transform;
        int minLayer = LevelManager.Instance.GetMinLayer();
        int maxLayer = LevelManager.Instance.GetMaxLayer();

        _posMap.Clear();

        for (int layer = minLayer; layer <= maxLayer; layer++)
        {
            if (!LevelStore.Instance.levelsByLayer.TryGetValue(layer, out var list)) continue;

            for (int i = 0; i < list.Count; i++)
            {
                var go = PoolManager.Instance.Spawn(ModulePrefabPath);
                if (go == null) continue;

                var module = go.GetComponent<LevelBtnModule>();
                if (module == null) continue;

                var pos = CalcPosition(layer, i, list.Count, minLayer, maxLayer);

                go.transform.SetParent(parent, false);
                go.transform.localPosition = pos;
                module.OnClickLevel = OnClickModule;   // 选关流程统一由面板处理
                module.MapPanel = this;
                module.Bind(list[i]);

                _modules.Add(module);
                _posMap[list[i].Id] = pos;
            }
        }
    }

    /// <summary>按配表 NextLevelId（分号分隔，可多值）在关卡之间画路径连线</summary>
    private void BuildLines()
    {
        var parent = comps.imgLevelBtns.transform;

        _lineImages.Clear();

        foreach (var cfg in LevelStore.Instance.allLevels.Values)
        {
            if (!_posMap.TryGetValue(cfg.Id, out var start)) continue;

            foreach (var nextId in LevelManager.Instance.GetNextIds(cfg.Id))
            {
                if (!_posMap.TryGetValue(nextId, out var end)) continue;

                var key = MakeEdgeKey(cfg.Id, nextId);
                if (_lineImages.ContainsKey(key)) continue;   // 同一对关卡只画一条

                float distance = Vector2.Distance(start, end);
                if (distance <= 2f * RouteInset) continue;
                var line = DrawLineHelper.Draw(parent, start, end, RouteHeight,
                    RouteInset / distance, _lineIdleColor);
                if (line == null) continue;
                line.material = routeInk;

                _lineImages[key] = line;
                _lines.Add(line.gameObject);
            }
        }
    }

    /// <summary>清掉所有路径连线</summary>
    private void ClearLines()
    {
        foreach (var go in _lines)
        {
            if (go != null) Destroy(go);
        }
        _lines.Clear();
        _lineImages.Clear();
    }

    /// <summary>两端关卡 id 的有序对（作字典 key，保证 A-B 与 B-A 是同一条线）</summary>
    private static (string, string) MakeEdgeKey(string a, string b) =>
        string.CompareOrdinal(a, b) <= 0 ? (a, b) : (b, a);

    /// <summary>网格坐标：x=层（左→右），y=层内关（按该层关卡数上下关于 y=0 对称）</summary>
    private static Vector2 CalcPosition(int layer, int index, int count, int minLayer, int maxLayer)
    {
        float x = (layer - (minLayer + maxLayer) / 2f) * ColumnSpacing;
        float y = LevelGenerationHelper.GetRowOffset(index, count) * RowSpacing;
        return new Vector2(x, y);
    }

    /// <summary>刷新所有按钮状态 + 连线颜色 + 「玩家在这里」朱圈</summary>
    private void RefreshLevels()
    {
        var chapter = LevelStore.Instance.CurrentChapterMap;
        if (!ReferenceEquals(_builtChapter, chapter))
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var timer = System.Diagnostics.Stopwatch.StartNew();
#endif
            ClearGeneratedMap();
            _previewPlayerId = null;
            _builtChapter = chapter;
            BuildLevels();
            BuildLines();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            LastMapBuildMs = timer.Elapsed.TotalMilliseconds;
#endif
        }

        foreach (var m in _modules)
        {
            if (m == null) continue;

            m.RefreshState();
        }

        RefreshPlayerArrow();
        RefreshLineColors();
        comps.btnContinue.gameObject.SetActive(CanContinueToWin);

        // 点击状态统一在这里落定：进关停留只挡点击，地图查看还要把其它可选关卡置灰
        ApplyModuleClickState();
    }

    private void OnClickWinContinue()
    {
        if (IsOpen && !IsTransitioning && CanContinueToWin) OnWinContinue?.Invoke();
    }

    /// <summary>
    /// 把「能不能点 / 要不要置灰」落定到所有关卡模组：
    ///   _entering：挡点击，外观保持不变（不然点击瞬间一片变灰）
    ///   _viewOnly：挡点击 + 可选但没走过的关卡置灰（地图是关卡进行中打开的，其它关卡本来就选不了）
    /// 每次都两边都设，不靠「只在屏蔽时调」—— 模组是池化复用的，状态可能还停在上一次的 true
    /// </summary>
    private void ApplyModuleClickState()
    {
        bool blocked = _viewOnly || _entering;
        bool greyOut = _viewOnly;

        foreach (var m in _modules)
        {
            if (m != null) m.SetClickBlocked(blocked, greyOut);
        }
    }

    /// <summary>
    /// 只刷新「玩家在这里」朱圈。
    /// 单独拆出来是因为选关前的预览只该动朱圈 —— 不能走 RefreshLineColors，
    /// 否则数据还是旧的，会把刚播出去的高亮渐变又按初始颜色盖回去
    /// </summary>
    private void RefreshPlayerArrow(bool drawMark = false)
    {
        string playerId = _previewPlayerId ?? LevelManager.Instance.GetPlayerLevelId();

        foreach (var m in _modules)
        {
            if (m != null) m.SetPlayerHere(m.LevelId == playerId, drawMark ? _enterDelay : 0f);
        }
    }

    /// <summary>按「走过的路线」刷新连线颜色：没走过 = 褐墨，走过 = 朱墨</summary>
    private void RefreshLineColors()
    {
        if (_lineImages.Count == 0) return;

        foreach (var pair in _lineImages)
        {
            var img = pair.Value;
            if (img == null) continue;

            Color target = LevelManager.Instance.HasTraversedEdge(pair.Key.Item1, pair.Key.Item2)
                ? _lineClearedColor
                : _lineIdleColor;

            // 已经是目标色就不动：避免打断点击时正在播的高亮渐变
            if (img.color != target) img.color = target;
        }
    }

    // ==================== 查看模式（关卡中打开地图） ====================

    /// <summary>
    /// 切换模式：true = 查看（只读、显示关闭按钮），false = 选关（可点）。
    /// 面板实例是全局唯一的，切成选关模式时必须复位，否则选关界面会点不动
    /// </summary>
    public void SetViewOnly(bool value)
    {
        _viewOnly = value;

        if (comps.btnClose != null) comps.btnClose.gameObject.SetActive(value);

        RefreshLevels();   // 顺带按当前模式重刷可点状态
    }

    /// <summary>关闭地图（面板生命周期交给 CardGameEntry 统一管）</summary>
    private void OnClickClose()
    {
        EventManager.Instance.Dispatch(E_EventEnum.OnMapClose);
    }

    // ==================== 选关 ====================

    /// <summary>按钮点击 → 朱圈挪过去 + 走过的线高亮 → 停留一小段 → 进入关卡</summary>
    private void OnClickModule(RunLevelData cfg)
    {
        if (!IsOpen || IsTransitioning || cfg == null || _entering || _viewOnly) return;
        if (!LevelStore.Instance.IsUnlocked(cfg.Id)) return;

        // 上一步是「最后完成的关卡」→「本次选的关卡」这条线，说明玩家正沿路线往前走
        string fromId = LevelStore.Instance.LastClearedLevelId;
        bool traversing = LevelManager.Instance.IsNextLevel(fromId, cfg.Id);

        _entering = true;
        UISoundEffect.PlaySound(markClip);

        if (traversing) HighlightLine(fromId, cfg.Id);

        // 朱圈先挪到目标关（存档要到 SelectLevel 才写，所以这里用预览值）
        _previewPlayerId = cfg.Id;
        RefreshPlayerArrow(drawMark: true);

        ApplyModuleClickState();      // 停留期间不许再点（下次 OnShow 会按解锁状态重设）
        _enterRoutine = MonoManager.Instance.StartCoroutine(EnterLevelRoutine(cfg.Id));
    }

    /// <summary>
    /// 把一条线高亮（纯显示）。
    /// 存档要到 SelectLevel 里才写，这里先手动亮给玩家看，配合下面的停留时间
    /// </summary>
    private void HighlightLine(string fromId, string toId)
    {
        if (!_lineImages.TryGetValue(MakeEdgeKey(fromId, toId), out var img) || img == null) return;

        img.DOKill();
        img.DOColor(_lineClearedColor, _lineFadeDuration).SetUpdate(true);
    }

    /// <summary>停留一小段时间让玩家看清「朱圈挪位 + 路线高亮」，再真正进入关卡</summary>
    private IEnumerator EnterLevelRoutine(string levelId)
    {
        if (_enterDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(_enterDelay);
        }

        _enterRoutine = null;

        LevelManager.Instance.SelectLevel(levelId);

        // 选关事件会在本帧打开同层的商店或加牌面板。等纸卷收完再露出新面板。
        if (!IsOpen && IsTransitioning) transform.SetAsLastSibling();

        // SelectLevel 内部会刷数据 → RefreshLevels，所以 _entering 要等它之后再清，
        // 免得地图收起的这段时间里按钮又变回可点
        _entering = false;

        // 没真的进关（比如非打牌关直接 return）→ 恢复点击，避免面板卡死
        if (IsOpen)
        {
            _previewPlayerId = null;
            RefreshLevels();
        }
    }
}
