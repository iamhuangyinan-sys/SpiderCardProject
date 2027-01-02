using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

internal enum E_ShopPricingEnum
{
    Map,
    LevelReward,
    StandaloneLittleShop,
}

/// <summary>为一次商店备货共用的抽牌、属性和定价规则。</summary>
internal sealed class ShopGoodsGenerator
{
    private const string RandomNormalPresetId = "100005";
    private const double DiscountChance = 0.1;

    private readonly E_ShopPricingEnum _pricing;
    private readonly bool _hasRankVoucher;
    private readonly bool _hasSuitVoucher;
    private readonly Dictionary<E_CardPreSetTypeEnum, WeightedPool<CardPreSetConfig>> _presetsByType = new();
    private readonly CardAttributeRoller _attributes;

    public ShopGoodsGenerator(E_ShopPricingEnum pricing)
    {
        _pricing = pricing;
        _hasRankVoucher = RelicManager.Instance.Has(E_RelicEnum.MultipleRankVoucher);
        _hasSuitVoucher = RelicManager.Instance.Has(E_RelicEnum.MultipleSuitVoucher);

        foreach (var cfg in CardHelper.GetAll().OrderBy(row => row?.Id, StringComparer.Ordinal))
        {
            if (cfg == null || cfg.Weight <= 0) continue;

            var type = (E_CardPreSetTypeEnum)cfg.Type;
            if (type < E_CardPreSetTypeEnum.Skill || type > E_CardPreSetTypeEnum.MultiSuit) continue;

            // 先排除无效预设，实际抽中时再单独解析这张牌的随机槽。
            if (!CardHelper.TryValidatePreset(cfg, out string error))
            {
                Debug.LogWarning($"[ShopGoodsGenerator] 预设 {cfg.Id} 无效：{error}");
                continue;
            }

            if (!_presetsByType.TryGetValue(type, out var pool))
            {
                pool = new WeightedPool<CardPreSetConfig>();
                _presetsByType.Add(type, pool);
            }
            pool.Add(cfg, cfg.Weight);
        }

        _attributes = new CardAttributeRoller(cfg => cfg.Weight);
    }

    public ShopGoods Draw(E_CardPreSetTypeEnum type, Random random)
    {
        if (_presetsByType.TryGetValue(type, out var pool))
        {
            var preset = pool.Draw(random);
            if (CardHelper.TryToDef(preset, random, out var def, out string error))
                return CreateGoods(def, preset.Price, random);

            Debug.LogWarning($"[ShopGoodsGenerator] 预设 {preset.Id} 无效：{error}");
        }
        else
        {
            Debug.LogWarning($"[ShopGoodsGenerator] Type={(int)type} 没有可抽的商品预设");
        }

        return DrawRandomNormal(random);
    }

    public ShopGoods DrawRandomNormal(Random random)
    {
        if (CardHelper.TryGetDef(RandomNormalPresetId, random, out var def, out int price))
            return CreateGoods(def, price, random);

        return CreateGoods(CardDef.Create(random.Next(4), random.Next(1, 14)), 0, random);
    }

    private ShopGoods CreateGoods(CardDef def, int basePrice, Random random)
    {
        basePrice += _attributes.Apply(def, random);

        var goods = new ShopGoods { def = def };
        if (basePrice <= 0) return goods;

        int minPercent = _pricing switch
        {
            E_ShopPricingEnum.Map => 90,
            E_ShopPricingEnum.LevelReward => 60,
            E_ShopPricingEnum.StandaloneLittleShop => 80,
            _ => throw new ArgumentOutOfRangeException(nameof(_pricing)),
        };
        double percent = minPercent + random.NextDouble() * 20;
        int price = (int)Math.Round(basePrice * percent / 100, MidpointRounding.AwayFromZero);

        // 牌面中的万能落牌标记不占一个可见点数。
        int rankCount = def.ranks.Count - (def.ranks.Contains(CardRankConst.Wild) ? 1 : 0);
        if ((_hasRankVoucher && rankCount > 1) || (_hasSuitVoucher && def.suits.Count > 1))
            price = RelicHelper.ApplyCardVoucherDiscount(price);

        goods.price = price;
        goods.discount = _pricing == E_ShopPricingEnum.Map && price > 0 && random.NextDouble() < DiscountChance;
        return goods;
    }

}
