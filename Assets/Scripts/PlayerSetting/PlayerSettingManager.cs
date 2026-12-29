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
        // 只切换全屏模式会沿用 Unity 缓存的渲染尺寸，例如上次测试的小窗口。
        var mode = isFullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        var display = Screen.mainWindowDisplayInfo;
        int width = display.width;
        int height = display.height;
        if (width <= 0 || height <= 0)
        {
            Screen.fullScreenMode = mode;
            return;
        }

        if (!isFullScreen)
        {
            // 窗口启动保留原尺寸。从全屏退回时给边框和任务栏留空间，保持画布的 16:9。
            if (Screen.fullScreenMode == FullScreenMode.Windowed) return;
            int unit = Mathf.Min(width / 16, height / 9) * 5 / 6;
            width = unit * 16;
            height = unit * 9;
        }
        else if (Screen.fullScreenMode == mode && Screen.width == width && Screen.height == height) return;

        Debug.Log($"[Display] {mode} {Screen.width}×{Screen.height} → {width}×{height}");
        Screen.SetResolution(width, height, mode);
#endif
    }

    private void Save()
    {
        pendingVolumeSave?.Kill();
        pendingVolumeSave = null;
        SaveManager.Instance.Save(E_SaveCustomEnum.PlayerSetting, PlayerSettingStore.Instance.data);
    }
}
