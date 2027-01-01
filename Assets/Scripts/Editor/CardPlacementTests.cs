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
    public void ChippedCombPermitsOneEmptyColumnOnEveryManualDeal()
    {
        var rules = CardRuleManager.Instance;
        var store = CardsStore.Instance;
        var relics = RelicManager.Instance;
        var saved = (store.columns, store.drawPile);
        Assert.IsFalse(relics.Has(E_RelicEnum.ChippedComb));
        try
        {
            store.columns = new List<List<CardData>>
            {
                new() { FaceUp(Heart, 8) },
                new() { FaceUp(Spade, 7) }
            };
            store.drawPile = new Stack<CardData>();
            store.drawPile.Push(FaceUp(Club, 5));
            Assert.IsTrue(rules.CanDeal());
            store.columns[1].Clear();
            Assert.IsFalse(rules.CanDeal());
            Assert.IsTrue(relics.Add(E_RelicEnum.ChippedComb));
            Assert.IsTrue(rules.CanDeal());
            store.columns[0].Clear();
            Assert.IsFalse(rules.CanDeal());
            store.columns[1].Add(FaceUp(Club, 4));
            Assert.IsTrue(rules.CanDeal());
            store.drawPile.Clear();
            Assert.IsFalse(rules.CanDeal());
        }
        finally
        {
            (store.columns, store.drawPile) = saved;
            relics.Remove(E_RelicEnum.ChippedComb);
        }
    }

    [Test]
    public void SlitLensPreservesDealOrderAndSortsOnlyTheRemainingCards()
    {
        var relics = RelicManager.Instance;
        var store = CardsStore.Instance;
        var saved = store.drawPile;
        var top = CardFactory.Create(Club, 9);
        var sunk = CardFactory.Create(Spade, 13);
        sunk.SetAttribute(E_CardAttributeEnum.Sunk, true);
        var twin = CardFactory.Create(Spade, 13);
        var low = CardFactory.Create(Heart, 2);
        var high = CardFactory.Create(Heart, 8);
        var last = CardFactory.Create(Club, 7);
        var order = new[] { top, sunk, twin, high, last, low };
        Assert.IsFalse(relics.Has(E_RelicEnum.SlitLens));
        store.drawPile = new Stack<CardData>();
        try
        {
            for (int i = order.Length - 1; i >= 0; i--) store.drawPile.Push(order[i]);
            var cards = CardsManager.Instance;
            var sorted = cards.GetDrawPileCards(out int count);
            Assert.AreEqual(0, count);
            Assert.AreSame(low, sorted[0]);
            Assert.AreSame(top, sorted[sorted.Count - 1]);

            Assert.IsTrue(relics.Add(E_RelicEnum.SlitLens));
            var shown = cards.GetDrawPileCards(out count);
            Assert.AreEqual(3, count);
            CollectionAssert.AreEqual(new[] { top, sunk, twin, low, high, last }, shown);
            CollectionAssert.AreEqual(order, store.drawPile.ToArray());
            Assert.IsTrue(sunk.HasAttribute(E_CardAttributeEnum.Sunk));
            Assert.IsFalse(sunk.isFaceUp);

            for (int i = 0; i < order.Length; i++)
            {
                Assert.AreSame(order[i], store.drawPile.Pop());
                var remaining = cards.GetDrawPileCards(out count);
                Assert.AreEqual(System.Math.Min(3, store.drawPile.Count), count);
                for (int j = 0; j < count; j++) Assert.AreSame(order[i + j + 1], remaining[j]);
            }
        }
        finally
        {
            store.drawPile = saved;
            relics.Remove(E_RelicEnum.SlitLens);
        }
    }

    [Test]
    public void PeekTargetsOnlyTheNextHiddenCardAndFollowsItAfterPrepending()
    {
        var store = CardsStore.Instance;
        var rules = CardRuleManager.Instance;
        int index = store.columns.Count, pocket = store.pockets.Count;
        var column = new List<CardData>();
        store.columns.Add(column);
        store.pockets.Add(null);
        try
        {
            Assert.IsNull(rules.PeekTarget(-1));
            Assert.IsNull(rules.PeekTarget(index));
            column.Add(FaceUp(Heart, 4));
            Assert.IsNull(rules.PeekTarget(index));

            var deeper = CardFactory.Create(Spade, 7);
            var next = CardFactory.Create(Spade, 7);
            column.Insert(0, next);
            column.Insert(0, deeper);
            Assert.AreSame(next, rules.PeekTarget(index));
            next.isPeeked = true;
            column.Insert(0, CardFactory.Create(Club, 8));
            Assert.IsNull(rules.PeekTarget(index));
            Assert.IsFalse(rules.CanDrag(next));
            Assert.IsFalse(rules.CanMoveToPocket(next, pocket));
            Assert.IsFalse(CardFactory.Create(next.def).isPeeked);

            next.isFaceUp = true;
            next.isPeeked = false;
            Assert.AreSame(deeper, rules.PeekTarget(index));
        }
        finally
        {
            store.columns.RemoveAt(index);
            store.pockets.RemoveAt(pocket);
        }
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

    private static void WithPocketRelics(E_RelicEnum[] ids, System.Action<CardsStore, CardsManager> test)
    {
        var cards = CardsManager.Instance;
        var store = CardsStore.Instance;
        var relics = RelicManager.Instance;
        Assert.IsFalse(cards.IsPlaying);
        foreach (var id in ids) Assert.IsFalse(relics.Has(id));
        var original = (store.columns, store.pockets, store.drawPile, store.discardPile);
        try
        {
            store.columns = new List<List<CardData>>();
            store.pockets = new List<CardData>();
            store.drawPile = new Stack<CardData>();
            store.discardPile = new List<CardData>();
            store.Clear();
            foreach (var id in ids) Assert.IsTrue(relics.Add(id));
            test(store, cards);
        }
        finally
        {
            store.Clear();
            (store.columns, store.pockets, store.drawPile, store.discardPile) = original;
            foreach (var id in ids) relics.Remove(id);
        }
    }

    [Test]
    public void WaxedGlovesSpendOnlyOnCommittedPoisonedBlankAndResetNextLevel()
    {
        const E_RelicEnum gloves = E_RelicEnum.WaxedGloves;
        WithPocketRelics(new[] { gloves }, (store, cards) =>
        {
            var rules = CardRuleManager.Instance;
            Assert.IsTrue(CardHelper.TryGetDef("710002", out var def, out _));
            var blank = CardFactory.Create(def);
            store.columns[0].Add(blank);
            Assert.IsFalse(rules.CanMoveToPocket(blank, 0));
            blank.isFaceUp = true;
            Assert.IsTrue(rules.CanMoveToPocket(blank, 0));
            Assert.IsTrue(rules.CanMoveToPocket(blank, 1));
            Assert.IsFalse(store.IsRelicUsed(gloves));

            // 被压住、目标已占用、普通牌入包和换包都不耗手套。
            var cover = FaceUp(Heart, 8);
            store.columns[0].Add(cover);
            cards.MoveToPocket(blank, 0);
            Assert.IsNull(store.pockets[0]);
            cards.MoveToPocket(cover, 0);
            cards.MoveToPocket(blank, 0);
            Assert.AreSame(cover, store.pockets[0]);
            cards.SwapPockets(0, 1);
            Assert.IsFalse(store.IsRelicUsed(gloves));

            cards.MoveToPocket(blank, 0);
            Assert.AreSame(blank, store.pockets[0]);
            Assert.IsTrue(store.IsRelicUsed(gloves));
            cards.SwapPockets(0, 1);
            Assert.AreSame(blank, store.pockets[1]);
            Assert.IsTrue(cards.MoveFromPocket(0, 1));
            Assert.IsFalse(cards.MoveFromPocket(1, 1)); // 空白牌不能压到普通 8 上
            Assert.IsTrue(cards.MoveFromPocket(1, 0));
            Assert.IsTrue(blank.HasAttribute(E_CardAttributeEnum.Poison));
            Assert.IsFalse(rules.CanMoveToPocket(blank, 1));

            var second = CardFactory.Create(def);
            second.isFaceUp = true;
            store.columns[1].Add(second);
            cards.MoveToPocket(second, 1);
            Assert.IsNull(store.pockets[1]);
            store.Clear();
            Assert.IsFalse(store.IsRelicUsed(gloves));
            store.columns[0].Add(second);
            cards.MoveToPocket(second, 1);
            Assert.AreSame(second, store.pockets[1]);
        });
    }

    [Test]
    public void PoisonedSingleSuitCanUseGlovesAndDyeShuttleTogether()
    {
        WithPocketRelics(new[] { E_RelicEnum.WaxedGloves, E_RelicEnum.DyeShuttle }, (store, cards) =>
        {
            var card = FaceUp(Spade, 7);
            card.SetAttribute(E_CardAttributeEnum.Poison, true);
            store.columns[0].Add(card);
            cards.MoveToPocket(card, 0);
            Assert.IsTrue(store.IsRelicUsed(E_RelicEnum.WaxedGloves));
            Assert.IsTrue(store.IsRelicUsed(E_RelicEnum.DyeShuttle));
            Assert.IsTrue(card.HasPendingDye);
            store.columns[1].Add(FaceUp(Heart, 8));
            Assert.IsTrue(cards.MoveFromPocket(0, 1));
            CollectionAssert.AreEquivalent(new[] { Spade, Heart }, card.suits);
            Assert.IsTrue(card.HasAttribute(E_CardAttributeEnum.Poison));
        });
    }

    [Test]
    public void DyeShuttleTriggersOncePerLevelAcrossAllPockets()
    {
        WithPocketRelics(new[] { E_RelicEnum.DyeShuttle }, (store, cards) =>
        {
            var poisoned = FaceUp(Spade, 7);
            poisoned.SetAttribute(E_CardAttributeEnum.Poison, true);
            store.columns[0].Add(poisoned);
            cards.MoveToPocket(poisoned, 0);
            Assert.IsNull(store.pockets[0]);
            Assert.IsFalse(store.IsRelicUsed(E_RelicEnum.WaxedGloves));
            Assert.IsFalse(store.IsRelicUsed(E_RelicEnum.DyeShuttle));

            var ineligible = new[] {
                FaceUp(Spade, CardRankConst.Ignore), FaceUp(Spade, CardRankConst.Wild),
                FaceUp(Spade, CardRankConst.Transform), FaceUp(CardSuitConst.Transform, 7),
                FaceUp(Spade, 7, 8), CardFactory.Create(new[] { Heart, Club }, new[] { 7 }),
                CardFactory.Create(CardDef.Create(new[] { Spade }, new[] { 7 }, E_PlaceSkillEnum.Copy)),
                CardFactory.Create(CardDef.Create(new[] { Spade }, new[] { 7 }, flipSkill: E_FlipSkillEnum.AddDrag))
            };
            foreach (var other in ineligible)
            {
                other.isFaceUp = true;
                store.columns[0].Add(other);
                cards.MoveToPocket(other, 0);
                Assert.AreSame(other, store.pockets[0]);
                Assert.IsFalse(other.HasPendingDye);
                store.pockets[0] = null;
            }

            poisoned.SetAttribute(E_CardAttributeEnum.Poison, false);
            cards.MoveToPocket(poisoned, 0);
            Assert.IsTrue(poisoned.HasPendingDye);
            var second = FaceUp(Heart, 9);
            store.columns[0].Add(second);
            cards.MoveToPocket(second, 1);
            Assert.AreSame(second, store.pockets[1]);
            Assert.IsFalse(second.HasPendingDye);

            cards.SwapPockets(0, 1);
            Assert.IsTrue(poisoned.HasPendingDye);
            Assert.IsFalse(second.HasPendingDye);
            store.columns[1].Add(FaceUp(Heart, 8));
            Assert.IsTrue(cards.MoveFromPocket(1, 1));
            Assert.IsFalse(poisoned.HasPendingDye);
            CollectionAssert.AreEquivalent(new[] { Spade, Heart }, poisoned.suits);
            var third = FaceUp(Club, 2);
            store.columns[0].Add(third);
            cards.MoveToPocket(third, 1);
            Assert.AreSame(third, store.pockets[1]);
            Assert.IsFalse(third.HasPendingDye);

            store.Clear();
            store.columns[0].Add(second);
            cards.MoveToPocket(second, 1);
            Assert.IsTrue(second.HasPendingDye);
            store.columns[0].Add(third);
            cards.MoveToPocket(third, 0);
            Assert.AreSame(third, store.pockets[0]);
            Assert.IsFalse(third.HasPendingDye);
        });
    }

    [Test]
    public void DyeShuttlePreviewsTheMainSuitAndCopiesOnlyCommittedSuits()
    {
        WithPocketRelics(new[] { E_RelicEnum.DyeShuttle }, (store, cards) =>
        {
            var def = CardDef.Create(Spade, 7);
            var card = CardFactory.Create(def);
            card.isFaceUp = true;
            card.displaySuits = card.suits;
            store.columns[0].Add(card);
            cards.MoveToPocket(card, 0);
            var face = CardFaceHelper.Build(card);
            Assert.AreEqual(CardResManager.Instance.GetSuitSprite(Spade), face.MainSuit);
            Assert.AreEqual(CardResManager.Instance.GetSuitSprite(CardSuitConst.Transform), face.ExtraSuits[0]);

            var target = CardFactory.Create(new[] { Heart, Club }, new[] { 8 });
            target.isFaceUp = true;
            (target.displaySuits, target.displayRanks) = CardDisplayHelper.ResolveFaceUp(target, FaceUp(Club, 9));
            store.columns[1].Add(target);
            var copy = FaceUp(Heart, 1);
            Assert.IsTrue(CardRuleManager.Instance.CanMoveFromPocket(0, 1, out _, out var suit));
            Assert.AreEqual(Club, suit);
            Assert.IsFalse(CardRuleManager.CanConnect(target, card));
            copy.CopyFrom(card);
            Assert.IsFalse(copy.HasPendingDye);
            CollectionAssert.AreEqual(new[] { Spade }, copy.suits);

            Assert.IsTrue(cards.MoveFromPocket(0, 1));
            Assert.IsFalse(card.HasPendingDye);
            Assert.IsTrue(CardRuleManager.CanConnect(target, card));
            Assert.IsTrue(CardRuleManager.CanConnect(card, FaceUp(Spade, 6)));
            Assert.IsTrue(CardRuleManager.CanConnect(card, FaceUp(Club, 6)));
            CollectionAssert.AreEqual(new[] { Spade, Club }, card.suits);
            CollectionAssert.AreEqual(new[] { 7 }, card.ranks);
            CollectionAssert.AreEqual(new[] { Spade }, def.suits);
            copy.CopyFrom(card);
            CollectionAssert.AreEqual(card.suits, copy.suits);
            Assert.AreNotSame(card.suits, copy.suits);
        });
    }

    [Test]
    public void DyeShuttleWaitsForALegalDifferentSuitAndCanMatchASpider()
    {
        WithPocketRelics(new[] { E_RelicEnum.DyeShuttle }, (store, cards) =>
        {
            var card = FaceUp(Spade, 7);
            var moving = new List<CardData> { card };
            store.columns[0].Add(card);
            cards.MoveToPocket(card, 0);
            var container = FaceUp(Heart, 9);
            store.columns[1].Add(container);
            Assert.IsFalse(cards.MoveFromPocket(0, 1));
            container.SetAttribute(E_CardAttributeEnum.Container, true);
            Assert.IsTrue(cards.MoveFromPocket(0, 1));
            Assert.IsTrue(cards.MoveCards(moving, 0, false));
            store.columns[2].Add(FaceUp(Spade, 8));
            Assert.IsTrue(cards.MoveCards(moving, 2, false));
            var suitless = CardFactory.Create(null, new[] { 8 });
            suitless.isFaceUp = true;
            store.columns[3].Add(suitless);
            Assert.IsTrue(cards.MoveCards(moving, 3, false));
            Assert.IsTrue(card.HasPendingDye);

            store.columns[0].Add(FaceUp(Heart, CardRankConst.Ignore));
            Assert.IsTrue(cards.MoveCards(moving, 0, false));
            CollectionAssert.AreEqual(new[] { Heart, Spade }, card.suits);
            Assert.IsFalse(card.HasPendingDye);
            var sequence = new List<CardData>();
            for (int rank = 13; rank > 0; rank--) sequence.Add(rank == 7 ? card : FaceUp(Heart, rank));
            CollectionAssert.AreEqual(sequence, CardRuleManager.Instance.GetCompletedSequence(sequence));
            sequence[^1] = FaceUp(Spade, 1);
            Assert.IsNull(CardRuleManager.Instance.GetCompletedSequence(sequence));
        });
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
