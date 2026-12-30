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

    [Test]
    public void SuitChangesOnlyOnSuccessfulPlacementAndKeepsTheDisplayedPrimarySuit()
    {
        var def = CardDef.Create(CardSuitConst.Transform, 5);
        var card = CardFactory.Create(def);
        card.isFaceUp = true;
        var above = FaceUp(Spade, 6);
        (card.displaySuits, card.displayRanks) = CardDisplayHelper.ResolveFaceUp(card, above);
        Assert.AreEqual(CardSuitConst.Transform, card.displaySuits[0]);

        var target = CardFactory.Create(new[] { Heart, Club }, new[] { 6 });
        target.isFaceUp = true;
        (target.displaySuits, target.displayRanks) = CardDisplayHelper.ResolveFaceUp(target, FaceUp(Club, 7));
        var columns = CardsStore.Instance.columns;
        int source = columns.Count;
        columns.Add(new List<CardData> { above, card });
        columns.Add(new List<CardData> { FaceUp(Heart, 8) });
        columns.Add(new List<CardData> { target });
        try
        {
            var dragged = new List<CardData> { card };
            Assert.IsFalse(CardsManager.Instance.MoveCards(dragged, source + 1, false));
            Assert.IsTrue(CardRuleManager.Instance.CanMove(dragged, source + 2, out _, out var suit));
            Assert.AreEqual(Club, suit);
            Assert.AreEqual(CardSuitConst.Transform, card.suits[0]);

            Assert.IsTrue(CardsManager.Instance.MoveCards(dragged, source + 2, false));
            CollectionAssert.AreEqual(new[] { Club }, card.suits);
            Assert.AreEqual(Club, (card.displaySuits ?? card.suits)[0]);
            Assert.IsTrue(CardRuleManager.CanConnect(target, card));
            Assert.IsTrue(CardsManager.Instance.MoveCards(dragged, source, false));
            Assert.AreEqual(Club, card.suits[0]);
            Assert.AreEqual(CardSuitConst.Transform, def.suits[0]);
        }
        finally
        {
            columns.RemoveRange(source, 3);
        }
    }

    [TestCase(7, CardRankConst.Transform, false, 6)]
    [TestCase(CardRankConst.Ignore, 5, false, 5)]
    [TestCase(1, CardRankConst.Transform, true, CardRankConst.Transform)]
    [TestCase(1, 5, true, 5)]
    public void PocketPlacementTransformsSuitIndependentlyOfRank(int targetRank, int rank, bool container, int resultRank)
    {
        var target = FaceUp(Heart, targetRank);
        target.SetAttribute(E_CardAttributeEnum.Container, container);
        var card = FaceUp(CardSuitConst.Transform, rank);
        card.displaySuits = card.suits;
        var store = CardsStore.Instance;
        int column = store.columns.Count, pocket = store.pockets.Count;
        store.columns.Add(new List<CardData> { target });
        store.pockets.Add(card);
        try
        {
            Assert.IsTrue(CardRuleManager.Instance.CanMoveFromPocket(pocket, column, out _, out var suit));
            Assert.AreEqual(Heart, suit);
            Assert.AreEqual(CardSuitConst.Transform, card.suits[0]);
            Assert.IsTrue(CardsManager.Instance.MoveFromPocket(pocket, column));
            Assert.AreEqual(Heart, card.suits[0]);
            Assert.AreEqual(Heart, (card.displaySuits ?? card.suits)[0]);
            Assert.AreEqual(resultRank, card.ranks[0]);
        }
        finally
        {
            store.columns.RemoveAt(column);
            store.pockets.RemoveAt(pocket);
        }
    }

    [Test]
    public void EmptyColumnAndSuitlessTargetLeaveSuitAvailableForLaterPlacement()
    {
        var card = FaceUp(CardSuitConst.Transform, 5);
        var noSuit = CardFactory.Create(null, new[] { 6 });
        noSuit.isFaceUp = true;
        var columns = CardsStore.Instance.columns;
        int source = columns.Count;
        columns.Add(new List<CardData> { FaceUp(Spade, 6), card });
        columns.Add(new List<CardData>());
        columns.Add(new List<CardData> { noSuit });
        try
        {
            var dragged = new List<CardData> { card };
            Assert.IsTrue(CardsManager.Instance.MoveCards(dragged, source + 1, false));
            Assert.AreEqual(CardSuitConst.Transform, card.suits[0]);
            Assert.IsTrue(CardsManager.Instance.MoveCards(dragged, source + 2, false));
            Assert.AreEqual(CardSuitConst.Transform, card.suits[0]);
            Assert.IsTrue(CardsManager.Instance.MoveCards(dragged, source, false));
            Assert.AreEqual(Spade, card.suits[0]);
        }
        finally
        {
            columns.RemoveRange(source, 3);
        }
    }

    [Test]
    public void UnresolvedSuitsCannotConnectOrCompleteASequence()
    {
        var column = new List<CardData>();
        for (int rank = 13; rank >= 1; rank--) column.Add(FaceUp(CardSuitConst.Transform, rank));
        Assert.IsFalse(CardRuleManager.HasCommonSuit(column[0], column[1]));
        Assert.IsFalse(CardRuleManager.CanConnect(column[0], column[1]));
        Assert.IsNull(CardRuleManager.Instance.GetCompletedSequence(column));
    }

    [Test]
    public void TransformedSuitAndMatchingSecondaryRankCompleteASequence()
    {
        var column = new List<CardData>();
        for (int rank = 13; rank >= 1; rank--)
            column.Add(rank == 5 ? FaceUp(CardSuitConst.Transform, 2, 5, 8) : FaceUp(Club, rank));
        var card = column[8];
        Assert.IsNull(CardRuleManager.Instance.GetCompletedSequence(column));
        card.ApplyTransformation(null, Club);
        var (suits, ranks) = CardDisplayHelper.ResolveFaceUp(card, column[7]);
        Assert.AreEqual(Club, suits[0]);
        Assert.AreEqual(5, ranks[0]);
        CollectionAssert.AreEqual(column, CardRuleManager.Instance.GetCompletedSequence(column));
    }

    [TestCase("220081", E_CardPreSetTypeEnum.Multi, 0, 1)]
    [TestCase("220082", E_CardPreSetTypeEnum.Multi, 1, 1)]
    [TestCase("220083", E_CardPreSetTypeEnum.Multi, 2, 1)]
    [TestCase("220084", E_CardPreSetTypeEnum.Multi, 3, 1)]
    [TestCase("220085", E_CardPreSetTypeEnum.Multi, -9, 2)]
    [TestCase("230009", E_CardPreSetTypeEnum.MultiSuit, -9, 1)]
    [TestCase("230010", E_CardPreSetTypeEnum.MultiSuit, -9, 2)]
    [TestCase("230011", E_CardPreSetTypeEnum.MultiSuit, -9, 3)]
    public void ShopTransformPresetsResolveOnlyTheOtherValue(string id, E_CardPreSetTypeEnum type, int slot, int count)
    {
        var preset = CardHelper.Get(id);
        Assert.IsNotNull(preset, id);
        Assert.AreEqual((int)type, preset.Type);
        Assert.Greater(preset.Weight, 0);
        Assert.IsTrue(CardHelper.TryToDef(preset, out var def, out string error), error);

        bool transformRank = type == E_CardPreSetTypeEnum.Multi;
        int transform = transformRank ? CardRankConst.Transform : CardSuitConst.Transform;
        CollectionAssert.AreEqual(new[] { transform }, transformRank ? preset.Rank : preset.Suit);
        CollectionAssert.AreEqual(new[] { transform }, transformRank ? def.ranks : def.suits);
        var slots = transformRank ? preset.Suit : preset.Rank;
        var values = transformRank ? def.suits : def.ranks;
        Assert.AreEqual(count, slots.Count);
        Assert.That(slots, Is.All.EqualTo(slot));
        Assert.AreEqual(count, values.Count);
        CollectionAssert.AllItemsAreUnique(values);
        Assert.That(values, Is.All.InRange(transformRank ? Heart : 1, transformRank ? Club : 13));
        if (slot != -9)
        {
            Assert.Greater(preset.SuitWeight, 0);
            CollectionAssert.AreEqual(slots, values);
        }
    }

    [Test]
    public void DualTransformPresetTakesBothDisplayedValuesOnlyOnce()
    {
        Assert.IsTrue(CardHelper.TryGetDef("220086", out var def, out _));
        var card = CardFactory.Create(def);
        card.isFaceUp = true;
        var above = FaceUp(Club, 7);
        var target = CardFactory.Create(new[] { Heart, Club }, new[] { 2, 6 });
        target.isFaceUp = true;
        (target.displaySuits, target.displayRanks) = CardDisplayHelper.ResolveFaceUp(target, above);
        var columns = CardsStore.Instance.columns;
        int source = columns.Count;
        columns.Add(new List<CardData> { card });
        columns.Add(new List<CardData> { above, target });
        columns.Add(new List<CardData> { FaceUp(Heart, 6) });
        columns.Add(new List<CardData> { FaceUp(Spade, 1) });
        try
        {
            var dragged = new List<CardData> { card };
            Assert.IsFalse(CardsManager.Instance.MoveCards(dragged, source + 3, false));
            Assert.AreEqual(CardRankConst.Transform, card.ranks[0]);
            Assert.AreEqual(CardSuitConst.Transform, card.suits[0]);
            Assert.AreEqual(2, CardTipHelper.Build(card.def, card.attributes, out _).Count);

            Assert.IsTrue(CardsManager.Instance.MoveCards(dragged, source + 1, false));
            CollectionAssert.AreEqual(new[] { Club }, card.suits);
            CollectionAssert.AreEqual(new[] { 5 }, card.ranks);
            Assert.IsEmpty(CardTipHelper.Build(card.def, card.attributes, out _));
            Assert.IsTrue(CardsManager.Instance.MoveCards(dragged, source + 2, false));
            Assert.AreEqual(Club, card.suits[0]);
            Assert.AreEqual(5, card.ranks[0]);
            Assert.AreEqual(CardSuitConst.Transform, def.suits[0]);
            Assert.AreEqual(CardRankConst.Transform, def.ranks[0]);
        }
        finally
        {
            columns.RemoveRange(source, 4);
        }
    }

    [Test]
    public void TransformTipsUseTheSameTintableHatAsTheCard()
    {
        var def = CardDef.Create(CardSuitConst.Transform, 5);
        var tips = CardTipHelper.Build(def, def.attributes, out _);
        var face = CardFaceHelper.Build(def);
        Assert.IsNotNull(face.MainSuit);
        Assert.AreEqual(face.MainSuit, tips[0].Icon);
        Assert.AreEqual(face.SuitColor, tips[0].IconColor);
        Assert.AreEqual(1f, face.RankScale);
        Assert.AreEqual(0.9f, tips[0].IconScale);

        var rank = CardDef.Create(new[] { Heart, Club }, new[] { CardRankConst.Transform });
        var ink = CardFaceHelper.GetRankColor(new[] { Club, Heart });
        var rankTips = CardTipHelper.Build(rank, rank.attributes, out _, ink);
        Assert.AreEqual(face.MainSuit, rankTips[0].Icon);
        Assert.AreEqual(ink, rankTips[0].IconColor);
        Assert.AreEqual(CardFaceHelper.Build(rank).RankScale, rankTips[0].IconScale);
        Assert.IsNull(rankTips[1].IconScale);
        Assert.IsNull(rankTips[1].IconColor);
    }

    [Test]
    public void TransformValuesOverrideOrdinaryAndRandomSlotsButDoNotHideInvalidValues()
    {
        var preset = new CardPreSetConfig
        {
            Rank = new List<int> { -9, CardRankConst.Transform, 7 },
            Suit = new List<int> { Heart, CardSuitConst.Transform, -9 }
        };
        Assert.IsTrue(CardHelper.TryToDef(preset, out var def, out string error), error);
        CollectionAssert.AreEqual(new[] { CardRankConst.Transform }, def.ranks);
        CollectionAssert.AreEqual(new[] { CardSuitConst.Transform }, def.suits);
        preset.Suit.Add(4);
        Assert.IsFalse(CardHelper.TryToDef(preset, out _, out _));
        preset.Suit.Remove(4);
        preset.Rank.Add(14);
        Assert.IsFalse(CardHelper.TryToDef(preset, out _, out _));
    }
}
