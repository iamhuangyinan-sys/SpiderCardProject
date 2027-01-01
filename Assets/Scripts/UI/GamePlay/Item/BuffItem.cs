using Framework.UI;
using UnityEngine;
using UnityEngine.EventSystems;

public partial class BuffItem : BaseListItem, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField, Tooltip("提示框首选方向，空间不足时自动换方向")]
    private E_TipDirection tipDirection = E_TipDirection.Down;

    [SerializeField, Min(0f), Tooltip("提示框额外间距，Canvas 单位")]
    private float tipExtraGap = 0f;

    [SerializeField, Tooltip("Buff 激活后的次数颜色")]
    private Color activatedColor = new Color32(255, 215, 127, 255);

    [SerializeField, Tooltip("Tip 最后一行的激活提示文字颜色")]
    private Color activationHintColor = new Color32(255, 111, 26, 255);

    private Color _countColor;
    private UIFeedbackController _feedback;
    private BuffConfig _config;
    private E_BuffEnum _id;
    private bool _isActivated;
    private bool _isHovered;

    public override void OnActivate()
    {
        _countColor = comps.txtNum.color;
        comps.btnBuff.onClick.AddListener(ToggleActivation);
        _feedback ??= comps.btnBuff.GetComponent<UIFeedbackController>();
        _feedback?.ResetFeedback();
    }

    public void Bind(E_BuffEnum id, BuffState state)
    {
        bool activationChanged = _isActivated != state.IsActivated;
        _isActivated = state.IsActivated;
        _id = id;
        _config = BuffHelper.GetConfig(id);
        var icon = BuffResManager.Instance.GetIcon(id);
        comps.imgIcon.sprite = comps.imgShadow.sprite = icon;
        comps.imgIcon.enabled = comps.imgShadow.enabled = icon != null;
        comps.imgActiveGlow.gameObject.SetActive(_isActivated);
        comps.imgCheck.gameObject.SetActive(_isActivated);

        bool showCount = _config?.IsCount == true;
        comps.imgNum.gameObject.SetActive(showCount);
        comps.txtNum.color = _isActivated ? activatedColor : _countColor;
        comps.txtNum.text = showCount ? state.Count.ToString() : string.Empty;
        if (showCount)
        {
            // 右边固定，按数字宽度向左伸展，至少容纳一枚圆形底标。
            var badge = comps.imgNum.rectTransform;
            float width = Mathf.Ceil(comps.txtNum.preferredWidth) + 12f;
            badge.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                Mathf.Clamp(width, badge.rect.height, RectTransform.rect.width * .7f));
        }

        if (_isHovered && activationChanged) ShowTip();
    }

    private void ToggleActivation()
    {
        if (_config?.CanActivate != true) return;
        if (_id == E_BuffEnum.Peek) CardsManager.Instance.TogglePeek();
        else BuffManager.Instance.ToggleActivation(_id);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isHovered = true;
        ShowTip();
    }

    private void ShowTip()
    {
        if (_config == null) return;

        string description = LanguageHelper.Get(_config.Description);
        if (_config.CanActivate)
        {
            string hint = LanguageHelper.Get(_isActivated ? "buff_tip_deactivate" : "buff_tip_activate");
            if (!string.IsNullOrEmpty(description)) description += "\n";
            description += $"<color=#{ColorUtility.ToHtmlStringRGBA(activationHintColor)}><b>{hint}</b></color>";
        }

        HoverTipHelper.Show(this, LanguageHelper.Get(_config.Name), description,
            comps.imgIcon.rectTransform, tipDirection, tipExtraGap);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideTip();
    }

    private void OnDisable()
    {
        HideTip();
    }

    private void HideTip()
    {
        _isHovered = false;
        HoverTipHelper.Hide(this);
    }

    public override void OnRecycle()
    {
        comps.btnBuff.onClick.RemoveListener(ToggleActivation);
        HideTip();
        _feedback?.ResetFeedback();
        _config = null;
        _isActivated = false;
        comps.imgIcon.sprite = comps.imgShadow.sprite = null;
        comps.imgActiveGlow.gameObject.SetActive(false);
        comps.imgCheck.gameObject.SetActive(false);
        comps.txtNum.color = _countColor;
        comps.txtNum.text = string.Empty;
    }
}
