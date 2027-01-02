using System.Collections.Generic;
using Framework.Event;
using Framework.UI;
using UnityEngine;

/// <summary>
/// 商店面板 —— 展示随机刷新的商品，购买后点继续进入下一层
/// </summary>
public partial class ShopPanel : CardTrayPanel
{
    [SerializeField, Tooltip("成功删牌、选牌面板开始淡出时播放，留空静音")]
    private AudioClip deleteCardClip = null;

    /// <summary>列表里各格对应 ShopStore.goods 的下标（已售出的不进列表）</summary>
    private readonly List<int> _visibleGoods = new();
    private ShopRelicModule[] _relicSlots;
    private Vector2 _cardPosition;

    /// <summary>删牌区文字的原始颜色（预制体上的值，只记一次）</summary>
    private Color _deletePriceColor;
    private Color _deleteCountColor;

    /// <summary>提示用的颜色（不够钱 / 次数到上限）—— 和商品价格的红色保持一致</summary>
    private static readonly Color WarnColor = new Color(1f, 0.4f, 0.4f);

    protected override void OnOpen()
    {
        comps.btnContinue.onClick.AddListener(OnClickContinue);
        comps.btnDeleteCard.onClick.AddListener(OnClickDeleteCard);
        _relicSlots = new[] { comps.modRelic1, comps.modRelic2, comps.modRelic3 };
        _cardPosition = ((RectTransform)comps.listShopCard.transform).anchoredPosition;

        // 记下预制体上的文字颜色，后面变红 / 变回都靠它
        if (comps.txtDeletePrice != null) _deletePriceColor = comps.txtDeletePrice.color;
        if (comps.txtDeleteCount != null) _deleteCountColor = comps.txtDeleteCount.color;

        // 列表不挂 OnShopChanged：买牌时格子要自己飞走，重建列表会把它回收掉
        // （商品只会在进商店时变，重新打开面板时 OnOpen / OnShow 会重排）
        EventManager.Instance.AddListener(E_EventEnum.OnShopChanged, RefreshDelete);
        EventManager.Instance.AddListener(E_EventEnum.OnCoinChanged, RefreshDelete);
        EventManager.Instance.AddListener(E_EventEnum.OnCoinChanged, RefreshGoodsPrice);
        EventManager.Instance.AddListener(E_EventEnum.OnRelicChanged, RefreshRelics);
        EventManager.Instance.AddListener(E_EventEnum.OnLanguageChanged, RefreshRelicTips);

        RefreshList();
        RefreshRelics();
        RefreshDelete();
    }

    protected override void OnShow()
    {
        RefreshList();
        RefreshRelics();
        RefreshDelete();
        RefreshGoodsPrice();
    }

    protected override void OnHide() { }

    protected override void OnClose()
    {
        comps.btnContinue.onClick.RemoveListener(OnClickContinue);
        comps.btnDeleteCard.onClick.RemoveListener(OnClickDeleteCard);

        EventManager.Instance.RemoveListener(E_EventEnum.OnShopChanged, RefreshDelete);
        EventManager.Instance.RemoveListener(E_EventEnum.OnCoinChanged, RefreshDelete);
        EventManager.Instance.RemoveListener(E_EventEnum.OnCoinChanged, RefreshGoodsPrice);
        EventManager.Instance.RemoveListener(E_EventEnum.OnRelicChanged, RefreshRelics);
        EventManager.Instance.RemoveListener(E_EventEnum.OnLanguageChanged, RefreshRelicTips);
    }

    private void RefreshRelics()
    {
        var goods = ShopStore.Instance.relicGoods;
        comps.imgRelicRow.gameObject.SetActive(goods.Count > 0);
        // 进店无货时两排牌回到托盘中央。少于三件时由预制体的水平布局靠右排列。
        var cards = (RectTransform)comps.listShopCard.transform;
        cards.anchoredPosition = goods.Count > 0 ? _cardPosition :
            new Vector2(_cardPosition.x, _cardPosition.y - comps.imgRelicRow.rectTransform.rect.height * .5f);
        for (int i = 0; i < _relicSlots.Length; i++)
        {
            var slot = _relicSlots[i];
            slot.gameObject.SetActive(i < goods.Count);
            if (i < goods.Count) slot.Render(i, goods[i]);
        }
    }

