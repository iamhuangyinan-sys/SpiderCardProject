using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

public class ShopRelicTests
{
    private sealed class FixedRoll : Random
    {
        private readonly double _value;
        public FixedRoll(double value) => _value = value;
        public override double NextDouble() => _value;
    }

    [Test]
    public void HundredRelicsUseRemainingWeightsAndNeverRepeatUntilExhausted()
    {
        // 首件权重 100，其余各为 1。固定抽中点可验证每次剔除后的新分母。
        var catalog = new SortedDictionary<E_RelicEnum, RelicConfig>();
        for (int i = 0; i < 100; i++)
            catalog.Add((E_RelicEnum)i, new RelicConfig { Price = 80, Weight = i == 0 ? 100 : 1 });

        var seen = new HashSet<E_RelicEnum>();
        var random = new FixedRoll(.5);
        for (int remaining = catalog.Count; remaining > 0; remaining -= 3)
        {
            var goods = ShopRelicGenerator.Draw(random, catalog, seen);
            Assert.AreEqual(Math.Min(remaining, 3), goods.Count);
            if (seen.Count == 0)
                CollectionAssert.AreEqual(new[] { 0, 50, 51 }, goods.Select(g => (int)g.id));
            foreach (var item in goods) Assert.IsTrue(seen.Add(item.id));
        }
        Assert.AreEqual(100, seen.Count);
        Assert.IsEmpty(ShopRelicGenerator.Draw(random, catalog, seen));
    }

    [TestCase(1, .99, 1)]
    [TestCase(49, 0, 45)]
    [TestCase(49, .99999, 53)]
    [TestCase(70, 0, 63)]
    [TestCase(70, .99999, 77)]
    [TestCase(100, .125, 93)]
    [TestCase(int.MaxValue, .99, int.MaxValue)]
    public void PriceRoundsAndStaysWithinTenPercent(int price, double roll, int expected)
    {
        var catalog = new Dictionary<E_RelicEnum, RelicConfig>
        {
            [E_RelicEnum.SpiderVoucher] = new() { Price = 0, Weight = 3 },
            [E_RelicEnum.CatEye] = new() { Price = 100, Weight = 0 },
            [E_RelicEnum.DyeShuttle] = new() { Price = 100, Weight = -1 },
            [E_RelicEnum.MorningStar] = new() { Price = price, Weight = 10 }
        };
        var goods = ShopRelicGenerator.Draw(new FixedRoll(roll), catalog, new());
        Assert.AreEqual(1, goods.Count);
        Assert.AreEqual(E_RelicEnum.MorningStar, goods[0].id);
        Assert.AreEqual(expected, goods[0].price);
    }

    [Test]
    public void SpiderVoucherInsertsOneCardWithoutChangingBaseGoodsOrRelics()
    {
        const string levelId = "02030101";
        var shop = ShopManager.Instance;
        var store = ShopStore.Instance;
        var run = RunStore.Instance;
        var relics = RelicManager.Instance;
        Assert.IsFalse(Application.isPlaying || run.hasStarted || shop.IsInShop);
        Assert.IsEmpty(relics.Relics);
        Assert.IsEmpty(run.offeredRelics);
        Assert.IsNull(LevelStore.Instance.map);

        // 此种子在 02030101 触发蜘蛛券，直接比较插入前后的基础货位。
        LevelStore.Instance.map = new RunMapData { seed = 0 };
        try
        {
            shop.EnterShop(levelId);
            var cards = store.goods.Select(g => (g.def, g.price, g.discount)).ToArray();
            var items = store.relicGoods.Select(g => (g.id, g.price)).ToArray();
            Assert.AreEqual(11, cards.Length);

            shop.ResetForNewRun();
            run.offeredRelics.Clear();
            Assert.IsTrue(relics.Add(E_RelicEnum.SpiderVoucher));
            shop.EnterShop(levelId);
            Assert.AreEqual(12, store.goods.Count);
            CollectionAssert.AreEqual(cards, store.goods.Where((_, i) => i != 3).Select(g => (g.def, g.price, g.discount)));
            CollectionAssert.AreEqual(items, store.relicGoods.Select(g => (g.id, g.price)));
        }
        finally
        {
            shop.ResetForNewRun();
            run.offeredRelics.Clear();
            relics.Remove(E_RelicEnum.SpiderVoucher);
            LevelStore.Instance.map = null;
        }
    }

