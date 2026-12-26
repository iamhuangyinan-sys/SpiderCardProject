using System;
using Framework.Res;
using Framework.UI;
using UnityEngine;
using UnityEngine.EventSystems;

public partial class AddCardItemModule : BaseModule, IPointerDownHandler, IPointerClickHandler
{
    [SerializeField] private Color unaffordableColor = new(1f, 0.4f, 0.4f);

    private UIFeedbackController _feedback;
    private Color _defaultPriceColor;
    private string _imagePath;
    private string _tipContentId;
    private int _price;
    private Action _onClick;

    protected override void OnBind()
    {
        _feedback = GetComponent<UIFeedbackController>();
        _feedback.HoverChanged += OnHoverChanged;
        _defaultPriceColor = comps.txtCoin.color;
    }

    protected override void OnUnBind()
    {
        if (_feedback != null) _feedback.HoverChanged -= OnHoverChanged;
        HoverTipHelper.Hide(this);
        if (_imagePath != null) ResManager.Instance.UnloadAsset<Sprite>(_imagePath);
        _imagePath = null;
        _onClick = null;
    }

    private void OnDisable() => HoverTipHelper.Hide(this);

    public void SetOffer(AddCardOffer offer, Action onClick)
    {
        ResetFeedback();
        _onClick = onClick;

        var type = ConfigHelper.Get<AddCardTypeConfig>(offer.typeId);
        _tipContentId = type?.Name;
        string path = type == null ? null : $"GamePlay/CardBuild/Illustrated/{type.Image}";
        if (_imagePath != path)
        {
            comps.imgCard.sprite = null;
            if (_imagePath != null) ResManager.Instance.UnloadAsset<Sprite>(_imagePath);
            if (path != null) comps.imgCard.sprite = ResManager.Instance.Load<Sprite>(path);
            _imagePath = comps.imgCard.sprite != null ? path : null;
        }

        comps.txtMultiple.text = $"× {offer.count}";
        _price = offer.price;
        comps.txtCoin.text = _price.ToString();
        RefreshPrice();
    }

    public void ResetFeedback() => _feedback.ResetFeedback();

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_onClick != null && eventData.button == PointerEventData.InputButton.Left)
            _feedback.NotifyPress();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && isActiveAndEnabled) _onClick?.Invoke();
    }

    private void OnHoverChanged(bool hovering)
    {
        if (!hovering || string.IsNullOrWhiteSpace(_tipContentId))
        {
            HoverTipHelper.Hide(this);
            return;
        }

        HoverTipHelper.Show(this, null, LanguageHelper.Get(_tipContentId), comps.imgCard.rectTransform, E_TipDirection.Right);
    }

    public void RefreshPrice()
    {
        comps.txtCoin.color = RunManager.Instance.IsEnough(_price) ? _defaultPriceColor : unaffordableColor;
    }
}
