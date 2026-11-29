using Framework.UI;
using UnityEngine;
using UnityEngine.EventSystems;

public partial class RelicItemModule : BaseModule, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private E_TipDirection tipDirection = E_TipDirection.Down;

    private RelicConfig _config;
    private bool _isHovered;

    public void Render(RelicState state)
    {
        _config = RelicHelper.GetConfig(state.Id);
        var sprite = RelicResManager.Instance.GetIcon(state.Id);
        comps.imgIcon.sprite = sprite;
        comps.imgIcon.enabled = sprite != null;

        bool showCount = _config?.IsCount == true;
        comps.imgNum.gameObject.SetActive(showCount);
        comps.txtNum.text = showCount ? state.Count.ToString() : string.Empty;
        RefreshTip();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isHovered = true;
        RefreshTip();
    }

    public void OnPointerExit(PointerEventData eventData) => HideTip();

    public void RefreshTip()
    {
        if (!_isHovered) return;

        HoverTipHelper.Show(this, LanguageHelper.Get(_config?.Name), LanguageHelper.Get(_config?.Description),
            comps.imgIcon.rectTransform, tipDirection);
    }

    protected override void OnBind() { }

    protected override void OnUnBind() => HideTip();

    private void OnDisable() => HideTip();

    private void HideTip()
    {
        _isHovered = false;
        HoverTipHelper.Hide(this);
    }
}
