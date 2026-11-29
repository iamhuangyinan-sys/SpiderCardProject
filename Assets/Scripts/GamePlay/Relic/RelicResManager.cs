using System.Collections.Generic;
using Framework.Mgr;
using UnityEngine;

public class RelicResManager : ManagerBase<RelicResManager>
{
    private const string IconDir = "GamePlay/Relic/";
    private readonly Dictionary<string, Sprite> _spriteCache = new();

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

    protected override void OnDispose() => _spriteCache.Clear();
}
