using System.Collections.Generic;
using Framework.Mgr;
using Framework.Res;
using UnityEngine;

/// <summary>
/// 关卡资源管理器 —— 读 LevelTypeConfig 记录图标路径并预热，按类型 id 提供 Icon
/// 优先从地图版画图集中按配表的图标名取图，新类型没有对应切片时仍加载独立图标。
///
/// 使用方式：
///   var sprite = LevelResManager.Instance.GetIcon(E_LevelTypeEnum.Shop);
/// </summary>
public class LevelResManager : ManagerBase<LevelResManager>
{
    /// <summary>关卡图标资源根目录（相对 Resources）</summary>
    public const string IconRoot = "GamePlay/Level/Icon/";

    private readonly Dictionary<int, (Sprite Icon, bool IsEngraving)> _icons = new();
    // 多种节点可共用一张独立图标。只按路径持有一次引用，显示地图时不再重复加载。
    private readonly Dictionary<string, Sprite> _standalone = new();

    protected override void OnInit()
    {
        ReleaseIcons();
        PreloadIcons();
    }

    protected override void OnDispose() => ReleaseIcons();

    private void ReleaseIcons()
    {
        _icons.Clear();
        foreach (var path in _standalone.Keys)
            ResManager.Instance.UnloadAsset<Sprite>(path);
        _standalone.Clear();
    }

    /// <summary>读 LevelTypeConfig，同步预热全部关卡类型图标。</summary>
    private void PreloadIcons()
    {
        var atlas = Resources.LoadAll<Sprite>("GamePlay/Level/Engravings");
        foreach (var cfg in ConfigHelper.GetAll<LevelTypeConfig>())
        {
            if (string.IsNullOrWhiteSpace(cfg?.IconImage) || !int.TryParse(cfg.Id, out int type)) continue;

            string name = cfg.IconImage.Trim();
            var token = System.Array.Find(atlas, s => s.name == name);
            if (token)
            {
                _icons[type] = (token, true);
                continue;
            }

            string path = IconRoot + name;
            if (!_standalone.TryGetValue(path, out var sprite))
            {
                sprite = ResManager.Instance.Load<Sprite>(path);
                if (!sprite) continue;
                _standalone.Add(path, sprite);
            }
            _icons[type] = (sprite, false);
        }
    }

    public bool IsEngraving(int levelType) => _icons.TryGetValue(levelType, out var item) && item.IsEngraving;

    /// <summary>按类型取地图版画或单独配置的图标。</summary>
    public Sprite GetIcon(int levelType) =>
        _icons.TryGetValue(levelType, out var item) ? item.Icon : null;

    /// <summary>取类型图标（枚举版本）</summary>
    public Sprite GetIcon(E_LevelTypeEnum levelType) => GetIcon((int)levelType);

}
