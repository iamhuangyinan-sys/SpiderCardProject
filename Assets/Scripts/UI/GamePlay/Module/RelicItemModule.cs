using Framework.UI;
using UnityEngine;
using UnityEngine.EventSystems;

public partial class RelicItemModule : BaseModule, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private E_TipDirection tipDirection = E_TipDirection.Down;

    private RelicConfig _config;
    private bool _isHovered;
    private E_RelicEnum _id;

    public void Render(RelicState state)
    {
        _id = state.Id;
        _config = RelicHelper.GetConfig(state.Id);
        var sprite = RelicResManager.Instance.GetIcon(state.Id);
        comps.imgIcon.sprite = comps.imgShadow.sprite = sprite;
        // 只灰显图标，保留悬停和详情按钮，重新绑定时恢复原色。
        comps.imgIcon.material = CardsStore.Instance.IsRelicUsed(state.Id)
            ? RelicResManager.Instance.SpentIcon : null;
        comps.imgIcon.enabled = comps.imgShadow.enabled = sprite != null;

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

    private void ShowDetail()
    {
        HideTip();
        ShowOneRelicPanel.ShowOwned(_id);
    }

    protected override void OnBind() => comps.btnRelic.onClick.AddListener(ShowDetail);

    protected override void OnUnBind()
    {
        if (comps.btnRelic != null) comps.btnRelic.onClick.RemoveListener(ShowDetail);
        HideTip();
    }

    private void OnDisable() => HideTip();

    private void HideTip()
    {
        _isHovered = false;
        HoverTipHelper.Hide(this);
    }
}
