using System;
using System.Globalization;

/// <summary>固定用途编号。新增用途另分配编号，避免已有种子的结果随枚举顺序变化。</summary>
public enum E_RunRandomEnum
{
    StartingDeck = 20,
    DifficultyCard = 21,

    OpeningShuffle = 30,
    Reshuffle = 31,
    Sunk = 32,
    EventInsert = 33,
    EventCard = 34,
    SkillCard = 35,

    MapShopCard = 40,
    SpiderVoucher = 41,
    ExtraSpiderCard = 42,
    MapShopRelic = 43,
    RewardCard = 44,
    LittleShopCard = 45,

    AddCardOffer = 50,
    AddCardPack = 51,
}

/// <summary>每次从指定序列的起点开始。连续抽取时由调用方保留同一个 Random。</summary>
public static class RunRandomHelper
{
    public static Random ForLevel(string levelId, E_RunRandomEnum purpose, int slot = 0)
    {
        int seed = LevelManager.Instance.GetMapSeed()
            ?? throw new InvalidOperationException("生成关卡随机结果时缺少整局种子");
        int node = int.Parse(levelId, NumberStyles.None, CultureInfo.InvariantCulture);
        return Create(seed, node, purpose, slot);
    }

    /// <summary>开局传牌组编号，关卡传含大关、层和分支的完整节点编号。槽号不随额外商品插入而改变。</summary>
    public static Random Create(int seed, int contextId, E_RunRandomEnum purpose, int slot = 0)
    {
        // 逐项混合有符号种子与相邻编号，避免依赖进程哈希、时间或其他系统的抽取次数。
        unchecked
        {
            uint value = Mix((uint)seed ^ (uint)contextId * 0x9E3779B9u);
            value = Mix(value ^ (uint)purpose);
            return new Random((int)Mix(value ^ (uint)slot));
        }
    }

    private static uint Mix(uint value)
    {
        unchecked
        {
            value = (value ^ (value >> 16)) * 0x85EBCA6Bu;
            value = (value ^ (value >> 13)) * 0xC2B2AE35u;
            return value ^ (value >> 16);
        }
    }
}
