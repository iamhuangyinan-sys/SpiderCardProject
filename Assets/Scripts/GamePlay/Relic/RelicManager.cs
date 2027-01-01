using System.Collections.Generic;
using Framework.Event;
using Framework.Mgr;

public class RelicManager : ManagerBase<RelicManager>
{
    public IReadOnlyList<RelicState> Relics => RelicStore.Instance.relics;

    public bool Add(E_RelicEnum id)
    {
        if (Has(id) || RelicHelper.GetConfig(id) == null) return false;

        RelicStore.Instance.relics.Add(new RelicState(id, 0));
        NotifyChanged();
        return true;
    }

    public bool Has(E_RelicEnum id) => FindIndex(id) >= 0;

    // 使用次数只属于当前牌桌。刷新遗物栏，不写入整局持有状态。
    internal void RefreshAvailability() => NotifyChanged();

    /// <summary>局中获得遗物。已开桌时当场领一次本关效果，读档不走这个入口。</summary>
    public bool TryGrant(E_RelicEnum id)
    {
        if (!RunManager.Instance.HasStarted || CardsManager.Instance.IsSettling || !Add(id)) return false;
        if (CardsManager.Instance.IsPlaying) ApplyLevelBonus(id);
        CardGameModule.Instance.SaveRun();
        return true;
    }

    internal void ApplyLevelBonuses()
    {
        foreach (var relic in Relics) ApplyLevelBonus(relic.Id);
    }

    private static void ApplyLevelBonus(E_RelicEnum id)
    {
        switch (id)
        {
            case E_RelicEnum.CatEye:
                BuffManager.Instance.Add(E_BuffEnum.Peek, 2);
                break;
            case E_RelicEnum.MorningStar:
                BuffManager.Instance.Add(E_BuffEnum.FreeDrag);
                break;
        }
    }

    public int GetCount(E_RelicEnum id)
    {
        int index = FindIndex(id);
        return index >= 0 ? Relics[index].Count : 0;
    }

    public bool SetCount(E_RelicEnum id, int count)
    {
        if (count < 0 || RelicHelper.GetConfig(id)?.IsCount != true) return false;

        var relics = RelicStore.Instance.relics;
        int index = FindIndex(id);
        if (index < 0 || relics[index].Count == count) return false;

        relics[index] = new RelicState(id, count);
        NotifyChanged();
        return true;
    }

    public bool Remove(E_RelicEnum id)
    {
        int index = FindIndex(id);
        if (index < 0) return false;

        RelicStore.Instance.relics.RemoveAt(index);
        NotifyChanged();
        return true;
    }

    internal void ResetForNewRun(E_RelicEnum? initialRelic)
    {
        var relics = RelicStore.Instance.relics;
        if (relics.Count == 0 && !initialRelic.HasValue) return;

        relics.Clear();
        if (initialRelic.HasValue) relics.Add(new RelicState(initialRelic.Value, 0));
        NotifyChanged();
    }

    internal void ExportTo(RunSaveData data)
    {
        data.relics = new List<RelicState>(Relics);
    }

    internal void ImportFrom(RunSaveData data)
    {
        var relics = RelicStore.Instance.relics;
        relics.Clear();

        if (data.relics != null)
        {
            foreach (var state in data.relics)
            {
                var config = RelicHelper.GetConfig(state.Id);
                if (config == null || Has(state.Id)) continue;

                int count = config.IsCount ? System.Math.Max(0, state.Count) : 0;
                relics.Add(new RelicState(state.Id, count));
            }
        }

        NotifyChanged();
    }

    private static int FindIndex(E_RelicEnum id) => RelicStore.Instance.relics.FindIndex(state => state.Id == id);

    private static void NotifyChanged() => EventManager.Instance.Dispatch(E_EventEnum.OnRelicChanged);
}
