using System.Collections.Generic;
using Framework.Mgr;

/// <summary>
/// 卡牌规则 —— 判断能否拖起、能否拖到目标列、能否发牌（蜘蛛纸牌规则）
///
/// 花色 / 点数都是「列表」（支持多重花色、多重点数）：
///   花色：两牌有共同的普通花色才算同花。空列表和未变换的花色跟谁都不同花
///   点数：1-13 普通；-1 万能放下；-2 无视点数（但要同花）；-3 变换；空列表 = 没有点数
///
/// 一条主线：列的排列是「从上往下点数逐张减 1」（9-8-7…），
///   所以「上方牌、下方牌」的点数关系恒为：下.ranks 含 上.ranks - 1
///   能连接(上, 下) = 花色有交集 且 点数能相连
/// </summary>
public class CardRuleManager : ManagerBase<CardRuleManager>
{
    internal static int NextHiddenRow(List<CardData> column) => column.FindLastIndex(card => !card.isFaceUp);

    /// <summary>只返回下一张会翻开的暗牌。已看过时不能越过它继续看更深一层。</summary>
    public CardData PeekTarget(int columnIndex)
    {
        var columns = CardsStore.Instance.columns;
        if ((uint)columnIndex >= (uint)columns.Count) return null;
        var column = columns[columnIndex];
        int row = NextHiddenRow(column);
        if (row < 0 || row + 1 >= column.Count || column[row].isPeeked) return null;
        return column[row];
    }

    /// <summary>判断某张牌能否作为锚点被拖起（必须正面朝上）</summary>
    public bool CanDrag(CardData anchor)
    {
        return anchor != null && anchor.isFaceUp;
    }

    // ==================== 花色 ====================

    /// <summary>两张牌的花色列表是否有交集（有交集 = 同花；空列表跟谁都没交集）</summary>
    public static bool HasCommonSuit(CardData a, CardData b)
    {
        if (a == null || b == null) return false;

        foreach (int s in a.suits)
        {
            if (CardSuitConst.IsStandard(s) && b.suits.Contains(s)) return true;
        }
        return false;
    }

    // ==================== 点数 ====================

    /// <summary>点数列表里有没有这个值（判断特殊点数用）</summary>
    public static bool HasRankValue(CardData card, int rank)
    {
        return card != null && card.ranks.Contains(rank);
    }

    /// <summary>
    /// 列里「上方牌压着下方牌」时，点数能否相连。
    /// 判定：下.ranks 里存在 上.ranks - 1（从上往下点数逐张减 1，如 9-8-7…）
    /// 只有下方牌的「任意放下」能跳过点数检查。蜘蛛仍可在两侧无视点数。
    /// </summary>
    public static bool RankLinks(CardData upper, CardData lower)
    {
        if (upper == null || lower == null) return false;

        if (HasRankValue(lower, CardRankConst.Wild)) return true;
        if (HasRankValue(upper, CardRankConst.Ignore) || HasRankValue(lower, CardRankConst.Ignore)) return true;

        // 上方牌即使带有「任意放下」，也只能用它的普通点数承接下一张。
        foreach (int u in upper.ranks)
        {
            if (u >= 2 && lower.ranks.Contains(u - 1)) return true;
        }
        return false;
    }

    /// <summary>两张相邻牌能否连接（凑成可整体拖动的同花顺）：花色有交集 + 点数能相连</summary>
    public static bool CanConnect(CardData upper, CardData lower)
    {
        return !HasRankValue(upper, CardRankConst.Transform)
            && HasCommonSuit(upper, lower) && RankLinks(upper, lower);
    }

    /// <summary>
    /// 整串必须翻开。自由抓取激活时，允许拖起花色或点数连不上的牌串。
    /// usedFreeDrag 表示这次抓取实际绕过了连接限制。
    /// </summary>
    public List<CardData> GetDraggableCards(CardData anchor, out CardData blockedCard, out bool usedFreeDrag)
    {
        blockedCard = null;
        usedFreeDrag = false;
        var result = new List<CardData>();
        if (!CanDrag(anchor)) return result;

        var columns = CardsStore.Instance.columns;

        foreach (var column in columns)
        {
            int idx = column.IndexOf(anchor);
            if (idx < 0) continue;

            // 收集 anchor 及其下方所有牌
            for (int i = idx; i < column.Count; i++)
            {
                result.Add(column[i]);
            }

            var buffs = BuffManager.Instance;
            bool canUseFreeDrag = buffs.IsActivated(E_BuffEnum.FreeDrag) && buffs.GetCount(E_BuffEnum.FreeDrag) > 0;
            bool needsFreeDrag = false;
            for (int i = 1; i < result.Count; i++)
            {
                var prev = result[i - 1];
                var cur = result[i];
                bool connects = cur.isFaceUp && CanConnect(prev, cur);
                if (!cur.isFaceUp || (!connects && !canUseFreeDrag))
                {
                    blockedCard = cur;   // 阻塞点：这张牌导致整串不可拖
                    result.Clear();
                    return result;
                }
                if (!connects) needsFreeDrag = true;
            }
            usedFreeDrag = needsFreeDrag;
            break;
        }

        return result;
    }

