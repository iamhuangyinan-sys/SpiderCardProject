using Framework.UI;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>固定货位只隐藏已售商品，余下遗物不会在购买后滑到鼠标下面。</summary>
public partial class ShopRelicModule : BaseModule, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private AudioClip acquireClip = null;
    private CardRightClick _preview;
    private Color _normalPrice;
    private ShopRelicGoods _goods;
    private int _index;
    private bool _hovered;

    protected override void OnBind()
    {
        _normalPrice = comps.txtPrice.color;
        comps.btnBuy.onClick.AddListener(Buy);
        _preview = comps.btnBuy.GetComponent<CardRightClick>();
        _preview.Callback = Preview;
    }

    protected override void OnUnBind()
    {
        if (comps.btnBuy) comps.btnBuy.onClick.RemoveListener(Buy);
        if (_preview) _preview.Callback = null;
    }

    public void Render(int index, ShopRelicGoods goods)
    {
        if (goods != _goods) HideTip();
        _index = index;
        _goods = goods;
        bool visible = !goods.sold && !RelicManager.Instance.Has(goods.id);
        comps.btnBuy.gameObject.SetActive(visible);
        if (!visible)
        {
            HideTip();
            return;
        }
        comps.imgIcon.sprite = comps.imgShadow.sprite = RelicResManager.Instance.GetIcon(goods.id);
        comps.txtPrice.text = goods.price.ToString();
        RefreshPrice();
    }

    public void RefreshPrice()
    {
        if (!isActiveAndEnabled || _goods == null || _goods.sold) return;
        comps.txtPrice.color = RunManager.Instance.IsEnough(_goods.price) ? _normalPrice : new Color(1f, .4f, .4f);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _hovered = true;
        RefreshTip();
    }

    public void RefreshTip()
    {
        if (!_hovered || !comps.btnBuy.isActiveAndEnabled || _goods == null) return;
        var config = RelicHelper.GetConfig(_goods.id);
        HoverTipHelper.Show(this, LanguageHelper.Get(config.Name), LanguageHelper.Get(config.Description),
            comps.imgIcon.rectTransform, E_TipDirection.Up);
    }

    public void OnPointerExit(PointerEventData eventData) => HideTip();
    private void OnDisable() => HideTip();

    private void HideTip()
    {
        _hovered = false;
        HoverTipHelper.Hide(this);
    }

    private void Preview()
    {
        if (_goods == null || _goods.sold) return;
        HideTip();
        ShowOneRelicPanel.ShowOne(_goods.id);
    }

    private void Buy()
    {
        if (_goods == null || _goods.sold || !comps.btnBuy.isActiveAndEnabled) return;
        if (!RunManager.Instance.IsEnough(_goods.price))
        {
            TipHelper.Show(LanguageHelper.Get("tip_shop_coin_not_enough"));
            return;
        }

        if (!ShopManager.Instance.TryBuyRelic(_index)) return;
        UISoundEffect.PlaySound(acquireClip);
        var panel = UIManager.Instance.GetPanel<RelicPanel>();
        if (panel) panel.ShowPurchase(_goods.id, comps.imgIcon);
    }
}
