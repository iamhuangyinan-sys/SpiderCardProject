using Framework.UI;
using Framework;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

public partial class SettingsPanel : NormalPanel, ISceneInputBlockPanel
{
    protected override bool FadeInOnOpen => true;
    protected override bool FadeOutOnClose => true;

    [SerializeField, Tooltip("从开始界面进入时压暗桌布，从菜单进入时沿用原有背景。")]
    private GameObject background;

    private readonly List<(Button button, UnityAction select)> languageButtons = new();
    private Action returnToSource;

    /// <summary>打开设置并隐藏来源面板，返回时恢复同一个面板实例。</summary>
    public static void OpenFrom<T>(T source) where T : BasePanel
    {
        if (source == null || !source.IsOpen || source.IsTransitioning || SceneController.Instance.IsLoading
            || UIManager.Instance.IsOpen<SettingsPanel>()) return;

        source.HideSelf(() => OpenAfterSourceHidden(source));
    }

    private static void OpenAfterSourceHidden<T>(T source) where T : BasePanel
    {
        if (source == null || source.IsOpen || SceneController.Instance.IsLoading
            || UIManager.Instance.GetPanel<T>() != source) return;

        var panel = UIManager.Instance.Show<SettingsPanel>(settings =>
        {
            settings.background.SetActive(!(source is MenuPanel));
        });
        if (panel == null)
        {
            UIManager.Instance.Show<T>();
            return;
        }

        panel.returnToSource = () =>
        {
            if (source != null && !SceneController.Instance.IsLoading
                && UIManager.Instance.GetPanel<T>() == source)
                UIManager.Instance.Show<T>();
        };
    }

    protected override void OnOpen()
    {
        // 从未启用的模板复制，避免把上一个按钮的悬停色或选中色当成初始色。
        var template = comps.btnLanguage;
        foreach (var language in PlayerSettingManager.LanguageOrder)
        {
            var button = Instantiate(template, template.transform.parent);
            button.GetComponentInChildren<TMP_Text>(true).text = PlayerSettingManager.LanguageNames[language];
            UnityAction select = () =>
            {
                PlayerSettingManager.Instance.SetLanguage(language);
                RefreshSettings();
            };
            button.onClick.AddListener(select);
            languageButtons.Add((button, select));
            button.gameObject.SetActive(true);
        }

        RefreshSettings();
        comps.togFullScreen.onValueChanged.AddListener(OnFullScreenChanged);
        comps.sldMusic.onValueChanged.AddListener(OnMusicVolumeChanged);
        comps.sldSound.onValueChanged.AddListener(OnSoundVolumeChanged);
        comps.btnClose.onClick.AddListener(OnClickClose);
    }

    protected override void OnShow() => RefreshSettings();

    protected override void OnHide() => returnToSource = null;

    protected override void OnClose()
    {
        foreach (var (button, select) in languageButtons)
            button.onClick.RemoveListener(select);
        languageButtons.Clear();
        comps.togFullScreen.onValueChanged.RemoveListener(OnFullScreenChanged);
        comps.sldMusic.onValueChanged.RemoveListener(OnMusicVolumeChanged);
        comps.sldSound.onValueChanged.RemoveListener(OnSoundVolumeChanged);
        comps.btnClose.onClick.RemoveListener(OnClickClose);
        returnToSource = null;
    }

    private void OnClickClose()
    {
        if (!IsOpen || IsTransitioning) return;
        var returnAction = returnToSource;
        returnToSource = null;
        CloseSelf(returnAction);
    }

    private void RefreshSettings()
    {
        var manager = PlayerSettingManager.Instance;
        for (int i = 0; i < languageButtons.Count; i++)
        {
            var button = languageButtons[i].button;
            bool selected = PlayerSettingManager.LanguageOrder[i] == manager.Language;
            button.interactable = !selected;
            if (selected) comps.imgMark.rectTransform.SetParent(button.transform, false);
        }
        comps.togFullScreen.SetIsOnWithoutNotify(manager.IsFullScreen);
        comps.sldMusic.SetValueWithoutNotify(manager.MusicVolume * 100f);
        comps.sldSound.SetValueWithoutNotify(manager.SoundVolume * 100f);
        comps.txtMusicValue.text = VolumeText(comps.sldMusic.value);
        comps.txtSoundValue.text = VolumeText(comps.sldSound.value);
    }

    private static string VolumeText(float percent) =>
        LanguageHelper.Get("ui_settings_volume_percent", Mathf.RoundToInt(percent));

    private void OnMusicVolumeChanged(float percent)
    {
        PlayerSettingManager.Instance.SetMusicVolume(percent / 100f);
        comps.txtMusicValue.text = VolumeText(percent);
    }

    private void OnSoundVolumeChanged(float percent)
    {
        PlayerSettingManager.Instance.SetSoundVolume(percent / 100f);
        comps.txtSoundValue.text = VolumeText(percent);
    }

    private void OnFullScreenChanged(bool isFullScreen) => PlayerSettingManager.Instance.SetFullScreen(isFullScreen);
}
