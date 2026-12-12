using System;
using System.Collections.Generic;
using Framework.Audio;
using Framework.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// 纸牌展示模组 —— 牌面渲染 + 牌 id 记录 + 悬停提示
///
/// 用法：任何需要显示一张牌的地方塞这个模组即可
///   可点击的（商店格）：Bind(id) 后调 SetClickable(回调)
///   不可点击的（展示牌）：只调 Bind(id)，按钮组件会被关掉
///
/// 牌面结构和 3D 牌一致（规则也共用 CardFaceHelper，只是这边画到 uGUI Image 上）：
///   btn_Card          牌底（保持预制体里的图，代码不动它）
///   img_Img           图案
///   img_Suit / img_Rank             主花色 / 主点数
///   img_Suit1~3 / img_Rank1~4       多重花色 / 多重点数的图标槽位
///   img_Attribute1~5                牌属性（沉底等）的图标槽位
///   （图标排布由预制体里的 LayoutGroup 负责，代码只管填图和开关槽位）
/// </summary>
public partial class CardModule : BaseModule, IPointerEnterHandler, IPointerExitHandler
{
    /// <summary>沉底牌只染图案（黄色），花色点数不受影响</summary>
    private static readonly Color SunkColor = new Color(1f, 0.85f, 0.25f, 1f);

    /// <summary>属性图标行的槽位数（预制体 img_Attribute1~5；超出的属性不显示）</summary>
    private const int AttributeSlotCount = 5;

    /// <summary>有多重花色时图案的 y 偏移（给花色图标行让位）</summary>
    [SerializeField] private float imageOffsetYOnMultiSuit = -10f;

    /// <summary>有属性时图案的 y 偏移（给属性图标行让位；优先级高于多重花色）</summary>
    [SerializeField] private float imageOffsetYOnAttribute = -20f;

    /// <summary>悬停提示的首选方向（放不下会自动换方向）</summary>
    [SerializeField] private E_TipDirection tipDirection = E_TipDirection.Down;

    /// <summary>提示框额外让出的距离（Canvas 单位，默认 0；个别牌想再远一点就在预制体上调）</summary>
    [SerializeField] private float tipExtraGap = 0f;

    /// <summary>当前绑定的牌定义（IsValid = false 表示未绑定）</summary>
    public CardDef Def { get; private set; }

    /// <summary>悬停状态变化（true = 进入 / false = 离开）—— 宿主用来做整体缩放等表现</summary>
    public Action<bool> OnHoverChanged;

    /// <summary>详情面板中的展示牌也播放悬停音效。</summary>
    public bool PlayHoverSoundWhenNotClickable { get; set; }

    /// <summary>点击回调（null = 不响应点击）</summary>
    private Action _onClick;
    private CardRightClick _rightClick;

    /// <summary>当前是否处于悬停中（只在变化时广播，避免重复驱动缩放）</summary>
    private bool _hovering;

    /// <summary>图案节点的初始位置（只改 y，x / 其它保持预制体设置）</summary>
    private Vector2 _imgFaceBasePos;

    /// <summary>当前牌的属性（tip 与图标都用；Bind 时整体拷贝，外部改 List 不影响这里）</summary>
    private readonly List<E_CardAttributeEnum> _attributes = new();

    /// <summary>属性图标的临时列表（避免每次刷新都 new）</summary>
    private readonly List<Sprite> _attributeSprites = new();

    protected override void OnBind()
    {
        if (comps.btnCard != null) _rightClick = comps.btnCard.GetComponent<CardRightClick>();
        SetClickable(null);   // 默认不可点击，需要点击的宿主自己开启

        if (comps.imgImg != null)
        {
            _imgFaceBasePos = comps.imgImg.rectTransform.anchoredPosition;
        }
    }

    protected override void OnUnBind()
    {
        NotifyHover(false);
        HideTip();
        Clear();
    }

    // ==================== 对外 ====================

