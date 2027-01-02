using System.Collections.Generic;
using Framework.Store;

/// <summary>
/// 商店数据层 —— 保存当前商店的商品列表
/// </summary>
public class ShopStore : StoreBase<ShopStore>
{
    /// <summary>当前商店关 id（空 = 不在商店中）</summary>
    public string shopLevelId;

    /// <summary>当前商店的商品，按生成顺序存放</summary>
    public readonly List<ShopGoods> goods = new();
    public readonly List<ShopRelicGoods> relicGoods = new();

    /// <summary>
    /// 本次商店已用的删牌次数
    /// （上限 / 费用是固定值，不进这里；次数在 Clear 时归零，续档时从存档恢复）
    /// </summary>
    public int deleteCount;

    protected override void OnInit()
    {
        Clear();
    }

    protected override void OnDispose()
    {
        Clear();
    }

    /// <summary>清空商品与商店关标记（删牌次数一并归零：一次商店结束就作废）</summary>
    public void Clear()
    {
        shopLevelId = null;
        goods.Clear();
        relicGoods.Clear();
        deleteCount = 0;
    }

    /// <summary>取某件商品（越界返回 null）</summary>
    public ShopGoods Get(int index) =>
        index >= 0 && index < goods.Count ? goods[index] : null;

    /// <summary>通知数据变更（UI 刷新）</summary>
    public void Refresh() => NotifyDataChanged();
}
