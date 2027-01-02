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
        var levels = LevelStore.Instance;
        var relics = RelicManager.Instance;
        const E_RelicEnum tray = E_RelicEnum.FourLeafTray;
        Assert.IsFalse(Application.isPlaying || RunManager.Instance.HasStarted || shop.IsPending || relics.Has(tray));
        Assert.IsEmpty(shop.Goods);
        Assert.IsNull(levels.map);
        var level = new RunLevelData { Id = "01030101", LevelType = (int)type, RandomEventId = eventId };
        levels.allLevels.Add(level.Id, level);
        levels.map = new RunMapData { seed = -415 };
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

            // 从同一个节点重新生成，去掉第四格时前三个选项也应完全一致。
            shop.ResetForNewRun();
            if (ownTray) Assert.IsTrue(relics.Remove(tray));
            shop.Prepare(level.Id);
            CollectionAssert.AreEqual(offered.Take(3), shop.Goods.Select(g => (g.def, g.FinalPrice)));
        }
        finally
        {
            shop.ResetForNewRun();
            levels.allLevels.Remove(level.Id);
            levels.map = null;
            if (ownTray && relics.Has(tray)) relics.Remove(tray);
        }
    }
}
