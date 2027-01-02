using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class LittleShopTests
{
    [TestCase(E_LevelTypeEnum.Normal, null, false, 3)]
    [TestCase(E_LevelTypeEnum.Normal, null, true, 4)]
    [TestCase(E_LevelTypeEnum.Elite, null, true, 4)]
    [TestCase(E_LevelTypeEnum.Tutorial, null, true, 4)]
    [TestCase(E_LevelTypeEnum.RandomEvent, RandomEventLevelRules.Combat, true, 4)]
    [TestCase(E_LevelTypeEnum.RandomEvent, RandomEventLevelRules.LittleShop, true, 3)]
    [TestCase(E_LevelTypeEnum.Boss, null, true, 0)]
    public void FourLeafTrayOnlyExtendsCombatRewards(E_LevelTypeEnum type, string eventId, bool ownTray, int count)
    {
        var shop = LittleShopManager.Instance;
        var levels = LevelStore.Instance.allLevels;
        var relics = RelicManager.Instance;
        const E_RelicEnum tray = E_RelicEnum.FourLeafTray;
        Assert.IsFalse(Application.isPlaying || RunManager.Instance.HasStarted || shop.IsPending || relics.Has(tray));
        Assert.IsEmpty(shop.Goods);
        var level = new RunLevelData { Id = "test-reward", LevelType = (int)type, RandomEventId = eventId };
        levels.Add(level.Id, level);
        try
        {
            if (ownTray) Assert.IsTrue(relics.Add(tray));
            shop.Prepare(level.Id);
            Assert.AreEqual(count, shop.Goods.Count);
            Assert.AreEqual(count > 0, shop.IsPending);
            if (count == 0) return;

            if (count == 4)
                Assert.AreNotSame(shop.Goods[2], shop.Goods[3]);

            var offered = shop.Goods.Select(g => (g.def, g.FinalPrice)).ToArray();
            var data = new RunSaveData();
            shop.ExportTo(data);
            shop.ImportFrom(JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(data)));
            Assert.IsTrue(shop.IsPending);
            shop.Prepare(level.Id);
            CollectionAssert.AreEqual(offered, shop.Goods.Select(g => (g.def, g.FinalPrice)));
            Assert.IsFalse(shop.TryBuy(count));
        }
        finally
        {
            shop.ResetForNewRun();
            levels.Remove(level.Id);
            if (ownTray) relics.Remove(tray);
        }
    }
}
