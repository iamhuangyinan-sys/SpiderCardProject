using System.Collections.Generic;
using Framework.Mgr;

/// <summary>
/// 卡牌规则 —— 判断能否拖起、能否拖到目标列、能否发牌（蜘蛛纸牌规则）
///
/// 花色 / 点数都是「列表」（支持多重花色、多重点数）：
///   花色：两牌有共同的普通花色才算同花。空列表和未变换的花色跟谁都不同花
///   点数：1-13 普通；-1 万能放下；-2 无视点数（但要同花）；-3 变换；空列表 = 没有点数
///
/// 普通点数从上往下逐张减 1（9-8-7…），衔尾环允许 A 后接 K。
///   双生印只增加单张牌的落点，不让同点数成为连接。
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
    /// 普通点数逐张减 1，持有衔尾环时也可从 A 接到 K。
    /// 只有下方牌的「任意放下」能跳过点数检查。蜘蛛仍可在两侧无视点数。
    /// </summary>
    public static bool RankLinks(CardData upper, CardData lower)
    {
        if (upper == null || lower == null) return false;

        if (HasRankValue(lower, CardRankConst.Wild)) return true;
        if (HasRankValue(upper, CardRankConst.Ignore) || HasRankValue(lower, CardRankConst.Ignore)) return true;

        return HasDescendingRanks(upper, lower) ||
            (upper.ranks.Contains(1) && lower.ranks.Contains(13) && RelicManager.Instance.Has(E_RelicEnum.OuroborosRing));
    }

    // 仅用于单张落列。空白牌或相同的特殊标记都不算同点数。
    private static bool CanStackEqualRank(CardData upper, CardData lower)
    {
        if (!RelicManager.Instance.Has(E_RelicEnum.TwinSeals)) return false;
        foreach (int rank in upper.ranks)
        {
            if (rank is >= 1 and <= 13 && lower.ranks.Contains(rank)) return true;
        }
        return false;
    }

    // 只看真实点数。多点数任意一对符合即可，特殊值不能补出缺少的点数。
    private static bool HasDescendingRanks(CardData upper, CardData lower)
    {
        foreach (int u in upper.ranks)
        {
            if (u is >= 2 and <= 13 && lower.ranks.Contains(u - 1)) return true;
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
    /// 整串必须翻开。过桥扣先接一处异花断点，其余断点需要激活自由抓取。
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

            if (!CheckDragLinks(result, out blockedCard, out usedFreeDrag)) result.Clear();
            break;
        }

        return result;
    }

    // 抓起和提交共用。即使落点可用自由放下，也要单独检查牌串内部的连接。
    internal static bool CheckDragLinks(List<CardData> stack, out CardData blockedCard, out bool usedFreeDrag)
    {
        blockedCard = null;
        usedFreeDrag = false;
        if (stack.Count == 1) return true;
        var buffs = BuffManager.Instance;
        bool canUseFreeDrag = buffs.IsActivated(E_BuffEnum.FreeDrag) && buffs.GetCount(E_BuffEnum.FreeDrag) > 0;
        bool canBridge = RelicManager.Instance.Has(E_RelicEnum.BridgeClasp);
        bool needsFreeDrag = false;
        for (int i = 1; i < stack.Count; i++)
        {
            var prev = stack[i - 1];
            var cur = stack[i];
            if (cur.isFaceUp && CanConnect(prev, cur)) continue;
            if (cur.isFaceUp && canBridge && !HasCommonSuit(prev, cur) && HasDescendingRanks(prev, cur))
            {
                canBridge = false;
                continue;
            }
            if (!cur.isFaceUp || !canUseFreeDrag)
            {
                blockedCard = cur;
                return false;
            }
            needsFreeDrag = true;
        }
        usedFreeDrag = needsFreeDrag;
        return true;
    }

    public bool CanMove(List<CardData> draggedCards, int targetColumnIndex, out int? transformedRank)
        => CanMove(draggedCards, targetColumnIndex, out transformedRank, out _);

    public bool CanMove(List<CardData> draggedCards, int targetColumnIndex, out int? transformedRank, out int? transformedSuit)
        => CanMove(draggedCards, targetColumnIndex, out transformedRank, out transformedSuit, out _);

    /// <summary>
    /// 判断能否把一串牌移动到目标列。只预判锚点的变换结果，不修改牌面。
    /// - 空列：可直接移动
    /// - 目标列顶牌带容器：可直接移动
    /// - 变换点数（-3）：目标有效点数为 2～K 时，返回落牌后的点数
    /// - 变换花色（-3）：沿用点数限制，按目标当前主花色判断蜘蛛同花
    /// - 万能放下（-1）：可落到任意牌上（不看点数也不看花色）
    /// - 涉及「无视点数」（-2）：只看花色（红心牌才能压到红心蜘蛛上）
    /// - 普通牌：只看点数（同花色不是落列的必要条件，同花顺才是）
    /// - 自由放下：仅在通常不能落到目标明牌上时使用，抓起限制保持不变
    /// - 不能移回原列
    /// </summary>
    public bool CanMove(List<CardData> draggedCards, int targetColumnIndex, out int? transformedRank,
        out int? transformedSuit, out bool usedFreePlace)
    {
        transformedRank = transformedSuit = null;
        usedFreePlace = false;
        if (draggedCards == null || draggedCards.Count == 0) return false;

        var columns = CardsStore.Instance.columns;
        if (targetColumnIndex < 0 || targetColumnIndex >= columns.Count) return false;

        var anchor = draggedCards[0];
        if (!CanDrag(anchor)) return false;

        int fromColumn = FindColumnIndex(anchor);
        // 在列里且移回原列 → 拒绝；不在列里（如牌包）则跳过
        if (fromColumn >= 0 && fromColumn == targetColumnIndex) return false;

        var targetColumn = columns[targetColumnIndex];
        if (targetColumn.Count == 0) return true;   // 空列：任何牌都能放

        var top = targetColumn[targetColumn.Count - 1];
        if (!top.isFaceUp) return false;
        int? newSuit = anchor.HasPendingDye || anchor.suits.Contains(CardSuitConst.Transform)
            ? CardDisplayHelper.EffectiveSuit(top.displaySuits ?? top.suits) : null;
        if (anchor.HasPendingDye && newSuit.HasValue && anchor.suits.Contains(newSuit.Value)) newSuit = null;
        bool canPlaceNormally = true;
        if (HasRankValue(anchor, CardRankConst.Transform))
        {
            int? topRank = CardDisplayHelper.EffectiveRank(top.displayRanks ?? top.ranks);
            if (topRank is >= 2 and <= 13) transformedRank = topRank.Value - 1;
            canPlaceNormally = transformedRank.HasValue;
        }
        else if (!HasRankValue(anchor, CardRankConst.Wild))
        {
            // 蜘蛛要求同花，主动落下的变换花色按即将获得的主花色匹配。
            bool rankIgnored = HasRankValue(anchor, CardRankConst.Ignore) || HasRankValue(top, CardRankConst.Ignore);
            bool suitAllowed = !rankIgnored || newSuit.HasValue || HasCommonSuit(anchor, top);
            bool rankAllowed = RankLinks(top, anchor) ||
                (draggedCards.Count == 1 && CanStackEqualRank(top, anchor));
            canPlaceNormally = suitAllowed && rankAllowed;
        }

        // 正常落点和容器优先。只在本次确实需要绕过落牌限制时通知提交方扣次。
        if (!canPlaceNormally)
        {
            if (!top.HasAttribute(E_CardAttributeEnum.Container))
            {
                var buffs = BuffManager.Instance;
                if (!buffs.IsActivated(E_BuffEnum.FreePlace) || buffs.GetCount(E_BuffEnum.FreePlace) <= 0)
                    return false;
                usedFreePlace = true;
            }
            // 强行放下不会耗掉染线梭的待染位置。普通变换花色仍按目标变色。
            if (anchor.HasPendingDye) newSuit = null;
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

    /// <summary>落列与入包共用。重新确认抓起的明牌仍是同一列末尾的完整牌串。</summary>
    internal bool CheckColumnTail(List<CardData> cards, out int source, out bool usedFreeDrag)
    {
        source = -1;
        usedFreeDrag = false;
        if (cards == null || cards.Count == 0 || !CanDrag(cards[0])) return false;
        source = FindColumnIndex(cards[0]);
        if (source < 0) return false;
        var column = CardsStore.Instance.columns[source];
        int start = column.Count - cards.Count;
        if (start < 0) return false;
        for (int i = 0; i < cards.Count; i++)
        {
            if (column[start + i] != cards[i] || !CanDrag(cards[i])) return false;
        }
        return CheckDragLinks(cards, out _, out usedFreeDrag);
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

    internal bool PoisonBlocksPocket(List<CardData> cards) => PoisonBlocksPocket(cards, out _);

    // 一次手套只豁免一张毒牌。整串检查结束前不消耗次数。
    private bool PoisonBlocksPocket(List<CardData> cards, out bool usedGloves)
    {
        usedGloves = false;
        foreach (var card in cards)
        {
            if (!card.HasAttribute(E_CardAttributeEnum.Poison)) continue;
            if (usedGloves || !CanUsePocketRelic(E_RelicEnum.WaxedGloves)) return true;
            usedGloves = true;
        }
        return false;
    }

    /// <summary>预判列尾牌串能否整体追加到牌包。预览和提交共用全部检查。</summary>
    public bool CanMoveToPocket(List<CardData> cards) => CanMoveToPocket(cards, out _, out _, out _);

    internal bool CanMoveToPocket(List<CardData> cards, out int source, out bool usedFreeDrag, out bool usedGloves)
    {
        source = -1;
        usedFreeDrag = usedGloves = false;
        var store = CardsStore.Instance;
        return cards != null && cards.Count <= store.pockets.Count - store.PocketUsed
            && CheckColumnTail(cards, out source, out usedFreeDrag)
            && !PoisonBlocksPocket(cards, out usedGloves);
    }

    /// <summary>单张明牌的指定空位预判。实际入包统一追加到末尾。</summary>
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
        => CanMoveFromPocket(pocketIndex, targetColumnIndex, out transformedRank, out transformedSuit, out _);

    public bool CanMoveFromPocket(int pocketIndex, int targetColumnIndex, out int? transformedRank,
        out int? transformedSuit, out bool usedFreePlace)
    {
        transformedRank = transformedSuit = null;
        usedFreePlace = false;
        var store = CardsStore.Instance;
        if (pocketIndex < 0 || pocketIndex >= store.pockets.Count) return false;
        var card = store.pockets[pocketIndex];
        if (card == null) return false;
        return CanMove(new List<CardData> { card }, targetColumnIndex, out transformedRank, out transformedSuit, out usedFreePlace);
    }

    /// <summary>牌包内两张牌可以互换，空白处不产生空洞。</summary>
    public bool CanMoveBetweenPockets(int fromIndex, int toIndex)
    {
        var pockets = CardsStore.Instance.pockets;

        if (fromIndex < 0 || fromIndex >= pockets.Count) return false;
        if (toIndex < 0 || toIndex >= pockets.Count) return false;
        if (fromIndex == toIndex) return false;

        return pockets[fromIndex] != null && pockets[toIndex] != null;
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