    /// <summary>绑定一张牌：记录牌定义 / 属性 + 刷新牌面</summary>
    /// <param name="def">牌定义（花色 / 点数 / 技能 / 自带属性）</param>
    /// <param name="attributes">额外的状态属性（null / 空 = 没有；会拷贝一份）</param>
    /// <param name="useInGameAttributes">按配表过滤局内隐藏的属性</param>
    /// <param name="face">场上牌面；未提供时按牌定义生成。</param>
    public void Bind(CardDef def, IReadOnlyList<E_CardAttributeEnum> attributes = null,
        bool useInGameAttributes = false, CardFace face = null)
    {
        Def = def;

        _attributes.Clear();
        AddAttributes(def.attributes, useInGameAttributes);
        AddAttributes(attributes, useInGameAttributes);

        RefreshFace(face);
    }

    /// <summary>清空显示与点击（item 回收时调）</summary>
    public void Clear()
    {
        Def = default;
        _attributes.Clear();
        SetClickable(null);
        RefreshFace();
    }

    /// <summary>设置牌面的左键和右键回调，传 null 关闭对应操作</summary>
    public void SetClickable(Action onClick, Action onRightClick = null)
    {
        _onClick = onClick;
        if (_rightClick != null)
        {
            _rightClick.Callback = onRightClick;
            _rightClick.enabled = onRightClick != null;
        }

        if (comps.btnCard == null) return;

        comps.btnCard.onClick.RemoveListener(OnClickCard);
        comps.btnCard.enabled = onClick != null;

        if (onClick != null)
        {
            comps.btnCard.onClick.AddListener(OnClickCard);
        }
    }

    /// <summary>收起提示（只有自己的提示才会被关）</summary>
    public void HideTip()
    {
        HoverTipHelper.Hide(this);
    }

