using System.Collections.Generic;
using Framework.Store;

/// <summary>
/// 一整局游戏（一大局：从第一层开始到通关）的玩家资产数据
///
/// 注意：作用域是「一大局」，不是跨局长期资产；开始新的一大局时清零。
/// </summary>
public class RunStore : StoreBase<RunStore>
{
    /// <summary>已确认初始牌组或成功读档，允许保存本局。</summary>
    public bool hasStarted;
    public string difficultyId;

    /// <summary>初始牌组和跨大关选择确定的主要花色。</summary>
    public readonly List<E_CardSuitEnum> mainSuits = new();

    /// <summary>本局金币</summary>
    public int coin;

    /// <summary>本局牌组（牌定义列表，同一张出现多次即多份）</summary>
    public readonly List<CardDef> deck = new();

    /// <summary>整局曾在地图商店上架的遗物，离店和跨章均保留。</summary>
    public readonly HashSet<E_RelicEnum> offeredRelics = new();

    protected override void OnInit()
    {
        Reset();
    }

    protected override void OnDispose()
    {
        Reset();
    }

    /// <summary>重置本局资产（开始新的一大局时调用）</summary>
    public void Reset()
    {
        hasStarted = false;
        difficultyId = null;
        mainSuits.Clear();
        coin = 0;
        deck.Clear();
        offeredRelics.Clear();
    }

    /// <summary>通知数据变更（UI 刷新）</summary>
    public void Refresh() => NotifyDataChanged();
}
