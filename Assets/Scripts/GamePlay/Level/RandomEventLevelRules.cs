using System;
using System.Collections.Generic;
using System.Linq;

public static class RandomEventLevelRules
{
    public const string Combat = "10000";
    public const string Shop = "10001";
    public const string AddCard = "10002";
    public const string LittleShop = "10003";

    public static bool IsSupported(string id) => id is Combat or Shop or AddCard or LittleShop;

    internal static List<(string Id, int Weight)> BuildPool(IReadOnlyList<RandomEventLevelConfig> configs)
    {
        var pool = new List<(string Id, int Weight)>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var config in configs.OrderBy(config => config.Id, StringComparer.Ordinal))
        {
            if (config.Weight < 0)
                throw new InvalidOperationException($"RandomEventLevelConfig 事件 {config.Id} 的权重不能为负数");
            if (config.Weight == 0) continue;
            if (!IsSupported(config.Id) || !ids.Add(config.Id))
                throw new InvalidOperationException($"RandomEventLevelConfig 事件 {config.Id} 未实现或重复配置");

            pool.Add((config.Id, config.Weight));
        }
        if (pool.Count == 0)
            throw new InvalidOperationException("RandomEventLevelConfig 没有正权重事件");
        return pool;
    }
}
