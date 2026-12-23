using System.Collections;
using System.Collections.Generic;
using Framework;
using Framework.Audio;
using Framework.Event;
using Framework.UI;
using UnityEngine;

/// <summary>
/// 纸牌游戏场景入口 —— 挂载在 CardGameScene 场景的 GameObject 上
/// 场景加载完成后初始化纸牌游戏系统，并管理选关/打牌的 UI 流程
/// </summary>
public class CardGameEntry : MonoBehaviour
{
    /// <summary>卡牌场景是否已就绪（场景中存在 CardGameEntry 且已初始化）</summary>
    public static bool IsInCardScene { get; private set; }

    /// <summary>主菜单传入的新游戏意图，在进入场景时消费一次。</summary>
    public static bool RequestNewRun { get; set; }

    private BeginBuildPanel _beginBuildPanel;
    private LevelPanel _levelPanel;
    private MainTopPanel _mainTopPanel;
    private BuffPanel _buffPanel;
    private RelicPanel _relicPanel;
    private ShopPanel _shopPanel;
    private AddCardPanel _addCardPanel;
    private LittleShopPanel littleShopPanel;
    private AddSuitPanel _addSuitPanel;
    private WinPanel _winPanel;
    private SceneController _sceneController;
    private bool _normalBgmRequested;

    /// <summary>「等选关面板挡住牌桌后再隐藏牌桌物件」的协程句柄（开新局时取消）</summary>
    private Coroutine _hideTableRoutine;

    private void Start()
    {
        _sceneController = SceneController.Instance;
        _sceneController.OnBeforeLoad += StopNormalBgm;
        CardGameModule.Instance.Init();
        IsInCardScene = true;

        // 进场景先隐藏牌桌场景物件（发牌堆 / 弃牌堆 / 空列垫底等），选关打牌时再显示
        // 时间点比黑屏遮罩淡出早，所以看不到闪烁
        CardViewManager.Instance.SetTableVisible(false);

        EventManager.Instance.AddListener(E_EventEnum.OnLevelStart, OnLevelStart);
        EventManager.Instance.AddListener(E_EventEnum.OnCardsCollected, OnLevelEnd);
        EventManager.Instance.AddListener(E_EventEnum.OnShopOpen, OnShopOpen);
        EventManager.Instance.AddListener(E_EventEnum.OnShopClosed, OnShopClosed);
        EventManager.Instance.AddListener(E_EventEnum.OnLittleShopOpen, ShowLittleShop);
        EventManager.Instance.AddListener(E_EventEnum.OnAddCardOpen, OnAddCardOpen);
        EventManager.Instance.AddListener(E_EventEnum.OnAddCardClosed, OnAddCardClosed);
        EventManager.Instance.AddListener(E_EventEnum.OnMapOpen, OnMapOpen);
        EventManager.Instance.AddListener(E_EventEnum.OnMapClose, OnMapClose);

        bool newRun = RequestNewRun;
        RequestNewRun = false;
        if (!newRun && CardGameModule.Instance.LoadRun())
        {
            _mainTopPanel = UIManager.Instance.Show<MainTopPanel>();
            var currentId = LevelStore.Instance.selectedLevelId;
            if (LevelManager.Instance.IsWaitingForMainSuit) ShowAddSuit();
            else if (LittleShopManager.Instance.IsPending) ShowLittleShop();
            else if (string.IsNullOrEmpty(currentId)) ShowLevelSelect();
            else LevelManager.Instance.SelectLevel(currentId);
        }
        else
        {
            _beginBuildPanel = UIManager.Instance.Show<BeginBuildPanel>();
            if (_beginBuildPanel != null)
            {
                _beginBuildPanel.OnConfirm = OnConfirmBeginBuild;
                PlayNormalBgm();
            }
            _mainTopPanel = UIManager.Instance.Show<MainTopPanel>();
            SetMapButtonVisible(false);
        }

        // 内容就绪：告知场景控制器可以淡出黑屏遮罩
        _sceneController.NotifySceneReady();

        // 编辑器和测试包：控制台入口（面板会被切场景的 DestroyAll 清掉，每个场景入口重新显示）
#if UNITY_EDITOR || SPIDERCARD_TEST_BUILD
        ConsoleEntryPanel.ShowEntry();
#endif
    }