    // ==================== 悬停 ====================

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!_hovering && Def.IsValid &&
            eventData is not ExtendedPointerEventData { pointerType: UIPointerType.Touch } &&
            !eventData.dragging && eventData.pointerDrag == null &&
            Mouse.current?.leftButton.isPressed != true &&
            (PlayHoverSoundWhenNotClickable ||
             (comps.btnCard != null && comps.btnCard.IsActive() && comps.btnCard.IsInteractable())))
        {
            SoundManager.Instance.Play(UISoundEffect.DefaultHover);
        }

        NotifyHover(true);
        ShowTip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        NotifyHover(false);
        HideTip();
    }

    /// <summary>被失活（列表回收 / 面板关闭）时收起提示，避免提示残留在屏幕上</summary>
    private void OnDisable()
    {
        NotifyHover(false);   // 失活时补一次“离开”，宿主正好把缩放收掉
        HideTip();
    }

    /// <summary>广播悬停状态（只在变化时发）</summary>
    private void NotifyHover(bool hovering)
    {
        if (_hovering == hovering) return;

        _hovering = hovering;
        OnHoverChanged?.Invoke(hovering);
    }

    private void ShowTip()
    {
        // 描述由牌的属性推导（可能多条；没有可说的属性时 helper 会直接收起）
        var tips = CardTipHelper.Build(Def, _attributes, out var relatedCardIds);

        // 对齐目标用「可见牌面」：模组根节点的 rect 不一定等于牌的实际大小
        var target = comps.btnCard != null && comps.btnCard.image != null
            ? comps.btnCard.image.rectTransform
            : (RectTransform)transform;

        HoverTipHelper.Show(this, tips, target, tipDirection, tipExtraGap, relatedCardIds);
    }

    // ==================== 内部 ====================

    /// <summary>
    /// 按当前牌定义 / 属性刷新牌面（没有牌时全部清空）。
    /// 内容和 3D 牌同一套计算（CardFaceHelper），只是画到 uGUI Image 上；
    /// 底板 btn_Card 保持预制体里的牌底，代码不碰
    /// </summary>
    private void RefreshFace(CardFace face = null)
    {
        face ??= Def.IsValid ? CardFaceHelper.Build(Def) : null;
        var rankColor = face?.RankColor ?? Color.white;

        SetImage(comps.imgImg, face?.Face);
        SetImage(comps.imgSuit, face?.MainSuit);
        SetImage(comps.imgRank, face?.MainRank, rankColor);

        SetSlots(face?.ExtraSuits, comps.imgSuit1, comps.imgSuit2, comps.imgSuit3);
        SetSlots(face?.ExtraRanks, rankColor,
            comps.imgRank1, comps.imgRank2, comps.imgRank3, comps.imgRank4);

        // 属性图标行（技能优先，槽位固定 5 个）
        CardFaceHelper.FillAttributeSprites(Def, _attributes, _attributeSprites,
            useInGameAttributes: false, maxIcons: AttributeSlotCount);
        SetSlots(_attributeSprites, comps.imgAttribute1, comps.imgAttribute2,
                 comps.imgAttribute3, comps.imgAttribute4, comps.imgAttribute5);

        // 图案下沉：有属性让出属性行，否则多重花色让出花色行
        SetFaceOffsetY(CalcFaceOffsetY(face));

        // 沉底：只染图案
        if (comps.imgImg != null)
        {
            comps.imgImg.color = HasAttribute(E_CardAttributeEnum.Sunk) ? SunkColor : Color.white;
        }
    }

    /// <summary>
    /// 图案下沉规则：有技能或属性图标 → 让出属性行；
    /// 否则有多重花色 → 让出花色行；都没有就不动
    /// </summary>
    private float CalcFaceOffsetY(CardFace face)
    {
        if (_attributeSprites.Count > 0) return imageOffsetYOnAttribute;
        if (face != null && face.HasMultiSuit) return imageOffsetYOnMultiSuit;

        return 0f;
    }

    /// <summary>当前牌有没有某个属性</summary>
    private bool HasAttribute(E_CardAttributeEnum attribute)
    {
        return _attributes.Contains(attribute);
    }

    /// <summary>追加属性（重复的不重复加）</summary>
    private void AddAttributes(IReadOnlyList<E_CardAttributeEnum> attributes, bool useInGameAttributes)
    {
        if (attributes == null) return;

        for (int i = 0; i < attributes.Count; i++)
        {
            var attribute = attributes[i];
            if (useInGameAttributes && !CardFaceHelper.IsAttributeVisibleInGame(attribute)) continue;

            if (!_attributes.Contains(attribute)) _attributes.Add(attribute);
        }
    }

    /// <summary>设图并按有无图开关节点（图标槽位在 LayoutGroup 里，必须用 SetActive 占/不占位）</summary>
    private static void SetImage(Image img, Sprite sprite, Color? color = null)
    {
        if (img == null) return;

        img.sprite = sprite;
        if (color.HasValue) img.color = color.Value;
        img.gameObject.SetActive(sprite != null);
    }

    /// <summary>给图标槽位依次填图，多出来的槽位关掉</summary>
    private static void SetSlots(IReadOnlyList<Sprite> sprites, params Image[] slots)
    {
        SetSlots(sprites, null, slots);
    }

    private static void SetSlots(IReadOnlyList<Sprite> sprites, Color? color, params Image[] slots)
    {
        int count = sprites?.Count ?? 0;

        for (int i = 0; i < slots.Length; i++)
        {
            SetImage(slots[i], i < count ? sprites[i] : null, color);
        }
    }

    /// <summary>只改图案节点的 y（基准位置在 OnBind 里从预制体上记下来）</summary>
    private void SetFaceOffsetY(float offset)
    {
        if (comps.imgImg == null) return;

        var rect = comps.imgImg.rectTransform;
        var pos = _imgFaceBasePos;
        pos.y += offset;

        if (rect.anchoredPosition != pos)
        {
            rect.anchoredPosition = pos;
        }
    }

    private void OnClickCard()
    {
        var onClick = _onClick;
        if (onClick == null) return;

        CardSoundHelper.PlayPlace();
        onClick.Invoke();
    }
}
