using System.Collections.Generic;
using NUnit.Framework;

public class CardPlacementTests
{
    private const int Heart = (int)E_CardSuitEnum.Hearts;
    private const int Spade = (int)E_CardSuitEnum.Spades;
    private const int Club = (int)E_CardSuitEnum.Clubs;

    private static CardData FaceUp(int suit, params int[] ranks)
    {
        var card = CardFactory.Create(new[] { suit }, ranks);
        card.isFaceUp = true;
        return card;
    }

    [Test]
    public void WildAllowsOutgoingMovesOnlyUnlessTargetIsAContainer()
    {
        var wild = FaceUp(Heart, CardRankConst.Wild);
        var ace = FaceUp(Spade, 1);
        var store = CardsStore.Instance;
        var rules = CardRuleManager.Instance;
        int column = store.columns.Count, pocket = store.pockets.Count;
        var target = new List<CardData> { ace };
        store.columns.Add(target);
        store.pockets.Add(ace);
        try
        {
            Assert.IsTrue(rules.CanMove(new List<CardData> { wild }, column, out _));
            target[0] = wild;
            var seven = FaceUp(Heart, 7);
            Assert.IsFalse(rules.CanMove(new List<CardData> { seven }, column, out _));
            Assert.IsFalse(rules.CanMoveFromPocket(pocket, column, out _));
            wild.SetAttribute(E_CardAttributeEnum.Container, true);
            Assert.IsTrue(rules.CanMoveFromPocket(pocket, column, out _));
            Assert.IsFalse(CardRuleManager.CanConnect(wild, seven));
        }
        finally
        {
            store.columns.RemoveAt(column);
            store.pockets.RemoveAt(pocket);
        }
    }

    [Test]
    public void WildWithAnOrdinaryRankReceivesOnlyItsSuccessor()
    {
        var four = FaceUp(Club, 4, CardRankConst.Wild);
        Assert.IsTrue(CardRuleManager.CanConnect(four, FaceUp(Club, 3)));
        Assert.IsFalse(CardRuleManager.CanConnect(four, FaceUp(Club, 2)));
        Assert.AreEqual(4, CardDisplayHelper.EffectiveRank(four.ranks));
        Assert.IsNull(CardDisplayHelper.EffectiveRank(FaceUp(Heart, CardRankConst.Wild).ranks));
    }

    [Test]
    public void MatchingContainerPromotesBothValuesAndPassesTheNewRankDown()
    {
        var four = FaceUp(Club, 4);
        four.SetAttribute(E_CardAttributeEnum.Container, true);
        var card = CardFactory.Create(new[] { Heart, Club }, new[] { 1, 3 });
        card.isFaceUp = true;
        (card.displaySuits, card.displayRanks) = CardDisplayHelper.ResolveFaceUp(card, four);
        Assert.AreEqual(Club, card.displaySuits[0]);
        Assert.AreEqual(3, card.displayRanks[0]);
        Assert.AreEqual(2, CardDisplayHelper.ResolveFaceUp(FaceUp(Club, 1, 2), card).ranks[0]);
        Assert.AreEqual(Heart, card.suits[0]);
        Assert.AreEqual(1, card.ranks[0]);
    }

    [TestCase(Heart, 8)]
    [TestCase(Spade, 4)]
    public void NonConnectingContainerPreservesBothPreviousValues(int suit, int rank)
    {
        var container = FaceUp(suit, rank);
        container.SetAttribute(E_CardAttributeEnum.Container, true);
        var card = CardFactory.Create(new[] { Heart, Club }, new[] { 1, 3, 5 });
        card.isFaceUp = true;
        (card.displaySuits, card.displayRanks) = CardDisplayHelper.ResolveFaceUp(card, FaceUp(Club, 6));
        var (suits, ranks) = CardDisplayHelper.ResolveFaceUp(card, container);
        Assert.AreEqual(Club, suits[0]);
        Assert.AreEqual(5, ranks[0]);
    }
}
