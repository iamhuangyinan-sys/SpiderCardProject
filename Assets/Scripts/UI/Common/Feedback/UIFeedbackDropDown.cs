using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[AddComponentMenu("UI/Feedback/Feedback DropDown")]
public sealed class UIFeedbackDropDown : TMP_Dropdown
{
    [Header("音效")]
    [SerializeField, Tooltip("选中选项时播放，留空时使用 ButtonPress")]
    private AudioClip pressClip = null;
    [SerializeField, Tooltip("展开下拉菜单时播放，留空时使用 ButtonPressSoft")]
    private AudioClip softPressClip = null;

    private bool openingFromInput;

#if UNITY_EDITOR
    protected override void Reset()
    {
        base.Reset();
        pressClip = UISoundEffect.LoadDefaultClip(UISoundEffect.DefaultPress);
        softPressClip = UISoundEffect.LoadDefaultClip(UISoundEffect.DefaultSoftPress);
    }
#endif

    public override void OnPointerClick(PointerEventData eventData) => OpenFromInput();
    public override void OnSubmit(BaseEventData eventData) => OpenFromInput();

    private void OpenFromInput()
    {
        openingFromInput = true;
        try
        {
            Show();
        }
        finally
        {
            openingFromInput = false;
        }
    }

    protected override GameObject CreateDropdownList(GameObject template)
    {
        var list = base.CreateDropdownList(template);
        if (openingFromInput)
            UISoundEffect.PlaySound(softPressClip, UISoundEffect.DefaultSoftPress);
        return list;
    }

    protected override DropdownItem CreateItem(DropdownItem itemTemplate)
    {
        var item = base.CreateItem(itemTemplate);
        if (item.toggle is UIFeedbackDropDownOption option)
            option.PlaySelectionSound = PlaySelectionSound;
        return item;
    }

    private void PlaySelectionSound() => UISoundEffect.PlaySound(pressClip, UISoundEffect.DefaultPress);
}
