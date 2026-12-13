using DG.Tweening;
using Framework.UI;
using UnityEngine;

/// <summary>
/// 商店商品格 —— 显示牌图与价格，点击购买；鼠标悬停整个格子放大
/// </summary>
public partial class ShopCardItem : BaseListItem
{
    [SerializeField, Tooltip("获得的牌开始飞向牌组时播放，留空静音")]
    private AudioClip acquireClip = null;

    /// <summary>买牌飞行时长</summary>
    private const float BuyFlyDuration = 0.4f;

    /// <summary>买牌飞行结束时的缩放比例</summary>
    private const float BuyFlyEndScale = 0.3f;

    private int _index = -1;
    private ShopGoods boundGoods;
    private CardDef _rewardCard;
    private System.Func<bool> purchase;
    private System.Action flyComplete;

    /// <summary>价格文字的原始颜色（预制体上的值，只记一次）</summary>
    private Color _coinDefaultColor;
    private bool _coinColorCaptured;

    /// <summary>打折时价格文字的颜色（在预制体上调）</summary>
    [SerializeField] private Color discountColor = new Color(0.35f, 0.95f, 0.45f);

    /// <summary>买不起时价格文字的颜色</summary>
    [SerializeField] private Color unaffordableColor = new Color(1f, 0.4f, 0.4f);

    /// <summary>点数列表达到这个数量时，打折角标要下移避让</summary>
    private const int DiscountShiftRankCount = 4;

    /// <summary>打折角标下移的距离（像素，正数 = 往下移）</summary>
    [SerializeField] private float discountShiftY = 30f;

    /// <summary>打折角标的初始位置（预制体上的值，只记一次）</summary>
    private Vector2 _discountBasePos;
    private bool _discountPosCaptured;

    private UIFeedbackController _feedback;
    private bool _flying;

    public override void OnActivate()
    {
        if (_feedback == null) _feedback = GetComponent<UIFeedbackController>();
        _feedback?.ResetFeedback();
        _flying = false;

        if (!_coinColorCaptured)
        {
            _coinDefaultColor = comps.txtCoin.color;
            _coinColorCaptured = true;
        }

        if (!_discountPosCaptured)
        {
            _discountBasePos = comps.imgDiscount.rectTransform.anchoredPosition;
            _discountPosCaptured = true;
        }

        comps.modCard.OnHoverChanged = OnCardHover;
    }

    public override void OnRecycle()
    {
        comps.modCard.OnHoverChanged = null;
        _feedback?.ResetFeedback();
        _flying = false;
        comps.modCard.Clear();
        comps.imgDiscount.gameObject.SetActive(false);
        comps.txtCoin.color = _coinDefaultColor;
        _index = -1;
        boundGoods = null;
        _rewardCard = default;
        purchase = null;
        flyComplete = null;
    }

    /// <summary>牌面悬停变化 → 整个格子缩放（连价格一起）</summary>
    private void OnCardHover(bool hovering)
    {
        if (!_flying) _feedback?.SetHovered(hovering);
    }

    /// <summary>绑定商品并刷新显示（已售出的商品不进列表，这里不用管）</summary>
    public void Bind(int index, ShopGoods goods, System.Func<bool> onPurchase = null, System.Action onFlyComplete = null)
    {
        _index = index;
        boundGoods = goods;
        _rewardCard = default;
        purchase = onPurchase;
        flyComplete = onFlyComplete;
        if (comps.imgPrice != null) comps.imgPrice.gameObject.SetActive(true);

        if (goods == null)
        {
            comps.modCard.Clear();
            comps.txtCoin.text = string.Empty;
            comps.imgDiscount.gameObject.SetActive(false);
            return;
        }

        comps.modCard.Bind(goods.def);
        comps.modCard.SetClickable(OnClickCard, PreviewCard);
        RefreshPrice();
    }

    public void BindReward(CardDef card, System.Func<bool> onClaim, System.Action onFlyComplete)
    {
        boundGoods = null;
        _rewardCard = card;
        purchase = onClaim;
        flyComplete = onFlyComplete;
        if (comps.imgPrice != null) comps.imgPrice.gameObject.SetActive(false);
        comps.imgDiscount.gameObject.SetActive(false);
        comps.modCard.Bind(card);
        comps.modCard.SetClickable(OnClickCard, PreviewCard);
    }

