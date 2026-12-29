using Framework.Res;
using UnityEngine;
using UnityEngine.UI;

/// <summary>初始牌组、选花色和加牌共用的类别牌。每个控件只持有当前图片的一次引用。</summary>
internal static class CardBuildImageHelper
{
    private const string Root = "GamePlay/CardBuild/Illustrated/";

    public static void Set(Image target, string imageName, ref string loadedPath)
    {
        string path = string.IsNullOrWhiteSpace(imageName) ? null : Root + imageName.Trim();
        if (loadedPath != null && loadedPath == path && target && target.sprite) return;

        if (loadedPath != null)
        {
            ResManager.Instance.UnloadAsset<Sprite>(loadedPath);
            loadedPath = null;
        }
        if (!target) return;

        // 首次绑定也要覆盖预制体的示例图。空配置和加载失败都不保留旧图。
        var sprite = path == null ? null : ResManager.Instance.Load<Sprite>(path);
        target.sprite = sprite;
        target.enabled = sprite != null;
        if (sprite) loadedPath = path;
    }
}
