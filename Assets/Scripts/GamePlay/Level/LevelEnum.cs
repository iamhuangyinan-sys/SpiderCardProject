/// <summary>
/// 关卡类型枚举
/// </summary>
public enum E_LevelTypeEnum
{
    /// <summary>普通关</summary>
    Normal = 0,

    /// <summary>商店关</summary>
    Shop = 1,

    /// <summary>BOSS 关</summary>
    Boss = 2,

    Elite = 3,
    NewCard = 4,
    RandomEvent = 5,
    Tutorial = 9,
}

public static class LevelTypeRules
{
    public static bool UsesShop(int type) => type == (int)E_LevelTypeEnum.Shop;

    public static bool IsRandomEvent(int type) => type == (int)E_LevelTypeEnum.RandomEvent;

    public static bool UsesAddCard(int type) => type == (int)E_LevelTypeEnum.NewCard;

    public static bool UsesAddCard(RunLevelData level) =>
        UsesAddCard(level.LevelType) || level.RandomEventId == RandomEventLevelRules.AddCard;

    public static bool UsesCombat(int type) => (E_LevelTypeEnum)type is
        E_LevelTypeEnum.Normal or E_LevelTypeEnum.Elite or E_LevelTypeEnum.Tutorial or E_LevelTypeEnum.Boss;

    public static bool UsesOpeningEvent(int type) => (E_LevelTypeEnum)type is
        E_LevelTypeEnum.Tutorial or E_LevelTypeEnum.Boss or E_LevelTypeEnum.Elite;
}
