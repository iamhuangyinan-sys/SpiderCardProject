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
        var pricing = level.RandomEventId == RandomEventLevelRules.LittleShop
            ? E_ShopPricingEnum.StandaloneLittleShop
            : E_ShopPricingEnum.LevelReward;
        var generator = new ShopGoodsGenerator(pricing);
        var purpose = pricing == E_ShopPricingEnum.LevelReward
            ? E_RunRandomEnum.RewardCard
            : E_RunRandomEnum.LittleShopCard;
        var store = LittleShopStore.Instance;
        store.goods.Clear();
        bool hasExtraChoice = pricing == E_ShopPricingEnum.LevelReward && RelicManager.Instance.Has(E_RelicEnum.FourLeafTray);
        int count = hasExtraChoice ? 4 : 3;
        for (int slot = 0; slot < count; slot++)
        {
            var random = RunRandomHelper.ForLevel(levelId, purpose, slot);
            var type = slot switch
            {
                0 => E_CardPreSetTypeEnum.Multi,
                1 => E_CardPreSetTypeEnum.MultiSuit,
                _ => MixedGoodsTypes[random.Next(MixedGoodsTypes.Length)]
            };
            store.goods.Add(generator.Draw(type, random));
        }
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
        // 保留备货时的选项，续玩不按当前持有的遗物重抽。
        if (!data.littleShopPending || data.littleShopGoods?.Count is not (3 or 4)) return;
        LittleShopStore.Instance.goods.AddRange(data.littleShopGoods);
        LittleShopStore.Instance.pending = true;
    }
}
