using System.Collections.Generic;
using Framework;
using Framework.Event;
using Framework.UI;

/// <summary>从遗物栏或初始牌组打开。只浏览入口提供的券，不改变持有状态和牌组选择。</summary>
public partial class ShowOneRelicPanel : TableOverlayPanel
{
    private IReadOnlyList<E_RelicEnum> _relics;
    private int _index;

    internal static void ShowOne(E_RelicEnum id) => Open(new[] { id }, 0);

    internal static void ShowOwned(E_RelicEnum selected)
    {
        var owned = RelicManager.Instance.Relics;
        var ids = new List<E_RelicEnum>(owned.Count);
        foreach (var state in owned) ids.Add(state.Id);
        Open(ids, ids.IndexOf(selected));
    }

    private static void Open(IReadOnlyList<E_RelicEnum> ids, int index)
    {
        if (index < 0 || SceneController.Instance.IsLoading || UIManager.Instance.IsOpen<ShowOneRelicPanel>()) return;
        UIManager.Instance.Show<ShowOneRelicPanel>(panel =>
        {
            panel._relics = ids;
            panel._index = index;
        });
    }

    protected override void OnOpen()
    {
        comps.btnLeft.onClick.AddListener(Previous);
        comps.btnRight.onClick.AddListener(Next);
        comps.btnClose.onClick.AddListener(CloseDetail);
        EventManager.Instance.AddListener(E_EventEnum.OnLanguageChanged, Refresh);
        Refresh();
    }

    protected override void OnShow() => Refresh();
    protected override void OnHide() { }

    protected override void OnClose()
    {
        EventManager.Instance.RemoveListener(E_EventEnum.OnLanguageChanged, Refresh);
        comps.btnLeft.onClick.RemoveListener(Previous);
        comps.btnRight.onClick.RemoveListener(Next);
        comps.btnClose.onClick.RemoveListener(CloseDetail);
        base.OnClose();
    }

    private void Previous() => Switch(-1);
    private void Next() => Switch(1);

    private void Switch(int direction)
    {
        int next = _index + direction;
        if (!IsOpen || IsTransitioning || next < 0 || next >= _relics.Count) return;
        _index = next;
        Refresh();
    }

    private void Refresh()
    {
        var id = _relics[_index];
        var config = RelicHelper.GetConfig(id);
        var sprite = RelicResManager.Instance.GetIcon(id);
        comps.imgRelic.sprite = comps.imgShadow.sprite = sprite;
        comps.imgRelic.enabled = comps.imgShadow.enabled = sprite != null;
        comps.txtName.text = LanguageHelper.Get(config?.Name);
        comps.txtDescription.text = LanguageHelper.GetOnDark(config?.Description);
        comps.btnLeft.gameObject.SetActive(_index > 0);
        comps.btnRight.gameObject.SetActive(_index + 1 < _relics.Count);
    }

    private void CloseDetail()
    {
        if (IsOpen && !IsTransitioning) CloseSelf();
    }
}
