using System.Collections.Generic;
using Framework.Store;
using UnityEngine;

public class RelicStore : StoreBase<RelicStore>
{
    internal readonly List<RelicState> relics = new();

    protected override void OnDispose() => relics.Clear();
}

[System.Serializable]
public struct RelicState
{
    [SerializeField] private E_RelicEnum id;
    [SerializeField] private int count;

    public E_RelicEnum Id => id;
    public int Count => count;

    public RelicState(E_RelicEnum id, int count)
    {
        this.id = id;
        this.count = count;
    }
}
