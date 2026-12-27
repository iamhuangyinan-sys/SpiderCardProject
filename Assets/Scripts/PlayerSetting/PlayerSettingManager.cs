using System;
using System.Collections.Generic;
using DG.Tweening;
using Framework.Audio;
using Framework.Mgr;
using Framework.Save;
using UnityEngine;

/// <summary>读取、应用和保存玩家设置，生命周期独立于游戏局。</summary>
public class PlayerSettingManager : ManagerBase<PlayerSettingManager>
{
    public static IReadOnlyList<E_LanguageEnum> LanguageOrder { get; } = Array.AsReadOnly(new[]
    {
        E_LanguageEnum.Chinese,
        E_LanguageEnum.English,
    });

    public static IReadOnlyDictionary<E_LanguageEnum, string> LanguageNames { get; } =
        new System.Collections.ObjectModel.ReadOnlyDictionary<E_LanguageEnum, string>(
            new Dictionary<E_LanguageEnum, string>
            {
                { E_LanguageEnum.Chinese, "中文" },
                { E_LanguageEnum.English, "English" },
            });

    public E_LanguageEnum Language => PlayerSettingStore.Instance.data.language;
    public bool IsFullScreen => PlayerSettingStore.Instance.data.isFullScreen;
    public float MusicVolume => PlayerSettingStore.Instance.data.musicVolume;
    public float SoundVolume => PlayerSettingStore.Instance.data.soundVolume;

    private Tween pendingVolumeSave;

    protected override void OnInit()
    {
        var data = SaveManager.Instance.LoadWithDefaults<PlayerSettingData>(E_SaveCustomEnum.PlayerSetting)
            ?? new PlayerSettingData();
        if (!LanguageNames.ContainsKey(data.language))
            data.language = E_LanguageEnum.Chinese;
        data.musicVolume = Mathf.Clamp01(data.musicVolume);
        data.soundVolume = Mathf.Clamp01(data.soundVolume);

        PlayerSettingStore.Instance.data = data;
        BgmManager.Instance.SetVolume(data.musicVolume);
        SoundManager.Instance.SetVolume(data.soundVolume);
        LanguageHelper.SetLanguage(data.language);
        ApplyFullScreen(data.isFullScreen);
        // 首次启动创建默认档，也将缺省字段或损坏设置修复后写回。
        Save();
    }

    public void SetLanguage(E_LanguageEnum language)
    {
        if (!LanguageNames.ContainsKey(language) || Language == language) return;
        PlayerSettingStore.Instance.data.language = language;
        LanguageHelper.SetLanguage(language);
        Save();
    }

    public void SetFullScreen(bool isFullScreen)
    {
        if (IsFullScreen == isFullScreen) return;
        PlayerSettingStore.Instance.data.isFullScreen = isFullScreen;
        ApplyFullScreen(isFullScreen);
        Save();
    }

    public void SetMusicVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);
        if (MusicVolume == volume) return;
        PlayerSettingStore.Instance.data.musicVolume = volume;
        BgmManager.Instance.SetVolume(volume);
        ScheduleVolumeSave();
    }

    public void SetSoundVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);
        if (SoundVolume == volume) return;
        PlayerSettingStore.Instance.data.soundVolume = volume;
        SoundManager.Instance.SetVolume(volume);
        ScheduleVolumeSave();
    }

    // 拖动时即时应用，停止调整后合并写入一次。暂停游戏时也使用真实时间。
    private void ScheduleVolumeSave()
    {
        if (pendingVolumeSave != null)
        {
            pendingVolumeSave.Restart();
            return;
        }

        pendingVolumeSave = DOVirtual.DelayedCall(0.25f, () =>
        {
            pendingVolumeSave = null;
            Save();
        }, true);
    }

    protected override void OnDispose()
    {
        if (pendingVolumeSave != null) Save();
    }

    private static void ApplyFullScreen(bool isFullScreen)
    {
#if !UNITY_EDITOR
        Screen.fullScreenMode = isFullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
#endif
    }

    private void Save()
    {
        pendingVolumeSave?.Kill();
        pendingVolumeSave = null;
        SaveManager.Instance.Save(E_SaveCustomEnum.PlayerSetting, PlayerSettingStore.Instance.data);
    }
}
