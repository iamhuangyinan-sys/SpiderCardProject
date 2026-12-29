using System;
using Framework.UI;
using UnityEngine.EventSystems;

public partial class AddSuitItemModule : BaseModule, IPointerDownHandler, IPointerClickHandler
{
    private UIFeedbackController _feedback;
    private Action<AddSuitItemModule> _onChoose;
    private string _imagePath;
    private bool _selectable;

    public E_CardSuitEnum Suit { get; private set; }

    public void Bind(E_CardSuitEnum suit, Action<AddSuitItemModule> onChoose)
    {
        Suit = suit;
        _onChoose = onChoose;
        var type = AddCardRewardGenerator.GetSuitConfig(suit);
        CardBuildImageHelper.Set(comps.imgCardVisual, type?.Image, ref _imagePath);
        SetSelectable(true);
    }

    public void SetSelectable(bool value)
    {
        _selectable = value;
        _feedback.ResetFeedback();
        _feedback.SetInteractable(value, immediate: true);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_selectable && eventData.button == PointerEventData.InputButton.Left)
            _feedback.NotifyPress();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_selectable && eventData.button == PointerEventData.InputButton.Left)
            _onChoose?.Invoke(this);
    }

    protected override void OnBind()
    {
        _feedback = GetComponent<UIFeedbackController>();
    }

    protected override void OnUnBind()
    {
        _onChoose = null;
        CardBuildImageHelper.Set(comps.imgCardVisual, null, ref _imagePath);
    }
}
