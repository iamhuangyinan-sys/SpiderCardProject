using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class ConfiguredArtTests
{
    private static List<T> Rows<T>() where T : class
    {
        var rows = ConfigHelper.GetAll<T>();
        Assert.IsNotEmpty(rows, typeof(T).Name);
        return rows;
    }

    private static void CheckSprite(string row, string root, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        var sprite = Resources.Load<Sprite>(root + name);
        // Resources 路径不区分大小写，同时核对实际导入名。
        Assert.AreEqual(name, sprite?.name, $"{row} → {root}{name}");
    }

    private static HashSet<string> Slices(string path)
    {
        var names = new HashSet<string>();
        foreach (var sprite in Resources.LoadAll<Sprite>(path))
            Assert.IsTrue(names.Add(sprite.name), $"{path} 重复切片 {sprite.name}");
        return names;
    }

    [Test]
    public void PrefabsHaveNoMissingBindings()
    {
        // 空槽允许静音或运行时赋图。已删除资产留下的引用仍带有非零标识。
        var missing = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            foreach (var component in root.GetComponentsInChildren<Component>(true))
            {
                if (!component)
                {
                    missing.Add($"{path} 缺少脚本");
                    continue;
                }
                using var obj = new SerializedObject(component);
                using var property = obj.GetIterator();
                while (property.Next(true))
                {
                    if (property.propertyType == SerializedPropertyType.ObjectReference &&
                        property.objectReferenceValue == null && property.objectReferenceEntityIdValue != default)
                        missing.Add($"{path} / {component.name} / {property.propertyPath}");
                }
            }
        }
        Assert.IsEmpty(missing, string.Join("\n", missing));
    }

    [Test]
    public void BuildCardsAndItemIconsLoadByConfiguredName()
    {
        const string cards = "GamePlay/CardBuild/Illustrated/";
        foreach (var row in Rows<AddCardTypeConfig>())
            CheckSprite($"AddCardTypeConfig[{row.Id}]", cards, row.Image);
        foreach (var row in Rows<BeginBuildConfig>())
        {
            if (row.Image == null) continue;
            foreach (var name in row.Image)
                CheckSprite($"BeginBuildConfig[{row.Id}]", cards, name);
        }
        foreach (var row in Rows<BuffConfig>())
            CheckSprite($"BuffConfig[{row.Id}]", "GamePlay/Buff/", row.Icon);
        foreach (var row in Rows<RelicConfig>())
            CheckSprite($"RelicConfig[{row.Id}]", "GamePlay/Relic/", row.Icon);
    }

    [Test]
    public void LevelIconsHaveAnEngravingOrStandaloneSprite()
    {
        var names = Slices("GamePlay/Level/Engravings");
        foreach (var row in Rows<LevelTypeConfig>())
            if (!names.Contains(row.IconImage))
                CheckSprite($"LevelTypeConfig[{row.Id}]", LevelResManager.IconRoot, row.IconImage);
    }

    [Test]
    public void CardArtHasMatchingPrintAndTooltipSlices()
    {
        const string table = "GamePlay/Card/Table/";
        var emblems = Slices(table + "Emblems");
        var stamps = Slices(table + "Stamps");
        var tips = Slices(table + "TipSeals");

        void Check(string row, string image, string icon, bool visible = true)
        {
            if (!string.IsNullOrWhiteSpace(image))
                Assert.IsTrue(emblems.Contains(image), $"{row}.Image → Emblems/{image}");
            if (string.IsNullOrWhiteSpace(icon)) return;
            Assert.IsTrue(tips.Contains(icon), $"{row}.Icon → TipSeals/{icon}");
            if (visible) Assert.IsTrue(stamps.Contains(icon), $"{row}.Icon → Stamps/{icon}");
        }

        foreach (var row in Rows<PlaceSkillConfig>())
            Check($"PlaceSkillConfig[{row.Id}]", row.Image, row.Icon);
        foreach (var row in Rows<FlipSkillConfig>())
            Check($"FlipSkillConfig[{row.Id}]", row.Image, row.Icon);
        foreach (var row in Rows<CardAttributeConfig>())
            Check($"CardAttributeConfig[{row.Id}]", null, row.Icon, row.IsShowInGame);
    }
}