    [Test]
    public void RestoredShopKeepsPricesAndReservesEvenUnsoldOffersUntilNewRun()
    {
        var shop = ShopManager.Instance;
        var goods = ShopStore.Instance.relicGoods;
        var run = RunManager.Instance;
        var state = RunStore.Instance;
        var relics = RelicManager.Instance;
        Assert.IsFalse(Application.isPlaying || run.HasStarted || shop.IsInShop);
        Assert.IsNull(LevelStore.Instance.map);
        Assert.IsEmpty(relics.Relics);

        var available = new HashSet<E_RelicEnum>();
        foreach (var row in ConfigHelper.GetAll<RelicConfig>())
            if (row.Price > 0 && row.Weight > 0 && RelicHelper.TryGetId(row.Id, out var id))
                available.Add(id);
        Assert.GreaterOrEqual(available.Count, 4);
        var owned = available.First();
        available.Remove(owned);

        try
        {
            LevelStore.Instance.map = new RunMapData { seed = 9173 };
            state.hasStarted = true;
            Assert.IsTrue(relics.Add(owned));
            shop.EnterShop("02010101");
            Assert.AreEqual(3, goods.Count);
            Assert.IsFalse(shop.TryBuyRelic(0));
            Assert.AreEqual(0, run.Coin);
            Assert.AreEqual(1, relics.Relics.Count);
            Assert.IsFalse(goods[0].sold);

            // 已上架后由其他途径获得也不能再次购买。
            run.AddCoin(goods[0].price);
            Assert.IsTrue(relics.Add(goods[0].id));
            Assert.IsFalse(shop.TryBuyRelic(0));
            Assert.AreEqual(goods[0].price, run.Coin);
            Assert.IsFalse(goods[0].sold);

            goods[0].sold = true;
            var saved = new RunSaveData { selectedLevelId = "02010101" };
            run.ExportTo(saved);
            shop.ExportTo(saved);
            var expected = goods.Select(g => (g.id, g.price, g.sold)).ToArray();
            goods[0].sold = false;
            shop.ResetForNewRun();
            state.Reset();
            Assert.IsEmpty(state.offeredRelics);

            var restored = JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(saved));
            run.ImportFrom(restored);
            shop.ImportFrom(restored);
            shop.EnterShop(restored.selectedLevelId);
            CollectionAssert.AreEqual(expected, goods.Select(g => (g.id, g.price, g.sold)));
            CollectionAssert.AreEquivalent(goods.Select(g => g.id), state.offeredRelics);

            var seen = new HashSet<E_RelicEnum>(state.offeredRelics);
            for (int i = 0; i < available.Count; i += 3)
            {
                shop.EnterShop($"02{i / 3 + 2:D2}0101");
                Assert.AreEqual(Math.Min(3, available.Count - seen.Count), goods.Count);
                foreach (var item in goods) Assert.IsTrue(seen.Add(item.id));
            }
            CollectionAssert.AreEquivalent(available, seen);
            Assert.IsEmpty(goods);

            // 单独导出整局资产时也保留未购买的上架记录，覆盖调试跳关路径。
            var jump = new RunSaveData();
            run.ExportTo(jump);
            CollectionAssert.AreEquivalent(seen, jump.offeredRelics);
            Assert.IsEmpty(jump.shopRelicGoods);
        }
        finally
        {
            shop.ResetForNewRun();
            LevelStore.Instance.map = null;
            state.Reset();
            foreach (var relic in relics.Relics.ToArray()) relics.Remove(relic.Id);
        }
    }
}
