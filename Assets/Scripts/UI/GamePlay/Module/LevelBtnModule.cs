using System;
using System.Collections;
using System.Text;
using DG.Tweening;
using Framework.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 关卡选择按钮模组 —— 显示关卡版画、可选墨圈和位置标记，悬停时显示关卡名称和信息。
///
/// btn_Level 的 Feedback 负责交互缩放和呼吸；业务只设置是否需要提醒。
/// 提示单独接收指针进出，使不可点击的锁定/已走过关卡仍能查看信息。
/// </summary>
public partial class LevelBtnModule : BaseModule, IPointerEnterHandler, IPointerExitHandler
{
    /// <summary>提示框首选方向（放不下会自动换方向）</summary>
    [SerializeField] private E_TipDirection tipDirection = E_TipDirection.Up;
    [SerializeField, Min(0f), Tooltip("提示框额外间距，Canvas 单位")]
    private float tipExtraGap = 6f;

    /// <summary>
    /// 点击回调 —— 由 LevelPanel 赋值。
    /// 选关流程包含「点亮路线 + 停留一小段再进关」，统一交给面板处理
    /// </summary>
    public Action<RunLevelData> OnClickLevel;
    internal LevelPanel MapPanel { private get; set; }

    private RunLevelData _cfg;
    private Image _imgIcon;
    private Coroutine _pendingTip;
    private Tween _stroke;

    [SerializeField, Tooltip("未解锁或地图查看时的墨色；与是否可点击分开控制")]
    private Color lockedColor = new Color(0.78431374f, 0.78431374f, 0.78431374f, 0.5019608f);

    [SerializeField] private Color visitedColor = new Color32(165, 37, 17, 255);
    [SerializeField] private Material printInk;
    private Color _normalIconColor;

    /// <summary>进关停留期间屏蔽点击（只挡点击，外观仍按解锁 / 走过的状态）</summary>
    private bool _clickBlocked;
    private bool _available;

    /// <summary>屏蔽期间是否把「可选但没走过」的关卡一并置灰（地图查看模式用）</summary>
    private bool _greyOutWhenBlocked;

    private UIFeedbackController _feedback;

    protected override void OnBind()
    {
        comps.btnLevel.onClick.AddListener(OnClick);
        _imgIcon = comps.btnLevel.image;

        if (_imgIcon != null) _normalIconColor = _imgIcon.color;
        _feedback = comps.btnLevel.GetComponent<UIFeedbackController>();
    }

    protected override void OnUnBind()
    {
        if (comps.btnLevel) comps.btnLevel.onClick.RemoveListener(OnClick);

        OnClickLevel = null;      // 模组会进对象池复用，回调必须清掉

        _feedback?.ResetFeedback();
        HideTip();

        _feedback = null;
        _cfg = null;
        _imgIcon = null;
        MapPanel = null;
    }

    /// <summary>绑定关卡配置并刷新</summary>
    public void Bind(RunLevelData cfg)
    {
        _cfg = cfg;
        _feedback?.ResetFeedback();

        // 模组是池化复用的：上一次进关时留下的「屏蔽点击」不能带过来
        _clickBlocked = false;
        _greyOutWhenBlocked = false;

        HideTip();   // 复用时先收掉上一个关卡的提示

        RefreshIcon();
        RefreshState();
    }

    /// <summary>按关卡类型刷新图标。</summary>
    private void RefreshIcon()
    {
        var sprite = _cfg != null ? LevelResManager.Instance.GetIcon(_cfg.LevelType) : null;
        if (_imgIcon == null) return;
        _imgIcon.sprite = sprite;
        _imgIcon.material = sprite && LevelResManager.Instance.IsEngraving(_cfg.LevelType) ? printInk : null;
    }

    /// <summary>当前绑定的关卡 id（未绑定时为 null）</summary>
    public string LevelId => _cfg != null ? _cfg.Id : null;

    /// <summary>
    /// 屏蔽 / 恢复点击：进关停留、地图查看模式用。
    /// 只改「能不能点」，**不影响亮/灰**；
    /// greyOutWhenBlocked = true 时，被屏蔽期间「可选但没走过」的关卡也一并置灰
    /// （地图是关卡进行中打开的，其它可选关卡这时候本来就不能选，应该看起来是灰的）。
    /// </summary>
    /// <param name="blocked">是否屏蔽点击</param>
    /// <param name="greyOutWhenBlocked">屏蔽期间是否把可选关卡置灰</param>
    public void SetClickBlocked(bool blocked, bool greyOutWhenBlocked = false)
    {
        if (_clickBlocked == blocked && _greyOutWhenBlocked == greyOutWhenBlocked) return;

        _clickBlocked = blocked;
        _greyOutWhenBlocked = greyOutWhenBlocked;
        RefreshState();
    }

