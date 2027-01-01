using System.Collections.Generic;
using Framework.Mgr;
using UnityEngine;

public class RelicResManager : ManagerBase<RelicResManager>
{
    private const string IconDir = "GamePlay/Relic/";
    private readonly Dictionary<string, Sprite> _spriteCache = new();
    private Material _spentIcon;

    // 用过的遗物共用同一材质，直接采样 RelicBuff 图集，不复制灰度图。
    public Material SpentIcon
    {
        get
        {
            if (!_spentIcon)
                _spentIcon = new Material(Resources.Load<Shader>("GamePlay/SpentRelic"))
                    { hideFlags = HideFlags.HideAndDontSave };
            return _spentIcon;
        }
    }

    public Sprite GetIcon(E_RelicEnum id)
    {
        string icon = RelicHelper.GetConfig(id)?.Icon;
        if (string.IsNullOrEmpty(icon)) return null;

        string path = IconDir + icon;
        if (_spriteCache.TryGetValue(path, out var cached)) return cached;

        var sprite = Resources.Load<Sprite>(path);
        if (sprite != null) _spriteCache[path] = sprite;
        return sprite;
    }

    protected override void OnDispose()
    {
        _spriteCache.Clear();
        if (_spentIcon) Object.Destroy(_spentIcon);
        _spentIcon = null;
    }
}
