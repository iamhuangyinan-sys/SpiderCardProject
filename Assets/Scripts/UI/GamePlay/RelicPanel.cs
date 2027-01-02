using System.Collections.Generic;
using Framework.Event;
using Framework.Res;
using Framework.UI;
using UnityEngine;
using UnityEngine.UI;

public partial class RelicPanel : BasePanel
{
    private const string ItemPath = "Prefab/UI/GamePlay/Module/RelicItemModule";
    private readonly List<RelicItemModule> _items = new();
    private GameObject _itemPrefab;

    protected override void OnOpen()
    {
        _itemPrefab = ResManager.Instance.Load<GameObject>(ItemPath);
        OnShow();
    }

    protected override void OnShow()
    {
        EventManager.Instance.AddListener(E_EventEnum.OnRelicChanged, RefreshRelics);
        EventManager.Instance.AddListener(E_EventEnum.OnLanguageChanged, RefreshTips);
        RefreshRelics();
    }

    protected override void OnHide()
    {
        EventManager.Instance.RemoveListener(E_EventEnum.OnRelicChanged, RefreshRelics);
        EventManager.Instance.RemoveListener(E_EventEnum.OnLanguageChanged, RefreshTips);
    }

    protected override void OnClose()
    {
        OnHide();
        if (_itemPrefab != null) ResManager.Instance.UnloadAsset<GameObject>(ItemPath);
    }

    private void RefreshRelics()
    {
        if (_itemPrefab == null) return;

        var relics = RelicManager.Instance.Relics;
        while (_items.Count < relics.Count)
        {
            var item = Instantiate(_itemPrefab, comps.imgroot.transform, false);
            _items.Add(item.GetComponent<RelicItemModule>());
        }

        for (int i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            bool visible = i < relics.Count;
            item.gameObject.SetActive(visible);
            if (visible) item.Render(relics[i]);
        }
    }

    private void RefreshTips()
    {
        foreach (var item in _items)
            item.RefreshTip();
    }

    // 成交已同步刷新顶栏，在本帧绘制前算好新货位的落点。
    internal void ShowPurchase(E_RelicEnum id, Image source)
    {
        if (!isActiveAndEnabled) return;
        var relics = RelicManager.Instance.Relics;
        for (int i = 0; i < relics.Count && i < _items.Count; i++)
        {
            if (relics[i].Id != id) continue;
            LayoutRebuilder.ForceRebuildLayoutImmediate(comps.imgroot.rectTransform);
            _items[i].FlyInFrom(source);
            return;
        }
    }
}