    private bool OnConfirmBeginBuild(string id, string difficultyId, IReadOnlyList<CardDef> deck,
        BeginBuildPanel.PreparedMap prepared, string source, double waitMs)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        var timer = System.Diagnostics.Stopwatch.StartNew();
#endif
        if (!RunManager.Instance.StartNewRun(id, difficultyId, deck, preparedMap: prepared.Map)) return false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        double initializeMs = timer.Elapsed.TotalMilliseconds;
        timer.Restart();
#endif
        CardGameModule.Instance.SaveRun();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        double saveMs = timer.Elapsed.TotalMilliseconds;
#endif
        // Hide 才会播放 NormalPanel 的退出动画；切场景时再 Close 释放资源。
        if (_beginBuildPanel != null) UIManager.Instance.Hide(_beginBuildPanel);
        _mainTopPanel = UIManager.Instance.Show<MainTopPanel>();
        ShowLevelSelect();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log($"[RunStartup] seed={prepared.Map.seed} difficulty={difficultyId} version={prepared.Map.generatorVersion}"
            + $" source={source} map={prepared.GenerationMs:F1}ms attempts={string.Join("/", prepared.ChapterAttempts)}"
            + $" wait={waitMs:F1}ms init={initializeMs:F1}ms save={saveMs:F1}ms mapUI={_levelPanel?.LastMapBuildMs ?? 0:F1}ms");
#endif
        return true;
    }

    /// <summary>选关开局：关选关面板（顶部 UI 保持显示），显示牌桌场景物件</summary>
    private void OnLevelStart()
    {
        StopNormalBgm();
        if (_levelPanel != null) UIManager.Instance.Hide(_levelPanel);
        _mainTopPanel = UIManager.Instance.Show<MainTopPanel>();
        SetMapButtonVisible(true);   // 关卡中：可以开地图看路线

        // 上一局残留的「延迟隐藏」（玩家在选关面板飞入途中又开了新局）
        if (_hideTableRoutine != null)
        {
            MonoManager.Instance.StopCoroutine(_hideTableRoutine);
            _hideTableRoutine = null;
        }

        CardViewManager.Instance.SetTableVisible(true);
        _buffPanel = UIManager.Instance.Show<BuffPanel>();
        ShowRelicPanel();
    }

    /// <summary>收牌结束（关卡结束）：弹选关面板，等它飞入挡住牌桌后再隐藏牌桌物件</summary>
    private void OnLevelEnd()
    {
        if (_buffPanel != null) UIManager.Instance.Hide(_buffPanel);
        if (LevelManager.Instance.IsWaitingForMainSuit) ShowAddSuit();
        else if (LittleShopManager.Instance.IsPending) ShowLittleShop();
        else ShowLevelSelect();
        _hideTableRoutine = MonoManager.Instance.StartCoroutine(HideTableRoutine());
    }

    private void ShowAddSuit()
    {
        if (_levelPanel != null) UIManager.Instance.Hide(_levelPanel);
        SetMapButtonVisible(false);
        _addSuitPanel = UIManager.Instance.Show<AddSuitPanel>(panel =>
        {
            panel.OnChoose = TryAddMainSuit;
            panel.OnFinished = () =>
            {
                UIManager.Instance.Hide(panel);
                ShowLevelSelect();
            };
        });
        ShowRelicPanel();
    }

    private bool TryAddMainSuit(E_CardSuitEnum suit)
    {
        if (!LevelManager.Instance.TryAdvanceChapterWithSuit(suit)) return false;

        CardGameModule.Instance.SaveRun();
        EventManager.Instance.Dispatch(E_EventEnum.OnMainSuitsChanged);
        return true;
    }

    /// <summary>显示小商店，保留只读地图入口。</summary>
    private void ShowLittleShop()
    {
        StopNormalBgm();
        if (_levelPanel != null) UIManager.Instance.Hide(_levelPanel);
        SetMapButtonVisible(true);
        littleShopPanel = UIManager.Instance.Show<LittleShopPanel>();
        littleShopPanel.OnFinished = () =>
        {
            UIManager.Instance.Hide(littleShopPanel);
            ShowLevelSelect();
        };
        ShowRelicPanel();
    }

    private IEnumerator HideTableRoutine()
    {
        yield return new WaitForSeconds(AnimationHelper.PanelFlyInDuration);

        _hideTableRoutine = null;
        CardViewManager.Instance.SetTableVisible(false);
    }

    /// <summary>选中商店关：关选关面板，开商店面板（顶部 UI 保留）</summary>
    private void OnShopOpen()
    {
        StopNormalBgm();
        if (_levelPanel != null) UIManager.Instance.Hide(_levelPanel);

        SetMapButtonVisible(true);   // 商店也算「关卡中」，也能开地图看路线
        _shopPanel = UIManager.Instance.Show<ShopPanel>();
        ShowRelicPanel();
    }

    /// <summary>商店结束：关商店面板，回选关</summary>
    private void OnShopClosed()
    {
        if (_shopPanel != null) UIManager.Instance.Hide(_shopPanel);
        ShowLevelSelect();
    }

    private void OnAddCardOpen()
    {
        StopNormalBgm();
        if (_levelPanel != null) UIManager.Instance.Hide(_levelPanel);
        SetMapButtonVisible(true);
        _addCardPanel = UIManager.Instance.Show<AddCardPanel>();
        ShowRelicPanel();
    }

    private void OnAddCardClosed()
    {
        if (_addCardPanel != null) UIManager.Instance.Hide(_addCardPanel);
        ShowLevelSelect();
    }

    // ==================== 选关界面 / 地图 ====================

    /// <summary>显示选关面板（可点关）；顺手把地图按钮藏掉 —— 选关界面本身就是地图</summary>
    private void ShowLevelSelect()
    {
        _levelPanel = UIManager.Instance.Show<LevelPanel>(panel => panel.OnWinContinue = ShowWinPanel);
        if (_levelPanel == null) return;

        _levelPanel.SetViewOnly(false);
        PlayNormalBgm();
        SetMapButtonVisible(false);
        ShowRelicPanel();
    }

    private void ShowWinPanel()
    {
        if (_levelPanel == null || !_levelPanel.IsOpen || SceneController.Instance.IsLoading) return;

        UIManager.Instance.Close(_levelPanel, () =>
        {
            _levelPanel = null;
            if (!IsInCardScene || SceneController.Instance.IsLoading) return;

            _winPanel = UIManager.Instance.Show<WinPanel>(panel => panel.OnReturn = ReturnAfterWin);
            if (_winPanel == null) ShowLevelSelect();
            else StopNormalBgm();
        });
    }

    private void ReturnAfterWin()
    {
        if (SceneController.Instance.IsLoading || !LevelManager.Instance.HasWonRun
            || !CardGameModule.Instance.TryDiscardRun()) return;

        UIManager.Instance.Close(_winPanel, () =>
        {
            _winPanel = null;
            SceneController.Instance.LoadScene("BeginPanelScene");
        });
    }

    /// <summary>关卡中打开地图：只读查看，箭头标出当前所在关卡</summary>
    private void OnMapOpen()
    {
        // 选关界面正开着（它本身就是地图）→ 忽略，否则会把它切成只读、关掉后玩家没法选关
        if (_levelPanel != null && _levelPanel.IsOpen && !_levelPanel.IsViewOnly) return;

        _levelPanel = UIManager.Instance.Show<LevelPanel>();
        if (_levelPanel == null) return;

        _levelPanel.SetViewOnly(true);
        ShowRelicPanel();
        SetMapButtonVisible(true);   // 保持可见，再点一次就是关闭
    }

    /// <summary>关闭地图（只关「查看模式」，避免误把选关界面关掉）</summary>
    private void OnMapClose()
    {
        if (_levelPanel != null && _levelPanel.IsViewOnly) UIManager.Instance.Hide(_levelPanel);
    }

    private void SetMapButtonVisible(bool visible)
    {
        if (_mainTopPanel != null) _mainTopPanel.SetMapButtonVisible(visible);
    }

    private void PlayNormalBgm()
    {
        if (_normalBgmRequested) return;

        _normalBgmRequested = true;
        //BgmManager.Instance.Play("NormalBGM");
    }

    private void StopNormalBgm()
    {
        if (!_normalBgmRequested) return;

        _normalBgmRequested = false;
        BgmManager.Instance.Stop();
    }

    private void ShowRelicPanel()
    {
        if (!RunManager.Instance.HasStarted) return;

        _relicPanel = UIManager.Instance.Show<RelicPanel>();
        // 遗物栏位于顶栏下方，需要排在当前地图、牌桌或商店面板前面。
        if (_relicPanel != null) _relicPanel.transform.SetAsLastSibling();
    }

    private void OnDestroy()
    {
        IsInCardScene = false;
        if (_sceneController != null)
            _sceneController.OnBeforeLoad -= StopNormalBgm;

        // 关场景时如果「延迟隐藏牌桌」还没跑完，先掐掉（避免它在模块 Dispose 之后再去访问管理器）
        if (_hideTableRoutine != null)
        {
            MonoManager.Instance.StopCoroutine(_hideTableRoutine);
            _hideTableRoutine = null;
        }

        EventManager.Instance.RemoveListener(E_EventEnum.OnLevelStart, OnLevelStart);
        EventManager.Instance.RemoveListener(E_EventEnum.OnCardsCollected, OnLevelEnd);
        EventManager.Instance.RemoveListener(E_EventEnum.OnShopOpen, OnShopOpen);
        EventManager.Instance.RemoveListener(E_EventEnum.OnShopClosed, OnShopClosed);
        EventManager.Instance.RemoveListener(E_EventEnum.OnLittleShopOpen, ShowLittleShop);
        EventManager.Instance.RemoveListener(E_EventEnum.OnAddCardOpen, OnAddCardOpen);
        EventManager.Instance.RemoveListener(E_EventEnum.OnAddCardClosed, OnAddCardClosed);
        EventManager.Instance.RemoveListener(E_EventEnum.OnMapOpen, OnMapOpen);
        EventManager.Instance.RemoveListener(E_EventEnum.OnMapClose, OnMapClose);

        // 关闭本场景自己的面板：必须走 Close 而不是只 Hide，
        // 否则下个场景再进时 Show 只走 OnShow（不重建列表），
        // 而 OnClose 里的解绑事件 / 回收列表项也永远跑不到。
        // 此刻画面已经在黑幕下，看不到关闭过程。
        if (_beginBuildPanel != null) UIManager.Instance.Close(_beginBuildPanel);
        if (_levelPanel != null) UIManager.Instance.Close(_levelPanel);
        if (_mainTopPanel != null) UIManager.Instance.Close(_mainTopPanel);
        if (_buffPanel != null) UIManager.Instance.Close(_buffPanel);
        if (_relicPanel != null) UIManager.Instance.Close(_relicPanel);
        if (_shopPanel != null) UIManager.Instance.Close(_shopPanel);
        if (_addCardPanel != null) UIManager.Instance.Close(_addCardPanel);
        if (littleShopPanel != null) UIManager.Instance.Close(littleShopPanel);
        if (_addSuitPanel != null) UIManager.Instance.Close(_addSuitPanel);
        if (_winPanel != null) UIManager.Instance.Close(_winPanel);

        CardGameModule.Instance.Dispose();
    }
}
