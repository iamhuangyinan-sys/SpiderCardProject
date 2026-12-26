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

    /// <summary>类型 id → 完整资源路径</summary>
    private readonly Dictionary<int, string> _iconPaths = new();
    private readonly Dictionary<int, Sprite> _tokens = new();

    protected override void OnInit()
    {
        PreloadIcons();
    }

    protected override void OnDispose()
    {
        // 图标为关卡常驻资源，统一交给 ResManager.ClearAll / UnloadUnusedAssets 释放
        _iconPaths.Clear();
        _tokens.Clear();
    }

    /// <summary>读 LevelTypeConfig，同步预热全部关卡类型图标。</summary>
    private void PreloadIcons()
    {
        var atlas = Resources.LoadAll<Sprite>("GamePlay/Level/Engravings");
        foreach (var cfg in ConfigHelper.GetAll<LevelTypeConfig>())
        {
            if (cfg == null) continue;
            if (!int.TryParse(cfg.Id, out int type)) continue;

            if (!string.IsNullOrWhiteSpace(cfg.IconImage))
            {
                string name = cfg.IconImage.Trim();
                var token = System.Array.Find(atlas, s => s.name == name);
                if (token)
                {
                    _tokens[type] = token;
                    continue;
                }
                string path = IconRoot + name;
                _iconPaths[type] = path;
                ResManager.Instance.Load<Sprite>(path);
            }
        }
    }

    public bool IsEngraving(int levelType) => _tokens.ContainsKey(levelType);

    /// <summary>按类型取地图版画或单独配置的图标。</summary>
    public Sprite GetIcon(int levelType) =>
        _tokens.TryGetValue(levelType, out var token) ? token :
        _iconPaths.TryGetValue(levelType, out var path) ? ResManager.Instance.Load<Sprite>(path) : null;

    /// <summary>取类型图标（枚举版本）</summary>
    public Sprite GetIcon(E_LevelTypeEnum levelType) => GetIcon((int)levelType);

}
