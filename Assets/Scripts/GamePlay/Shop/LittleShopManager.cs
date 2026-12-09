using System;
using System.Collections.Generic;
using Framework.Mgr;

public class LittleShopManager : ManagerBase<LittleShopManager>
{
    private static readonly E_CardPreSetTypeEnum[] MixedGoodsTypes =
    {
        E_CardPreSetTypeEnum.Skill,
        E_CardPreSetTypeEnum.Spider,
        E_CardPreSetTypeEnum.Multi,
        E_CardPreSetTypeEnum.MultiSuit,
    };

    private readonly Random random = new();
    public bool IsPending => LittleShopStore.Instance.pending;
    public IReadOnlyList<ShopGoods> Goods => LittleShopStore.Instance.goods;
    protected override void OnInit() { }
    protected override void OnDispose() { }
    public void ResetForNewRun() => LittleShopStore.Instance.Clear();

    // 通关确认时就生成，确保收牌动画途中退出也不会丢失奖励选择。
    public void Prepare(string levelId)
    {
        if (IsPending || string.IsNullOrEmpty(levelId)
            || !LevelStore.Instance.allLevels.TryGetValue(levelId, out var level)
            || level.LevelType == (int)E_LevelTypeEnum.Boss) return;
        var generator = new ShopGoodsGenerator(random, isMapShop: false);
        var store = LittleShopStore.Instance;
        store.goods.Clear();
        store.goods.Add(generator.Draw(E_CardPreSetTypeEnum.Multi));
        store.goods.Add(generator.Draw(E_CardPreSetTypeEnum.MultiSuit));
        store.goods.Add(generator.Draw(MixedGoodsTypes[random.Next(MixedGoodsTypes.Length)]));
        store.pending = true;
    }

    public bool TryBuy(int index)
    {
        if (!IsPending || index < 0 || index >= Goods.Count) return false;
        var goods = Goods[index];
        if (goods.sold || !RunManager.Instance.TrySpend(goods.FinalPrice)) return false;
        RunManager.Instance.AddCardToDeck(goods.def);
        goods.sold = true;
        Finish();
        return true;
    }

    public void Skip()
    {
        if (!IsPending) return;
        Finish();
    }

    private static void Finish()
    {
        LittleShopStore.Instance.pending = false;
        var levelStore = LevelStore.Instance;
        string levelId = levelStore.selectedLevelId;
        if (!string.IsNullOrEmpty(levelId)
            && levelStore.allLevels.TryGetValue(levelId, out var level)
            && level.RandomEventId == RandomEventLevelRules.LittleShop)
        {
            LevelManager.Instance.CompleteLevel(levelId);
            LevelManager.Instance.SettleCompletedLevel();
        }
        CardGameModule.Instance.SaveRun();
    }
    public void ExportTo(RunSaveData data)
    {
        data.littleShopPending = IsPending;
        if (IsPending) data.littleShopGoods.AddRange(Goods);
    }
    public void ImportFrom(RunSaveData data)
    {
        ResetForNewRun();
        if (!data.littleShopPending || data.littleShopGoods == null || data.littleShopGoods.Count != 3) return;
        LittleShopStore.Instance.goods.AddRange(data.littleShopGoods);
        LittleShopStore.Instance.pending = true;
    }
}