    /// <summary>
    /// 刷新显示：图标亮度和可点状态。
    /// 四种情况：
    ///   走过的关卡（chosenLevelIds 里）→ 永远亮（包括正在打的那一关）
    ///   可选的关卡（unlockedIds 里） → 亮 + 可点 + 呼吸；进关停留时不可点但保持亮
    ///   可选的关卡 + 地图查看中    → 置灰（这时不能选，也不呼吸）
    ///   未解锁                     → 灰
    /// </summary>
    public void RefreshState()
    {
        if (_cfg == null) return;

        bool clickable = LevelStore.Instance.IsUnlocked(_cfg.Id);
        bool visited = LevelStore.Instance.HasChosen(_cfg.Id);

        // 被屏蔽 + 要求置灰（地图查看）时，可选但没走过的关卡也当灰的
        bool dimmed = _clickBlocked && _greyOutWhenBlocked;
        _available = clickable && !dimmed && !visited;

        comps.btnLevel.interactable = clickable && !_clickBlocked;
        // 池化重绑会清空 Feedback；即使按钮的 interactable 没有变化，也同步有效禁用状态。
        _feedback?.SetInteractable(comps.btnLevel.IsInteractable());

        // 朱墨记录足迹，未走过且可以选择的节点另加一圈手绘标记。
        if (_imgIcon != null)
            _imgIcon.color = visited ? visitedColor : _available ? _normalIconColor : lockedColor;
        comps.imgShadow.enabled = _available && !comps.imgArrow.gameObject.activeSelf;

        // 只有真正可点的关卡才呼吸；进关停留期间停掉
        _feedback?.SetAttention(clickable && !_clickBlocked);
    }

    /// <summary>标注「玩家在这里」（具体定位由面板统一刷新）</summary>
    public void SetPlayerHere(bool value, float drawDuration = 0f)
    {
        _stroke?.Kill();
        _stroke = null;
        comps.imgArrow.gameObject.SetActive(value);
        // 只在玩家确认关卡时跟随笔声画圈。读档、查看和池化重绑直接显示成品。
        if (value && drawDuration > 0f)
        {
            comps.imgArrow.fillAmount = 0;
            _stroke = comps.imgArrow.DOFillAmount(1f, drawDuration).SetEase(Ease.InOutSine).SetUpdate(true);
        }
        else comps.imgArrow.fillAmount = 1f;
        comps.imgShadow.enabled = _available && !value;
    }

    private static string GetTypeName(int levelType)
    {
        var config = ConfigHelper.Get<LevelTypeConfig>(levelType.ToString());
        return LanguageHelper.Get(config?.Name);
    }

    // ==================== 悬停提示 ====================

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (MapPanel != null && MapPanel.IsUnrolling)
        {
            _pendingTip ??= StartCoroutine(ShowTipAfterUnroll());
            return;
        }

        ShowTip();
    }

    public void OnPointerExit(PointerEventData eventData) => HideTip();

    private void OnDisable()
    {
        _stroke?.Kill();
        _stroke = null;
        HideTip();
    }

    internal void HideTip()
    {
        if (_pendingTip != null)
        {
            StopCoroutine(_pendingTip);
            _pendingTip = null;
        }

        HoverTipHelper.Hide(this);
    }

    private IEnumerator ShowTipAfterUnroll()
    {
        while (MapPanel != null && MapPanel.IsUnrolling)
            yield return null;

        _pendingTip = null;
        ShowTip();
    }

    private void ShowTip()
    {
        if (_cfg == null || (MapPanel != null && !MapPanel.IsOpen)) return;

        // 对齐目标用「可见按钮」：模组根节点是 0 尺寸的容器，不能拿它当基准
        var target = comps.btnLevel != null && comps.btnLevel.image != null
            ? comps.btnLevel.image.rectTransform
            : (RectTransform)transform;

        var levelEvent = LevelTypeRules.UsesCombat(_cfg.LevelType) && _cfg.LevelEvent != 0
            ? ConfigHelper.Get<LevelEventConfig>(_cfg.LevelEvent.ToString())
            : null;
        string title = (E_LevelTypeEnum)_cfg.LevelType is E_LevelTypeEnum.Elite or E_LevelTypeEnum.Boss
            ? GetTypeName(_cfg.LevelType)
            : null;
        HoverTipHelper.Show(this, title, BuildTipContent(_cfg, levelEvent), target, tipDirection, tipExtraGap,
            levelEvent?.RelatedCard);
    }

    /// <summary>
    /// 提示正文 —— 文案全部走 LanguageConfig 表（Id 见 Config/Excel/LanguageConfig.xlsx）
    /// </summary>
    private static string BuildTipContent(RunLevelData cfg, LevelEventConfig levelEvent)
    {
        if (LevelTypeRules.UsesShop(cfg.LevelType) || LevelTypeRules.UsesAddCard(cfg.LevelType)
            || LevelTypeRules.IsRandomEvent(cfg.LevelType))
        {
            return GetTypeName(cfg.LevelType);
        }

        var sb = new StringBuilder();
        sb.Append(LanguageHelper.Get("ui_level_tip_columns", cfg.ColumnNum));
        sb.Append('\n').Append(LanguageHelper.Get("ui_level_tip_pockets", cfg.PocketNum));
        sb.Append('\n').Append(LanguageHelper.Get("ui_level_tip_target", cfg.NeedStraightNum));
        sb.Append('\n').Append(LanguageHelper.Get("ui_level_tip_initial_cards", string.Join(" / ", cfg.initialCards)));
        sb.Append('\n').Append(LanguageHelper.Get("ui_level_tip_reward", cfg.FinishReward));

        string evt = levelEvent != null ? LanguageHelper.Get(levelEvent.Description) : string.Empty;
        if (!string.IsNullOrEmpty(evt))
        {
            sb.Append('\n').Append(evt);
        }

        return sb.ToString();
    }

    private void OnClick()
    {
        if (_cfg == null) return;

        // 面板接管了选关流程；没有接管时（比如单独调试模组）退化成直接进入
        if (OnClickLevel != null) OnClickLevel.Invoke(_cfg);
        else LevelManager.Instance.SelectLevel(_cfg.Id);
    }
}