    /// <summary>
    /// 刷新价格区：实际售价 + 折扣图标 + 颜色（买不起 = 红；买得起且打折 = 绿；否则原色）。
    /// 只改显示，不动牌面 —— 金币变化时可以反复调
    /// </summary>
    public void RefreshPrice()
    {
        var goods = boundGoods;
        if (goods == null) return;

        int price = goods.FinalPrice;

        comps.txtCoin.text = price.ToString();
        comps.imgDiscount.gameObject.SetActive(goods.discount);
        ApplyDiscountPos(goods);

        if (!RunManager.Instance.IsEnough(price)) comps.txtCoin.color = unaffordableColor;
        else comps.txtCoin.color = goods.discount ? discountColor : _coinDefaultColor;
    }

    /// <summary>
    /// 打折角标位置：点数列表长（≥4 个）时会和角标重叠，角标往下让一截；否则回原位
    /// </summary>
    private void ApplyDiscountPos(ShopGoods goods)
    {
        if (!_discountPosCaptured) return;

        bool needShift = goods.discount
            && goods.def.ranks != null
            && goods.def.ranks.Count >= DiscountShiftRankCount;

        comps.imgDiscount.rectTransform.anchoredPosition =
            needShift ? _discountBasePos + new Vector2(0f, -discountShiftY) : _discountBasePos;
    }

    private void PreviewCard()
    {
        var card = boundGoods?.def ?? _rewardCard;
        if (!card.IsValid || boundGoods?.sold == true || _flying || UIManager.Instance.IsOpen<ShowOneCardPanel>()) return;

        comps.modCard.HideTip();
        ShowOneCardPanel.ShowOne(card);
    }

    private void OnClickCard()
    {
        if (_flying) return;
        var goods = boundGoods;
        if (goods == null)
        {
            if (_rewardCard.IsValid && purchase?.Invoke() == true) PlayBuyFly();
            return;
        }
        if (goods.sold) return;

        // 买不起：不静默失败，弹提示（和删牌一致）
        if (!RunManager.Instance.IsEnough(goods.FinalPrice))
        {
            TipHelper.Show(LanguageHelper.Get("tip_shop_coin_not_enough"));
            return;
        }

        if (!(purchase != null ? purchase() : ShopManager.Instance.TryBuy(_index))) return;

        PlayBuyFly();
    }

    /// <summary>
    /// 买到手：藏掉价格，本体一边缩小一边飞向顶栏的牌组按钮，飞完销毁。
    /// 列表不重建 —— 只把这一格从列表里摘掉，其它格子位置不动；
    /// 这格留空，下次打开商店（列表重排）时已售出的商品就不会再出现了。
    /// </summary>
    private void PlayBuyFly()
    {
        _flying = true;
        _feedback?.ResetFeedback();
        comps.modCard.HideTip();

        // 飞行期间停止悬停反馈，并由 FlyAndVanish 的 CanvasGroup 阻挡后续点击。
        // 万一漏进来一次，TryBuy 也会因为 goods.sold 直接返回 false。
        // 价格整块一起藏（img_Price 下面挂着金币底图和数字），打折角标也一起藏，只让牌面飞
        if (comps.imgPrice != null) comps.imgPrice.gameObject.SetActive(false);
        comps.imgDiscount.gameObject.SetActive(false);

        // 先从列表摘掉自己：否则滚动 / 刷新时这一格会被当成空闲格子回收，飞行被打断
        GetComponentInParent<ScrollList>()?.ReleaseItem(this);

        // 落点：顶栏牌组按钮（拿不到就原地消失）
        var anchor = UIManager.Instance.GetPanel<MainTopPanel>()?.CardBuildAnchor;
        if (anchor == null)
        {
            Destroy(gameObject);
            flyComplete?.Invoke();
            return;
        }

        // 挂到画布根节点：列表视口的遮罩会把飞出去的牌裁掉
        var canvas = GetComponentInParent<Canvas>();
        var tween = AnimationHelper.FlyAndVanish(RectTransform, anchor.position,
            canvas != null ? canvas.rootCanvas.transform : null, BuyFlyDuration, BuyFlyEndScale);

        if (tween == null)
        {
            Destroy(gameObject);
            flyComplete?.Invoke();
            return;
        }

        tween.SetLink(gameObject).OnStart(() => UISoundEffect.PlaySound(acquireClip));
        tween.OnComplete(() =>
        {
            Destroy(gameObject);
            flyComplete?.Invoke();
        });
    }
}