    public bool CanMove(List<CardData> draggedCards, int targetColumnIndex, out int? transformedRank)
        => CanMove(draggedCards, targetColumnIndex, out transformedRank, out _);

    /// <summary>
    /// 判断能否把一串牌移动到目标列。只预判锚点的变换结果，不修改牌面。
    /// - 空列：可直接移动
    /// - 目标列顶牌带容器：可直接移动
    /// - 变换点数（-3）：目标有效点数为 2～K 时，返回落牌后的点数
    /// - 变换花色（-3）：沿用点数限制，按目标当前主花色判断蜘蛛同花
    /// - 万能放下（-1）：可落到任意牌上（不看点数也不看花色）
    /// - 涉及「无视点数」（-2）：只看花色（红心牌才能压到红心蜘蛛上）
    /// - 普通牌：只看点数（同花色不是落列的必要条件，同花顺才是）
    /// - 不能移回原列
    /// </summary>
    public bool CanMove(List<CardData> draggedCards, int targetColumnIndex, out int? transformedRank, out int? transformedSuit)
    {
        transformedRank = transformedSuit = null;
        if (draggedCards == null || draggedCards.Count == 0) return false;

        var columns = CardsStore.Instance.columns;
        if (targetColumnIndex < 0 || targetColumnIndex >= columns.Count) return false;

        var anchor = draggedCards[0];

        int fromColumn = FindColumnIndex(anchor);
        // 在列里且移回原列 → 拒绝；不在列里（如牌包）则跳过
        if (fromColumn >= 0 && fromColumn == targetColumnIndex) return false;

        var targetColumn = columns[targetColumnIndex];
        if (targetColumn.Count == 0) return true;   // 空列：任何牌都能放

        var top = targetColumn[targetColumn.Count - 1];
        int? newSuit = top.isFaceUp && (anchor.HasPendingDye || anchor.suits.Contains(CardSuitConst.Transform))
            ? CardDisplayHelper.EffectiveSuit(top.displaySuits ?? top.suits) : null;
        if (anchor.HasPendingDye && newSuit.HasValue && anchor.suits.Contains(newSuit.Value)) newSuit = null;
        bool container = top.HasAttribute(E_CardAttributeEnum.Container);
        if (HasRankValue(anchor, CardRankConst.Transform))
        {
            int? topRank = top.isFaceUp ? CardDisplayHelper.EffectiveRank(top.displayRanks ?? top.ranks) : null;
            if (topRank is >= 2 and <= 13) transformedRank = topRank.Value - 1;
            if (!transformedRank.HasValue && !container) return false;
        }
        else if (!HasRankValue(anchor, CardRankConst.Wild))
        {
            // 蜘蛛要求同花，主动落下的变换花色按即将获得的主花色匹配。
            bool rankIgnored = HasRankValue(anchor, CardRankConst.Ignore) || HasRankValue(top, CardRankConst.Ignore);
            bool suitAllowed = !rankIgnored || newSuit.HasValue || HasCommonSuit(anchor, top);
            if (!suitAllowed || !RankLinks(top, anchor))
            {
                if (!container) return false;
                // 只靠容器落下时，染线梭保留待染位置。普通变换牌仍按原规则变色。
                if (anchor.HasPendingDye) newSuit = null;
            }
        }

        transformedSuit = newSuit;
        return true;
    }

    /// <summary>查找某张牌所在的列索引（找不到返回 -1）</summary>
    public int FindColumnIndex(CardData card)
    {
        var columns = CardsStore.Instance.columns;
        for (int i = 0; i < columns.Count; i++)
        {
            if (columns[i].Contains(card)) return i;
        }
        return -1;
    }

    /// <summary>只约束手动发牌，缺齿梳每轮都可留一个空列。</summary>
    public int ManualDealEmptyColumnLimit => RelicManager.Instance.Has(E_RelicEnum.ChippedComb) ? 1 : 0;

