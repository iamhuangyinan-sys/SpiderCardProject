using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpiderCard.Table
{
    /// <summary>每个池中牌位保留一个印刷层，绘制顺序和纹理层号相互独立。</summary>
    internal sealed class CardSurfaceBatch : IDisposable
    {
        internal const int Column = 0, Pocket = 1, FirstCard = 2;
        // 保持单个透明批次的实例顺序，超出部分由原来的 SpriteRenderer 排序。
        private const int BatchSize = 250;
        private static readonly Comparison<Entry> ByOrder = Compare;
        private static readonly int Faces = Shader.PropertyToID("_SurfaceArray");
        private static readonly int Pose = Shader.PropertyToID("_CardPose");
        private static readonly int Light = Shader.PropertyToID("_CardLight");
        private static readonly int Feedback = Shader.PropertyToID("_CardFeedback");
        private static readonly int Tint = Shader.PropertyToID("_CardColor");
        private static readonly int Slice = Shader.PropertyToID("_CardSlice");

        private readonly Material _material, _single;
        private readonly bool _linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
        private readonly Mesh _quad;
        private readonly MaterialPropertyBlock _properties = new();
        private readonly MaterialPropertyBlock _singleProperties = new();
        private readonly Matrix4x4[] _transforms = new Matrix4x4[BatchSize];
        private readonly Vector4[] _poses = new Vector4[BatchSize], _lights = new Vector4[BatchSize],
            _feedback = new Vector4[BatchSize], _colors = new Vector4[BatchSize];
        private readonly float[] _slices = new float[BatchSize];
        private readonly List<Entry> _entries = new(BatchSize);
        private RenderTexture _array;
        private bool[] _printed;
        private int _firstStandalone;
        internal readonly RenderTexture Scratch;

        private struct Entry
        {
            internal SpriteRenderer sprite;
            internal int order, slice;
            internal Vector4 pose, light, feedback;
        }

        internal static CardSurfaceBatch TryCreate()
        {
            const CopyTextureSupport copies = CopyTextureSupport.Basic | CopyTextureSupport.DifferentTypes;
            if (!SystemInfo.supportsInstancing || !SystemInfo.supports2DArrayTextures ||
                (SystemInfo.copyTextureSupport & copies) != copies) return null;
            // 实际参与构建的材质开启实例化，避免 Player 剔除对应变体。
            var source = Resources.Load<Material>("GamePlay/Card/Table/CardBatch");
            return source && source.enableInstancing && source.shader.isSupported ? new CardSurfaceBatch(source) : null;
        }

        private CardSurfaceBatch(Material source)
        {
            _material = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
            _material.SetFloat("_Extent", TablePainter.Extent);
            _single = new Material(_material) { enableInstancing = false, hideFlags = HideFlags.HideAndDontSave };
            _single.EnableKeyword("CARD_SLICE");
            float x = CardTableLayout.Width * .5f, y = CardTableLayout.Height * .5f;
            _quad = new Mesh
            {
                name = "Printed card", hideFlags = HideFlags.HideAndDontSave,
                vertices = new Vector3[] { new(-x,-y), new(-x,y), new(x,y), new(x,-y) },
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
                bounds = new Bounds(Vector3.zero, new Vector3(2*x, 2*y, .1f) * TablePainter.Extent)
            };
            Scratch = new RenderTexture(Mathf.RoundToInt(280 * TablePainter.Extent),
                Mathf.RoundToInt(380 * TablePainter.Extent), 0, RenderTextureFormat.ARGB32)
            {
                name = "Card print scratch", hideFlags = HideFlags.HideAndDontSave,
                useMipMap = true, autoGenerateMips = true, wrapMode = TextureWrapMode.Clamp
            };
        }

        internal bool Begin(int cardCount)
        {
            _entries.Clear();
            _firstStandalone = int.MaxValue;
            int needed = FirstCard + cardCount;
            if (needed > SystemInfo.maxTextureArraySlices) return false;
            if (_array && _array.IsCreated() && _array.volumeDepth >= needed) return true;

            int depth = cardCount == 0 ? FirstCard : Mathf.Min((needed + 15) / 16 * 16, SystemInfo.maxTextureArraySlices);
            var desc = Scratch.descriptor;
            desc.dimension = TextureDimension.Tex2DArray;
            desc.volumeDepth = depth;
            desc.autoGenerateMips = false;
            var next = new RenderTexture(desc)
            {
                name = "Card prints", hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp
            };
            if (!next.Create())
            {
                Object.Destroy(next);
                return false;
            }
            // 扩容只拷贝已有印版。设备丢失纹理时，所有牌（含未激活的池对象）下次出现时重新印刷。
            var valid = new bool[depth];
            if (_array && _array.IsCreated())
            {
                for (int i = 0; i < _printed.Length; i++)
                {
                    if (!_printed[i]) continue;
                    Graphics.CopyTexture(_array, i, next, i);
                    valid[i] = true;
                }
            }
            Object.Destroy(_array);
            _printed = valid;
            _array = next;
            _material.SetTexture(Faces, _array);
            _single.SetTexture(Faces, _array);
            return true;
        }

        internal bool IsPrinted(int slice) => _printed[slice];

        internal void Store(int slice)
        {
            // 只为刚重印的这一层生成并复制整条 mip 链。
            Graphics.CopyTexture(Scratch, 0, _array, slice);
            _printed[slice] = true;
        }

        internal void Add(SpriteRenderer sprite, int slice, Vector4 pose, CardSurfaceMotion motion)
        {
            if (!sprite.enabled) return;
            _entries.Add(new Entry
            {
                sprite = sprite, order = sprite.sortingOrder, slice = slice,
                pose = pose, light = motion.Light, feedback = motion.Response
            });
        }

        // 当前 URP 下显式实例批次不能可靠地插在两个 SpriteRenderer 之间。
        // 从牌堆或未印刷牌开始，飞牌、拖动牌等更高层级交还给原渲染器，共用同一纹理数组。
        internal void BreakAt(SpriteRenderer sprite) =>
            _firstStandalone = Mathf.Min(_firstStandalone, sprite.sortingOrder);

        private static int Compare(Entry a, Entry b) =>
            a.order != b.order ? a.order.CompareTo(b.order) : a.slice.CompareTo(b.slice);

        internal void Draw(Camera camera)
        {
            if (_entries.Count == 0) return;
            _entries.Sort(ByOrder);
            int count = 0;
            var first = _entries[0].sprite;
            var render = new RenderParams(_material)
            {
                camera = camera, matProps = _properties, layer = first.gameObject.layer,
                sortingLayerID = first.sortingLayerID, sortingOrder = _entries[0].order
            };
            foreach (var item in _entries)
            {
                var sprite = item.sprite;
                if (item.order >= _firstStandalone || count == BatchSize)
                {
                    if (sprite.forceRenderingOff) sprite.forceRenderingOff = false;
                    if (sprite.sharedMaterial != _single) sprite.sharedMaterial = _single;
                    _singleProperties.SetFloat(Slice, item.slice);
                    _singleProperties.SetVector(CardSurfaceMotion.Pose, item.pose);
                    _singleProperties.SetVector(CardSurfaceMotion.LightResponse, item.light);
                    _singleProperties.SetVector(CardSurfaceMotion.Feedback, item.feedback);
                    sprite.SetPropertyBlock(_singleProperties);
                    continue;
                }
                if (!sprite.forceRenderingOff) sprite.forceRenderingOff = true;
                _transforms[count] = sprite.localToWorldMatrix;
                _poses[count] = item.pose;
                _lights[count] = item.light;
                _feedback[count] = item.feedback;
                // SetVectorArray 不会像 SpriteRenderer 一样转换“不可拖”提示的灰色。
                var tint = sprite.color;
                _colors[count] = _linear && tint != Color.white ? tint.linear : tint;
                _slices[count] = item.slice;
                count++;
            }
            if (count == 0) return;
            _properties.SetVectorArray(Pose, _poses);
            _properties.SetVectorArray(Light, _lights);
            _properties.SetVectorArray(Feedback, _feedback);
            _properties.SetVectorArray(Tint, _colors);
            _properties.SetFloatArray(Slice, _slices);
            Graphics.RenderMeshInstanced(render, _quad, 0, _transforms, count);
        }

        public void Dispose()
        {
            Object.Destroy(_array);
            Object.Destroy(Scratch);
            Object.Destroy(_material);
            Object.Destroy(_single);
            Object.Destroy(_quad);
        }
    }
}
