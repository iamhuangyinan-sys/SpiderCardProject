using DG.Tweening;
using Framework.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class RelicItemModule : BaseModule, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private E_TipDirection tipDirection = E_TipDirection.Down;

    private RelicConfig _config;
    private bool _isHovered;
    private E_RelicEnum _id;
    private Tween _arrival;

    public void Render(RelicState state)
    {
        if (_id != state.Id) _arrival?.Kill();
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

    internal void FlyInFrom(Image source)
    {
        _arrival?.Kill();
        var target = comps.imgIcon.rectTransform;
        var canvas = GetComponentInParent<Canvas>().rootCanvas;
        var flying = Instantiate(source, source.transform.parent, false);
        flying.raycastTarget = false;
        var endScale = target.rect.width / source.rectTransform.rect.width;

        // 根节点保留布局位置，只隐藏按钮下的图标、阴影和角标。连续购买时各自等自己的动画。
        comps.btnRelic.gameObject.SetActive(false);
        _arrival = AnimationHelper.FlyAndVanish(flying.rectTransform, target.position, canvas.transform, .4f, endScale)
            .SetLink(flying.gameObject).SetAutoKill(true).OnKill(() =>
            {
                _arrival = null;
                if (flying) Destroy(flying.gameObject);
                if (comps.btnRelic) comps.btnRelic.gameObject.SetActive(true);
            });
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

    private void OnDisable()
    {
        _arrival?.Kill();
        HideTip();
    }

    private void HideTip()
    {
        _isHovered = false;
        HoverTipHelper.Hide(this);
    }
}