    private void RefreshRelicTips()
    {
        foreach (var slot in _relicSlots) slot.RefreshTip();
    }

    /// <summary>刷新商品列表（已售出的商品不再占格子）</summary>
    private void RefreshList()
    {
        _visibleGoods.Clear();

        var goods = ShopStore.Instance.goods;
        for (int i = 0; i < goods.Count; i++)
        {
            if (!goods[i].sold) _visibleGoods.Add(i);
        }

        comps.listShopCard.OnItemRender = (index, item) =>
        {
            var cell = item as ShopCardItem;
            if (cell == null || index < 0 || index >= _visibleGoods.Count) return;

            int goodsIndex = _visibleGoods[index];
            cell.Bind(goodsIndex, ShopStore.Instance.Get(goodsIndex));
        };

        comps.listShopCard.ItemCount = _visibleGoods.Count;
    }

    /// <summary>继续：完成商店关，回选关</summary>
    private void OnClickContinue()
    {
        ShopManager.Instance.ContinueNextLevel();
    }

    // ==================== 删牌 ====================

    /// <summary>刷新删牌区：已用次数 / 上限 + 单次费用 + 颜色（不够钱 / 次数到上限变红）</summary>
    private void RefreshDelete()
    {
        var shop = ShopManager.Instance;

        if (comps.txtDeleteCount != null)
        {
            comps.txtDeleteCount.text = $"{shop.DeleteCount} / {shop.DeleteLimit}";
            comps.txtDeleteCount.color = shop.IsDeleteLimitReached ? WarnColor : _deleteCountColor;
        }

        if (comps.txtDeletePrice != null)
        {
            comps.txtDeletePrice.text = shop.DeletePrice.ToString();
            comps.txtDeletePrice.color = shop.IsDeleteAffordable ? _deletePriceColor : WarnColor;
        }

        // 按钮始终可点：次数用完 / 钱不够都要靠点击弹提示（静默失效体验差）
        if (comps.btnDeleteCard != null) comps.btnDeleteCard.interactable = true;
    }

    /// <summary>
    /// 刷新商品价格的颜色 / 数字（金币变了要重刷）。
    /// 不重建列表 —— 只对当前可见格子走一遍
    /// </summary>
    private void RefreshGoodsPrice()
    {
        comps.listShopCard.ForEachVisible(item => (item as ShopCardItem)?.RefreshPrice());
        foreach (var slot in _relicSlots) slot.RefreshPrice();
    }

    /// <summary>删牌：够钱且还有次数 → 开选牌面板，选中的牌立即从本局牌组里删掉</summary>
    private void OnClickDeleteCard()
    {
        var shop = ShopManager.Instance;

        if (shop.IsDeleteLimitReached)
        {
            TipHelper.Show(LanguageHelper.Get("tip_shop_delete_limit"));
            return;
        }

        if (!shop.IsDeleteAffordable)
        {
            TipHelper.Show(LanguageHelper.Get("tip_shop_coin_not_enough"));
            return;
        }

        if (RunManager.Instance.Deck.Count == 0)
        {
            TipHelper.Show(LanguageHelper.Get("tip_shop_deck_empty"));
            return;
        }

        ShowCardsPanel.PickCard(RunManager.Instance.Deck, LanguageHelper.Get("title_shop_pick_delete"), def =>
        {
            if (def.attributes != null && def.attributes.Contains(E_CardAttributeEnum.CannotDelete))
            {
                TipHelper.Show(LanguageHelper.Get("tip_shop_delete_failed"));
                return false;
            }
            if (!shop.TryDeleteCard(def)) return false;
            UISoundEffect.PlaySound(deleteCardClip);
            return true;
        });
    }
}
