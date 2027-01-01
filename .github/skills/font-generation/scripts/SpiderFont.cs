// 经 Unity CLI 在当前工程的 Edit Mode 编译执行。Check 和 Probe 均不写项目文件。
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

public static class SpiderFont
{
    const string Root = "Assets/ArtRes/Font/";
    const string Chars = Root + "2500.txt";
    const string Asset = Root + "FangZhengHeiTiJianTi-1 SDF.asset";
    const string Rows = "Assets/Resources/Config/LanguageConfig.json";

    [Serializable] class Languages { public LanguageConfig[] items = null; }

    static TMP_FontAsset FontAsset()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("请在 Edit Mode 等待编译完成后运行。");
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Asset);
        if (!font || AssetDatabase.GUIDToAssetPath(font.creationSettings.referencedTextAssetGUID) != Chars)
            throw new InvalidOperationException("当前字体与 2500.txt 的引用不匹配。");
        return font;
    }

    // 不用 Trim / IsWhiteSpace，排版空格也需要字形记录。处理代理对。
    static IEnumerable<uint> Codes(string text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            int code = char.ConvertToUtf32(text, i);
            if (code > 0xffff) i++;
            if (code != 9 && code != 10 && code != 13) yield return (uint)code;
        }
    }

    static uint[] Visible()
    {
        var rows = JsonUtility.FromJson<Languages>(File.ReadAllText(Rows)).items;
        if (rows == null || rows.Length == 0) throw new InvalidDataException(Rows);
        string text = string.Join("\n", rows.Select(row => row.Chinese + "\n" + row.English));
        return Codes(Regex.Replace(text, @"</?[a-zA-Z][^>]*>", "")).Distinct().ToArray();
    }

    static string ListCodes(IEnumerable<uint> codes) =>
        string.Join(" ", codes.Distinct().Select(c => $"U+{c:X4}({char.ConvertFromUtf32((int)c)})"));

    static uint[] Baked(TMP_FontAsset font) => font.characterTable.Select(c => c.unicode).ToArray();

    public static string Check()
    {
        var font = FontAsset();
        uint[] chars = Codes(File.ReadAllText(Chars)).Distinct().ToArray();
        var baked = Baked(font);
        var visible = Visible();
        return $"2500.txt={chars.Length} SDF={baked.Length} language={visible.Length} " +
               $"atlas={font.atlasTextures.Length}x{font.atlasWidth}x{font.atlasHeight} {font.atlasPopulationMode}\n" +
               $"文案缺字 [{ListCodes(visible.Except(baked))}] 字表未收录 [{ListCodes(visible.Except(chars))}] " +
               $"字表未烘焙 [{ListCodes(chars.Except(baked))}] 仅字体有 [{ListCodes(baked.Except(chars))}]";
    }

    public static string Probe(string extra = "") => Build(extra, false);
    public static string Rebuild() => Build("", true);

    static string Build(string extra, bool save)
    {
        var font = FontAsset();
        var settings = font.creationSettings;
        string text = File.ReadAllText(Chars) + extra;
        uint[] required = Codes(text).Distinct().ToArray();
        var absent = Baked(font).Union(Visible()).Except(required).ToArray();
        if (absent.Length != 0) throw new InvalidDataException("请先补全 2500.txt " + ListCodes(absent));
        var ttf = AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(settings.sourceFontFileGUID));
        if (!ttf || settings.faceIndex != 0 || settings.includeFontFeatures ||
            font.atlasPopulationMode != AtlasPopulationMode.Static || font.atlasTextures.Length != 1 ||
            settings.pointSize != font.faceInfo.pointSize || settings.padding != font.atlasPadding ||
            settings.atlasWidth != font.atlasWidth || settings.atlasHeight != font.atlasHeight ||
            settings.renderMode != (int)font.atlasRenderMode || EditorUtility.IsDirty(font) || EditorUtility.IsDirty(font.atlasTexture))
            throw new InvalidOperationException("字体设置不匹配或有未保存修改，请先检查原资产。");

        var draft = TMP_FontAsset.CreateFontAsset(ttf, settings.pointSize, font.atlasPadding,
            font.atlasRenderMode, font.atlasWidth, font.atlasHeight, AtlasPopulationMode.Dynamic, false);
        if (!draft) throw new InvalidOperationException("原始 TTF 加载失败。");
        try
        {
            draft.TryAddCharacters(required, out uint[] missing, false);
            Verify(draft, required);
            if (missing != null && missing.Length > 0)
                throw new InvalidDataException("未能打入单页图集 " + ListCodes(missing));
            draft.glyphTable.Sort((a, b) => a.index.CompareTo(b.index));
            draft.characterTable.Sort((a, b) => a.unicode.CompareTo(b.unicode));
            var newCodes = required.Except(Baked(font)).ToArray();
            string details = string.Join(" ", newCodes.Select(u =>
                $"U+{u:X4} glyph={draft.characterLookupTable[u].glyphIndex} advance={draft.characterLookupTable[u].glyph.metrics.horizontalAdvance}"));
            if (save)
            {
                if (newCodes.Length == 0) return "没有新增字符，未改动字库。";
                var ids = Ids(font);
                Copy(draft, font, text);
                EditorUtility.SetDirty(font.atlasTexture);
                EditorUtility.SetDirty(font);
                AssetDatabase.SaveAssetIfDirty(font);
                AssetDatabase.ImportAsset(Asset, ImportAssetOptions.ForceSynchronousImport);
                var result = FontAsset();
                result.ReadFontAssetDefinition();
                Verify(result, required);
                if (Ids(result) != ids || result.atlasPopulationMode != AtlasPopulationMode.Static ||
                    result.material.mainTexture != result.atlasTexture)
                    throw new InvalidOperationException("请检查重导入后的字体、材质、图集引用。");
            }
            else
            {
                // 使用临时副本验证拷贝与查表，避免写入原字体或其共享子资源。
                var image = new Texture2D(font.atlasWidth, font.atlasHeight, font.atlasTexture.format, false, true);
                var material = new Material(font.material) { mainTexture = image };
                var test = Object.Instantiate(font);
                // TMP_FontAsset.OnDestroy 会释放材质与所有图集，副本必须独占两者。
                test.atlasTextures = new[] { image };
                test.material = material;
                try
                {
                    if (!font.atlasTexture.isReadable) SetReadable(image, false);
                    Copy(draft, test, text);
                    Verify(test, required);
                    if (!image.isReadable) SetReadable(image, true);
                    if (!image.GetRawTextureData().SequenceEqual(draft.atlasTexture.GetRawTextureData()))
                        throw new InvalidDataException("试生成图集数据不一致。");
                }
                finally { Object.DestroyImmediate(test); }
            }
            return $"{(save ? "已保存" : "仅内存试生成")} {required.Length} 字符，单页 {font.atlasWidth}x{font.atlasHeight}，{details}";
        }
        finally { Object.DestroyImmediate(draft); }
    }

    static string Ids(TMP_FontAsset f) => string.Join("|", new Object[] { f, f.material, f.atlasTexture }
        .Select(obj => GlobalObjectId.GetGlobalObjectIdSlow(obj).ToString()));

    static void Verify(TMP_FontAsset font, uint[] required)
    {
        var absent = required.Except(Baked(font)).ToArray();
        if (absent.Length > 0) throw new InvalidDataException("源字体缺字或图集空间不足 " + ListCodes(absent));
        if (font.atlasTextures.Length != 1 || font.characterTable.Any(c => c.glyph == null || c.glyphIndex == 0 ||
            c.glyph.atlasIndex != 0 || (c.unicode == 0x3000 && c.glyph.metrics.horizontalAdvance <= 0)))
            throw new InvalidDataException("字形、字距或图集页异常。");
    }

    static void SetReadable(Texture2D page, bool enabled)
    {
        // 复用本项目 TMP 包注册的编辑器接口，避免替换已被材质引用的图集子资源。
        var setter = typeof(TMP_FontAsset).GetField("SetAtlasTextureIsReadable",
            BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as Action<Texture2D, bool>;
        if (setter == null) throw new MissingFieldException("SetAtlasTextureIsReadable");
        setter(page, enabled);
    }

    static void Copy(TMP_FontAsset draft, TMP_FontAsset dest, string text)
    {
        var page = dest.atlasTextures[0];
        var srcPage = draft.atlasTexture;
        if (page.width != srcPage.width || page.height != srcPage.height || page.format != srcPage.format)
            throw new InvalidDataException("新旧图集尺寸或格式不一致。");
        using var src = new SerializedObject(draft);
        using var dst = new SerializedObject(dest);
        foreach (string field in new[] { "m_GlyphTable", "m_CharacterTable", "m_UsedGlyphRects", "m_FreeGlyphRects" })
            dst.CopyFromSerializedProperty(src.FindProperty(field) ?? throw new MissingFieldException(field));
        bool readable = page.isReadable;
        if (!readable) SetReadable(page, true);
        try
        {
            page.LoadRawTextureData(srcPage.GetRawTextureData());
            page.Apply(false);
        }
        finally { if (!readable) SetReadable(page, false); }
        dst.ApplyModifiedPropertiesWithoutUndo();
        var settings = dest.creationSettings;
        settings.characterSequence = text;
        dest.creationSettings = settings;
        dest.ReadFontAssetDefinition();
    }
}