    public bool CanDeal()
    {
        var store = CardsStore.Instance;
        if (store.drawPile.Count == 0) return false;
        int limit = ManualDealEmptyColumnLimit;
        int empty = 0;
        foreach (var column in store.columns)
        {
            if (column.Count == 0 && ++empty > limit) return false;
        }
        return true;
    }

    /// <summary>
    /// 检查某列末尾 13 张是否形成 A-K 同花顺（13 张、同花、点数 K→A），
    /// 是则返回该顺子（K 到 A 共 13 张），否则返回 null。
    /// 这 13 张牌必须全部翻开。
    /// 花色：整段花色列表的交集非空（多重花色的牌能顶替它含的任一花色）
    /// 点数：必须真的是 13→1，每张牌的点数列表里要真的有这个点数（-1 / -2 都不算）
    /// </summary>
    public List<CardData> GetCompletedSequence(List<CardData> column)
    {
        if (column == null || column.Count < 13) return null;

        int start = column.Count - 13;

        for (int i = 0; i < 13; i++)
        {
            var card = column[start + i];
            if (!card.isFaceUp || !card.ranks.Contains(13 - i)) return null;
        }

        if (!HasCommonSuitOfRange(column, start, 13)) return null;

        return column.GetRange(start, 13);
    }

    /// <summary>一段牌的花色列表交集是否非空（多重花色：逐张求交）</summary>
    private static bool HasCommonSuitOfRange(List<CardData> column, int start, int count)
    {
        var common = new List<int>(column[start].suits);
        common.Remove(CardSuitConst.Transform);
        if (common.Count == 0) return false;

        for (int i = 1; i < count; i++)
        {
            var suits = column[start + i].suits;

            for (int j = common.Count - 1; j >= 0; j--)
            {
                if (!suits.Contains(common[j])) common.RemoveAt(j);
            }

            if (common.Count == 0) return false;
        }

        return true;
    }

    internal bool CanUsePocketRelic(E_RelicEnum id) =>
        !CardsStore.Instance.IsRelicUsed(id) && RelicManager.Instance.Has(id);

    internal bool PoisonBlocksPocket(CardData card) =>
        card.HasAttribute(E_CardAttributeEnum.Poison) && !CanUsePocketRelic(E_RelicEnum.WaxedGloves);

    /// <summary>只预判单张明牌能否入空包。蜡布手套只豁免毒，实际存入时才扣次。</summary>
    public bool CanMoveToPocket(CardData card, int pocketIndex)
    {
        if (!CanDrag(card)) return false;
        var pockets = CardsStore.Instance.pockets;
        if (pocketIndex < 0 || pocketIndex >= pockets.Count) return false;
        return pockets[pocketIndex] == null && !PoisonBlocksPocket(card);
    }

    /// <summary>判断能否从牌包把牌移到目标列（复用单张牌移到列的规则）</summary>
    public bool CanMoveFromPocket(int pocketIndex, int targetColumnIndex, out int? transformedRank)
        => CanMoveFromPocket(pocketIndex, targetColumnIndex, out transformedRank, out _);

    public bool CanMoveFromPocket(int pocketIndex, int targetColumnIndex, out int? transformedRank, out int? transformedSuit)
    {
        transformedRank = transformedSuit = null;
        var store = CardsStore.Instance;
        if (pocketIndex < 0 || pocketIndex >= store.pockets.Count) return false;
        var card = store.pockets[pocketIndex];
        if (card == null) return false;
        return CanMove(new List<CardData> { card }, targetColumnIndex, out transformedRank, out transformedSuit);
    }

    /// <summary>
    /// 判断能否在两个牌包之间移动 / 交换：
    ///   源牌包必须有牌；目标可以是空位（= 移过去），也可以有牌（= 两张交换）；不能是同一个
    /// </summary>
    public bool CanMoveBetweenPockets(int fromIndex, int toIndex)
    {
        var pockets = CardsStore.Instance.pockets;

        if (fromIndex < 0 || fromIndex >= pockets.Count) return false;
        if (toIndex < 0 || toIndex >= pockets.Count) return false;
        if (fromIndex == toIndex) return false;

        return pockets[fromIndex] != null;
    }

    /// <summary>查找某张牌所在的牌包索引（找不到返回 -1）</summary>
    public int FindPocketIndex(CardData card)
    {
        var pockets = CardsStore.Instance.pockets;
        for (int i = 0; i < pockets.Count; i++)
        {
            if (pockets[i] == card) return i;
        }
        return -1;
    }
}
