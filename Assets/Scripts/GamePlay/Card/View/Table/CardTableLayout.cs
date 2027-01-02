using System.Collections.Generic;
using UnityEngine;

/// <summary>按相机可见范围排版。参考高度 1080，所有物理命中和拖动使用同一份世界坐标。</summary>
internal readonly struct CardTableLayout
{
    internal const float Width = 1.4f, Height = 1.9f;
    internal const float PocketBadgeY = 33; // 140 宽印刷坐标，距长槽底边
    internal const float LayerStep = .96f; // 印刷坐标，100 单位对应 1 个本地单位
    private const int MaxLayers = 11;
    private const float MaxPileRise = MaxLayers * LayerStep * .01f;
    private const float TopFromCenter = 339f; // 1080 高度下距顶 201，距遗物图标下缘 22
    internal readonly Vector3 First, Stock, Waste;
    internal readonly float Pitch, Scale, SideScale;
    internal readonly Vector3 PocketCenter, PocketFirst, PocketCounter;
    internal readonly float PocketHeight, PocketScale, PocketSpace;
    internal readonly int Columns, Pockets;
    internal readonly Vector2 Viewport;

    internal CardTableLayout(Camera camera, int columns, int pockets)
    {
        Columns = Mathf.Max(1,columns);
        Pockets = pockets;
        Viewport = new Vector2(camera.pixelWidth,camera.pixelHeight);
        var depth = -camera.transform.position.z;
        Vector3 upper = camera.ViewportToWorldPoint(new Vector3(0,1,depth));
        Vector3 lower = camera.ViewportToWorldPoint(new Vector3(1,0,depth));
        float px = (upper.y-lower.y)/1080;
        float width = lower.x-upper.x;
        float side = Mathf.Min(130*px,width*.08f);
        SideScale = side/Width;
        // 顶栏画布按宽、高各匹配一半。窄屏时用同样的缩放限制首排上缘，避免牌面压住遗物。
        float uiUnit = Mathf.Sqrt(width / 1920f * px);
        float top = (upper.y + lower.y) * .5f + TopFromCenter * Mathf.Min(px, uiUnit);
        float bottom = lower.y+42*px;
        float sideX = upper.x+40*px+side*.5f;
        // 发牌堆由槽底向上叠，满堆时顶牌与首排齐平。
        Stock = new Vector3(sideX,top-(Height*.5f+MaxPileRise)*SideScale,0);
        // 弃牌堆向下让出半叠厚度，使空堆和满堆的留白围绕 24 像素变化。牌包无需跟着伸缩。
        Waste = new Vector3(sideX,bottom+(Height-MaxPileRise)*SideScale*.5f,0);
        float pocketTop = Stock.y - Height*SideScale*.5f - 24*px;
        float pocketBottom = bottom + Height*SideScale + 24*px;
        PocketCenter = new Vector3(sideX,(pocketTop+pocketBottom)*.5f,0);
        PocketHeight = pocketTop - pocketBottom;
        PocketScale = SideScale * (128f/140);
        float unit = SideScale*.01f;
        PocketFirst = new Vector3(sideX,pocketTop - 8*unit - Height*PocketScale*.5f,0);
        PocketCounter = new Vector3(sideX,pocketBottom + PocketBadgeY*unit,-.02f);
        // 计数牌半高 18，上方再留 9，不让最后一张牌贴到计数牌。
        PocketSpace = Mathf.Max(0, PocketHeight - (8+PocketBadgeY+18+9)*unit - Height*PocketScale);

        float left = sideX+side*.5f+29*px;
        float available = lower.x-36*px-left;
        float gap = Mathf.Min(9*px,available*.064f/Columns);
        float card = Mathf.Min(154*px,(available-(Columns-1)*gap)/Columns);
        Scale = card/Width;
        Pitch = card + gap;
        float pad = (available-card-(Columns-1)*Pitch)*.5f;
        First = new Vector3(left+pad+card*.5f,top-Height*Scale*.5f,0);
    }

    // 只画顶牌下的纸边，最后一张与空槽等高。
    internal static int PileLayers(int count)
    {
        if (count <= 1) return 0;
        return Mathf.Min(Mathf.Min(count-1, MaxLayers), Mathf.CeilToInt(Mathf.Sqrt(count)*1.52f));
    }

    internal static float PileRise(int count) => PileLayers(count)*LayerStep*.01f;

    internal bool InPocket(Vector3 point) => Pockets > 0 &&
        Mathf.Abs(point.x-PocketCenter.x) <= Width*SideScale*.5f &&
        Mathf.Abs(point.y-PocketCenter.y) <= PocketHeight*.5f;
}

