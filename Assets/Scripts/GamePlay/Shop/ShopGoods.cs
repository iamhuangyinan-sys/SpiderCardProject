using System;

/// <summary>已生成并可随商店存档的商品。</summary>
[Serializable]
public class ShopGoods
{
    private const decimal DiscountRate = 0.6m;

    public CardDef def;

    /// <summary>已计入属性、价格波动和遗物折价的价格。</summary>
    public int price;

    /// <summary>是否享受地图商店的随机六折。</summary>
    public bool discount;

    public bool sold;

    public int FinalPrice => discount
        ? (int)Math.Round(price * DiscountRate, MidpointRounding.AwayFromZero)
        : price;
}

/// <summary>地图商店上架时确定价格，售出后保留原位置。</summary>
[Serializable]
public sealed class ShopRelicGoods
{
    public E_RelicEnum id;
    public int price;
    public bool sold;

    internal ShopRelicGoods Copy() => new() { id = id, price = price, sold = sold };
}
