using System.Collections.Generic;

/// <summary>
/// 多重花色 / 多重点数的显示顺序。只读取牌面，不改动牌定义或显示缓存。
///
/// 列是从上往下连的（row 0 = 列顶），每张牌都跟**它上面那张牌的实际值**对齐：
///   花色：上面那张的有效花色里有一个能对上 → 把那个花色提到最前（= 主花色），其余花色位置不变
///   点数：优先把能接续上张主点数的值提到最前，再考虑双生印的同点数
///
/// 逐张读取上一张解析后的显示顺序，以便连续多张牌依次对齐。
/// </summary>
public static class CardDisplayHelper
{
    /// <summary>容器接到能正常连接的牌时照常对齐。仅靠容器放下时，保留这张牌原来的两个主值。</summary>
    public static (IReadOnlyList<int> suits, IReadOnlyList<int> ranks) ResolveFaceUp(CardData card, CardData above)
    {
        if (above == null || !above.isFaceUp ||
            (above.HasAttribute(E_CardAttributeEnum.Container) && !CardRuleManager.CanConnect(above, card)))
        {
            return (card.displaySuits ?? card.suits, card.displayRanks ?? card.ranks);
        }

        var suits = PromoteSuit(card.suits, above.displaySuits ?? above.suits);
        var ranks = PromoteRank(card.ranks, EffectiveRank(above.displayRanks ?? above.ranks));
        return (suits, ranks);
    }

    /// <summary>
    /// 显示用花色：suits 里第一个出现在 aboveSuits 里的花色提到最前。
    /// aboveSuits = null（列顶 / 上面是牌背）/ 自己不足 2 个花色 → 原样返回（同一个引用，方便判等）
    /// </summary>
    public static IReadOnlyList<int> PromoteSuit(IReadOnlyList<int> suits, IReadOnlyList<int> aboveSuits)
    {
        if (suits == null || suits.Count <= 1 || aboveSuits == null) return suits;

        for (int i = 0; i < suits.Count; i++)
        {
            if (Contains(aboveSuits, suits[i])) return PromoteToFront(suits, i);
        }

        return suits;
    }

    /// <summary>
    /// 显示用点数：递减或衔尾环的连接优先于同点数叠放。
    /// aboveRank = null（列顶 / 上面是牌背 / 上面不按点数限制）/ 自己不足 2 个点数 → 原样返回
    /// </summary>
    public static IReadOnlyList<int> PromoteRank(IReadOnlyList<int> ranks, int? aboveRank)
    {
        if (ranks == null || ranks.Count <= 1 || aboveRank == null) return ranks;

        int want = aboveRank.Value == 1 && RelicManager.Instance.Has(E_RelicEnum.OuroborosRing)
            ? 13 : aboveRank.Value - 1;

        for (int i = 0; i < ranks.Count; i++)
        {
            if (ranks[i] == want) return PromoteToFront(ranks, i);
        }

        if (RelicManager.Instance.Has(E_RelicEnum.TwinSeals))
        {
            for (int i = 0; i < ranks.Count; i++)
            {
                if (ranks[i] == aboveRank.Value) return PromoteToFront(ranks, i);
            }
        }

        return ranks;
    }

    /// <summary>只取牌面当前的主花色。未变换的花色和无花色都不能被复制。</summary>
    public static int? EffectiveSuit(IReadOnlyList<int> displaySuits)
    {
        if (displaySuits == null || displaySuits.Count == 0 || !CardSuitConst.IsStandard(displaySuits[0])) return null;
        return displaySuits[0];
    }

    /// <summary>
    /// 这张牌「实际当成几点」—— 传给下面那张用（下面那张要正好比它小 1）。
    /// 蜘蛛、未变换和没有普通点数的牌不传递主点数。「任意放下」不影响同牌上的普通点数。
    /// </summary>
    public static int? EffectiveRank(IReadOnlyList<int> displayRanks)
    {
        if (displayRanks == null || displayRanks.Count == 0 || displayRanks[0] < 1) return null;
        if (Contains(displayRanks, CardRankConst.Ignore)) return null;
        return displayRanks[0];
    }

    /// <summary>把第 index 项提到最前，其余保持原顺序（index &lt;= 0 时原样返回同一个引用）</summary>
    private static IReadOnlyList<int> PromoteToFront(IReadOnlyList<int> list, int index)
    {
        if (list == null || index <= 0) return list;

        var result = new int[list.Count];
        result[0] = list[index];

        int write = 1;
        for (int i = 0; i < list.Count; i++)
        {
            if (i != index) result[write++] = list[i];
        }

        return result;
    }

    private static bool Contains(IReadOnlyList<int> list, int value)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == value) return true;
        }

        return false;
    }
}
