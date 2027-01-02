using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class CardTableRandomTests
{
    private const string LevelId = "03040201";

    private static CardTableRandom Enter(int seed, string levelId = LevelId)
    {
        Assert.IsFalse(Application.isPlaying || RunManager.Instance.HasStarted);
        var levels = LevelStore.Instance;
        var previous = levels.map;
        try
        {
            levels.map = new RunMapData { seed = seed };
            return CardTableRandom.ForLevel(levelId);
        }
        finally
        {
            levels.map = previous;
        }
    }

    private static List<CardData> Deck() =>
        Enumerable.Range(0, 52).Select(i => CardFactory.Create(i / 13, 1 + i % 13)).ToList();

    private static CardDef[] OpenElite(CardTableRandom random)
    {
        var deck = Deck();
        random.ShuffleOpening(deck);
        var pile = new Stack<CardData>(deck);
        var original = pile.ToArray();
        for (int i = 0; i < 3; i++)
        {
            Assert.IsTrue(random.TryCreateEventCard("710011", out var def));
            Assert.AreEqual(E_FlipSkillEnum.ForceDeal, def.flipSkill);
            random.InsertIntoDrawPile(pile, CardFactory.Create(def));
        }
        Assert.AreEqual(55, pile.Count);
        CollectionAssert.AreEqual(original, pile.Where(c => c.flipSkill == E_FlipSkillEnum.None));
        return pile.Select(c => c.def).ToArray();
    }

    [TestCase(0)]
    [TestCase(-731)]
    [TestCase(int.MaxValue)]
    public void ReenteringEliteRestoresOpeningCardsAndInsertPositions(int seed)
    {
        var first = OpenElite(Enter(seed));
        CollectionAssert.AreNotEqual(first, OpenElite(Enter(seed, "02040201")));
        CollectionAssert.AreNotEqual(first, OpenElite(Enter(seed ^ 1)));
        CollectionAssert.AreEqual(first, OpenElite(Enter(seed)));
    }

    [Test]
    public void EliteCardsAdvanceOneStreamIndependentOfSkillCardsAndOtherRolls()
    {
        const int seed = 742;
        var table = Enter(seed);
        var expected = RunRandomHelper.Create(seed, int.Parse(LevelId), E_RunRandomEnum.EventCard);
        for (int i = 0; i < 3; i++)
        {
            Assert.IsTrue(table.TryCreateSkillCard("710011", out _));
            table.RollSunk();
            table.ShuffleOpening(Deck());
            Assert.IsTrue(CardHelper.TryGetDef("710011", expected, out var next, out _));
            Assert.IsTrue(table.TryCreateEventCard("710011", out var card));
            Assert.AreEqual(next, card);
        }
    }

    [Test]
    public void RepeatedReshufflesAndSunkRollsStayIndependent()
    {
        var mixed = Enter(-324);
        var sunkOnly = Enter(-324);
        var shuffleOnly = Enter(-324);
        OpenElite(mixed);
        var actual = Deck();
        var expected = Deck();
        for (int round = 0; round < 3; round++)
        {
            for (int i = 0; i < 13; i++) Assert.AreEqual(sunkOnly.RollSunk(), mixed.RollSunk());
            mixed.ShuffleDiscard(actual);
            shuffleOnly.ShuffleDiscard(expected);
            CollectionAssert.AreEqual(expected.Select(c => c.def), actual.Select(c => c.def));
        }
    }
}
