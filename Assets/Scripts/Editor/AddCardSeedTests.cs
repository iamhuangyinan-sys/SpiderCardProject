using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class AddCardSeedTests
{
    [TestCase(0, 0)]
    [TestCase(-731, 1)]
    [TestCase(15, 2)] // 目前第三档是随机包，可同时检查随机类型和候选牌。
    public void OffersAndOpenedCardsMatchAfterRestoringUnopenedOffers(int seed, int index)
    {
        const string levelId = "03040101";
        var levels = LevelStore.Instance;
        var run = RunStore.Instance;
        var shop = AddCardLevelManager.Instance;
        Assert.IsFalse(Application.isPlaying || run.hasStarted);
        Assert.IsNull(levels.map);
        Assert.IsNull(levels.selectedLevelId);
        Assert.IsEmpty(shop.Offers);
        Assert.AreEqual(0, run.coin);

        levels.allLevels.Add(levelId, new RunLevelData { Id = levelId, LevelType = (int)E_LevelTypeEnum.NewCard });
        try
        {
            levels.map = new RunMapData { seed = seed };
            levels.selectedLevelId = levelId;
            shop.Enter(levelId, 3);
            var offers = shop.Offers.Select(o => (o.typeId, o.count, o.price)).ToArray();
            Assert.AreEqual(3, offers.Length);
            if (seed == 15) Assert.AreEqual("20000", offers[index].typeId);
            var before = new RunSaveData { selectedLevelId = levelId, map = levels.map };
            shop.ExportTo(before);
            var restored = JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(before));

            // 保持整局未开始，只在内存中买包，SaveRun 不写本地存档。
            run.coin = offers[index].price;
            Assert.IsTrue(shop.TryBuyOffer(index));
            var cards = shop.Selection.candidates.ToArray();
            Assert.AreEqual(offers[index].count + 1, cards.Length);

            shop.ResetForNewRun();
            shop.Enter("03030201", 3);
            shop.Enter(levelId, 3);
            CollectionAssert.AreEqual(offers, shop.Offers.Select(o => (o.typeId, o.count, o.price)));

            levels.map = restored.map;
            shop.ImportFrom(restored);
            Assert.IsNull(shop.Selection);
            run.coin = offers[index].price;
            Assert.IsTrue(shop.TryBuyOffer(index));
            CollectionAssert.AreEqual(cards, shop.Selection.candidates);
        }
        finally
        {
            shop.ResetForNewRun();
            levels.allLevels.Remove(levelId);
            levels.selectedLevelId = null;
            levels.map = null;
            run.coin = 0;
        }
    }
}
