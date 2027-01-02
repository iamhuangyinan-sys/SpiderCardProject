using System;
using System.Collections.Generic;
using Framework.Event;
using Framework.Mgr;
using UnityEngine;

public sealed class AddCardLevelManager : ManagerBase<AddCardLevelManager>
{
    private const int OfferCount = 3;
    private const double MinPriceFactor = 0.9;
    private const double PriceFactorRange = 0.2;

    // 第三档使用剩余概率，三个大关分别为 5%、15%、55%。
    private static readonly (int Single, int Double)[] CountWeights =
    {
        (75, 20), (30, 55), (15, 30),
    };

    public IReadOnlyList<AddCardOffer> Offers => AddCardLevelStore.Instance.offers;
    public AddCardRewardSelection Selection => AddCardLevelStore.Instance.selection;

    protected override void OnInit() { }
    protected override void OnDispose() { }
    public void ResetForNewRun() => AddCardLevelStore.Instance.Clear();

    public void Enter(string levelId, int chapter)
    {
        var store = AddCardLevelStore.Instance;
        if (store.levelId == levelId) return;

        store.Clear();
        store.levelId = levelId;

        var types = ConfigHelper.GetAll<AddCardTypeConfig>();
        if (types.Count < OfferCount)
        {
            Debug.LogError("[AddCardLevel] 可用的加牌类型不足三个");
            return;
        }

        types.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        var random = RunRandomHelper.ForLevel(levelId, E_RunRandomEnum.AddCardOffer);
        var (single, two) = CountWeights[chapter - 1];
        for (int i = 0; i < OfferCount; i++)
        {
            int index = random.Next(types.Count);
            var type = types[index];
            types.RemoveAt(index);

            int roll = random.Next(100);
            int count = roll < single ? 1 : roll < single + two ? 2 : 3;
            double factor = MinPriceFactor + random.NextDouble() * PriceFactorRange;
            int price = (int)Math.Round(type.Price * count * factor, MidpointRounding.AwayFromZero);
            var relics = RelicManager.Instance;
            bool hasVoucher = type.Id switch
            {
                AddCardRewardGenerator.MultipleRankTypeId => relics.Has(E_RelicEnum.MultipleRankVoucher),
                AddCardRewardGenerator.MultipleSuitTypeId => relics.Has(E_RelicEnum.MultipleSuitVoucher),
                _ => false,
            };
            if (hasVoucher) price = RelicHelper.ApplyCardVoucherDiscount(price);
            store.offers.Add(new AddCardOffer { typeId = type.Id, count = count, price = price });
        }
    }

    public bool TryBuyOffer(int index)
    {
        var store = AddCardLevelStore.Instance;
        if (!IsCurrentLevel(store) || store.selection != null || index < 0 || index >= Offers.Count) return false;

        var offer = Offers[index];
        var run = RunManager.Instance;
        if (!run.IsEnough(offer.price)) return false;
        // 续玩可以直接从已保存的报价进入开包，不能依赖生成报价时抽了多少次。
        var random = RunRandomHelper.ForLevel(store.levelId, E_RunRandomEnum.AddCardPack, index);
        if (!AddCardRewardGenerator.TryGenerate(offer.typeId, offer.count + 1, random, out var candidates)) return false;

        store.selection = new AddCardRewardSelection { offerIndex = index, candidates = candidates };
        if (!run.TrySpend(offer.price))
        {
            store.selection = null;
            return false;
        }
        CardGameModule.Instance.SaveRun();
        return true;
    }

    public bool TryClaim(int index)
    {
        var store = AddCardLevelStore.Instance;
        var selection = store.selection;
        if (!IsCurrentLevel(store) || selection == null || selection.Remaining <= 0
            || index < 0 || index >= selection.candidates.Count || selection.claimedIndices.Contains(index)) return false;

        RunManager.Instance.AddCardToDeck(selection.candidates[index]);
        selection.claimedIndices.Add(index);
        if (selection.Remaining == 0) CompleteLevel(store);
        else CardGameModule.Instance.SaveRun();
        return true;
    }

    public void Skip()
    {
        var store = AddCardLevelStore.Instance;
        if (!IsCurrentLevel(store)) return;

        CompleteLevel(store);
        EventManager.Instance.Dispatch(E_EventEnum.OnAddCardClosed);
    }

    private static bool IsCurrentLevel(AddCardLevelStore store) =>
        !string.IsNullOrEmpty(store.levelId) && LevelStore.Instance.selectedLevelId == store.levelId;

    private static void CompleteLevel(AddCardLevelStore store)
    {
        string levelId = store.levelId;
        store.Clear();
        LevelManager.Instance.CompleteLevel(levelId);
        LevelManager.Instance.SettleCompletedLevel();
        CardGameModule.Instance.SaveRun();
    }

    public void ExportTo(RunSaveData data)
    {
        if (data.selectedLevelId != AddCardLevelStore.Instance.levelId) return;
        data.addCardOffers.AddRange(Offers);
        data.addCardSelection = Selection;
    }

    public void ImportFrom(RunSaveData data)
    {
        var store = AddCardLevelStore.Instance;
        store.Clear();
        if (data.addCardOffers == null || data.addCardOffers.Count != OfferCount
            || string.IsNullOrEmpty(data.selectedLevelId)
            || !LevelStore.Instance.allLevels.TryGetValue(data.selectedLevelId, out var level)
            || !LevelTypeRules.UsesAddCard(level)) return;

        var typeIds = new HashSet<string>();
        foreach (var offer in data.addCardOffers)
        {
            if (offer == null || offer.count is < 1 or > 3 || offer.price < 0
                || string.IsNullOrEmpty(offer.typeId) || ConfigHelper.Get<AddCardTypeConfig>(offer.typeId) == null
                || !typeIds.Add(offer.typeId)) return;
        }

        store.levelId = data.selectedLevelId;
        store.offers.AddRange(data.addCardOffers);

        var selection = data.addCardSelection;
        if (selection == null || selection.offerIndex < 0 || selection.offerIndex >= Offers.Count
            || selection.candidates == null || selection.candidates.Count != Offers[selection.offerIndex].count + 1
            || selection.claimedIndices == null || selection.Remaining <= 0) return;

        var cards = new HashSet<CardDef>();
        foreach (var card in selection.candidates)
            if (!card.IsValid || !cards.Add(card)) return;
        var claimed = new HashSet<int>();
        foreach (int index in selection.claimedIndices)
            if (index < 0 || index >= selection.candidates.Count || !claimed.Add(index)) return;
        store.selection = selection;
    }
}
