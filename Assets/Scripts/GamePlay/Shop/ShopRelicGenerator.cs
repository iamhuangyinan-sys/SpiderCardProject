using System;
using System.Collections.Generic;

/// <summary>地图商店专用。遗物按上架历史去重，独立于纸牌的折扣和属性。</summary>
public static class ShopRelicGenerator
{
    public const int SlotCount = 3;

    internal static void Stock(Random random)
    {
        var catalog = new Dictionary<E_RelicEnum, RelicConfig>();
        foreach (var config in ConfigHelper.GetAll<RelicConfig>())
        {
            if (RelicHelper.TryGetId(config.Id, out var id)) catalog.Add(id, config);
        }

        var history = RunStore.Instance.offeredRelics;
        var excluded = new HashSet<E_RelicEnum>(history);
        foreach (var relic in RelicManager.Instance.Relics) excluded.Add(relic.Id);

        var goods = ShopStore.Instance.relicGoods;
        goods.Clear();
        goods.AddRange(Draw(random, catalog, excluded));
        foreach (var item in goods) history.Add(item.id);
    }

    /// <summary>从已注册的遗物中按剩余权重无放回抽取，候选不足时不补位。</summary>
    public static List<ShopRelicGoods> Draw(Random random, IReadOnlyDictionary<E_RelicEnum, RelicConfig> catalog,
        HashSet<E_RelicEnum> excluded)
    {
        var available = new List<E_RelicEnum>();
        foreach (var entry in catalog)
        {
            if (entry.Value.Price > 0 && entry.Value.Weight > 0 && !excluded.Contains(entry.Key))
                available.Add(entry.Key);
        }
        available.Sort();

        var goods = new List<ShopRelicGoods>(SlotCount);
        while (goods.Count < SlotCount && available.Count > 0)
        {
            var pool = new WeightedPool<int>();
            for (int i = 0; i < available.Count; i++)
                pool.Add(i, catalog[available[i]].Weight);

            int index = pool.Draw(random);
            var id = available[index];
            available.RemoveAt(index);
            goods.Add(new ShopRelicGoods { id = id, price = RollPrice(catalog[id].Price, random) });
        }
        return goods;
    }

    private static int RollPrice(int price, Random random)
    {
        double factor = 0.9 + random.NextDouble() * 0.2;
        double value = Math.Round(price * factor, MidpointRounding.AwayFromZero);
        // 非整十的表价在取整后也不能超过 ±10%，小于 10 金币时保持原价。
        int delta = price / 10;
        return (int)Math.Clamp(value, price - delta, Math.Min(int.MaxValue, (long)price + delta));
    }
}
