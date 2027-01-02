using System;
using System.Collections.Generic;

/// <summary>每次进入打牌关时重新创建。各类操作只推进自己的随机序列。</summary>
public sealed class CardTableRandom
{
    private const float SunkProbability = 0.8f;

    private readonly Random _openingShuffle;
    private readonly Random _reshuffle;
    private readonly Random _sunk;
    private readonly Random _eventInsert;
    private readonly Random _eventCard;
    private readonly Random _skillCard;

    public static CardTableRandom ForLevel(string levelId) =>
        new(purpose => RunRandomHelper.ForLevel(levelId, purpose));

#if UNITY_EDITOR
    // 编辑器样桌与独立的牌桌规则测试没有地图。正式进关始终用 ForLevel 覆盖。
    internal static CardTableRandom ForPreview() =>
        new(purpose => RunRandomHelper.Create(0, 0, purpose));
#endif

    private CardTableRandom(Func<E_RunRandomEnum, Random> create)
    {
        _openingShuffle = create(E_RunRandomEnum.OpeningShuffle);
        _reshuffle = create(E_RunRandomEnum.Reshuffle);
        _sunk = create(E_RunRandomEnum.Sunk);
        _eventInsert = create(E_RunRandomEnum.EventInsert);
        _eventCard = create(E_RunRandomEnum.EventCard);
        _skillCard = create(E_RunRandomEnum.SkillCard);
    }

    public void ShuffleOpening(List<CardData> deck) => Shuffle(deck, _openingShuffle);
    public void ShuffleDiscard(List<CardData> discardPile) => Shuffle(discardPile, _reshuffle);
    public bool RollSunk() => _sunk.NextDouble() < SunkProbability;

    public bool TryCreateEventCard(string presetId, out CardDef card) =>
        CardHelper.TryGetDef(presetId, _eventCard, out card, out _);

    public bool TryCreateSkillCard(string presetId, out CardDef card) =>
        CardHelper.TryGetDef(presetId, _skillCard, out card, out _);

    public void InsertIntoDrawPile(Stack<CardData> pile, CardData card)
    {
        // 栈从下一张要发的牌开始枚举。插入后反向压回，保留原牌的相对顺序。
        var list = new List<CardData>(pile);
        list.Insert(_eventInsert.Next(list.Count + 1), card);
        pile.Clear();
        for (int i = list.Count - 1; i >= 0; i--) pile.Push(list[i]);
    }

    private static void Shuffle(List<CardData> deck, Random random)
    {
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }
    }
}
