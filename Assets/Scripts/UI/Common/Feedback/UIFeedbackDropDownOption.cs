using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[AddComponentMenu("UI/Feedback/Feedback DropDown Option")]
public sealed class UIFeedbackDropDownOption : Toggle
{
    internal Action PlaySelectionSound { private get; set; }

    public override void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) PlaySound();
        base.OnPointerClick(eventData);
    }

    public override void OnSubmit(BaseEventData eventData)
    {
        PlaySound();
        base.OnSubmit(eventData);
    }

    private void PlaySound()
    {
        if (IsActive() && IsInteractable()) PlaySelectionSound?.Invoke();
    }
}
