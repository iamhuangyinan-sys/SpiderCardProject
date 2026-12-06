using System;
using System.Collections.Generic;
using Framework.Store;

[Serializable]
public sealed class AddCardOffer
{
    public string typeId;
    public int count;
    public int price;
}

[Serializable]
public sealed class AddCardRewardSelection
{
    public int offerIndex;
    public List<CardDef> candidates = new();
    public List<int> claimedIndices = new();

    public int Remaining => candidates.Count - 1 - claimedIndices.Count;
}

public sealed class AddCardLevelStore : StoreBase<AddCardLevelStore>
{
    public string levelId;
    public readonly List<AddCardOffer> offers = new();
    public AddCardRewardSelection selection;

    public void Clear()
    {
        levelId = null;
        offers.Clear();
        selection = null;
    }

    protected override void OnInit() => Clear();
    protected override void OnDispose() => Clear();
}
