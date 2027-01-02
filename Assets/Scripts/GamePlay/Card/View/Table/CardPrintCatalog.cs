using System.Collections.Generic;
using UnityEngine;
using Attr = E_CardAttributeEnum;
using OnPlace = E_PlaceSkillEnum;
using OnFlip = E_FlipSkillEnum;

namespace SpiderCard.Table
{
    /// <summary>配表决定使用哪张图，图集的命名切片决定着色器取哪一格。绘制时只查枚举索引。</summary>
    internal sealed class CardPrintCatalog
    {
        private readonly Dictionary<OnPlace, (int? Plate, int? Stamp)> _place = new();
        private readonly Dictionary<OnFlip, (int? Plate, int? Stamp)> _flip = new();
        private readonly Dictionary<Attr, (int Stamp, bool InGame)> _attributes = new();
        internal readonly int SpiderPlate, SpiderStamp, WildStamp;

        internal CardPrintCatalog()
        {
            // TableStudy.shader 的版号 0、1 留给普通牌，特殊插画从 2 开始。
            var plates = ReadGrid("Emblems", 2, 2, 2);
            var stamps = ReadGrid("Stamps", 4, 4, 0);
            SpiderPlate = plates["spider"];
            SpiderStamp = stamps["spider"];
            WildStamp = stamps["wild"];

            foreach (var row in ConfigHelper.GetAll<PlaceSkillConfig>())
                if (int.TryParse(row.Id, out int id))
                    _place[(OnPlace)id] = (Find(plates, row.Image, row.Id), Find(stamps, row.Icon, row.Id));
            foreach (var row in ConfigHelper.GetAll<FlipSkillConfig>())
                if (int.TryParse(row.Id, out int id))
                    _flip[(OnFlip)id] = (Find(plates, row.Image, row.Id), Find(stamps, row.Icon, row.Id));
            foreach (var row in ConfigHelper.GetAll<CardAttributeConfig>())
            {
                if (!int.TryParse(row.Id, out int id) || string.IsNullOrWhiteSpace(row.Icon)) continue;
                // 仅在局外显示的彩色角标可以只提供 TipSeals 切片。
                if (stamps.TryGetValue(row.Icon.Trim(), out int stamp))
                    _attributes[(Attr)id] = (stamp, row.IsShowInGame);
                else if (row.IsShowInGame)
                    Debug.LogWarning($"[CardPrintCatalog] 属性 {row.Id} 缺少印章 {row.Icon}");
            }
        }

        internal (int? Plate, int? Stamp) Place(OnPlace skill) =>
            _place.TryGetValue(skill, out var value) ? value : default;

        internal (int? Plate, int? Stamp) Flip(OnFlip skill) =>
            _flip.TryGetValue(skill, out var value) ? value : default;

        internal int? Attribute(Attr attr) => _attributes.TryGetValue(attr, out var value) ? value.Stamp : null;

        // 牌列计算露出高度与实际绘制使用同一组印模。清空 Icon 后不再预留空位。
        internal (int Ribbons, int Stamps, bool Doubled) Header(CardDef def, IReadOnlyList<Attr> attributes,
            bool filterHidden)
        {
            bool place = Place(def.placeSkill).Stamp.HasValue;
            int ribbons = (place ? 1 : 0) + (Flip(def.flipSkill).Stamp.HasValue ? 1 : 0);
            int stamps = 0;
            if (attributes != null)
                for (int i = 0; i < attributes.Count; i++)
                    if (_attributes.TryGetValue(attributes[i], out var mark) && (!filterHidden || mark.InGame)) stamps++;
            return (ribbons, stamps, place && def.placeSkill == OnPlace.SuperRecycle);
        }

        private static int? Find(Dictionary<string, int> grid, string key, string id)
        {
            if (string.IsNullOrWhiteSpace(key)) return null;
            if (grid.TryGetValue(key.Trim(), out int cell)) return cell;
            Debug.LogWarning($"[CardPrintCatalog] 配表 {id} 对应的切片 {key} 不存在");
            return null;
        }

        // Sprite.rect 从左下角计数，牌桌着色器按从左上角开始的行序采样。
        private static Dictionary<string, int> ReadGrid(string atlas, int columns, int rows, int first)
        {
            var grid = new Dictionary<string, int>();
            foreach (var sprite in Resources.LoadAll<Sprite>("GamePlay/Card/Table/" + atlas))
            {
                Rect rect = sprite.rect;
                int x = Mathf.RoundToInt(rect.x / rect.width);
                int y = rows - 1 - Mathf.RoundToInt(rect.y / rect.height);
                grid.Add(sprite.name, first + y * columns + x);
            }
            return grid;
        }
    }
}
