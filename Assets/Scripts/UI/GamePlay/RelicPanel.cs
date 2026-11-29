using System.Collections.Generic;
using Framework.Event;
using Framework.Res;
using Framework.UI;
using UnityEngine;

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
}
