using System.Collections.Generic;

/// <summary>
/// 一大局游戏的存档数据 —— 整局的金币、牌组、关卡进度与商店状态
///
/// 关卡进度记录当前大关、路线和进行中的关卡 id：
///   进行中的那一关只存关卡 id，牌局本身不存，重进后从头开始这一关。
///   通关信息不单独存 —— 由「选择顺序 + 是否还在关卡中」推导（见 LevelStore.LastClearedLevelId）
/// </summary>
[System.Serializable]
public class RunSaveData
{
    public string difficultyId;
    /// <summary>初始牌组和跨大关选择确定的主要花色。</summary>
    public List<E_CardSuitEnum> mainSuits = new();
    public List<RelicState> relics = new();
    /// <summary>包括没买的遗物。即使当前不在商店，也要保存上架历史。</summary>
    public List<E_RelicEnum> offeredRelics = new();

    /// <summary>完整地图快照，续玩必须具备有效地图。</summary>
    public RunMapData map;
    public int currentChapter;
    public int pendingLevelReward;
    /// <summary>本局金币</summary>
    public int coin;

    /// <summary>本局牌组（牌定义列表，同一张出现多次即多份）</summary>
    public List<CardDef> deck = new();

    /// <summary>
    /// 玩家选择过的关卡 id（按选择顺序追加，含正在打的那一关）：
    ///   同一大关内的相邻两项用于标记地图上走过的连线。
    ///   最后一项 = 当前正在打的关；已通关则 = 最后通关的关
    /// </summary>
    public List<string> chosenLevelIds = new();

    /// <summary>进行中的关卡 id（空 = 停在选关界面）—— 重进后直接重开这一关</summary>
    public string selectedLevelId;

    /// <summary>进行中的是商店关时的商品（含 sold，防止退出重进刷商品）</summary>
    public List<ShopGoods> shopGoods = new();
    public List<ShopRelicGoods> shopRelicGoods = new();

    /// <summary>进行中的商店关已用的删牌次数（退出重进要保持一样，不能洗回来）</summary>
    public int shopDeleteCount;
    public bool littleShopPending;
    public List<ShopGoods> littleShopGoods = new();

    /// <summary>当前加牌关的三个报价，续玩时恢复同一批类型、数量和价格。</summary>
    public List<AddCardOffer> addCardOffers = new();
    public AddCardRewardSelection addCardSelection;
}
