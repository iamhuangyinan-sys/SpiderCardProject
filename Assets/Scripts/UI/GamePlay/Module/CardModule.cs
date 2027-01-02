using System;
using System.Collections.Generic;
using Framework.UI;
using SpiderCard.Table;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Attr = E_CardAttributeEnum;

/// <summary>
/// 纸牌展示模组 —— 牌面渲染 + 牌 id 记录 + 悬停提示
///
/// 用法：任何需要显示一张牌的地方塞这个模组即可
///   可点击的（商店格）：Bind(id) 后调 SetClickable(回调)
///   不可点击的（展示牌）：只调 Bind(id)，按钮组件会被关掉
///
/// 正常展示复用牌桌印刷，保留 btn_Card 作为点击与提示的命中区域。
/// 未覆盖的牌定义、关闭牌桌印刷时沿用原精灵布局：
///   btn_Card          牌底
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

    [SerializeField, Tooltip("点击牌面时播放，留空静音")]
    private AudioClip clickClip = null;

    /// <summary>当前绑定的牌定义（IsValid = false 表示未绑定）</summary>
    public CardDef Def { get; private set; }

    /// <summary>悬停状态变化（true = 进入 / false = 离开）—— 宿主用来做整体缩放等表现</summary>
    public Action<bool> OnHoverChanged;

    /// <summary>点击回调（null = 不响应点击）</summary>
    private Action _onClick;
    private CardRightClick _rightClick;

    /// <summary>当前是否处于悬停中（只在变化时广播，避免重复驱动缩放）</summary>
    private bool _hovering;

    /// <summary>图案节点的初始位置（只改 y，x / 其它保持预制体设置）</summary>
    private Vector2 _imgFaceBasePos;
    private Vector3 _rankBaseScale;

    /// <summary>当前牌的属性（tip 与图标都用；Bind 时整体拷贝，外部改 List 不影响这里）</summary>
    private readonly List<E_CardAttributeEnum> _attributes = new();

    /// <summary>属性图标的临时列表（避免每次刷新都 new）</summary>
    private readonly List<Sprite> _attributeSprites = new();

    private static TablePainter _painter;
    private static int _activePrints;
    private static bool _unavailable;
    private readonly List<Attr> _printedAttributes = new();
    private CardFace _displayFace;
    private Color _paperColor;
    private RawImage _print;
    private Image _noDelete;
    private CardPrintTile _paper;
    private bool _animateEdges;
    private float _nextEdgeFrame;
    private IReadOnlyList<int> _printedSuits, _printedRanks;

    // 交互展示牌可复用当前印刷层和牌面顺序，无需在拖动时重新绑定数据。
    internal RawImage PrintedFace => _paper.Texture && _print && _print.enabled ? _print : null;

    internal void RelightPrint(Vector2 viewport, float lift)
    {
        _painter.DrawLive(_paper.BeginPrint(),viewport,Def,_printedSuits,_printedRanks,_printedAttributes,lift);
        _paper.EndPrint();
    }

    // 与牌桌使用同一套时间和粒子。只重绘带火星或毒泡的可见牌，复用已分配的纹理。
    private void LateUpdate()
    {
        if (!_paper.Texture) return;
        bool animate = _animateEdges && Time.unscaledTime >= _nextEdgeFrame;
        if ((!animate && !_paper.NeedsRefresh) || _print.canvasRenderer.cull) return;
        RelightPrint(new Vector2(.5f,.5f), _hovering ? 1f : 0f);
        _nextEdgeFrame = Time.unscaledTime + 1f / 30f;
    }

    protected override void OnBind()
    {
        if (comps.imgRank) _rankBaseScale = comps.imgRank.rectTransform.localScale;
        if (comps.btnCard != null)
        {
            _rightClick = comps.btnCard.GetComponent<CardRightClick>();
            if (comps.btnCard.image != null) _paperColor = comps.btnCard.image.color;
        }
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
        _displayFace = face;

        _attributes.Clear();
        AddAttributes(def.attributes, useInGameAttributes);
        AddAttributes(attributes, useInGameAttributes);

        RefreshFace(face);
    }

    /// <summary>清空显示与点击（item 回收时调）</summary>
    public void Clear()
    {
        Def = default;
        _displayFace = null;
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
        ReleasePrint();
        NotifyHover(false);   // 失活时补一次“离开”，宿主正好把缩放收掉
        HideTip();
    }

    private void OnEnable()
    {
        // 从单牌详情返回时，来源列表可能只被隐藏过，没有重新 Bind。
        if (Def.IsValid) RefreshFace(_displayFace);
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
        var suits = _printedSuits ?? _displayFace?.DisplaySuits ?? Def.suits;
        var ink = PrintedFace ? TablePainter.SuitInk(suits.Count > 0 ? suits[0] : -1).gamma
            : CardFaceHelper.GetRankColor(suits);
        var tips = CardTipHelper.Build(Def, _attributes, out var relatedCardIds, ink);

        // 对齐目标用「可见牌面」：模组根节点的 rect 不一定等于牌的实际大小
        var target = comps.btnCard != null && comps.btnCard.image != null
            ? comps.btnCard.image.rectTransform
            : (RectTransform)transform;

        HoverTipHelper.Show(this, tips, target, tipDirection, tipExtraGap, relatedCardIds);
    }

    // ==================== 内部 ====================

    /// <summary>
    /// 按当前牌定义 / 属性刷新牌面（没有牌时全部清空）。
    /// 印刷成功时清空原图层，避免池中复用不同类型的牌时旧角标残留。
    /// </summary>
    private void RefreshFace(CardFace face = null)
    {
        bool printed = TryPrint(face);
        if (!printed) ReleasePrint();
        face = printed ? null : face ?? (Def.IsValid ? CardFaceHelper.Build(Def) : null);
        var rankColor = face?.RankColor ?? Color.white;

        SetImage(comps.imgImg, face?.Face);
        SetImage(comps.imgSuit, face?.MainSuit, face?.SuitColor ?? Color.white);
        SetImage(comps.imgRank, face?.MainRank, rankColor);
        if (comps.imgRank) comps.imgRank.rectTransform.localScale = _rankBaseScale * (face?.RankScale ?? 1f);

        SetSlots(face?.ExtraSuits, face?.ExtraSuitColor ?? Color.white, comps.imgSuit1, comps.imgSuit2, comps.imgSuit3);
        SetSlots(face?.ExtraRanks, rankColor,
            comps.imgRank1, comps.imgRank2, comps.imgRank3, comps.imgRank4);

        // 属性图标行（技能优先，槽位固定 5 个）
        if (printed) _attributeSprites.Clear();
        else CardFaceHelper.FillAttributeSprites(Def, _attributes, _attributeSprites,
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

    private bool TryPrint(CardFace face)
    {
        if (!Def.IsValid || !isActiveAndEnabled || !TablePresentation.Enabled || _unavailable ||
            !comps.btnCard || !comps.btnCard.image) return false;

        var suits = face?.DisplaySuits ?? Def.suits;
        var ranks = face?.DisplayRanks ?? Def.ranks;
        if (!TablePainter.CanPrint(Def,suits,ranks)) return false;
        _printedAttributes.Clear();
        foreach (var attr in _attributes)
        {
            // 不可删除只在局外显示，单独用左下角的彩色图标。
            if (attr != Attr.CannotDelete) _printedAttributes.Add(attr);
        }

        if (!_print)
        {
            var node = new GameObject("CardPrint",typeof(RectTransform),typeof(RawImage));
            _print = node.GetComponent<RawImage>();
            _print.raycastTarget = false;
            var rect = _print.rectTransform;
            rect.SetParent(comps.btnCard.transform,false);
            rect.sizeDelta = rect.anchoredPosition = Vector2.zero;
        }

        // 只为粒子展开纹理的透明外沿。显示范围和 UV 同步扩展，牌面、点击区和列表遮罩不变。
        _animateEdges = HasAttribute(Attr.Destroy) || HasAttribute(Attr.Poison);
        float extent = _animateEdges ? TablePainter.Extent : 1f;
        float width = CardTableLayout.Width / CardTableLayout.Height * 1.3f;
        var half = new Vector2(width,1f) * (.5f * extent);
        _print.rectTransform.anchorMin = Vector2.one * .5f - half;
        _print.rectTransform.anchorMax = Vector2.one * .5f + half;
        float uvSize = extent / TablePainter.Extent;
        float inset = (1f - uvSize) * .5f;

        try
        {
            if (!_paper.Texture)
            {
                _paper.Acquire(GetComponentInParent<ShowOneCardPanel>(), GetComponentInParent<BeginPanel>());
                _activePrints++;
            }
            _painter ??= new TablePainter { Sheet = 1 };
            _painter.PreparePips(suits,ranks);
            _printedSuits = suits;
            _printedRanks = ranks;
            RelightPrint(new Vector2(.5f,.5f),0);
            _nextEdgeFrame = Time.unscaledTime + 1f / 30f;
        }
        catch (Exception e)
        {
            _unavailable = true;
            Debug.LogWarning($"[CardModule] {e.Message}",this);
            return false;
        }

        comps.btnCard.image.color = Color.clear;
        _print.uvRect = _paper.Crop(inset);
        _print.texture = _paper.Texture;
        _print.enabled = true;
        bool noDelete = HasAttribute(Attr.CannotDelete);
        if (noDelete && !_noDelete)
        {
            var icon = new GameObject("CannotDelete",typeof(RectTransform),typeof(Image));
            _noDelete = icon.GetComponent<Image>();
            _noDelete.raycastTarget = false;
            var rect = _noDelete.rectTransform;
            rect.SetParent(_print.transform,false);
            rect.anchoredPosition = new Vector2(13,14);
            rect.sizeDelta = new Vector2(16,16);
        }
        if (_noDelete)
        {
            var corner = _noDelete.rectTransform;
            corner.anchorMin = corner.anchorMax = Vector2.one * (.5f - .5f / extent);
            _noDelete.sprite = noDelete ? CardResManager.Instance.GetAttributeSprite((int)Attr.CannotDelete) : null;
            _noDelete.enabled = _noDelete.sprite != null;
        }
        return true;
    }

    private void ReleasePrint()
    {
        _animateEdges = false;
        if (_print)
        {
            _print.enabled = false;
            _print.texture = null;
            if (_noDelete) _noDelete.enabled = false;
            if (comps.btnCard && comps.btnCard.image) comps.btnCard.image.color = _paperColor;
        }
        _printedSuits = _printedRanks = null;
        if (!_paper.Texture) return;
        _paper.Release();
        if (--_activePrints == 0)
        {
            _painter?.Dispose();
            _painter = null;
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

        UISoundEffect.PlaySound(clickClip);
        onClick.Invoke();
    }
}