/// <summary>牌头和叠放共用 140 × 190 的印刷坐标。右边每张书签占一格，双层回收书签仍为一格。</summary>
internal readonly struct CardHeaderLayout
{
    internal const float RankY = 19, SuitY = 45, SealY = 19, SealPitch = 28;
    internal const float SealWidth = 25, RibbonHeight = 32, Padding = 4;
    internal readonly float Height;
    internal readonly int BadgeRows;
    private readonly float _extraDrop;
    internal readonly float LeftScale;

    internal CardHeaderLayout(int ranks, int suits, int ribbons, int stamps, bool doubled)
    {
        this = default;
        ranks = Mathf.Max(1,ranks); // 无点数仍要给占位印记留出一格。
        int badges = ribbons + stamps;
        // 先占右上两格，第三枚起向左换列。宽牌头最多排两列，避免盖住副点数。
        int columns = Mathf.Max(ranks,suits) >= 3 ? 2 : 3;
        BadgeRows = badges <= 2 ? Mathf.Max(1,badges) : Mathf.Max(2,(badges+columns-1)/columns);
        _extraDrop = (ribbons > 1 ? 6 : 0) + (doubled ? 4 : 0);
        float indexEnd = Mathf.Max(34+18*(ranks-1),32+19*(suits-1));
        float indexSpace = 120 - 27*((Mathf.Max(1,badges)-1)/BadgeRows) - SealWidth*.5f - 1.5f;
        LeftScale = Mathf.Min(1,indexSpace/indexEnd);
        float left = suits == 0 ? 44 : SuitY + 10;
        float right = 0;
        for (int i=0; i<badges; i++)
        {
            float edge = BadgeY(i,i<ribbons) + (i<ribbons ? RibbonHeight : SealWidth)*.5f;
            if (i == 0 && doubled) edge += 4;
            right = Mathf.Max(right,edge);
        }
        Height = Mathf.Max(left,right) + Padding;
    }

    internal float BadgeY(int index, bool ribbon)
    {
        int row = index % BadgeRows;
        return SealY + row*SealPitch - (ribbon ? 2 : 0) + (row > 0 ? _extraDrop : 0);
    }
}

/// <summary>每列复用一份排版结果。偏移、可读区域和拖牌跨度都从这里取。</summary>
internal sealed class CardColumnLayout
{
    private const float FaceGap = 5f;

    private struct Row
    {
        public float Natural, Minimum, Offset;
    }

    private Row[] _rows = System.Array.Empty<Row>();
    private int _count;
    internal float Offset(int row) => _rows[row].Offset;
    internal float HoverClearance { get; private set; }

    // 从其余间距按比例借出当前牌缺的高度。上下两段分别向列首、列尾靠拢，两端不动。
    internal float HoverShift(int row, int focus)
    {
        if (focus+1 >= _count) return 0;
        float gap = Offset(focus+1)-Offset(focus);
        float missing = _rows[focus].Natural + FaceGap - gap;
        float span = Offset(_count-1);
        if (missing <= 0 || span <= gap) return 0;
        float distance = row <= focus ? -Offset(row) : span-Offset(row);
        return distance * Mathf.Clamp01(missing/(span-gap));
    }

    // 明牌先收紧到点数行，再收紧牌背。极端长列同比压缩间距，末张始终完整。
    internal int Arrange(List<CardData> column, float available, bool printed, bool pocket = false)
    {
        int oldCount = _count;
        _count = column.Count;
        if (_rows.Length < _count) System.Array.Resize(ref _rows,Mathf.NextPowerOfTwo(_count));
        float natural = 0, minimum = 0, backs = 0;
        int faceRows = 0;
        for (int i=0; i<_count-1; i++)
        {
            var card = column[i];
            ref Row row = ref _rows[i];
            if (!card.isFaceUp)
            {
                row.Natural = 30;
                row.Minimum = 16;
                backs += row.Natural-row.Minimum;
            }
            else
            {
                faceRows++;
                if (printed && card.def.IsValid && SpiderCard.Table.TablePainter.CanPrint(card.def,card.FaceSuits,card.ranks))
                {
                    var (ribbons, stamps, doubled) = CardResManager.Instance.PrintCatalog.Header(
                        card.def, card.attributes, filterHidden:true);
                    var header = new CardHeaderLayout(card.ranks.Count,card.FaceSuits.Count,ribbons,stamps,doubled);
                    row.Natural = header.Height;
                    row.Minimum = 30;
                }
                else
                {
                    // 原生精灵模式仍有独立的第三行图标。
                    bool hasIcons = card.def.HasSkill || card.flipSkill != E_FlipSkillEnum.None;
                    if (!hasIcons && card.attributes != null)
                        foreach (var attr in card.attributes)
                            if (CardFaceHelper.IsAttributeVisibleInGame(attr)) { hasIcons = true; break; }
                    row.Natural = row.Minimum = hasIcons ? 90 : 65;
                }
            }
            natural += row.Natural;
            minimum += row.Minimum;
        }

        // 只用空余高度给明牌角标下方留白，列满时先收回留白，保持原有牌头尺寸。
        // 牌包优先铺开完整牌面。空间紧张时优先留出各自的花色和技能标记。
        float gap = faceRows > 0 ? Mathf.Clamp((available-natural)/faceRows,0,pocket ? 194 : FaceGap) : 0;
        float spare = Mathf.Max(0,available-minimum);
        float backSpace = backs > 0 ? Mathf.Min(1,spare/backs) : 1;
        float faces = natural-minimum-backs;
        float faceSpace = faces > 0 ? Mathf.Clamp01((spare-backs)/faces) : 1;
        float scale = minimum > available ? available/minimum : 1;
        int firstMoved = _count;
        float offset = 0;
        // 同一叠共用最紧的明牌间距来限制抬起幅度，首张明牌上方即使是牌背也一样。
        HoverClearance = _count > 1 ? CardHeaderLayout.Padding*.5f : float.PositiveInfinity;
        for (int i=0; i<_count; i++)
        {
            ref Row row = ref _rows[i];
            if (i < oldCount && !Mathf.Approximately(row.Offset,offset)) firstMoved = Mathf.Min(firstMoved,i);
            row.Offset = offset;
            if (i+1 < _count)
            {
                bool faceUp = column[i].isFaceUp;
                float spacing = scale*Mathf.Lerp(row.Minimum,row.Natural,faceUp ? faceSpace : backSpace);
                if (faceUp)
                {
                    spacing += gap;
                    if (pocket) spacing = Mathf.Min(194,spacing);
                    HoverClearance = Mathf.Min(HoverClearance,spacing*.03f);
                }
                offset += spacing;
            }
        }
        return firstMoved;
    }
}
