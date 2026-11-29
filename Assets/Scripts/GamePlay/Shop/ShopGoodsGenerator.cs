using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

/// <summary>为一次商店备货共用的抽牌、属性和定价规则。</summary>
internal sealed class ShopGoodsGenerator
{
    private const string RandomNormalPresetId = "100005";
    private const int NoAttributeWeight = 100;
    private const double DiscountChance = 0.1;
    private const decimal VoucherRate = 0.9m;

    private readonly Random _random;
    private readonly bool _isMapShop;
    private readonly bool _hasRankVoucher;
    private readonly bool _hasSuitVoucher;
    private readonly Dictionary<E_CardPreSetTypeEnum, WeightedPool<CardPreSetConfig>> _presetsByType = new();
    private readonly WeightedPool<(E_CardAttributeEnum attribute, int price)> _attributes = new();

    public ShopGoodsGenerator(Random random, bool isMapShop)
    {
        _random = random;
        _isMapShop = isMapShop;
        _hasRankVoucher = RelicManager.Instance.Has(E_RelicEnum.MultipleRankVoucher);
        _hasSuitVoucher = RelicManager.Instance.Has(E_RelicEnum.MultipleSuitVoucher);

        foreach (var cfg in CardHelper.GetAll())
        {
            if (cfg == null || cfg.Weight <= 0) continue;

            var type = (E_CardPreSetTypeEnum)cfg.Type;
            if (type < E_CardPreSetTypeEnum.Skill || type > E_CardPreSetTypeEnum.MultiSuit) continue;

            // 先排除无效预设，实际抽中时再单独解析这张牌的随机槽。
            if (!CardHelper.TryToDef(cfg, out _, out string error))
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

        _attributes.Add(default, NoAttributeWeight);
        foreach (var cfg in ConfigHelper.GetAll<CardAttributeConfig>())
        {
            if (cfg == null || cfg.Weight <= 0) continue;
            if (!int.TryParse(cfg.Id, out int id) || !Enum.IsDefined(typeof(E_CardAttributeEnum), id))
            {
                Debug.LogWarning($"[ShopGoodsGenerator] 未知属性 {cfg.Id}");
                continue;
            }
            _attributes.Add(((E_CardAttributeEnum)id, cfg.Price), cfg.Weight);
        }
    }

    public ShopGoods Draw(E_CardPreSetTypeEnum type)
    {
        if (_presetsByType.TryGetValue(type, out var pool))
        {
            var preset = pool.Draw(_random);
            if (CardHelper.TryToDef(preset, out var def, out string error))
                return CreateGoods(def, preset.Price);

            Debug.LogWarning($"[ShopGoodsGenerator] 预设 {preset.Id} 无效：{error}");
        }
        else
        {
            Debug.LogWarning($"[ShopGoodsGenerator] Type={(int)type} 没有可抽的商品预设");
        }

        return DrawRandomNormal();
    }

    public ShopGoods DrawRandomNormal()
    {
        if (CardHelper.TryGetDef(RandomNormalPresetId, out var def, out int price))
            return CreateGoods(def, price);

        return CreateGoods(CardDef.Create(_random.Next(4), _random.Next(1, 14)), 0);
    }

    private ShopGoods CreateGoods(CardDef def, int basePrice)
    {
        var (attribute, attributePrice) = _attributes.Draw(_random);
        if (attribute != default && !def.attributes.Contains(attribute))
        {
            def.attributes.Add(attribute);
            basePrice += attributePrice;
        }

        var goods = new ShopGoods { def = def };
        if (basePrice <= 0) return goods;

        double factor = (_isMapShop ? 0.9 : 0.8) + _random.NextDouble() * 0.2;
        int price = (int)Math.Round(basePrice * factor, MidpointRounding.AwayFromZero);

        // 牌面中的万能落牌标记不占一个可见点数。
        int rankCount = def.ranks.Count - (def.ranks.Contains(CardRankConst.Wild) ? 1 : 0);
        if ((_hasRankVoucher && rankCount > 1) || (_hasSuitVoucher && def.suits.Count > 1))
            price = (int)Math.Round(price * VoucherRate, MidpointRounding.AwayFromZero);

        goods.price = price;
        goods.discount = _isMapShop && price > 0 && _random.NextDouble() < DiscountChance;
        return goods;
    }

    private sealed class WeightedPool<T>
    {
        private readonly List<(T value, long upperBound)> _entries = new();
        private long _totalWeight;

        public void Add(T value, int weight)
        {
            _totalWeight += weight;
            _entries.Add((value, _totalWeight));
        }

        public T Draw(Random random)
        {
            double roll = random.NextDouble() * _totalWeight;
            foreach (var (value, upperBound) in _entries)
            {
                if (roll < upperBound) return value;
            }

            return _entries[_entries.Count - 1].value;
        }
    }
}
