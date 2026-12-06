using System;
using System.Collections.Generic;

internal static class AddCardRewardGenerator
{
    internal const string MultipleRankTypeId = "10006";
    internal const string MultipleSuitTypeId = "10007";
    private const string RandomTypeId = "20000";
    // 允许同一个随机预设生成不同牌面，并限制配置无法提供足量牌面时的重抽次数。
    private const int MaxDrawAttempts = 128;

    private static readonly string[] RewardTypes =
    {
        "10001", "10002", "10003", "10004", "10005", MultipleRankTypeId, MultipleSuitTypeId, "10008",
    };

    public static bool TryGenerate(string offerTypeId, int count, Random random, out List<CardDef> candidates)
    {
        candidates = new List<CardDef>(count);
        string typeId = offerTypeId == RandomTypeId ? RewardTypes[random.Next(RewardTypes.Length)] : offerTypeId;
        var (suit, type) = GetPresetFilter(typeId);
        if (!suit.HasValue && !type.HasValue) return false;

        var pool = new WeightedPool<CardPreSetConfig>();
        foreach (var preset in CardHelper.GetAll())
        {
            int weight = suit.HasValue
                ? preset.Suit != null && preset.Suit.Contains((int)suit.Value) ? preset.SuitWeight : 0
                : preset.Type == (int)type.Value ? preset.Weight : 0;
            if (weight > 0 && CardHelper.TryToDef(preset, out _, out _)) pool.Add(preset, weight);
        }
        if (pool.Count == 0) return false;

        var attributes = new CardAttributeRoller(cfg => cfg.AddCardWeight);
        for (int attempt = 0; attempt < MaxDrawAttempts && candidates.Count < count; attempt++)
        {
            var preset = pool.Draw(random);
            if (!CardHelper.TryToDef(preset, out var card, out _)) continue;
            attributes.Apply(card, random);
            if (!candidates.Contains(card)) candidates.Add(card);
        }
        return candidates.Count == count;
    }

    private static (E_CardSuitEnum? Suit, E_CardPreSetTypeEnum? Type) GetPresetFilter(string typeId) => typeId switch
    {
        "10001" => (E_CardSuitEnum.Hearts, null),
        "10002" => (E_CardSuitEnum.Diamonds, null),
        "10003" => (E_CardSuitEnum.Spades, null),
        "10004" => (E_CardSuitEnum.Clubs, null),
        "10005" => (null, E_CardPreSetTypeEnum.Spider),
        MultipleRankTypeId => (null, E_CardPreSetTypeEnum.Multi),
        MultipleSuitTypeId => (null, E_CardPreSetTypeEnum.MultiSuit),
        "10008" => (null, E_CardPreSetTypeEnum.Skill),
        _ => (null, null),
    };
}
