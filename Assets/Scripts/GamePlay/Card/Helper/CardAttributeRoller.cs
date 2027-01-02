using System;
using System.Linq;
using UnityEngine;
using Random = System.Random;

/// <summary>用指定来源的配表权重，为每张牌抽取一次额外属性。</summary>
internal sealed class CardAttributeRoller
{
    private const int NoAttributeWeight = 100;
    private readonly WeightedPool<(E_CardAttributeEnum attribute, int price)> _pool = new();

    public CardAttributeRoller(Func<CardAttributeConfig, int> getWeight)
    {
        _pool.Add(default, NoAttributeWeight);
        foreach (var cfg in ConfigHelper.GetAll<CardAttributeConfig>().OrderBy(row => row?.Id, StringComparer.Ordinal))
        {
            if (cfg == null) continue;
            int weight = getWeight(cfg);
            if (weight <= 0) continue;
            if (!int.TryParse(cfg.Id, out int id) || !Enum.IsDefined(typeof(E_CardAttributeEnum), id))
            {
                Debug.LogWarning($"[CardAttributeRoller] 未知属性 {cfg.Id}");
                continue;
            }
            _pool.Add(((E_CardAttributeEnum)id, cfg.Price), weight);
        }
    }

    /// <summary>附加一次属性，返回本次实际新增属性的价格增量。</summary>
    public int Apply(CardDef card, Random random)
    {
        var (attribute, price) = _pool.Draw(random);
        if (attribute == default || card.attributes.Contains(attribute)) return 0;

        card.attributes.Add(attribute);
        return price;
    }
}
