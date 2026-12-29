// 通过 Unity CLI 的 script run 在 Edit Mode 临时编译，不写入资源或导入设置。
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using Object = UnityEngine.Object;

public static class CheckAtlases
{
    public static string[] Run(string expectedAtlas = null, string[] files = null)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("请在 Edit Mode 等待编译完成后执行。");
        if (EditorSettings.spritePackerMode != SpritePackerMode.SpriteAtlasV2)
            throw new InvalidOperationException("项目未启用 Sprite Atlas V2。");
        if ((expectedAtlas != null || files != null) &&
            (string.IsNullOrWhiteSpace(expectedAtlas) || files == null || files.Length == 0))
            throw new ArgumentException("需同时指定预期图集名和待核对的源图路径。独立 Sprite 的图集名填 -。");
        bool standalone = expectedAtlas == "-";

        var target = EditorUserBuildSettings.activeBuildTarget;
        var paths = AssetDatabase.FindAssets("t:SpriteAtlas", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".spriteatlasv2")).OrderBy(p => p);
        var atlases = new List<SpriteAtlas>();
        var report = new List<string> { target.ToString() };
        foreach (var path in paths)
        {
            var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
            if (!importer.includeInBuild)
            {
                report.Add($"未随包构建 {path}");
                continue;
            }
            atlases.Add(AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path));
        }
        if (atlases.Count == 0) throw new InvalidOperationException("未找到随包构建的 Sprite Atlas V2。");

        try
        {
            SpriteAtlasUtility.PackAtlases(atlases.ToArray(), target, false);
            foreach (var atlas in atlases) report.Add(Describe(atlas));
            foreach (var file in files ?? Array.Empty<string>())
            {
                var sprites = AssetDatabase.LoadAllAssetsAtPath(file).OfType<Sprite>().ToArray();
                if (sprites.Length == 0) throw new InvalidOperationException($"找不到 Sprite 资源 {file}");
                foreach (var sprite in sprites)
                {
                    var matches = atlases.Where(a => a.CanBindTo(sprite)).ToArray();
                    if (standalone ? matches.Length == 0 : matches.Length == 1 && matches[0].name == expectedAtlas)
                        continue;
                    var found = string.Join(", ", matches.Select(AssetDatabase.GetAssetPath));
                    string requirement = standalone ? "应独立采样" : $"应归入 {expectedAtlas}";
                    throw new InvalidOperationException($"{file} / {sprite.name} {requirement}，" +
                        (matches.Length == 0 ? "未绑定图集" : $"实际匹配 {found}"));
                }
                report.Add($"{file} → {(standalone ? "独立" : expectedAtlas)}，核对 {sprites.Length} 个 Sprite");
            }
            return report.ToArray();
        }
        finally
        {
            SpriteAtlasUtility.CleanupAtlasPacking();
        }
    }

    private static string Describe(SpriteAtlas atlas)
    {
        var copies = new Sprite[atlas.spriteCount];
        try
        {
            int count = atlas.GetSprites(copies);
            var pages = copies.Where(s => s).Select(s => s.texture).Distinct().ToArray();
            if (count == 0 || count != copies.Length || pages.Any(t => !t))
                throw new InvalidOperationException($"图集为空或打包不完整 {atlas.name}");
            var info = pages.Select(t => $"{t.width}×{t.height} {t.format} mip={t.mipmapCount}");
            return $"{atlas.name} · {count} 个 Sprite · {pages.Length} 页 · {string.Join(", ", info)}";
        }
        finally
        {
            foreach (var sprite in copies)
                if (sprite && !EditorUtility.IsPersistent(sprite)) Object.DestroyImmediate(sprite);
        }
    }
}
