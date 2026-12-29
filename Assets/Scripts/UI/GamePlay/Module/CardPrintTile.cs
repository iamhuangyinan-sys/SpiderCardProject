using System.Collections.Generic;
using SpiderCard.Table;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>列表牌先印到同一张小纹理，再复制到图集。整页只在最后一个格子归还时释放。</summary>
internal struct CardPrintTile
{
    // 约 5.8 MiB / 页，牌组的三行和滚动预留行共 28 张，通常只需两页。
    private const int Columns = 5, Rows = 3, Capacity = Columns * Rows;
    private static readonly List<Page> Pages = new();
    private static RenderTexture _scratch;

    private sealed class Page
    {
        public readonly RenderTexture texture;
        public readonly Stack<int> free = new(Capacity);
        public int revision;

        public Page(int width, int height)
        {
            texture = Allocate(width * Columns, height * Rows);
            for (int i = Capacity - 1; i >= 0; i--) free.Push(i);
        }
    }

    private Page _page;
    private int _slot, _revision;
    internal RenderTexture Texture { get; private set; }

    internal void Acquire(bool detail, bool menu)
    {
        float density = detail ? 3f : 1.5f;
        int width = Mathf.RoundToInt(140 * TablePainter.Extent * density);
        int height = Mathf.RoundToInt(190 * TablePainter.Extent * density);
        // 菜单的 MenuCardPocket 会用整张纹理做独立光照。详情保留双倍分辨率。
        if (detail || menu || (SystemInfo.copyTextureSupport & CopyTextureSupport.Basic) == 0 ||
            width * Columns > SystemInfo.maxTextureSize || height * Rows > SystemInfo.maxTextureSize)
        {
            Texture = Allocate(width, height);
            return;
        }

        foreach (var page in Pages)
        {
            if (page.free.Count == 0) continue;
            _page = page;
            break;
        }
        if (_page == null)
        {
            _page = new Page(width, height);
            Pages.Add(_page);
        }
        if (!_scratch) _scratch = Allocate(width, height);
        _slot = _page.free.Pop();
        Texture = _page.texture;
    }

    private static RenderTexture Allocate(int width, int height)
    {
        var texture = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        return texture;
    }

    internal Rect Crop(float inset)
    {
        if (_page == null) return new Rect(inset, inset, 1 - 2 * inset, 1 - 2 * inset);
        // 普通牌沿用裁切范围，展开粒子边缘时最多采样到格子最外侧的像素中心。
        float x = Mathf.Max(inset, .5f / _scratch.width);
        float y = Mathf.Max(inset, .5f / _scratch.height);
        return new Rect((_slot % Columns + x) / Columns, (_slot / Columns + y) / Rows,
            (1 - 2 * x) / Columns, (1 - 2 * y) / Rows);
    }

    // 窗口切换等原因使 RT 丢失时，首个格子重建整页，其它格子也必须各自重印一次。
    internal bool NeedsRefresh => !Texture.IsCreated() || (_page != null && _revision != _page.revision);

    internal RenderTexture BeginPrint()
    {
        var target = _page == null ? Texture : _scratch;
        if (!target.IsCreated()) target.Create();
        return target;
    }

    internal void EndPrint()
    {
        if (_page == null) return;
        if (!Texture.IsCreated())
        {
            Texture.Create();
            _page.revision++;
        }
        int width = _scratch.width, height = _scratch.height;
        Graphics.CopyTexture(_scratch, 0, 0, 0, 0, width, height, Texture, 0, 0,
            _slot % Columns * width, _slot / Columns * height);
        _revision = _page.revision;
    }

    internal void Release()
    {
        if (_page == null) RenderTexture.ReleaseTemporary(Texture);
        else
        {
            _page.free.Push(_slot);
            if (_page.free.Count == Capacity)
            {
                Pages.Remove(_page);
                RenderTexture.ReleaseTemporary(Texture);
                if (Pages.Count == 0)
                {
                    RenderTexture.ReleaseTemporary(_scratch);
                    _scratch = null;
                }
            }
        }
        this = default;
    }
}
